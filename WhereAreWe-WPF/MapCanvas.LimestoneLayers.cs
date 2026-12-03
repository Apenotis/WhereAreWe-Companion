
#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;
namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // Reuse immutable limestone drawings across changes that do not alter the actual stone.
    private sealed record LimestoneFloorLayer(LevelMap Map, int TileCount, double Scale,
        int[] Tiles, Point Origin, DrawingGroup Paint);
    private sealed record LimestoneWallLayer(LevelMap Map, int TileCount, double Scale, double Width,
        Brush Ink, int[] Tiles, (int Key, Point Start, Point End)[] Edges,
        (Point Start, Point End)[] Doors, Point Origin, DrawingGroup Paint);
    private LimestoneFloorLayer? limestoneFloorLayer;
    private LimestoneWallLayer? limestoneWallLayer;
    private Point LimestoneProjectionOrigin => new(origin.X - view.X * size, origin.Y - view.Y * size);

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
            limestoneFloorLayer = entry = new(map, map.Tiles.Count, size, tiles, LimestoneProjectionOrigin, paint);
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
                tiles, edges.ToArray(), doors.ToArray(), LimestoneProjectionOrigin, paint);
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

    private void DrawTranslatedLayer(DrawingContext dc, Point recordedOrigin, DrawingGroup paint)
    {
        var offset = LimestoneProjectionOrigin - recordedOrigin;
        if (offset.X == 0 && offset.Y == 0)
        {
            dc.DrawDrawing(paint);
            return;
        }
        dc.PushTransform(new TranslateTransform(offset.X, offset.Y));
        dc.DrawDrawing(paint);
        dc.Pop();
    }
}
