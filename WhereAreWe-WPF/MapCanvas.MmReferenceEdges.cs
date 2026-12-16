#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // Track reference-book symbols separately: a live lever must not add them.
    internal static int VisibleMmReferenceEdgeMask(LevelMap? map)
    {
        if (map == null) return 0;
        int mask = 0;
        foreach (var (edge, kind) in map.MmReferenceEdges)
            if (map.Tiles.Contains(edge / 4))
                mask |= 1 << (int)kind;
        return mask;
    }

    internal static bool ShowsOpenedTerraWall(LevelMap? map) => map is { Level: 1 } &&
        ((map.Tiles.Contains(Mm3DosMap.BrokenWallWest) &&
          map.Wall(Mm3DosMap.BrokenWallWest, 1) == DungeonWallFeature.OpenedTerraWall) ||
         (map.Tiles.Contains(Mm3DosMap.BrokenWallEast) &&
          map.Wall(Mm3DosMap.BrokenWallEast, 3) == DungeonWallFeature.OpenedTerraWall));

    private void DrawOpenedTerraWall(DrawingContext dc, Point start, Point end, double scale)
    {
        var axis = end - start;
        double span = axis.Length;
        if (span < 2) return;
        axis /= span;
        var normal = new Vector(-axis.Y, axis.X);
        var middle = Between(start, end, .5);
        double r = Math.Clamp(span * .18 * scale, 1.3, span * .32);
        var ink = Stroke(DarkSymbols ? PaperWallInk : Brushes.AliceBlue, Math.Clamp(r * .17, .85, 2));
        dc.DrawLine(ink, middle - axis * (r * 1.2), middle - axis * (r * .62) + normal * (r * .36));
        dc.DrawLine(ink, middle - axis * (r * .62) + normal * (r * .36), middle - axis * (r * .44) - normal * (r * .38));
        dc.DrawLine(ink, middle + axis * (r * 1.2), middle + axis * (r * .62) - normal * (r * .36));
        dc.DrawLine(ink, middle + axis * (r * .62) - normal * (r * .36), middle + axis * (r * .44) + normal * (r * .38));
    }

    internal static bool IsTerraPortcullis(LevelMap map, int block, int side) =>
        map.Geometry?.IsTerraPortcullis(new System.Drawing.Point(block % 32, block / 32),
            (WhereAreWe.EyeOfTheBeholder.DungeonFacing)side) == true;

    // Unlike the cumulative legend flags, this state belongs only to the
    // displayed map and must disappear on a rewind or when switching maps.
    internal static IEnumerable<DungeonEdge> TerraGateLegendStates(LevelMap? map)
    {
        if (map?.Geometry?.ShowsTerraPortcullis != true) yield break;
        var seen = new HashSet<DungeonEdge>();
        foreach (var (first, side, second, reverse) in Mm3DosMap.FountainPortcullisEdges)
        {
            if (map.Tiles.Contains(first) && IsTerraPortcullis(map, first, side))
            {
                var edge = map.Edge(first, side);
                if (seen.Add(edge)) yield return edge;
            }
            else if (map.Tiles.Contains(second) && IsTerraPortcullis(map, second, reverse))
            {
                var edge = map.Edge(second, reverse);
                if (seen.Add(edge)) yield return edge;
            }
        }
    }

    private void DrawTerraPortcullis(DrawingContext dc, Point start, Point end, double opening, double scale)
    {
        var center = Between(start, end, .5);
        var span = end - start;
        if (span.Length < 1) return;
        double r = BoundedSymbolExtent(Math.Max(span.Length * .27, 2), span.Length * .44, scale);
        span.Normalize();
        var normal = new Vector(-span.Y, span.X);
        var line = Stroke(DarkSymbols ? PaperWallInk : Brushes.AliceBlue, Math.Clamp(r * .17, .9, 2.4));
        dc.DrawLine(line, center - span * r - normal * (r * .48), center - span * r + normal * (r * .48));
        dc.DrawLine(line, center + span * r - normal * (r * .48), center + span * r + normal * (r * .48));
        if (opening >= 1) return;
        dc.PushOpacity(1 - opening);
        dc.DrawLine(line, center - span * r, center + span * r);
        for (int i = -2; i <= 2; i++)
        {
            var bar = center + span * (i * r * .34);
            dc.DrawLine(line, bar - normal * (r * .42 * (1 - opening)), bar + normal * (r * .42 * (1 - opening)));
        }
        dc.Pop();
    }

    private static bool HasMmReferenceBarrier(LevelMap map, int block, int side) =>
        map.MmReferenceEdges.TryGetValue(block * 4 + side, out var kind) &&
        kind is MmReferenceEdgeKind.Portcullis or MmReferenceEdgeKind.BashableWall;

    private void DrawMmReferenceEdges(DrawingContext dc, LevelMap map, int block, Rect bounds,
        ref HashSet<(int Edge, bool Vertical, MmReferenceEdgeKind Kind)>? drawn)
    {
        for (int side = 0; side < 4; side++)
        {
            if (!map.MmReferenceEdges.TryGetValue(block * 4 + side, out var kind))
                continue;
            if (kind != MmReferenceEdgeKind.OneWay)
            {
                var (x, y, vertical) = MmReferenceEdge.PhysicalEdge(block, side, map.Width);
                if (!(drawn ??= new()).Add((y * (map.Width + 1) + x, vertical, kind)))
                    continue;
            }
            var (dx, dy) = MmReferenceEdge.Outward(side);
            var toward = new Vector(dx, dy);
            var axis = new Vector(-toward.Y, toward.X);
            var point = Center(bounds) + toward * (size * (kind == MmReferenceEdgeKind.OneWay ? .35 : .5));
            DrawMmReferenceEdge(dc, kind, point, axis, toward,
                Math.Clamp(size * .20 * MapSymbolScale, 2.5, size * .29 + 1));
        }
    }

    private void DrawMmReferenceEdge(DrawingContext dc, MmReferenceEdgeKind kind, Point p,
        Vector axis, Vector toward, double r)
    {
        var ink = DarkSymbols ? PaperWallInk : Brushes.AliceBlue;
        var line = Stroke(ink, Math.Clamp(r * .22, .9, 2.4));
        switch (kind)
        {
            case MmReferenceEdgeKind.OneWay:
                var tip = p + toward * r;
                dc.DrawLine(line, p - toward * r, tip);
                dc.DrawLine(line, tip, p - axis * (r * .65));
                dc.DrawLine(line, tip, p + axis * (r * .65));
                break;
            case MmReferenceEdgeKind.Portcullis:
                var start = p - axis * r;
                var end = p + axis * r;
                dc.DrawLine(line, start, end);
                for (int i = -2; i <= 2; i++)
                {
                    var bar = p + axis * (i * r * .46);
                    dc.DrawLine(line, bar - toward * (r * .65), bar + toward * (r * .65));
                }
                break;
            case MmReferenceEdgeKind.BashableWall:
                // Symmetric silhouette means rendering from either face looks the same.
                dc.DrawLine(line, p - axis * (r * 1.24), p - axis * (r * .48));
                dc.DrawLine(line, p - axis * (r * .48), p - toward * (r * .56));
                dc.DrawLine(line, p - toward * (r * .56), p + toward * (r * .56));
                dc.DrawLine(line, p + toward * (r * .56), p + axis * (r * .48));
                dc.DrawLine(line, p + axis * (r * .48), p + axis * (r * 1.24));
                break;
        }
    }
}
