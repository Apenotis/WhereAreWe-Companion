#nullable enable
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed class XeenSession(SafeProcessHandle handle, long imageBase) : IEobLiveSession
{
    internal const int CloudsideSurface = 512;
    internal const int DarksideSurface = 513;
    internal const int MapLimit = DarksideSurface;
    internal const int SurfaceWidth = 96;
    internal const int SurfaceHeight = 64;

    internal static bool IsSurface(int level) => level is CloudsideSurface or DarksideSurface;
    internal static int SurfaceBlock(int sector, int block)
    {
        int index = (sector - 1) % 256;
        return (index % 4 * 16 + block / 32) * SurfaceWidth + index / 4 * 16 + block % 32;
    }

    internal const int RowSize = 3816;
    internal const int Header = 3072;
    internal const int RuntimeId = 3808;
    internal const int VisitFlags = 3536;
    private const string SupportedHash = "9ACC778864AC4964F2366A7B501DF3DED8D8C340A786DAF0FE40116FE3C688B6";
    private static readonly Dictionary<(string Path, long Length, long Modified), bool> fingerprints = new();

    internal static XeenSession? TryConnect(Process process)
    {
        try
        {
            if (!process.MainWindowTitle.Contains("World of Xeen", StringComparison.OrdinalIgnoreCase))
                return null;
            using var module = process.MainModule;
            if (module == null)
                return null;
            var file = new FileInfo(module.FileName);
            var key = (file.FullName, file.Length, file.LastWriteTimeUtc.Ticks);
            lock (fingerprints)
            {
                if (!fingerprints.TryGetValue(key, out bool supported))
                {
                    using var stream = file.OpenRead();
                    supported = Convert.ToHexString(SHA256.HashData(stream)) == SupportedHash;
                    fingerprints[key] = supported;
                }
                if (!supported)
                    return null;
            }

            var handle = OpenProcess(0x410, false, process.Id);
            if (!handle.IsInvalid)
                return new XeenSession(handle, module.BaseAddress.ToInt64());
            handle.Dispose();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        return null;
    }

    public bool TryRead(out DungeonPosition position) => TryReadMap(out position, out _);

    public bool TryReadMap(out DungeonPosition position, out DungeonGeometry geometry)
    {
        position = null!;
        geometry = null!;
        // The matching ScummVM x64 profile exposes the Xeen engine via two indirections.
        long reference = Pointer(imageBase + 0x6802c60);
        long engine = Pointer(reference);
        if (engine == 0)
            return false;
        long party = Pointer(engine + 0xe0);
        long files = Pointer(engine + 0xc0);
        long map = Pointer(engine + 0xd8);
        var partyState = new byte[12];
        var side = new byte[4];
        var count = new byte[4];
        var rows = new byte[RowSize * 9];
        if (party == 0 || files == 0 || map == 0
            || !Read(party + 0x478, partyState) || !Read(files, side)
            || !Read(party + 0x283c, count) || Int(count, 0) is < 1 or > 8 || !Read(map + 8, rows))
            return false;

        if (!DecodeMap(rows, Int(partyState, 8), Int(side, 0), BitConverter.ToInt16(partyState, 4),
            BitConverter.ToInt16(partyState, 6), Int(partyState, 0), out position, out geometry))
            return false;

        var verify = new byte[12];
        var verifySide = new byte[4];
        var verifyRows = new byte[rows.Length];
        if (Pointer(reference) == engine && Pointer(engine + 0xe0) == party && Pointer(engine + 0xc0) == files
            && Pointer(engine + 0xd8) == map && Read(party + 0x478, verify)
            && partyState.AsSpan().SequenceEqual(verify) && Read(files, verifySide) && side.AsSpan().SequenceEqual(verifySide)
            && Read(map + 8, verifyRows))
        {
            for (int row = 0; row < 9; row++)
            {
                int offset = row * RowSize;
                if (!rows.AsSpan(offset + Header, 28).SequenceEqual(verifyRows.AsSpan(offset + Header, 28))
                    || Int(rows, offset + RuntimeId) != Int(verifyRows, offset + RuntimeId))
                    return false;
            }
            return true;
        }
        return false;
    }

    internal static bool DecodeMap(byte[] rows, int id, int side, int x, int y, int facing,
        out DungeonPosition position, out DungeonGeometry geometry, bool nativeVisitsAreCurrent = true, bool confirmPartyVisit = false)
    {
        position = null!;
        geometry = null!;
        if (rows.Length != RowSize * 9 || id is < 1 or > 255 || side is < 0 or > 1
            || Int(rows, Header) != id || Int(rows, RuntimeId) != id)
            return false;

        // The first cached row is the southwest quadrant. Xeen's Y grows northwards.
        bool outdoor = (Int(rows, Header + 24) & 0x8000) != 0;
        int north = outdoor ? 0 : Int(rows, Header + 4);
        int east = outdoor ? 0 : Int(rows, Header + 8);
        int width = east == 0 ? 16 : 32;
        int height = north == 0 ? 16 : 32;
        if (x < 0 || x >= width || y < 0 || y >= height
            || !DungeonPosition.TryDecode(id + 256 * side, (height - 1 - y) * 32 + x, facing, out position, MapLimit))
            return false;

        int eastRow = east == 0 ? -1 : FindRow(rows, east);
        int northRow = north == 0 ? -1 : FindRow(rows, north);
        if ((east != 0 && eastRow < 0) || (north != 0 && northRow < 0))
            return false;
        int northeastRow = -1;
        if (eastRow >= 0 && northRow >= 0)
        {
            int fromEast = Int(rows, eastRow + Header + 4);
            int fromNorth = Int(rows, northRow + Header + 8);
            if (fromEast != 0 && fromNorth != 0 && fromEast != fromNorth)
                return false;
            northeastRow = FindRow(rows, fromEast == 0 ? fromNorth : fromEast);
            if (northeastRow < 0)
                return false;
        }

        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[0] = 1;
        int[] quadrants = [0, eastRow, northRow, northeastRow];
        for (int quadrant = 0; quadrant < quadrants.Length; quadrant++)
        {
            int row = quadrants[quadrant];
            if (row < 0)
                continue;
            for (int tile = 0; tile < 256; tile++)
            {
                int block = (height - 1 - (tile / 16 + quadrant / 2 * 16)) * 32 + tile % 16 + quadrant % 2 * 16;
                if (rows[row + VisitFlags + tile] != 0)
                    blocks[block * 12 + 8] = 2;
                if (outdoor)
                    continue;

                int appearance = row + tile * 4;
                byte low = rows[appearance];
                byte high = rows[appearance + 1];
                // The WPF geometry expects edges on the opposite face of the adjacent cell.
                blocks[((block + 992) % 1024) * 12 + 2] = Wall(high >> 4);
                blocks[((block + 1) % 1024) * 12 + 3] = Wall(high & 15);
                blocks[((block + 32) % 1024) * 12] = Wall(low >> 4);
                blocks[((block + 1023) % 1024) * 12 + 1] = Wall(low & 15);
            }
        }
        // DOS Xeen records explored bits even when the party cannot display its automap.
        // Confirm that raw grid against the live party tile before replacing tracked visits.
        if (confirmPartyVisit && (blocks[position.Block * 12 + 8] & 2) != 0)
            nativeVisitsAreCurrent = true;

        if (outdoor && id <= 24)
        {
            int world = side == 0 ? CloudsideSurface : DarksideSurface;
            int sector = id + 256 * side;
            var visited = new HashSet<int>();
            for (int block = 0; block < 16 * 32; block++)
                if ((blocks[block * 12 + 8] & 2) != 0)
                    visited.Add(SurfaceBlock(sector, block));
            DungeonPosition.TryDecode(world, SurfaceBlock(sector, position.Block), facing,
                out position, MapLimit, SurfaceWidth * SurfaceHeight);
            geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true) { SurfaceVisited = visited, NativeVisitsAreCurrent = nativeVisitsAreCurrent };
        }
        else
            geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true) { NativeVisitsAreCurrent = nativeVisitsAreCurrent };
        return true;
    }

    private static int FindRow(byte[] rows, int id)
    {
        if (id is < 1 or > 255)
            return -1;
        for (int offset = 0; offset < rows.Length; offset += RowSize)
            if (Int(rows, offset + Header) == id && Int(rows, offset + RuntimeId) == id)
                return offset;
        return -1;
    }

    private static byte Wall(int appearance) => appearance is 0 or 1 or 2 or 3 or 6 ? (byte)0 : (byte)1;

    private static int Int(byte[] bytes, int offset) => BitConverter.ToInt32(bytes, offset);

    private long Pointer(long address)
    {
        var bytes = new byte[8];
        return Read(address, bytes) ? BitConverter.ToInt64(bytes) : 0;
    }

    private bool Read(long address, byte[] bytes) => address > 0
        && ReadProcessMemory(handle, (IntPtr)address, bytes, (nuint)bytes.Length, out nuint count)
        && count == (nuint)bytes.Length;

    public void Dispose() => handle.Dispose();

    public EobCharacter[] ReadParty() => [];
    public EobPartyDetails ReadPartyDetails(EobCharacter character) => new();
    public EobEncounter[] ReadEncounters(DungeonPosition position, DungeonGeometry geometry) => [];

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(int access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address, [Out] byte[] data,
        nuint length, out nuint read);
}
