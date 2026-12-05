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

    internal static bool TryDecode(ReadOnlySpan<byte> sample, out DungeonPosition position, out DungeonGeometry geometry)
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
                int neighbor = (block + neighbors[side] + 1024) % 1024;
                blocks[neighbor * 12 + (side ^ 2)] = style switch
                {
                    0 => 0, 2 => solid ? (byte)2 : (byte)3, _ => 1
                };
            }
        }
        geometry = new DungeonGeometry(blocks, flags, distinguishOpenDoors: true);
        return true;
    }

    internal static string? KnownTitle(int level) => level switch
    {
        1 => "Sorpigal", 2 => "Portsmith", 3 => "Algary", 4 => "Dusk", 5 => "Erliquin",
        _ => null
    };
}

