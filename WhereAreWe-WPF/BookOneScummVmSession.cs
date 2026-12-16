#nullable enable
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// Stock ScummVM 2026.4.0 Windows x64 only. No injection, no emulator changes.
// Addresses are tied to the executable hash and the MM1 Maps/Map layout.
internal sealed class BookOneScummVmSession : IEobLiveSession
{
    private const string ImageHash = "9ACC778864AC4964F2366A7B501DF3DED8D8C340A786DAF0FE40116FE3C688B6";
    private const long MapsSlot = 0x7581700, FirstMapVtable = 0x69c5940;
    private const long EngineSlot = 0x7581610, EngineVtable = 0x69cf930;
    private const int NativeMaps = 56, SupportedMaps = BookOneDosMap.MapLimit, Tiles = 256;
    private static readonly ConcurrentDictionary<(string Path, long Size, DateTime Write), bool> Verified = new();
    private readonly SafeProcessHandle handle;
    private readonly long image;
    private readonly byte[] address = new byte[8], before = new byte[0x78], after = new byte[0x78],
        mapArray = new byte[NativeMaps * 8], mapBytes = new byte[0x78 + 3 * Tiles], scratch = new byte[BookOneDosMap.SnapshotSize],
        rawVisits = new byte[NativeMaps * Tiles], engineFields = new byte[0x90];
    private readonly byte[] visits = new byte[SupportedMaps * Tiles];
    private byte[]? lastVisits, pendingRewind;
    public string ProcessKey { get; }
    internal BookOneScummGameData? GameData { get; private set; }
    internal bool Rewound { get; private set; }
    internal bool HoldPreviousMap => Environment.TickCount64 < holdPreviousMapUntil;
    private long holdPreviousMapUntil;
    internal Dictionary<int, int[]> VisitedAreas { get; private set; } = new();
    private readonly Dictionary<string, (long Length, DateTime Write)> writes = new(StringComparer.OrdinalIgnoreCase);
    private long nextWriteScan;
    private DateTime startedAt;
    private int? lastMenuSlot;
    private int? pendingMenuSlot;
    private long pendingMenuUntil;
    private int? lastNativeAutosaveTime;
    private bool initialSlotChecked;
    private DateTime? manualMenuOpened;
    private long pendingManualUntil;
    private string? loadedKey, savedKey;
    internal string? TakeLoadedKey() { string? key = loadedKey; loadedKey = null; return key; }
    internal string? TakeSavedKey() { string? key = savedKey; savedKey = null; return key; }

