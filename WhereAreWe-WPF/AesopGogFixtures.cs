using System.Buffers.Binary;

namespace WhereAreWe.EyeOfTheBeholder;

// Verified against the GOG AESOP/32 live object table. John Miles' released
// RTOBJECT/RTRES describe objlist, HD_entry, and the instance header.
// Class categories below are from the installed EYE.RES name directory.
internal static class AesopGogFixtures
{
    internal const int WindowStart = 0x180000;
    internal const int WindowLength = 0x180000;
    private const int ObjectTable = 0x19a1c0 - WindowStart;
    private const int HeapBias = 0x20;
    private const int NativeSlots = 2048;
    private const int NoObject = 0xffff;
    private const int Size = 32, Cells = Size * Size, Stride = DungeonGeometry.BlockDataSize / Cells;

    private readonly record struct Fixture(int Class, int Block, int Faces, int State)
    {
        internal bool Disabled => (State & 0x8000) != 0;
    }

    internal static bool TryRead(ReadOnlySpan<byte> memory, int anchor, DungeonPosition expected, out DungeonGeometry geometry)
    {
        geometry = null;
        if (memory.Length != WindowLength || !Range(memory, anchor, AesopGogLiveMap.SnapshotSize) ||
            !AesopGogLiveMap.TryRead(memory[anchor..], out var position, out int mapOffset) ||
            position.Level != expected.Level || position.Block != expected.Block || position.Facing != expected.Facing)
            return false;

        // Validate the table against the position already established by the map reader.
        if (!TryResolve(memory, 0, out int kernel, out int kClass, out int kLength) ||
            kClass != 1382 || kLength < 247 ||
            kernel + 243 != anchor + AesopGogLiveMap.Anchor.Length)
            return false;

        int map = anchor + mapOffset;
        if (!Range(memory, map, Cells * 3))
            return false;
        var physical = memory.Slice(map, Cells);
        var heads = memory.Slice(map + Cells, Cells * 2);
        var fixtures = new List<Fixture>();
        Span<byte> seen = stackalloc byte[NativeSlots];
        seen.Clear();
        for (int tile = 0; tile < Cells; tile++)
        {
            int obj = U16(heads, tile * 2), prev = NoObject;
            while (obj != NoObject)
            {
                if ((uint)obj >= NativeSlots || seen[obj] != 0 ||
                    !TryResolve(memory, obj, out int data, out int kind, out int length) || length < 12 ||
                    memory[data + 2] != tile % Size || memory[data + 3] != tile / Size ||
                    memory[data + 4] != position.Level || U16(memory, data + 8) != prev)
                    return false;
                seen[obj] = 1;
                fixtures.Add(new Fixture(kind, tile, memory[data + 5] & 15, U16(memory, data + 10)));
                prev = obj;
                obj = U16(memory, data + 6);
            }
        }
        if (fixtures.Count == 0) return false;

        var walls = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        var wallFeatures = new DungeonWallFeature[Cells * 4];
        var floorFeatures = new DungeonTileFeature[Cells];
        flags[0] = 1;
        flags[2] = 8;
        flags[3] = 9;
        for (int tile = 0; tile < Cells; tile++)
        for (int direction = 0; direction < 4; direction++)
        {
            int adj = Neighbor(tile, direction);
            walls[tile * Stride + direction] = physical[tile] == 255 && adj >= 0 && physical[adj] == 255 ? (byte)0 : (byte)1;
        }

        // Do not announce a concealed door just because its secret handle is in a live list.
        var concealed = fixtures.Where(f => f.Class == 2271).Select(f => f.Block).ToHashSet();
        var centeredDoorAxes = new HashSet<int>();
        foreach (var f in fixtures)
        {
            if (!IsDoor(f.Class) || f.Faces is not (5 or 10))
                continue;
            int acceptedFaces = 0;
            for (int direction = 0; direction < 4; direction++)
            {
                if ((f.Faces & (1 << direction)) == 0) continue;
                int adj = Neighbor(f.Block, direction);
                if (adj < 0 || physical[f.Block] != 255 || physical[adj] != 255) continue;
                // Visible native door #1052 in the Tomb: 0x0000 closed, 0x0013 open.
                byte marker = concealed.Contains(f.Block) ? (byte)1 : (f.State & 0x7fff) == 0x13 ? (byte)3 : (byte)2;
                if (marker != 1) acceptedFaces++;
                walls[f.Block * Stride + direction] = marker;
                walls[adj * Stride + (direction ^ 2)] = marker;
            }
            if (acceptedFaces == 2) centeredDoorAxes.Add(f.Block * 2 + (f.Faces == 5 ? 0 : 1));
        }

        foreach (var f in fixtures)
        {
            if (f.Disabled) continue;
            var floor = FloorKind(f.Class);
            if (floor != DungeonTileFeature.None && f.Faces == 15 && physical[f.Block] == 255)
                floorFeatures[f.Block] = floor;
            var wall = WallKind(f.Class);
            // Positions below are from visible GOG originals. The three-state
            // mausoleum lever remains neutral in its explicitly seen middle pose.
            wall = (f.Class, f.State) switch
            {
                (2247, 0x0001) or (2259, 0x0002) or (2244 or 2250, 0x0001) => DungeonWallFeature.LeverOff,
                (2247 or 2259 or 2244 or 2250, 0x0010) or (2244 or 2250, 0x0000) => DungeonWallFeature.LeverOn,
                _ => wall
            };
            if (wall == DungeonWallFeature.None || concealed.Contains(f.Block) || f.Faces is 0 or 15)
                continue;

            for (int direction = 0; direction < 4; direction++)
            {
                if ((f.Faces & (1 << direction)) == 0) continue;
                int adj = Neighbor(f.Block, direction);
                if (adj < 0) continue;
                int nativeFace = f.Block * 4 + direction, facingFace = adj * 4 + (direction ^ 2);
                // Closed and open share the same door control, while a regular wall
                // button is displayed on its own wall face and does not animate a door.
                var mark = wall == DungeonWallFeature.WallButton && walls[f.Block * Stride + direction] is 2 or 3
                    ? DungeonWallFeature.DoorButton : wall;
                if (mark == DungeonWallFeature.DoorButton)
                {
                    if (physical[f.Block] == 255) wallFeatures[facingFace] = mark;
                    if (physical[adj] == 255) wallFeatures[nativeFace] = mark;
                }
                else if (physical[f.Block] == 255)
                    wallFeatures[facingFace] = mark;
                else if (physical[adj] == 255)
                    wallFeatures[nativeFace] = mark;
            }
        }
        geometry = new DungeonGeometry(walls, flags, distinguishOpenDoors: true,
            floorFeatures: floorFeatures, explicitWallFaces: wallFeatures) { NativeVisitsAreCurrent = false, CenteredDoorAxes = centeredDoorAxes };
        return true;
    }

