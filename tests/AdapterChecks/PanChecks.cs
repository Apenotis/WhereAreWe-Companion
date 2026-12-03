#nullable enable
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class PanChecks
{
    internal static void Run()
    {
        Require(PanDrawBuffer.ToLocal(new Rect(10, -20, 200, 300), new Point(50, -120)) == new Rect(-40, 100, 200, 300),
            "Projection must preserve size and support negative axes.");
        foreach (var (input, margin) in new[] { (new Rect(-6, 8, 320, 80), 24), (new Rect(0, -22, 400, 500), 50), (new Rect(12, 0, 2048, 1536), 112) })
        {
            var expected = input;
            expected.Inflate(margin, margin);
            Require(PanDrawBuffer.AddMargin(input) == expected, "Guard margin must honor its lower and upper bounds.");
        }
        Require(PanDrawBuffer.ToLocal(Rect.Empty, new Point()).IsEmpty && PanDrawBuffer.AddMargin(Rect.Empty).IsEmpty,
            "An absent projection stays absent.");
        CoverageChecks();

        const int width = 620, height = 460, n = 32;
        var level = new LevelMap { Level = 1 };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            if (x % 5 == 0 && y % 4 < 3)
                continue;
            int block = y * n + x;
            level.Tiles.Add(block);
            for (int side = 0; side < 4; side++)
                level.SavedEdges[block * 4 + side] = DungeonEdge.Wall;
        }
        var canvas = new MapCanvas { Map = level, Theme = 5, ShowNotes = false };
        canvas.SetFloorPattern(FloorPattern.Limestone);
        var size = new Size(width, height);
        Field("zoom").SetValue(canvas, 1.8);
        var camera = new Point(16, 16);
        double scale = MapCanvas.FitTileSize(width - 12, height - 12, n, n, detail: false) * 1.8;
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        void Paint()
        {
            canvas.UpdateLayout();
            target.Clear();
            target.Render(canvas);
        }
        byte[] Pixels()
        {
            var pixels = new byte[width * height * 4];
            target.CopyPixels(pixels, width * 4, 0);
            return pixels;
        }
        object? Scene() => Field("worldScene").GetValue(canvas);

        var warmup = Stopwatch.StartNew();
        canvas.PanFrom(camera, new Vector(-17, 0), scale);
        canvas.Measure(size);
        canvas.Arrange(new Rect(size));
        double coldLayoutMs = warmup.Elapsed.TotalMilliseconds;
        Paint();
        warmup.Stop();
        object baseScene = Scene() ?? throw new InvalidOperationException("The whole map must be available before a drag.");
        Require((bool)baseScene.GetType().GetProperty("WholeMap")!.GetValue(baseScene)!, "Dense 32-cell map must fit at ordinary zoom.");
        var floor = (DrawingVisual)Field("worldFloor").GetValue(canvas)!;
        var ink = (DrawingVisual)Field("worldInk").GetValue(canvas)!;
        Field("dragStart").SetValue(canvas, (Point?)new Point(width - 35, height / 2));
        Field("moved").SetValue(canvas, true);
        var coldMove = Stopwatch.StartNew();
        canvas.PanFrom(camera, new Vector(-15, 0), scale);
        double coldMoveMs = coldMove.Elapsed.TotalMilliseconds;
        Require(ReferenceEquals(baseScene, Scene()), "Even the first movement before the background cache is ready must only move the art.");
        canvas.PanFrom(camera, new Vector(-17, 0), scale);
        var wait = Stopwatch.StartNew();
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(10) };
        timer.Tick += (_, _) =>
        {
            if (!(bool)Field("rasterRunning").GetValue(canvas)! || wait.ElapsedMilliseconds > 7000)
                frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        Require(floor.Drawing?.Children.SingleOrDefault() is ImageDrawing &&
                ink.Drawing?.Children.SingleOrDefault() is ImageDrawing,
            "The dense floor and walls must be pre-rendered at native resolution, without waiting for input.");
        Paint();
        Console.WriteLine($"Ready full-resolution artwork in {wait.Elapsed.TotalMilliseconds:F1}ms after first paint.");
        var still = Pixels();
        var frames = new List<double>();
        var moves = new List<double>();
        for (int x = -17; x <= 45; x += 2)
        {
            var watch = Stopwatch.StartNew();
            canvas.PanFrom(camera, new Vector(x, 0), scale);
            moves.Add(watch.Elapsed.TotalMilliseconds);
            Paint();
            frames.Add(watch.Elapsed.TotalMilliseconds);
            Require(ReferenceEquals(baseScene, Scene()), "Panning must only translate the retained map.");
        }
        double firstMove = moves[1];
        frames.Sort();
        moves.Sort();
        Console.WriteLine($"Pan probe: {frames.Count} positions; cold layout {coldLayoutMs:F1}ms, cold offscreen render {warmup.Elapsed.TotalMilliseconds:F1}ms, first movement before cache {coldMoveMs:F3}ms / after cache {firstMove:F3}ms, move p95 {moves[(int)(moves.Count * .95)]:F3}ms; offscreen render median {frames[frames.Count / 2]:F1}ms, p95 {frames[(int)(frames.Count * .95)]:F1}ms.");
        var pastEdge = (Point)Field("focus").GetValue(canvas)!;
        Require(Math.Abs(pastEdge.X - (camera.X - 45 / scale)) < 1e-8, "Dragging across the viewport edge must retain the full movement.");

        // Compare the actual artwork pixels at a 62-DIP integer translation. This
        // probes both floors and walls, not just the presence of drawing commands.
        var movedPixels = Pixels();
        int similar = 0, sampled = 0;
        for (int y = 60; y < height - 60; y++)
        for (int x = 45; x < width - 110; x++)
        {
            int before = (y * width + x) * 4, after = before + 62 * 4;
            int difference = Enumerable.Range(0, 3).Sum(channel => Math.Abs(still[before + channel] - movedPixels[after + channel]));
            if (difference <= 3) similar++;
            sampled++;
        }
        Require(similar > sampled * .98, $"The full floor and wall art must move unchanged ({similar}/{sampled} match).");
        Console.WriteLine($"PASS full WPF texture retained during drag ({similar}/{sampled} pixel samples).");

        canvas.PanFrom(camera, new Vector(-400, 12), scale);
        Paint();
        Require(ReferenceEquals(baseScene, Scene()), "A full retained map must still be reused on a long drag.");

        // Stretch the synthetic zoom beyond the user control to cover the buffered
        // path without requiring the test runner to have a 4K monitor.
        Field("zoom").SetValue(canvas, 5.0);
        canvas.InvalidateVisual();
        canvas.PanFrom(camera, new Vector(-55, 0), scale);
        Paint();
        object buffered = Scene()!;
        Require(!(bool)buffered.GetType().GetProperty("WholeMap")!.GetValue(buffered)!,
            "A large view must cap the retained area.");
        canvas.PanFrom(camera, new Vector(-65, 12), scale);
        Paint();
        Require(ReferenceEquals(buffered, Scene()), "Within the guard band the large view must be retained.");
        canvas.PanFrom(camera, new Vector(-250, 12), scale);
        Paint();
        Require(!ReferenceEquals(buffered, Scene()), "Only newly visible coverage should renew the large view.");
        object active = Scene()!;

        const int changedEdge = (17 * n + 21) * 4 + 1;
        level.SavedEdges[changedEdge] = DungeonEdge.DoorOpen;
        canvas.InvalidateVisual();
        Paint();
        Require(ReferenceEquals(active, Scene()), "Same-level edits during a drag may wait for release.");
        Invoke("OnLostMouseCapture", canvas, new MouseEventArgs(Mouse.PrimaryDevice, 0)
        {
            RoutedEvent = Mouse.LostMouseCaptureEvent
        });
        Paint();
        Require(!ReferenceEquals(active, Scene()), "The pending door state must be painted at release.");

        object oldWalls = Field("limestoneWallLayer").GetValue(canvas)!;
        level.SavedEdges[changedEdge] = DungeonEdge.Wall;
        canvas.InvalidateVisual();
        Paint();
        Require(!ReferenceEquals(oldWalls, Field("limestoneWallLayer").GetValue(canvas)),
            "A changed passage must invalidate wall geometry even at fixed camera and tile count.");

        object oldFloors = Field("limestoneFloorLayer").GetValue(canvas)!;
        int tile = level.Tiles.First(block => block % n > 18 && block % n < 24 && block / n > 12);
        int knownCount = level.Tiles.Count;
        level.Tiles.Remove(tile);
        level.Tiles.Add(n * 16 + 20);
        Require(!level.Tiles.Contains(tile) && level.Tiles.Count == knownCount, "Fixture must have swapped one explored tile.");
        canvas.InvalidateVisual();
        Paint();
        Require(!ReferenceEquals(oldFloors, Field("limestoneFloorLayer").GetValue(canvas)),
            "Do not retain obsolete map tiles after discoveries or save changes.");

        // Restore a normal view and exercise screen-fixed notes/fog and the
        // new camera origin used by placement/selection hit tests.
        Field("zoom").SetValue(canvas, 1.8);
        int targetBlock = 16 * n + 16;
        level.Notes[targetBlock] = "A stable note pane";
        canvas.ShowNotes = true;
        canvas.Party = targetBlock;
        canvas.SetDungeonFog(true);
        canvas.PanFrom(camera, new Vector(), scale);
        canvas.InvalidateVisual();
        Paint();
        var notePane = (DrawingVisual)Field("notesVisual").GetValue(canvas)!;
        var noteLines = (DrawingVisual)Field("noteLinesVisual").GetValue(canvas)!;
        var partyLayer = (DrawingVisual)Field("worldParty").GetValue(canvas)!;
        var fogLayer = (DrawingVisual)Field("fogVisual").GetValue(canvas)!;
        Rect noteBounds = notePane.ContentBounds, lineBounds = noteLines.ContentBounds, arrow = partyLayer.ContentBounds;
        var oldMask = Field("fogMask").GetValue(canvas);
        Point hitBefore = TileCenter(targetBlock);
        Require(!noteBounds.IsEmpty && !lineBounds.IsEmpty && !arrow.IsEmpty && !fogLayer.ContentBounds.IsEmpty,
            "The retained layers must not obscure the fixed note/fog panes or moving overlays.");
        canvas.PanFrom(camera, new Vector(88, 14), scale);
        Point hitAfter = TileCenter(targetBlock);
        Require((hitAfter - hitBefore - new Vector(88, 14)).Length < 1e-8 &&
            (int?)Invoke("EditableTileAt", canvas, hitAfter) == targetBlock, "Hit testing must follow the tile immediately.");
        Require(notePane.ContentBounds == noteBounds && noteLines.ContentBounds != lineBounds &&
            (partyLayer.ContentBounds.TopLeft - arrow.TopLeft - new Vector(88, 14)).Length < .001 &&
            !ReferenceEquals(Field("fogMask").GetValue(canvas), oldMask),
            "Only note connectors, player and fog holes should follow the moving map.");
        Point TileCenter(int block)
        {
            var tileBounds = (Rect)Invoke("Bounds", canvas, block)!;
            return tileBounds.TopLeft + new Vector(tileBounds.Width / 2, tileBounds.Height / 2);
        }

        canvas.Map = null;
        canvas.InvalidateVisual();
        Paint();
        Require(Scene() == null && floor.ContentBounds.IsEmpty && ink.ContentBounds.IsEmpty,
            "Leaving the live map must remove the old artwork.");
    }

    internal static void Run4K()
    {
        RasterGridCoverage();
        const int physicalWidth = 3840, physicalHeight = 2088, n = 32;
        var dpi = new DpiScale(1.5, 1.5);
        var viewport = new Size(physicalWidth / dpi.DpiScaleX, physicalHeight / dpi.DpiScaleY);
        var level = new LevelMap { Level = 1 };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            if (x % 5 == 0 && y % 4 < 3)
                continue;
            int block = y * n + x;
            level.Tiles.Add(block);
            for (int edge = 0; edge < 4; edge++)
                level.SavedEdges[block * 4 + edge] = DungeonEdge.Wall;
        }
        var canvas = new MapCanvas { Map = level, Theme = 5, ShowNotes = false };
        canvas.SetFloorPattern(FloorPattern.Limestone);
        VisualTreeHelper.SetRootDpi(canvas, dpi);
        Field("zoom").SetValue(canvas, 2.25);
        var center = new Point(16, 16);
        double scale = MapCanvas.FitTileSize(viewport.Width - 12, viewport.Height - 12, n, n, detail: false) * 2.25;
        canvas.PanFrom(center, new Vector(0, 0), scale);
        var build = Stopwatch.StartNew();
        canvas.Measure(viewport);
        canvas.Arrange(new Rect(viewport));
        canvas.UpdateLayout();
        var layer = (DrawingVisual)Field("worldFloor").GetValue(canvas)!;
        var ink = (DrawingVisual)Field("worldInk").GetValue(canvas)!;
        Console.WriteLine($"4K scene: DPI {VisualTreeHelper.GetDpi(canvas).DpiScaleX:F2}, build {build.Elapsed.TotalMilliseconds:F0}ms, floor {layer.ContentBounds.Width * dpi.DpiScaleX:F0}x{layer.ContentBounds.Height * dpi.DpiScaleY:F0}, wall {ink.ContentBounds.Width * dpi.DpiScaleX:F0}x{ink.ContentBounds.Height * dpi.DpiScaleY:F0}, WPF floor-cache {layer.CacheMode != null} / wall-cache {ink.CacheMode != null}.");
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(20) };
        var wait = Stopwatch.StartNew();
        timer.Tick += (_, _) =>
        {
            if (!(bool)Field("rasterRunning").GetValue(canvas)! || wait.ElapsedMilliseconds > 20000)
                frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        var images = MapVisualDrawings.Read(layer).SelectMany(Leaves).OfType<ImageDrawing>().ToArray();
        Require(images.Length > 1 && images.All(d => d.ImageSource is BitmapSource bmp &&
            bmp.PixelWidth <= 1536 && bmp.PixelHeight <= 1536 &&
            Math.Abs(bmp.DpiX - 144) < .001 && Math.Abs(bmp.DpiY - 144) < .001),
            "Oversize 4K artwork must use multiple bounded textures at native screen DPI.");
        Require(ink.ContentBounds.IsEmpty, "A gridless map must combine all floor and wall art in the prepared tiles.");
        Console.WriteLine($"4K artwork: {images.Length} native-DPI images after {wait.Elapsed.TotalMilliseconds:F0}ms.");
        var bitmap = new RenderTargetBitmap(physicalWidth, physicalHeight, 144, 144, PixelFormats.Pbgra32);
        Field("dragStart").SetValue(canvas, (Point?)new Point(viewport.Width - 30, viewport.Height / 2));
        Field("moved").SetValue(canvas, true);
        var scenes = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var renders = new List<double>();
        var moves = new List<double>();
        foreach (int x in new[] { 0, 30, 75, 126, 234, 448, -400, -1100, 1800 })
        {
            var watch = Stopwatch.StartNew();
            canvas.PanFrom(center, new Vector(x, x / 7.0), scale);
            canvas.UpdateLayout();
            moves.Add(watch.Elapsed.TotalMilliseconds);
            bitmap.Clear();
            watch.Restart();
            bitmap.Render(canvas);
            renders.Add(watch.Elapsed.TotalMilliseconds);
            scenes.Add(Field("worldScene").GetValue(canvas)!);
        }
        Console.WriteLine($"4K pan: {scenes.Count} scenes over {moves.Count} positions; layout max {moves.Max():F1}ms, render median {renders.Order().ElementAt(renders.Count / 2):F1}ms, max {renders.Max():F1}ms.");

        Require(scenes.Count == 1, "The same 4K artwork must survive a long drag across both viewport edges.");

        // One integer device-pixel translation across multiple bitmap joins.
        // Match the native image (including textures), not merely the map bounding box.
        const int sampleWidth = 2560, sampleHeight = 1152, xShift = 144, yShift = 18;
        byte[] Capture(int x, int y)
        {
            bitmap.Clear();
            bitmap.Render(canvas);
            var pixels = new byte[sampleWidth * sampleHeight * 4];
            bitmap.CopyPixels(new Int32Rect(x, y, sampleWidth, sampleHeight), pixels, sampleWidth * 4, 0);
            return pixels;
        }
        canvas.PanFrom(center, new Vector(0, 0), scale);
        var before = Capture(280, 290);
        canvas.PanFrom(center, new Vector(xShift / 1.5, yShift / 1.5), scale);
        var after = Capture(280 + xShift, 290 + yShift);
        int matched = 0;
        var colors = new HashSet<int>();
        for (int i = 0; i < before.Length; i += 4)
        {
            int diff = Math.Abs(before[i] - after[i]) +
                Math.Abs(before[i + 1] - after[i + 1]) + Math.Abs(before[i + 2] - after[i + 2]);
            if (diff <= 3)
                matched++;
            colors.Add(before[i] | before[i + 1] << 8 | before[i + 2] << 16);
        }
        Require(colors.Count > 150 && matched > sampleWidth * sampleHeight * .995,
            $"4K textures must be visibly present and move across joins ({matched}/{sampleWidth * sampleHeight}, {colors.Count} colors).");
        Console.WriteLine($"PASS 4K texture continuity: {matched}/{sampleWidth * sampleHeight} matching samples, {colors.Count} colors.");

        // Move the existing canvas to the second screen's DPI/size and check that
        // the cached 4K coordinate basis doesn't remain in use.
        Invoke("OnLostMouseCapture", canvas, new MouseEventArgs(Mouse.PrimaryDevice, 0)
        {
            RoutedEvent = Mouse.LostMouseCaptureEvent
        });
        VisualTreeHelper.SetRootDpi(canvas, new DpiScale(1, 1));
        var smaller = new Size(1920, 1032);
        canvas.Measure(smaller);
        canvas.Arrange(new Rect(smaller));
        canvas.UpdateLayout();
        var next = Field("worldScene").GetValue(canvas)!;
        Require(!ReferenceEquals(next, scenes.Single()) &&
            ((DpiScale)next.GetType().GetProperty("Dpi")!.GetValue(next)!).DpiScaleX == 1,
            "The same window must discard its previous DPI-specific cache when changing displays.");
        canvas.Map = null;
        canvas.InvalidateVisual();
        canvas.UpdateLayout();

        static IEnumerable<Drawing> Leaves(Drawing drawing) => drawing is DrawingGroup group
            ? group.Children.SelectMany(Leaves) : [drawing];
    }

    private static void RasterGridCoverage()
    {
        foreach (int w in new[] { 1, 256, 511, 1535, 1536, 1537, 1920, 3840, 4097, 8192 })
        foreach (int h in new[] { 1, 256, 1024, 1536, 1539, 2088, 2160, 8192 })
        foreach (int side in new[] { 256, 511, 1024, 1536, 2048 })
        {
            var tiles = PanRasterGrid.Split(w, h, side);
            int nextX = 0, nextY = 0;
            long total = 0;
            foreach (var t in tiles)
            {
                Require(t.X == nextX && t.Y == nextY && t.Width == Math.Min(side, w - nextX) &&
                    t.Height == Math.Min(side, h - nextY), "Raster tiles must be contiguous and deterministic.");
                total += (long)t.Width * t.Height;
                nextX += t.Width;
                if (nextX == w)
                {
                    nextX = 0;
                    nextY += t.Height;
                }
            }
            Require(nextY == h && (long)w * h == total, "Raster partition must cover the given dimensions exactly.");
        }
        foreach (var (w, h, s) in new (int, int, int)[] { (0,1,1536), (1,-1,1536), (8193,1,1536),
            (1,int.MaxValue,1536), (1,1,255), (1,1,2049) })
            Require(PanRasterGrid.Split(w, h, s).Length == 0, "Invalid sizes must not allocate a bitmap grid.");
    }

    private static void CoverageChecks()
    {
        var visible = new Rect(-170, -410, 620, 480);
        var fallback = PanDrawBuffer.AddMargin(visible);
        Require(PanDrawBuffer.SelectCoverage(Rect.Empty, visible, new DpiScale(1,1)).IsEmpty, "Empty viewport must remain empty.");
        Require(PanDrawBuffer.SelectCoverage(visible, Rect.Empty, new DpiScale(1,1)) == fallback, "Unknown footprint must use guard.");
        foreach (var (w, h, dx, dy, whole) in new (double,double,double,double,bool)[]
        {
            (1000,600,1,1,true), (1000,600,2,2,true), (1000,600,2.1,2,false),
            (1024,500,2,2,true), (1024.01,500,2,2,false), (1250,1250,1.6,1,true),
            (1250,1250,1.6,1.00001,false), (0,100,1,1,false), (100,10,0,1,false),
            (100,10,double.NaN,1,false), (100,10,1,double.PositiveInfinity,false),
            (double.PositiveInfinity,10,1,1,false)
        })
        {
            var full = new Rect(-500, -250, w, h);
            Require(PanDrawBuffer.SelectCoverage(visible, full, new DpiScale(dx, dy)) == (whole ? full : fallback),
                $"Coverage budget: {w}x{h} at {dx}x{dy} must {(whole ? "keep the whole map" : "use a guard")}.");
        }
    }

    private static object? Invoke(string method, MapCanvas canvas, params object?[] args) =>
        typeof(MapCanvas).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(canvas, args);

    private static FieldInfo Field(string name) => typeof(MapCanvas).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static void Require(bool expected, string message)
    {
        if (!expected) throw new InvalidOperationException(message);
    }
}


internal static class MapVisualDrawings
{
    internal static IEnumerable<Drawing> Read(Visual visual)
    {
        if (VisualTreeHelper.GetDrawing(visual) is { } drawing)
            yield return drawing;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
            if (VisualTreeHelper.GetChild(visual, i) is Visual child)
                foreach (Drawing nested in Read(child))
                    yield return nested;
    }
}
