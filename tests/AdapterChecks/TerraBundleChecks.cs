#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class TerraBundleChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static void LiveReferenceAndSwitch(int terraPid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var profile = Path.Combine(Path.GetTempPath(), "terra-switch-" + Guid.NewGuid(), "preferences.json");
            var window = new MainWindow(profile);
            try
            {
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var game = typeof(MainWindow).GetField("game", Hidden)!;
                var live = typeof(MainWindow).GetField("live", Hidden)!;
                bool InGame(string name) => game.GetValue(window)?.ToString() == name && live.GetValue(window) is true;
                var overview = (MapCanvas)window.FindName("Overview");
                var gameOptions = (Button)window.FindName("GameOptionsButton");
                var guideButton = (Button)window.FindName("BookOneGuideButton");
                void OpenGuide()
                {
                    if (!guideButton.IsVisible) gameOptions.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Need(guideButton.IsVisible, "live game exposes its guide");
                    guideButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                window.Show();
                Wait(() => InGame("Mm3") && overview.Map is { Level: 1 } &&
                    session.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(terraPid + ":", StringComparison.Ordinal) == true, "expected isolated Terra town");
                OpenGuide();
                var guide = window.OwnedWindows.OfType<TerraGuideWindow>().Single();
                var spells = Tabs(guide, 3);
                spells.Children.OfType<TextBox>().Single().Text = "Light";
                var light = spells.Children.OfType<StackPanel>().Last().Children.OfType<Expander>()
                    .Single(entry => Equals(entry.Header, "Light"));
                Need(((TextBlock)light.Content).Text.Contains("1 SP"), "the live Terra menu exposes the new 1-SP Light reference");
                var items = Tabs(guide, 4);
                items.Children.OfType<TextBox>().Single().Text = "Gold Master Key";
                Need(items.Children.OfType<StackPanel>().Last().Children.OfType<Expander>().Count() == 0,
                    "the live library leaves key spoilers hidden");
                items.Children.OfType<CheckBox>().Single().IsChecked = true;
                Need(items.Children.OfType<StackPanel>().Last().Children.OfType<Expander>().Count() == 1,
                    "opt-in unlocks the selected reference result");
                Console.WriteLine("PASS Terra live spell/item tabs and spoiler lock. READY: close Terra and load the separate MM2 DOSBox fixture.");
                Wait(() => InGame("Gates") && overview.Map != null &&
                    session.GetValue(window) is DosBoxEobSession gates && gates.GatesProcessKey != null,
                    "expected an actual running Might and Magic II map");
                Need(!window.OwnedWindows.OfType<TerraGuideWindow>().Any() &&
                    !MapCanvas.TerraGateLegendStates(overview.Map).Any(), "Terra guide and gate cannot leak into MM2");
                OpenGuide();
                Need(window.OwnedWindows.OfType<GatesGuideWindow>().Count() == 1, "MM2 opens its own guide");
                Console.WriteLine("PASS original DOSBox: Terra to MM2 without restarting Companion; correct guide, no stale Terra symbol.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Terra-to-MM2 reference and game-switch check failed.", error);
    }

    internal static void Live(int pid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var profile = Path.Combine(Path.GetTempPath(), "terra-bundle-" + Guid.NewGuid(), "preferences.json");
            var window = new MainWindow(profile);
            try
            {
                var canvas = (MapCanvas)window.FindName("Overview");
                var game = typeof(MainWindow).GetField("game", Hidden)!;
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var position = typeof(MainWindow).GetField("position", Hidden)!;
                var current = typeof(MainWindow).GetField("live", Hidden)!;
                bool At(int area, int block) => current.GetValue(window) is true &&
                    game.GetValue(window)?.ToString() == "Mm3" &&
                    session.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    position.GetValue(window) is DungeonPosition p && p.Level == area && p.Block == block &&
                    canvas.Map is { } map && map.Level == area && map.Tiles.Contains(block);
                var language = (ComboBox)window.FindName("UiLanguagePicker");
                var gameOptions = (Button)window.FindName("GameOptionsButton");
                var guideButton = (Button)window.FindName("BookOneGuideButton");
                TerraGuideWindow OpenGuide()
                {
                    if (window.OwnedWindows.OfType<TerraGuideWindow>().FirstOrDefault() is { } open) return open;
                    if (!guideButton.IsVisible) gameOptions.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Need(guideButton.IsVisible, "detected game's guide is reachable");
                    guideButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    return window.OwnedWindows.OfType<TerraGuideWindow>().Single();
                }
                window.Show();
                Wait(() => At(1, Mm3DosMap.FountainGateWest) &&
                    MapCanvas.TerraGateLegendStates(canvas.Map).Contains(DungeonEdge.DoorOpen), "expected open-gate fixture");
                Need(language.SelectedIndex == 1, "fresh profile starts in English");
                var guide = OpenGuide();
                Need(Equals(guideButton.Content, "Game guide"), "the actual live game menu exposes the guide");
                Need(guide.English && Tabs(guide, 1).Children.OfType<Expander>().Count() == 2, "English town hints");
                Console.WriteLine("PASS town A: open gate and English guide. READY: load Cyclops Cavern fixture (native slot 6).");
                Wait(() => At(11, 79), "expected Cyclops Cavern fixture, slot 6");
                guide = OpenGuide();
                Need(Tabs(guide, 1).Children.OfType<Expander>().Count() == 1 &&
                    !MapCanvas.TerraGateLegendStates(canvas.Map).Any(), "town hints and gate legend do not leak into cavern");
                var cave = canvas.Map!;
                Need(window.Mm3LibraryEntries().Any(e => e.Explored && !e.Archived && e.Level == 11),
                    "cavern available in current library");
                var snapshot = cave.Tiles.Order().ToArray();
                var renderQuality = Render(cave, 79);
                Need(snapshot.SequenceEqual(cave.Tiles.Order()), "pan, zoom and render cannot reveal cells");
                language.SelectedIndex = 0;
                Wait(() => !window.OwnedWindows.OfType<TerraGuideWindow>().Any(), "switching language closes stale guide");
                guide = OpenGuide();
                Need(!guide.English && Equals(guideButton.Content, "Spielhilfe"), "German version can reopen while DOS remains unchanged");
                Console.WriteLine($"PASS cave B: scoped guide, map library, {renderQuality}. READY: reload the separate town fixture (native slot 5).");
                Wait(() => At(1, 204), "expected town return, slot 5");
                guide = OpenGuide();
                Need(Tabs(guide, 1).Children.OfType<Expander>().Count() == 2, "German town hints return with the town");
                Need(window.Mm3LibraryEntries().All(e => e.Level != 11 || !e.Explored || e.Archived),
                    "cavern is no longer live after loading a different town slot");
                Console.WriteLine("PASS town B: native reload switched the live map, guide and archive without restarting Companion.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
            if (error != null) return;
            try
            {
                var restarted = new MainWindow(profile);
                try { Need(((ComboBox)restarted.FindName("UiLanguagePicker")).SelectedIndex == 0, "German persists after Companion restart"); }
                finally { restarted.Close(); }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Terra bundled live check failed.", error);
        Console.WriteLine("PASS language preference persists across Companion restart.");
    }

    internal static void LiveLateGuide(int pid, bool englishGame = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var profile = Path.Combine(Path.GetTempPath(), "terra-late-guide-" + Guid.NewGuid(), "preferences.json");
            var window = new MainWindow(profile);
            try
            {
                var canvas = (MapCanvas)window.FindName("Overview");
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var position = typeof(MainWindow).GetField("position", Hidden)!;
                var live = typeof(MainWindow).GetField("live", Hidden)!;
                bool At(int area, int block) => live.GetValue(window) is true &&
                    session.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    position.GetValue(window) is DungeonPosition p && p.Level == area && p.Block == block &&
                    canvas.Map is { } map && map.Level == area && map.Tiles.Contains(block);
                var menu = (Button)window.FindName("GameOptionsButton");
                var entry = (Button)window.FindName("BookOneGuideButton");
                void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.Show();
                Wait(() => englishGame ? At(21, 161) : At(40, 271), "actual English riddle or German control sector");
                TerraGuideWindow OpenGuide()
                {
                    if (window.OwnedWindows.OfType<TerraGuideWindow>().FirstOrDefault() is { } existing) return existing;
                    if (!entry.IsVisible) Press(menu);
                    Need(entry.IsVisible, "detected original Terra exposes its built-in guide");
                    Press(entry);
                    return window.OwnedWindows.OfType<TerraGuideWindow>().Single();
                }
                var guide = OpenGuide();
                var chapters = Tabs(guide, 2).Children.OfType<Expander>().ToArray();
                Need(chapters.Length == 7 && chapters.All(c => !c.IsExpanded), "main route remains closed by default");
                var hints = Tabs(guide, 1);
                if (englishGame)
                {
                    var riddle = hints.Children.OfType<Expander>().Single();
                    var r = (StackPanel)riddle.Content;
                    Need(!riddle.IsExpanded && r.Children.Count == 1, "riddle answer initially hidden");
                    riddle.IsExpanded = true;
                    Press(r.Children.OfType<Button>().Single());
                    Need(r.Children.OfType<TextBlock>().All(t => !t.Text.Contains("WEEDS")), "second level does not reveal the answer");
                    Press(r.Children.OfType<Button>().Last());
                    Need(r.Children.OfType<TextBlock>().Any(t => t.Text.Contains("WEEDS") && t.Text.Contains("Card 004")),
                        "final hint matches the verified English reward");
                    Console.WriteLine("PASS English live Cathedral hint. READY: load enTube in native slot 7.");
                    Wait(() => At(40, 271), "actual English Main Control Sector");
                    hints = Tabs(OpenGuide(), 1);
                }
                var finale = hints.Children.OfType<Expander>().Single();
                Need(finale.Header.ToString()!.Contains("pyramid"), "actual Main Control Sector scopes the hint");
                finale.IsExpanded = true;
                var f = (StackPanel)finale.Content;
                Press(f.Children.OfType<Button>().Single());
                Press(f.Children.OfType<Button>().Last());
                Need(f.Children.OfType<TextBlock>().Any(x => x.Text.Contains("all six Hologram Sequencing Cards")) &&
                    f.Children.OfType<Button>().Count() == 2, "native gate requirement shown at final reveal, no untested pin");
                Console.WriteLine(englishGame ? "PASS Control Sector live guide. READY: load enTrial in native slot 8." : "PASS Control Sector live guide. READY: load qaTrial in native slot 4.");
                Wait(() => At(23, TerraGuideWindow.WaterManeBlock + 32), "actual Maze from Hell statue approach");
                hints = Tabs(OpenGuide(), 1);
                var trial = hints.Children.OfType<Expander>().Single();
                Need(!trial.IsExpanded && trial.Header.ToString()!.Contains("Ultimate Adventurers"), "area swaps and re-hides spoilers");
                trial.IsExpanded = true;
                var t = (StackPanel)trial.Content;
                Press(t.Children.OfType<Button>().Single());
                Need(t.Children.OfType<Button>().Count() == 2, "stage two has no marker");
                Press(t.Children.OfType<Button>().Last());
                var pin = t.Children.OfType<Button>().Last();
                var fog = canvas.Map!.Tiles.Count;
                Press(pin);
                Need(canvas.BookOneHintSelection is null && canvas.Map.Tiles.Count == fog, "unexplored statue cannot be pinned or revealed");
                Console.WriteLine("PASS statue hidden by native fog. READY: step onto Water Mane's tile and accept.");
                Wait(() => At(23, TerraGuideWindow.WaterManeBlock), "actual explored Water Mane tile");
                Press(pin);
                Need(canvas.BookOneHintSelection?.Anchors.SequenceEqual([TerraGuideWindow.WaterManeBlock]) == true,
                    "confirmed explored statue pin");
                Console.WriteLine(englishGame ? "PASS explored statue highlighted. READY: load enTube in native slot 7." : "PASS explored statue highlighted. READY: load qaTube in native menu slot 2.");
                Wait(() => At(40, 271) && canvas.BookOneHintSelection is null, "area change clears the statue pin");
                Need(!Tabs(OpenGuide(), 1).Children.OfType<Expander>().Single().IsExpanded, "return route preserves spoiler protection");
                Console.WriteLine("PASS original DOSBox + Companion: control sector, maze hint stages, fog, confirmed statue pin, reload reset.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Terra live late-guide check failed.", error);
    }

    internal static void LiveLargeMap(int pid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var profile = Path.Combine(Path.GetTempPath(), "terra-large-map-" + Guid.NewGuid(), "preferences.json");
            var window = new MainWindow(profile);
            try
            {
                var canvas = (MapCanvas)window.FindName("Overview");
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var position = typeof(MainWindow).GetField("position", Hidden)!;
                var live = typeof(MainWindow).GetField("live", Hidden)!;
                bool Cave() => live.GetValue(window) is true &&
                    session.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    position.GetValue(window) is DungeonPosition { Level: 11, Block: 79 } &&
                    canvas.Map is { Level: 11 } map && map.Tiles.Contains(79);
                window.Show();
                Console.WriteLine("READY: load en32, native English slot 8.");
                Wait(Cave, "stock GOG DOSBox mapped the 32x32 Cyclops Cavern");
                Need(window.Mm3LibraryEntries().Any(e => e.Explored && !e.Archived && e.Level == 11),
                    "live Cyclops Cavern is available in the active library");
                var cave = canvas.Map!;
                var before = cave.Tiles.Order().ToArray();
                var result = Render(cave, 79);
                Need(before.SequenceEqual(cave.Tiles.Order()), "4K rendering does not reveal unexplored cells");
                var language = (ComboBox)window.FindName("UiLanguagePicker");
                Need(language.SelectedIndex == 1, "fresh profile starts in English");
                language.SelectedIndex = 0;
                Wait(Cave, "the native English game remains mapped under a German UI");
                Console.WriteLine($"PASS isolated English large map: {result}; German UI independent.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
            if (error != null) return;
            try
            {
                var next = new MainWindow(profile);
                try { Need(((ComboBox)next.FindName("UiLanguagePicker")).SelectedIndex == 0, "German persists"); }
                finally { next.Close(); }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Terra live large-map check failed.", error);
        Console.WriteLine("PASS companion restart retained the independent UI language.");
    }

    private static string Render(LevelMap source, int party)
    {
        var canvas = new MapCanvas { Map = source, Party = party };
        canvas.SetWallPattern(WallPattern.SandstoneRelief, true);
        canvas.SetFloorPattern(FloorPattern.SandstoneSlabs);
        var bounds = typeof(MapCanvas).GetMethod("Bounds", Hidden)!;
        foreach (double dpi in new[] { 1.0, 1.5 })
        {
            var size = new Size(3840 / dpi, 2160 / dpi);
            canvas.Measure(size); canvas.Arrange(new Rect(size)); canvas.UpdateLayout(); canvas.Fit();
            canvas.CenterTile(party);
            RenderTargetBitmap Paint()
            {
                canvas.InvalidateVisual();
                canvas.UpdateLayout();
                var target = new RenderTargetBitmap(3840, 2160, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
                target.Render(canvas);
                return target;
            }
            Paint();
            var first = (Rect)bounds.Invoke(canvas, [party])!;
            var zoom = typeof(MapCanvas).GetField("zoom", Hidden)!;
            var initialZoom = (double)zoom.GetValue(canvas)!;
            canvas.ZoomAt(new Point(size.Width / 2, size.Height / 2), -1);
            Need((double)zoom.GetValue(canvas)! < initialZoom, "wheel zoom changes the zoom level");
            Paint();
            var reduced = (Rect)bounds.Invoke(canvas, [party])!;
            Need(first.Width > 0 && reduced.Width > 0, "explored tiles have drawable bounds");
            var focus = typeof(MapCanvas).GetField("focus", Hidden)!;
            var oldFocus = focus.GetValue(canvas);
            canvas.PanFrom(new Point(party % 32 + .5, party / 32 + .5), new Vector(18, 12), reduced.Width);
            Need(!Equals(focus.GetValue(canvas), oldFocus), "pan moves the camera focus");
            canvas.CenterTile(party);
            var bitmap = Paint();
            var rectangle = (Rect)bounds.Invoke(canvas, [party])!;
            int x = (int)((rectangle.X + rectangle.Width / 2) * dpi);
            int y = (int)((rectangle.Y + rectangle.Height / 2) * dpi);
            var rgba = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), rgba, 4, 0);
            Need(rgba[3] != 0, "local 4K render retains the explored tile");
        }
        return "4K rendering in sandstone at 100% and 150% scaling";
    }

    private static StackPanel Tabs(TerraGuideWindow guide, int index) =>
        (StackPanel)((ScrollViewer)((TabItem)((TabControl)guide.Content).Items[index]).Content).Content;
    private static void Wait(Func<bool> ready, string fail)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        var clock = Stopwatch.StartNew();
        timer.Tick += (_, _) => { if (ready() || clock.Elapsed.TotalSeconds > 120) frame.Continue = false; };
        timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
        Need(ready(), fail);
    }
    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