    private static bool TryResolve(ReadOnlySpan<byte> memory, int slot, out int data, out int kind, out int length)
    {
        data = kind = length = 0;
        uint handle = U32(memory, ObjectTable + slot * 4), lo = WindowStart - HeapBias;
        if (handle < lo || handle >= lo + memory.Length) return false;
        int hd = (int)(handle - lo);
        if (!Range(memory, hd, 24) || (U32(memory, hd + 8) & 0xffff) != 0x20) return false;
        uint pointer = U32(memory, hd), bytes = U32(memory, hd + 4), cls = U32(memory, hd + 20);
        if (pointer < lo || pointer >= lo + memory.Length || bytes is < 4 or > 16384 || cls is < 1 or > 2449)
            return false;
        int instance = (int)(pointer - lo);
        if (!Range(memory, instance, (int)bytes)) return false;
        data = instance + 4; // IHDR is one HRES (32 bits).
        length = (int)bytes - 4;
        kind = (int)cls;
        return true;
    }

    private static bool Range(ReadOnlySpan<byte> source, int offset, int length) =>
        offset >= 0 && length >= 0 && offset <= source.Length - length;
    private static int U16(ReadOnlySpan<byte> source, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(source[offset..]);
    private static uint U32(ReadOnlySpan<byte> source, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(source[offset..]);
    private static bool IsDoor(int kind) => kind is >= 2208 and <= 2229 && (kind - 2208) % 3 == 0;
    private static DungeonTileFeature FloorKind(int kind) => kind switch
    {
        2235 => DungeonTileFeature.PressurePlate,
        2289 => DungeonTileFeature.Pit,
        2292 or 2295 or 2298 or 2301 => DungeonTileFeature.Teleporter,
        2304 or 2310 => DungeonTileFeature.StairsDown,
        2307 or 2319 => DungeonTileFeature.StairsUp,
        2313 or 2316 or 2331 or 2334 or 2337 or 2340 or 2343 or 2346 or 2349 or 2352 => DungeonTileFeature.AreaExit,
        _ => DungeonTileFeature.None
    };
    private static DungeonWallFeature WallKind(int kind) => kind switch
    {
        >= 2244 and <= 2262 when (kind - 2244) % 3 == 0 => DungeonWallFeature.Lever,
        2268 or 2274 or 2277 or 2280 or 2283 => DungeonWallFeature.WallButton,
        >= 2190 and <= 2202 when (kind - 2190) % 3 == 0 => DungeonWallFeature.Keyhole,
        2358 or 2361 or 2364 or 2367 => DungeonWallFeature.Niche,
        _ => DungeonWallFeature.None
    };
    private static int Neighbor(int tile, int direction) => direction switch
    {
        0 => tile >= Size ? tile - Size : -1,
        1 => tile % Size < Size - 1 ? tile + 1 : -1,
        2 => tile < Cells - Size ? tile + Size : -1,
        _ => tile % Size > 0 ? tile - 1 : -1,
    };
}
