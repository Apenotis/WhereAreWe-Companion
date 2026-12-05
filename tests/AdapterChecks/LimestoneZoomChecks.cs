#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class LimestoneZoomChecks
{
    internal static void Run(string saves, bool requirePreview)
    {
        var map = Directory.GetFiles(saves, "save_*").SelectMany(path => UnderkeepSave.Load(path).Maps.Values)
            .Where(m => m.Underkeep && m.Tiles.Count > 10).OrderByDescending(m => m.Tiles.Count).First();
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreach (var size in new[] { new Size(1400, 900), new Size(3840, 2160) })
                foreach (bool limestone in new[] { false, true })
                    Profile(map, size, limestone, requirePreview);
            }
            catch (Exception e) { error = e; }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Underkeep preset zoom comparison failed", error);
    }

    private static void Profile(LevelMap map, Size size, bool limestone, bool requirePreview)
    {
        var samples = new List<(string Phase, double Milliseconds)>();
        var canvas = new MapCanvas
        {
            Map = map, Party = map.PreviewParty, Theme = limestone ? 5 : 1,
            DisableSoftwareBake = true, RenderTiming = (phase, ms) => samples.Add((phase, ms))
        };
        canvas.SetFloorPattern(limestone ? FloorPattern.Limestone : FloorPattern.Grid);
        canvas.SetDungeonFog(true);
        var field = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        DrawingVisual Layer(string name) => (DrawingVisual)typeof(MapCanvas).GetField(name, field)!.GetValue(canvas)!;
        var fog = Layer("fogVisual");
        var stoneFloor = Layer("worldFloor");
        var stoneInk = Layer("worldInk");
        DrawingVisual? light = requirePreview ? Layer("worldZoomPreview") : null;
        int width = (int)size.Width, height = (int)size.Height;
        byte[] Render(bool snapshot = false)
        {
            canvas.Measure(size);
            canvas.Arrange(new Rect(size));
            canvas.UpdateLayout();
            var raster = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            raster.Render(canvas);
            if (!snapshot) return [];
            var pixels = new byte[width * height * 4];
            raster.CopyPixels(pixels, width * 4, 0);
            return SHA256.HashData(pixels);
        }
        byte[] fit = Render(true);
        samples.Clear();
        var cursor = new Point(width * .53, height * .48);
        foreach (int dir in new[] { 1, 1, -1, 1, -1, 1 })
        {
            canvas.ZoomAt(cursor, dir);
            Render();
            if (requirePreview && limestone)
            {
                if (light?.Drawing is null || light.ContentBounds.IsEmpty ||
                    stoneFloor.Opacity != 0 || stoneInk.Opacity != 0 ||
                    fog.Opacity != 1 || fog.ContentBounds.IsEmpty ||
                    fog.Drawing?.Children.FirstOrDefault() is not GeometryDrawing { Geometry: RectangleGeometry })
                    throw new InvalidOperationException("The wheel preview must show plain stone, keep fog visible and omit texture.");
            }
        }
        var burst = samples.Where(x => x.Phase == "draw").ToArray();
        int previews = samples.Count(x => x.Phase == "wheel");
        double wheel = samples.Where(x => x.Phase == "wheel").Sum(x => x.Milliseconds);
        int plainDraws = samples.Count(x => x.Phase == "plain-preview");
        bool queuedCommit = canvas.IsGrimrockZooming;
        samples.Clear();
        if (queuedCommit) Idle();
        byte[] final = Render(true);
        int settled = samples.Count(x => x.Phase == "draw");
        if (requirePreview && limestone &&
            (light == null || !light.ContentBounds.IsEmpty || stoneFloor.Opacity != 1 || stoneInk.Opacity != 1 ||
             fog.Opacity != 1 || fog.Drawing?.Children.FirstOrDefault() is not GeometryDrawing { Geometry: StreamGeometry }))
            throw new InvalidOperationException("Settled zoom must restore textured layers and regular fog mask.");
        if (fit.SequenceEqual(final) || canvas.IsGrimrockZooming)
            throw new InvalidOperationException("Zoom did not commit to a new visible scale.");
        if (requirePreview && limestone && (burst.Length != 0 || previews != 6 || plainDraws != 1 || settled != 1 || !queuedCommit))
            throw new InvalidOperationException("Limestone must transform all wheel steps and rebuild once after settling.");
        if (!limestone && (previews != 0 || burst.Length < 4))
            throw new InvalidOperationException("The non-limestone preset should retain its existing path.");
        Console.WriteLine($"{width}x{height} {map.UnderkeepLevelName} {map.Tiles.Count} tiles {(limestone ? "Limestone" : "Grid")}: " +
            $"wheel redraws={burst.Length}, previews={previews}, plain draws={plainDraws}, wheel redraw ms={burst.Sum(x => x.Milliseconds):F1}, " +
            $"settled draws={settled}, settled ms={samples.Where(x => x.Phase == "draw").Sum(x => x.Milliseconds):F1}, " +
            $"wheel handler ms={wheel:F1}, final image={Convert.ToHexString(final)}");
        canvas.Map=null;
        Render();
        Idle();
    }

    private static void Idle()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(240) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
}
