#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal enum ThorwalGround { None, HouseBlock, Water, Grass }

public sealed partial class MapCanvas
{
    internal bool ThorwalCityPlan { get; set; }
    internal bool ThorwalAtlasPreview { get; set; }
    internal bool ThorwalAtlasPaving { get; set; }
    internal static bool SupportsThorwalCityPlan(LevelMap? map) =>
        map is { Level:1, NoteProfile:SchicksalsklingeDosLive.Profile, ThorwalBuildings:not null, Tiles.Count:>0 };
    internal bool UsesThorwalCityPlan(LevelMap map) => ThorwalCityPlan && SupportsThorwalCityPlan(map);

    // Each native market ID has several usable cells. Show one pictogram
    // near the centre of its explored cells, never on a hidden cell.
    internal static HashSet<int> ThorwalMarketAnchors(LevelMap map)
    {
        var anchors=new HashSet<int>();
        foreach(var market in map.ThorwalMarketSites.Where(p=>map.Tiles.Contains(p.Key)).GroupBy(p=>p.Value))
        {
            var cells=market.Select(p=>p.Key).ToArray();
            double x=cells.Average(p=>p%map.Width),y=cells.Average(p=>p/map.Width);
            anchors.Add(cells.OrderBy(p=>Math.Pow(p%map.Width-x,2)+Math.Pow(p/map.Width-y,2)).ThenBy(p=>p).First());
        }
        return anchors;
    }

    private static readonly Brush ThorwalFog=Ink(25,34,41);
    private static readonly Brush ThorwalAtlasFog=Ink(31,47,54);
    private static readonly Brush ThorwalPavedExterior=BuildThorwalExterior();
    private static Brush BuildThorwalExterior()
    {
        var paper=new RadialGradientBrush(Color.FromRgb(50,60,61),Color.FromRgb(31,40,43))
            {Center=new Point(.50,.46),GradientOrigin=new Point(.50,.46),RadiusX=.76,RadiusY=.83};
        paper.Freeze();
        return paper;
    }
    private static readonly Brush ThorwalPavedEdge=Ink(130,118,92);
    private static readonly Brush ThorwalHouseBlock=Ink(119,107,99);
    private static readonly Brush ThorwalBlockInk=Ink(132,119,108);
    private static readonly Brush ThorwalWater=Ink(69,118,153);
    private static readonly Brush ThorwalWaveInk=Ink(106,155,182);
    private static readonly Brush ThorwalGrass=Ink(151,168,122);
    private static readonly Brush ThorwalGrassInk=Ink(132,154,107);
    private static readonly DrawingGroup ThorwalRoadStones=BuildThorwalPavers(false);
    private static readonly DrawingGroup ThorwalSquareStones=BuildThorwalPavers(true);
    private static readonly Brush ThorwalAtlasLanes=Ink(222,207,172);
    private static readonly Brush ThorwalAtlasOpen=Ink(174,184,180);
    private static readonly Brush ThorwalAtlasMarket=Ink(233,196,139);
    private static readonly Brush ThorwalAtlasCourt=Ink(170,157,138);
    private static readonly Brush ThorwalAtlasGrain=Ink(152,165,164);

    // Purely cartographic distinction: a three-by-three open patch gets a
    // quieter fill. It is not a terrain type or an assertion about buildings.
    // Consider the explored map, not the current viewport or hidden tiles.
    internal static HashSet<int> ThorwalBroadGround(LevelMap map)
    {
        bool Plain(int tile)=>map.Tiles.Contains(tile) && !map.ThorwalMarketSites.ContainsKey(tile) &&
            map.ThorwalBuildings?.ContainsKey(tile)!=true && !map.Markers.ContainsKey(tile);
        var ground=new HashSet<int>();
        foreach(int tile in map.Tiles)
        {
            int x=tile%map.Width,y=tile/map.Width;
            if(x<1 || x>=map.Width-1 || y<1 || y>=map.Height-1)continue;
            if(!Plain(tile) || !Plain(tile-1) || !Plain(tile+1))continue;
            int up=tile-map.Width,down=tile+map.Width;
            if(Plain(up-1) && Plain(up) && Plain(up+1) && Plain(down-1) && Plain(down) && Plain(down+1))
                ground.Add(tile);
        }
        return ground;
    }
    private static readonly Brush ThorwalPaving=Ink(213,190,147);
    private static readonly Brush ThorwalMarketPaving=Ink(231,207,160);
    private static readonly Brush ThorwalPaver=Ink(208,181,137);
    private static readonly Brush ThorwalFront=Ink(130,100,72);
    private static readonly Brush ThorwalRoof=Ink(130,70,53);
    private static readonly Brush ThorwalRoofLit=Ink(171,96,68);
    private static readonly Brush ThorwalRoofRim=Ink(81,54,49);
    private static readonly Brush ThorwalRoofRidge=Ink(210,144,102);

