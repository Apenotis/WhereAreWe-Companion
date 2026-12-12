#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GatesDesktopShellChecks
{
    internal static void Watch(string log, int seconds)
    {
        var thread = new Thread(() =>
        {
            using var output = new StreamWriter(log) { AutoFlush = true };
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var prefs = Path.Combine(Path.GetDirectoryName(log)!, "GatesDesktop-" + Guid.NewGuid(), "preferences.json");
            var window = new MainWindow(prefs) { Title = "Companion – MM2 Desktop QA" };
            var canvas = (MapCanvas)window.FindName("Overview");
            var field = typeof(MainWindow).GetField("position", hidden)!;
            var game = typeof(MainWindow).GetField("game", hidden)!;
            var camera = typeof(MapCanvas).GetField("focus", hidden)!;
            var live = typeof(MainWindow).GetField("live", hidden)!;
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            var clock = Stopwatch.StartNew();
            string prior = "";
            timer.Tick += (_, _) =>
            {
                if (clock.Elapsed.TotalSeconds > seconds) { frame.Continue = false; return; }
                var pos = field.GetValue(window) as DungeonPosition;
                var line = $"live={live.GetValue(window)} game={game.GetValue(window)} area={pos?.Level} block={pos?.Block} " +
                    $"tiles={canvas.Map?.Tiles.Count} scale={canvas.DisplayTileSize:F1} center={camera.GetValue(canvas)} " +
                    $"size={window.ActualWidth:F0}x{window.ActualHeight:F0} dpi={VisualTreeHelper.GetDpi(window).DpiScaleX:P0}";
                if (prior != line) { output.WriteLine(line); prior = line; }
            };
            window.Closed += (_, _) => frame.Continue = false;
            window.Show();
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            if (window.IsVisible) window.Close();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }
}
