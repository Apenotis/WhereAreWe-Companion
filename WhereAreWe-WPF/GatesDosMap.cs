#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// Read-only MM2 layout, based on Eric VanHeest's MIT-licensed WhereAreWe.
internal static class GatesDosMap
{
    internal static readonly byte[] Signature = "P-Prot Q-Quick\0"u8.ToArray();
    internal const int Lead = 4142;
    internal const int AreaCount = 60;
    internal const int Cartography = Lead + 33484;
    internal const int SnapshotSize = Cartography + AreaCount * 32;

    // Stock GOG DOS: 9763/C188 is the innkeeper's Y/N question, not
    // the roster. Confirming Y switches to 9763/C86C and mutates ROSTER.DAT.
    // The map coordinates remain valid-looking on both screens.
    internal static bool IsInnRosterSelection(ushort main, ushort sub) =>
        main == 0x9763 && sub == 0xC86C;

    internal static bool TryPosition(ReadOnlySpan<byte> sample, out DungeonPosition position)
    {
        position = null!;
        if (sample.Length < SnapshotSize || !sample[Lead..].StartsWith(Signature))
            return false;
        int area = sample[0], x = sample[1], y = sample[2], count = sample[Lead - 3994];
        int facing = sample[Lead - 4081] switch { (byte)'N' => 0, (byte)'E' => 1, (byte)'S' => 2, (byte)'W' => 3, _ => -1 };
        return count is >= 1 and <= 8 && area < AreaCount && x < 16 && y < 16
            && DungeonPosition.TryDecode(area + 1, (15 - y) * 32 + x, facing, out position, AreaCount);
    }

    internal static bool TryDecode(ReadOnlySpan<byte> sample, out DungeonPosition position, out DungeonGeometry geometry)
    {
        geometry = null!;
        if (!TryPosition(sample, out position))
            return false;
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[0] = 1;
        flags[2] = 8;
        flags[3] = 9;
        bool outside = sample[Lead - 4131] == 1;
        int cart = Cartography + (position.Level - 1) * 32;
        ReadOnlySpan<int> neighbors = [-32, 1, 32, -1];
        for (int tile = 0; tile < 256; tile++)
        {
            int x = tile % 16, y = tile / 16;
            int block = (15 - y) * 32 + x;
            if ((sample[cart + y * 2 + 1 - x / 8] & (0x80 >> (x % 8))) != 0)
                blocks[block * 12 + 8] = 2;
            int appearance = sample[Lead + 17942 + tile];
            int behavior = sample[Lead + 18198 + tile];
            for (int side = 0; side < 4; side++)
            {
                int shift = 6 - side * 2;
                int style = (appearance >> shift) & 3;
                bool solid = (behavior & (1 << shift)) != 0;
                int neighbor = (block + neighbors[side] + 1024) % 1024;
                // Outdoors, the appearance byte is a terrain type, not four sides.
                blocks[neighbor * 12 + (side ^ 2)] = outside ? (byte)(solid ? 1 : 0) : style switch
                {
                    0 => (byte)0, 2 => solid ? (byte)2 : (byte)3, _ => (byte)1
                };
            }
        }
        // Public transitions crossed in the original GOG engine. These record
        // locations, not gate or quest state; the map masks unexplored tiles.
        DungeonTileFeature[]? floor = null;
        if (!outside && position.Level == 1)
        {
            floor = new DungeonTileFeature[1024];
            floor[5] = DungeonTileFeature.AreaExit;      // north gate, (5,15)
            floor[488] = DungeonTileFeature.StairsDown;  // south stairs, (8,0)
        }
        else if (outside && position.Level == 12)
        {
            floor = new DungeonTileFeature[1024];
            floor[391] = DungeonTileFeature.AreaExit;    // C-2, (7,3)
        }
        else if (!outside && position.Level == 18)
        {
            floor = new DungeonTileFeature[1024];
            floor[239] = DungeonTileFeature.StairsUp;    // cavern, (15,8)
        }

        else if (outside && position.Level == 8)
        {
            floor = new DungeonTileFeature[1024];
            floor[35] = DungeonTileFeature.AreaExit;    // C-1 / Woodhaven drawbridge, (3,14)
        }
        else if (!outside && position.Level == 57)
        {
            floor = new DungeonTileFeature[1024];
            floor[488] = DungeonTileFeature.AreaExit;   // Woodhaven interior, (8,0)
        }

        geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true, floorFeatures: floor)
        {
            ShowsGatesDoorFaces = !outside,
            LorePlaces = !outside ? GatesLandmarks.At(position.Level) : [],
            // With a functioning native automap the current party tile is marked.
            // If not confirmed, record walks locally without interpreting blanks as a save rewind.
            NativeVisitsAreCurrent = (blocks[position.Block * 12 + 8] & 2) != 0
        };
        return true;
    }

    internal static bool IsKnownPassage(DungeonPosition source, DungeonPosition target) =>
        (source.Level, source.Block, target.Level, target.Block)
            is (1, 5, 12, 391) or (12, 391, 1, 5) or (1, 488, 18, 239) or (18, 239, 1, 488)
                or (8, 35, 57, 488) or (57, 488, 8, 35);
}
