#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GatesBatchChecks
{
    internal static void Run(string folder, bool live, int? expectedArea = null)
    {
        var items = GatesItems.Read(folder);
        Need(items.Length == 255, "Recognized 255 original GOG item entries.");
        Need(items[1].Name == "Small Knife" && items[1].Rating == 3 && items[1].Gold == 5,
            "Reference item record and little-endian value match the original.");
        var castleKey = items.Single(item => item.Id == 213);
        Need(castleKey.Name == "Castle Key" && GatesItems.Describe(castleKey, false).Contains("Passierschlüssel") &&
            GatesItems.Describe(castleKey, true).Contains("Castle pass"), "Castle key uses tested bilingual wording.");
        var modified = File.ReadAllBytes(Path.Combine(folder, "ITEMS.DAT")); modified[0] ^= 1;
        Need(GatesItems.Decode(modified).Length == 0 && GatesItems.Decode(modified.AsSpan(1)).Length == 0,
            "Unknown or truncated tables are not rendered as supported.");
        var spells = GatesSpells.All;
        Need(spells.Length == 96 && spells.Select(s => (s.Cleric, s.Level, s.Number)).Distinct().Count() == 96
            && spells.All(s => s.Level is >= 1 and <= 9 && s.Number is >= 1 and <= 7 && s.En != s.De),
            "96 unique bilingual spell entries.");
        Need(spells[51].Name == "First Aid" && spells[51].Cleric && spells[51].Level == 1 && spells[51].Number == 4 &&
            spells[52].Name == "Light" && spells[52].Points == 1 && spells[4].Name == "Light" && !spells[4].Cleric,
            "The original in-game spell book numbers are distinct from MM1.");

        Exception? error = null;
        var thread = new Thread(() =>
        {
            string prefs = Path.Combine(Path.GetTempPath(), "GatesBatch-" + Guid.NewGuid(), "preferences.json");
            var app = new MainWindow(prefs);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var game = type.GetField("game", hidden)!;
                var session = type.GetField("session", hidden)!;
                var pos = type.GetField("position", hidden)!;
                var options = (Button)app.FindName("BookOneGuideButton");
                var settings = type.GetField("settings", hidden)!.GetValue(app)!;
                var englishUi = settings.GetType().GetProperty("EnglishUi")!;
                if (live)
                {
                    app.Show();
                    var language = (ComboBox)app.FindName("UiLanguagePicker");
                    Need(language.SelectedIndex == 1, "A fresh Companion profile starts in English.");
                    var frame = new DispatcherFrame();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    var elapsed = Stopwatch.StartNew();
                    bool Ready() => game.GetValue(app)?.ToString() == "Gates" &&
                        session.GetValue(app) is DosBoxEobSession { GatesProcessKey: not null } &&
                        pos.GetValue(app) is DungeonPosition p && (expectedArea == null || p.Level == expectedArea) && options.Visibility == Visibility.Visible;
                    timer.Tick += (_, _) => { if (Ready() || elapsed.Elapsed.TotalSeconds > 12) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(Ready(), "Live MM2 should expose the guide through the normal WPF game menu.");
                    var open = type.GetMethod("OpenBookOneGuide", hidden)!;
                    var field = type.GetField("gatesGuide", hidden)!;
                    foreach (bool english in new[] { true, false })
                    {
                        language.SelectedIndex = english ? 1 : 0;
                        Need(englishUi.GetValue(settings) is bool value && value == english,
                            "The normal language control updates settings.");
                        open.Invoke(app, [options, new RoutedEventArgs()]);
                        var w = field.GetValue(app) as GatesGuideWindow;
                        Need(w is { ItemCount: 255 } && w.English == english && w.IsVisible,
                            "The actual menu opens the correct localized guide and original items.");
                        VerifyGuide(w!, ((DungeonPosition)pos.GetValue(app)!).Level, english);
                        w!.Close();
                    }
                    var reopened = new MainWindow(prefs);
                    try
                    {
                        Need(((ComboBox)reopened.FindName("UiLanguagePicker")).SelectedIndex == 0,
                            "German remains selected on a fresh instance with the same profile.");
                    }
                    finally { reopened.Close(); }
                }
                else
                {
                    foreach (bool english in new[] { true, false })
                    {
                        var marked = new List<GatesGuideWindow.Hint>();
                        var guide = new GatesGuideWindow(english, GatesJourney.SquareLakeCaveArea, folder,
                            hint => { marked.Add(hint); return false; });
                        try
                        {
                            VerifyGuide(guide, GatesJourney.SquareLakeCaveArea, english);
                            Need(marked.Count == 0, "Unverified late hints must not create map marks.");
                            guide.SetArea(1);
                            var panel = (StackPanel)Page(guide, 1).Children.OfType<Expander>().First().Content;
                            Click(panel.Children.OfType<Button>().Single());
                            Click(panel.Children.OfType<Button>().Last());
                            Need(marked.Count == 0, "Merely revealing the solution must not mark anything.");
                            var mark = panel.Children.OfType<Button>().Last();
                            Click(mark);
                            Need(marked is [{ Area: 1, Block: 5 }] && mark.ToolTip is string,
                                "Explicit marking requests the verified city gate and handles unexplored tiles.");
                            guide.SetArea(GatesJourney.SquareLakeCaveArea);
                            Need(!((StackPanel)Page(guide, 1).Children.OfType<Expander>().Single().Content)
                                .Children.OfType<TextBlock>().Any(x => x.Text.Contains("Preamble")),
                                "Revisiting an area resets spoiler disclosure.");
                        }
                        finally { guide.Close(); }
                    }
                    // Run-separation unit check: no game file reads and no real notes changed.
                    type.GetMethod("SwitchGame", hidden)!.Invoke(app, [Enum.Parse(game.FieldType, "Gates")]);
                    var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(app)!;
                    app.BeginGatesRun("test:1");
                    var map = new LevelMap { Level = 57 };
                    map.Tiles.Add(488);
                    maps[57] = map;
                    var draft = (MainWindow.Exploration)type.GetProperty("GatesDraft", hidden)!.GetValue(app)!;
                    draft.Notes["57:488"] = "previous game";
                    app.BeginGatesRun("test:2");
                    Need(maps.Count == 0 && app.EobLibraryEntries().All(e => e.Archived) &&
                         app.EobLibraryEntries().Any(e => e.Archived && e.Level == 57),
                        "A new emulator sees no old live maps; the prior game remains in the archive.");
                    var newDraft = (MainWindow.Exploration)type.GetProperty("GatesDraft", hidden)!.GetValue(app)!;
                    Need(newDraft.Notes.Count == 0, "A new emulator must not receive the previous run's notes.");
                }
            }
            catch (Exception ex) { error = ex; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
        Console.WriteLine(live
            ? "PASS MM2 live game menu, bilingual walkthrough and 255 original items; language and spoiler stages verified."
            : "PASS MM2 catalogs, staged bilingual walkthrough, map marker controls and archive isolation.");
    }

    private static StackPanel Page(GatesGuideWindow guide, int index) =>
        (StackPanel)((ScrollViewer)((TabItem)((TabControl)guide.Content).Items[index]).Content).Content;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void VerifyGuide(GatesGuideWindow guide, int area, bool english)
    {
        var route = GatesJourney.MainRoute;
        Need(route.Select(c => c.Id).SequenceEqual(
                new[] { "start", "farview", "promotion", "crown", "peabody", "elements", "kalohn", "final" })
            && route.All(c => c.De != c.En && !string.IsNullOrWhiteSpace(c.De) && !string.IsNullOrWhiteSpace(c.En)),
            "Eight complete bilingual walkthrough chapters in story order.");
        Need(route[^1].De.Contains("wafe (klein, ohne Leerzeichen)") &&
            route[^1].En.Contains("wafe (lowercase, no spaces)"), "The guide reflects the verified DOS password case.");
        var panels = Page(guide, 2).Children.OfType<Expander>().ToArray();
        Need(panels.Length == route.Length && panels.All(panel => !panel.IsExpanded),
            "No walkthrough chapter exposes spoilers by default.");
        for (int i = 0; i < panels.Length; i++)
            Need(Equals(panels[i].Header, english ? route[i].TitleEn : route[i].TitleDe) &&
                 ((TextBlock)panels[i].Content).Text == (english ? route[i].En : route[i].De),
                "The walkthrough displays the complete requested language.");
        if (area != GatesJourney.SquareLakeCaveArea) return;
        var hint = Page(guide, 1).Children.OfType<Expander>().Single();
        Need(!hint.IsExpanded && Equals(hint.Header, english ? "Last riddle" : "Letztes Rätsel"),
            "The live cave opens its own localized collapsed hint.");
        var steps = (StackPanel)hint.Content;
        bool Revealed() => steps.Children.OfType<TextBlock>().Any(x => x.Text.Contains("Preamble"));
        Need(!Revealed() && steps.Children.OfType<Button>().Count() == 1, "Only the coarse hint is visible initially.");
        Click(steps.Children.OfType<Button>().Single());
        Need(!Revealed() && steps.Children.OfType<Button>().Count() == 2, "The finer hint does not reveal the answer.");
        Click(steps.Children.OfType<Button>().Last());
        Need(Revealed() && steps.Children.OfType<Button>().Count() == 2 &&
            steps.Children.OfType<TextBlock>().Any(x => x.Text.Contains(english ? "word 3 letter 1" : "Wort 3 Buchstabe 1")),
            "Only the explicit answer reveals the letter positions; it does not place a map marker.");
    }

    internal static void LiveArchive(int firstPid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            string prefs = Path.Combine(Path.GetTempPath(), "GatesArchive-" + Guid.NewGuid(), "preferences.json");
            var app = new MainWindow(prefs);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var field = type.GetField("session", hidden)!;
                var at = type.GetField("position", hidden)!;
                var draft = type.GetProperty("GatesDraft", hidden)!;
                var archive = type.GetProperty("CurrentExploration", hidden)!;
                var canvas = (MapCanvas)app.FindName("Overview");
                app.Show();

                bool Live(int area, bool first) =>
                    field.GetValue(app) is DosBoxEobSession { GatesProcessKey: string key } &&
                    key.StartsWith(firstPid + ":", StringComparison.Ordinal) == first &&
                    at.GetValue(app) is DungeonPosition p && p.Level == area &&
                    canvas.Map is { Level: var level } && level == area;
                void WaitFor(Func<bool> ready, string fail, int seconds)
                {
                    var frame = new DispatcherFrame();
                    var elapsed = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (ready() || elapsed.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(ready(), fail);
                }

                WaitFor(() => Live(57, true), "Expected live Castle Woodhaven.", 15);
                ((MainWindow.Exploration)draft.GetValue(app)!).Notes["57:488"] = "Woodhaven QA-only note";
                Console.WriteLine("READY: Woodhaven draft. Start the isolated Middlegate copy in a new emulator.");
                WaitFor(() => Live(1, false), "Expected fresh Middlegate without restarting Companion.", 180);

                var entries = app.EobLibraryEntries();
                Need(entries.Any(e => e.Level == 1 && !e.Archived) &&
                    entries.Any(e => e.Level == 57 && e.Archived) &&
                    entries.All(e => e.Archived || e.Level == 1), "Fresh live library must not contain Woodhaven.");
                Need(((MainWindow.Exploration)draft.GetValue(app)!).Notes.Count == 0,
                    "The fresh party must not inherit the previous process notes.");
                var history = (MainWindow.Exploration)archive.GetValue(app)!;
                Need(history.Notes.GetValueOrDefault("57:488") == "Woodhaven QA-only note", "The old note is archived.");
                var restore = type.GetMethod("RestoreMap", hidden | BindingFlags.Static)!;
                var preview = restore.Invoke(null, [history, 57, history.Maps[57]]);
                type.GetMethod("ShowLibraryPreview", hidden)!.Invoke(app, [preview]);
                Need(canvas.Map?.Level == 57, "Opening the archived castle showed the stored map.");
                type.GetMethod("ToggleDemo", hidden)!.Invoke(app, [app.FindName("DemoButton"), new RoutedEventArgs()]);
                WaitFor(() => Live(1, false), "Back to live map did not restore Middlegate.", 10);
                Console.WriteLine("PASS MM2 original DOSBox relaunch: notes and castle only in the archive; archive back to live works.");
            }
            catch (Exception ex) { error = ex; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    internal static void LiveInn(int pid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            string prefs = Path.Combine(Path.GetTempPath(), "GatesInn-" + Guid.NewGuid(), "preferences.json");
            var app = new MainWindow(prefs);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var source = type.GetField("session", hidden)!;
                var at = type.GetField("position", hidden)!;
                var live = type.GetField("live", hidden)!;
                var draft = type.GetProperty("GatesDraft", hidden)!;
                var archive = type.GetProperty("CurrentExploration", hidden)!;
                bool SameProcess() => source.GetValue(app) is DosBoxEobSession { GatesProcessKey: string key } &&
                    key.StartsWith(pid + ":", StringComparison.Ordinal);
                bool Playing() => SameProcess() && live.GetValue(app) is true &&
                    at.GetValue(app) is DungeonPosition { Level: 1 };
                bool AskedToSignIn() =>
                    (source.GetValue(app) as DosBoxEobSession)?.ReadGatesNativeMenu() == (0x9763, 0xC188);
                void WaitFor(Func<bool> ready, string fail, int seconds)
                {
                    var frame = new DispatcherFrame();
                    var elapsed = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (ready() || elapsed.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(ready(), fail);
                }
                app.Show();
                WaitFor(Playing, "Expected live Middlegate.", 15);
                ((MainWindow.Exploration)draft.GetValue(app)!).Notes["1:391"] = "Pre-inn QA note";
                Console.WriteLine("READY: approach the original innkeeper.");
                WaitFor(AskedToSignIn, "Expected the original Y/N question.", 180);
                Console.WriteLine("READY: decline the original innkeeper.");
                WaitFor(() => !AskedToSignIn() && Playing(), "Expected the decline to return to the game.", 90);
                Need(((MainWindow.Exploration)draft.GetValue(app)!).Notes.Count == 1,
                    "Declining must not detach the live draft.");
                Console.WriteLine("PASS decline preserved the draft. Now confirm the original innkeeper.");
                WaitFor(() => SameProcess() && live.GetValue(app) is false && at.GetValue(app) == null,
                    "The native roster still looked like an active map.", 180);
                Need(((MainWindow.Exploration)draft.GetValue(app)!).Notes.Count == 0 &&
                    ((MainWindow.Exploration)archive.GetValue(app)!).Notes.GetValueOrDefault("1:391") == "Pre-inn QA note",
                    "Signing in archives the old note, rather than deleting it or leaving it live.");
                Console.WriteLine("PASS native roster has no live map. Now change the group and press Z.");
                WaitFor(Playing, "Expected new group in the same DOSBox process.", 90);
                Need(((MainWindow.Exploration)draft.GetValue(app)!).Notes.Count == 0 &&
                    app.EobLibraryEntries().Any(entry => entry.Level == 1 && !entry.Archived),
                    "The new group has a live map but no prior note.");
                Console.WriteLine("PASS original MM2 inn: decline retained notes; native check-in hid the map; the new group did not inherit notes.");
            }
            catch (Exception ex) { error = ex; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    internal static void LiveCheckpoint(string prefs, string slot, bool record)
    {
        Need(slot is "A" or "B" or "unknown" or "sequence", "Invalid QA slot.");
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var app = new MainWindow(prefs);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var source = type.GetField("session", hidden)!;
                var at = type.GetField("position", hidden)!;
                var live = type.GetField("live", hidden)!;
                var draft = type.GetProperty("GatesDraft", hidden)!;
                var settings = (MainWindow.Preferences)type.GetField("settings", hidden)!.GetValue(app)!;
                DosBoxEobSession? Source() => source.GetValue(app) as DosBoxEobSession;
                MainWindow.Exploration Draft() => (MainWindow.Exploration)draft.GetValue(app)!;
                bool Playing() => Source()?.GatesProcessKey != null && live.GetValue(app) is true;
                void WaitFor(Func<bool> ready, string fail, int seconds)
                {
                    var frame = new DispatcherFrame();
                    var elapsed = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (ready() || elapsed.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(ready(), fail);
                }
                app.Show();
                if (record)
                {
                    int count = settings.GatesCheckpoints.Count;
                    Console.WriteLine($"READY {slot}: visit {(slot == "A" ? "Middlegate" : "the C-2 overworld")}, then save at the original inn.");
                    WaitFor(() => Playing() && at.GetValue(app) is DungeonPosition p && p.Level == (slot == "A" ? 1 : 12),
                        "Expected exploration prior to saving.", 240);
                    var position = (DungeonPosition)at.GetValue(app)!;
                    string key = $"{position.Level}:{position.Block}";
                    Draft().Notes[key] = "QA save " + slot;
                    Draft().Notes["1:391"] = "QA version " + slot;
                    Draft().Categories["1:391"] = "quest";
                    Console.WriteLine($"NOTE {slot}: added at {key} as well as the shared inn tile.");
                    WaitFor(() => settings.GatesCheckpoints.Count == count + 1,
                        "Did not bind a new exact native checkpoint.", 240);
                    var checkpoint = settings.GatesCheckpoints.Values.Last();
                    Need(checkpoint.Notes.GetValueOrDefault("1:391") == "QA version " + slot &&
                         checkpoint.Maps.ContainsKey(1) && checkpoint.Maps.ContainsKey(12) == (slot == "B"),
                        "Native save receipt contains the wrong maps or note.");
                    Console.WriteLine($"PASS recorded {slot}: {string.Join(",", checkpoint.Maps.Keys.Order())}; note bound to the exact roster.");
                }
                else
                {
                    string? previousProcess = null;
                    foreach (string expected in slot == "sequence" ? new[] { "A", "B", "A", "unknown" } : new[] { slot })
                    {
                        Console.WriteLine($"READY {expected}: start the isolated roster in Middlegate.");
                        WaitFor(() => Playing() && Source()?.GatesProcessKey != previousProcess &&
                            at.GetValue(app) is DungeonPosition { Level: 1, Block: 391 },
                            "Expected live Middlegate inn in the next original emulator process.", 160);
                        previousProcess = Source()?.GatesProcessKey;
                        var areas = app.EobLibraryEntries().Where(e => !e.Archived).Select(e => e.Level).ToHashSet();
                        Need(areas.SetEquals(expected == "B" ? new[] { 1, 12 } : new[] { 1 }), "Wrong live library after loading the roster.");
                        Need(Draft().Notes.GetValueOrDefault("1:391") == (expected == "unknown" ? null : "QA version " + expected),
                            "The same tile should restore only the matching note, not another save.");
                        if (expected != "unknown")
                        {
                            Need(Draft().Categories.GetValueOrDefault("1:391") == "quest", "Marker category should be restored with text.");
                            var checkpoint = settings.GatesCheckpoints.Values.Single(s => s.Notes.GetValueOrDefault("1:391") == "QA version " + expected);
                            var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(app)!;
                            foreach (int area in areas)
                                Need(maps[area].Tiles.SetEquals(checkpoint.Maps[area].Tiles), "Restored explored tiles must match the saved footprint.");
                        }
                        Console.WriteLine($"PASS loaded {expected}: {string.Join(",", areas.Order())}; matched note: {Draft().Notes.GetValueOrDefault("1:391") ?? "none"}.");
                    }
                }
            }
            catch (Exception ex) { error = ex; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    internal static void LiveTown(string prefs, int town, bool record)
    {
        Need(town is >= 1 and <= 5, "Invalid inn.");
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var app = new MainWindow(prefs);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var source = type.GetField("session", hidden)!;
                var at = type.GetField("position", hidden)!;
                var draft = type.GetProperty("GatesDraft", hidden)!;
                var settings = (MainWindow.Preferences)type.GetField("settings", hidden)!.GetValue(app)!;
                MainWindow.Exploration Draft() => (MainWindow.Exploration)draft.GetValue(app)!;
                void WaitFor(Func<bool> ready, string fail, int seconds)
                {
                    var frame = new DispatcherFrame();
                    var elapsed = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (ready() || elapsed.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(ready(), fail);
                }
                app.Show();
                Console.WriteLine($"READY town {town}: {(record ? "save at the original inn" : "restart from the original roster")}.");
                WaitFor(() => source.GetValue(app) is DosBoxEobSession dos &&
                    (record || dos.ReadGatesNativeMenu()?.Main is 0x82AA or 0x82F0 or 0x7E41) &&
                    at.GetValue(app) is DungeonPosition p && p.Level == town,
                    "Expected the original inn map.", 155);
                var pos = (DungeonPosition)at.GetValue(app)!;
                var key = $"{town}:{pos.Block}";
                var value = $"QA inn {town} at {pos.Block}";
                if (record)
                {
                    var count = settings.GatesCheckpoints.Count;
                    Draft().Notes[key] = value;
                    Draft().Categories[key] = "quest";
                    Console.WriteLine($"MARKED town {town}/{pos.Block}.");
                    WaitFor(() => settings.GatesCheckpoints.Count == count + 1, "The native save did not create an exact receipt.", 150);
                    Need(settings.GatesCheckpoints.Values.Any(save => save.Notes.GetValueOrDefault(key) == value),
                        "The exact receipt should contain the inn note.");
                    Console.WriteLine($"PASS recorded town {town}: {key}.");
                }
                else
                {
                    Need(Draft().Notes.GetValueOrDefault(key) == value && Draft().Categories.GetValueOrDefault(key) == "quest",
                        $"Expected exact note at {key}; live identity {(source.GetValue(app) as DosBoxEobSession)?.ReadMatchingGatesSave() ?? "unmatched"}.");
                    Need(app.EobLibraryEntries().Any(entry => entry.Level == town && !entry.Archived), "Inn map not active.");
                    Console.WriteLine($"PASS restored town {town}: {key}.");
                }
            }
            catch (Exception ex) { error = ex; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
