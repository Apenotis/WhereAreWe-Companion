#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Microsoft.Win32;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string EobNotesProfile = "eob-save-notes";
    private Exploration eobNotes = new();
    private bool IsEobGame => game is Game.Beholder or Game.DarkMoon or Game.MythDrannor;
    private bool HasLiveEobNotes => live && !demo && imported == null && IsEobGame;
    private bool UsesManualEobMapCheckpoint =>
        game is (Game.Beholder or Game.DarkMoon) && session is WhereAreWe.EyeOfTheBeholder.DosBoxEobSession;
    internal sealed record EobMapCheckpoint(int Level, int Block, Dictionary<int, int[]> Visits);
    internal enum EobCheckpointResult { Loaded, NoMap, WrongPosition }

    private static Exploration CopyNoteSet(Exploration? source) => new()
    {
        Notes = source == null ? new() : new(source.Notes),
        Categories = source == null ? new() : new(source.Categories)
    };

    private void RememberEobDraft(bool replaceEmpty = false)
    {
        // Preserve the most recent working copy without attaching it to a different party.
        string key = game.ToString();
        if (eobNotes.Notes.Count > 0 || eobNotes.Categories.Count > 0)
            settings.EobNoteDrafts[key] = CopyNoteSet(eobNotes);
        else if (replaceEmpty)
            settings.EobNoteDrafts.Remove(key);
        RecoverEobNotesButton.IsEnabled = settings.EobNoteDrafts.ContainsKey(key);
    }

    private void ReplaceEobNoteSet(Exploration? source, bool keepDraft)
    {
        if (keepDraft)
            RememberEobDraft();
        eobNotes = CopyNoteSet(source);
        foreach (var (level, map) in maps)
        {
            map.Notes.Clear();
            map.Categories.Clear();
            RestoreNotes(eobNotes, level, map);
        }
    }

    internal void ArchiveEobNotes(string key)
    {
        settings.EobSaveNotes[key] = CopyNoteSet(eobNotes);
        Persist();
    }

    internal void RestoreEobNotes(string key)
    {
        ReplaceEobNoteSet(settings.EobSaveNotes.GetValueOrDefault(key), keepDraft: true);
        Persist();
    }

    internal void ArchiveEobFileCheckpoint(string key, bool includeMap)
    {
        if (includeMap && position is { } current)
        {
            var visits = AvailableLevelIds()
                .ToDictionary(level => level, level => maps[level].Tiles.Order().ToArray());
            settings.EobSaveMaps[key] = new(current.Level, current.Block, visits);
        }
        ArchiveEobNotes(key);
    }

    internal sealed record EobAutomaticCheckpoint(EobMapCheckpoint Map, Exploration Notes);
    private string? AutomaticEobFileCheckpointPath(string key)
    {
        string prefix = $"{game}:file:";
        if (!key.StartsWith(prefix, StringComparison.Ordinal) || key.Length != prefix.Length + 64 ||
            !key.AsSpan(prefix.Length).ToArray().All(Uri.IsHexDigit))
            return null;
        return Path.Combine(Path.GetDirectoryName(preferencesPath)!, "EobDosCheckpoints", $"{game}-{key[prefix.Length..]}.json");
    }

    internal static bool StoreAutomaticEobFileCheckpoint(string target, EobAutomaticCheckpoint checkpoint)
    {
        string directory = Path.GetDirectoryName(target)!;
        string temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            Directory.CreateDirectory(directory);
            if (File.Exists(target))
                return false;
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                System.Text.Json.JsonSerializer.Serialize(stream, checkpoint);
            File.Move(temporary, target, overwrite: false);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private EobAutomaticCheckpoint? ReadAutomaticEobFileCheckpoint(string key)
    {
        if (AutomaticEobFileCheckpointPath(key) is not { } target)
            return null;
        try
        {
            using var stream = File.OpenRead(target);
            if (stream.Length is <= 0 or > 2 * 1024 * 1024)
                return null;
            var result = System.Text.Json.JsonSerializer.Deserialize<EobAutomaticCheckpoint>(stream);
            return result is { Map.Visits: not null, Notes.Notes: not null, Notes.Categories: not null } ? result : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (System.Text.Json.JsonException) { return null; }
    }

    internal bool TryArchiveAutomaticEobFileCheckpoint(WhereAreWe.EyeOfTheBeholder.EobDosSaveObserver.Save save)
    {
        if (!HasLiveEobNotes || game is not (Game.Beholder or Game.DarkMoon) || !WhereAreWe.EyeOfTheBeholder.EobDosSaveObserver.SamePosition(position, save.Position))
            return false;
        string key = $"{game}:file:{save.Identity}";
        // Never replace a hand-made checkpoint or notes for the same bytes.
        if (settings.EobSaveMaps.ContainsKey(key) || settings.EobSaveNotes.ContainsKey(key))
            return false;
        if (AutomaticEobFileCheckpointPath(key) is not { } target)
            return false;
        var visits = AvailableLevelIds()
            .ToDictionary(level => level, level => maps[level].Tiles.Order().ToArray());
        return StoreAutomaticEobFileCheckpoint(target,
            new(new(save.Position.Level, save.Position.Block, visits), CopyNoteSet(eobNotes)));
    }

    internal bool TryRestoreAutomaticEobFileCheckpoint(WhereAreWe.EyeOfTheBeholder.EobDosReloadObserver.Reload loaded)
    {
        if (!HasLiveEobNotes || game != Game.DarkMoon ||
            !WhereAreWe.EyeOfTheBeholder.EobDosSaveObserver.SamePosition(position, loaded.Position))
            return false;
        string key = $"{game}:file:{loaded.Identity}";
        if (!settings.EobSaveMaps.ContainsKey(key) && ReadAutomaticEobFileCheckpoint(key) == null)
            return false; // No recorded card: leave the current exploration untouched.
        return RestoreEobFileCheckpoint(key) == EobCheckpointResult.Loaded;
    }

    internal EobCheckpointResult RestoreEobFileCheckpoint(string key)
    {
        if (position is not { } current)
            return EobCheckpointResult.WrongPosition;
        var manual = settings.EobSaveMaps.GetValueOrDefault(key);
        var automatic = manual == null ? ReadAutomaticEobFileCheckpoint(key) : null;
        var checkpoint = manual ?? automatic?.Map;
        if (checkpoint != null && (checkpoint.Level != current.Level || checkpoint.Block != current.Block))
            return EobCheckpointResult.WrongPosition;
        var visits = checkpoint?.Visits
            .Where(item => item.Key >= 1 && item.Key <= LevelCount && item.Value is { Length: <= 1024 })
            .ToDictionary(item => item.Key, item => item.Value.Where(tile => tile is >= 0 and < 1024).ToArray())
            ?? new Dictionary<int, int[]>();
        visits[current.Level] = (visits.GetValueOrDefault(current.Level) ?? []).Append(current.Block).Distinct().ToArray();
        ReplaceEobNoteSet(manual != null || automatic == null
            ? settings.EobSaveNotes.GetValueOrDefault(key)
            : automatic.Notes, keepDraft: true);
        StopFollowing();
        CloseFieldPanel();
        Overview.ResetFixtures();
        ApplyEobCheckpointExploration(current, visits);
        UpdateLevels();
        Overview.Fit();
        Refresh();
        Persist();
        return checkpoint == null ? EobCheckpointResult.NoMap : EobCheckpointResult.Loaded;
    }

    private void UpdateEobNotesButtons()
    {
        SaveEobNotesButton.Content = Ui("Notizen beim Spielstand speichern…", "Save notes for a savegame…");
        LoadEobNotesButton.Content = Ui("Notizen zum Spielstand laden…", "Load notes for a savegame…");
        NewEobNotesButton.Content = Ui("Neue Partie ohne Notizen", "New run without notes");
        RecoverEobNotesButton.Content = Ui("Letzten Notizentwurf öffnen", "Open last note draft");
        if (UsesManualEobMapCheckpoint)
        {
            SaveEobNotesButton.Content = Ui("Karte und Notizen zum Spielstand speichern…", "Save map and notes for this savegame…");
            LoadEobNotesButton.Content = Ui("Karte und Notizen zum Spielstand laden…", "Load map and notes for this savegame…");
        }
        RecoverEobNotesButton.IsEnabled = settings.EobNoteDrafts.ContainsKey(game.ToString());
        bool automatic = session is WhereAreWe.EyeOfTheBeholder.DosBoxEobSession dos && dos.HasGogCheckpoints;
        SaveEobNotesButton.Visibility = LoadEobNotesButton.Visibility = automatic ? Visibility.Collapsed : Visibility.Visible;
        EobNotesHint.Text = automatic
            ? Ui("Beim Speichern und Laden im Spiel übernimmt der Mapper die Notizen automatisch.",
                "When you save and load in-game, the Mapper handles notes automatically.")
            : HasClassicSaveHint
                ? Ui("Beim Speichern im Spiel legt der Mapper eine separate Kopie von Karte und Notizen an. Nach dem Laden wähle den Spielstand hier aus.",
                    "When you save in-game, the Mapper keeps a separate copy of the map and notes. After loading, select that save here.")
            : UsesManualEobMapCheckpoint
                ? Ui("Wähle direkt nach dem Speichern oder Laden dieselbe Datei hier aus. Ohne gespeicherten Kartenstand beginnt die Karte am aktuellen Feld. Die Spieldatei bleibt unverändert.",
                    "Select the same file directly after saving or loading. Without a recorded map, exploration starts at the current tile. The game file is not changed.")
                : Ui("Wähle nach dem Speichern oder Laden im Spiel dieselbe Datei hier aus. Die Spieldatei bleibt unverändert.",
                    "After saving or loading in-game, select the same file here. The game file is not changed.");
    }

    private bool HasClassicSaveHint =>
        UsesManualEobMapCheckpoint && session is WhereAreWe.EyeOfTheBeholder.DosBoxEobSession dos && dos.HasClassicSaveObserver;

    private string? PickEobNoteSave(bool save)
    {
        if (!HasLiveEobNotes)
            return null;
        var dialog = new OpenFileDialog
        {
            Title = save ? Ui("Soeben gespeicherten Spielstand auswählen", "Select the savegame just saved in-game")
                : Ui("Im Spiel geladenen Spielstand auswählen", "Select the savegame loaded in-game"),
            Filter = Ui("Spielstände|*.sav;*.???|Alle Dateien|*.*", "Savegames|*.sav;*.???|All files|*.*")
        };
        if (dialog.ShowDialog(this) != true)
            return null;
        string? identity = EobSaveFileIdentity(dialog.FileName);
        if (identity != null)
            return $"{game}:file:{identity}";
        MessageBox.Show(this, Ui("Die Spieldatei konnte nicht gelesen werden.", "The save file could not be read."),
            Ui("Kartennotizen", "Map notes"), MessageBoxButton.OK, MessageBoxImage.Warning);
        return null;
    }

    internal static string? EobSaveFileIdentity(string file)
    {
        try
        {
            var info = new FileInfo(file);
            using var input = File.OpenRead(info.FullName);
            long length = input.Length, stamp = info.LastWriteTimeUtc.Ticks;
            if (length is <= 0 or > 16 * 1024 * 1024)
                return null;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData(Encoding.UTF8.GetBytes(info.FullName.ToUpperInvariant()));
            hash.AppendData(SHA256.HashData(input));
            info.Refresh();
            return info.Exists && info.Length == length && info.LastWriteTimeUtc.Ticks == stamp
                ? Convert.ToHexString(hash.GetHashAndReset()) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private void SaveEobNotesForFile(object sender, RoutedEventArgs e)
    {
        if (PickEobNoteSave(save: true) is not { } key)
            return;
        if ((settings.EobSaveNotes.ContainsKey(key) || ReadAutomaticEobFileCheckpoint(key) != null) && MessageBox.Show(this,
                Ui("Die Mapper-Daten zu diesem Spielstand ersetzen?", "Replace the Mapper data for this savegame?"),
                Ui("Kartennotizen", "Map notes"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        ArchiveEobFileCheckpoint(key, UsesManualEobMapCheckpoint);
        Status.Text = UsesManualEobMapCheckpoint
            ? Ui("Karte und Notizen für diesen Spielstand gespeichert.", "Map and notes saved for this savegame.")
            : Ui("Notizen für diesen Spielstand gespeichert.", "Notes saved for this savegame.");
    }

    private void LoadEobNotesForFile(object sender, RoutedEventArgs e)
    {
        if (PickEobNoteSave(save: false) is not { } key)
            return;
        if (UsesManualEobMapCheckpoint)
        {
            Status.Text = RestoreEobFileCheckpoint(key) switch
            {
                EobCheckpointResult.Loaded => Ui("Karte und Notizen für diesen Spielstand geladen.", "Map and notes loaded for this savegame."),
                EobCheckpointResult.NoMap => Ui("Kein Kartenstand gespeichert. Die Karte beginnt am aktuellen Feld.",
                    "No map was recorded. Exploration starts at the current tile."),
                _ => Ui("Die Gruppe steht nicht an der gespeicherten Position. Lade denselben Spielstand im Spiel und wähle ihn erneut aus.",
                    "The party is not at the recorded position. Load the same savegame in-game and select it again.")
            };
            return;
        }
        bool found = settings.EobSaveNotes.ContainsKey(key);
        RestoreEobNotes(key);
        Refresh();
        Status.Text = found ? Ui("Notizen für diesen Spielstand geladen.", "Notes loaded for this savegame.")
            : Ui("Für diesen Spielstand sind noch keine Notizen gespeichert.", "No notes have been saved for this savegame.");
    }

    private void StartNewEobNotes(object sender, RoutedEventArgs e)
    {
        ReplaceEobNoteSet(null, keepDraft: true);
        Persist();
        Refresh();
    }

    private void RecoverEobNotes(object sender, RoutedEventArgs e)
    {
        if (settings.EobNoteDrafts.TryGetValue(game.ToString(), out var draft))
        {
            ReplaceEobNoteSet(draft, keepDraft: true);
            Persist();
            Refresh();
        }
    }
}
