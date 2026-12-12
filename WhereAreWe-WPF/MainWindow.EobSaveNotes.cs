#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string EobNotesProfile = "eob-save-notes";
    private Exploration eobNotes = new();
    private bool IsEobGame => game is Game.Beholder or Game.DarkMoon or Game.MythDrannor;
    private bool HasLiveEobNotes => live && !demo && imported == null && IsEobGame;
    private bool UsesScummDarkMoonCheckpoint => game == Game.DarkMoon &&
        session is WhereAreWe.EyeOfTheBeholder.ScummVmLivePosition;
    private bool UsesManualEobMapCheckpoint =>
        UsesScummDarkMoonCheckpoint ||
        (game is (Game.Beholder or Game.DarkMoon) && session is WhereAreWe.EyeOfTheBeholder.DosBoxEobSession);
    internal sealed record EobMapCheckpoint(int Level, int Block, Dictionary<int, int[]> Visits)
    {
        public Dictionary<int, SavedLevel>? Fixtures { get; init; }
        public Dictionary<string, TransitionTarget>? Transitions { get; init; }
    }

    private EobMapCheckpoint CaptureEobCheckpoint(int level, int block)
    {
        int[] areas = AvailableLevelIds();
        var visits = areas.ToDictionary(area => area, area => maps[area].Tiles.Order().ToArray());
        var fixtures = areas.Where(area => !maps[area].CheckpointFixturesUnavailable)
            .ToDictionary(area => area, area => CaptureExploredLevel(maps[area]));
        return new(level, block, visits) { Fixtures = fixtures, Transitions = CaptureKnownEobTransitions(visits, eobLiveTransitions) };
    }
    private static Dictionary<string, TransitionTarget> CaptureKnownEobTransitions(Dictionary<int, int[]> visits,
        Dictionary<string, TransitionTarget>? transitions)
    {
        if (transitions == null || transitions.Count == 0) return new();
        var known = visits.ToDictionary(pair => pair.Key, pair => pair.Value.ToHashSet());
        var result = new Dictionary<string, TransitionTarget>();
        foreach (var (key, target) in transitions)
        {
            int colon = key.IndexOf(':');
            if (target == null || colon <= 0 ||
                !int.TryParse(key.AsSpan(0, colon), out int level) || !int.TryParse(key.AsSpan(colon + 1), out int block) ||
                known.GetValueOrDefault(level)?.Contains(block) != true ||
                known.GetValueOrDefault(target.Level)?.Contains(target.Block) != true)
                continue;
            result[$"{level}:{block}"] = target;
        }
        return result;
    }

    internal enum EobCheckpointResult { Loaded, NoMap, WrongPosition, Unreadable }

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
        EobNotesAdvanced.Header = Ui("Kartennotizen verwalten", "Manage map notes");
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
            settings.EobSaveMaps[key] = CaptureEobCheckpoint(current.Level, current.Block);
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

    private static bool HasReadableEobVisits(EobMapCheckpoint? checkpoint) =>
        checkpoint?.Visits != null && checkpoint.Visits.Values.All(tiles => tiles != null);

    private EobCheckpointResult FindEobFileCheckpoint(string key, out EobAutomaticCheckpoint? result)
    {
        result = null;
        if (settings.EobSaveMaps.TryGetValue(key, out var manual))
        {
            var notes = settings.EobSaveNotes.GetValueOrDefault(key);
            if (!HasReadableEobVisits(manual) || (notes != null && (notes.Notes == null || notes.Categories == null)))
                return EobCheckpointResult.Unreadable;
            result = new(manual!, notes ?? new());
            return EobCheckpointResult.Loaded;
        }
        if (AutomaticEobFileCheckpointPath(key) is not { } target)
            return EobCheckpointResult.NoMap;
        try
        {
            using var stream = File.OpenRead(target);
            if (stream.Length is <= 0 or > 2 * 1024 * 1024)
                return EobCheckpointResult.Unreadable;
            var stored = System.Text.Json.JsonSerializer.Deserialize<EobAutomaticCheckpoint>(stream);
            if (stored is not { Notes.Notes: not null, Notes.Categories: not null } || !HasReadableEobVisits(stored.Map))
                return EobCheckpointResult.Unreadable;
            result = stored;
            return EobCheckpointResult.Loaded;
        }
        catch (FileNotFoundException) { return EobCheckpointResult.NoMap; }
        catch (DirectoryNotFoundException) { return EobCheckpointResult.NoMap; }
        catch (IOException) { return EobCheckpointResult.Unreadable; }
        catch (UnauthorizedAccessException) { return EobCheckpointResult.Unreadable; }
        catch (System.Text.Json.JsonException) { return EobCheckpointResult.Unreadable; }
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
        return StoreAutomaticEobFileCheckpoint(target,
            new(CaptureEobCheckpoint(save.Position.Level, save.Position.Block), CopyNoteSet(eobNotes)));
    }

    internal bool ApplyConfirmedEobDosReload(EobDosReloadObserver.Reload loaded, DungeonGeometry geometry)
    {
        if (!HasLiveEobNotes || game is not (Game.Beholder or Game.DarkMoon) ||
            !EobDosSaveObserver.SamePosition(position, loaded.Position) ||
            loaded.Identity.Length != 64 || !loaded.Identity.All(Uri.IsHexDigit))
            return false;

        string key = $"{game}:file:{loaded.Identity}";
        var result = FindEobFileCheckpoint(key, out var saved);
        if (result == EobCheckpointResult.Unreadable)
            return false;
        if (saved != null)
            return ApplyEobFileCheckpoint(key, saved) == EobCheckpointResult.Loaded;
        // A unique native reload is confirmed but no Mapper snapshot exists.
        // The DOS games may not supply authoritative visits; start from the confirmed
        // party position and track new steps instead of inheriting old paths.
        // Unverified levels and notes stay recoverable, not active in this run.
        ReplaceEobNoteSet(settings.EobSaveNotes.GetValueOrDefault(key), keepDraft: true);
        StopFollowing();
        CloseFieldPanel();
        ApplyEobCheckpointExploration(loaded.Position, new());
        ApplyClassicLiveSample(loaded.Position, geometry, fromRestore: true);
        Overview.Fit();
        Persist();
        return true;
    }

    internal EobCheckpointResult RestoreEobFileCheckpoint(string key) =>
        FindEobFileCheckpoint(key, out var saved) == EobCheckpointResult.Unreadable
            ? EobCheckpointResult.Unreadable
            : ApplyEobFileCheckpoint(key, saved);

    private EobCheckpointResult ApplyEobFileCheckpoint(string key, EobAutomaticCheckpoint? saved)
    {
        if (position is not { } current)
            return EobCheckpointResult.WrongPosition;
        var checkpoint = saved?.Map;
        if (checkpoint != null && (checkpoint.Level != current.Level || checkpoint.Block != current.Block))
            return EobCheckpointResult.WrongPosition;
        var visits = checkpoint?.Visits
            .Where(item => item.Key >= 1 && item.Key <= LevelCount && item.Value is { Length: <= 1024 })
            .ToDictionary(item => item.Key, item => item.Value.Where(tile => tile is >= 0 and < 1024).ToArray())
            ?? new Dictionary<int, int[]>();
        visits[current.Level] = (visits.GetValueOrDefault(current.Level) ?? []).Append(current.Block).Distinct().ToArray();
        ReplaceEobNoteSet(saved?.Notes ?? settings.EobSaveNotes.GetValueOrDefault(key), keepDraft: true);
        StopFollowing();
        CloseFieldPanel();
        Overview.ResetFixtures();
        ApplyEobCheckpointExploration(current, visits, checkpoint?.Fixtures, checkpoint?.Transitions);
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
        EobNotesAdvanced.Header = Ui("Kartennotizen verwalten", "Manage map notes");
        RecoverEobNotesButton.IsEnabled = settings.EobNoteDrafts.ContainsKey(game.ToString());
        bool automatic = session is WhereAreWe.EyeOfTheBeholder.DosBoxEobSession dos && dos.HasGogCheckpoints;
        SaveEobNotesButton.Visibility = LoadEobNotesButton.Visibility = automatic ? Visibility.Collapsed : Visibility.Visible;
        EobNotesHint.Text = automatic
            ? Ui("Beim Speichern und Laden im Spiel übernimmt der Mapper die Notizen automatisch.",
                "When you save and load in-game, the Mapper handles notes automatically.")
            : HasClassicSaveHint
                ? Ui("Beim Speichern im Spiel legt der Mapper eine separate Kopie von Karte und Notizen an. Nach dem Laden wähle den Spielstand hier aus.",
                    "When you save in-game, the Mapper keeps a separate copy of the map and notes. After loading, select that save here.")
            : UsesScummDarkMoonCheckpoint
                ? Ui("Wähle nach dem Speichern oder Laden in ScummVM dieselbe Datei hier aus. Ohne Mapper-Kartenstand bleibt die Live-Karte erhalten.",
                    "After saving or loading in ScummVM, select the same file here. If no map was recorded, the live map is kept.")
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
        if (UsesScummDarkMoonCheckpoint && !IsScummDarkMoonSave(dialog.FileName))
        {
            MessageBox.Show(this, Ui("Wähle einen Darkmoon-Spielstand aus ScummVM.", "Select a Darkmoon save from ScummVM."),
                Ui("Kartennotizen", "Map notes"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }
        string? identity = EobSaveFileIdentity(dialog.FileName);
        if (identity != null)
            return $"{game}:file:{identity}";
        MessageBox.Show(this, Ui("Die Spieldatei konnte nicht gelesen werden.", "The save file could not be read."),
            Ui("Kartennotizen", "Map notes"), MessageBoxButton.OK, MessageBoxImage.Warning);
        return null;
    }

    internal static bool IsScummDarkMoonSave(string file)
    {
        try
        {
            using var input = File.OpenRead(file);
            if (input.Length is < 9 or > 16 * 1024 * 1024) return false;
            bool compressed = input.ReadByte() == 0x1f && input.ReadByte() == 0x8b;
            input.Position = 0;
            using var inflate = compressed ? new System.IO.Compression.GZipStream(input,
                System.IO.Compression.CompressionMode.Decompress, leaveOpen: true) : null;
            Stream reader = inflate != null ? inflate : input;
            Span<byte> header = stackalloc byte[9];
            reader.ReadExactly(header);
            // ScummVM Kyra save header: WWSV plus the engine game identifier.
            return header[..4].SequenceEqual("WWSV"u8) && header[4] == 6 &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(header[5..]) > 0;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (InvalidDataException) { return false; }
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
        if ((settings.EobSaveNotes.ContainsKey(key) || FindEobFileCheckpoint(key, out _) != EobCheckpointResult.NoMap) && MessageBox.Show(this,
                Ui("Die Mapper-Daten zu diesem Spielstand ersetzen?", "Replace the Mapper data for this savegame?"),
                Ui("Kartennotizen", "Map notes"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        ArchiveEobFileCheckpoint(key, UsesManualEobMapCheckpoint);
        Status.Text = UsesManualEobMapCheckpoint
            ? Ui("Karte und Notizen für diesen Spielstand gespeichert.", "Map and notes saved for this savegame.")
            : Ui("Notizen für diesen Spielstand gespeichert.", "Notes saved for this savegame.");
    }

    internal EobCheckpointResult RestoreScummDarkMoonCheckpoint(string key)
    {
        if (settings.EobSaveMaps.ContainsKey(key))
            return RestoreEobFileCheckpoint(key);

        // A pre-existing notes-only slot or an unrecorded file is not proof of
        // a native map reset. Preserve live exploration and the existing draft.
        RestoreEobNotes(key);
        Refresh();
        return EobCheckpointResult.NoMap;
    }

    private void LoadEobNotesForFile(object sender, RoutedEventArgs e)
    {
        if (PickEobNoteSave(save: false) is not { } key)
            return;
        if (UsesManualEobMapCheckpoint)
        {
            var result = UsesScummDarkMoonCheckpoint ? RestoreScummDarkMoonCheckpoint(key) : RestoreEobFileCheckpoint(key);
            Status.Text = result switch
            {
                EobCheckpointResult.Loaded => Ui("Karte und Notizen für diesen Spielstand geladen.", "Map and notes loaded for this savegame."),
                EobCheckpointResult.NoMap when UsesScummDarkMoonCheckpoint =>
                    Ui("Kein Mapper-Kartenstand für diese Datei. Die Live-Karte bleibt erhalten.",
                        "No map was recorded for this file. The live map was kept."),
                EobCheckpointResult.NoMap => Ui("Kein Kartenstand gespeichert. Die Karte beginnt am aktuellen Feld.",
                    "No map was recorded. Exploration starts at the current tile."),
                EobCheckpointResult.Unreadable => Ui("Die Mapper-Sicherung konnte nicht gelesen werden. Karte und Notizen bleiben unverändert.",
                    "The Mapper checkpoint could not be read. The map and notes were left unchanged."),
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
