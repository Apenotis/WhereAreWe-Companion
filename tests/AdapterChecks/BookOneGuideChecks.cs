#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneGuideChecks
{
    internal static void Run()
    {
        var goldKey = BookOneQuestAnchors.All.Single(a => a.Area == 43);
        Need(goldKey.Event == 0 && goldKey.Tile == 355 && goldKey.Mask == 0x30,
            "The gold key hint must point east at the dog statue, not at either gold-only chest.");
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                string prefs = Path.Combine(Path.GetTempPath(), "BookOneGuide-" + Guid.NewGuid(), "preferences.json");
                main = new MainWindow(prefs);
                main.Show();
                var button = (Button)main.FindName("BookOneGuideButton");
                Need(button.Visibility == Visibility.Collapsed, "Guide must not appear at startup.");
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var game = typeof(MainWindow).GetField("game", flags)!;
                typeof(MainWindow).GetMethod("SwitchGame", flags)!.Invoke(main, [Enum.Parse(game.FieldType, "BookOne")]);
                var floors = new DungeonTileFeature[1024];
                floors[492] = DungeonTileFeature.AreaExit;
                floors[494] = DungeonTileFeature.StairsDown;
                var geometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize], new byte[DungeonGeometry.WallFlagCount],
                    distinguishOpenDoors: true, floorFeatures: floors);
                void Apply(int area, int tile = 170)
                {
                    Need(DungeonPosition.TryDecode(area, tile, 2, out var current, BookOneDosMap.MapLimit), "Synthetic position.");
                    main.ApplyClassicLiveSample(current, geometry);
                }
                Apply(1);
                var language = (ComboBox)main.FindName("UiLanguagePicker");
                language.SelectedIndex = 0;
                Need(button.Visibility == Visibility.Visible && Equals(button.Content, "Spielhilfe"), "Live Book One must show German guide.");
                var options = (Button)main.FindName("GameOptionsButton");
                options.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var field = typeof(MainWindow).GetField("bookOneGuide", flags)!;
                var window = (BookOneGuideWindow)field.GetValue(main)!;
                var tabs = (TabControl)window.Content;
                Need(tabs.Items.Count == 7 && !window.English, "All seven guide pages must exist in German.");
                StackPanel Page(int index) => (StackPanel)((ScrollViewer)((TabItem)tabs.Items[index]).Content).Content;
                var hints = Page(1);
                var first = hints.Children.OfType<Expander>().First();
                var body = (StackPanel)first.Content;
                var hint = body.Children.OfType<TextBlock>().First();
                var feedback = body.Children.OfType<TextBlock>().Last();
                var next = body.Children.OfType<Button>().First();
                var mark = body.Children.OfType<Button>().Last();
                var canvas = (MapCanvas)main.FindName("Overview");
                Need(mark.Visibility == Visibility.Collapsed && canvas.BookOneHintSelection == null, "Marking must be hidden until the solution is opened.");
                Need(hint.Visibility == Visibility.Collapsed && hint.Text.Length == 0, "Spoiler is hidden initially.");
                next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(!hint.Text.Contains("(12, 0)"), "The first hint must not reveal coordinates.");
                next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(!hint.Text.Contains("(12, 0)"), "The second hint must not reveal coordinates.");
                next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(hint.Text.Contains("(12, 0)") && !next.IsEnabled, "Final click reveals exact solution.");
                Need(mark.Visibility == Visibility.Visible && canvas.BookOneHintSelection == null, "The solution only offers a mark; it does not place one.");
                mark.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(canvas.BookOneHintSelection == null &&
                    canvas.Map!.Tiles.SetEquals(new[] { 170 }) && feedback.Text.Contains("noch im Nebel"),
                    "A hidden target cannot be marked or added to the run.");
                Apply(1, 492);
                mark.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(canvas.BookOneHintSelection?.DiscoveredTiles(canvas.Map!.Tiles).SequenceEqual(new[] { 492 }) == true &&
                    !feedback.Text.Contains("Nebel"), "An explored target is highlighted normally.");
                Apply(24);
                Need(canvas.BookOneHintSelection == null, "A marker never persists into another area.");
                mark.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(canvas.BookOneHintSelection == null, "A stale button cannot mark another live area.");
                Need(hints.Children.OfType<Expander>().Single().Header.Equals("Zurück nach Sorpigal"), "Hints follow the live area.");
                var spells = Page(2);
                var search = spells.Children.OfType<TextBox>().Single();
                var results = spells.Children.OfType<StackPanel>().Single();
                Need(results.Children.Count == 188 && BookOneGuide.Spells.Count == 94 &&
                    BookOneGuide.Spells.Select(s => (s.Cleric, s.Level, s.Number)).Distinct().Count() == 94,
                    "Seven levels with 94 distinct entries.");
                var rare = BookOneGuide.Spells.Single(s => !s.Cleric && s.Level == 7 && s.Number == 2);
                Need(rare.Name == "Duplication" && rare.Gems == 100, "Exceptional costs follow the manual.");
                search.Text = "Gibt einer Figur 8 Trefferpunkte";
                Need(results.Children.OfType<TextBlock>().Any(x => x.Text.Contains("First Aid")) && results.Children.Count == 2,
                    "German search finds the English spell name from its effect.");
                language.SelectedIndex = 1;
                Need(field.GetValue(main) == null && Equals(button.Content, "Game guide"), "Switching language drops the stale guide.");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(field.GetValue(main) is BookOneGuideWindow { English: true }, "English guide can reopen.");
                typeof(MainWindow).GetField("live", flags)!.SetValue(main, false);
                typeof(MainWindow).GetMethod("Refresh", flags)!.Invoke(main, null);
                Need(button.Visibility == Visibility.Collapsed && field.GetValue(main) == null, "Guide must hide and close when live context ends.");

                // Every quest checkpoint follows the same gate in both languages.
                foreach (bool english in new[] { false, true })
                {
                    var collected = new List<(int, int)>();
                    var guide = new BookOneGuideWindow(english, 0,
                        markHint: (area, tile) => { collected.Add((area, tile)); return LoreHintMarkResult.Unexplored; },
                        questAnchors: BookOneQuestAnchors.All);
                    var questTabs = (TabControl)guide.Content;
                    var sidePage = (TabItem)questTabs.Items[5];
                    Need(Equals(sidePage.Header, english ? "Side quests (spoilers)" : "Nebenquests (Spoiler)"),
                        "Optional objectives have an explicit, localized spoiler tab.");
                    var lords = ((StackPanel)((ScrollViewer)sidePage.Content).Content).Children.OfType<Expander>().ToArray();
                    Need(lords.Length == 3 && lords.All(x => !x.IsExpanded), "All three lords start collapsed.");
                    for (int i = 0; i < lords.Length; ++i)
                    {
                        var orders = ((StackPanel)lords[i].Content).Children.OfType<Expander>().ToArray();
                        Need(orders.Length == 7 && orders.All(x => !x.IsExpanded), "All seven orders start collapsed per lord.");
                        for (int j = 0; j < orders.Length; ++j)
                            Need(((TextBlock)orders[j].Content).Text == BookOneLordQuests.All[i].Orders[j].For(english),
                                "Localized order matches the selected quest.");
                    }
                    var questHints = (StackPanel)((ScrollViewer)((TabItem)questTabs.Items[1]).Content).Content;
                    foreach (var group in BookOneQuestAnchors.All.GroupBy(a => a.Area))
                    {
                        guide.SetArea(group.Key);
                        foreach (var anchor in group)
                        {
                            var row = questHints.Children.OfType<Expander>().Single(x => Equals(x.Header, anchor.Name.For(english)));
                            var controls = ((StackPanel)row.Content).Children.OfType<Button>().ToArray();
                            Need(controls[1].Visibility == Visibility.Collapsed, "Quest marker hidden before spoilers.");
                            for (int step = 0; step < 3; step++)
                            {
                                controls[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Need((controls[1].Visibility == Visibility.Visible) == (step == 2),
                                    "Quest marker is visible only after all three hints.");
                            }
                            controls[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Need(collected[^1] == (anchor.Area, anchor.Tile), "Mark only the selected quest checkpoint.");
                        }
                    }
                    Need(collected.Count == BookOneQuestAnchors.All.Length, "Exactly one mark per intentional click.");
                    guide.Close();
                }
            }
            catch (Exception ex) { error = ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Book One WPF guide verification failed.", error);
        Console.WriteLine("PASS Book One game-scoped DE/EN guide, area-specific gated hints and spell search.");
    }
    internal static void Live()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                string prefs = Path.Combine(Path.GetTempPath(), "BookOneGuideLive-" + Guid.NewGuid(), "preferences.json");
                main = new MainWindow(prefs);
                main.Show();
                var guideButton = (Button)main.FindName("BookOneGuideButton");
                var options = (Button)main.FindName("GameOptionsButton");
                var status = (TextBlock)main.FindName("Status");
                var heading = (TextBlock)main.FindName("MapHeading");
                var frame = new System.Windows.Threading.DispatcherFrame();
                var deadline = DateTime.UtcNow.AddSeconds(25);
                bool opened = false;
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                timer.Tick += (_, _) =>
                {
                    if (guideButton.Visibility == Visibility.Visible)
                    {
                        try
                        {
                            options.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            guideButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            var guide = (BookOneGuideWindow?)typeof(MainWindow).GetField("bookOneGuide", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(main);
                            opened = guide is { IsVisible: true, English: true, NativeItemCount: 254 }
                                && guide.Content is TabControl { Items.Count: 7 }
                                && guide.VerifiedQuestAnchorCount == BookOneQuestAnchors.All.Length;
                            var map = ((MapCanvas)main.FindName("Overview")).Map;
                            if (heading.Text == "Sorpigal")
                            {
                                Need(map?.Floor(328) == DungeonTileFeature.Hint, "The original DOS map must supply Sorpigal's public sign.");
                                Console.WriteLine($"LIVE Book One fixtures: public sign explored={map!.Tiles.Contains(328)}, door 201/E={map.Edge(201, 1)}, reciprocal 202/W={map.Edge(202, 3)}.");
                            }
                            if (heading.Text == "Sorpigal")
                                Need(map?.Floor(492) == DungeonTileFeature.AreaExit,
                                    "The authentic Sorpigal DOS map must supply its public exit.");
                            if (heading.Text == "Sorpigal")
                                Need(map?.Floor(494) == DungeonTileFeature.StairsDown, "Sorpigal must supply its real descent.");
                            if (heading.Text == "Cavern under Sorpigal")
                                Need(map?.Floor(494) == DungeonTileFeature.StairsUp, "The cave must supply its real return stairs.");
                            if (heading.Text == "Area C-2")
                                Need(map?.Floor(170) == DungeonTileFeature.AreaExit,
                                    "The authentic C-2 DOS map must supply its return passage.");
                            if (heading.Text == "Sorpigal" && guide?.Content is TabControl pages)
                            {
                                var hints = (StackPanel)((ScrollViewer)((TabItem)pages.Items[1]).Content).Content;
                                var body = (StackPanel)hints.Children.OfType<Expander>().First().Content;
                                var buttons = body.Children.OfType<Button>().ToArray();
                                var canvas = (MapCanvas)main.FindName("Overview");
                                var before = map!.Tiles.ToHashSet();
                                for (int step = 0; step < 3; step++) buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Need(buttons[1].Visibility == Visibility.Visible && canvas.BookOneHintSelection == null,
                                    "Real GOG hint reveals the marker control only after the solution.");
                                buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Need((before.Contains(492)
                                        ? canvas.BookOneHintSelection is { Area: 1 } mark && mark.Anchors.SequenceEqual(new[] { 492 })
                                        : canvas.BookOneHintSelection == null)
                                    && map.Tiles.SetEquals(before), "Real GOG marker uses the checked anchor only when explored.");
                                guide.Close();
                                Need(canvas.BookOneHintSelection == null, "Closing the guide clears the live marker.");
                            }
                            if (heading.Text == "Cavern under Sorpigal" && guide?.Content is TabControl cavePages)
                            {
                                var hints = (StackPanel)((ScrollViewer)((TabItem)cavePages.Items[1]).Content).Content;
                                var anchor = BookOneQuestAnchors.All.Single(a => a.Area == 6);
                                var row = hints.Children.OfType<Expander>().Single(x => Equals(x.Header, anchor.Name.En));
                                var buttons = ((StackPanel)row.Content).Children.OfType<Button>().ToArray();
                                var canvas = (MapCanvas)main.FindName("Overview");
                                var before = map!.Tiles.ToHashSet();
                                for (int step = 0; step < 3; step++) buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Need((before.Contains(anchor.Tile)
                                        ? canvas.BookOneHintSelection is { Area: 6 } mark && mark.Anchors.SequenceEqual(new[] { anchor.Tile })
                                        : canvas.BookOneHintSelection == null)
                                    && map.Tiles.SetEquals(before), "Real cave quest marker uses the checked anchor only when explored.");
                            }
                            if (map?.Level == 55 && guide?.Content is TabControl finalePages)
                            {
                                Need(status.Text.Contains("ScummVM", StringComparison.Ordinal), "Finale should be a live ScummVM test.");
                                var hints = (StackPanel)((ScrollViewer)((TabItem)finalePages.Items[1]).Content).Content;
                                var guardian = BookOneQuestAnchors.All.Single(a => a.Area == 55 && a.Tile == 262);
                                var row = hints.Children.OfType<Expander>().Single(x => Equals(x.Header, guardian.Name.En));
                                var buttons = ((StackPanel)row.Content).Children.OfType<Button>().ToArray();
                                var canvas = (MapCanvas)main.FindName("Overview");
                                var before = map.Tiles.ToHashSet();
                                Need(map.Tiles.Contains(262) && buttons[1].Visibility == Visibility.Collapsed, "Guardian is visible in the game but its hint stays gated.");
                                for (int step = 0; step < 3; step++) buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Need(canvas.BookOneHintSelection is { Area: 55 } mark && mark.Anchors.SequenceEqual(new[] { 262 }) &&
                                    map.Tiles.SetEquals(before), "Guardian marker must match the explored real finale tile without revealing any other tile.");
                                guide.Close();
                                Need(canvas.BookOneHintSelection == null, "Closing the finale guide clears the live marker.");
                                Console.WriteLine("PASS MM1 live finale guide: Guardian hint gates and marks exactly 55/262.");
                            }
                            Console.WriteLine($"LIVE Book One: {heading.Text}, guide={guide?.Title}, status={status.Text}");
                        }
                        catch (Exception ex) { error = ex; }
                        frame.Continue = false;
                    }
                    else if (DateTime.UtcNow >= deadline)
                        frame.Continue = false;
                };
                timer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                timer.Stop();
                Need(opened, "The live MM1 game did not open its guide.");
            }
            catch (Exception ex) { error ??= ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Book One live guide verification failed.", error);
    }

    internal static void VerifyHintData(string folder)
    {
        var recognized = BookOneDosItems.Read(Path.Combine(folder, "MM.EXE"));
        Need(recognized.Length == 254, "A recognized stock GOG release is required.");
        byte[] maze = File.ReadAllBytes(Path.Combine(folder, "MAZEDATA.DTA"));
        Need(maze.Length == 55 * 512, "Expected 55 original map records.");
        foreach (var group in BookOneGuide.Hints.Where(h => h.Tile != null).GroupBy(h => h.Area))
        {
            int area = group.Key;
            int nativeOffset = (area - 1) * 512;
            byte[] sample = new byte[BookOneDosMap.SnapshotSize];
            BookOneDosMap.Signature.CopyTo(sample, BookOneDosMap.Lead);
            sample[0] = (byte)((area - 1) * 2);
            sample[BookOneDosMap.Lead + 39] = 6;
            sample[BookOneDosMap.Lead + 164] = 0xc0;
            maze.AsSpan(nativeOffset, 512).CopyTo(sample.AsSpan(BookOneDosMap.Lead + 353));
            Need(BookOneDosMap.TryDecode(sample, out _, out var geometry), "Decode original map table.");
            foreach (var hint in group)
            {
                int tile = hint.Tile!.Value;
                Need(geometry.TileFeatureAt(new System.Drawing.Point(tile % 32, tile / 32), area) == hint.Feature
                    && !geometry.WasVisited(tile), "Hint anchor must match its original floor feature without creating a visit.");
            }
        }
        var anchors = BookOneQuestAnchors.ReadVerified(folder);
        foreach (var (overlay, signatures) in new (string, string[])[]
        {
            ("WHITEW", ["STRONGHOLD IN RAVENS WOOD", "FIND LORD KILBURN", "SECRET OF PORTSMITH", "PIRATES SECRET COVE",
                "SHIPWRECK OF THE JOLLY RAVEN", "PIRATE GHOST SHIP ANARCHIST", "DEFEAT THE STRONGHOLD IN RAVENS WOOD"]),
            ("BLACKRN", ["ANCIENT RUINS", "BLITHES PEAK", "SAMPLE OF THEIR GOODS", "SHRINE OF OKZAR",
                "FABLED FOUNTAIN", "RIDDLE OF THE RUBY", "IN THE ENCHANTED FOREST"]),
            ("BLACKRS", ["GARLIC", "WOLFSBANE", "BELLADONNA", "HEAD OF A MEDUSA", "EYE OF A WYVERN", "DRAGONS TOOTH", "THE RING OF OKIRM"])
        })
        {
            string originalText = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(folder, overlay + ".OVR")));
            int after = 0;
            foreach (string signature in signatures)
            {
                int position = originalText.IndexOf(signature, after, StringComparison.Ordinal);
                Need(position >= after, $"Original order not found in {overlay}: {signature}");
                after = position + signature.Length;
            }
        }
        Console.WriteLine("PASS 21 original lord objectives in original order across three GOG overlays.");
        Need(anchors.Length == BookOneQuestAnchors.All.Length &&
            anchors.Select(a => (a.Area, a.Tile)).Distinct().Count() == anchors.Length,
            "All original quest anchors must match the installed overlay and special square.");
        foreach (var a in anchors)
        {
            var overlay = a.Overlay is { } name ? File.ReadAllBytes(Path.Combine(folder, name + ".OVR")) : [];
            var altered = maze.ToArray();
            altered[(a.Area - 1) * 512 + 256 + a.Y * 16 + a.X] &= 0x7f;
            Need(!BookOneQuestAnchors.Match(a, altered, overlay), "An ordinary square cannot be a quest anchor.");
            if (overlay.Length > 0)
                Need(!BookOneQuestAnchors.Match(a, maze, overlay.AsSpan(0, 14)), "A truncated overlay cannot publish an anchor.");
        }
        var signs = BookOnePublicSigns.Read(Path.Combine(folder, "MM.EXE"));
        Need(signs.Length == 109 && signs.Select(s => (s.Area, s.Block)).Distinct().Count() == 109 &&
            BookOnePublicSigns.Read(null).Length == 0, "Each verified public fixture has one original tile.");
        Need(signs.Count(s => s.Feature == DungeonTileFeature.Hint) == 42 &&
            signs.Count(s => s.Feature == DungeonTileFeature.AreaExit) == 27 &&
            signs.Count(s => s.Feature == DungeonTileFeature.StairsDown) == 16 &&
            signs.Count(s => s.Feature == DungeonTileFeature.StairsUp) == 19 &&
            signs.Count(s => s.Feature == DungeonTileFeature.Teleporter) == 5,
            "The original public fixture catalog must cover signs, exits, both stair directions and portals.");
        foreach (var group in signs.GroupBy(s => s.Area))
        {
            int area = group.Key;
            byte[] sample = new byte[BookOneDosMap.SnapshotSize];
            BookOneDosMap.Signature.CopyTo(sample, BookOneDosMap.Lead);
            sample[0] = (byte)((area - 1) * 2);
            sample[BookOneDosMap.Lead + 39] = 6;
            sample[BookOneDosMap.Lead + 164] = 0xc0;
            maze.AsSpan((area - 1) * 512, 512).CopyTo(sample.AsSpan(BookOneDosMap.Lead + 353));
            Need(BookOneDosMap.TryDecode(sample, out _, out var geometry, signs), "Decode public fixtures from original map.");
            var visible = new LevelMap { Level = area, Geometry = geometry };
            byte[] overlay = File.ReadAllBytes(Path.Combine(folder, group.First().Overlay + ".OVR"));
            foreach (var sign in group)
            {
                Need(visible.Floor(sign.Block) == sign.Feature && !geometry.WasVisited(sign.Block),
                    "A public fixture is not itself a visited square.");
                // AreaExit shares the generic floor renderer but occupies a dedicated legend bit.
                ulong legend = sign.Feature == DungeonTileFeature.AreaExit ? 1UL << 63 : 1UL << (4 + (int)sign.Feature);
                Need((MapCanvas.ObservedSymbols(visible) & legend) == 0,
                    "An unvisited public fixture must not show in the legend.");
                visible.Tiles.Add(sign.Block);
                Need((MapCanvas.ObservedSymbols(visible) & legend) != 0,
                    "An explored public fixture contributes its own legend symbol.");
                visible.Tiles.Remove(sign.Block);

                Need(BookOnePublicSigns.Matches(sign, maze, overlay) &&
                    !BookOnePublicSigns.Matches(sign, maze, overlay.AsSpan(0, 14)),
                    "A truncated overlay cannot publish a public fixture.");
                var invalid = maze.ToArray();
                invalid[(area - 1) * 512 + 256 + sign.NativeTile] &= 0x7f;
                Need(!BookOnePublicSigns.Matches(sign, invalid, overlay),
                    "A catalog entry without the original special bit cannot publish a fixture.");
                int liveState = BookOneDosMap.Lead + 609 + sign.NativeTile;
                byte initialState = sample[liveState];
                sample[liveState] &= 0x7f;
                Need(BookOneDosMap.TryDecode(sample, out _, out var updated, signs) &&
                    updated.TileFeatureAt(new System.Drawing.Point(sign.Block % 32, sign.Block / 32), area)
                        == DungeonTileFeature.None, "The mapper must drop the symbol if the live special bit clears.");
                sample[liveState] = initialState;
            }
            if (area == 1)
            {
                Need(visible.Floor(229) == DungeonTileFeature.None, "Do not give away the hidden trapdoor at (5,8).");
                Need(visible.Edge(201, 1) == DungeonEdge.Door && visible.Edge(202, 3) == DungeonEdge.Door,
                    "Stock Sorpigal starts with both faces of the test door closed.");
            }
        }
        Console.WriteLine($"PASS 4 public passage and {anchors.Length} quest/encounter anchors against the original GOG data.");
        Console.WriteLine($"PASS {signs.Length} GOG public fixtures in {signs.Select(s => s.Area).Distinct().Count()} areas: signs, stairs, exits, portals, fog-safe legend and live flag validation.");
    }

    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
