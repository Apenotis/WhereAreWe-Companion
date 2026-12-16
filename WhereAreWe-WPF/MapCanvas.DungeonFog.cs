#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // One small immutable texture, no timer or compositing work while the map is idle.
    private static readonly Lazy<ImageBrush> DungeonFogInk = new(() => CreateDungeonFogInk(false));
    private static readonly Lazy<ImageBrush> KarstFogInk = new(() => CreateDungeonFogInk(true));
    private Brush ActiveDungeonFogInk => Theme == 5 && UsesKarstFloor ? KarstFogInk.Value : DungeonFogInk.Value;
    private bool dungeonFog;
    private (Rect Area, Rect Backdrop, Point Origin, Rect View, double Scale, int Width) fogMaskKey;
    private int[]? fogMaskTiles;
    private StreamGeometry? fogMask;

    internal bool BackgroundCoveredByFog => Map is { Tiles.Count: > 0 } map && UsesDungeonFog(map);

    internal void SetDungeonFog(bool enabled)
    {
        if (dungeonFog == enabled)
            return;
        dungeonFog = enabled;
        if (!enabled)
        {
            fogMask = null;
            fogMaskTiles = null;
        }
        InvalidateVisual();
    }

    // Fog is a backdrop, not part of the note pane. Extend it beneath the notes
    // without extending the map's art, clickable tiles or reveal holes.
    private Rect DungeonFogBackdrop => noteWidth > 0
        ? new Rect(0, mapInkArea.Top, mapInkArea.Right, mapInkArea.Height)
        : mapInkArea;

    private void DrawDungeonFog(DrawingContext dc, int mapWidth, int[] visibleTiles)
    {
        if (mapInkArea.IsEmpty || mapInkArea.Width < 1 || mapInkArea.Height < 1)
            return;

        var backdrop = DungeonFogBackdrop;
        var key = (mapInkArea, backdrop, origin, view, size, mapWidth);
        if (fogMask is null || key != fogMaskKey ||
            !visibleTiles.AsSpan().SequenceEqual(fogMaskTiles))
        {
            // Trace holes around the actual known tiles, never around a level's hidden geometry.
            // Horizontal runs avoid internal antialias seams and minimize the number of segments.
            var mask = new StreamGeometry { FillRule = FillRule.EvenOdd };
            using (var ctx = mask.Open())
            {
                AddFogRectangle(ctx, backdrop);
                int[] ordered = (int[])visibleTiles.Clone();
                Array.Sort(ordered);
                for (int i = 0; i < ordered.Length;)
                {
                    int first = ordered[i++], last = first;
                    while (i < ordered.Length && ordered[i] == last + 1 && ordered[i] / mapWidth == first / mapWidth)
                        last = ordered[i++];
                    var run = Bounds(first);
                    run.Union(Bounds(last));
                    run.Intersect(mapInkArea);
                    if (!run.IsEmpty && run.Width > 0 && run.Height > 0)
                        AddFogRectangle(ctx, run);
                }
            }
            mask.Freeze();
            fogMask = mask;
            fogMaskKey = key;
            fogMaskTiles = visibleTiles;
        }
        dc.DrawGeometry(ActiveDungeonFogInk, null, fogMask);
    }

    private static void AddFogRectangle(StreamGeometryContext ctx, Rect rect)
    {
        ctx.BeginFigure(rect.TopLeft, isFilled: true, isClosed: true);
        ctx.LineTo(rect.TopRight, isStroked: false, isSmoothJoin: false);
        ctx.LineTo(rect.BottomRight, isStroked: false, isSmoothJoin: false);
        ctx.LineTo(rect.BottomLeft, isStroked: false, isSmoothJoin: false);
    }

    private static ImageBrush CreateDungeonFogInk(bool karst)
    {
        const int width = 512, height = 320;
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            double u = (double)x / (width - 1), v = (double)y / (height - 1);
            // Layer soft, slightly diagonal wisps. The noisiest octave is only fine surface grain.
            double q = v * 4.6 - u * .94 + .38 * FogNoise(u * 3, v * 4, 17);
            double veil = .55 * FogNoise(u * 3.2, q, 41)
                + .27 * FogNoise(u * 6.7 + 7, q * 2.9, 73)
                + .12 * FogNoise(u * 14 + 3, q * 5 + 2, 101)
                + .06 * FogNoise(u * 33, q * 9, 151);
            double edge = Math.Min(1, Math.Pow((u - .53) * 1.65, 2) + Math.Pow((v - .46) * 1.48, 2));
            double grain = (FogHash(x, y, 177) - .5) * 3.4;
            double glow = Math.Clamp((veil - .24) * 2.15, 0, 1) * (1 - .63 * edge);
            double warmth = FogNoise(u * 3 + 5, v * 5 + 4, 75) * glow;
            int pixel = 4 * (y * width + x);
            pixels[pixel] = (byte)Math.Clamp((karst ? 16 + 23 * glow : 21 + 46 * glow) + grain - 8 * edge - 10 * warmth, 0, 255);
            pixels[pixel + 1] = (byte)Math.Clamp((karst ? 23 + 31 * glow : 18 + 37 * glow) + grain - 7 * edge + 2 * warmth, 0, 255);
            pixels[pixel + 2] = (byte)Math.Clamp((karst ? 21 + 27 * glow : 17 + 32 * glow) + grain - 7 * edge + 11 * warmth, 0, 255);
            pixels[pixel + 3] = 255;
        }

        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        source.Freeze();
        var brush = new ImageBrush(source) { Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    private static double FogNoise(double x, double y, int seed)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double tx = x - ix, ty = y - iy;
        tx *= tx * (3 - 2 * tx);
        ty *= ty * (3 - 2 * ty);
        double a = FogHash(ix, iy, seed);
        double b = FogHash(ix, iy + 1, seed);
        a += (FogHash(ix + 1, iy, seed) - a) * tx;
        b += (FogHash(ix + 1, iy + 1, seed) - b) * tx;
        return a + (b - a) * ty;
    }

    private static double FogHash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 1619 + y * 31337 + seed * 1013);
            n = (n ^ (n >> 16)) * 0x7feb352du;
            n = (n ^ (n >> 15)) * 0x846ca68bu;
            return ((n ^ (n >> 16)) & 65535) / 65535.0;
        }
    }
}
