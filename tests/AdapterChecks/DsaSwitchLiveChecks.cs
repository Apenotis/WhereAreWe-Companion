#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class DsaSwitchLiveChecks
{
    internal static void Watch(string logPath, int seconds, string preferences)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            using var log = new StreamWriter(logPath) { AutoFlush = true };
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var window = new MainWindow(preferences);
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var blade = typeof(MainWindow).GetField("schickLast", Hidden)!;
                var star = typeof(MainWindow).GetField("starLast", Hidden)!;
                var status = (TextBlock)window.FindName("Status");
                var frame = new DispatcherFrame();
                var until = DateTime.UtcNow.AddSeconds(seconds);
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
                string previous = "";
                bool seenBlade = false, clearedBlade = false, passed = false;
                timer.Tick += (_, _) =>
                {
                    if (DateTime.UtcNow >= until) { frame.Continue = false; return; }
                    bool bladeLive = blade.GetValue(window) != null;
                    bool starLive = star.GetValue(window) != null;
                    if (bladeLive) seenBlade = true;
                    if (seenBlade && !bladeLive) clearedBlade = true;
                    string current = $"{bladeLive},{starLive},{status.Text}";
                    if (current != previous) { log.WriteLine(current); previous = current; }
                    if (clearedBlade && starLive && !bladeLive)
                    {
                        passed = true;
                        log.WriteLine("PASS live Blade -> detached -> Star in one Mapper window");
                        frame.Continue = false;
                    }
                };
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                window.Close();
                if (!passed) throw new InvalidOperationException("The native game switch was not observed.");
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("DSA live switch test failed", error);
    }
    internal static void WatchLore(string logPath, int seconds, string preferences)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                using var log = new StreamWriter(logPath) { AutoFlush = true };
                var window = new MainWindow(preferences);
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var frameField = typeof(MainWindow).GetField("loreLast", Hidden)!;
                var mapsField = typeof(MainWindow).GetField("imported", Hidden)!;
                var frame = new DispatcherFrame();
                var until = DateTime.UtcNow.AddSeconds(seconds);
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
                string previous = "";
                timer.Tick += (_, _) =>
                {
                    if (DateTime.UtcNow >= until) { frame.Continue = false; return; }
                    var current = "offline";
                    if (frameField.GetValue(window) is LandsOfLoreLiveFrame sample &&
                        mapsField.GetValue(window) is Dictionary<int, LevelMap> maps &&
                        maps.TryGetValue(sample.Area, out var map))
                        current = $"{sample.Area},{sample.Party},{sample.PlaySeconds?.ToString() ?? "-"},areas={string.Join("|", maps.Keys.Order())},tiles={string.Join("|", map.Tiles.Order())}";
                    if (current != previous) { log.WriteLine(current); previous = current; }
                };
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                window.Close();
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Lore live rewind observation failed", error);
    }
}
