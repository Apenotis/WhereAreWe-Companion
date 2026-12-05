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
    private readonly Dictionary<int, int> eobEntryTiles = new();
    private bool separateEobRunOnNextSample = true;

    private static int ClassicSector(LevelMap map, DungeonPosition party) =>
        party.Block / map.Width / 16 * 16 * map.Width + party.Block % map.Width / 16 * 16;

    private static bool IsClassicSectorTile(int tile, int sector, int width) =>
        tile % width / 16 == sector % width / 16 && tile / width / 16 == sector / width / 16;

    internal void ApplyClassicLiveSample(DungeonPosition next, DungeonGeometry geometry, bool fromRestore = false)
    {
        if (fromRestore) Overview.ResetFixtures();
        bool wasLive = live;
        live = true;
        bool eob = game is Game.Beholder or Game.DarkMoon or Game.MythDrannor;
        if (eob && separateEobRunOnNextSample)
        {
            separateEobRunOnNextSample = false;
            eobEntryTiles.Clear();
            if (!fromRestore)
            {
                SaveExploration();
                ReplaceEobNoteSet(null, keepDraft: false);
                classicSampledScopes.Clear();
                classicUnverifiedLevels.UnionWith(maps.Keys);
                foreach (var old in maps.Values)
                    old.Tiles.Clear();
            }
        }
        if (!maps.TryGetValue(next.Level, out var map))
        {
            maps[next.Level] = map = new LevelMap { Level = next.Level };
            RestoreNotes(eob ? eobNotes : CurrentExploration, next.Level, map);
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
        bool nativeEobVisits = (game is Game.Beholder or Game.DarkMoon) && geometry.NativeVisitsAreCurrent;
        // A newly entered EoB level can have an empty native visit mask until the first step.
        // Keep its observed entry tile separate from native flags so it cannot mimic a reload.
        bool retainEntry = nativeEobVisits && eobEntryTiles.TryGetValue(next.Level, out _);
        int entry = retainEntry ? eobEntryTiles[next.Level] : -1;
        if (retainEntry && geometry.WasVisited(entry))
        {
            eobEntryTiles.Remove(next.Level);
            retainEntry = false;
        }
        bool entryWasVisible = retainEntry && entry != next.Block && map.Tiles.Remove(entry);
        changed |= ApplyClassicVisitSnapshot(map, next, geometry, game is not (Game.MythDrannor or Game.BookOne) && geometry.NativeVisitsAreCurrent, out bool rewound,
            seen ? previousFallback : -1);
        bool validatedRewind = seen && rewound;
        if (validatedRewind)
        {
            // Save only to the Mapper's historical map library. Do not write to the game.
            SaveExploration();
            classicUnverifiedLevels.UnionWith(maps.Keys.Where(level => level != next.Level));
            classicSampledScopes.Clear();
            eobEntryTiles.Clear();
            if (eob)
                ReplaceEobNoteSet(null, keepDraft: true);
            if (sector >= 0)
                map.Tiles.RemoveWhere(tile => !IsClassicSectorTile(tile, sector, map.Width));
        }
        if (!validatedRewind && retainEntry && entry != next.Block)
        {
            map.Tiles.Add(entry);
            changed |= !entryWasVisible;
        }
        if (nativeEobVisits && (!seen || validatedRewind) && map.Tiles.Count == 1 && !geometry.WasVisited(next.Block))
            eobEntryTiles[next.Level] = next.Block;
        bool visibleAgain = classicUnverifiedLevels.Remove(next.Level);
        classicSampledScopes[scope] = (geometry.SurfaceVisited?.Contains(next.Block) ?? geometry.WasVisited(next.Block))
            ? -1 : next.Block;
        bool moved = position?.Level != next.Level || position?.Block != next.Block || position?.Facing != next.Facing;
        if (changed || !wasLive)
            CurrentExploration.DiscoveredSymbols |= MapCanvas.ObservedSymbols(map) | MapCanvas.PartyLegend;
        if (!fromRestore && !rewound && !visibleAgain && game is not (Game.Xeen or Game.Mm3))
            changed |= RememberTransition(next, wasLive);
        position = next;
        if (fromRestore || changed || moved || !wasLive || visibleAgain)
            Refresh();
    }

    private void ApplyAesopGogExploration(DungeonPosition position, Dictionary<int, int[]> visits) =>
        ApplyEobCheckpointExploration(position, visits);

    private void ApplyEobCheckpointExploration(DungeonPosition position, Dictionary<int, int[]> visits)
    {
        SaveExploration();
        eobEntryTiles.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        foreach (var (level, map) in maps)
        {
            map.Tiles.Clear();
            if (visits.TryGetValue(level, out var tiles))
                map.Tiles.UnionWith(tiles);
            else if (level != position.Level)
                classicUnverifiedLevels.Add(level);
        }
        foreach (var (level, tiles) in visits)
        {
            if (!maps.ContainsKey(level))
            {
                var map = new LevelMap { Level = level };
                maps[level] = map;
                RestoreNotes(eobNotes, level, map);
                map.Tiles.UnionWith(tiles);
            }
        }
        UpdateLevels(classicUnverifiedLevels.Contains(SelectedMap()) ? 0 : SelectedMap());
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
