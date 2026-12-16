#nullable enable
using System.Diagnostics;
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
    private readonly DrawingVisual worldZoomPreview = new MarkerOverlayVisual();
    private readonly DrawingVisual worldGrid = new MarkerOverlayVisual();
    private readonly DrawingVisual worldInk = new MarkerOverlayVisual();
    private readonly DrawingVisual worldParty = new MarkerOverlayVisual();
    private readonly DrawingVisual rivaPlaceFocusVisual = new MarkerOverlayVisual();
    private static readonly Brush RivaFocusColor = Ink(82, 235, 254);
    private static readonly Brush RivaFocusBack = Ink(10, 28, 37);
    private static readonly Pen RivaFocusOutline = Stroke(RivaFocusColor, 2);
    private static readonly Pen RivaFocusShadow = Stroke(Brushes.Black, 5);
    private readonly DrawingVisual noteLinesVisual = new MarkerOverlayVisual();
    private readonly DrawingVisual notesVisual = new MarkerOverlayVisual();
    private readonly TranslateTransform worldOffset = new();
    private readonly MatrixTransform transientZoom = new();
    private DispatcherTimer? zoomCommit, rasterIdle;
    internal bool IsGrimrockZooming => zoomCommit?.IsEnabled == true;

    private sealed record WorldScene(LevelMap Map, int TileCount, double TileSize, Rect View,
        Rect InkArea, DpiScale Dpi, Point Projection, Rect Coverage, bool WholeMap, int[] Tiles);
    private WorldScene? worldScene;
    private bool worldDirty = true;
    private Dictionary<int, int>? screenNoteNumbers;
    internal Action<string,double>? RenderTiming { get; set; }
    internal bool DisableSoftwareBake { get; set; }
    private long StartTiming() => RenderTiming == null ? 0 : Stopwatch.GetTimestamp();
    private void EndTiming(string phase,long start)
    {
        if (start != 0)
            RenderTiming?.Invoke(phase,Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }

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

    private static Rect GrimrockViewportCoverage(Rect viewport, Rect full, double tileSize)
    {
        if (viewport.IsEmpty || full.IsEmpty)
            return viewport;
        var coverage = viewport;
        // A modest apron lets the camera track several steps without acquiring new artwork.
        double apron = Math.Clamp(tileSize * 2, 36, 144);
        coverage.Inflate(apron, apron);
        return coverage.Contains(full) ? full : coverage;
    }

    private void PaintWorld(LevelMap map, ReferencePalette? reference, Dictionary<int, int> noteNumbers)
    {
        zoomCommit?.Stop();
        RestoreZoomLayers();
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
            Rect coverage = map.Grimrock && map.Level!=Grimrock2Save.WorldMapLevel
                ? GrimrockViewportCoverage(localViewport, full, size)
                : PanDrawBuffer.SelectCoverage(localViewport, full, dpi, wholeSideBudget, wholePixelBudget);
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

            long drawingStarted = StartTiming();
            using (var floor = worldFloor.RenderOpen())
                DrawMapFloor(floor, map, reference, tiles, surface, coverage);
            EndTiming("floor",drawingStarted);
            SampleFixtures(map, tiles);
            long inkStarted = StartTiming();
            using (var ink = worldInk.RenderOpen())
                DrawMapInk(ink, map, reference, noteNumbers, screen, tiles, surface);
            EndTiming("ink",inkStarted);
            EndTiming("draw",drawingStarted);
            UseCompositionCache(worldFloor, dpi);
            UseCompositionCache(worldInk, dpi);
            worldScene = scene = new(map, map.Tiles.Count, size, view, mapInkArea, dpi, projection, coverage, whole, tiles);
            worldDirty = false;
            ScheduleWorldRaster(scene);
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
    private void ScheduleWorldRaster(WorldScene scene)
    {
        // Keep the retained WPF layer for dungeon maps across every preset.
        // Replacing it with a worker-created bitmap changes the sampling of
        // outlines even at an unchanged zoom. Large symbols on world maps are
        // equally sensitive; ordinary world maps can still use the raster cache.
        if (DisableSoftwareBake || !LevelMap.IsOverworld(scene.Map.Level) || MapSymbolScale > 1 ||
            WallIllustration.HasValue || FloorIllustration.HasValue || Theme is (7 or 8 or 9 or 11 or 12 or DungeonSprites.ChiseledBronze) ||
            (scene.Map.NoteProfile == RivaDosLive.Profile && RivaArtwork != null))
        {
            activeRaster?.Cancel();
            pendingRaster = null;
            rasterIdle?.Stop();
            return;
        }
        if (!scene.Map.Grimrock || scene.Map.Grimrock2)
        {
            rasterIdle?.Stop();
            QueueWorldRaster(scene);
            return;
        }
        activeRaster?.Cancel();
        pendingRaster = null;
        // The reused stone artwork is already retained by WPF; avoid duplicating
        // it in a large software bitmap on the expensive live limestone preset.
        if (floorPattern == FloorPattern.Limestone)
            return;
        if (rasterIdle == null)
        {
            rasterIdle = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(160) };
            rasterIdle.Tick += (_, _) =>
            {
                rasterIdle.Stop();
                if (worldScene is { } current && !worldDirty && zoomCommit?.IsEnabled != true)
                    QueueWorldRaster(current);
            };
        }
        rasterIdle.Stop();
        rasterIdle.Start();
    }

    private void QueueWorldRaster(WorldScene scene)
    {
        activeRaster?.Cancel();
        pendingRaster = null;
        long captureStarted = StartTiming();
        Rect bounds = worldFloor.ContentBounds;
        bounds.Union(worldInk.ContentBounds);
        double pixelArea = bounds.Width * scene.Dpi.DpiScaleX * bounds.Height * scene.Dpi.DpiScaleY;
        if (scene.Tiles.Length >= 36 || pixelArea >= 1000000)
        {
            // At high DPI pack floor and ink into one tiled image when there is
            // no screen grid between them. The world still moves all at once.
            bool surface = LevelMap.IsOverworld(scene.Map.Level);
            bool canCombine = floorPattern != FloorPattern.Grid || !surface;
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
        EndTiming("prepare",captureStarted);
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
                long rasterStarted = StartTiming();
                floor = Rasterize(request.Floor, token);
                ink = Rasterize(request.Ink, token);
                EndTiming("bitmap",rasterStarted);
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
                            long uploadStarted = StartTiming();
                            ShowRaster(worldFloor, floor);
                            if (request.Combined && floor.Length > 0)
                            {
                                worldInk.CacheMode = null;
                                Erase(worldInk);
                            }
                            else
                                ShowRaster(worldInk, ink);
                            EndTiming("install",uploadStarted);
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

    private bool TryPreviewMapZoom(double factor)
    {
        // Limestone has expensive procedural shadows and weathering on every
        // supported game's map. Reproject a plain map during a wheel
        // gesture; rebuild at full detail once the final scale is known.
        bool usePreview = Map is { Grimrock: true, Level: not Grimrock2Save.WorldMapLevel } ||
            (floorPattern == FloorPattern.Limestone && RivaArtwork == null) ||
            // Silver and Cave already retain textured layers; scale those directly
            // during a large-map gesture, then rebuild only once.
            (PresetRelief && Theme is (3 or 6 or 7 or 8 or 9 or 11 or 12 or DungeonSprites.ChiseledBronze) && RivaArtwork == null &&
             Map is { Tiles.Count: >= 400 } && ActualWidth >= 1600);
        if (!usePreview || worldScene is not { } scene ||
            scene.Map != Map || worldDirty || scene.TileCount != scene.Map.Tiles.Count ||
            !IsArrangeValid || dragStart.HasValue || !scene.Dpi.Equals(VisualTreeHelper.GetDpi(this)))
            return false;
        double nextSize = size * factor;
        if (!double.IsFinite(nextSize) || nextSize <= 0)
            return false;
        long previewStarted = StartTiming();
        if (worldParty.Transform != transientZoom)
        {
            if (floorPattern == FloorPattern.Limestone && !LevelMap.IsOverworld(scene.Map.Level) && RivaArtwork == null)
                DrawPlainZoomPreview(scene);
            if (UsesDungeonFog(scene.Map))
            {
                // Screen-space backdrop, behind opaque explored tiles. It
                // covers the viewport even when zooming out, without rebuilding
                // the settled fog mask or flashing the background color.
                using var fog = fogVisual.RenderOpen();
                fog.DrawRectangle(ActiveDungeonFogInk, null, DungeonFogBackdrop);
            }
        }
        size = nextSize;
        Point? center = FollowParty && Party >= 0 ? PreciseParty ?? TileCenter(Party) : focus;
        origin = center is Point p ? CameraOrigin(p) : CenteredOrigin();
        ApplyTransientZoom(scene);
        // Keep the entire wheel path in the composition tree: no new fog, labels,
        // outlines or party drawing until the last wheel event has settled.
        worldGrid.Transform = transientZoom;
        worldParty.Transform = transientZoom;
        RenderOptions.SetBitmapScalingMode(worldFloor, BitmapScalingMode.LowQuality);
        RenderOptions.SetBitmapScalingMode(worldInk, BitmapScalingMode.LowQuality);
        noteLinesVisual.Opacity = 0;
        markerOverlay.Opacity = 0;
        reactionVisual.Opacity = 0;
        rasterIdle?.Stop();
        activeRaster?.Cancel();
        pendingRaster = null;
        if (zoomCommit == null)
        {
            zoomCommit = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(145) };
            zoomCommit.Tick += (_, _) => CommitZoomPreview();
        }
        zoomCommit.Stop();
        zoomCommit.Start();
        EndTiming("wheel",previewStarted);
        return true;
    }

    private void DrawPlainZoomPreview(WorldScene scene)
    {
        if (size != scene.TileSize)
            return;
        // The layout may have panned after recording the world layers. Draw
        // using the original projection so we can reuse the same zoom matrix.
        long drawStarted = StartTiming();
        Point previousOrigin = origin;
        try
        {
            origin = scene.Projection + new Vector(view.X * size, view.Y * size);
            var screen = scene.Coverage;
            screen.Offset(scene.Projection.X, scene.Projection.Y);
            using (var preview = worldZoomPreview.RenderOpen())
            {
                foreach (int block in scene.Tiles)
                    preview.DrawRectangle(GrayInk[249], null, Bounds(block));
                DrawMapInk(preview, scene.Map, ReferenceStyle, screenNoteNumbers ?? new(),
                    screen, scene.Tiles, surface: false, lightPreview: true);
            }
            if (!worldZoomPreview.ContentBounds.IsEmpty)
            {
                UseCompositionCache(worldZoomPreview, scene.Dpi);
                worldFloor.Opacity = worldInk.Opacity = 0;
            }
        }
        finally
        {
            origin = previousOrigin;
            EndTiming("plain-preview", drawStarted);
        }
    }

    private bool UsesDungeonFog(LevelMap map) => dungeonFog && !LevelMap.IsOverworld(map.Level) &&
        !(map.Grimrock2 && map.Level == Grimrock2Save.WorldMapLevel);
    private void ApplyTransientZoom(WorldScene scene)
    {
        double scale = size / scene.TileSize;
        var projection = LimestoneProjectionOrigin;
        transientZoom.Matrix = new Matrix(scale, 0, 0, scale,
            projection.X - scene.Projection.X * scale, projection.Y - scene.Projection.Y * scale);
        worldFloor.Transform = transientZoom;
        worldInk.Transform = transientZoom;
        if (!worldZoomPreview.ContentBounds.IsEmpty)
            worldZoomPreview.Transform = transientZoom;
    }

    private void RestoreZoomLayers()
    {
        if (worldParty.Transform != transientZoom)
            return;
        worldGrid.Transform = Transform.Identity;
        worldParty.Transform = Transform.Identity;
        worldFloor.Opacity = worldInk.Opacity = 1;
        worldZoomPreview.Transform = Transform.Identity;
        worldZoomPreview.CacheMode = null;
        Erase(worldZoomPreview);
        worldFloor.ClearValue(RenderOptions.BitmapScalingModeProperty);
        worldInk.ClearValue(RenderOptions.BitmapScalingModeProperty);
        noteLinesVisual.Opacity = 1;
        markerOverlay.Opacity = 1;
        reactionVisual.Opacity = 1;
    }

    internal void CommitZoomPreview()
    {
        zoomCommit?.Stop();
        base.InvalidateVisual();
    }

    private bool TryMoveWorld(Point center)
    {
        if (worldScene is not { } scene || size <= 0 || scene.TileSize != size || FollowParty || Map != scene.Map ||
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

    // Stable live samples move the overlay or reproject cached art while following.
    internal bool TryRefreshPartyMarker(int block, WhereAreWe.EyeOfTheBeholder.DungeonFacing facing, bool directionUnknown = false,
        Point? precise = null,double? bearing = null)
    {
        if (IsGrimrockZooming || worldScene is not { } scene || size <= 0 || !IsArrangeValid || worldDirty || dragStart.HasValue ||
            Map != scene.Map || scene.TileCount != scene.Map.Tiles.Count || block < 0 ||
            !scene.Map.Tiles.Contains(block) || !scene.Dpi.Equals(VisualTreeHelper.GetDpi(this)))
            return false;
        Rect viewport = WorldViewport();
        if (FollowParty)
        {
            var nextOrigin = CameraOrigin(precise ?? TileCenter(block));
            var projection = new Point(nextOrigin.X - view.X * size, nextOrigin.Y - view.Y * size);
            if (!SceneCovers(scene, viewport, projection))
                return false;
            origin = nextOrigin;
            Party = block;
            Facing = facing;
            PartyDirectionUnknown = directionUnknown;
            PreciseParty = precise;
            PartyBearing = bearing;
            if (scene.TileSize == size && zoomCommit?.IsEnabled != true)
                ApplyWorldOffset(scene, projection);
            else
                ApplyTransientZoom(scene);
            RedrawScreenLayers(scene, viewport);
        }
        else
        {
            Party = block;
            Facing = facing;
            PartyDirectionUnknown = directionUnknown;
            PreciseParty = precise;
            PartyBearing = bearing;
            using var party = worldParty.RenderOpen();
            DrawParty(party, scene.Map, viewport);
        }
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
        if (UsesDungeonFog(map))
        {
            using var fog = fogVisual.RenderOpen();
            DrawDungeonFog(fog, map.Width, scene.Tiles.Where(block => viewport.IntersectsWith(Bounds(block))).ToArray());
        }
        else
            Erase(fogVisual);

        if (floorPattern == FloorPattern.Grid && surface)
        {
            using var grid = worldGrid.RenderOpen();
            DrawMapGrid(grid, surface);
        }
        else
            Erase(worldGrid);


        UpdateAtmosphereLayers(map, scene.Tiles);
        if (fixturePulses.Count != 0) DrawFixtureEffects(map,Stopwatch.GetTimestamp());
        if (Party >= 0)
        {
            using var party = worldParty.RenderOpen();
            DrawParty(party, map, viewport);
        }
        else
            Erase(worldParty);
        RedrawRivaPlaceFocus(map);
        RedrawLoreHintFocus(map);
        RedrawNoteLines(map);
        UpdateMarkerOverlay();
    }

    private void RedrawRivaPlaceFocus(LevelMap map)
    {
        if(rivaPlaceFocus is not { } place || map.NoteProfile!=RivaDosLive.Profile || map.Level!=RivaDosLive.City)
        {
            Erase(rivaPlaceFocusVisual);
            return;
        }
        Point pin=Bounds(0).TopLeft+new Vector(place.Center.X*size,place.Center.Y*size);
        var area=mapInkArea;
        if(!area.Contains(pin))
        {
            Erase(rivaPlaceFocusVisual);
            return;
        }
        using var dc=rivaPlaceFocusVisual.RenderOpen();
        dc.DrawEllipse(null,RivaFocusShadow,pin,11,11);
        dc.DrawEllipse(null,RivaFocusOutline,pin,11,11);
        dc.DrawEllipse(RivaFocusColor,Stroke(Brushes.Black,1),pin,3,3);
        if(area.Width<60 || area.Height<62)return;
        var text=NoteText(place.Name,14,RivaFocusColor,Math.Min(260,area.Width-22),true);
        double width=text.Width+16,height=text.Height+10;
        if(height>area.Height-6)return;
        double x=Math.Clamp(pin.X-width/2,area.Left+3,area.Right-width-3);
        double y=pin.Y-height-20;
        if(y<area.Top+3)y=pin.Y+20;
        y=Math.Clamp(y,area.Top+3,area.Bottom-height-3);
        var label=new Rect(x,y,width,height);
        var anchor=new Point(Math.Clamp(pin.X,label.Left+6,label.Right-6),label.Top>pin.Y?label.Top:label.Bottom);
        var direction=anchor-pin;
        if(direction.Length>11)
        {
            direction.Normalize();
            dc.DrawLine(RivaFocusShadow,pin+direction*11,anchor);
            dc.DrawLine(RivaFocusOutline,pin+direction*11,anchor);
        }
        dc.DrawRoundedRectangle(RivaFocusBack,RivaFocusOutline,label,5,5);
        dc.DrawText(text,label.TopLeft+new Vector(8,5));
    }

    private void RedrawScreenNotes(bool redrawLines = true)
    {
        noteLineStarts.Clear();
        if (noteWidth <= 0 || screenNoteNumbers == null || Map is not { } map || size <= 0)
        {
            HideNotePane();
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
        if (!NotesOnScreen || noteLineStarts.Count == 0)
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
            if (start.Y>=VisibleNotePaneHeight) continue;
            if (!InView(block))
                continue;
            var field = Bounds(block);
            var anchor = Center(field);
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
        ResetAtmosphere();
        zoomCommit?.Stop();
        RestoreZoomLayers();
        rasterIdle?.Stop();
        activeRaster?.Cancel();
        pendingRaster = null;
        screenNoteNumbers = null;
        noteLineStarts.Clear();
        Erase(worldFloor);
        Erase(worldInk);
        worldFloor.CacheMode = null;
        worldInk.CacheMode = null;
        Erase(worldParty);
        Erase(loreHintVisual);
        Erase(rivaPlaceFocusVisual);
        Erase(worldGrid);
        Erase(fogVisual);
        Erase(noteLinesVisual);
        ClearNotePane();
    }

    private static void Erase(DrawingVisual layer)
    {
        if (!layer.ContentBounds.IsEmpty)
            layer.RenderOpen().Close();
    }
}
