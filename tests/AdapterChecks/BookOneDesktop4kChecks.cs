#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static partial class BookOneRenderChecks
{
    [StructLayout(LayoutKind.Sequential)]
    private struct PhysicalRect { public int Left, Top, Right, Bottom; }
    private delegate bool MonitorCallback(nint monitor, nint dc, ref PhysicalRect bounds, nint state);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorCallback callback, nint state);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint window, out PhysicalRect bounds);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint window, ref PhysicalPoint point);
    [StructLayout(LayoutKind.Sequential)]
    private struct PhysicalPoint { public int X, Y; }

    internal static void RunDesktop(string folder, string? gatesOpenPath = null)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { VerifyComposedDesktop(folder, gatesOpenPath); }
            catch (Exception ex) { error = ex; }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Desktop map composition check failed.", error);
    }

    private static void VerifyComposedDesktop(string folder, string? gatesOpenPath)
    {
        Need(Environment.Is64BitProcess, "The Mapper test must run as x64.");
        PhysicalRect? destination = null;
        MonitorCallback choose = (nint monitor, nint dc, ref PhysicalRect bounds, nint state) =>
        {
            if (bounds.Right - bounds.Left == 3840 && bounds.Bottom - bounds.Top == 2160)
                destination ??= bounds;
            return true;
        };
        Need(EnumDisplayMonitors(0, 0, choose, 0) && destination.HasValue,
            "An active 3840×2160 desktop display is required, not just a rendering target.");
        var box = destination!.Value;

        int west = gatesOpenPath == null ? 201 : 394;
        int east = gatesOpenPath == null ? 202 : 362;
        int side = gatesOpenPath == null ? 1 : 0;
        int opposite = side ^ 2;
        DungeonGeometry closed, open;
        if (gatesOpenPath != null)
        {
            Need(GatesDosMap.TryDecode(File.ReadAllBytes(folder), out var before, out closed) &&
                before.Level == 1 && before.Block == west, "Need the native closed Middlegate door.");
            Need(GatesDosMap.TryDecode(File.ReadAllBytes(gatesOpenPath), out var after, out open) &&
                after.Level == 1 && after.Block == east &&
                open.EdgeAt(new System.Drawing.Point(10,11), DungeonFacing.South) == DungeonEdge.Door,
                "Need the original one-sided door opening with the reverse still locked.");
        }
        else
        {
            byte[] source = new byte[BookOneDosMap.SnapshotSize];
            const int lead = BookOneDosMap.Lead;
            BookOneDosMap.Signature.CopyTo(source, lead);
            source[lead + 39] = 6;
            source[lead + 159] = source[lead + 160] = 9;
            source[lead + 164] = 0x30;
            File.ReadAllBytes(Path.Combine(folder, "MAZEDATA.DTA")).AsSpan(0, 512).CopyTo(source.AsSpan(lead + 353));
            var signs = BookOnePublicSigns.Read(Path.Combine(folder, "MM.EXE"));
            Need(BookOneDosMap.TryDecode(source, out _, out closed, signs), "Original Sorpigal geometry.");
            source[lead + 609 + 9 * 16 + 9] &= 0xef;
            source[lead + 609 + 9 * 16 + 10] &= 0xfe;
            Need(BookOneDosMap.TryDecode(source, out _, out open, signs), "Open door sample.");
        }

        var level = new LevelMap { Level = 1, Geometry = closed };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                level.Tiles.Add(y * 32 + x);
        var canvas = new MapCanvas
        {
            Map = level, Party = west, Facing = (DungeonFacing)side, ShowNotes = false
        };
        var window = new Window
        {
            Title = "Mapper – isolierte 4K-Renderprüfung",
            WindowStyle = WindowStyle.None, ShowActivated = false,
            ShowInTaskbar = false, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            SizeToContent = SizeToContent.Manual, Width = 200, Height = 150,
            Content = canvas, Background = Brushes.Black
        };
        var presets = new[]
        {
            (0, WallPattern.Line, FloorPattern.Grid),
            (6, WallPattern.SandstoneRelief, FloorPattern.SandstoneSlabs),
            (7, WallPattern.SilverRelief, FloorPattern.SilverEngravedSlabs),
            (8, WallPattern.QuillStoneRelief, FloorPattern.QuillStoneSlabs),
            (9, WallPattern.EmbossedPaper, FloorPattern.EmbossedPaperGrid),
            (11, WallPattern.ChiseledLimestone, FloorPattern.FossilLimestone),
            (12, WallPattern.Obsidian, FloorPattern.DarkSlate)
        };
        var cameraFocus = typeof(MapCanvas).GetField("focus", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var tileBounds = typeof(MapCanvas).GetMethod("Bounds", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Rect DoorBounds() => (Rect)tileBounds.Invoke(canvas, [west])!;
        var pulseField = typeof(MapCanvas).GetField("fixturePulses", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var pulses = (System.Collections.IDictionary)pulseField.GetValue(canvas)!;
        const int stepsPerPreset = 42;
        int pulseKey = Math.Min(west * 4 + side, east * 4 + opposite);
        var measured = new List<double>();
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
        var watch = Stopwatch.StartNew();
        Exception? failure = null;
        int step = 0, rendered = 0, zooms = 0, pans = 0, doors = 0;
        bool pendingFrame = false;
        double requestedAt = 0;
        double fitSize = 0;
        Rect beforePan = Rect.Empty;
        EventHandler composition = (_, _) =>
        {
            if (!pendingFrame) return;
            measured.Add(watch.Elapsed.TotalMilliseconds - requestedAt);
            pendingFrame = false;
            rendered++;
        };
        timer.Tick += (_, _) =>
        {
            try
            {
                Need(watch.Elapsed < TimeSpan.FromSeconds(80), "Timed out waiting for desktop composition.");
                if (pendingFrame) return;
                if (step == presets.Length * stepsPerPreset) { frame.Continue = false; return; }
                requestedAt = watch.Elapsed.TotalMilliseconds;
                int phase = step % stepsPerPreset;
                var (theme, walls, floor) = presets[step / stepsPerPreset];
                var center = new Point(canvas.ActualWidth / 2, canvas.ActualHeight / 2);
                if (phase == 0)
                {
                    canvas.Theme = theme;
                    canvas.SetWallPattern(walls, true);
                    canvas.SetFloorPattern(floor);
                    canvas.SetFixtureEffects(true, true);
                    level.Geometry = closed;
                    canvas.Fit();
                }
                else if (phase % 8 == 1)
                {
                    fitSize = canvas.DisplayTileSize;
                    Need(fitSize > 0, "4K fit must render the map.");
                    canvas.ZoomAt(center, 1);
                }
                else if (phase % 8 == 2)
                {
                    Need(canvas.DisplayTileSize >= fitSize * 1.15, "Zoom changes the real WPF layout.");
                    zooms++;
                    beforePan = DoorBounds();
                    canvas.PanFrom(new Point(8.5, 6.5), new Vector(48, 36), canvas.DisplayTileSize);
                }
                else if (phase % 8 == 3)
                {
                    Need(cameraFocus.GetValue(canvas) is Point { X: < 8.5, Y: < 6.5 } &&
                        (DoorBounds().Location - beforePan.Location).Length > 1, "Pan changed the composed tile coordinates.");
                    pans++;
                    level.Geometry = open;
                }
                else if (phase % 8 == 4)
                {
                    Need(level.Edge(east, opposite) == DungeonEdge.DoorOpen && pulses.Count == 1 && pulses.Contains(pulseKey),
                        "A matching doorway has one opening animation.");
                    doors++;
                    canvas.SetFixtureEffects(false, true);
                    level.Geometry = closed;
                }
                else if (phase % 8 == 5)
                {
                    Need(pulses.Count == 0 && level.Edge(west, side) == DungeonEdge.Door,
                        "Disabling effects keeps the closed door without an animation.");
                    level.Geometry = open;
                }
                else if (phase % 8 == 6)
                {
                    Need(pulses.Count == 0 && level.Edge(west, side) == DungeonEdge.DoorOpen,
                        "Disabling effects keeps the open door without an animation.");
                    level.Geometry = closed;
                    canvas.Fit();
                }
                else if (phase % 8 == 7) canvas.SetFixtureEffects(true, true);
                pendingFrame = true;
                canvas.InvalidateVisual();
                step++;
            }
            catch (Exception ex) { failure = ex; frame.Continue = false; }
        };
        try
        {
            var handle = new WindowInteropHelper(window).EnsureHandle();
            // Position only our own QA window. Keep it behind other applications
            // and never focus or cover the user's foreground window.
            const uint noActivateOrOwnerOrder = 0x0010 | 0x0200;
            Need(SetWindowPos(handle, 1, box.Left, box.Top, 3840, 2160, noActivateOrOwnerOrder), "4K window placement.");
            window.Show();
            Need(SetWindowPos(handle, 1, box.Left, box.Top, 3840, 2160, noActivateOrOwnerOrder), "4K visible placement.");
            Need(GetClientRect(handle, out var actual) && actual.Right == 3840 && actual.Bottom == 2160,
                "The presented native window must have a 3840×2160 client area.");
            var clientOrigin = new PhysicalPoint();
            Need(ClientToScreen(handle, ref clientOrigin) && clientOrigin.X == box.Left && clientOrigin.Y == box.Top &&
                PresentationSource.FromVisual(canvas) is HwndSource, "The WPF client must occupy the selected physical display.");
            var dpi = VisualTreeHelper.GetDpi(canvas);
            CompositionTarget.Rendering += composition;
            timer.Start();
            Dispatcher.PushFrame(frame);
            if (failure != null) throw failure;
            Need(rendered == step && zooms >= 30 && pans >= 30 && doors >= 30, "The full composition/interaction sequence ran.");
            var timings = measured.Order().ToArray();
            double p95 = timings[(int)Math.Ceiling(timings.Length * .95) - 1];
            Need(p95 <= 100 && timings[^1] <= 750, $"Desktop UI update latency too high: p95={p95:F1} ms, max={timings[^1]:F1} ms.");
            Console.WriteLine($"PASS {(gatesOpenPath == null ? "MM1" : "MM2")} x64 physical 4K desktop window ({dpi.DpiScaleX:P0}, WPF tier {RenderCapability.Tier >> 16}): "
                + $"{watch.Elapsed.TotalSeconds:F1}s, {rendered} composition updates in {presets.Length} presets, "
                + $"{zooms} zooms, {pans} pans, {doors} door animations; update latency p95 {p95:F1} ms, max {timings[^1]:F1} ms.");
            Console.WriteLine("Measured Mapper canvas on actual desktop; internal camera commands, not physical input, measured scanout, or a full-application FPS benchmark.");
        }
        finally
        {
            timer.Stop();
            CompositionTarget.Rendering -= composition;
            window.Close();
        }
    }
}
