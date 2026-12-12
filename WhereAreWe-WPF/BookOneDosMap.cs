#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// The map layout is based on Eric VanHeest's MIT-licensed WhereAreWe (MM1Memory / MMMaps).
// Only read party position and the current map. Book One exposes no native visited grid here.
internal static class BookOneDosMap
{
    internal static readonly byte[] Signature = "NO SPELL POINTS\0SPELL FAILED\0"u8.ToArray();
    internal const int Lead = 14944;
    internal const int SnapshotSize = Lead + 865;
    internal const int MapLimit = 55;

    internal static bool TryPosition(ReadOnlySpan<byte> sample, out DungeonPosition position)
    {
        position = null!;
        if (sample.Length < SnapshotSize || !sample[Lead..].StartsWith(Signature))
            return false;
        int area = sample[0], count = sample[Lead + 39];
        int x = sample[Lead + 159], y = sample[Lead + 160];
        int facing = sample[Lead + 164] switch { 0xC0 => 0, 0x30 => 1, 0x0C => 2, 0x03 => 3, _ => -1 };
        return count is >= 1 and <= 6 && area <= 108 && (area & 1) == 0 && x < 16 && y < 16
            && DungeonPosition.TryDecode(area / 2 + 1, (15 - y) * 32 + x, facing, out position, MapLimit);
    }

