#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// CD04 DOS releases. The original executable's save writer copies the party
// block directly and gathers each block's four walls and exploration byte.
internal sealed class LandsOfLoreDosBoxLive : IDisposable
{
    private static readonly Regex Caption = new(
        @"\bProgram:\s+(?:LOLCD|MAINW?|LANDS)(?:\.EXE)?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static ReadOnlySpan<byte> RuntimeSignature => "Borland C++ - Copyright 1991 Borland Intl."u8;
    private static ReadOnlySpan<byte> FileSignature => "_SAVE%03d.DAT\0"u8;
    private static readonly byte[] Startup = Convert.FromHexString("2E89169102B430CD218B2E02008B1E2C00");
    private const int Blocks = 1024;
    private const int Stride = 10;
    private const int TileLead = 0x233;
    private const int SnapshotSize = TileLead + Blocks * Stride;
    private const int GuestSearchLength = 0x200000;
    private const int SearchBudget = 32 * 1024 * 1024;
    private const uint QueryAndRead = 0x0410;

    private readonly SafeProcessHandle handle;
    private readonly IntPtr window;
    private readonly long snapshotAddress;
    private readonly bool inventoryLayout;
    internal bool UsesAdjacentGameFolder { get; }
    private readonly byte[] invCarried=new byte[100],invCarriedAgain=new byte[100],invActors=new byte[4*130],
        invObjects=new byte[400*16],invPose=new byte[22],invPoseAgain=new byte[22];
    private readonly byte[] data = new byte[SnapshotSize];
    private readonly byte[] positionAgain = new byte[22];

    private LandsOfLoreDosBoxLive(SafeProcessHandle handle, IntPtr window, long address,bool inventoryLayout,bool adjacentRoot)
    {
        this.handle = handle;
        this.window = window;
        snapshotAddress = address;
        this.inventoryLayout=inventoryLayout;
        UsesAdjacentGameFolder=adjacentRoot;
    }

    internal static LandsOfLoreDosBoxLive? Connect(string root,int? processId=null)
    {
        if (!Environment.Is64BitProcess || !LandsOfLoreSave.HasData(root))
            return null;

        var processes = Process.GetProcessesByName("dosbox");
        LandsOfLoreDosBoxLive? found = null;
        try
        {
            foreach (var proc in processes)
            {
                if (processId.HasValue && proc.Id!=processId.Value) continue;
                IntPtr window;
                try { window = proc.MainWindowHandle; }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { continue; }
                if (!HasCaption(window))
                    continue;

                SafeProcessHandle? handle = OpenProcess(QueryAndRead, false, proc.Id);
                try
                {
                    if (handle.IsInvalid)
                        continue;
                    long address = FindSnapshot(handle,out bool inventoryLayout);
                    if (address == 0)
                        continue;
                    if (found != null)
                    {
                        found.Dispose(); // The source is ambiguous.
                        return null;
                    }
                    string? directory;
                    try { directory = Path.GetDirectoryName(proc.MainModule?.FileName); }
                    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { directory = null; }
                    string fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
                    bool adjacentRoot = directory != null && fullRoot.Equals(Path.GetDirectoryName(directory),StringComparison.OrdinalIgnoreCase);
                    found = new LandsOfLoreDosBoxLive(handle, window, address,inventoryLayout,adjacentRoot);
                    handle = null;
                }
                finally { handle?.Dispose(); }
            }
            return found;
        }
        finally
        {
            foreach (var proc in processes) proc.Dispose();
        }
    }

    internal static bool HasCaption(IntPtr window)
    {
        if (window == IntPtr.Zero)
            return false;
        var title = new StringBuilder(256);
        return GetWindowText(window, title, title.Capacity) > 0 && Caption.IsMatch(title.ToString());
    }

    private static long FindSnapshot(SafeProcessHandle handle,out bool inventoryLayout)
    {
        inventoryLayout=false;
        long cursor = 0;
        long found = 0;
        int remaining = SearchBudget;
        var infoSize = (UIntPtr)Marshal.SizeOf<MemoryRegion>();
        while (remaining > 0 && VirtualQueryEx(handle, new IntPtr(cursor), out var region, infoSize) != UIntPtr.Zero)
        {
            long start = region.BaseAddress.ToInt64();
            long length = (long)region.RegionSize.ToUInt64();
            long next = start + length;
            if (next <= cursor)
                break;
            cursor = next;
            if (region.State != 0x1000 || region.Type != 0x20000
                || (region.Protect != 4 && region.Protect != 8) || length < 0x30000 || length > 64 * 1024 * 1024)
                continue;

            int count = (int)Math.Min(Math.Min(length, GuestSearchLength), remaining);
            remaining -= count;
            var bytes = new byte[count];
            if (!Read(handle, start, bytes))
                continue;
            for (int offset = 0; offset < count;)
            {
                int i = bytes.AsSpan(offset).IndexOf(FileSignature);
                if (i < 0) break;
                int ds = offset + i - 0x11e4;
                offset += i + 1;
                if (ds < 0 || !bytes.AsSpan(ds + 4).StartsWith(RuntimeSignature)
                    || !bytes.AsSpan(ds + 0xf58).StartsWith("CD04\0"u8)
                    || !bytes.AsSpan(ds + 0xf6a).StartsWith("CD04\0"u8))
                    continue;

                int core = FindLayout(bytes, ds);
                if (core == 0 || core > count - SnapshotSize ||
                    !TryDecode(bytes.AsSpan(core, SnapshotSize), out _))
                    continue;
                if (found != 0)
                    return 0;
                found = start + core;
                inventoryLayout=core-ds==0x7fd0 && core>=0xc573; // native CD MAIN layout
            }
        }
        return found;
    }

    private static int FindLayout(byte[] bytes, int ds)
    {
        // Confirm the executable's startup code relative to its data segment.
        // MAIN and MAINW have identical markers in their data, but different
        // code sizes and offsets for the map and party block.
        int regularStartup = ds - 0x2e2d0 + 3;
        int windowsStartup = ds - 0x2dd70 + 3;
        bool regular = regularStartup >= 0 && bytes.AsSpan(regularStartup).StartsWith(Startup);
        bool windows = windowsStartup >= 0 && bytes.AsSpan(windowsStartup).StartsWith(Startup);
        return regular == windows ? 0 : ds + (regular ? 0x7fd0 : 0x7ec2);
    }

    internal bool HasGameWindow => !handle.IsClosed && HasCaption(window);
    internal IntPtr OverlayWindow => HasGameWindow && GetWindowThreadProcessId(window, out uint pid) != 0 &&
        pid == GetProcessId(handle) ? window : IntPtr.Zero;

    [DllImport("kernel32.dll")] private static extern uint GetProcessId(SafeProcessHandle process);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    internal bool TryRead(out LandsOfLoreLiveFrame? frame)
    {
        frame = null;
        return HasCaption(window) && Read(handle, snapshotAddress, data)
            && Read(handle, snapshotAddress, positionAgain)
            && data.AsSpan(0, positionAgain.Length).SequenceEqual(positionAgain)
            && TryDecode(data, out frame);
    }


    private readonly byte[] questFlags=new byte[LandsOfLoreHelpProgress.BytesNeeded],questFlagsAgain=new byte[LandsOfLoreHelpProgress.BytesNeeded];
    internal LoreHelpProgress ReadHelpProgress(LandsOfLoreLiveFrame? frame=null)
    {
        // Only the confirmed native CD MAIN profile shares this global table
        // with the stock save serializer. MAINW is not assumed to be the same.
        if(!inventoryLayout || !HasGameWindow || !Read(handle,snapshotAddress,invPose) ||
           invPose[21] is <1 or >29 || !Read(handle,snapshotAddress+124,questFlags) ||
           !Read(handle,snapshotAddress+124,questFlagsAgain) || !questFlags.AsSpan().SequenceEqual(questFlagsAgain) ||
           !Read(handle,snapshotAddress,invPoseAgain) || !invPose.AsSpan().SequenceEqual(invPoseAgain))
            return LoreHelpProgress.None;
        var geometry=frame!=null && invPose[21]==frame.Area && BinaryPrimitives.ReadUInt16LittleEndian(invPose)==frame.Party
            ? LandsOfLoreHelpProgress.Geometry(frame.Area,frame.Walls,frame.Flags,frame.Party) : LoreHelpProgress.None;
        return LandsOfLoreHelpProgress.Decode(questFlags,geometry);
    }

    internal bool TryReadInventory(out int[] inventory)
    {
        inventory=[];
        if(!inventoryLayout || handle.IsClosed || !HasCaption(window))return false;
        const int chars=-0xac43, items=-0xc573, carried=22;
        return Read(handle,snapshotAddress,invPose)&&invPose[21] is >=1 and <=29 &&
            Read(handle,snapshotAddress+carried,invCarried)&&Read(handle,snapshotAddress+chars,invActors)&&
            Read(handle,snapshotAddress+items,invObjects)&&
            Read(handle,snapshotAddress+carried,invCarriedAgain)&&invCarried.AsSpan().SequenceEqual(invCarriedAgain)&&
            Read(handle,snapshotAddress,invPoseAgain)&&invPose.AsSpan().SequenceEqual(invPoseAgain)&&
            LandsOfLoreInventory.Decode(invCarried,invActors,invObjects,false,out inventory);
    }

    internal static bool TryDecode(ReadOnlySpan<byte> snapshot, out LandsOfLoreLiveFrame? frame)
    {
        frame = null;
        if (snapshot.Length != SnapshotSize)
            return false;
        int party = BinaryPrimitives.ReadUInt16LittleEndian(snapshot);
        int facing = BinaryPrimitives.ReadUInt16LittleEndian(snapshot[15..]);
        int level = snapshot[21];
        if (party >= Blocks || facing > 3 || level is < 1 or > 29)
            return false;
        byte firstWall = snapshot[TileLead];
        bool hasDifferentWall = false;
        for (int i = 0; i < Blocks && !hasDifferentWall; i++)
            for (int edge = 0; edge < 4; edge++)
                hasDifferentWall |= snapshot[TileLead + i * Stride + edge] != firstWall;
        if (!hasDifferentWall)
            return false; // Menu or loading, not a loaded map.

        var walls = new byte[Blocks * 4];
        var flags = new byte[Blocks];
        for (int i = 0; i < Blocks; i++)
        {
            snapshot.Slice(TileLead + i * Stride, 4).CopyTo(walls.AsSpan(i * 4));
            flags[i] = snapshot[TileLead + i * Stride + 9];
        }
        frame = new LandsOfLoreLiveFrame(level, party, (DungeonFacing)facing, walls, flags);
        return true;
    }

    public void Dispose() => handle.Dispose();

    private static bool Read(SafeProcessHandle handle, long address, byte[] bytes) =>
        ReadProcessMemory(handle, new IntPtr(address), bytes, (UIntPtr)bytes.Length, out var actual)
            && actual.ToUInt64() == (ulong)bytes.Length;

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
    private static extern UIntPtr VirtualQueryEx(SafeProcessHandle process, IntPtr address, out MemoryRegion region, UIntPtr length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address,
        [Out] byte[] buffer, UIntPtr size, out UIntPtr bytesRead);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder caption, int capacity);
}