    internal IntPtr OverlayWindow { get; }
    internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);

    [DllImport("kernel32.dll")]
    private static extern uint GetProcessId(SafeProcessHandle process);

    private BookOneScummVmSession(SafeProcessHandle handle, long image, string processKey, IntPtr window) =>
        (this.handle, this.image, ProcessKey, OverlayWindow) = (handle, image, processKey, window);

    internal static BookOneScummVmSession? TryConnect(Process p)
    {
        try
        {
            if (!Environment.Is64BitProcess || p.ProcessName != "scummvm" ||
                p.MainWindowTitle is not ("Might and Magic: Book One - Secret of the Inner Sanctum (DOS/English)" or
                    "Might and Magic: Book One - Secret of the Inner Sanctum - Enhanced (DOS/English)") ||
                p.MainModule is not { ModuleMemorySize: 215367680 } m)
                return null;
            var info = new FileInfo(m.FileName);
            if (!Verified.GetOrAdd((info.FullName, info.Length, info.LastWriteTimeUtc), key =>
            {
                using var f = File.OpenRead(key.Path);
                return Convert.ToHexString(SHA256.HashData(f)) == ImageHash;
            })) return null;
            var h = OpenProcess(0x410, false, p.Id);
            if (h.IsInvalid) { h.Dispose(); return null; }
            var connection = new BookOneScummVmSession(h, m.BaseAddress.ToInt64(), $"scumm-mm1:{p.Id}:{p.StartTime.ToUniversalTime().Ticks}", p.MainWindowHandle);
            connection.startedAt = p.StartTime.ToUniversalTime();
            if (connection.TargetName() is { } target)
                connection.GameData = BookOneScummGameData.Resolve(h, target);
            connection.ReadWriteJournal(null);
            if (connection.TryReadMap(out _, out _)) return connection;
            connection.Dispose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException) { }
        return null;
    }

    private static int Dword(ReadOnlySpan<byte> b, int i) => BinaryPrimitives.ReadInt32LittleEndian(b[i..]);
    private static int Word(ReadOnlySpan<byte> b, int i) => BinaryPrimitives.ReadUInt16LittleEndian(b[i..]);
    private static long Ptr(ReadOnlySpan<byte> b, int i) => BinaryPrimitives.ReadInt64LittleEndian(b[i..]);
    private bool Read(long ptr, byte[] result) => ptr is >= 0x10000 and < (1L << 47) &&
        ReadProcessMemory(handle, (IntPtr)ptr, result, (nuint)result.Length, out nuint n) && n == (nuint)result.Length;

    private string? TargetName()
    {
        var objectHead = new byte[0x48];
        if (!Read(image + EngineSlot, address) || !Read(Ptr(address, 0), objectHead) ||
            Ptr(objectHead, 0) != image + EngineVtable) return null;
        int length = Dword(objectHead, 0x38);
        if (length is < 1 or > 64) return null;
        var bytes = new byte[length + 1];
        if (!Read(Ptr(objectHead, 0x40), bytes) || bytes[length] != 0) return null;
        string target = Encoding.ASCII.GetString(bytes, 0, length);
        return target.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') &&
            !target.StartsWith('.') && !target.Contains("..", StringComparison.Ordinal) ? target : null;
    }

    public bool TryReadMap(out DungeonPosition position, out DungeonGeometry geometry)
    {
        Rewound = false;
        position = null!;
        geometry = null!;
        if (!Read(image + MapsSlot, address)) return false;
        long maps = Ptr(address, 0);
        if (!Read(maps, before) || Dword(before, 4) != NativeMaps) return false;
        int idx = Dword(before, 0x48), x = Word(before, 0x4c), y = Word(before, 0x4e), face = Dword(before, 0x68);
        if (idx is < 0 or >= SupportedMaps || x >= 16 || y >= 16 ||
            face is not (0xc0 or 0x30 or 0x0c or 3) || Dword(before, 0x50) != y * 16 + x ||
            before[0x12] is < 1 or > 3 || !Read(Ptr(before, 8), mapArray)) return false;
        if (Ptr(mapArray, idx * 8) != Ptr(before, 0x58)) return false;

        for (int i = 0; i < NativeMaps; i++)
        {
            if (!Read(Ptr(mapArray, i * 8), mapBytes) || Dword(mapBytes, 0x5c) != i)
                return false;
            long vtable = Ptr(mapBytes, 0) - image;
            if (vtable != FirstMapVtable + i * 0x40) return false;
            ReadOnlySpan<byte> mask = mapBytes.AsSpan(0x78 + Tiles * 2, Tiles);
            if (mask.ContainsAnyExceptInRange((byte)0, (byte)4)) return false;
            mask.CopyTo(rawVisits.AsSpan(i * Tiles));
            if (i == SupportedMaps) continue; // ScummVM-specific extra map
            for (int t = 0; t < Tiles; t++) visits[i * Tiles + t] = mask[t] == 0 ? (byte)0 : (byte)1;
            if (i != idx) continue;
            if (Word(mapBytes, 0x58) != Word(before, 0x10)) return false;
            mapBytes.AsSpan(0x78, Tiles * 2).CopyTo(scratch.AsSpan(BookOneDosMap.Lead + 353));
        }
        if (!Read(maps, after) || !before.AsSpan().SequenceEqual(after) ||
            !Read(image + MapsSlot, address) || Ptr(address, 0) != maps)
            return false;
        scratch[0] = (byte)(idx * 2);
        BookOneDosMap.Signature.CopyTo(scratch, BookOneDosMap.Lead);
        scratch[BookOneDosMap.Lead + 39] = 1; // running ScummVM view, not a decoded DOS party
        scratch[BookOneDosMap.Lead + 159] = (byte)x;
        scratch[BookOneDosMap.Lead + 160] = (byte)y;
        scratch[BookOneDosMap.Lead + 164] = (byte)face;
        if (!BookOneDosMap.TryDecode(scratch, out position, out var decoded, GameData?.Signs))
            return false;
        bool changed = lastVisits == null || !visits.AsSpan().SequenceEqual(lastVisits);
        if (changed)
        {
            bool shrank = false;
            if (lastVisits != null)
                for (int i = 0; i < visits.Length; i++)
                    if (lastVisits[i] != 0 && visits[i] == 0) { shrank = true; break; }
            // Loading can overwrite individual map masks during a single read.
            // A shrinking snapshot must repeat before changing the Mapper.
            if (shrank && (pendingRewind == null || !visits.AsSpan().SequenceEqual(pendingRewind)))
            {
                pendingRewind = visits.ToArray();
                return false;
            }
            Rewound = shrank;
            pendingRewind = null;
            lastVisits = visits.ToArray();
            var visited = new Dictionary<int, int[]>();
            for (int i = 0; i < SupportedMaps; i++)
            {
                int offset = i * Tiles;
                var tiles = Enumerable.Range(0, Tiles).Where(t => visits[offset + t] != 0)
                    .Select(t => (15 - t / 16) * 32 + t % 16).ToArray();
                if (tiles.Length != 0) visited.Add(i + 1, tiles);
            }
            VisitedAreas = visited;
        }
        else pendingRewind = null;
        InspectCheckpoint(Word(before, 0x10), before[0x12], x, y, face);
        geometry = decoded.WithNativeVisits(VisitedAreas.GetValueOrDefault(idx + 1) ?? []);
        // The native map can be mid-transition for one poll, e.g. after a portal.
        // Hold the last verified frame briefly without accepting an inconsistent sample.
        holdPreviousMapUntil = Environment.TickCount64 + 750;
        return true;
    }

    private void InspectCheckpoint(int id, int section, int x, int y, int facing)
    {
        if (GameData?.SaveFolder is not { } folder || !Read(image + EngineSlot, address) ||
            !Read(Ptr(address, 0), engineFields) || Ptr(engineFields, 0) != image + EngineVtable) return;
        int menuSlot = Dword(engineFields, 0x88);
        if (Dword(engineFields, 0x70) != 0)
        {
            if (manualMenuOpened == null)
            {
                // Capture the baseline before the chooser can write a new revision.
                ReadWriteJournal(null);
                manualMenuOpened = DateTime.UtcNow;
                pendingManualUntil = 0;
            }
            if (menuSlot == -1)
            {
                lastMenuSlot = -1;
                pendingMenuSlot = null;
            }
            return; // still in the chooser
        }
        bool Match(string file, DateTime? notAfter, out string? key)
        {
            key = null;
            if (BookOneScummCheckpoint.Read(file, notAfter) is not { } candidate ||
                !candidate.Matches(id, section, x, y, facing, rawVisits)) return false;
            key = candidate.Key;
            return true;
        }
        bool menuChanged = lastMenuSlot.HasValue && lastMenuSlot.Value != menuSlot && menuSlot is >= 0 and <= 999;
        if (menuChanged)
        {
            pendingMenuSlot = menuSlot;
            pendingMenuUntil = Environment.TickCount64 + 1500;
        }
        if (pendingMenuSlot != menuSlot || Environment.TickCount64 > pendingMenuUntil)
            pendingMenuSlot = null;
        bool startup = !initialSlotChecked && DateTime.UtcNow - startedAt < TimeSpan.FromSeconds(15);
        int? chosen = pendingMenuSlot ?? (startup ? GameData.StartupSlot : null);
        initialSlotChecked = true;
        lastMenuSlot = menuSlot;
        if (chosen is int slot)
        {
            string file = Path.Combine(folder, FormattableString.Invariant($"{GameData.Target}.{slot:000}"));
            if (Match(file, pendingMenuSlot == null ? startedAt : null, out var key))
            {
                loadedKey = key;
                pendingMenuSlot = null;
            }
        }
        if (manualMenuOpened != null && pendingManualUntil == 0)
            pendingManualUntil = Environment.TickCount64 + 2500;
        if (menuChanged || loadedKey != null || Rewound || Environment.TickCount64 > pendingManualUntil)
        {
            manualMenuOpened = null;
            pendingManualUntil = 0;
        }
        int autosaveTime = Dword(engineFields, 0x84);
        bool newAutosave = lastNativeAutosaveTime.HasValue && autosaveTime != lastNativeAutosaveTime.Value;
        lastNativeAutosaveTime = autosaveTime;
        if (newAutosave) pendingAutosaveUntil = Environment.TickCount64 + 4000;
        ReadWriteJournal(file =>
        {
            bool autoSlot = Path.GetExtension(file) == ".000";
            bool candidate = autoSlot ? Environment.TickCount64 <= pendingAutosaveUntil :
                manualMenuOpened is { } opened && Environment.TickCount64 <= pendingManualUntil &&
                File.GetLastWriteTimeUtc(file) >= opened;
            if (!candidate || !Match(file, null, out var key)) return null;
            if (!autoSlot)
            {
                manualMenuOpened = null;
                pendingManualUntil = 0;
            }
            return key;
        });
    }

    private long pendingAutosaveUntil;

    private void ReadWriteJournal(Func<string, string?>? verify)
    {
        if (GameData?.SaveFolder is not { } folder || verify != null && Environment.TickCount64 < nextWriteScan) return;
        try
        {
            var changed = new List<string>();
            foreach (string file in Directory.EnumerateFiles(folder, GameData.Target + ".???"))
            {
                string ext = Path.GetExtension(file);
                if (ext.Length != 4 || !ext[1..].All(char.IsAsciiDigit)) continue;
                var info = new FileInfo(file);
                var stamp = (info.Length, info.LastWriteTimeUtc);
                if (verify != null && (!writes.TryGetValue(file, out var prior) || prior != stamp) &&
                    DateTime.UtcNow - stamp.LastWriteTimeUtc is { TotalSeconds: >= 0 and < 4 }) changed.Add(file);
                writes[file] = stamp;
            }
            if (verify != null && changed.Count == 1)
            {
                // Multiple simultaneous emulator instances sharing a save folder
                // are ambiguous. Do not bind a note to one of their writes.
                var processes = Process.GetProcessesByName("scummvm");
                try { if (processes.Length == 1 && verify(changed[0]) is { } key) savedKey = key; }
                finally { foreach (var proc in processes) proc.Dispose(); }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        finally { nextWriteScan = Environment.TickCount64 + 750; }
    }

    public bool TryRead(out DungeonPosition position) => TryReadMap(out position, out _);
    public EobCharacter[] ReadParty() => [];
    public EobPartyDetails ReadPartyDetails(EobCharacter character) => null!;
    public EobEncounter[] ReadEncounters(DungeonPosition position, DungeonGeometry geometry) => [];
    public void Dispose() => handle.Dispose();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(SafeProcessHandle h, IntPtr address, [Out] byte[] bytes, nuint count, out nuint read);
}
