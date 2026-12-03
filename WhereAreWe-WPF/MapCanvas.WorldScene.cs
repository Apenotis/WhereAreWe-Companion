#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // Keep the expensive floor and wall art in WPF's composition tree. A clip on the
    // parent is fixed in window coordinates; only the two art layers are translated.
    private readonly DrawingVisual fogVisual = new MarkerOverlayVisual();
    private readonly ContainerVisual worldClip = new();
    private readonly DrawingVisual worldFloor = new MarkerOverlayVisual();
    private readonly DrawingVisual worldGrid = new MarkerOverlayVisual();
    private readonly DrawingVisual worldInk = new MarkerOverlayVisual();
    private readonly DrawingVisual worldParty = new MarkerOverlayVisual();
    private readonly DrawingVisual noteLinesVisual = new MarkerOverlayVisual();
    private readonly DrawingVisual notesVisual = new MarkerOverlayVisual();
    private readonly TranslateTransform worldOffset = new();

    private sealed record WorldScene(LevelMap Map, int TileCount, double TileSize, Rect View,
        Rect InkArea, DpiScale Dpi, Point Projection, Rect Coverage, bool WholeMap, int[] Tiles);
    private WorldScene? worldScene;
    private bool worldDirty = true;
    private Dictionary<int, int>? screenNoteNumbers;

    private const int RasterTilePixels = 1536;
    private const int RasterSideBudget = 8192;
    private const int RasterAreaBudget = 28_000_000;
    private sealed record RasterInput(DrawingGroup Art, Rect Area, int Width, int Height, DpiScale Dpi);
    private sealed record RasterRequest(WorldScene Scene, RasterInput? Floor, RasterInput? Ink, bool Combined);
    private readonly record struct RasterImage(BitmapSource Image, Rect Area);
    private RasterRequest? pendingRaster;
    private bool rasterRunning;
    private CancellationTokenSource? activeRaster;

    private Point CameraOrigin(Point center) => new(
        MapCenterX - (center.X - view.X) * size,
        ActualHeight / 2 - (center.Y - view.Y) * size);

    // Data/style callers originate outside the renderer. Camera-only calls do not
    // invalidate the art. Ordinary live changes are applied once rather than per mouse event.
    internal new void InvalidateVisual()
    {
        worldDirty = true;
        base.InvalidateVisual();
    }

    private Rect WorldViewport()
    {
        Rect viewport = mapInkArea;
        viewport.Inflate(size, size);
        return viewport;
    }

    private bool SceneCovers(WorldScene scene, Rect viewport, Point projection) =>
        scene.WholeMap || scene.Coverage.Contains(PanDrawBuffer.ToLocal(viewport, projection));

    private void PaintWorld(LevelMap map, ReferencePalette? reference, Dictionary<int, int> noteNumbers)
    {
        Rect viewport = WorldViewport();
        var projection = LimestoneProjectionOrigin;
        var dpi = VisualTreeHelper.GetDpi(this);
        bool dragging = dragStart.HasValue && moved;
        if (worldScene is not { } scene || scene.Map != map || scene.TileCount != map.Tiles.Count ||
            scene.TileSize != size || scene.View != view || scene.InkArea != mapInkArea || !scene.Dpi.Equals(dpi) ||
            !SceneCovers(scene, viewport, projection) || (worldDirty && !dragging))
        {
            // Budget by physical viewport size, not a fixed 1080p rectangle.
            // Decide from the known footprint; padding is only for drawing labels.
            var full = new Rect(view.X * size, view.Y * size, view.Width * size, view.Height * size);
            Rect localViewport = PanDrawBuffer.ToLocal(viewport, projection);
            double visiblePixels = viewport.Width * dpi.DpiScaleX * viewport.Height * dpi.DpiScaleY;
            double wholePixelBudget = Math.Clamp(visiblePixels * 3, 2500000, RasterAreaBudget);
            double wholeSideBudget = Math.Clamp(Math.Max(viewport.Width * dpi.DpiScaleX,
                viewport.Height * dpi.DpiScaleY) * 2.5, 2048, RasterSideBudget);
            Rect coverage = PanDrawBuffer.SelectCoverage(localViewport, full, dpi, wholeSideBudget, wholePixelBudget);
            bool whole = coverage == full;
            Rect screen = coverage;
            screen.Offset(projection.X, projection.Y);
            int[] tiles = whole ? map.Tiles.ToArray() :
                map.Tiles.Where(tile => screen.IntersectsWith(Bounds(tile))).ToArray();
            // The camera is also free to move if a guarded view already drew
            // every explored tile. Do not rebuild just to draw empty margins.
            whole |= tiles.Length == map.Tiles.Count;
            if (whole)
            {
                screen = full;
                screen.Offset(projection.X, projection.Y);
                screen.Inflate(size, size);
            }
            bool surface = LevelMap.IsOverworld(map.Level);

            using (var floor = worldFloor.RenderOpen())
                DrawMapFloor(floor, map, reference, tiles, surface);
            using (var ink = worldInk.RenderOpen())
                DrawMapInk(ink, map, reference, noteNumbers, screen, tiles, surface);
            UseCompositionCache(worldFloor, dpi);
            UseCompositionCache(worldInk, dpi);
            worldScene = scene = new(map, map.Tiles.Count, size, view, mapInkArea, dpi, projection, coverage, whole, tiles);
            worldDirty = false;
            QueueWorldRaster(scene);
        }
        if (worldClip.Clip is not RectangleGeometry clip || clip.Rect != mapInkArea)
            worldClip.Clip = new RectangleGeometry(mapInkArea);
        screenNoteNumbers = noteNumbers;
        RedrawScreenNotes(redrawLines: false);
        ApplyWorldOffset(scene, projection);
        RedrawScreenLayers(scene, viewport);
    }

    private static void UseCompositionCache(DrawingVisual layer, DpiScale dpi)
    {
        Rect bounds = layer.ContentBounds;
        // Don't request oversized backing surfaces, particularly at high DPI. The
        // fallback still uses the same retained drawing, not a simpler map style.
        double width = bounds.Width * dpi.DpiScaleX, height = bounds.Height * dpi.DpiScaleY;
        bool cache = width > 0 && height > 0 && width <= 4096 && height <= 4096 && width * height <= 8000000;
        if (cache && layer.CacheMode == null)
            layer.CacheMode = new BitmapCache();
        else if (!cache && layer.CacheMode != null)
            layer.CacheMode = null;
    }

    // Warm up native-resolution images off the UI thread, not on the first drag.
    // Keep at most one working request and the newest pending snapshot per canvas.
    private void QueueWorldRaster(WorldScene scene)
    {
        activeRaster?.Cancel();
        pendingRaster = null;
        Rect bounds = worldFloor.ContentBounds;
        bounds.Union(worldInk.ContentBounds);
        double pixelArea = bounds.Width * scene.Dpi.DpiScaleX * bounds.Height * scene.Dpi.DpiScaleY;
        if (scene.Tiles.Length >= 36 || pixelArea >= 1000000)
        {
            // At high DPI pack floor and ink into one tiled image when there is
            // no screen grid between them. The world still moves all at once.
            bool surface = LevelMap.IsOverworld(scene.Map.Level);
            bool canCombine = floorPattern != FloorPattern.Grid || !(surface || Parchment);
            bool combined = pixelArea >= 4000000 && canCombine;
            if (combined)
            {
                var art = new DrawingGroup();
                if (worldFloor.Drawing is { } floor)
                    art.Children.Add(floor);
                if (worldInk.Drawing is { } ink)
                    art.Children.Add(ink);
                if (CaptureRaster(art, bounds, scene.Dpi, RasterAreaBudget) is { } input)
                    pendingRaster = new(scene, input, null, Combined: true);
            }
            else
            {
                var floor = CaptureRaster(worldFloor.Drawing, worldFloor.ContentBounds, scene.Dpi, RasterAreaBudget / 2);
                var ink = CaptureRaster(worldInk.Drawing, worldInk.ContentBounds, scene.Dpi, RasterAreaBudget / 2);
                if (floor != null || ink != null)
                    pendingRaster = new(scene, floor, ink, Combined: false);
            }
        }
        StartPendingRaster();
    }

    private static RasterInput? CaptureRaster(DrawingGroup? drawing, Rect bounds, DpiScale dpi, int budget)
    {
        if (drawing is not { CanFreeze: true } || bounds.IsEmpty)
            return null;
        // Rasterize at monitor DPI. Scale only beyond the aggregate memory/size
        // budget (for example extreme zoom on a wall-sized display), never merely
        // because a texture does not fit in one WPF bitmap.
        double physicalWidth = bounds.Width * dpi.DpiScaleX;
        double physicalHeight = bounds.Height * dpi.DpiScaleY;
        if (!(physicalWidth > 0) || !(physicalHeight > 0) ||
            !double.IsFinite(physicalWidth) || !double.IsFinite(physicalHeight))
            return null;
        double ratio = Math.Min(1, Math.Min((RasterSideBudget - 4.0) / physicalWidth,
            Math.Min((RasterSideBudget - 4.0) / physicalHeight,
                Math.Sqrt((budget - 4.0 * RasterSideBudget) / (physicalWidth * physicalHeight)))));
        var renderDpi = new DpiScale(dpi.DpiScaleX * ratio, dpi.DpiScaleY * ratio);
        double left = Math.Floor(bounds.Left * renderDpi.DpiScaleX) - 1;
        double top = Math.Floor(bounds.Top * renderDpi.DpiScaleY) - 1;
        int width = (int)(Math.Ceiling(bounds.Right * renderDpi.DpiScaleX) - left + 1);
        int height = (int)(Math.Ceiling(bounds.Bottom * renderDpi.DpiScaleY) - top + 1);
        if (!(width > 0 && height > 0 && width <= RasterSideBudget && height <= RasterSideBudget &&
            (long)width * height <= budget))
            return null;

        var frozen = (DrawingGroup)drawing.GetCurrentValueAsFrozen();
        return new(frozen, new Rect(left / renderDpi.DpiScaleX, top / renderDpi.DpiScaleY,
            width / renderDpi.DpiScaleX, height / renderDpi.DpiScaleY), width, height, renderDpi);
    }

    private void StartPendingRaster()
    {
        if (rasterRunning || pendingRaster is not { } request || Dispatcher.HasShutdownStarted)
            return;
        pendingRaster = null;
        rasterRunning = true;
        var cancellation = new CancellationTokenSource();
        activeRaster = cancellation;
        var token = cancellation.Token;
        var dispatcher = Dispatcher;
        var thread = new Thread(() =>
        {
            RasterImage[] floor = [], ink = [];
            try
            {
                floor = Rasterize(request.Floor, token);
                ink = Rasterize(request.Ink, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Superseded by another map/zoom/DPI; discard the partial output.
            }
            catch (Exception ex) when (ex is InvalidOperationException or
                System.Runtime.InteropServices.COMException or ArgumentException or OutOfMemoryException)
            {
                // Keep the retained WPF vector art when offscreen rendering fails.
                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
                if (!dispatcher.HasShutdownStarted)
                    dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                    {
                        if (!token.IsCancellationRequested && ReferenceEquals(worldScene, request.Scene))
                        {
                            ShowRaster(worldFloor, floor);
                            if (request.Combined && floor.Length > 0)
                            {
                                worldInk.CacheMode = null;
                                Erase(worldInk);
                            }
                            else
                                ShowRaster(worldInk, ink);
                        }
                        activeRaster = null;
                        cancellation.Dispose();
                        rasterRunning = false;
                        StartPendingRaster();
                    });
                else
                    cancellation.Dispose();
            }
        }) { IsBackground = true, Name = "Mapper artwork cache" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private static RasterImage[] Rasterize(RasterInput? input, CancellationToken token)
    {
        if (input is not { } job)
            return [];
        var tiles = PanRasterGrid.Split(job.Width, job.Height, RasterTilePixels);
        if (tiles.Length == 0)
            return [];
        token.ThrowIfCancellationRequested();
        // Bake one software surface and upload it as independent small WPF
        // textures. Replaying all the vector artwork separately for every
        // bitmap tile is substantially slower on dense 4K maps.
        RenderTargetBitmap? baked = null;
        try
        {
            baked = RenderArtwork(job, job.Area.TopLeft, job.Width, job.Height);
        }
        catch (Exception ex) when (tiles.Length > 1 && (ex is InvalidOperationException or
            System.Runtime.InteropServices.COMException or ArgumentException or OutOfMemoryException))
        {
            // Some graphics configurations cannot create a large offscreen target.
            System.Diagnostics.Debug.WriteLine(ex);
        }
        if (tiles.Length == 1 && baked is not null)
        {
            baked.Freeze();
            return [new(baked, job.Area)];
        }

        var dpi = job.Dpi;
        var images = new List<RasterImage>(tiles.Length);
        // Reuse the pixel buffer; BitmapSource.Create copies its input into WPF.
        var pixels = baked != null ? new byte[RasterTilePixels * RasterTilePixels * 4] : null;
        foreach (var tile in tiles)
        {
            token.ThrowIfCancellationRequested();
            double left = job.Area.X + tile.X / dpi.DpiScaleX;
            double top = job.Area.Y + tile.Y / dpi.DpiScaleY;
            BitmapSource image;
            if (baked != null)
            {
                int stride = tile.Width * 4;
                baked.CopyPixels(tile, pixels!, stride, 0);
                image = BitmapSource.Create(tile.Width, tile.Height, dpi.PixelsPerInchX, dpi.PixelsPerInchY,
                    PixelFormats.Pbgra32, null, pixels!, stride);
            }
            else
            {
                // Render a one-pixel overlap and crop it away when the large
                // software bake is unavailable. Tile boundaries stay aligned.
                var buffer = RenderArtwork(job, new Point(left - 1 / dpi.DpiScaleX, top - 1 / dpi.DpiScaleY),
                    tile.Width + 2, tile.Height + 2);
                buffer.Freeze();
                image = new CroppedBitmap(buffer, new Int32Rect(1, 1, tile.Width, tile.Height));
            }
            image.Freeze();
            images.Add(new(image, new Rect(left, top, tile.Width / dpi.DpiScaleX, tile.Height / dpi.DpiScaleY)));
        }
        return images.ToArray();
    }

    private static RenderTargetBitmap RenderArtwork(RasterInput job, Point origin, int width, int height)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new TranslateTransform(-origin.X, -origin.Y));
            dc.DrawDrawing(job.Art);
            dc.Pop();
        }
        var bitmap = new RenderTargetBitmap(width, height,
            job.Dpi.PixelsPerInchX, job.Dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }

    private static void ShowRaster(DrawingVisual layer, RasterImage[] images)
    {
        if (images.Length == 0)
            return;
        layer.CacheMode = null;
        using var dc = layer.RenderOpen();
        foreach (var image in images)
            dc.DrawImage(image.Image, image.Area);
    }

    private bool TryMoveWorld(Point center)
    {
        if (worldScene is not { } scene || size <= 0 || FollowParty || Map != scene.Map ||
            scene.TileCount != scene.Map.Tiles.Count || (worldDirty && !(dragStart.HasValue && moved)))
            return false;
        var nextOrigin = CameraOrigin(center);
        var projection = new Point(nextOrigin.X - view.X * size, nextOrigin.Y - view.Y * size);
        Rect viewport = WorldViewport();
        if (!SceneCovers(scene, viewport, projection))
            return false;

        // Update hit tests and overlays synchronously, including while captured
        // outside the client area. No InvalidateVisual or new floor/wall geometry.
        origin = nextOrigin;
        ApplyWorldOffset(scene, projection);
        RedrawScreenLayers(scene, viewport);
        return true;
    }

    private void ApplyWorldOffset(WorldScene scene, Point projection)
    {
        Vector shift = projection - scene.Projection;
        if (worldFloor.Transform != worldOffset)
            worldFloor.Transform = worldOffset;
        if (worldInk.Transform != worldOffset)
            worldInk.Transform = worldOffset;
        worldOffset.X = shift.X;
        worldOffset.Y = shift.Y;
    }

    private void RedrawScreenLayers(WorldScene scene, Rect viewport)
    {
        var map = scene.Map;
        bool surface = LevelMap.IsOverworld(map.Level);
        if (dungeonFog && !surface && !(map.Grimrock2 && map.Level == Grimrock2Save.WorldMapLevel))
        {
            using var fog = fogVisual.RenderOpen();
            DrawDungeonFog(fog, map.Width, scene.Tiles.Where(block => viewport.IntersectsWith(Bounds(block))).ToArray());
        }
        else
            Erase(fogVisual);

        if (floorPattern == FloorPattern.Grid && (surface || Parchment))
        {
            using var grid = worldGrid.RenderOpen();
            DrawMapGrid(grid, surface);
        }
        else
            Erase(worldGrid);

        if (Party >= 0)
        {
            using var party = worldParty.RenderOpen();
            DrawParty(party, map, viewport);
        }
        else
            Erase(worldParty);
        RedrawNoteLines(map);
        UpdateMarkerOverlay();
    }

    private void RedrawScreenNotes(bool redrawLines = true)
    {
        noteLineStarts.Clear();
        if (noteWidth <= 0 || screenNoteNumbers == null || Map is not { } map || size <= 0)
        {
            Erase(notesVisual);
            Erase(noteLinesVisual);
            return;
        }

        noteRows.Clear();
        noteScrollTrack = noteScrollThumb = Rect.Empty;
        using (var notes = notesVisual.RenderOpen())
            DrawNotes(notes, map, screenNoteNumbers);
        if (redrawLines)
            RedrawNoteLines(map);
    }

    private void RedrawNoteLines(LevelMap map)
    {
        if (noteLineStarts.Count == 0)
        {
            Erase(noteLinesVisual);
            return;
        }
        var markerArea = new Rect(noteWidth, 0, Math.Max(0, ActualWidth - noteWidth), ActualHeight);
        var line = Stroke(Parchment ? Tint(100, 33, 83, 126) : Tint(100, 157, 198, 245), .85);
        (Point Start, Point Anchor, Rect Field)? highlighted = null;
        using var dc = noteLinesVisual.RenderOpen();
        foreach (var (start, block) in noteLineStarts)
        {
            if (!InView(block))
                continue;
            var field = Bounds(block);
            double badge = NoteBadgeDiameter(map, block);
            var anchor = NoteSymbol(map, block) != null ? Center(field) :
                NoteAnchor(field, badge) - new Vector(badge / 2, 0);
            if (!markerArea.Contains(anchor))
                continue;
            if (block == hoveredNote)
                highlighted = (start, anchor, field);
            else
                DrawNoteLine(dc, line, start, anchor);
        }
        if (highlighted is { } active)
        {
            var strongLine = Stroke(Parchment ? PaperWater : Mint, 2);
            DrawNoteLine(dc, strongLine, active.Start, active.Anchor);
            dc.PushClip(new RectangleGeometry(markerArea));
            dc.DrawRectangle(null, strongLine, active.Field);
            dc.Pop();
        }
    }

    private void ClearWorld()
    {
        worldScene = null;
        activeRaster?.Cancel();
        pendingRaster = null;
        screenNoteNumbers = null;
        noteLineStarts.Clear();
        Erase(worldFloor);
        Erase(worldInk);
        worldFloor.CacheMode = null;
        worldInk.CacheMode = null;
        Erase(worldParty);
        Erase(worldGrid);
        Erase(fogVisual);
        Erase(noteLinesVisual);
        Erase(notesVisual);
    }

    private static void Erase(DrawingVisual layer)
    {
        if (!layer.ContentBounds.IsEmpty)
            layer.RenderOpen().Close();
    }
}