    private void DrawThorwalCityFloor(DrawingContext dc,LevelMap map,int[] visibleTiles)
    {
        // Stitch explored runs without drawing grid lines or inventing streets,
        // footprints, or masonry along the edge of the native exploration.
        var explored=RivaCorridorShape(map.Width,visibleTiles,Bounds);
        dc.DrawGeometry(ThorwalAtlasPreview ? ThorwalAtlasLanes : ThorwalPaving,null,explored);
        bool paved=ThorwalAtlasPreview && ThorwalAtlasPaving;
        if(paved && size>=13)dc.DrawGeometry(ThorwalStoneBrush(ThorwalRoadStones),null,explored);
        if(paved)
            DrawThorwalNativeTerrain(dc,map);
        else if(ThorwalAtlasPreview)
            DrawAtlasGround(dc,map,visibleTiles);
        var markets=visibleTiles.Where(tile=>map.Markers.GetValueOrDefault(tile)=="Ma").ToArray();
        if(markets.Length>0)
        {
            var square=RivaCorridorShape(map.Width,markets,Bounds);
            dc.DrawGeometry(ThorwalAtlasPreview ? ThorwalAtlasMarket : ThorwalMarketPaving,null,square);
            if(paved && size>=13)dc.DrawGeometry(ThorwalStoneBrush(ThorwalSquareStones),null,square);
        }
        if(!paved && size>=24)
            foreach(int tile in markets)
            {
                var b=Bounds(tile);
                double step=b.Width/5, grain=Math.Min(1.2,b.Width*.014);
                for(int y=1;y<5;y++)
                    for(int x=1;x<5;x++)
                        dc.DrawEllipse(ThorwalPaver,null,new Point(b.X+(x+(y%2)*.28)*step,b.Y+y*step),grain,grain);
            }
        if(paved)DrawThorwalAtlasEdges(dc,map,visibleTiles);
        foreach(int tile in visibleTiles)
            if(map.ThorwalBuildings!.ContainsKey(tile))
            {
                var cell=Bounds(tile);
                if(ThorwalAtlasPreview)
                {
                    var yard=cell;
                    yard.Inflate(-cell.Width*.025,-cell.Height*.025);
                    dc.DrawRoundedRectangle(ThorwalAtlasCourt,null,yard,cell.Width*.11,cell.Height*.11);
                }
                DrawThorwalRoof(dc,cell);
            }
    }

    private void DrawThorwalNativeTerrain(DrawingContext dc,LevelMap map)
    {
        foreach(var group in map.ThorwalTerrain.GroupBy(pair=>pair.Value))
        {
            var cells=group.Select(pair=>pair.Key).ToArray();
            var shape=RivaCorridorShape(map.Width,cells,Bounds);
            var (baseInk,detailInk)=group.Key switch
            {
                ThorwalGround.Water=>(ThorwalWater,ThorwalWaveInk),
                ThorwalGround.Grass=>(ThorwalGrass,ThorwalGrassInk),
                _=>(ThorwalHouseBlock,ThorwalBlockInk)
            };
            dc.DrawGeometry(baseInk,null,shape);
            if(size<19)continue;
            var pen=Stroke(detailInk,Math.Min(1.15,size*.028));
            foreach(int tile in cells)
            {
                var cell=Bounds(tile);
                double x=cell.X+size*((tile%3)*.10+.18),y=cell.Y+size*((tile%5)*.11+.28);
                double dx=size*(group.Key==ThorwalGround.Water?.29:.12);
                double dy=group.Key==ThorwalGround.Grass?-size*.075:0;
                dc.DrawLine(pen,new Point(x,y),new Point(x+dx,y+dy));
                if(group.Key==ThorwalGround.Water)
                    dc.DrawLine(pen,new Point(x+size*.22,y+size*.13),new Point(x+size*.42,y+size*.13));
            }
        }
    }

    private static DrawingGroup BuildThorwalPavers(bool square)
    {
        var art=new DrawingGroup();
        using(var dc=art.Open())
        {
            dc.DrawRectangle(square ? Ink(215,182,132) : Ink(201,184,147),null,new Rect(0,0,96,96));
            Brush[] stones=square ? [Ink(231,202,157),Ink(223,191,145),Ink(230,197,148),Ink(218,187,145)]
                : [Ink(220,205,172),Ink(215,200,166),Ink(222,207,173),Ink(218,202,167)];
            var clip=new RectangleGeometry(new Rect(0,0,96,96));
            dc.PushClip(clip);
            const int count=6;
            double h=96d/count,w=square?24:32;
            for(int y=0;y<count;y++)
                for(int x=-1;x<=96/w;x++)
                {
                    var r=new Rect(x*w+(y%2)*w*.5+1,y*h+.9,w-1.6,h-1.45);
                    int color=((x+3)*11+y*7+(y/2)*(x+2))&3;
                    dc.DrawRoundedRectangle(stones[color],null,r,1.9,1.9);
                }
            dc.Pop();
        }
        art.Freeze();
        return art;
    }

