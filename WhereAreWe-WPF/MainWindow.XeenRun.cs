#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private string XeenDraftProfile => standaloneXeenEdition is { } edition
        ? $"XeenScummActiveDraft{edition}" : "XeenDosActiveDraft";
    private string? xeenProcessKey;
    private bool IsXeenDosRun => game == Game.Xeen && session is DosBoxEobSession.XeenDosSession;
    private bool UsesXeenDraft => IsXeenDosRun || (game == Game.Xeen && session is XeenSession { IsCombined: false });
    private Exploration XeenDraft
    {
        get
        {
            if (!settings.OtherGames.TryGetValue(XeenDraftProfile, out var draft))
                settings.OtherGames[XeenDraftProfile] = draft = new Exploration();
            return draft;
        }
    }

    private void BeginXeenRun(string process)
    {
        if (xeenProcessKey == process) return;
        bool resume = settings.XeenDraftProcessKey == process;
        if (!resume)
        {
            ArchiveXeenNotes();
            settings.OtherGames[XeenDraftProfile] = new Exploration();
        }
        settings.XeenDraftProcessKey = xeenProcessKey = process;
        LoadXeenDraft();
    }

    private void ArchiveXeenNotes()
    {
        foreach (var (key, value) in XeenDraft.Notes) CurrentExploration.Notes[key] = value;
        foreach (var (key, value) in XeenDraft.Categories) CurrentExploration.Categories[key] = value;
    }

    private static Exploration CopyXeenDraft(Exploration source) => new()
    {
        Maps = new(source.Maps), Notes = new(source.Notes), Categories = new(source.Categories)
    };

    private void RememberXeenCheckpoint(string key)
    {
        SaveExploration();
        settings.XeenCheckpoints[key] = CopyXeenDraft(XeenDraft);
        while (settings.XeenCheckpoints.Count > 64)
            settings.XeenCheckpoints.Remove(settings.XeenCheckpoints.Keys.First());
        Persist();
    }

    private void RestoreXeenCheckpoint(string? key)
    {
        SaveExploration();
        ArchiveXeenNotes();
        settings.OtherGames[XeenDraftProfile] = key != null && settings.XeenCheckpoints.TryGetValue(key, out var saved)
            ? CopyXeenDraft(saved) : new Exploration();
        LoadXeenDraft();
    }

    private void LoadXeenDraft()
    {
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        position = null;
        foreach (var (level, snapshot) in XeenDraft.Maps)
            if (level is >= 1 and <= XeenSession.MapLimit && snapshot.Width == new LevelMap { Level = level }.Width)
                maps[level] = RestoreMap(XeenDraft, level, snapshot);
        CloseFieldPanel();
        UpdateLevels();
        Persist();
    }

    internal MapLibraryWindow.Entry[] XeenLibraryEntries()
    {
        var current = AvailableLevelIds().Where(level=>XeenSession.IncludesLevel(standaloneXeenEdition,level)).Select(level => new MapLibraryWindow.Entry(level,
            $"{Ui("Erkundet", "Explored")} · {XeenMapLabel(level)}", true, XeenLibraryLabel(level, !settings.EnglishUi)));
        var archive = CurrentExploration.Maps.Where(entry => XeenSession.IncludesLevel(standaloneXeenEdition,entry.Key) && entry.Value.Tiles.Length > 0 &&
            (!maps.TryGetValue(entry.Key, out var map) || classicUnverifiedLevels.Contains(entry.Key) ||
             !map.Tiles.SetEquals(entry.Value.Tiles) ||
             CurrentExploration.Notes.Keys.Any(key => key.StartsWith($"{entry.Key}:", StringComparison.Ordinal)) ||
             CurrentExploration.Categories.Keys.Any(key => key.StartsWith($"{entry.Key}:", StringComparison.Ordinal))))
            .OrderBy(entry => entry.Key).Select(entry => new MapLibraryWindow.Entry(entry.Key,
                $"{Ui("Archiv", "Archive")} · {XeenMapLabel(entry.Key)}", true,
                XeenLibraryLabel(entry.Key, !settings.EnglishUi), Archived: true));
        var reference = MapBookImport.LoadXeenMaps().Values.Where(map=>XeenSession.IncludesLevel(standaloneXeenEdition,map.Level)).Select(map => new MapLibraryWindow.Entry(map.Level,
            $"{Ui("Referenz", "Reference")} · {XeenMapLabel(map.Level)}",
            AlternateLabel: XeenLibraryLabel(map.Level, !settings.EnglishUi)));
        return [.. current, .. archive, .. reference];
    }

    private void DetachXeenDraftAfterRewind(LevelMap current)
    {
        // Native contraction without a unique archive match is not a slot.
        // Do not leak notes from the previous draft into the reloaded map.
        ArchiveXeenNotes();
        settings.OtherGames[XeenDraftProfile] = new Exploration();
        current.Notes.Clear();
        current.Categories.Clear();
        foreach (int other in maps.Keys.Where(id => id != current.Level).ToArray())
            maps.Remove(other);
        CloseFieldPanel();
        Overview.ResetFixtures();
        Persist();
    }
}
