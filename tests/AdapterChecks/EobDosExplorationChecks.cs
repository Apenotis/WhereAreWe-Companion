#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class EobDosExplorationChecks
{
    private static void CheckDarkMoonDosTransitionGuard()
    {
        static DungeonPosition At(int level, int block)
        {
            if (!DungeonPosition.TryDecode(level, block, 3, out var value, 16))
                throw new InvalidOperationException("Bad transition fixture.");
            return value;
        }

        static DungeonGeometry Geometry(params (int Block, DungeonTileFeature Feature)[] features)
        {
            var floors = new DungeonTileFeature[1024];
            foreach (var (block, feature) in features) floors[block] = feature;
            return new(new byte[DungeonGeometry.BlockDataSize], new byte[DungeonGeometry.WallFlagCount],
                darkMoon: true, floorFeatures: floors) { NativeVisitsAreCurrent = false };
        }

        var guard = new DarkMoonDosTransitionGuard();
        var stairs = Geometry((89, DungeonTileFeature.StairsUp));
        var exit = Geometry((335, DungeonTileFeature.AreaExit));

        if (guard.Hold(At(3, 90), stairs, At(3, 89), 100) ||
            !guard.Hold(At(3, 90), stairs, At(3, 119), 120) ||
            !guard.Hold(At(3, 90), stairs, At(3, 119), 250) ||
            guard.Hold(At(3, 90), stairs, At(2, 119), 360))
            throw new InvalidOperationException("DOS stairs must hold only the mixed level/block frame.");
        if (!guard.Hold(At(4, 335), exit, At(4, 302), 500) ||
            guard.Hold(At(4, 335), exit, At(5, 302), 660))
            throw new InvalidOperationException("The scripted temple entrance published a tile on the wrong level.");

        var portal = Geometry((90, DungeonTileFeature.Teleporter), (89, DungeonTileFeature.StairsUp));
        if (guard.Hold(At(3, 90), portal, At(3, 119), 800) ||
            guard.Hold(At(3, 90), Geometry(), At(3, 119), 800))
            throw new InvalidOperationException("An ordinary teleport must not wait for a level change.");
        if (!guard.Hold(At(3, 90), stairs, At(3, 119), 1000) ||
            guard.Hold(At(3, 90), stairs, At(3, 119), 1000 + DarkMoonDosTransitionGuard.MaximumHoldMs))
            throw new InvalidOperationException("A jump that settles on the same level must eventually be shown.");

        Console.WriteLine("PASS EOB II DOS: filter split stair/exit samples without delaying steps or a known teleporter.");
    }

    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                CheckAutomaticSaveObserver(false);
                CheckAutomaticSaveObserver(true);
                CheckNativeDarkMoonReloadReplay();
                CheckDarkMoonTitles();
                CheckDarkMoonClueBook();
                CheckDarkMoonHints();
                CheckDarkMoonCenteredSwitch();
                CheckDarkMoonAreaExits();
                CheckDarkMoonDosTransitionGuard();
                CheckDarkMoonMapSymbolLabels();
                CheckDarkMoonCheckpointFixtures();
                CheckDarkMoonDoorAnimation();
                CheckDarkMoonLeverAnimation();
                CheckDarkMoonCheckpointTransitions();
                CheckDarkMoonBreakableObjects();
                CheckDarkMoonScummNoteSlots();
                CheckBeholderScummConsistency();
                CheckDarkMoonScummSample();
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

    private static void CheckDarkMoonTitles()
    {
        if (DarkMoonAreaNames.ForLevel(0, true) != null || DarkMoonAreaNames.ForLevel(17, false) != null ||
            Enumerable.Range(1, 16).Any(level => DarkMoonAreaNames.ForLevel(level, true) == null ||
                DarkMoonAreaNames.ForLevel(level, false) == null))
            throw new InvalidOperationException("DarkMoon area table is incomplete or out of bounds.");
        foreach (bool english in new[] { false, true })
        {
            string root = Path.Combine(Path.GetTempPath(), "wa-darkmoon-titles-" + Guid.NewGuid());
            Directory.CreateDirectory(root);
            string prefs = Path.Combine(root, "prefs.json");
            File.WriteAllText(prefs, System.Text.Json.JsonSerializer.Serialize(new { EnglishUi = english, EnglishNotes = !english }));
            var window = new MainWindow(prefs);
            try
            {
                var method = typeof(MainWindow).GetMethod("SwitchGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                method.Invoke(window, [Enum.Parse(method.GetParameters()[0].ParameterType, "DarkMoon")]);
                DungeonPosition.TryDecode(7, 207, 1, out var current, 16);
                window.ApplyClassicLiveSample(current, new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                    new byte[DungeonGeometry.WallFlagCount]));
                var hints = (System.Windows.Controls.Button)window.FindName("DarkMoonHintsButton");
                if (hints.Visibility != System.Windows.Visibility.Visible)
                    throw new InvalidOperationException("The hint entry must be visible on Silver Tower I.");
                string title = english ? "Silver Tower I" : "Silberturm I";
                if (window.FindName("DarkMoonInventoryButton") != null)
                    throw new InvalidOperationException("The in-game inventory must not be duplicated.");
                if (((System.Windows.Controls.TextBlock)window.FindName("MapHeading")).Text != title ||
                    !window.EobLibraryEntries().Any(entry => entry.Level == 7 && entry.Label.Contains(title)) ||
                    window.EobLibraryEntries().Any(entry => entry.Level != 7))
                    throw new InvalidOperationException("DarkMoon title, language or discovery scope is wrong.");
                DungeonPosition.TryDecode(4, 171, 2, out var forest, 16);
                window.ApplyClassicLiveSample(forest, new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                    new byte[DungeonGeometry.WallFlagCount]));
                if (hints.Visibility != System.Windows.Visibility.Visible ||
                    (string?)hints.Content != (english ? "Area hints" : "Gebietshinweise"))
                    throw new InvalidOperationException("The localized game menu did not offer Forest hints.");
                CheckDarkMoonEntranceMarker(window, hints, english, forest);
                CheckDarkMoonItemGuide(window, english);
                method.Invoke(window, [Enum.Parse(method.GetParameters()[0].ParameterType, "Beholder")]);
                DungeonPosition.TryDecode(1, 200, 1, out var other, 12);
                window.ApplyClassicLiveSample(other, new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                    new byte[DungeonGeometry.WallFlagCount]));
                if (((System.Windows.Controls.Button)window.FindName("DarkMoonItemGuideButton")).Visibility != System.Windows.Visibility.Collapsed)
                    throw new InvalidOperationException("The Darkmoon item guide appeared in EOB I.");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS EOB II: bilingual area titles in live heading and discovered-map library.");
    }

    private static void CheckDarkMoonEntranceMarker(MainWindow main, System.Windows.Controls.Button hints, bool english, DungeonPosition forest)
    {
        const int area = 4, entrance = 335, secret = 529;
        var canvas = (MapCanvas)main.FindName("Overview");
        var legend = (System.Windows.Controls.WrapPanel)main.FindName("Legend");
        bool ExitInLegend() => legend.Children.OfType<System.Windows.Controls.StackPanel>()
            .SelectMany(row => row.Children.OfType<System.Windows.Controls.TextBlock>())
            .Any(text => text.Text == (english ? "Area exit" : "Gebietsübergang"));
        if (ExitInLegend()) throw new InvalidOperationException("An unseen exit appeared in the live legend.");
        void Click(System.Windows.Controls.Button button) =>
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        _ = new System.Windows.Interop.WindowInteropHelper(main).EnsureHandle();
        Click(hints);
        var window = main.OwnedWindows.OfType<DarkMoonHintsWindow>().Single();
        try
        {
            var buttons = ((System.Windows.Controls.DockPanel)window.Content).Children
                .OfType<System.Windows.Controls.WrapPanel>().Single().Children.OfType<System.Windows.Controls.Button>().ToArray();
            var reveal = buttons[0];
            var mark = buttons[2];
            for (int step = 0; step < 3; step++)
            {
                if (mark.Visibility != System.Windows.Visibility.Collapsed)
                    throw new InvalidOperationException("Entrance button disclosed a spoiler too early.");
                Click(reveal);
            }
            Click(mark);
            if (mark.Visibility != System.Windows.Visibility.Collapsed || canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("The map must not mark a tile hidden by fog.");
            main.ArchiveEobFileCheckpoint("pre-entrance", includeMap: true);
            var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                new byte[DungeonGeometry.WallFlagCount], darkMoon: true);
            DungeonPosition.TryDecode(area, entrance, 2, out var atEntrance, 16);
            main.ApplyClassicLiveSample(atEntrance, geometry);
            if (mark.Visibility != System.Windows.Visibility.Visible || canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("Discovery should enable the button without marking automatically.");
            if (!Equals(mark.Content, english ? "Show temple entrance on map" : "Tempeleingang auf Karte zeigen"))
                throw new InvalidOperationException("Entrance button is not localized.");
            if (!ExitInLegend()) throw new InvalidOperationException("Discovery must add the exit to the live legend.");
            var before = canvas.Map!.Tiles.ToHashSet();
            Click(mark);
            if (canvas.DarkMoonMarkedTile != entrance || !canvas.Map!.Tiles.SetEquals(before) ||
                canvas.Map.Tiles.Contains(secret) || canvas.Map.Notes.Count != 0)
                throw new InvalidOperationException("The marker must select only the explored entrance, without writing notes or changing fog.");
            main.ApplyClassicLiveSample(forest, geometry);
            if (main.RestoreEobFileCheckpoint("pre-entrance") != MainWindow.EobCheckpointResult.Loaded ||
                canvas.DarkMoonMarkedTile != null || mark.Visibility != System.Windows.Visibility.Collapsed)
                throw new InvalidOperationException("Rewind must remove the entrance marker and its button.");
            if (ExitInLegend()) throw new InvalidOperationException("Rewind must remove the undiscovered symbol from the live legend.");
            main.ApplyClassicLiveSample(atEntrance, geometry);
            Click(mark);
            DungeonPosition.TryDecode(5, 302, 3, out var temple, 16);
            main.ApplyClassicLiveSample(temple, geometry);
            if (canvas.DarkMoonMarkedTile != null || mark.Visibility != System.Windows.Visibility.Collapsed)
                throw new InvalidOperationException("An entrance marker must not leak into the next area.");
            if (ExitInLegend()) throw new InvalidOperationException("The live legend retained the previous area's symbol.");
            const int forestExit = 303;
            DungeonPosition.TryDecode(5, forestExit, 1, out var atExit, 16);
            main.ApplyClassicLiveSample(atExit, geometry);
            for (int step = 0; step < 3; step++)
            {
                if (mark.Visibility != System.Windows.Visibility.Collapsed || mark.Content != null)
                    throw new InvalidOperationException("The temple exit must not appear before the third hint.");
                Click(reveal);
            }
            if (mark.Visibility != System.Windows.Visibility.Visible ||
                !Equals(mark.Content, english ? "Show exit to the forest on map" : "Ausgang zum Wald auf Karte zeigen") ||
                canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("The temple must offer its own localized, opt-in marker.");
            var templeTiles = canvas.Map!.Tiles.ToHashSet();
            Click(mark);
            if (canvas.DarkMoonMarkedTile != forestExit || !canvas.Map!.Tiles.SetEquals(templeTiles))
                throw new InvalidOperationException("The temple marker did not target only the explored exit.");
            main.ApplyClassicLiveSample(temple, geometry);
            if (mark.Visibility != System.Windows.Visibility.Collapsed || canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("An exit rewound into fog stayed highlighted.");
            const int bed = 211;
            DungeonPosition.TryDecode(6, 106, 0, out var quarters, 16);
            DungeonPosition.TryDecode(6, bed, 0, out var atBed, 16);
            main.ApplyClassicLiveSample(quarters, geometry);
            for (int step = 0; step < 3; step++) Click(reveal);
            Click(mark);
            if (mark.Visibility != System.Windows.Visibility.Collapsed || canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("The copper-key hint disclosed the bed through fog.");
            main.ApplyClassicLiveSample(atBed, geometry);
            if (mark.Visibility != System.Windows.Visibility.Visible ||
                !Equals(mark.Content, english ? "Show bed on map" : "Bett auf Karte zeigen") ||
                canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("The bed marker must be localized and opt-in.");
            var quartersTiles = canvas.Map!.Tiles.ToHashSet();
            Click(mark);
            if (canvas.DarkMoonMarkedTile != bed || !canvas.Map!.Tiles.SetEquals(quartersTiles) ||
                canvas.Map.Notes.Count != 0)
                throw new InvalidOperationException("The bed marker did not target only the explored bed.");
            const int portalApproach = 462;
            DungeonPosition.TryDecode(14, 102, 0, out var prison, 16);
            DungeonPosition.TryDecode(14, portalApproach, 0, out var atPortal, 16);
            main.ApplyClassicLiveSample(prison, geometry);
            for (int step = 0; step < 3; step++) Click(reveal);
            Click(mark);
            if (mark.Visibility != System.Windows.Visibility.Collapsed || canvas.DarkMoonMarkedTile != null)
                throw new InvalidOperationException("The prison portal was revealed through fog.");
            main.ApplyClassicLiveSample(atPortal, geometry);
            if (!Equals(mark.Content, english ? "Show approach to the prison portal" : "Zugang zum Gefängnisportal zeigen"))
                throw new InvalidOperationException("The discovered prison portal button is missing.");
            var prisonTiles = canvas.Map!.Tiles.ToHashSet();
            Click(mark);
            if (canvas.DarkMoonMarkedTile != portalApproach || !canvas.Map!.Tiles.SetEquals(prisonTiles) ||
                main.EobLibraryEntries().Any(entry => entry.Level == 3 && !entry.Archived))
                throw new InvalidOperationException("The portal hint must only mark the approach, never create a destination map.");
            main.ApplyClassicLiveSample(atEntrance, geometry);
            for (int step = 0; step < 3; step++) Click(reveal);
            Click(mark);
            if (canvas.DarkMoonMarkedTile != entrance)
                throw new InvalidOperationException("Could not mark the entrance again after returning.");
        }
        finally { window.Close(); }
        if (canvas.DarkMoonMarkedTile != null)
            throw new InvalidOperationException("Closing the hint window should remove the mark.");
        Console.WriteLine($"PASS Darkmoon {(english ? "EN" : "DE")}: explicit temple entrance, forest exit, copper-key bed and prison portal markers; fog, rewind and area change guarded.");
    }

    private static void CheckDarkMoonItemGuide(MainWindow main, bool english)
    {
        var menu = (System.Windows.Controls.Button)main.FindName("DarkMoonItemGuideButton");
        if (menu.Visibility != System.Windows.Visibility.Visible)
            throw new InvalidOperationException("The Darkmoon reference is not registered.");
        void Click(System.Windows.Controls.Button button) =>
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Click(menu);
        var guide = main.OwnedWindows.OfType<DarkMoonItemGuideWindow>().Single();
        try
        {
            var body = (System.Windows.Controls.DockPanel)guide.Content;
            var top = body.Children.OfType<System.Windows.Controls.StackPanel>().Single();
            var controls = top.Children.OfType<System.Windows.Controls.DockPanel>().Single();
            var query = controls.Children.OfType<System.Windows.Controls.TextBox>().Single();
            var all = controls.Children.OfType<System.Windows.Controls.Button>().Single();
            var scroll = body.Children.OfType<System.Windows.Controls.ScrollViewer>().Single();
            var rows = (System.Windows.Controls.StackPanel)scroll.Content;
            int Count() => rows.Children.Count;
            if (Count() != 0) throw new InvalidOperationException("Unrequested catalogue.");
            query.Text = english ? "Kupferschlussel" : "Copper key";
            if (Count() != 1) throw new InvalidOperationException("Cross-language filter did not match.");
            query.Text = "Totenkopfschlussel";
            if (Count() != 1) throw new InvalidOperationException("Unaccented item search should find the localized name.");
            query.Text = english ? "Steinjuwel" : "Stone Gem";
            if (Count() != 1 || ((System.Windows.Controls.StackPanel)rows.Children[0]).Children.OfType<System.Windows.Controls.TextBlock>().Last().Text
                .Contains(english ? "Catacombs III" : "Katakomben III", StringComparison.Ordinal) != true)
                throw new InvalidOperationException("The gem must retain its destination when searched in either language.");
            query.Text = english ? "Steindolch" : "Stone Dagger";
            if (Count() != 1 || ((System.Windows.Controls.StackPanel)rows.Children[0]).Children.OfType<System.Windows.Controls.TextBlock>().Last().Text
                .Contains(english ? "back to the temple quarters" : "zurück in die Tempelquartiere", StringComparison.Ordinal) != true)
                throw new InvalidOperationException("The dagger's route must depend on the starting portal.");
            query.Text = "not-a-darkmoon-item";
            if (Count() != 0) throw new InvalidOperationException("Spurious item match.");
            Click(all);
            if (Count() != 20) throw new InvalidOperationException("Wrong catalogue size.");
            guide.SetLanguage(!english);
            if (Count() != DarkMoonItemGuideWindow.Entries.Count || !guide.Title.Contains(english ? "Gegenstandslexikon" : "Item reference"))
                throw new InvalidOperationException("The guide did not switch language.");
        }
        finally { guide.Close(); }
        Console.WriteLine($"PASS Darkmoon {(english ? "EN" : "DE")}: bilingual and opt-in item reference.");
    }

    // Optional real ScummVM save copies; CI can still run the synthetic matrix without proprietary assets.
    private static void CheckDarkMoonScummNoteSlots()
    {
        foreach (var (language, variable) in new[]
        {
            ("de", "WA_EOB2_SCUMM_TEST_SAVES"),
            ("en", "WA_EOB2_SCUMM_TEST_SAVES_EN")
        })
            if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } source)
                CheckDarkMoonScummNoteSlots(language, source);
    }

    private static void CheckDarkMoonScummNoteSlots(string language, string source)
    {
        string root = Path.Combine(Path.GetTempPath(), "wa-darkmoon-note-slots-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string CopySlot(int slot, int? destinationSlot = null)
        {
            string target = Path.Combine(root, $"eob2-{language}.{(destinationSlot ?? slot):D3}");
            File.Copy(Path.Combine(source, $"eob2-{language}.{slot:D3}"), target);
            return target;
        }
        var a = CopySlot(0);
        var b = CopySlot(0, 2); // Identical bytes under two slot names are intentionally tested.
        var unrecorded = CopySlot(4);
        var contents = new[] { a, b, unrecorded }.ToDictionary(path => path, File.ReadAllBytes);
        string Key(string path) => "DarkMoon:file:" + (MainWindow.EobSaveFileIdentity(path) ??
            throw new InvalidOperationException("Failed to identify the copied ScummVM save."));
        if (!contents[a].SequenceEqual(contents[b]) || Key(a) == Key(b))
            throw new InvalidOperationException("The real duplicate test requires separate names for identical saves.");
        if (contents.Keys.Any(path => !MainWindow.IsScummDarkMoonSave(path)))
            throw new InvalidOperationException("The ScummVM slot filter rejected an original Darkmoon save.");
        string other = Path.Combine(root, "other.000");
        File.WriteAllBytes(other, "WWSV"u8.ToArray().Concat(new byte[] { 5, 0, 0, 0, 25 }).ToArray());
        if (MainWindow.IsScummDarkMoonSave(other))
            throw new InvalidOperationException("An unrelated Kyra save passed the Darkmoon filter.");
        string prefs = Path.Combine(root, "mapper.json");
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
        var selectTile = typeof(MainWindow).GetMethod("SelectTile", flags)!;
        MainWindow Open()
        {
            var window = new MainWindow(prefs);
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            return window;
        }
        var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
            new byte[DungeonGeometry.WallFlagCount], darkMoon: true);
        DungeonPosition.TryDecode(4, 171, 2, out var forest, 16);
        DungeonPosition.TryDecode(6, 917, 2, out var temple, 16);
        var first = Open();
        try
        {
            first.ApplyClassicLiveSample(forest, geometry);
            selectTile.Invoke(first, [4, 171]);
            var note = (System.Windows.Controls.TextBox)first.FindName("Note");
            var category = (System.Windows.Controls.ComboBox)first.FindName("NoteCategory");
            category.SelectedIndex = 1;
            note.Text = "Forest slot A";
            first.ArchiveEobFileCheckpoint(Key(a), includeMap: true);
            DungeonPosition.TryDecode(4, 203, 2, out var next, 16);
            var visited = new byte[DungeonGeometry.BlockDataSize];
            visited[171 * 12 + 8] = 2;
            visited[203 * 12 + 8] = 2;
            var laterGeometry = new DungeonGeometry(visited, new byte[DungeonGeometry.WallFlagCount], darkMoon: true);
            first.ApplyClassicLiveSample(next, laterGeometry);
            first.ApplyClassicLiveSample(forest, laterGeometry);
            selectTile.Invoke(first, [4, 171]);
            note.Text = "Forest slot B";
            first.ArchiveEobFileCheckpoint(Key(b), includeMap: true);
        }
        finally { first.Close(); }
        var second = Open();
        try
        {
            second.ApplyClassicLiveSample(forest, geometry);
            var view = (MapCanvas)second.FindName("Overview");
            if (second.RestoreScummDarkMoonCheckpoint(Key(b)) != MainWindow.EobCheckpointResult.Loaded ||
                view.Map?.Tiles.SetEquals([171, 203]) != true)
                throw new InvalidOperationException("Second slot did not restore its distinct map.");
            if (view.Map?.Notes.GetValueOrDefault(171) != "Forest slot B")
                throw new InvalidOperationException("Second slot did not persist across restart.");
            if (second.RestoreScummDarkMoonCheckpoint(Key(a)) != MainWindow.EobCheckpointResult.Loaded ||
                view.Map?.Tiles.SetEquals([171]) != true)
                throw new InvalidOperationException("First slot did not restore its distinct map.");
            if (view.Map?.Notes.GetValueOrDefault(171) != "Forest slot A" || !view.Map.Categories.ContainsKey(171))
                throw new InvalidOperationException("First slot did not restore its own note and marker.");
            second.ApplyClassicLiveSample(temple, geometry);
            if (second.RestoreScummDarkMoonCheckpoint(Key(a)) != MainWindow.EobCheckpointResult.WrongPosition)
                throw new InvalidOperationException("A saved map was accepted at the wrong position.");
            if (second.RestoreScummDarkMoonCheckpoint(Key(unrecorded)) != MainWindow.EobCheckpointResult.NoMap ||
                view.Map?.Tiles.SetEquals([917]) != true)
                throw new InvalidOperationException("Unknown slot did not preserve the current live map.");
            second.ApplyClassicLiveSample(forest, geometry);
            if (view.Map?.Notes.Count != 0 || view.Map.Categories.Count != 0)
                throw new InvalidOperationException("An unrecorded slot leaked notes into another area.");
            if (contents.Any(entry => !entry.Value.SequenceEqual(File.ReadAllBytes(entry.Key))))
                throw new InvalidOperationException("The Mapper wrote to a ScummVM test save.");
        }
        finally { second.Close(); }
        Console.WriteLine($"PASS EOB II ScummVM {language.ToUpperInvariant()} real save copies: separate same-position maps and notes, wrong position rejected, unknown slot preserves map.");
    }

    private static void CheckBeholderScummConsistency()
    {
        static DungeonPosition Sample(int level, int block, int facing)
        {
            if (!DungeonPosition.TryDecode(level, block, facing, out var value, 12))
                throw new InvalidOperationException("Bad EoB I test position.");
            return value;
        }

        var before = Sample(1, 490, 2);
        // EoB I does not use a game clock or a Darkmoon-specific load flag.
        if (!ScummVmLivePosition.SameMapSample(before, before, null, null) ||
            ScummVmLivePosition.SameMapSample(before, Sample(1, 491, 2), null, null) ||
            ScummVmLivePosition.SameMapSample(before, Sample(1, 490, 3), null, null) ||
            ScummVmLivePosition.SameMapSample(before, Sample(2, 490, 2), null, null))
            throw new InvalidOperationException("EoB I accepted a mixed map/position sample.");
        Console.WriteLine("PASS EOB I ScummVM: unrelated movement or turning cannot publish a mixed map snapshot.");
    }

    private static void CheckDarkMoonScummSample()
    {
        DungeonPosition At(int level, int block, int facing)
        {
            if (!DungeonPosition.TryDecode(level, block, facing, out var result, 16))
                throw new InvalidOperationException("Bad Darkmoon frame.");
            return result;
        }
        var a = At(4, 171, 2);
        if (!ScummVmLivePosition.SameMapSample(a, a, 17, 17) ||
            !ScummVmLivePosition.SameMapSample(a, a, null, null) ||
            ScummVmLivePosition.SameMapSample(a, a, 17, 3) ||
            ScummVmLivePosition.SameMapSample(a, a, 17, null) ||
            ScummVmLivePosition.SameMapSample(a, At(4, 203, 2), 17, 17) ||
            ScummVmLivePosition.SameMapSample(a, At(4, 171, 1), 17, 17) ||
            ScummVmLivePosition.SameMapSample(a, At(5, 171, 2), 17, 17))
            throw new InvalidOperationException("An unstable ScummVM snapshot could combine two frames.");
        if (!ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 1160) ||
            !ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 1500) ||
            ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 1501) ||
            ScummVmLivePosition.CanHoldPreviousMap(false, 1000, 1160) ||
            ScummVmLivePosition.CanHoldPreviousMap(true, null, 1160) ||
            ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 999))
            throw new InvalidOperationException("The last map should only be retained across a short mismatch in the same engine.");
        var pulse = new ScummVmLivePosition.EobLoadPulse();
        if (pulse.Complete(10, 200) || !pulse.Observe(10, 1000) || !pulse.Observe(10, 2000) ||
            !pulse.Complete(10, 2010) || pulse.Complete(10, 2020) ||
            !pulse.Observe(10, 3000) || pulse.Complete(11, 3010) ||
            !pulse.Observe(10, 4000) || pulse.Observe(10, 9001) || pulse.Complete(10, 9010))
            throw new InvalidOperationException("The load pulse must be bounded, same-engine, and consumed once, independent of play time.");
        foreach (string game in new[] { "Beholder", "DarkMoon" })
        {
            var prefs = Path.Combine(Path.GetTempPath(), "wa-scumm-eob-pulse-reload-" + Guid.NewGuid(), "prefs.json");
            var window = new MainWindow(prefs);
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
                switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, game)]);
                var open = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize], new byte[DungeonGeometry.WallFlagCount],
                    darkMoon: game == "DarkMoon");
                window.ApplyClassicLiveSample(At(6, 917, 2), open);
                var beforeBlocks = new byte[DungeonGeometry.BlockDataSize];
                beforeBlocks[171 * 12 + 8] = 2;
                beforeBlocks[203 * 12 + 8] = 2;
                window.ApplyClassicLiveSample(a, new DungeonGeometry(beforeBlocks,
                    new byte[DungeonGeometry.WallFlagCount], darkMoon: game == "DarkMoon"));
                typeof(MainWindow).GetMethod("SelectTile", flags)!.Invoke(window, [4, 171]);
                ((System.Windows.Controls.ComboBox)window.FindName("NoteCategory")).SelectedIndex = 1;
                ((System.Windows.Controls.TextBox)window.FindName("Note")).Text = "Prior party note";
                var canvas = (MapCanvas)window.FindName("Overview");
                if (!window.EobLibraryEntries().Any(entry => entry.Level == 6 && !entry.Archived))
                    throw new InvalidOperationException("The before-state must have two active levels.");
                if (canvas.Map?.Tiles.SetEquals([171, 203]) != true ||
                    canvas.Map.Notes.GetValueOrDefault(171) != "Prior party note")
                    throw new InvalidOperationException("The before-state must include explored tiles and a note.");
                const string notesA = "Beholder:file:synthetic-a", notesB = "Beholder:file:synthetic-b";
                window.ArchiveEobNotes(notesA);
                // Equal and higher clock values must not veto an observed native load.
                if (!pulse.Observe(10, 10000) || !pulse.Complete(10, 11000))
                    throw new InvalidOperationException("Valid load phase was ignored.");
                window.ApplyScummEobConfirmedReload(a);
                window.ApplyClassicLiveSample(a, open, fromRestore: true);
                var entries = window.EobLibraryEntries();
                if (entries.Any(entry => !entry.Archived && entry.Level != 4) ||
                    !entries.Any(entry => !entry.Archived && entry.Level == 4) ||
                    !entries.Any(entry => entry.Archived && entry.Level == 6))
                    throw new InvalidOperationException("Confirmed ScummVM load leaked levels from the previous party.");
                if (canvas.Map?.Tiles.SetEquals([171]) != true || canvas.Map.Notes.Count != 0 ||
                    canvas.Map.Categories.Count != 0)
                    throw new InvalidOperationException("Same-position ScummVM load leaked tiles or notes from the previous party.");
                // The chosen file identity selects only its associated notes; ScummVM itself
                // still provides the live map and we do not infer a file identity from position.
                window.RestoreEobNotes(notesB);
                if (canvas.Map?.Notes.Count != 0 || canvas.Map.Tiles.SetEquals([171]) != true)
                    throw new InvalidOperationException("An unrelated file selected another save's notes.");
                typeof(MainWindow).GetMethod("RecoverEobNotes", flags)!.Invoke(window, [window, null]);
                if (canvas.Map?.Notes.GetValueOrDefault(171) != "Prior party note" ||
                    !canvas.Map.Categories.ContainsKey(171) || canvas.Map.Tiles.SetEquals([171]) != true)
                    throw new InvalidOperationException("Recovering the previous note draft should not recover the old exploration.");
                window.RestoreEobNotes(notesA);
                if (canvas.Map?.Notes.GetValueOrDefault(171) != "Prior party note" ||
                    canvas.Map.Tiles.SetEquals([171]) != true)
                    throw new InvalidOperationException("File-associated notes did not restore exactly.");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS EOB I/II: native loading pulse isolates active map levels, preserves drafts and restores exact file-associated notes.");
    }

    private static void CheckDarkMoonCenteredSwitch()
    {
        const int center = 330; // x=10, y=10
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        var types = new byte[flags.Length];
        flags[90] = 1;
        types[90] = 3;
        blocks[12 * center] = 90;
        blocks[12 * center + 2] = 90;
        var north = new System.Drawing.Point(10, 9);
        var south = new System.Drawing.Point(10, 11);
        var geometry = new DungeonGeometry(blocks, flags, types, darkMoon: true);
        if (geometry.TileFeatureAt(new System.Drawing.Point(10, 10)) != DungeonTileFeature.CenterSwitch ||
            geometry.FeatureAt(north, DungeonFacing.South) != DungeonWallFeature.None ||
            geometry.FeatureAt(south, DungeonFacing.North) != DungeonWallFeature.None)
            throw new InvalidOperationException("The same freestanding switch appeared as two wall controls.");
        var map = new LevelMap { Level = 5, Geometry = geometry };
        map.Tiles.Add(center - 32);
        var before = MapCanvas.ObservedSymbols(map);
        map.Tiles.Add(center);
        var after = MapCanvas.ObservedSymbols(map);
        if ((before & (1UL << 62)) != 0 || (after & (1UL << 62)) == 0)
            throw new InvalidOperationException("An unexplored switch affected the observed legend.");
        var regular = new DungeonGeometry(blocks, flags, types);
        if (regular.TileFeatureAt(new System.Drawing.Point(10, 10)) != DungeonTileFeature.None ||
            regular.FeatureAt(north, DungeonFacing.South) != DungeonWallFeature.LeverOn)
            throw new InvalidOperationException("The Darkmoon rule changed another game's lever.");
        blocks[12 * center + 2] = 0;
        if (geometry.FeatureAt(north, DungeonFacing.South) != DungeonWallFeature.LeverOn)
            throw new InvalidOperationException("An ordinary single-face lever was hidden.");
        Console.WriteLine("PASS EOB II: one freestanding switch, no duplicate wall controls, fog-safe legend.");
    }

    private static void CheckDarkMoonBreakableObjects()
    {
        const int center = 330, north = 298;
        const ulong breakable = 1UL << 4;
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        var types = new byte[DungeonGeometry.WallFlagCount];
        var tile = new System.Drawing.Point(10, 10);
        var approach = new System.Drawing.Point(10, 9);
        flags[2] = 1;
        types[1] = 8;
        blocks[12 * center] = blocks[12 * center + 2] = 1;
        blocks[12 * center + 11] = 8;
        DungeonGeometry Read(byte[] data, bool native = true) =>
            new(data, flags, types, darkMoon: true, nativeBreakableFlags: native);
        var intact = Read(blocks);
        var map = new LevelMap { Level = 1, Geometry = intact };
        map.Tiles.Add(north);
        if ((MapCanvas.ObservedSymbols(map) & breakable) != 0 ||
            intact.FeatureAt(approach, DungeonFacing.South) != DungeonWallFeature.None)
            throw new InvalidOperationException("Breakable objects must not leak into fog or duplicate their side marker.");
        if (MapCanvas.FacingUnmappedObstacle(map, north, DungeonFacing.South) != DungeonTileFeature.BreakableObject ||
            MapCanvas.FacingUnmappedObstacle(map, north, DungeonFacing.North) != DungeonTileFeature.None ||
            map.Tiles.Contains(center))
            throw new InvalidOperationException("The visible barrel must appear on its approach edge without revealing its tile.");
        map.Tiles.Add(center);
        if (map.Floor(center) != DungeonTileFeature.BreakableObject ||
            (MapCanvas.ObservedSymbols(map) & breakable) == 0)
            throw new InvalidOperationException("A verified breakable floor obstacle was not recognized.");
        var unflagged = (byte[])blocks.Clone();
        unflagged[12 * center + 11] = 0;
        var removed = Read(unflagged);
        map.Geometry = removed;
        map.Tiles.Remove(center);
        if (MapCanvas.FacingUnmappedObstacle(map, north, DungeonFacing.South) != DungeonTileFeature.None)
            throw new InvalidOperationException("The destroyed barrel remained visible on the approach edge.");
        map.Tiles.Add(center);
        if (intact.SameMap(removed) || (MapCanvas.ObservedSymbols(map) & breakable) != 0 ||
            Read(blocks, false).TileFeatureAt(tile) != DungeonTileFeature.None)
            throw new InvalidOperationException("A missing flag must clear the marker, and unknown loaders must not guess.");
        var corridor = (byte[])blocks.Clone();
        corridor[12 * north + 2] = corridor[12 * (center + 32)] = 2;
        if (Read(corridor).TileFeatureAt(tile) != DungeonTileFeature.BreakableBarrierHorizontal)
            throw new InvalidOperationException("A narrowing corridor did not get a single horizontal barrier.");
        var web = new byte[DungeonGeometry.BlockDataSize];
        types[3] = 255;
        web[12 * center + 1] = web[12 * center + 3] = 3;
        web[12 * (center - 1) + 1] = web[12 * (center + 1) + 3] = 2;
        var intactWeb = Read(web);
        if (intactWeb.TileFeatureAt(tile) != DungeonTileFeature.BreakableBarrierVertical ||
            Read(web, false).TileFeatureAt(tile) != DungeonTileFeature.None)
            throw new InvalidOperationException("The non-scripted web must be vertical and restricted to a verified adapter.");
        var broken = (byte[])web.Clone();
        broken[12 * center + 1] = broken[12 * center + 3] = 2;
        broken[12 * center + 11] = 8; // Some scripts leave the flag behind after opening the passage.
        var open = Read(broken);
        map.Geometry = intactWeb;
        if ((MapCanvas.ObservedSymbols(map) & breakable) == 0)
            throw new InvalidOperationException("The observed web was not included in the legend.");
        map.Geometry = open;
        if (intactWeb.SameMap(open) || (MapCanvas.ObservedSymbols(map) & breakable) != 0)
            throw new InvalidOperationException("A stale script flag retained the marker after the passage opened.");
        var prefs = Path.Combine(Path.GetTempPath(), "wa-darkmoon-barrier-legend-" + Guid.NewGuid(), "prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(prefs)!);
        File.WriteAllText(prefs, """{"EnglishUi":true}""");
        var window = new MainWindow(prefs);
        try
        {
            var switchGame = typeof(MainWindow).GetMethod("SwitchGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            var legend = (System.Windows.Controls.WrapPanel)window.FindName("Legend");
            bool ObstacleInLegend() => legend.Children.OfType<System.Windows.Controls.StackPanel>()
                .SelectMany(row => row.Children.OfType<System.Windows.Controls.TextBlock>())
                .Any(text => text.Text == "Breakable obstacle");
            DungeonPosition.TryDecode(1, center, 0, out var party, 16);
            window.ApplyClassicLiveSample(party, intact);
            if (!ObstacleInLegend()) throw new InvalidOperationException("The live legend missed the obstacle.");
            window.ApplyClassicLiveSample(party, removed);
            if (ObstacleInLegend()) throw new InvalidOperationException("The live legend retained the destroyed obstacle.");
        }
        finally { window.Close(); }
        Console.WriteLine("PASS EOB II: obstacle geometry, fog guard, flag-only updates, both orientations and live legend refresh.");
    }

    private static void CheckDarkMoonCheckpointTransitions()
    {
        string prefs = Path.Combine(Path.GetTempPath(), "wa-darkmoon-checkpoint-links-" + Guid.NewGuid(), "prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(prefs)!);
        File.WriteAllText(prefs, "{}");
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
        var transition = typeof(MainWindow).GetMethod("MapTransition", flags)!;
        MainWindow Open()
        {
            var window = new MainWindow(prefs);
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            return window;
        }
        var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
            new byte[DungeonGeometry.WallFlagCount], darkMoon: true) { NativeVisitsAreCurrent = false };
        void At(MainWindow window, int area, int tile)
        {
            if (!DungeonPosition.TryDecode(area, tile, 2, out var position, 16))
                throw new InvalidOperationException("Bad transition test position.");
            window.ApplyClassicLiveSample(position, geometry);
        }
        MainWindow.TransitionTarget? Link(MainWindow window) =>
            (MainWindow.TransitionTarget?)transition.Invoke(window, [4, 335]);
        var first = Open();
        try
        {
            At(first, 5, 302); // Destination already discovered, but not via the forest entrance.
            At(first, 4, 335);
            first.ArchiveEobFileCheckpoint("before-link", includeMap: true);
            At(first, 6, 917);
            if (Link(first) != null)
                throw new InvalidOperationException("A jump to an unrelated area must not become a forest entrance link.");
            At(first, 4, 335);
            At(first, 5, 302);
            if (Link(first) != new MainWindow.TransitionTarget(5, 302))
                throw new InvalidOperationException("The observed forest entrance did not lead to the verified temple tile.");
            At(first, 4, 335);
            first.ArchiveEobFileCheckpoint("with-link", includeMap: true);
        }
        finally { first.Close(); }
        var second = Open();
        try
        {
            At(second, 4, 335);
            foreach (var (key, expected) in new[] { ("with-link", true), ("before-link", false), ("with-link", true) })
            {
                if (second.RestoreEobFileCheckpoint(key) != MainWindow.EobCheckpointResult.Loaded ||
                    (Link(second) != null) != expected)
                    throw new InvalidOperationException("A known destination is not proof of a link in a different slot.");
            }
        }
        finally { second.Close(); }
        Console.WriteLine("PASS EOB II: observed temple link survives restart only for the slot that recorded it.");
    }

    private static void CheckDarkMoonDoorAnimation()
    {
        const int door = 91, other = door + 32;
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        string prefs = Path.Combine(Path.GetTempPath(), "wa-darkmoon-door-" + Guid.NewGuid(), "prefs.json");
        var window = new MainWindow(prefs);
        try
        {
            var changeGame = typeof(MainWindow).GetMethod("SwitchGame", hidden)!;
            changeGame.Invoke(window, [Enum.Parse(changeGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            var canvas = (MapCanvas)window.FindName("Overview");
            var toggle = (System.Windows.Controls.CheckBox)window.FindName("FixtureEffectsToggle");
            toggle.IsChecked = true;
            toggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            var pulses = (System.Collections.IDictionary)typeof(MapCanvas).GetField("fixturePulses", hidden)!.GetValue(canvas)!;
            DungeonPosition.TryDecode(3, door, 2, out var party, 16);
            void Frame(bool open, bool restored = false, bool effects = true, bool extraVisit = false)
            {
                var blocks = new byte[DungeonGeometry.BlockDataSize];
                var flags = new byte[DungeonGeometry.WallFlagCount];
                foreach (int tile in new[] { door, other })
                    blocks[tile * 12 + 8] = 2;
                if (extraVisit)
                    blocks[(door - 1) * 12 + 8] = 2;
                blocks[door * 12 + 2] = blocks[other * 12] = 50;
                flags[50] = open ? (byte)9 : (byte)8;
                window.ApplyClassicLiveSample(party, new DungeonGeometry(blocks, flags, darkMoon: true), restored);
                canvas.SetFixtureEffects(effects, true);
                canvas.Measure(new System.Windows.Size(400, 320));
                canvas.Arrange(new System.Windows.Rect(0, 0, 400, 320));
                canvas.UpdateLayout();
                new System.Windows.Media.Imaging.RenderTargetBitmap(400, 320, 96, 96,
                    System.Windows.Media.PixelFormats.Pbgra32).Render(canvas);
                var state = open ? DungeonEdge.DoorOpen : DungeonEdge.Door;
                if (canvas.DisplayTileSize < 17 || canvas.Map?.Edge(door, 2) != state || canvas.Map.Edge(other, 0) != state)
                    throw new InvalidOperationException("The Darkmoon doorway lost its current state or test scale.");
            }
            Frame(true);
            if (pulses.Count != 0) throw new InvalidOperationException("Initial door state must not animate.");
            Frame(false);
            if (pulses.Count != 1) throw new InvalidOperationException("Closing a shared door must animate exactly once.");
            Frame(true);
            if (pulses.Count != 1) throw new InvalidOperationException("Opening a shared door must not duplicate the animation.");
            Frame(false, restored: true);
            if (pulses.Count != 0) throw new InvalidOperationException("Loading a save must not animate a restored door state.");
            Frame(false, extraVisit: true);
            Frame(true);
            if (canvas.Map!.Tiles.Contains(door - 1) || pulses.Count != 0)
                throw new InvalidOperationException("A verified exploration rewind must not animate a restored door state.");
            Frame(true, effects: false);
            if (pulses.Count != 0) throw new InvalidOperationException("Disabling effects must keep the actual open door without animating.");
        }
        finally { window.Close(); }
        Console.WriteLine("PASS EOB II: shared door animates once in each direction, not on reload or with effects off.");
    }

    private static void CheckDarkMoonLeverAnimation()
    {
        const int tile = 652, north = 0, key = int.MinValue + tile * 4 + north;
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var prefs = Path.Combine(Path.GetTempPath(), "wa-eob2-lever-" + Guid.NewGuid(), "prefs.json");
        var window = new MainWindow(prefs);
        try
        {
            var switchGame = typeof(MainWindow).GetMethod("SwitchGame", Hidden)!;
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            var canvas = (MapCanvas)window.FindName("Overview");
            var toggle = (System.Windows.Controls.CheckBox)window.FindName("FixtureEffectsToggle");
            toggle.IsChecked = true;
            toggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            var pulses = (System.Collections.IDictionary)typeof(MapCanvas).GetField("fixturePulses", Hidden)!.GetValue(canvas)!;
            DungeonPosition.TryDecode(2, tile, north, out var party, 16);

            void Frame(bool on, bool animate, bool active)
            {
                var walls = new DungeonWallFeature[1024 * 4];
                var expected = on ? DungeonWallFeature.LeverOn : DungeonWallFeature.LeverOff;
                walls[(tile - 32) * 4 + 2] = expected;
                var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                    new byte[DungeonGeometry.WallFlagCount], darkMoon: true, explicitWallFaces: walls)
                    { NativeVisitsAreCurrent = false };
                window.ApplyClassicLiveSample(party, geometry);
                canvas.SetFixtureEffects(animate, true);
                canvas.Measure(new System.Windows.Size(400, 320));
                canvas.Arrange(new System.Windows.Rect(0, 0, 400, 320));
                canvas.UpdateLayout();
                new System.Windows.Media.Imaging.RenderTargetBitmap(400, 320, 96, 96,
                    System.Windows.Media.PixelFormats.Pbgra32).Render(canvas);
                if (canvas.Map?.Wall(tile, north) != expected || pulses.Count != (active ? 1 : 0) ||
                    pulses.Contains(key) != active)
                    throw new InvalidOperationException($"Darkmoon wall switch: {expected}, effects {animate}, expected pulse {active}.");
            }

            Frame(on: false, animate: true, active: false);
            Frame(on: true, animate: true, active: true);
            Frame(on: false, animate: true, active: true);
            Frame(on: true, animate: false, active: false);
        }
        finally { window.Close(); }
        Console.WriteLine("PASS EOB II: live wall-switch states animate in both directions; disabling effects keeps the state.");
    }

    private static void CheckDarkMoonCheckpointFixtures()
    {
        string prefs = Path.Combine(Path.GetTempPath(), "wa-darkmoon-checkpoint-fixtures-" + Guid.NewGuid(), "prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(prefs)!);
        File.WriteAllText(prefs, "{}");
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
        var mapForLevel = typeof(MainWindow).GetMethod("MapForLevel", flags)!;
        MainWindow Open()
        {
            var window = new MainWindow(prefs);
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
            return window;
        }
        DungeonPosition.TryDecode(5, 174, 2, out var temple, 16);
        DungeonPosition.TryDecode(4, 171, 2, out var forest, 16);
        DungeonGeometry Sample(bool open)
        {
            var data = new byte[DungeonGeometry.BlockDataSize];
            var walls = new byte[DungeonGeometry.WallFlagCount];
            data[12 * (174 - 32) + 2] = 50;
            walls[50] = open ? (byte)9 : (byte)8;
            return new DungeonGeometry(data, walls, darkMoon: true) { NativeVisitsAreCurrent = false };
        }
        var first = Open();
        try
        {
            first.ApplyClassicLiveSample(temple, Sample(false));
            first.ApplyClassicLiveSample(forest, Sample(false));
            first.ArchiveEobFileCheckpoint("closed-door", includeMap: true);
            first.ApplyClassicLiveSample(temple, Sample(true));
            first.ApplyClassicLiveSample(forest, Sample(false));
            first.ArchiveEobFileCheckpoint("open-door", includeMap: true);
        }
        finally { first.Close(); }
        var savedSettings = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(prefs))!.AsObject();
        var checkpoints = savedSettings["EobSaveMaps"]!.AsObject();
        var legacy = checkpoints["closed-door"]!.DeepClone().AsObject();
        legacy.Remove("Fixtures");
        checkpoints["legacy-no-fixtures"] = legacy;
        var malformed = checkpoints["closed-door"]!.DeepClone().AsObject();
        malformed["Visits"] = null;
        checkpoints["unreadable-map"] = malformed;
        File.WriteAllText(prefs, savedSettings.ToJsonString());
        var second = Open();
        try
        {
            second.ApplyClassicLiveSample(forest, Sample(false));
            foreach (var (key, expected) in new[] { ("closed-door", DungeonEdge.Door), ("open-door", DungeonEdge.DoorOpen), ("closed-door", DungeonEdge.Door) })
            {
                if (second.RestoreEobFileCheckpoint(key) != MainWindow.EobCheckpointResult.Loaded ||
                    mapForLevel.Invoke(second, [5]) is not LevelMap map || !map.Tiles.SetEquals([174]) ||
                    map.Edge(174, 0) != expected)
                    throw new InvalidOperationException("The secondary map must reflect the door in the selected checkpoint, not a later visit.");
            }
            if (second.RestoreScummDarkMoonCheckpoint("unreadable-map") != MainWindow.EobCheckpointResult.Unreadable ||
                mapForLevel.Invoke(second, [5]) is not LevelMap untouched || untouched.Edge(174, 0) != DungeonEdge.Door)
                throw new InvalidOperationException("Malformed manual data must not replace the live checkpoint.");
            if (second.RestoreEobFileCheckpoint("legacy-no-fixtures") != MainWindow.EobCheckpointResult.Loaded ||
                mapForLevel.Invoke(second, [5]) is not LevelMap oldMap || !oldMap.Tiles.SetEquals([174]) ||
                !oldMap.CheckpointFixturesUnavailable || oldMap.SavedEdges.Count != 0 || oldMap.Geometry != null)
                throw new InvalidOperationException("An older checkpoint must keep its footprint without borrowing a door state.");
        }
        finally { second.Close(); }
        Console.WriteLine("PASS EOB II: distinct door states on the same secondary map follow their saved slot after a Mapper restart.");
    }

    private static void CheckDarkMoonMapSymbolLabels()
    {
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
        var selectTile = typeof(MainWindow).GetMethod("SelectTile", flags)!;
        var imported = typeof(MainWindow).GetField("imported", flags)!;
        var updateLevels = typeof(MainWindow).GetMethod("UpdateLevels", flags)!;
        foreach (bool english in new[] { false, true })
        {
            string prefs = Path.Combine(Path.GetTempPath(), "wa-darkmoon-labels-" + Guid.NewGuid(), "prefs.json");
            Directory.CreateDirectory(Path.GetDirectoryName(prefs)!);
            File.WriteAllText(prefs, english ? """{"EnglishUi":true}""" : """{"EnglishUi":false}""");
            var window = new MainWindow(prefs);
            try
            {
                switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
                var map = new LevelMap { Level = 4 };
                var floors = new (DungeonTileFeature Feature, string German, string English)[]
                {
                    (DungeonTileFeature.AreaExit, "Gebietsübergang", "Area exit"),
                    (DungeonTileFeature.CenterSwitch, "Freistehender Schalter", "Freestanding switch"),
                    (DungeonTileFeature.BreakableObject, "Zerbrechliches Hindernis", "Breakable obstacle"),
                    (DungeonTileFeature.BreakableBarrierHorizontal, "Zerbrechliches Hindernis", "Breakable obstacle"),
                    (DungeonTileFeature.BreakableBarrierVertical, "Zerbrechliches Hindernis", "Breakable obstacle"),
                    (DungeonTileFeature.Hint, "Hinweis", "Clue"),
                    (DungeonTileFeature.WallOfForce, "Kraftwand", "Wall of force")
                };
                for (int i = 0; i < floors.Length; i++)
                {
                    map.Tiles.Add(100 + i);
                    map.SavedFloors[100 + i] = floors[i].Feature;
                }
                map.SavedWalls[100 * 4] = DungeonWallFeature.Chest;
                map.SavedFloors[99] = DungeonTileFeature.Hint;
                imported.SetValue(window, new Dictionary<int, LevelMap> { [4] = map });
                updateLevels.Invoke(window, [4]);
                var legend = (System.Windows.Controls.WrapPanel)window.FindName("Legend");
                var selection = (System.Windows.Controls.TextBlock)window.FindName("Selection");
                for (int i = 0; i < floors.Length; i++)
                {
                    selectTile.Invoke(window, [4, 100 + i]);
                    string label = english ? floors[i].English : floors[i].German;
                    if (!selection.Text.Split(" · ").Contains(label) ||
                        !legend.Children.OfType<System.Windows.Controls.StackPanel>()
                            .SelectMany(row => row.Children.OfType<System.Windows.Controls.TextBlock>())
                            .Any(text => text.Text == label))
                        throw new InvalidOperationException($"Field panel and legend disagree for {floors[i].Feature}: {selection.Text}");
                    if (i == 0 && !selection.Text.Split(" · ").Contains(english ? "Chest" : "Truhe"))
                        throw new InvalidOperationException("The selected wall chest was mislabeled as a lever.");
                }
                selectTile.Invoke(window, [4, 99]);
                if (selection.Text.Contains(english ? "Clue" : "Hinweis", StringComparison.Ordinal))
                    throw new InvalidOperationException("An unexplored tile disclosed its marker in the field panel.");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS EOB II: bilingual field selection and legend share verified symbol labels without exposing fog.");
    }

    private static void CheckDarkMoonAreaExits()
    {
        const ulong exitLegend = 1UL << 63;
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        var geometry = new DungeonGeometry(blocks, flags, darkMoon: true);
        foreach (var (level, tile) in new[] { (4, 335), (5, 303) })
        {
            var map = new LevelMap { Level = level, Geometry = geometry };
            map.Tiles.Add(level == 4 ? 529 : 302);
            if ((MapCanvas.ObservedSymbols(map) & exitLegend) != 0)
                throw new InvalidOperationException("The undiscovered exit or a nearby/secret block leaked into the legend.");
            map.Tiles.Add(tile);
            if (map.Floor(tile) != DungeonTileFeature.AreaExit || (MapCanvas.ObservedSymbols(map) & exitLegend) == 0)
                throw new InvalidOperationException("An explored public Darkmoon exit was not marked.");
            map.Tiles.Remove(tile);
            if ((MapCanvas.ObservedSymbols(map) & exitLegend) != 0)
                throw new InvalidOperationException("An exit remained in the observed legend after exploration was rewound.");
            var other = new LevelMap { Level = level, Geometry = new DungeonGeometry(blocks, flags) };
            other.Tiles.Add(tile);
            if (other.Floor(tile) != DungeonTileFeature.None || (MapCanvas.ObservedSymbols(other) & exitLegend) != 0)
                throw new InvalidOperationException("A Darkmoon exit leaked into another title.");
        }
        Console.WriteLine("PASS EOB II: public Forest/Temple exits, distinct legend bit and no fog or secret-stair spoiler.");
    }

    private static void CheckDarkMoonHints()
    {
        if (DarkMoonHintsWindow.Supports(0) || DarkMoonHintsWindow.Supports(17) ||
            Enumerable.Range(1, 16).Any(level => !DarkMoonHintsWindow.Supports(level)))
            throw new InvalidOperationException("The Darkmoon library should cover all sixteen areas and no other values.");
        foreach (bool english in new[] { false, true })
        {
            var window = new DarkMoonHintsWindow(english, 4);
            try
            {
                var layout = (System.Windows.Controls.DockPanel)window.Content;
                var buttons = layout.Children.OfType<System.Windows.Controls.WrapPanel>().Single();
                var reveal = buttons.Children.OfType<System.Windows.Controls.Button>().First();
                var scroll = layout.Children.OfType<System.Windows.Controls.ScrollViewer>().Single();
                var steps = (System.Windows.Controls.StackPanel)scroll.Content;
                if (steps.Children.Count != 0 || !reveal.IsEnabled)
                    throw new InvalidOperationException("Hints must start hidden.");
                for (int count = 1; count <= 3; count++)
                {
                    reveal.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    if (steps.Children.Count != count || reveal.IsEnabled != (count < 3))
                        throw new InvalidOperationException("A Darkmoon click must reveal exactly one hint.");
                }
                var last = (System.Windows.Controls.TextBlock)steps.Children[2];
                if (!last.Text.Contains(english ? "accept her offer" : "nimm ihr Angebot an"))
                    throw new InvalidOperationException("Deep forest hint is not in the active UI language.");
                window.SetLevel(4);
                if (steps.Children.Count != 3)
                    throw new InvalidOperationException("A new sample on the same level reset the hints.");
                window.SetLevel(5);
                if (steps.Children.Count != 0 || !reveal.IsEnabled)
                    throw new InvalidOperationException("Temple hints must start hidden after leaving the forest.");
                reveal.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (steps.Children.Count != 1 ||
                    !((System.Windows.Controls.TextBlock)steps.Children[0]).Text.Contains(english ? "priests" : "Priester"))
                    throw new InvalidOperationException("Temple is showing the wrong hint.");
                foreach (var (level, finalWord) in new[]
                {
                    (1, english ? "east" : "östlich"), (2, english ? "skull key" : "Schädelschlüssel"),
                    (6, english ? "copper key" : "Kupferschlüssel"),
                    (7, english ? "eastern passages" : "östlichen Durchgänge"),
                    (15, english ? "teleporter off" : "Teleporter aus"),
                    (16, english ? "Dispel Magic" : "Magie bannen"),
                    (3, english ? "north wall" : "Nordwand"),
                    (8, english ? "fireball" : "Feuerball"),
                    (9, english ? "east door" : "Osttür"),
                    (10, english ? "south-wall button" : "Südwand"),
                    (11, english ? "Eye of Talon" : "Auge von Talon"),
                    (12, english ? "crystal key" : "Kristallschlüssel"),
                    (13, english ? "north door" : "Nordtür"),
                    (14, english ? "Catacombs III" : "Katakomben III")
                })
                {
                    window.SetLevel(level);
                    if (steps.Children.Count != 0 || !reveal.IsEnabled)
                        throw new InvalidOperationException("Area hints must start hidden.");
                    for (int step = 1; step <= 3; step++)
                    {
                        reveal.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                        if (steps.Children.Count != step)
                            throw new InvalidOperationException("Area hints must reveal one step at a time.");
                    }
                    if (reveal.IsEnabled ||
                        !((System.Windows.Controls.TextBlock)steps.Children[2]).Text.Contains(finalWord))
                        throw new InvalidOperationException("Wrong localized area guidance.");
                }
                window.SetLevel(17);
                if (reveal.IsEnabled || steps.Children.Count != 1)
                    throw new InvalidOperationException("An uncovered hint topic must not show past spoilers.");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS EOB II: bilingual staged hints for all sixteen areas, explicit clicks and reset on area change.");
    }

    private static void CheckDarkMoonClueBook()
    {
        var chapters = DarkMoonClueBookWindow.Chapters;
        if (chapters.Count != 17 || !chapters.Select(chapter => chapter.Level).Distinct().Order().SequenceEqual(Enumerable.Range(1, 16)) ||
            chapters.Single(chapter => chapter.Level == 2).Link.Fragment != "#page=13" ||
            chapters.Single(chapter => chapter.Level == 15).Link.Fragment != "#page=33")
            throw new InvalidOperationException("The Darkmoon clue book index does not match the archive pagination.");
        foreach (bool english in new[] { false, true })
        {
            var window = new DarkMoonClueBookWindow(english, 7);
            try
            {
                var layout = (System.Windows.Controls.DockPanel)window.Content;
                var list = layout.Children.OfType<System.Windows.Controls.ListBox>().Single();
                if (list.Items.Count != 17 || (string?)list.SelectedItem != (english ? "Silver Tower I" : "Silberturm I"))
                    throw new InvalidOperationException("The live chapter is not selected in the UI language.");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS EOB II: original clue book chapter index, both languages, current level and archive pagination.");
    }

    // Optional local evidence: copies of native DOSBox cache and saves. No game files are bundled.
    private static void CheckNativeDarkMoonReloadReplay()
    {
        foreach (var (language, variable, slot, block) in new[]
        {
            ("DE", "WA_EOB2_DOS_REPLAY_DE", "EOBDATA5.SAV", 91),
            ("EN", "WA_EOB2_DOS_REPLAY_EN", "EOBDATA3.SAV", 123)
        })
        {
            if (Environment.GetEnvironmentVariable(variable) is not { Length: > 0 } source)
                continue;
            const int level = 3;
            if (!DungeonPosition.TryDecode(level, block, 2, out var current, 16) ||
                !DungeonPosition.TryDecode(4, 171, 2, out var other, 16))
                throw new InvalidOperationException("Bad fixture position.");
            var nativeCache = File.ReadAllBytes(Path.Combine(source, "LEVELS.TMP"));
            string root = Path.Combine(Path.GetTempPath(), "wa-darkmoon-native-replay-" + Guid.NewGuid());
            string overlay = Path.Combine(root, "cloud_saves");
            Directory.CreateDirectory(overlay);
            foreach (var name in Enumerable.Range(0, 6).Select(i => $"EOBDATA{i}.SAV"))
                if (File.Exists(Path.Combine(source, name)))
                    File.Copy(Path.Combine(source, name), Path.Combine(overlay, name));
            string cache = Path.Combine(overlay, "LEVELS.TMP");
            var nonmatchingCache = (byte[])nativeCache.Clone();
            nonmatchingCache[0] ^= 1;
            File.WriteAllBytes(cache, nonmatchingCache);
            string prefs = Path.Combine(root, "preferences.json");
            var window = new MainWindow(prefs);
            using var observer = new EobDosReloadObserver(overlay, root, darkMoon: true);
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var switchGame = typeof(MainWindow).GetMethod("SwitchGame", flags)!;
                switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "DarkMoon")]);
                var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],
                    new byte[DungeonGeometry.WallFlagCount], darkMoon: true) { NativeVisitsAreCurrent = false };
                window.ApplyClassicLiveSample(other, geometry);
                DungeonPosition.TryDecode(level, block + 1, 2, out var previousTile, 16);
                window.ApplyClassicLiveSample(previousTile, geometry);
                window.ApplyClassicLiveSample(current, geometry);
                File.Delete(cache);
                File.WriteAllBytes(cache, nativeCache);
                var timeout = System.Diagnostics.Stopwatch.StartNew();
                EobDosReloadObserver.Reload? restored = null;
                while (restored == null && timeout.ElapsedMilliseconds < 2500)
                {
                    restored = observer.Poll(current, mayResolve: true);
                    Thread.Sleep(20);
                }
                if (restored == null || restored.Identity != MainWindow.EobSaveFileIdentity(Path.Combine(overlay, slot)) ||
                    !window.ApplyConfirmedEobDosReload(restored, geometry))
                    throw new InvalidOperationException($"Real {language} fixture did not resolve and apply the expected DOS save.");
                var entries = window.EobLibraryEntries();
                if (((MapCanvas)window.FindName("Overview")).Map?.Tiles.SetEquals([block]) != true)
                    throw new InvalidOperationException($"Real {language} fixture leaked a previous path into the loaded DOS map.");
                if (entries.Any(e => !e.Archived && e.Level != level) ||
                    !entries.Any(e => !e.Archived && e.Level == level) ||
                    !entries.Any(e => e.Archived && e.Level == other.Level))
                    throw new InvalidOperationException($"Real {language} fixture left maps from the previous run active.");
                if (!File.ReadAllBytes(cache).SequenceEqual(nativeCache) ||
                    Enumerable.Range(0, 6).Select(i => $"EOBDATA{i}.SAV").Any(name =>
                        File.Exists(Path.Combine(source, name)) &&
                        !File.ReadAllBytes(Path.Combine(overlay, name)).SequenceEqual(File.ReadAllBytes(Path.Combine(source, name)))))
                    throw new InvalidOperationException("A native fixture was modified.");
            }
            finally { window.Close(); }
            Console.WriteLine($"PASS Darkmoon {language}: real DOS cache and save copies replayed through Windows file watcher and WPF.");
        }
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
                    if (window.ApplyConfirmedEobDosReload(new("unrecorded", At(block), 1), geo) ||
                        canvas.Map?.Tiles.SetEquals([block, block + 1]) != true ||
                        !window.ApplyConfirmedEobDosReload(new(first.Identity, At(block), 2), geo) ||
                        canvas.Map?.Tiles.SetEquals([block]) != true ||
                        Notes(window).Notes.GetValueOrDefault($"{area}:{block}") != "First version")
                        throw new InvalidOperationException("Live restore did not protect unknown data or replace the exact prior map and notes.");
                }
                int otherArea = area + 1;
                if (!DungeonPosition.TryDecode(otherArea, block, 0, out var otherPosition))
                    throw new InvalidOperationException("Bad other-level test position.");
                window.ApplyClassicLiveSample(otherPosition, geo);
                window.ApplyClassicLiveSample(At(block), geo);
                Notes(window).Notes[$"{area}:{block}"] = "Discarded branch note";
                var geometryData = new byte[DungeonGeometry.BlockDataSize];
                geometryData[(block - 1) * 12 + 8] = 2; // The genuine visited bit, not the current party tile.
                var loadedGeometry = new DungeonGeometry(geometryData, new byte[DungeonGeometry.WallFlagCount],
                    darkMoon: darkMoon);
                string previouslyUnseen = MainWindow.EobSaveFileIdentity(file)!;
                if (previouslyUnseen == first.Identity || previouslyUnseen == second.Identity ||
                    window.ApplyConfirmedEobDosReload(new(previouslyUnseen, At(block + 1), 3), loadedGeometry) ||
                    !window.EobLibraryEntries().Any(entry => entry.Level == otherArea && !entry.Archived))
                    throw new InvalidOperationException("A wrong position discarded an active level.");
                string brokenPath = Path.Combine(root, "EobDosCheckpoints", $"{game}-{previouslyUnseen}.json");
                string checkpointKey = $"{game}:file:{previouslyUnseen}";
                const string truncated = """{"Map":{"Level":3""";
                File.WriteAllText(brokenPath, truncated);
                void RejectBrokenCheckpoint()
                {
                    if (window.ApplyConfirmedEobDosReload(new(previouslyUnseen, At(block), 5), loadedGeometry) ||
                        window.RestoreEobFileCheckpoint(checkpointKey) != MainWindow.EobCheckpointResult.Unreadable ||
                        Notes(window).Notes.GetValueOrDefault($"{area}:{block}") != "Discarded branch note" ||
                        !window.EobLibraryEntries().Any(entry => entry.Level == otherArea && !entry.Archived))
                        throw new InvalidOperationException("An unreadable checkpoint was confused with a missing one.");
                }
                RejectBrokenCheckpoint();
                if (File.ReadAllText(brokenPath) != truncated)
                    throw new InvalidOperationException("Reload overwrote an unreadable checkpoint.");
                using (File.Open(brokenPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    RejectBrokenCheckpoint();
                File.Delete(brokenPath); // The checkpoint is now actually absent.

                if (!window.ApplyConfirmedEobDosReload(new(previouslyUnseen, At(block), 5), loadedGeometry) ||
                    canvas.Map?.Tiles.SetEquals([block - 1, block]) != true ||
                    Notes(window).Notes.Count != 0 ||
                    window.EobLibraryEntries().Any(entry => entry.Level == otherArea && !entry.Archived) ||
                    !window.EobLibraryEntries().Any(entry => entry.Level == otherArea && entry.Archived))
                    throw new InvalidOperationException("Confirmed DOS reload without a checkpoint must keep only native visits and preserve the archive.");
                string prefsJson = File.ReadAllText(prefs);
                if (!prefsJson.Contains("Discarded branch note", StringComparison.Ordinal))
                    throw new InvalidOperationException("The unsaved note was not retained as a draft.");
                window.ApplyClassicLiveSample(otherPosition, geo);
                window.ApplyClassicLiveSample(At(block), geo);
                Notes(window).Notes[$"{area}:{block}"] = "Unconfirmed branch note";
                if (!window.ApplyConfirmedEobDosReload(new(previouslyUnseen, At(block), 6), geo) ||
                    canvas.Map?.Tiles.SetEquals([block]) != true || Notes(window).Notes.Count != 0 ||
                    window.EobLibraryEntries().Any(entry => entry.Level == otherArea && !entry.Archived))
                    throw new InvalidOperationException("An exact reload without native visits or a checkpoint retained a previous branch.");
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
        Console.WriteLine($"PASS EOB {(darkMoon ? "II" : "I")}: separate slots and versions, restart, atomic no-overwrite, and unreadable versus absent snapshots.");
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
