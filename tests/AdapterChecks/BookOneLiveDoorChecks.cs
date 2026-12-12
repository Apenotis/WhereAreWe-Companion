#nullable enable
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneLiveDoorChecks
{
    internal static void Live()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            string prefs = Path.Combine(Path.GetTempPath(), "BookOneLiveDoor-" + Guid.NewGuid(), "preferences.json");
            var main = new MainWindow(prefs);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var settings = type.GetField("settings", flags)!.GetValue(main);
                settings!.GetType().GetProperty("ExperimentalFixtureEffects")!.SetValue(settings, true);
                var canvas = (MapCanvas)main.FindName("Overview");
                var pulses = (IDictionary)typeof(MapCanvas).GetField("fixturePulses", flags)!.GetValue(canvas)!;
                var frame = new DispatcherFrame();
                var watch = Stopwatch.StartNew();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(35) };
                bool closed = false, openWithSinglePulse = false;
                string lastState = "";
                main.Show();
                timer.Tick += (_, _) =>
                {
                    if (canvas.Map is { Level: 1, Geometry: not null } map)
                    {
                        var first = map.Edge(201, 1);
                        var second = map.Edge(202, 3);
                        lastState = $"{first}/{second} ({pulses.Count} active fixture pulses)";
                        if (!closed && first == DungeonEdge.Door && second == DungeonEdge.Door)
                        {
                            closed = true;
                            Console.WriteLine("READY LIVE MM1: Sorpigal test door closed on both faces.");
                        }
                        if (closed && first == DungeonEdge.DoorOpen && second == DungeonEdge.DoorOpen &&
                            pulses.Count == 1 && pulses.Contains(201 * 4 + 1))
                        {
                            openWithSinglePulse = true;
                            frame.Continue = false;
                        }
                    }
                    if (watch.Elapsed.TotalSeconds > 60) frame.Continue = false;
                };
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (!openWithSinglePulse) throw new InvalidOperationException("No single paired-door pulse was observed; final state: " + lastState);
                Console.WriteLine("PASS MM1 live original GOG door: closed -> opened, one shared WPF animation.");
            }
            catch (Exception ex) { error = ex; }
            finally { main.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }
}
