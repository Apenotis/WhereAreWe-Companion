#nullable enable

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string Mm3DraftProfile = "Mm3ActiveDraft";
    private string? mm3ProcessKey;
    private bool mm3AllowInitialReceipt;

    private Exploration Mm3Draft
    {
        get
        {
            if (!settings.OtherGames.TryGetValue(Mm3DraftProfile, out var draft))
                settings.OtherGames[Mm3DraftProfile] = draft = new Exploration();
            return draft;
        }
    }

    internal void BeginMm3Run(string? processKey)
    {
        if (game != Game.Mm3 || (processKey != null && processKey == mm3ProcessKey)) return;
        var draft = Mm3Draft;
        bool resume = processKey != null && processKey == settings.Mm3DraftProcessKey;
        if (!resume)
        {
            SaveExploration();
            ArchiveMm3DraftNotes();
            settings.OtherGames[Mm3DraftProfile] = new Exploration();
        }
        mm3ProcessKey = processKey;
        mm3AllowInitialReceipt = !resume;
        settings.Mm3DraftProcessKey = processKey;
        mm3TransitionGuard.Reset();
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        position = null;
        if (resume)
            foreach (var (level, saved) in draft.Maps)
                if (level is (> 0 and <= 64) or 105 or 106 or Mm3DosMap.Overworld &&
                    saved.Width == new LevelMap { Level = level }.Width)
                    maps[level] = RestoreMap(draft, level, saved);
        CloseFieldPanel();
        UpdateLevels();
        Persist();
    }

    private static Exploration CopyMm3Draft(Exploration source) => new()
    {
        Maps = new(source.Maps), Notes = new(source.Notes),
        Categories = new(source.Categories), DiscoveredSymbols = source.DiscoveredSymbols
    };

    private void RememberMm3Checkpoint(string key)
    {
        SaveExploration();
        settings.Mm3Checkpoints[key] = CopyMm3Draft(Mm3Draft);
        while (settings.Mm3Checkpoints.Count > 64)
            settings.Mm3Checkpoints.Remove(settings.Mm3Checkpoints.Keys.First());
        Persist();
    }

    private void RestoreMm3Checkpoint(string? key)
    {
        SaveExploration();
        ArchiveMm3DraftNotes();
        var draft = key != null && settings.Mm3Checkpoints.TryGetValue(key, out var saved)
            ? CopyMm3Draft(saved) : new Exploration();
        settings.OtherGames[Mm3DraftProfile] = draft;
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        foreach (var (level, snapshot) in draft.Maps)
            if (level is (> 0 and <= 64) or 105 or 106 or Mm3DosMap.Overworld &&
                snapshot.Width == new LevelMap { Level = level }.Width)
                maps[level] = RestoreMap(draft, level, snapshot);
        CloseFieldPanel();
        UpdateLevels();
        Persist();
    }

    private void ArchiveMm3DraftNotes()
    {
        foreach (var (key, value) in Mm3Draft.Notes) CurrentExploration.Notes[key] = value;
        foreach (var (key, value) in Mm3Draft.Categories) CurrentExploration.Categories[key] = value;
    }

    private void DetachMm3DraftAfterRewind(int level)
    {
        // The shrinking native visit data proves a rewind, but not the slot.
        // Keep previous notes and unverified maps in the archive only.
        ArchiveMm3DraftNotes();
        settings.OtherGames[Mm3DraftProfile] = new Exploration();
        foreach (var map in maps.Values)
        {
            map.Notes.Clear();
            map.Categories.Clear();
        }
        foreach (int other in maps.Keys.Where(id => id != level).ToArray())
            maps.Remove(other);
        Overview.ResetFixtures();
        Persist();
    }

    internal MapLibraryWindow.Entry[] Mm3LibraryEntries() => [.. EobLibraryEntries(),
        .. MapBookImport.LoadMm3Maps().Values.Select(map =>
            new MapLibraryWindow.Entry(map.Level, $"{Ui("Referenz", "Reference")} · {MapLabelForReference(map, Game.Mm3)}",
                AlternateLabel: map.LocalTitle(!settings.EnglishUi)))];
}