    internal static bool TryDecode(ReadOnlySpan<byte> sample, out DungeonPosition position, out DungeonGeometry geometry,
        IReadOnlyList<BookOnePublicSigns.Sign>? signs = null)
    {
        geometry = null!;
        if (!TryPosition(sample, out position))
            return false;
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[0] = 1; // open
        flags[2] = 8; // closed door
        flags[3] = 9; // open door
        ReadOnlySpan<int> neighbors = [-32, 1, 32, -1];
        for (int tile = 0; tile < 256; tile++)
        {
            int block = (15 - tile / 16) * 32 + tile % 16;
            int appearance = sample[Lead + 353 + tile];
            int behavior = sample[Lead + 609 + tile];
            for (int side = 0; side < 4; side++)
            {
                int shift = 6 - side * 2;
                int style = (appearance >> shift) & 3;
                bool solid = (behavior & (1 << shift)) != 0;
                if (style == 2 && !solid)
                {
                    // Closed Sorpigal doors can have a lock bit on only one face.
                    // For a shared doorway, keep the map symbol closed until both
                    // faces clear. Leave single-sided walls/doors and map borders alone.
                    int x = tile % 16, y = tile / 16;
                    int other = side switch
                    {
                        0 when y < 15 => tile + 16,
                        1 when x < 15 => tile + 1,
                        2 when y > 0 => tile - 16,
                        3 when x > 0 => tile - 1,
                        _ => -1
                    };
                    int opposite = 6 - (side ^ 2) * 2;
                    if (other >= 0 && ((sample[Lead + 353 + other] >> opposite) & 3) == 2)
                        solid = (sample[Lead + 609 + other] & (1 << opposite)) != 0;
                }
                int neighbor = (block + neighbors[side] + 1024) % 1024;
                blocks[neighbor * 12 + (side ^ 2)] = style switch
                {
                    0 => 0, 2 => solid ? (byte)2 : (byte)3, _ => 1
                };
            }
        }
        DungeonTileFeature[]? floor = null;
        // These paired public transitions were observed in the original GOG engine.
        // Confirm the native special-square bit and let the renderer mask unexplored tiles.
        if (position.Level == 1)
        {
            MarkTransition(sample, ref floor, 12, DungeonTileFeature.AreaExit);
            MarkTransition(sample, ref floor, 14, DungeonTileFeature.StairsDown);
        }
        else if (position.Level == 6)
            MarkTransition(sample, ref floor, 14, DungeonTileFeature.StairsUp);
        else if (position.Level == 24)
            MarkTransition(sample, ref floor, 170, DungeonTileFeature.AreaExit);
        if (signs != null)
            foreach (var sign in signs)
                if (position.Level == sign.Area)
                    MarkTransition(sample, ref floor, sign.NativeTile, sign.Feature);
        geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true, floorFeatures: floor);
        return true;
    }

    private static void MarkTransition(ReadOnlySpan<byte> sample, ref DungeonTileFeature[]? floor, int tile, DungeonTileFeature feature)
    {
        if ((sample[Lead + 609 + tile] & 0x80) == 0) return;
        floor ??= new DungeonTileFeature[1024];
        floor[(15 - tile / 16) * 32 + tile % 16] = feature;
    }

    internal static bool IsKnownPassage(DungeonPosition source, DungeonPosition target) =>
        (source.Level, source.Block, target.Level, target.Block)
            is (1, 492, 24, 170) or (24, 170, 1, 492);

    // The DOS engine can expose destination coordinates before changing the map ID.
    // Hold discontinuities briefly; normal steps and turns still appear immediately.
    internal sealed class TransitionGuard
    {
        private int pendingLevel;
        private long started;

        internal void Reset() => pendingLevel = 0;

        internal bool Hold(DungeonPosition source, DungeonPosition sample, long now)
        {
            bool sameLevel = source.Level == sample.Level;
            int distance = Math.Abs(source.Block % 32 - sample.Block % 32)
                + Math.Abs(source.Block / 32 - sample.Block / 32);
            if (sameLevel && distance <= 1)
            {
                Reset();
                return false;
            }
            if (pendingLevel != sample.Level)
            {
                pendingLevel = sample.Level;
                started = now;
            }
            // Let the overlay finish loading; release stable in-level teleports too.
            if (now - started < (sameLevel ? 1200 : 480))
                return true;
            Reset();
            return false;
        }
    }

    // Index order comes from the original DOS overlay table, not ScummVM's internal IDs.
    internal static string? KnownTitle(int level, bool english = true)
    {
        if (level is >= 15 and <= 34)
        {
            int region = level - 15;
            return $"{(english ? "Area" : "Gebiet")} {(char)('A' + region / 4)}-{region % 4 + 1}";
        }

        string Local(string en, string de) => english ? en : de;
        string Floor(string en, string de, int index) => Local($"{en} · Level {index}", $"{de} · Ebene {index}");
        return level switch
        {
            1 => "Sorpigal", 2 => "Portsmith", 3 => "Algary", 4 => "Dusk", 5 => "Erliquin",
            6 => Local("Cavern under Sorpigal", "Höhle unter Sorpigal"),
            7 => Local("Crazed Wizard Cave", "Höhle des irren Zauberers"),
            8 => Local("Portsmith Dungeon", "Verlies von Portsmith"),
            9 => Local("Erliquin Dungeon", "Verlies von Erliquin"),
            10 => Local("Dusk Dungeon", "Verlies von Dusk"),
            11 => Local("Caves at the Korin Bluffs", "Höhlen an den Korin-Klippen"),
            12 => Local("Volcano", "Vulkan"),
            13 => Local("Cave of Square Magic", "Höhle des magischen Quadrats"),
            14 => Local("Medusa's Lair", "Versteck der Medusa"),
            35 => Local("Castle Doom", "Burg Doom"),
            36 => Local("Castle Blackridge North", "Burg Blackridge Nord"),
            37 => Local("Castle Blackridge South", "Burg Blackridge Süd"),
            >= 38 and <= 39 => Floor("Ancient Wizard's Lair", "Versteck des alten Zauberers", level - 37),
            >= 40 and <= 41 => Floor("Warrior's Stronghold", "Festung des Kriegers", level - 39),
            >= 42 and <= 43 => Floor("Stronghold", "Festung", level - 41),
            44 => Local("Castle White Wolf", "Burg White Wolf"),
            >= 45 and <= 48 => Floor("Castle Dragadune", "Burg Dragadune", level - 44),
            49 => Local("Soul Maze", "Seelenlabyrinth"),
            50 => Local("Castle Alamar", "Burg Alamar"),
            >= 51 and <= 54 => Floor("Fabled Building of Gold", "Sagenhaftes Goldgebäude", level - 50),
            55 => Local("Astral Plane", "Astralebene"),
            _ => null
        };
    }
}
