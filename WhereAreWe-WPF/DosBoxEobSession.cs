using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.Wpf;

namespace WhereAreWe.EyeOfTheBeholder
{
    internal sealed class DosBoxEobSession : IEobLiveSession
    {
        // GOG’s START.EXE can keep the DOSBox caption while the loaded guest runs EOB.
        // Attachment still requires the EOB I signature, save marker and a valid party.
        private static readonly Regex EobCaption = new Regex(
            @"\bProgram:\s+(?:EOB|START)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex AesopCaption = new Regex(
            @"\bProgram:\s+AESOP\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex Mm3Caption = new Regex(
            @"\bProgram:\s+MM3(?:\.EXE|\.COM)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex DarkMoonCaption = new Regex(
            @"\bProgram:\s+START\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly DosEobLayout[] Layouts = { DosEobLayout.German, DosEobLayout.English };
        private static readonly DosEobLayout[] DarkMoonLayouts = { DosEobLayout.DarkMoonEnglish, DosEobLayout.DarkMoonGerman };
        private const int MaxGuestRegionSize = 64 * 1024 * 1024;
        private const uint QueryAndRead = 0x0410;

        private readonly SafeProcessHandle process;
        private readonly IntPtr window;
        private readonly long dataSegment;
        private readonly DosEobLayout layout;
        private readonly byte[] aesopGuest;
        private int aesopMap;
        private int aesopObjects;
        private DosEobSnapshot latest;
        private readonly byte[] mm3Snapshot;
        private readonly bool mm3German;

        private DosBoxEobSession(SafeProcessHandle process, IntPtr window, long dataSegment, DosEobLayout layout, bool mm3 = false, bool mm3German = false)
        {
            this.process = process;
            this.window = window;
            this.dataSegment = dataSegment;
            this.layout = layout;
            this.mm3German = mm3German;
            if (mm3)
                mm3Snapshot = new byte[Mm3DosMap.SnapshotSize];
            else if (layout == null)
                aesopGuest = new byte[AesopLiveMap.GuestMemorySize];
        }

        internal static DosBoxEobSession TryConnect(Process candidate) => TryConnectGame(candidate, false);

        internal static DosBoxEobSession TryConnectAesop(Process candidate) => TryConnectGame(candidate, true);

        internal static DosBoxEobSession TryConnectDarkMoon(Process candidate) => TryConnectGame(candidate, false, true);

        internal static DosBoxEobSession TryConnectMm3(Process candidate) => TryConnectGame(candidate, false, mm3: true);

        private static DosBoxEobSession TryConnectGame(Process candidate, bool aesop, bool darkMoon = false, bool mm3 = false)
        {
            if (!Environment.Is64BitProcess)
                return null;
            IntPtr window;
            try { window = candidate.MainWindowHandle; }
            catch (InvalidOperationException) { return null; }
            catch (System.ComponentModel.Win32Exception) { return null; }
            if (!HasGameCaption(window, aesop, darkMoon, mm3))
                return null;

            var handle = OpenProcess(QueryAndRead, false, candidate.Id);
            try
            {
                if (handle.IsInvalid)
                    return null;

                long segment = FindDataSegment(handle, aesop, darkMoon, mm3, out var layout, out bool mm3German);
                if (segment == 0)
                    return null;

                var session = new DosBoxEobSession(handle, window, segment, layout, mm3, mm3German);
                handle = null;
                return session;
            }
            finally { handle?.Dispose(); }
        }

        private static bool HasGameCaption(IntPtr window, bool aesop, bool darkMoon = false, bool mm3 = false)
        {
            var title = new StringBuilder(256);
            return window != IntPtr.Zero && GetWindowText(window, title, title.Capacity) > 0
                && (mm3 ? Mm3Caption : aesop ? AesopCaption : darkMoon ? DarkMoonCaption : EobCaption).IsMatch(title.ToString());
        }

        private static long FindDataSegment(SafeProcessHandle process, bool aesop, bool darkMoon, bool mm3, out DosEobLayout foundLayout, out bool mm3German)
        {
            foundLayout = null;
            mm3German = false;
            long cursor = 0;
            long found = 0;
            var infoSize = new UIntPtr((uint)Marshal.SizeOf(typeof(MemoryRegion)));
            while (VirtualQueryEx(process, new IntPtr(cursor), out var region, infoSize) != UIntPtr.Zero)
            {
                long start = region.BaseAddress.ToInt64();
                long length = (long)region.RegionSize.ToUInt64();
                long next = start + length;
                if (next <= cursor)
                    break;
                cursor = next;
                if (region.State != 0x1000 || region.Type != 0x20000
                    || (region.Protect != 4 && region.Protect != 8) || length < 0x30000 || length > MaxGuestRegionSize)
                    continue;

                if (aesop && length < AesopLiveMap.GuestMemorySize)
                    continue;
                var bytes = new byte[aesop ? AesopLiveMap.GuestMemorySize : (int)length];
                if (!Read(process, start, bytes))
                    continue;
                if (aesop)
                {
                    if (!AesopLiveMap.IsGameImage(bytes) || !AesopLiveMap.TryRead(bytes, out _, out _))
                        continue;
                    if (found != 0)
                        return 0;
                    found = start;
                    continue;
                }
                if (mm3)
                {
                    foreach (bool german in new[] { false, true })
                    {
                        byte[] signature = german ? Mm3DosMap.GermanSignature : Mm3DosMap.Signature;
                        for (int offset = 0; (offset = Extended.EmulatorSupport.FindBytes(bytes, bytes.Length, signature, offset)) >= 0; offset++)
                        {
                            if (!Mm3DosMap.TryDecode(bytes, out _, out _, offset, german))
                                continue;
                            if (found != 0)
                                return 0;
                            found = start + offset;
                            mm3German = german;
                        }
                    }
                    continue;
                }
                foreach (var layout in darkMoon ? DarkMoonLayouts : Layouts)
                {
                    for (int offset = 0; (offset = Extended.EmulatorSupport.FindBytes(bytes, bytes.Length, layout.Signature, offset)) >= 0; offset++)
                    {
                        long segment = start + offset + layout.DataSegmentFromSignature;
                        var name = new byte[layout.SaveSignature.Length];
                        if (!Read(process, segment + layout.SaveNameOffset, name) || Encoding.ASCII.GetString(name) != layout.SaveSignature)
                            continue;
                        var snapshot = new byte[DosEobSnapshot.DataSegmentSize];
                        if (!Read(process, segment, snapshot) || !DosEobSnapshot.TryRead(snapshot, layout, out var decoded)
                            || decoded.ReadParty().Length == 0)
                            continue;
                        if (found != 0)
                            return 0;
                        found = segment;
                        foundLayout = layout;
                    }
                }
            }

            return found;
        }

        public bool TryRead(out DungeonPosition position)
        {
            position = null;
            if (mm3Snapshot != null)
                return TryReadMap(out position, out _);
            if (aesopGuest != null)
                return HasGameCaption(window, true) && Read(process, dataSegment, aesopGuest)
                    && AesopLiveMap.TryFindObjectTable(aesopGuest, out aesopObjects)
                    && AesopLiveMap.TryRead(aesopGuest, out position, out aesopMap);
            var bytes = new byte[DosEobSnapshot.DataSegmentSize];
            latest = null;
            if (!HasGameCaption(window, false, layout.DarkMoon) || !Read(process, dataSegment, bytes)
                || !DosEobSnapshot.TryRead(bytes, layout, out latest))
                return false;

            position = latest.Position;
            return true;
        }

        public bool TryReadMap(out DungeonPosition position, out DungeonGeometry geometry)
        {
            geometry = null;
            position = null;
            if (mm3Snapshot != null)
                return HasGameCaption(window, false, mm3: true) && Read(process, dataSegment, mm3Snapshot)
                    && Mm3DosMap.TryDecode(mm3Snapshot, out position, out geometry, german: mm3German);
            if (!TryRead(out position))
                return false;
            geometry = aesopGuest == null ? latest.ReadGeometry()
                : AesopSaveMap.DecodeWalls(aesopGuest, aesopMap, aesopObjects, position.Level);
            return true;
        }

        public EobCharacter[] ReadParty() => aesopGuest == null ? latest?.ReadParty() : AesopParty.Read(aesopGuest);

        public EobPartyDetails ReadPartyDetails(EobCharacter character)
        {
            if (aesopGuest != null)
                return AesopParty.ReadInventory(aesopGuest, aesopObjects, character);
            if (character == null || latest == null || !HasGameCaption(window, false, layout.DarkMoon))
                return null;

            var names = new byte[layout.ItemNameCount * DosEobSnapshot.ItemNameSize];
            return latest.ReadPartyDetails(character, Read(process, dataSegment + layout.ItemNamesOffset, names) ? names : null);
        }
        public EobEncounter[] ReadEncounters(DungeonPosition position, DungeonGeometry geometry) =>
            aesopGuest != null ? AesopEncounters.Read(aesopGuest, aesopObjects, aesopMap, position)
                : latest != null && geometry != null ? latest.ReadEncounters(geometry) : Array.Empty<EobEncounter>();

        public void Dispose() => process.Dispose();

        private static bool Read(SafeProcessHandle process, long address, byte[] buffer) =>
            ReadProcessMemory(process, new IntPtr(address), buffer, (UIntPtr)buffer.Length, out var bytes)
            && bytes.ToUInt64() == (ulong)buffer.Length;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryRegion
        {
            internal IntPtr BaseAddress;
            internal IntPtr AllocationBase;
            internal uint AllocationProtect;
            internal UIntPtr RegionSize;
            internal uint State;
            internal uint Protect;
            internal uint Type;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeProcessHandle OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern UIntPtr VirtualQueryEx(SafeProcessHandle process, IntPtr address,
            out MemoryRegion region, UIntPtr length);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address,
            [Out] byte[] buffer, UIntPtr size, out UIntPtr bytesRead);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder caption, int capacity);
    }
}
