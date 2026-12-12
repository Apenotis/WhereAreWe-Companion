#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string GatesDraftProfile = "GatesActiveDraft";
    private string? gatesProcessKey;
    private bool gatesInRosterSelection;
    private bool gatesNeedsRestore;
    private string? gatesBeforeInnSave;
    private (string PreviousHash, Exploration Draft, int Location, long Deadline)? gatesPendingInnCheckpoint;
    private Exploration GatesDraft
    {
        get
        {
            if (!settings.OtherGames.TryGetValue(GatesDraftProfile, out var draft))
                settings.OtherGames[GatesDraftProfile] = draft = new Exploration();
            return draft;
        }
    }

    private Exploration ClassicActiveNotes => game switch
    {
        Game.BookOne => BookOneDraft, Game.Gates => GatesDraft, Game.Mm3 => Mm3Draft, Game.Xeen when UsesXeenDraft => XeenDraft, _ => CurrentExploration
    };

    // The global archive never seeds a new session. Keep a draft only for the
    // exact still-running emulator, not another launch with the same game path.
    internal void BeginGatesRun(string? processKey)
    {
        if (game != Game.Gates || (processKey != null && processKey == gatesProcessKey)) return;
        bool resume = processKey != null && processKey == settings.GatesDraftProcessKey;
        if (!resume)
        {
            SaveExploration();
            ArchiveGatesDraftNotes();
            settings.OtherGames[GatesDraftProfile] = new Exploration();
        }
        gatesProcessKey = processKey;
        gatesInRosterSelection = false;
        gatesBeforeInnSave = null;
        gatesPendingInnCheckpoint = null;
        gatesNeedsRestore = !resume && processKey != null;
        settings.GatesDraftProcessKey = processKey;
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        position = null;
        if (resume) LoadGatesDraftMaps();
        CloseFieldPanel();
        UpdateLevels();
        Persist();
    }

    // Signing in takes the player back to the native character roster, not a
    // map checkpoint. Archive the prior run once and never display its notes
    // as live for a possibly different party in the same DOSBox process.
    internal bool HoldGatesRosterSelection(DosBoxEobSession source)
    {
        if (game != Game.Gates || source.GatesProcessKey == null) return false;
        var menu = source.ReadGatesNativeMenu();
        if (!gatesInRosterSelection && menu == (0x9763, 0xC188))
        {
            gatesBeforeInnSave ??= source.ReadGatesRosterHash();
            return false;
        }
        if (menu is { } state && GatesDosMap.IsInnRosterSelection(state.Main, state.Sub))
        {
            if (!gatesInRosterSelection)
            {
                (string, Exploration, int, long)? pending = null;
                if (live && gatesBeforeInnSave is { } previousHash && gatesProcessKey == source.GatesProcessKey &&
                    source.TryReadMap(out var inn, out _) && inn.Level is >= 1 and <= 5)
                {
                    SaveExploration();
                    pending = (previousHash, CopyGatesDraft(GatesDraft), InnLocation(inn), Environment.TickCount64 + 2500);
                }
                BeginGatesRun(null);
                gatesPendingInnCheckpoint = pending;
                gatesInRosterSelection = true;
                live = false;
                Refresh();
            }
            if (gatesPendingInnCheckpoint is { } candidate)
            {
                if (Environment.TickCount64 > candidate.Deadline)
                    gatesPendingInnCheckpoint = null;
                else if (source.ReadMatchingGatesSave() is { } receipt && receipt != candidate.PreviousHash)
                {
                    if (settings.GatesCheckpoints.TryAdd(receipt, candidate.Draft))
                        settings.GatesCheckpointLocations[receipt] = candidate.Location;
                    if (settings.GatesCheckpoints.Count > 64)
                    {
                        var oldest = settings.GatesCheckpoints.Keys.First();
                        settings.GatesCheckpoints.Remove(oldest);
                        settings.GatesCheckpointLocations.Remove(oldest);
                    }
                    gatesPendingInnCheckpoint = null;
                    Persist();
                }
            }
            return true;
        }
        // Character details and roster changes may use other overlay values.
        // Resume only at an adventuring screen, not at a different menu.
        if (!gatesInRosterSelection && menu?.Main is 0x82AA or 0x82F0 or 0x7E41)
            gatesBeforeInnSave = null;
        return gatesInRosterSelection && menu is { } nextMenu &&
            nextMenu.Main is not (0x82AA or 0x82F0 or 0x7E41);
    }

    private void ResumeGatesAfterRoster(DosBoxEobSession source, DungeonPosition next)
    {
        if (gatesInRosterSelection)
            BeginGatesRun(source.GatesProcessKey);
        if (!gatesNeedsRestore) return;
        if (source.ReadGatesNativeMenu()?.Main is not (0x82AA or 0x82F0 or 0x7E41))
            return;
        gatesNeedsRestore = false;
        if (next.Level is < 1 or > 5) return;
        var fingerprint = source.ReadMatchingGatesSave();
        // The exact roster must reappear in the inn where it was written.
        // Early Companion profiles recorded only the Middlegate start.
        if (fingerprint == null || !settings.GatesCheckpoints.TryGetValue(fingerprint, out var saved) ||
            settings.GatesCheckpointLocations.GetValueOrDefault(fingerprint, 1024 + 391) != InnLocation(next))
            return;
        settings.OtherGames[GatesDraftProfile] = CopyGatesDraft(saved);
        LoadGatesDraftMaps();
        UpdateLevels();
        Persist();
    }

    private static int InnLocation(DungeonPosition position) => position.Level * 1024 + position.Block;

    private void LoadGatesDraftMaps()
    {
        foreach (var (level, saved) in GatesDraft.Maps)
            if (level is >= 1 and <= GatesDosMap.AreaCount && saved.Width == 32)
                maps[level] = RestoreMap(GatesDraft, level, saved);
    }

    private static Exploration CopyGatesDraft(Exploration source) => new()
    {
        Maps = new(source.Maps), Notes = new(source.Notes),
        Categories = new(source.Categories), Transitions = new(source.Transitions),
        DiscoveredSymbols = source.DiscoveredSymbols
    };

    private void ArchiveGatesDraftNotes()
    {
        foreach (var (key, value) in GatesDraft.Notes) CurrentExploration.Notes[key] = value;
        foreach (var (key, value) in GatesDraft.Categories) CurrentExploration.Categories[key] = value;
    }

    private void DetachGatesDraftAfterRewind(int level)
    {
        // A shrinking native cartography mask demonstrates a rewind, but not
        // the identity of the save. Do not copy future notes into it.
        ArchiveGatesDraftNotes();
        settings.OtherGames[GatesDraftProfile] = new Exploration();
        foreach (var map in maps.Values)
        {
            map.Notes.Clear();
            map.Categories.Clear();
        }
        // Unverified maps remain accessible in the archive only.
        foreach (var other in maps.Keys.Where(id => id != level).ToArray())
            maps.Remove(other);
        Overview.ResetFixtures();
        Persist();
    }
}
