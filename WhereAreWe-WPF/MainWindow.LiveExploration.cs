#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    // A validated contraction tells us a fresh exploration state was loaded, but the
    // current adapters cannot read unexplored levels from it. Hide old live levels until
    // the game exposes them again; the manual archive stays independent.
    private readonly Dictionary<(int Level, int Sector), int> classicSampledScopes = new();
    private readonly HashSet<int> classicUnverifiedLevels = new();

    private static int ClassicSector(LevelMap map, DungeonPosition party) =>
        party.Block / map.Width / 16 * 16 * map.Width + party.Block % map.Width / 16 * 16;

    private static bool IsClassicSectorTile(int tile, int sector, int width) =>
        tile % width / 16 == sector % width / 16 && tile / width / 16 == sector / width / 16;

    internal void ApplyClassicLiveSample(DungeonPosition next, DungeonGeometry geometry)
    {
        bool wasLive = live;
        live = true;
        if (!maps.TryGetValue(next.Level, out var map))
        {
            maps[next.Level] = map = new LevelMap { Level = next.Level };
            RestoreNotes(CurrentExploration, next.Level, map);
        }
        if (LevelMap.IsOverworld(next.Level))
            ApplySurfaceColors(map);

        // EOB III/AESOP currently supplies walls and position, not a save-backed visited grid.
        int sector = geometry.SurfaceVisited == null ? -1 : ClassicSector(map, next);
        var scope = (next.Level, sector);
        bool seen = classicSampledScopes.TryGetValue(scope, out int previousFallback);
        bool changed = false;
        // A composite world from the archive may contain sectors from a different save.
        // On first observation (including after a rewind on another map), show only the sampled sector.
        if (sector >= 0 && !seen && !classicSampledScopes.Keys.Any(entry => entry.Level == next.Level))
            changed = map.Tiles.RemoveWhere(tile => !IsClassicSectorTile(tile, sector, map.Width)) > 0;
        changed |= ApplyClassicVisitSnapshot(map, next, geometry, game != Game.MythDrannor, out bool rewound,
            seen ? previousFallback : -1);
        bool validatedRewind = seen && rewound;
        if (validatedRewind)
        {
            // Save only to the Mapper's historical map library. Do not write to the game.
            SaveExploration();
            classicUnverifiedLevels.UnionWith(maps.Keys.Where(level => level != next.Level));
            classicSampledScopes.Clear();
            if (sector >= 0)
                map.Tiles.RemoveWhere(tile => !IsClassicSectorTile(tile, sector, map.Width));
        }
        bool visibleAgain = classicUnverifiedLevels.Remove(next.Level);
        classicSampledScopes[scope] = (geometry.SurfaceVisited?.Contains(next.Block) ?? geometry.WasVisited(next.Block))
            ? -1 : next.Block;
        bool moved = position?.Level != next.Level || position?.Block != next.Block || position?.Facing != next.Facing;
        if (changed || !wasLive)
            CurrentExploration.DiscoveredSymbols |= MapCanvas.ObservedSymbols(map) | MapCanvas.PartyLegend;
        if (!rewound && !visibleAgain && game is not (Game.Xeen or Game.Mm3))
            changed |= RememberTransition(next, wasLive);
        position = next;
        if (changed || moved || !wasLive || visibleAgain)
        {
            if (validatedRewind && classicUnverifiedLevels.Contains(SelectedMap()))
                UpdateLevels();
            else if (game is Game.Xeen or Game.Mm3 && Levels.Items.Count != maps.Count + 1)
                UpdateLevels(SelectedMap());
            Refresh();
        }
    }

    internal static bool ApplyClassicVisitSnapshot(LevelMap map, DungeonPosition position, DungeonGeometry geometry,
        bool hasAuthoritativeVisits, out bool rewound, int previousFallback = -1)
    {
        rewound = false;
        bool removed = false;
        if (geometry.SurfaceVisited is { } visited)
        {
            // The adapter observes one 16×16 sector, not all 24 sectors of the overworld.
            int width = map.Width;
            int sector = ClassicSector(map, position);
            int left = sector % width, top = sector / width;
            if (hasAuthoritativeVisits)
            {
                for (int y = top; y < top + 16; y++)
                for (int x = left; x < left + 16; x++)
                {
                    int tile = y * width + x;
                    if (tile != position.Block && !visited.Contains(tile) && map.Tiles.Remove(tile))
                    {
                        removed = true;
                        rewound |= tile != previousFallback;
                    }
                }
            }

            bool changed = removed;
            foreach (int tile in visited)
                if (IsClassicSectorTile(tile, sector, width))
                    changed |= map.Tiles.Add(tile);
            map.Geometry = null;
            return map.Tiles.Add(position.Block) || changed;
        }

        bool geometryChanged = !geometry.SameMap(map.Geometry);
        // Re-run this when the player moves even if the native flags are unchanged: the party
        // tile is a display fallback and must not silently become durable exploration.
        bool changedTiles = false;
        for (int tile = 0; tile < DungeonPosition.GridSize * DungeonPosition.GridSize; tile++)
        {
            if (tile == position.Block || geometry.WasVisited(tile))
                changedTiles |= map.Tiles.Add(tile);
            else if (hasAuthoritativeVisits && map.Tiles.Remove(tile))
            {
                removed = true;
                rewound |= tile != previousFallback;
            }
        }
        if (geometryChanged)
            map.Geometry = geometry;
        return geometryChanged || changedTiles || removed;
    }
}
