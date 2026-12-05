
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
    internal bool UseLegacyLimestoneFloor { get; set; }
    private readonly Dictionary<(int Level,int Width,int Block,int Band,bool South,bool East),DrawingGroup> grimrockSlabs = new();

    // Draw the deterministic texture once in tile-local coordinates. Only the two
    // exposed joints depend on neighbors, so exploring elsewhere does not discard it.
    private void DrawCachedGrimrockSlab(DrawingContext dc, LevelMap map, int block)
    {
        int band = size < 8 ? 0 : size < 9 ? 1 : size < 12 ? 2 : 3;
        double referenceSize = band switch { 0 => 7, 1 => 8.5, 2 => 10, _ => 32 };
        var key = (map.Level,map.Width,block,band,map.Tiles.Contains(block+map.Width),
            block%map.Width<map.Width-1 && map.Tiles.Contains(block+1));
        if (!grimrockSlabs.TryGetValue(key,out var tile))
        {
            if (grimrockSlabs.Count >= 2048)
                grimrockSlabs.Clear();
            tile=new DrawingGroup();
            using (var ctx=tile.Open())
                DrawLimestoneSlab(ctx,map,block,new Rect(0,0,referenceSize,referenceSize));
            tile.Freeze();
            grimrockSlabs.Add(key,tile);
        }
        var bounds=Bounds(block);
        double scale=bounds.Width/referenceSize;
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,bounds.X,bounds.Y));
        dc.DrawDrawing(tile);
        dc.Pop();
    }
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
                    if (map.Grimrock && !map.Grimrock2 && !UseLegacyLimestoneFloor)
                        DrawCachedGrimrockSlab(layer,map,block);
                    else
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
                DrawLimestoneWalls(layer, tiles, map.Width, pixel, edges, doors,
                    map.Grimrock && !map.Grimrock2 && !UseLegacyLimestoneFloor);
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
