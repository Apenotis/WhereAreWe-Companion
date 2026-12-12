#nullable enable
using System.Drawing;

namespace WhereAreWe.EyeOfTheBeholder;

// The original DOS engine can publish the destination block before its level.
// Don't add that block to the old map while a stair/exit is being resolved.
internal sealed class DarkMoonDosTransitionGuard
{
    internal const int MaximumHoldMs = 1800;
    private (int Level, int Block)? pending;
    private long started;

    internal void Reset() => pending = null;

    internal bool Hold(DungeonPosition? source, DungeonGeometry? sourceGeometry, DungeonPosition sample, long now)
    {
        if (source == null || sourceGeometry == null || source.Level != sample.Level ||
            Distance(source.Block, sample.Block) <= 1)
        {
            Reset();
            return false;
        }

        // Ordinary steps (including a step onto a staircase) and unrelated
        // teleports are never delayed. Use the source geometry, not the
        // possibly half-swapped map from the sample we are checking.
        if (pending == null)
        {
            if (!NearLevelExit(source, sourceGeometry))
                return false;
            pending = (sample.Level, sample.Block);
            started = now;
        }
        else if (pending != (sample.Level, sample.Block) || now - started >= MaximumHoldMs)
        {
            // A stable in-level jump or a subsequent step is still playable
            // evidence. Only a level change discards the provisional block.
            Reset();
            return false;
        }
        return true;
    }

    private static int Distance(int a, int b) =>
        Math.Abs(a % 32 - b % 32) + Math.Abs(a / 32 - b / 32);

    private static bool NearLevelExit(DungeonPosition source, DungeonGeometry geometry)
    {
        var tile = new Point(source.Block % 32, source.Block / 32);
        var here = geometry.TileFeatureAt(tile, source.Level);
        if (here == DungeonTileFeature.Teleporter) return false;
        if (IsExit(here)) return true;

        // Facing isn't a reliable constraint: a player can strafe while
        // approaching a staircase and DOS may publish the target facing first.
        foreach (var (dx, dy) in new (int, int)[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
        {
            int x = tile.X + dx, y = tile.Y + dy;
            if ((uint)x >= 32 || (uint)y >= 32) continue;
            if (IsExit(geometry.TileFeatureAt(new Point(x, y), source.Level))) return true;
        }
        return false;
    }

    private static bool IsExit(DungeonTileFeature feature) =>
        feature is DungeonTileFeature.StairsUp or DungeonTileFeature.StairsDown or
            DungeonTileFeature.Pit or DungeonTileFeature.AreaExit;
}
