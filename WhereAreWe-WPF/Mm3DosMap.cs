#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class Mm3DosMap
{
    internal static readonly byte[] Signature = "007%s is not"u8.ToArray();
    internal static readonly byte[] GermanSignature = "007%s ist nicht vertraut"u8.ToArray();
    private const int GermanOffset = 10699;
    internal const int SnapshotSize = 36318;
    internal const int Overworld = 514;
    internal const int MapLimit = Overworld;
    internal const int FirstSurfaceSector = 41;
    internal const int LastSurfaceSector = 64;
    internal static int ToWorldBlock(int level, int block) => XeenSession.SurfaceBlock(level - FirstSurfaceSector + 1, block);
    private const int MapIndex = 27156;
    private const int ActiveQuadrant = 27173;
    private const int Appearance = 27195;
    private const int Cartography = 27995;
    private const int QuadrantStride = 832;
    private const int PartyCount = 36305;
    private const int Facing = 36315;

    internal static bool TryDecode(byte[] snapshot, out DungeonPosition position, out DungeonGeometry geometry, int offset = 0, bool german = false)
    {
        position = null!;
        geometry = null!;
        var data = snapshot.AsSpan(offset);
        int shift = german ? GermanOffset : 0;
        if (data.Length < SnapshotSize - shift || !data.StartsWith(german ? GermanSignature : Signature)
            || data[PartyCount - shift] is < 1 or > 8)
            return false;

        int level = data[MapIndex - shift], quadrant = data[ActiveQuadrant - shift];
        if (level is < 1 or (> 64 and not 105 and not 106) || quadrant > 3 || data[Facing - shift] > 3)
            return false;
        bool large = level is >= 11 and <= 23;
        int size = large ? 32 : 16;
        int x = data[Facing - shift + 1], y = data[Facing - shift + 2];
        int facing = data[Facing - shift] switch { 1 => 2, 2 => 1, var direction => direction };
        if (x >= size || y >= size ||
            !DungeonPosition.TryDecode(level, (size - 1 - y) * 32 + x, facing, out position, MapLimit))
            return false;

        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[0] = 1;


        bool outdoors = level is >= FirstSurfaceSector and <= LastSurfaceSector;
        HashSet<int>? visited = outdoors ? new() : null;
        for (int section = 0; section < (large ? 4 : 1); section++)
        {
            int source = (large ? section : quadrant) * QuadrantStride - shift;
            for (int cell = 0; cell < 256; cell++)
            {
                int block = (size - 1 - (cell / 16 + section / 2 * 16)) * 32 + cell % 16 + section % 2 * 16;
                if ((data[Cartography + source + cell / 8] & (0x80 >> (cell % 8))) != 0)
                {
                    if (visited != null)
                        visited.Add(ToWorldBlock(level, block));
                    else
                        blocks[block * 12 + 8] = 2;
                }
                if (outdoors)
                    continue;
                byte southWest = data[Appearance + source + cell * 2];
                byte northEast = data[Appearance + source + cell * 2 + 1];
                blocks[((block + 992) % 1024) * 12 + 2] = Edge(northEast >> 4);
                blocks[((block + 1) % 1024) * 12 + 3] = Edge(northEast & 15);
                blocks[((block + 32) % 1024) * 12] = Edge(southWest >> 4);
                blocks[((block + 1023) % 1024) * 12 + 1] = Edge(southWest & 15);
            }
        }
        if (outdoors)
            DungeonPosition.TryDecode(Overworld, ToWorldBlock(level, position.Block), facing, out position,
                MapLimit, XeenSession.SurfaceWidth * XeenSession.SurfaceHeight);
        geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true) { SurfaceVisited = visited };
        return true;
    }

    private static byte Edge(int value) => (value & 8) != 0 ? (byte)1 : (byte)0;
}
