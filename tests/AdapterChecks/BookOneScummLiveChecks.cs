#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneScummLiveChecks
{
    internal static void LiveEmulatorSwitch()
    {
        var thread = new Thread(() =>
        {
            string prefs = Path.Combine(Path.GetTempPath(), "BookOneEmulatorSwitch-" + Guid.NewGuid(), "preferences.json");
            var main = new MainWindow(prefs);
            try
            {
                var canvas = (MapCanvas)main.FindName("Overview");
                var status = (TextBlock)main.FindName("Status");
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var session = typeof(MainWindow).GetField("session", flags)!;
                var frame = new DispatcherFrame();
                var timeout = Stopwatch.StartNew();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                bool sawDos = false, didSwitch = false;
                main.Show();
                timer.Tick += (_, _) =>
                {
                    if (!sawDos && session.GetValue(main) is DosBoxEobSession { BookOneProcessKey: not null } &&
                        canvas.Map?.Geometry != null && status.Text.Contains("DOSBox", StringComparison.Ordinal))
                    {
                        sawDos = true;
                        canvas.Map.Notes[canvas.Map.Tiles.First()] = "DOSBox-only note";
                        Console.WriteLine("READY: same Mapper is following MM1 in DOSBox.");
                    }
                    if (sawDos && session.GetValue(main) is BookOneScummVmSession &&
                        canvas.Map?.Geometry != null && status.Text.StartsWith("Live", StringComparison.Ordinal) &&
                        !canvas.Map.Notes.Values.Contains("DOSBox-only note") &&
                        status.Text.Contains("ScummVM", StringComparison.Ordinal))
                    {
                        didSwitch = true;
                        frame.Continue = false;
                    }
                    if (timeout.Elapsed.TotalSeconds > 45) frame.Continue = false;
                };
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (!didSwitch) throw new InvalidOperationException("The same Mapper did not switch from DOSBox to ScummVM.");
                Console.WriteLine("PASS MM1 WPF switched from DOSBox to ScummVM without a Mapper restart or leaked active notes.");
            }
            finally { main.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }

    internal static void RestartCycle(string scumm, string gameCopy, string a, string b)
    {
        var thread = new Thread(() =>
        {
            string scratch = Path.Combine(Path.GetTempPath(), "BookOneScummCycle-" + Guid.NewGuid());
            Directory.CreateDirectory(scratch);
            string config = Path.Combine(scratch, "scummvm.ini");
            string prefs = Path.Combine(scratch, "preferences.json");
            File.Copy(a, Path.Combine(scratch, "mm1qacycle.092"));
            File.Copy(b, Path.Combine(scratch, "mm1qacycle.093"));
            File.WriteAllText(config, $"""
                [scummvm]
                fullscreen=false
                autosave_period=0
                updates_check=0
                last_window_width=800
                last_window_height=600
                [mm1qacycle]
                engineid=mm
                gameid=mm1
                language=en
                platform=dos
                path={gameCopy}
                savepath={scratch}
                autosave_period=0
                """);
            MainWindow? main = null;
            Process? testProcess = null;
            try
            {
                var keyA = BookOneScummCheckpoint.Read(a)?.Key ?? throw new InvalidDataException("A is not native.");
                var keyB = BookOneScummCheckpoint.Read(b)?.Key ?? throw new InvalidDataException("B is not native.");
                if (keyA == keyB) throw new InvalidDataException("The native A/B samples must differ.");
                main = new MainWindow(prefs);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var settings = type.GetField("settings", flags)!.GetValue(main);
                var notes = (Dictionary<string, MainWindow.Exploration>)settings!.GetType().GetProperty("EobSaveNotes")!.GetValue(settings)!;
                notes[keyA] = new() { Notes = new() { ["1:392"] = "note for exact A" } };
                notes[keyB] = new() { Notes = new() { ["1:392"] = "note for exact B" } };
                var canvas = (MapCanvas)main.FindName("Overview");
                var status = (TextBlock)main.FindName("Status");
                var position = type.GetField("position", flags)!;
                var session = type.GetField("session", flags)!;
                main.Show();
                void WaitFor(Func<bool> ready, string fail)
                {
                    var frame = new DispatcherFrame();
                    var timeout = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (ready() || timeout.Elapsed.TotalSeconds > 14) frame.Continue = false; };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    if (!ready()) throw new InvalidOperationException(fail + ": " + status.Text);
                }
                foreach (var (slot, block, count, note) in new[] {
                    (92, 392, 1, "note for exact A"), (93, 360, 2, "note for exact B"), (92, 392, 1, "note for exact A") })
                {
                    var start = new ProcessStartInfo(scumm) { WorkingDirectory = Path.GetDirectoryName(scumm)!, UseShellExecute = false };
                    foreach (string arg in new[] { "-c", config, "--save-slot=" + slot, "mm1qacycle" }) start.ArgumentList.Add(arg);
                    testProcess = Process.Start(start) ?? throw new InvalidOperationException("ScummVM failed to start.");
                    WaitFor(() => session.GetValue(main) is BookOneScummVmSession live &&
                        live.ProcessKey.StartsWith($"scumm-mm1:{testProcess.Id}:", StringComparison.Ordinal) &&
                        position.GetValue(main) is DungeonPosition at && at.Level == 1 && at.Block == block &&
                        canvas.Map?.Tiles.Count == count && canvas.Map.Notes.GetValueOrDefault(392) == note,
                        $"Expected slot {slot} to restore exactly {count} tiles and its own notes");
                    if (!main.EobLibraryEntries().Any(e => !e.Archived && e.Level == 1))
                        throw new InvalidOperationException("ScummVM live map missing from library.");
                    Console.WriteLine($"PASS MM1 WPF ScummVM start in native slot {slot}: {count} visited; isolated exact note.");
                    testProcess.Kill();
                    testProcess.WaitForExit(3000);
                    testProcess.Dispose();
                    testProcess = null;
                    WaitFor(() => !status.Text.StartsWith("Live", StringComparison.Ordinal), "Mapper retained a dead session as live");
                }
            }
            finally
            {
                if (testProcess != null)
                {
                    if (!testProcess.HasExited) testProcess.Kill();
                    testProcess.Dispose();
                }
                main?.Close();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }

    internal static void Live(int pid, int level, int block, int expectedTiles, bool portal = false)
    {
        using var process = Process.GetProcessById(pid);
        using var exact = BookOneScummVmSession.TryConnect(process) ??
            throw new InvalidOperationException("The selected ScummVM MM1 process did not produce an aligned live frame.");
        if (!exact.TryReadMap(out var direct, out var g) || direct.Level != level ||
            direct.Block != block || exact.VisitedAreas.GetValueOrDefault(level)?.Length != expectedTiles ||
            !g.WasVisited(block))
            throw new InvalidOperationException($"Unexpected native sample: {direct?.Level}/{direct?.Block}.");
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                string prefs = Path.Combine(Path.GetTempPath(), "BookOneScummLive-" + Guid.NewGuid(), "preferences.json");
                main = new MainWindow(prefs);
                main.Show();
                var canvas = (MapCanvas)main.FindName("Overview");
                var status = (TextBlock)main.FindName("Status");
                var frame = new DispatcherFrame();
                var timeout = Stopwatch.StartNew();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var field = typeof(MainWindow).GetField("session", flags)!;
                var position = typeof(MainWindow).GetField("position", flags)!;
                BookOneScummVmSession? portalSession = null;
                bool portalArrived = false;
                string arrival = "";
                timer.Tick += (_, _) =>
                {
                    if (portal)
                    {
                        if (timeout.Elapsed.TotalSeconds > 180) { frame.Continue = false; return; }
                        if (field.GetValue(main) is not BookOneScummVmSession live || live.ProcessKey != exact.ProcessKey ||
                            position.GetValue(main) is not DungeonPosition at || canvas.Map is not { Geometry: { } gm } currentMap)
                            return;
                        if (portalSession == null && at.Level == 6 && at.Block == 495 &&
                            gm.TileFeatureAt(new System.Drawing.Point(15, 15), 6) == DungeonTileFeature.Teleporter &&
                            currentMap.Tiles.Contains(495))
                        {
                            portalSession = live;
                            Console.WriteLine("READY MM1: the explored cave portal is marked. Trigger the native portal.");
                        }
                        if (portalSession != null && !ReferenceEquals(portalSession, live))
                            throw new InvalidOperationException("The Mapper discarded the live session during the portal.");
                        if (portalSession == null || at.Level != 7 || at.Block != 232 ||
                            !main.EobLibraryEntries().Any(e => !e.Archived && e.Level == at.Level)) return;
                        portalArrived = true;
                        arrival = $"{at.Level}/{at.Block}";
                        frame.Continue = false;
                        return;
                    }
                    if (canvas.Map?.Geometry != null || timeout.Elapsed.TotalSeconds > 12)
                        frame.Continue = false;
                };
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (portal)
                {
                    if (!portalArrived) throw new InvalidOperationException("The native cave portal did not produce the expected Mapper transition.");
                    Console.WriteLine($"PASS MM1 WPF: original native cave portal 6/495 -> {arrival} in the same game and Mapper session.");
                    return;
                }
                if (field.GetValue(main) is not BookOneScummVmSession connected || connected.ProcessKey != exact.ProcessKey ||
                    position.GetValue(main) is not DungeonPosition current || current.Level != level ||
                    current.Block != block || canvas.Map?.Tiles.Count != expectedTiles ||
                    !status.Text.Contains("ScummVM", StringComparison.Ordinal))
                    throw new InvalidOperationException($"WPF did not follow native ScummVM map {level}/{block}: {status.Text}");
                if (!main.EobLibraryEntries().Any(e => !e.Archived && e.Level == level))
                    throw new InvalidOperationException("Live map is missing from its library.");
                Console.WriteLine($"PASS MM1 WPF ScummVM live process {pid}: {direct.Level}/{direct.Block}, {direct.Facing}, {expectedTiles} visited; real geometry and live library entry.");
            }
            catch (Exception ex) { error = ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }
}
