#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class EobDosExplorationChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                CheckAutomaticSaveObserver(false);
                CheckAutomaticSaveObserver(true);
                foreach (var (name, layout, level, route) in new (string, DosEobLayout, int, int[])[]
                {
                    ("EotB I DE", DosEobLayout.German, 1, [490,491,492,461,490]),
                    ("EotB I EN", DosEobLayout.English, 1, [490,491,492,461,490]),
                    ("EotB II DE", DosEobLayout.DarkMoonGerman, 4, [171,203,171]),
                    ("EotB II EN 1.0", DosEobLayout.DarkMoonEnglish, 4, [171,203,171]),
                    ("EotB II EN GOG 1.1", DosEobLayout.DarkMoonGogEnglish, 4, [171,203,171])
                })
                {
                    // Replay the positions recorded on the original GOG emulators through the
                    // DOS decoder and production WPF update, without touching any game saves.
                    string prefs = Path.Combine(Path.GetTempPath(), "wa-eob-dos-check-" + Guid.NewGuid(), "prefs.json");
                    Directory.CreateDirectory(Path.GetDirectoryName(prefs)!);
                    File.WriteAllText(prefs, """{"Maps":{"7":{"Width":32,"Tiles":[40]},"1":{"Width":32,"Tiles":[40]},"4":{"Width":32,"Tiles":[40]}}}""");
                    var window = new MainWindow(prefs);
                    try
                    {
                        var canvas = (MapCanvas)window.FindName("Overview");
                        var levels = (System.Windows.Controls.ComboBox)window.FindName("Levels");
                        var cumulative = new HashSet<int>();
                        foreach (int block in route)
                        {
                            var bytes = new byte[DosEobSnapshot.DataSegmentSize];
                            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(layout.PositionOffset), (ushort)level);
                            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(layout.PositionOffset + (layout.DarkMoon ? 4 : 2)), (ushort)block);
                            if (!DosEobSnapshot.TryRead(bytes, layout, out var decoded))
                                throw new InvalidOperationException($"{name}: valid DOS frame was rejected.");
                            window.ApplyClassicLiveSample(decoded.Position, decoded.ReadGeometry());
                            cumulative.Add(block);
                            if (levels.Items.Count != 2 || levels.Visibility != System.Windows.Visibility.Collapsed)
                                throw new InvalidOperationException($"{name}: unvisited levels appeared in the quick selector.");
                            if (canvas.Party != block || canvas.Map?.Tiles.SetEquals(cumulative) != true)
                                throw new InvalidOperationException($"{name}: only the current tile survived at block {block}; expected {cumulative.Count}.");
                        }
                        CheckLibrary(window, level);
                        var early = new HashSet<int>(cumulative);
                        int origin = route[^1];
                        window.ArchiveEobFileCheckpoint("early-version", includeMap: true);
                        var emptyMap = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                            new byte[DungeonGeometry.WallFlagCount]) { NativeVisitsAreCurrent = false };
                        DungeonPosition At(int area, int block)
                        {
                            if (!DungeonPosition.TryDecode(area, block, 0, out var current, 14))
                                throw new InvalidOperationException("Bad test position.");
                            return current;
                        }
                        window.ApplyClassicLiveSample(At(level, origin + 5), emptyMap);
                        window.ApplyClassicLiveSample(At(level + 1, 200), emptyMap);
                        if (window.RestoreEobFileCheckpoint("early-version") != MainWindow.EobCheckpointResult.WrongPosition ||
                            canvas.Map?.Level != level + 1)
                            throw new InvalidOperationException("Selecting a save while elsewhere must not alter the map.");
                        window.ApplyClassicLiveSample(At(level, origin), emptyMap);
                        window.ArchiveEobFileCheckpoint("later-version", includeMap: true);
                        if (window.RestoreEobFileCheckpoint("early-version") != MainWindow.EobCheckpointResult.Loaded ||
                            canvas.Map?.Tiles.SetEquals(early) != true ||
                            window.EobLibraryEntries().Count(entry => !entry.Archived) != 1)
                            throw new InvalidOperationException("The earlier save retained newer tiles or levels.");
                        if (window.RestoreEobFileCheckpoint("later-version") != MainWindow.EobCheckpointResult.Loaded ||
                            canvas.Map?.Tiles.Contains(origin + 5) != true ||
                            window.EobLibraryEntries().Count(entry => !entry.Archived) != 2)
                            throw new InvalidOperationException("The later save did not restore its distinct map.");
                        if (window.RestoreEobFileCheckpoint("unrecorded") != MainWindow.EobCheckpointResult.NoMap ||
                            canvas.Map?.Tiles.SetEquals([origin]) != true ||
                            window.EobLibraryEntries().All(entry => !entry.Archived || entry.Level != level + 1))
                            throw new InvalidOperationException("An unrecorded save must start at the party while preserving archived maps.");
                        Console.WriteLine($"PASS {name}: separate map checkpoints, exact return and safe fallback verified.");
                        Console.WriteLine($"PASS {name}: WPF kept {cumulative.Count} known tiles; library hides previous runs by default.");
                    }
                    finally { window.Close(); }
                }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("DOS classic exploration check failed.", error);
    }

    internal static void VerifyNativeSave(string path, bool darkMoon)
    {
        byte[] source = File.ReadAllBytes(path);
        string root = Path.Combine(Path.GetTempPath(), "wa-classic-native-capture-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        string target = Path.Combine(root, darkMoon ? "EOBDATA0.SAV" : "EOBDATA.SAV");
        var observer = new EobDosSaveObserver(root, darkMoon);
        if (!DungeonPosition.TryDecode(darkMoon ? 4 : 1, darkMoon ? 171 : 490, darkMoon ? 2 : 0, out var live))
            throw new InvalidOperationException("Bad real fixture position.");
        if (observer.ReadNewSave(live) != null)
            throw new InvalidOperationException("Empty baseline produced a checkpoint.");
        File.WriteAllBytes(target, source);
        if (observer.ReadNewSave(live) != null)
            throw new InvalidOperationException("Native save did not settle across two observations.");
        var capture = observer.ReadNewSave(live);
        if (capture?.Identity != MainWindow.EobSaveFileIdentity(target) ||
            !source.AsSpan().SequenceEqual(File.ReadAllBytes(path)) ||
            !source.AsSpan().SequenceEqual(File.ReadAllBytes(target)) ||
            observer.ReadNewSave(live) != null)
            throw new InvalidOperationException("Native save did not produce exactly one read-only observation.");
        Console.WriteLine($"PASS EOB {(darkMoon ? "II" : "I")} native GOG save copy: validated position, matching identity and unchanged bytes.");
    }

    private static void CheckAutomaticSaveObserver(bool darkMoon)
    {
        string root = Path.Combine(Path.GetTempPath(), "wa-classic-autosave-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        string file = Path.Combine(root, darkMoon ? "EOBDATA0.SAV" : "EOBDATA.SAV");
        int area = darkMoon ? 4 : 1, block = darkMoon ? 171 : 490;
        var samples = new EobDosSaveObserver(root, darkMoon);
        DungeonPosition At(int b)
        {
            if (!DungeonPosition.TryDecode(area, b, 0, out var current))
                throw new InvalidOperationException("Bad test position.");
            return current;
        }
        byte[] bytes = new byte[darkMoon ? 46891 : 33101];
        int offset = darkMoon ? 2090 : 1458;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)area);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + (darkMoon ? 4 : 2)), (ushort)block);
        int sequence = 0;
        void Write(byte[] data)
        {
            File.WriteAllBytes(file, data);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(++sequence));
        }
        Write(bytes);
        if (samples.ReadNewSave(At(block)) != null)
            throw new InvalidOperationException("Old save was captured when attaching.");
        Write([1, 2]);
        if (samples.ReadNewSave(At(block)) != null)
            throw new InvalidOperationException("Partial save was accepted.");
        Write(bytes);
        if (samples.ReadNewSave(At(block)) != null)
            throw new InvalidOperationException("A fresh save was accepted without settling.");
        using (var locked = File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            if (samples.ReadNewSave(At(block)) != null)
                throw new InvalidOperationException("An actively written save was accepted.");
        var first = samples.ReadNewSave(At(block)) ?? throw new InvalidOperationException("No valid write observed.");
        if (samples.ReadNewSave(At(block)) != null || first.Identity != MainWindow.EobSaveFileIdentity(file))
            throw new InvalidOperationException("Duplicate capture or mismatch with the manual key.");
        bytes[99]++;
        Write(bytes);
        if (samples.ReadNewSave(At(block)) != null)
            throw new InvalidOperationException("Second version was accepted without settling.");
        var second = samples.ReadNewSave(At(block)) ?? throw new InvalidOperationException("Overwrite was skipped.");
        if (first.Identity == second.Identity)
            throw new InvalidOperationException("Overwritten saves share an identity.");
        bytes[99]++;
        Write(bytes);
        if (samples.ReadNewSave(At(block + 1)) != null || samples.ReadNewSave(At(block + 1)) != null ||
            samples.ReadNewSave(At(block)) != null)
            throw new InvalidOperationException("An uncorroborated save was used after a movement.");
        if (darkMoon)
        {
            bytes[99]++;
            Write(bytes);
            File.WriteAllBytes(Path.Combine(root, "EOBDATA1.SAV"), bytes);
            if (samples.ReadNewSave(At(block)) != null || samples.ReadNewSave(At(block)) != null)
                throw new InvalidOperationException("Ambiguous simultaneous slot changes were accepted.");
            bytes[99]++;
            string otherSlot = Path.Combine(root, "EOBDATA1.SAV");
            File.WriteAllBytes(otherSlot, bytes);
            File.SetLastWriteTimeUtc(otherSlot, DateTime.UtcNow.AddSeconds(20));
            if (samples.ReadNewSave(At(block)) != null)
                throw new InvalidOperationException("Other slot was accepted without settling.");
            var other = samples.ReadNewSave(At(block));
            if (other == null || other.Identity != MainWindow.EobSaveFileIdentity(otherSlot))
                throw new InvalidOperationException("Independent slot was not captured.");
        }
        string prefs = Path.Combine(root, "prefs.json");
        var geo = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
            new byte[DungeonGeometry.WallFlagCount]) { NativeVisitsAreCurrent = false };
        {
            string game = darkMoon ? "DarkMoon" : "Beholder";
            void PickGame(MainWindow w)
            {
                var method = typeof(MainWindow).GetMethod("SwitchGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                method.Invoke(w, [Enum.Parse(method.GetParameters()[0].ParameterType, game)]);
            }
            MainWindow.Exploration Notes(MainWindow w) => (MainWindow.Exploration)typeof(MainWindow)
                .GetField("eobNotes", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(w)!;
            var window = new MainWindow(prefs);
            try
            {
                PickGame(window);
                window.ApplyClassicLiveSample(At(block), geo);
                Notes(window).Notes[$"{area}:{block}"] = "First version";
                if (!window.TryArchiveAutomaticEobFileCheckpoint(first))
                    throw new InvalidOperationException("Automatic capture did not write the mapper checkpoint.");
                window.ApplyClassicLiveSample(At(block + 1), geo);
                PickGame(window);
                window.ApplyClassicLiveSample(At(block), geo);
                Notes(window).Notes[$"{area}:{block}"] = "Second version";
                if (window.TryArchiveAutomaticEobFileCheckpoint(first) || !window.TryArchiveAutomaticEobFileCheckpoint(second))
                    throw new InvalidOperationException("Checkpoint update did not keep separate versions.");
            }
            finally { window.Close(); }
            window = new MainWindow(prefs);
            try
            {
                var canvas = (MapCanvas)window.FindName("Overview");
                PickGame(window);
                window.ApplyClassicLiveSample(At(block), geo);
                if (window.RestoreEobFileCheckpoint(game + ":file:" + first.Identity) != MainWindow.EobCheckpointResult.Loaded ||
                    canvas.Map?.Tiles.SetEquals([block]) != true ||
                    Notes(window).Notes.GetValueOrDefault($"{area}:{block}") != "First version" ||
                    window.RestoreEobFileCheckpoint(game + ":file:" + second.Identity) != MainWindow.EobCheckpointResult.Loaded ||
                    canvas.Map?.Tiles.SetEquals([block, block + 1]) != true ||
                    Notes(window).Notes.GetValueOrDefault($"{area}:{block}") != "Second version")
                    throw new InvalidOperationException("Persisted checkpoints were crossed or overwritten on restart.");
                if (darkMoon)
                {
                    if (window.TryRestoreAutomaticEobFileCheckpoint(new("unrecorded", At(block), 1)) ||
                        canvas.Map?.Tiles.SetEquals([block, block + 1]) != true ||
                        !window.TryRestoreAutomaticEobFileCheckpoint(new(first.Identity, At(block), 2)) ||
                        canvas.Map?.Tiles.SetEquals([block]) != true ||
                        Notes(window).Notes.GetValueOrDefault($"{area}:{block}") != "First version")
                        throw new InvalidOperationException("Live restore did not protect unknown data or replace the exact prior map and notes.");
                }
            }
            finally { window.Close(); }
        }
        string raceFile = Path.Combine(root, "race", "checkpoint.json");
        var one = new MainWindow.EobAutomaticCheckpoint(new(area, block, new() { [area] = [block] }),
            new MainWindow.Exploration { Notes = new() { ["race"] = "One" } });
        var two = new MainWindow.EobAutomaticCheckpoint(new(area, block, new() { [area] = [block, block + 1] }),
            new MainWindow.Exploration { Notes = new() { ["race"] = "Two" } });
        var a = Task.Run(() => MainWindow.StoreAutomaticEobFileCheckpoint(raceFile, one));
        var b = Task.Run(() => MainWindow.StoreAutomaticEobFileCheckpoint(raceFile, two));
        Task.WaitAll(a, b);
        var persisted = System.Text.Json.JsonSerializer.Deserialize<MainWindow.EobAutomaticCheckpoint>(File.ReadAllText(raceFile))!;
        if (a.Result == b.Result || persisted.Notes.Notes["race"] != (a.Result ? "One" : "Two") ||
            persisted.Map.Visits[area].Length != (a.Result ? 1 : 2) ||
            Directory.EnumerateFiles(Path.GetDirectoryName(raceFile)!, "*.tmp").Any())
            throw new InvalidOperationException("Concurrent saves overwrote or mixed a checkpoint.");
        Console.WriteLine($"PASS EOB {(darkMoon ? "II" : "I")}: observation, separate slots and versions, restart and atomic no-overwrite.");
    }

    private static void CheckLibrary(MainWindow window, int activeLevel)
    {
        var entries = window.EobLibraryEntries();
        if (entries.Count(entry => !entry.Archived) != 1 || entries.Single(entry => !entry.Archived).Level != activeLevel ||
            !entries.Any(entry => entry.Archived && entry.Level == 7))
            throw new InvalidOperationException("The library failed to distinguish the current level from an older team's map.");
        var library = new MapLibraryWindow("EotB", entries, false);
        try
        {
            var panel = (System.Windows.Controls.DockPanel)library.Content;
            var filters = (System.Windows.Controls.StackPanel)panel.Children[0];
            var toggle = filters.Children.OfType<System.Windows.Controls.CheckBox>().Single();
            var maps = panel.Children.OfType<System.Windows.Controls.ListBox>().Single();
            if (maps.Items.Count != 1 || library.SelectedMap?.Level != activeLevel)
                throw new InvalidOperationException("The default library shows old maps.");
            toggle.IsChecked = true;
            if (!maps.Items.OfType<MapLibraryWindow.Entry>().Any(entry => entry.Archived && entry.Level == 7))
                throw new InvalidOperationException("An old map is missing after opening the archive.");
            toggle.IsChecked = false;
            if (maps.Items.Count != 1)
                throw new InvalidOperationException("An old map stayed visible after closing the archive.");
        }
        finally { library.Close(); }
    }
}
