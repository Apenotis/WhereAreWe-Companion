#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class Mm3DosMap
{
    internal static readonly byte[] Signature = "007%s is not"u8.ToArray();
    internal static readonly byte[] GermanSignature = "007%s ist nicht vertraut"u8.ToArray();
    internal const int GermanShift = 10699;
    internal const int SnapshotSize = 36319;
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
    internal const int FountainGateWest = 7 * 32 + 8;
    internal const int FountainGateEast = FountainGateWest + 1;
    internal const int StorehouseGateNorth = 5 * 32 + 14;
    internal const int StorehouseGateSouth = StorehouseGateNorth + 32;
    internal const int BrokenWallWest = 12 * 32 + 1;
    internal const int BrokenWallEast = BrokenWallWest + 1;
    internal const int CavernDoorNorth = 11 * 32 + 1;
    internal const int CavernDoorSouth = CavernDoorNorth + 32;
    internal const int FountainExit = 15 * 32 + 4;
    internal const int FountainPit = 5 * 32 + 12;
    internal const int FountainReturnLadder = 2 * 32 + 1;
    private const byte ClosedWoodDoor = 4;
    private const byte OpenWoodDoor = 5;
    internal static readonly (int First, int Side, int Second, int Reverse)[] FountainPortcullisEdges =
    [
        (FountainGateWest, 1, FountainGateEast, 3),
        (StorehouseGateNorth, 2, StorehouseGateSouth, 0)
    ];
    internal static ReadOnlySpan<byte> SavePartyEvidence(byte[] data, bool german) =>
        data.AsSpan(PartyCount - (german ? GermanShift : 0), Mm3SaveObserver.PartyEvidenceSize);

    internal static bool TryDecode(byte[] snapshot, out DungeonPosition position, out DungeonGeometry geometry, int offset = 0, bool german = false)
    {
        position = null!;
        geometry = null!;
        var data = snapshot.AsSpan(offset);
        int shift = german ? GermanShift : 0;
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
        flags[DungeonGeometry.TerraClosedPortcullisWallId] = 8;
        flags[DungeonGeometry.TerraOpenPortcullisWallId] = 9;
        flags[ClosedWoodDoor] = 8;
        flags[OpenWoodDoor] = 9;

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
        bool showsPortcullis = false;
        DungeonWallFeature[]? revealedWalls = null;
        if (level == 1)
        {
            // These are the two faces of the same verified Fountain Head barrier,
            // not a global interpretation of the game's tileset-dependent nibbles.
            int west = Appearance + quadrant * QuadrantStride - shift + (8 * 16 + 8) * 2;
            int east = west + 2;
            int code = data[west + 1] & 15;
            showsPortcullis = ObserveGate(blocks, FountainPortcullisEdges[0], code, data[east] & 15);
            // Storehouse entrance: native bash and traversal confirmed on this north/south edge.
            int north = Appearance + quadrant * QuadrantStride - shift + (10 * 16 + 14) * 2;
            int south = north - 16 * 2;
            showsPortcullis |= ObserveGate(blocks, FountainPortcullisEdges[1], data[north] >> 4, data[south + 1] >> 4);
            // The city wall stays visually ordinary until the game has actually broken it.
            int wallWest = Appearance + quadrant * QuadrantStride - shift + (3 * 16 + 1) * 2;
            if ((data[wallWest + 1] & 15) == 5 && (data[wallWest + 2] & 15) == 5)
            {
                revealedWalls = new DungeonWallFeature[1024 * 4];
                revealedWalls[BrokenWallWest * 4 + 1] = DungeonWallFeature.OpenedTerraWall;
                revealedWalls[BrokenWallEast * 4 + 3] = DungeonWallFeature.OpenedTerraWall;
            }
        }
        else if (level == 6)
        {
            // Confirmed by the native lock interaction, not merely by its reference-map icon.
            int north = Appearance + quadrant * QuadrantStride - shift + (4 * 16 + 1) * 2;
            int fromNorth = data[north] >> 4;
            int fromSouth = data[north - 31] >> 4;
            if (fromNorth == fromSouth && fromNorth is 0xA or 0x6)
            {
                byte id = fromNorth == 0xA ? ClosedWoodDoor : OpenWoodDoor;
                blocks[CavernDoorNorth * 12 + 2] = id;
                blocks[CavernDoorSouth * 12] = id;
            }
        }
        if (outdoors)
            DungeonPosition.TryDecode(Overworld, ToWorldBlock(level, position.Block), facing, out position,
                MapLimit, XeenSession.SurfaceWidth * XeenSession.SurfaceHeight);
        // Confirmed native transitions in Fountain Head. Rendering and the live
        // legend still require exploration; no extra map cells become visible.
        DungeonTileFeature[]? floor = level is 1 or 6 ? new DungeonTileFeature[1024] : null;
        if (level == 1)
        {
            floor![FountainExit] = DungeonTileFeature.AreaExit;
            floor[FountainPit] = DungeonTileFeature.Pit;
        }
        else if (level == 6) floor![FountainReturnLadder] = DungeonTileFeature.StairsUp;
        geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true, floorFeatures: floor,
            explicitWallFaces: revealedWalls)
        {
            SurfaceVisited = visited, ShowsTerraPortcullis = showsPortcullis
        };
        return true;
    }

    private static bool ObserveGate(byte[] blocks, (int First, int Side, int Second, int Reverse) edge,
        int first, int second)
    {
        if (first != second || first is not (0xC or 0x5)) return false;
        byte id = first == 0xC ? DungeonGeometry.TerraClosedPortcullisWallId : DungeonGeometry.TerraOpenPortcullisWallId;
        blocks[edge.First * 12 + edge.Side] = id;
        blocks[edge.Second * 12 + edge.Reverse] = id;
        return true;
    }

    private static byte Edge(int value) => (value & 8) != 0 ? (byte)1 : (byte)0;
}