    private DrawingBrush ThorwalStoneBrush(DrawingGroup art)
    {
        var anchor=Bounds(0).TopLeft;
        var brush=new DrawingBrush(art)
        {
            ViewportUnits=BrushMappingMode.Absolute, Viewport=new Rect(anchor.X,anchor.Y,size,size),
            TileMode=TileMode.Tile
        };
        brush.Freeze();
        return brush;
    }

    // Only the two-dimensional edge of known ground: no wall height and no
    // extra cells. Offscreen explored neighbours do not become false borders.
    internal static int ThorwalAtlasEdgeMask(LevelMap map,int tile)
    {
        int x=tile%map.Width,y=tile/map.Width;
        return (y==0 || !map.Tiles.Contains(tile-map.Width) ? 1 : 0) |
            (x==map.Width-1 || !map.Tiles.Contains(tile+1) ? 2 : 0) |
            (y==map.Height-1 || !map.Tiles.Contains(tile+map.Width) ? 4 : 0) |
            (x==0 || !map.Tiles.Contains(tile-1) ? 8 : 0);
    }

    private void DrawThorwalAtlasEdges(DrawingContext dc,LevelMap map,int[] tiles)
    {
        double line=Math.Clamp(size*.035,.6,1.45),offset=line*.55;
        var pen=Stroke(ThorwalPavedEdge,line);
        foreach(int tile in tiles)
        {
            int edge=ThorwalAtlasEdgeMask(map,tile);
            if(edge==0)continue;
            var b=Bounds(tile);
            if((edge&1)!=0)dc.DrawLine(pen,new Point(b.Left,b.Top+offset),new Point(b.Right,b.Top+offset));
            if((edge&2)!=0)dc.DrawLine(pen,new Point(b.Right-offset,b.Top),new Point(b.Right-offset,b.Bottom));
            if((edge&4)!=0)dc.DrawLine(pen,new Point(b.Left,b.Bottom-offset),new Point(b.Right,b.Bottom-offset));
            if((edge&8)!=0)dc.DrawLine(pen,new Point(b.Left+offset,b.Top),new Point(b.Left+offset,b.Bottom));
        }
    }

    private void DrawAtlasGround(DrawingContext dc,LevelMap map,int[] visibleTiles)
    {
        var broad=ThorwalBroadGround(map);
        if(broad.Count==0)return;
        var open=visibleTiles.Where(broad.Contains).ToArray();
        if(open.Length==0)return;
        var shape=RivaCorridorShape(map.Width,open,Bounds);
        dc.DrawGeometry(ThorwalAtlasOpen,null,shape);
        if(size<22)return;
        // A sparse crosshatch gives open ground a different texture from the
        // market pavers. Keep it clipped to visible, qualifying cells.
        var grain=Stroke(ThorwalAtlasGrain,Math.Min(1.0,size*.025));
        foreach(int tile in open)
        {
            var b=Bounds(tile);
            for(int i=1;i<=2;i++)
            {
                double x=b.X+b.Width*(i==1?.24:.65);
                double y=b.Y+b.Height*((tile+i)%3*.22+.26);
                dc.DrawLine(grain,new Point(x,y),new Point(x+b.Width*.10,y-b.Height*.08));
            }
        }
    }

    private static void DrawThorwalRoof(DrawingContext dc,Rect cell)
    {
        var b=cell;
        b.Inflate(-cell.Width*.075,-cell.Height*.11);
        var eaves=b;
        eaves.Inflate(-b.Width*.05,0);
        dc.DrawRectangle(ThorwalFront,null,eaves);
        var roof=new Rect(b.X,b.Y,b.Width,b.Height*.90);
        double line=Math.Min(cell.Width*.06,1.6);
        dc.DrawRectangle(ThorwalRoof,Stroke(ThorwalRoofRim,line),roof);
        var left=new Point(roof.Left+roof.Width*.22,roof.Top+roof.Height*.44);
        var right=new Point(roof.Right-roof.Width*.22,left.Y);
        var facet=new StreamGeometry();
        using(var path=facet.Open())
        {
            path.BeginFigure(roof.TopLeft,true,true);
            path.LineTo(left,false,false);
            path.LineTo(right,false,false);
            path.LineTo(roof.TopRight,false,false);
        }
        facet.Freeze();
        dc.DrawGeometry(ThorwalRoofLit,null,facet);
        if(cell.Width>=11)dc.DrawLine(Stroke(ThorwalRoofRidge,line),left,right);
    }
}
