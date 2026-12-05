#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private sealed record ReferencePalette(int Kind, Brush Background, Brush Floor, Brush Alternate,
        Brush Wall, Brush Border, Pen Grid);

    private const int TextureSide = 128;
    private static readonly int[] ShrineGrain = Enumerable.Range(0, TextureSide * TextureSide)
        .Select(index => ReferenceTexture.Grain(index % TextureSide, index / TextureSide, 1)).ToArray();

    private static readonly ReferencePalette[] ReferencePalettes =
    [
        new(0, Texture(0, 24, 29, 34), Ink(231, 237, 241), Ink(222, 230, 235),
            Ink(39, 45, 50), Ink(155, 169, 180), Stroke(Tint(105, 76, 91, 105), .69)),
        new(1, Texture(1, 103, 90, 67), Ink(192, 172, 124), Ink(176, 152, 100),
            Ink(63, 47, 29), Texture(1, 136, 117, 77), Stroke(Tint(150, 73, 56, 36), .85)),
        new(2, Ink(252, 252, 252), Ink(249, 249, 249), Ink(247, 247, 247),
            Ink(31, 31, 31), Ink(31, 31, 31), Stroke(Tint(192, 35, 35, 35), .7)),
        new(3, Texture(2, 225, 224, 219), Ink(252, 251, 248), Ink(247, 246, 242),
            Ink(45, 43, 40), Texture(3, 145, 143, 138), Stroke(Tint(120, 89, 84, 78), .75))
    ];

    private ReferencePalette? ReferenceStyle => Theme == 9 ? ReferencePalettes[0] : Theme == 8 ? ReferencePalettes[1] : Theme == 7 ? ReferencePalettes[0] : Theme >= 3 && Theme - 3 < ReferencePalettes.Length
        ? ReferencePalettes[Theme - 3] : null;

    private static Brush Texture(int style, int red, int green, int blue)
    {
        const int side = TextureSide;
        var pixels = new byte[side * side * 4];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int grain = style == 1 ? ShrineGrain[y * side + x] : ReferenceTexture.Grain(x, y, style);
                int offset = (y * side + x) * 4;
                pixels[offset] = (byte)Math.Clamp(blue + grain, 0, 255);
                pixels[offset + 1] = (byte)Math.Clamp(green + grain, 0, 255);
                pixels[offset + 2] = (byte)Math.Clamp(red + grain, 0, 255);
                pixels[offset + 3] = 255;
            }
        var bitmap = BitmapSource.Create(side, side, 96, 96, PixelFormats.Bgra32, null, pixels, side * 4);
        bitmap.Freeze();
        var texture = new ImageBrush(bitmap)
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, side, side), Stretch = Stretch.Fill
        };
        texture.Freeze();
        return texture;
    }

    private void DrawReferenceFloor(DrawingContext dc, LevelMap map, int[] tiles, ReferencePalette style)
    {
        foreach (int block in tiles)
        {
            Rect tile = Bounds(block);
            uint grain = TileVariation(block);
            bool clip = size >= 8 && !manualWallPattern && !UsesSandstoneWalls;
            if (clip)
                dc.PushClip(ReferenceTileShape(map, block, tile, style));
            bool alternate = grain % 5 == 0;
            Brush fill = PresetRelief && size >= 10
                ? PresetReferenceTile(style.Kind, alternate)
                : alternate ? style.Alternate : style.Floor;
            dc.DrawRectangle(fill, null, tile);
            if (size < 8 || floorPattern != FloorPattern.Grid)
            {
                if (clip)
                    dc.Pop();
                continue;
            }
            dc.DrawLine(style.Grid, tile.TopLeft, tile.TopRight);
            dc.DrawLine(style.Grid, tile.TopLeft, tile.BottomLeft);
            if (style.Kind == 1 && grain % 7 == 0)
                dc.DrawLine(style.Grid, tile.TopLeft + new Vector(size * .53, 0),
                    tile.TopLeft + new Vector(size * .7, size * .25));
            if (clip)
                dc.Pop();
        }
    }

    private double ReferenceTrim(ReferencePalette style) =>
        size * (style.Kind switch { 0 => .31, 1 => .25, 2 => 0, _ => .39 });

    private static bool ReferenceBoundary(LevelMap map, int block, int side)
    {
        int column = block % map.Width;
        int neighbor = side switch
        {
            0 => block - map.Width,
            1 when column + 1 < map.Width => block + 1,
            2 => block + map.Width,
            3 when column > 0 => block - 1,
            _ => -1
        };
        return map.Edge(block, side) == DungeonEdge.Wall && !map.Tiles.Contains(neighbor);
    }

    private Geometry ReferenceTileShape(LevelMap map, int block, Rect tile, ReferencePalette style)
    {
        Point[] corners = [tile.TopLeft, tile.TopRight, tile.BottomRight, tile.BottomLeft];
        var cuts = new double[4];
        for (int i = 0; i < 4; i++)
            if (ReferenceBoundary(map, block, (i + 3) % 4) && ReferenceBoundary(map, block, i))
                cuts[i] = ReferenceTrim(style) / size;
        if (cuts.All(cut => cut == 0))
            return new RectangleGeometry(tile);
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(Between(corners[0], corners[1], cuts[0]), true, true);
            for (int step = 1; step <= 4; step++)
            {
                int i = step % 4;
                var vertex = corners[i];
                path.LineTo(Between(vertex, corners[(i + 3) % 4], cuts[i]), true, false);
                var exit = Between(vertex, corners[(i + 1) % 4], cuts[i]);
                if (cuts[i] == 0)
                    continue;
                if (style.Kind is 1 or 3)
                    path.QuadraticBezierTo(vertex, exit, true, false);
                else
                    path.LineTo(exit, true, false);
            }
        }
        return shape;
    }

    private HashSet<int> DrawReferenceWalls(DrawingContext dc, LevelMap map, int[] tiles, ReferencePalette style)
    {
        var shaped = new HashSet<int>();
        if (size < 8)
            return shaped;
        double depth = Math.Min(15, size * (style.Kind == 2 ? .27 : .32));
        var seam = Stroke(style.Wall, .8);
        var border = Stroke(wallPen.Brush, Math.Min(wallWidth, size * .25));
        double trim = ReferenceTrim(style);
        var edges = new List<(int Key, Point Start, Point End)>();
        var joints = style.Kind == 2 ? null : new Dictionary<Point, List<Point>>();
        var doorCorners = style.Kind == 2 ? null : new HashSet<Point>();
        var openings = new List<(Point Start, Point End)>();
        foreach (int block in tiles)
        {
            int column = block % map.Width, row = block / map.Width;
            Point[] corners = [new(column, row), new(column + 1, row), new(column + 1, row + 1), new(column, row + 1)];
            for (int side = 0; side < 4; side++)
            {
                var kind = map.Edge(block, side);
                var a = corners[side];
                var b = corners[(side + 1) % 4];
                if (kind is DungeonEdge.Door or DungeonEdge.DoorOpen)
                {
                    doorCorners?.Add(a);
                    doorCorners?.Add(b);
                    if (style.Kind == 2)
                        openings.Add((a, b));
                }
                if (!ReferenceBoundary(map, block, side))
                    continue;
                edges.Add((block * 4 + side, a, b));
                if (style.Kind == 2)
                    shaped.Add(block * 4 + side);
                else
                {
                    AddJoint(a, b);
                    AddJoint(b, a);
                }
            }
        }

        Point Pixel(Point p) => new(origin.X + (p.X - view.X) * size, origin.Y + (p.Y - view.Y) * size);
        bool IsCorner(Point p) => !doorCorners!.Contains(p) && joints![p] is { Count: 2 } pair
            && Vector.Multiply(pair[0] - p, pair[1] - p) == 0;
        void AddJoint(Point at, Point toward)
        {
            if (!joints!.TryGetValue(at, out var neighbors))
                joints[at] = neighbors = new List<Point>(2);
            neighbors.Add(toward);
        }

        if (style.Kind == 2)
        {
            PaintLimestoneWalls(dc, map, tiles, Pixel, edges, openings);
            return shaped;
        }

        foreach (var (key, a, b) in edges)
        {
                shaped.Add(key);
                Vector axis = b - a;
                Point start = Pixel(a) + axis * (IsCorner(a) ? trim : 0);
                Point end = Pixel(b) - axis * (IsCorner(b) ? trim : 0);
                Vector edge = end - start;
                Vector outside = new(axis.Y, -axis.X);
                uint variation = TileVariation(key);
                if (style.Kind != 2)
                {
                    Vector rim = outside * depth;
                    if (style.Kind == 3)
                        Polygon(dc, style.Border, start, start + edge, start + edge + rim * .77,
                            start + edge * .76 + rim * 1.15, start + edge * .42 + rim * .82,
                            start + edge * .19 + rim * 1.22, start + rim * .77);
                    else
                        Polygon(dc, style.Border, start, start + edge, start + edge + rim, start + rim);
                    if (style.Kind == 0)
                    {
                        var bright = Stroke(Ink(225, 235, 241), Math.Clamp(size * .047, .75, 1.65));
                        var groove = Stroke(Ink(78, 93, 106), Math.Clamp(size * .035, .65, 1.15));
                        dc.DrawLine(groove, start + rim, end + rim);
                        dc.DrawLine(bright, start + rim * .77, end + rim * .77);
                        dc.DrawLine(groove, start + rim * .35, end + rim * .35);
                        dc.DrawLine(bright, start + rim * .21, end + rim * .21);
                    }
                }
                int marks = style.Kind switch { 0 => 0, 3 => 9, _ => 5 };
                for (int i = 0; i < marks; i++)
                {
                    variation = unchecked(variation * 1664525u + 1013904223u);
                    double along = .08 + .84 * (variation & 255) / 255.0;
                    double offset = .27 + .65 * ((variation >> 8) & 255) / 255.0;
                    Point point = start + edge * along + outside * (depth * offset);
                    dc.DrawEllipse(style.Wall, null, point, i % 3 == 0 ? 1.15 : .65, .65);
                }
                dc.DrawLine(border, start, end);
                if (wallPattern is not (WallPattern.Line or WallPattern.Rock))
                    DrawWallPattern(dc, seam, start, end);
        }

        foreach (var (vertex, neighbors) in joints!)
        {
            if (!IsCorner(vertex))
                continue;
            Point corner = Pixel(vertex);
            Point from = corner + (neighbors[0] - vertex) * trim;
            Point to = corner + (neighbors[1] - vertex) * trim;
            var join = new StreamGeometry();
            using (var path = join.Open())
            {
                path.BeginFigure(from, false, false);
                if (style.Kind is 1 or 3)
                    path.QuadraticBezierTo(corner, to, true, false);
                else
                    path.LineTo(to, true, false);
            }
            if (style.Kind != 2)
                dc.DrawGeometry(null, Stroke(style.Border, depth * .80), join);
            dc.DrawGeometry(null, border, join);
        }
        return shaped;
    }

    private static uint TileVariation(int index)
    {
        uint hash = unchecked((uint)index * 0x9E3779B9u);
        return hash ^ (hash >> 16);
    }
}
