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
    private readonly Dictionary<string, TransitionTarget> eobLiveTransitions = new();
    private bool separateEobRunOnNextSample = true;
    private const string BookOneDraftProfile = "BookOneActiveDraft";
    private string? bookOneProcessKey;
    private Exploration BookOneDraft
    {
        get
        {
            if (!settings.OtherGames.TryGetValue(BookOneDraftProfile, out var draft))
                settings.OtherGames[BookOneDraftProfile] = draft = new Exploration();
            return draft;
        }
    }

    // The inn saves characters, not a map checkpoint. Reconnect only to the
    // Mapper's own observations for the same running DOSBox process.
    private void BeginBookOneRun(string? processKey)
    {
        if (game != Game.BookOne || (processKey != null && processKey == bookOneProcessKey)) return;
        var draft = BookOneDraft;
        bool resume = processKey != null && processKey == settings.BookOneDraftProcessKey;
        if (!resume)
        {
            SaveExploration();
            foreach (var (key, value) in draft.Notes) CurrentExploration.Notes[key] = value;
            foreach (var (key, value) in draft.Categories) CurrentExploration.Categories[key] = value;
            settings.OtherGames[BookOneDraftProfile] = new Exploration();
        }
        bookOneProcessKey = processKey;
        settings.BookOneDraftProcessKey = processKey;
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        position = null;
        if (resume)
            foreach (var (level, saved) in draft.Maps)
                if (level is >= 1 and <= BookOneDosMap.MapLimit && saved.Width == 32)
                    maps[level] = RestoreMap(draft, level, saved);
        CloseFieldPanel();
        UpdateLevels();
        Persist();
    }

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
            if (!fromRestore) eobLiveTransitions.Clear();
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
            RestoreNotes(eob ? eobNotes : ClassicActiveNotes, next.Level, map);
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
        changed |= ApplyClassicVisitSnapshot(map, next, geometry,
            (game is not (Game.MythDrannor or Game.BookOne) || session is BookOneScummVmSession) && geometry.NativeVisitsAreCurrent, out bool rewound,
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
            {
                // The native visit mask proves this is a restored snapshot, not an
                // interaction with a door in the current run.
                Overview.ResetFixtures();
                eobLiveTransitions.Clear();
                ReplaceEobNoteSet(null, keepDraft: true);
            }
            if (game == Game.Gates) DetachGatesDraftAfterRewind(next.Level);
            if (game == Game.Mm3) DetachMm3DraftAfterRewind(next.Level);
            if (UsesXeenDraft) DetachXeenDraftAfterRewind(map);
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
        bool passedVerifiedXeenDoor = !fromRestore && !validatedRewind && wasLive &&
            position is { } approachDoor && approachDoor.Level == next.Level && approachDoor.Facing == next.Facing &&
            ((IsXeenDosRun || standaloneXeenEdition == XeenSession.Edition.Darkside) && next.Level == 285 &&
             IsKnownEastWestDoorPassage(approachDoor,next,347) ||
             standaloneXeenEdition == XeenSession.Edition.Clouds && next.Level == 28 &&
             IsKnownEastWestDoorPassage(approachDoor,next,882));
        var previousPosition = position;
        position = next;
        if (fromRestore || changed || moved || !wasLive || visibleAgain)
            Refresh();
        if (passedVerifiedXeenDoor && previousPosition is { } approach)
            Overview.AnimateVerifiedDoorPassage(map,approach.Block,(int)approach.Facing);
    }

    private static bool IsKnownEastWestDoorPassage(DungeonPosition from, DungeonPosition to, int west) =>
        from.Block == west && to.Block == west + 1 && to.Facing == DungeonFacing.East ||
        from.Block == west + 1 && to.Block == west && to.Facing == DungeonFacing.West;

    internal void ApplyScummEobConfirmedReload(DungeonPosition next)
    {
        // ScummVM supplies current-level flags, not complete other levels.
        // Leave those unverified levels in the archive and keep notes as a draft.
        ReplaceEobNoteSet(null, keepDraft: true);
        ApplyEobCheckpointExploration(next, new());
    }

    private Dictionary<int, int[]>? bookOneLastScummVisits;
    private void ApplyBookOneScummSample(BookOneScummVmSession source, DungeonPosition next, DungeonGeometry geometry)
    {
        var visits = source.VisitedAreas;
        string? loaded = source.TakeLoadedKey();
        bool restored = source.Rewound || loaded != null;
        bool changed = restored || !ReferenceEquals(visits, bookOneLastScummVisits);
        if (changed)
        {
            bookOneLastScummVisits = visits;
            if (restored)
            {
                // A shrinking native mask proves rewind, but not which save file
                // was loaded. Preserve local notes in history rather than guess.
                SaveExploration();
                var previous = BookOneDraft;
                foreach (var (key, value) in previous.Notes) CurrentExploration.Notes[key] = value;
                foreach (var (key, value) in previous.Categories) CurrentExploration.Categories[key] = value;
                settings.OtherGames[BookOneDraftProfile] = CopyNoteSet(loaded == null ? null : settings.EobSaveNotes.GetValueOrDefault(loaded));
                maps.Clear();
                classicSampledScopes.Clear();
                classicUnverifiedLevels.Clear();
                CloseFieldPanel();
            }
            foreach (var (level, tiles) in visits)
            {
                if (level == next.Level) continue;
                if (!maps.TryGetValue(level, out var area))
                {
                    maps[level] = area = new LevelMap { Level = level, Geometry = source.GameData?.Preview(level) };
                    RestoreNotes(BookOneDraft, level, area);
                }
                area.Tiles.Clear();
                area.Tiles.UnionWith(tiles);
            }
            foreach (int level in maps.Keys.Where(l => l != next.Level && !visits.ContainsKey(l)).ToArray())
                maps.Remove(level);
            UpdateLevels();
        }
        ApplyClassicLiveSample(next, geometry, restored);
        if (changed) Refresh();
        if (source.TakeSavedKey() is { } saved && !restored)
        {
            settings.EobSaveNotes[saved] = CopyNoteSet(BookOneDraft);
            Persist();
        }
    }

    private void ApplyAesopGogExploration(DungeonPosition position, Dictionary<int, int[]> visits) =>
        ApplyEobCheckpointExploration(position, visits);

    private void ApplyEobCheckpointExploration(DungeonPosition position, Dictionary<int, int[]> visits,
        Dictionary<int, SavedLevel>? fixtures = null, Dictionary<string, TransitionTarget>? transitions = null)
    {
        SaveExploration();
        eobLiveTransitions.Clear();
        foreach (var (key, target) in CaptureKnownEobTransitions(visits, transitions))
            eobLiveTransitions[key] = target;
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
            RestoreEobCheckpointFixtures(map, position.Level, fixtures?.GetValueOrDefault(level));
        }
        foreach (var (level, tiles) in visits)
        {
            if (!maps.ContainsKey(level))
            {
                var map = new LevelMap { Level = level };
                maps[level] = map;
                RestoreNotes(eobNotes, level, map);
                map.Tiles.UnionWith(tiles);
                RestoreEobCheckpointFixtures(map, position.Level, fixtures?.GetValueOrDefault(level));
            }
        }
        UpdateLevels(classicUnverifiedLevels.Contains(SelectedMap()) ? 0 : SelectedMap());
    }

    private static void RestoreEobCheckpointFixtures(LevelMap map, int liveLevel, SavedLevel? saved)
    {
        // The current area can read the emulator. Other areas must not reuse
        // live geometry left over from a later branch of the game.
        if (map.Level != liveLevel) map.Geometry = null;
        map.SavedEdges.Clear();
        map.SavedWalls.Clear();
        map.SavedFloors.Clear();
        map.CheckpointFixturesUnavailable = map.Level != liveLevel && (saved == null || saved.Width != map.Width);
        if (saved == null || saved.Width != map.Width) return;
        foreach (var (key, edge) in saved.Edges ?? new())
            if (key >= 0 && map.Tiles.Contains(key / 4)) map.SavedEdges[key] = edge;
        foreach (var (key, wall) in saved.Walls ?? new())
            if (key >= 0 && map.Tiles.Contains(key / 4)) map.SavedWalls[key] = wall;
        foreach (var (block, floor) in saved.Floors ?? new())
            if (map.Tiles.Contains(block)) map.SavedFloors[block] = floor;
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
        map.CheckpointFixturesUnavailable = false;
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
