#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal bool RivaSchematic { get; set; }
    private static readonly Brush RivaPaperFloor = Ink(218,201,158);

    // Riva uses fractional movement over a fine collision map. Its cells are
    // sampling units, not dungeon tiles; render explored runs as one solid silhouette.
    internal static StreamGeometry RivaCorridorShape(int width, IEnumerable<int> visibleTiles,
        Func<int,Rect> bounds)
    {
        var ordered=visibleTiles.Order().ToArray();
        var result=new StreamGeometry { FillRule=FillRule.Nonzero };
        using(var path=result.Open())
        {
            for(int i=0;i<ordered.Length;)
            {
                int first=ordered[i],last=first;
                i++;
                while(i<ordered.Length && ordered[i]==last+1 && ordered[i]/width==first/width)
                    last=ordered[i++];
                var left=bounds(first);
                var right=bounds(last);
                path.BeginFigure(left.TopLeft,true,true);
                path.LineTo(right.TopRight,false,false);
                path.LineTo(right.BottomRight,false,false);
                path.LineTo(left.BottomLeft,false,false);
            }
        }
        result.Freeze();
        return result;
    }

    private void DrawRivaSchematicFloor(DrawingContext dc,LevelMap map,int[] visibleTiles)
    {
        dc.DrawGeometry(Parchment ? RivaPaperFloor : Ground,null,RivaCorridorShape(map.Width,visibleTiles,Bounds));
        // A faint frontier is not a wall. Real collision edges are drawn by the
        // normal wall renderer, and the original fog still decides what is visible.
        var outline=Stroke(Parchment ? Tint(100,103,84,54) : Tint(145,112,150,164),
            Math.Clamp(size*.035,.65,1.35));
        foreach(int tile in visibleTiles)
        {
            int x=tile%map.Width,y=tile/map.Width;
            var bounds=Bounds(tile);
            void Frontier(bool hasNeighbor,int neighbor,int side,Point start,Point end)
            {
                if(hasNeighbor && !map.Tiles.Contains(neighbor) && map.Edge(tile,side)!=DungeonEdge.Wall)
                    dc.DrawLine(outline,start,end);
            }
            Frontier(y>0,tile-map.Width,0,bounds.TopLeft,bounds.TopRight);
            Frontier(x+1<map.Width,tile+1,1,bounds.TopRight,bounds.BottomRight);
            Frontier(y+1<map.Height,tile+map.Width,2,bounds.BottomRight,bounds.BottomLeft);
            Frontier(x>0,tile-1,3,bounds.BottomLeft,bounds.TopLeft);
        }
    }
}
