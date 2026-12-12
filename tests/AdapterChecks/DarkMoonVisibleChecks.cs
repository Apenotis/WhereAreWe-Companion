#nullable enable
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class DarkMoonVisibleChecks
{
    internal static void Run(LevelMap live, DungeonPosition party, string visitedFile, TextWriter log, Action done)
    {
        var visited = File.ReadAllText(visitedFile).Trim().Split(';').Select(int.Parse).ToHashSet();
        if (visited.Count < 50 || visited.Any(tile => tile is < 0 or >= 1024))
            throw new InvalidDataException("Expected 50+ verified same-area tiles.");
        visited.UnionWith(live.Tiles);
        var map = new LevelMap { Level = live.Level, Geometry = live.Geometry };
        map.Tiles.UnionWith(visited);
        var canvas = new MapCanvas
        {
            Map = map, Party = party.Block, Facing = party.Facing, ShowNotes = false, FollowParty = false,
            Theme = 0, ClipToBounds = true
        };
        var host = new Window
        {
            Title = "Darkmoon Visible 4K QA", Content = canvas, Background = Brushes.Black,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            Left = 0, Top = 0, WindowState = WindowState.Maximized
        };
        var clock = Stopwatch.StartNew();
        var gaps = new List<double>();
        var moves = new List<double>();
        var stats = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(32) };
        double last = 0, fit = 0;
        int tick = 0, phase = 0;
        var center = new Point(party.Block % 32 + .5, party.Block / 32 + .5);
        void OnRender(object? sender, EventArgs e)
        {
            if (tick is < 1 or > 100) return;
            double now = clock.Elapsed.TotalMilliseconds;
            if (last > 0) gaps.Add(now - last);
            last = now;
        }
        void Finish()
        {
            stats.Stop();
            CompositionTarget.Rendering -= OnRender;
            host.Close();
            done();
        }
        void Begin()
        {
            tick = 0; last = 0; moves.Clear(); gaps.Clear();
            if (phase == 1)
            {
                canvas.Theme = 6;
                canvas.SetWallPattern(WallPattern.SandstoneRelief);
                canvas.SetFloorPattern(FloorPattern.SandstoneSlabs);
            }
            canvas.UpdateLayout();
            fit = canvas.DisplayTileSize;
        }
        stats.Tick += (_, _) =>
        {
            ++tick;
            if (tick <= 100)
            {
                var watch = Stopwatch.StartNew();
                double wave = Math.Sin(tick * .1);
                var midpoint = new Point(canvas.ActualWidth * .5, canvas.ActualHeight * .5);
                if (tick is 1 or 25 or 49 or 73) canvas.ZoomAt(midpoint, 1);
                if (tick is 13 or 37 or 61 or 85) canvas.ZoomAt(midpoint, -1);
                canvas.PanFrom(center, new Vector(wave * 270, Math.Cos(tick * .1) * 90), canvas.DisplayTileSize);
                canvas.UpdateLayout();
                moves.Add(watch.Elapsed.TotalMilliseconds);
                return;
            }
            if (tick < 124) return; // Keep the final frame visible briefly.
            double P95(List<double> l) => l.Count == 0 ? double.NaN : l.Order().ElementAt((int)((l.Count - 1) * .95));
            bool pass = map.Tiles.SetEquals(visited) && canvas.Party == party.Block &&
                canvas.Facing == party.Facing && Math.Abs(canvas.DisplayTileSize-fit) < .02 && gaps.Count > 10;
            log.WriteLine($"VISIBLE {(phase == 0 ? "Classic" : "Sandstone")} pass={pass} moves={moves.Count} layout-p95={P95(moves):F1}ms WPF-frame-callbacks={gaps.Count + 1} gap-p95={P95(gaps):F1}ms gap-max={gaps.DefaultIfEmpty(double.NaN).Max():F1}ms final-fit={canvas.DisplayTileSize:F3}");
            if (!pass || ++phase == 2) { Finish(); return; }
            Begin();
        };
        host.Show();
        host.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var dpi = VisualTreeHelper.GetDpi(canvas);
            var pixelW = (int)Math.Round(canvas.ActualWidth * dpi.DpiScaleX);
            var pixelH = (int)Math.Round(canvas.ActualHeight * dpi.DpiScaleY);
            log.WriteLine($"VISIBLE area={party.Level} party={party.Block} visited={visited.Count} current-native={live.Tiles.Count} canvas={pixelW}x{pixelH} dpi={dpi.DpiScaleX:F2} hardware-tier={RenderCapability.Tier >> 16}");
            Begin();
            CompositionTarget.Rendering += OnRender;
            stats.Start();
        }));
    }
}