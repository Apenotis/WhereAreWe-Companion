
#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // One retained, view-sized drawing per layer; simple panning only translates it.
    private sealed record LimestoneFloorLayer(LevelMap Map, int TileCount, double Scale,
        int[] Tiles, Point Origin, StaticMapPaint Paint);
    private sealed record LimestoneWallLayer(LevelMap Map, int TileCount, double Scale, double Width,
        Brush Ink, int[] Tiles, (int Key, Point Start, Point End)[] Edges,
        (Point Start, Point End)[] Doors, Point Origin, StaticMapPaint Paint);
    private LimestoneFloorLayer? limestoneFloorLayer;
    private LimestoneWallLayer? limestoneWallLayer;

    private void PaintLimestoneFloor(DrawingContext dc, LevelMap map, int[] tiles)
    {
        if (limestoneFloorLayer is not { } entry || !ReferenceEquals(map, entry.Map) ||
            entry.TileCount != map.Tiles.Count || entry.Scale != size ||
            !entry.Tiles.AsSpan().SequenceEqual(tiles))
        {
            var paint = new DrawingGroup();
            using (var layer = paint.Open())
                foreach (int block in tiles)
                    DrawLimestoneSlab(layer, map, block, Bounds(block));
            paint.Freeze();
            limestoneFloorLayer = entry = new(map, map.Tiles.Count, size, tiles, origin, new(paint));
        }
        DrawTranslatedLayer(dc, entry.Origin, entry.Paint);
    }

    private void PaintLimestoneWalls(DrawingContext dc, LevelMap map, int[] tiles, Func<Point, Point> pixel,
        List<(int Key, Point Start, Point End)> edges, List<(Point Start, Point End)> doors)
    {
        if (limestoneWallLayer is not { } entry || !ReferenceEquals(map, entry.Map) ||
            entry.TileCount != map.Tiles.Count || entry.Scale != size || entry.Width != wallWidth ||
            !ReferenceEquals(entry.Ink, wallPen.Brush) || !entry.Tiles.AsSpan().SequenceEqual(tiles) ||
            !SameList(entry.Edges, edges) || !SameList(entry.Doors, doors))
        {
            var paint = new DrawingGroup();
            using (var layer = paint.Open())
                DrawLimestoneWalls(layer, tiles, map.Width, pixel, edges, doors);
            paint.Freeze();
            limestoneWallLayer = entry = new(map, map.Tiles.Count, size, wallWidth, wallPen.Brush,
                tiles, edges.ToArray(), doors.ToArray(), origin, new(paint));
        }
        DrawTranslatedLayer(dc, entry.Origin, entry.Paint);
    }

    private static bool SameList<T>(T[] saved, List<T> current) where T : IEquatable<T>
    {
        if (saved.Length != current.Count)
            return false;
        for (int i = 0; i < saved.Length; ++i)
            if (!saved[i].Equals(current[i]))
                return false;
        return true;
    }

    private sealed class StaticMapPaint(DrawingGroup vector)
    {
        public DrawingGroup Vector { get; } = vector;
        public BitmapSource? Bitmap { get; set; }
        public Rect Bounds { get; set; }
        public DpiScale Dpi { get; set; }
        public bool TriedRaster { get; set; }
        public int Uses { get; set; }
    }

    private void DrawTranslatedLayer(DrawingContext dc, Point recordedOrigin, StaticMapPaint paint)
    {
        var offset = origin - recordedOrigin;
        var dpi = VisualTreeHelper.GetDpi(this);
        if (++paint.Uses >= 3 && (!paint.TriedRaster || !paint.Dpi.Equals(dpi)))
        {
            paint.Dpi = dpi;
            paint.TriedRaster = true;
            paint.Bitmap = null;
            var bounds = paint.Vector.Bounds;
            if (!bounds.IsEmpty)
            {
                double left = Math.Floor(bounds.Left * dpi.DpiScaleX) - 2;
                double top = Math.Floor(bounds.Top * dpi.DpiScaleY) - 2;
                double width = Math.Ceiling(bounds.Right * dpi.DpiScaleX) - left + 2;
                double height = Math.Ceiling(bounds.Bottom * dpi.DpiScaleY) - top + 2;
                // Don't retain oversized allocations on unusually large or zoomed maps.
                if (width > 0 && height > 0 && width <= 4096 && height <= 4096 && width * height <= 8000000)
                {
                    paint.Bounds = new Rect(left / dpi.DpiScaleX, top / dpi.DpiScaleY,
                        width / dpi.DpiScaleX, height / dpi.DpiScaleY);
                    var visual = new DrawingVisual();
                    using (var draw = visual.RenderOpen())
                    {
                        draw.PushTransform(new TranslateTransform(-paint.Bounds.X, -paint.Bounds.Y));
                        draw.DrawDrawing(paint.Vector);
                        draw.Pop();
                    }
                    var bitmap = new RenderTargetBitmap((int)width, (int)height, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                    bitmap.Render(visual);
                    bitmap.Freeze();
                    paint.Bitmap = bitmap;
                }
            }
        }

        if (paint.Bitmap is { } ready)
        {
            var bounds = paint.Bounds;
            bounds.Offset(offset);
            dc.DrawImage(ready, bounds);
            return;
        }

        if (offset.X == 0 && offset.Y == 0)
        {
            dc.DrawDrawing(paint.Vector);
            return;
        }
        dc.PushTransform(new TranslateTransform(offset.X, offset.Y));
        dc.DrawDrawing(paint.Vector);
        dc.Pop();
    }
}