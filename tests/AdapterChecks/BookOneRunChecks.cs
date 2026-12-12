#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneRunChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                string prefs = Path.Combine(Path.GetTempPath(), "BookOneRun-" + Guid.NewGuid(), "preferences.json");
                main = new MainWindow(prefs);
                var language = (ComboBox)main.FindName("UiLanguagePicker");
                Need(language.SelectedIndex == 1, "A fresh profile starts in English.");
                language.SelectedIndex = 0;
                var type = typeof(MainWindow);
                var game = type.GetField("game", flags)!;
                void Call(string method, params object?[] args) => type.GetMethod(method, flags)!.Invoke(main, args);
                Call("SwitchGame", Enum.Parse(game.FieldType, "BookOne"));
                var canvas = (MapCanvas)main.FindName("Overview");
                var back = (Button)main.FindName("CurrentMapButton");
                var testGeometry = new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize], new byte[DungeonGeometry.WallFlagCount],
                    distinguishOpenDoors: true);
                void Apply(int level, int tile)
                {
                    Need(DungeonPosition.TryDecode(level, tile, 0, out var p, BookOneDosMap.MapLimit), "Synthetic position.");
                    main.ApplyClassicLiveSample(p, testGeometry);
                }
                Call("BeginBookOneRun", "101:123");
                Apply(1, 392);
                Apply(1, 360);
                Apply(24, 170);
                var draft = (MainWindow.Exploration)type.GetProperty("BookOneDraft", flags)!.GetValue(main)!;
                draft.Notes["24:170"] = "run-one-note";
                canvas.Map!.Notes[170] = "run-one-note";
                Need(main.EobLibraryEntries().Where(e => !e.Archived).Select(e => e.Level).SequenceEqual(new[] { 1, 24 }),
                    "Both current areas belong to the same run.");
                Call("BeginBookOneRun", "101:123");
                Need(canvas.Map.Tiles.Contains(170) && ReferenceEquals(draft, type.GetProperty("BookOneDraft", flags)!.GetValue(main)),
                    "Reconnecting to the same emulator does not erase the current run or note.");
                main.Close();
                main = new MainWindow(prefs);
                canvas = (MapCanvas)main.FindName("Overview");
                back = (Button)main.FindName("CurrentMapButton");
                Need(canvas.Map == null, "Reopening the Mapper alone does not display a live game.");
                Call("SwitchGame", Enum.Parse(game.FieldType, "BookOne"));
                Call("BeginBookOneRun", "101:123");
                Apply(24, 170);
                Need(canvas.Map!.Notes.GetValueOrDefault(170) == "run-one-note"
                    && main.EobLibraryEntries().Where(e => !e.Archived).Select(e => e.Level).SequenceEqual(new[] { 1, 24 }),
                    "The same running DOSBox can resume exploration and notes after restarting only the Mapper.");
                Call("SwitchGame", Enum.Parse(game.FieldType, "Beholder"));
                Need(main.EobLibraryEntries().All(e => e.Level != 24),
                    "Another game must not see the active Book One maps.");
                Call("SwitchGame", Enum.Parse(game.FieldType, "BookOne"));
                Call("BeginBookOneRun", "101:123");
                Apply(24, 170);
                Need(canvas.Map!.Notes.GetValueOrDefault(170) == "run-one-note",
                    "Switching away and back to the same process does not replace the draft with an archive.");
                Call("BeginBookOneRun", "101:456");
                Apply(1, 392);
                Need(canvas.Map!.Level == 1 && canvas.Map.Tiles.SetEquals(new[] { 392 }), "New process starts with observed tiles only.");
                var entries = main.EobLibraryEntries();
                Need(entries.Where(e => !e.Archived).Select(e => e.Level).SequenceEqual(new[] { 1 }) &&
                    entries.Any(e => e.Level == 24 && e.Archived), "Earlier areas are explicit archive entries only.");
                var library = new MapLibraryWindow("Book One", entries, false);
                var box = ((DockPanel)library.Content).Children.OfType<ListBox>().Single();
                Need(box.Items.Count == 1, "Past runs are hidden by default.");
                var toggle = ((DockPanel)library.Content).Children.OfType<StackPanel>().Single().Children.OfType<CheckBox>().Single();
                toggle.IsChecked = true;
                Need(box.Items.OfType<MapLibraryWindow.Entry>().Any(e => e.Level == 24 && e.Archived),
                    "Archive can be shown deliberately.");
                library.Close();

                // Use the same preview/return commands as the library uses.
                var archive = (MainWindow.Exploration)type.GetProperty("CurrentExploration", flags)!.GetValue(main)!;
                var preview = (LevelMap)type.GetMethod("RestoreMap", BindingFlags.Static | BindingFlags.NonPublic)!
                    .Invoke(null, [archive, 24, archive.Maps[24]])!;
                Call("ShowLibraryPreview", preview);
                Need(canvas.Map == preview && back.Visibility == Visibility.Visible &&
                    canvas.Map.Notes.GetValueOrDefault(170) == "run-one-note", "Archive contains prior notes and can be opened.");
                back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(canvas.Map!.Level == 1 && canvas.Map.Tiles.SetEquals(new[] { 392 }),
                    "Return does not import historical tiles or labels into the live map.");
                Apply(24, 170);
                Need(!canvas.Map!.Notes.ContainsKey(170), "A historic note must not appear on the same square in another run.");
                Call("BeginBookOneRun", (object?)null);
                Apply(1, 392);
                Need(canvas.Map!.Level == 1 && canvas.Map.Tiles.SetEquals(new[] {392}),
                    "An unverified process identity must never attach a previous draft.");
                main.Close();
                main = new MainWindow(prefs);
                Need(((ComboBox)main.FindName("UiLanguagePicker")).SelectedIndex == 0,
                    "German Mapper language persists after closing and reopening.");
                Need(((MapCanvas)main.FindName("Overview")).Map == null, "Offline restart does not display old data as live.");
            }
            catch (Exception ex) { error = ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Book One archive verification failed.", error);
        Console.WriteLine("PASS WPF Book One same-process reconnect across Mapper restart, recycled PID and unknown identity isolation, fog, notes, archive and EN/DE.");
    }
    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void LiveReopen()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                string path = Path.Combine(Path.GetTempPath(), "BookOneLiveReopen-" + Guid.NewGuid(), "preferences.json");
                var type = typeof(MainWindow);
                var session = type.GetField("session", flags)!;
                var position = type.GetField("position", flags)!;
                var draft = type.GetProperty("BookOneDraft", flags)!;
                var canvasOf = (MainWindow window) => (MapCanvas)window.FindName("Overview");
                (DosBoxEobSession Session, DungeonPosition Position) WaitForGame()
                {
                    var frame = new System.Windows.Threading.DispatcherFrame();
                    var timeout = DateTime.UtcNow.AddSeconds(15);
                    var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                    timer.Tick += (_, _) =>
                    {
                        if ((session.GetValue(main) is DosBoxEobSession { BookOneProcessKey: not null } &&
                            position.GetValue(main) is DungeonPosition && canvasOf(main!).Map != null) || DateTime.UtcNow >= timeout)
                            frame.Continue = false;
                    };
                    timer.Start();
                    System.Windows.Threading.Dispatcher.PushFrame(frame);
                    timer.Stop();
                    Need(session.GetValue(main) is DosBoxEobSession { BookOneProcessKey: not null } &&
                        position.GetValue(main) is DungeonPosition, "Original Book One DOS session was not recognized.");
                    return ((DosBoxEobSession)session.GetValue(main)!, (DungeonPosition)position.GetValue(main)!);
                }

                main = new MainWindow(path);
                main.Show();
                var before = WaitForGame();
                var map = canvasOf(main).Map!;
                int tile = before.Position.Block;
                int level = before.Position.Level;
                map.Notes[tile] = "isolated Mapper restart";
                ((MainWindow.Exploration)draft.GetValue(main)!).Notes[$"{level}:{tile}"] = map.Notes[tile];
                var knownTiles = map.Tiles.ToHashSet();
                main.Close();
                main = new MainWindow(path);
                Need(canvasOf(main).Map == null, "Reopening alone must not show a live map.");
                main.Show();
                var after = WaitForGame();
                Need(before.Session.BookOneProcessKey == after.Session.BookOneProcessKey && after.Position.Level == level
                    && after.Position.Block == tile && canvasOf(main).Map is { } resumed && resumed.Tiles.SetEquals(knownTiles)
                    && resumed.Notes.GetValueOrDefault(tile) == "isolated Mapper restart",
                    "Real, unchanged DOSBox process must resume its own Mapper map and note.");
                Console.WriteLine($"LIVE Book One: same DOSBox, level={level}, tile={tile}, mapper restarted, note and observations restored.");
            }
            catch (Exception ex) { error = ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Book One real reconnect after Mapper restart failed.", error);
    }
}
