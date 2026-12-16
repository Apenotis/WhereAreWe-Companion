#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal bool UsesSandstoneWalls => !DisablePresetRelief &&
        (wallPattern==WallPattern.SandstoneRelief || (Theme==6 && !manualWallPattern));
    internal bool UsesSandstoneFloor => !DisablePresetRelief && floorPattern==FloorPattern.SandstoneSlabs;
    private bool UsesSandstoneIcons => !DisablePresetRelief && Theme==6;
    private Geometry? SandstoneWallClip(LevelMap map,int block,Rect bounds) =>
        UsesSandstoneWalls && size>=10 ? ReferenceFloorClip(map,block,bounds) : null;
    private double DoorSpriteSize(double tileSize,double scale) => DoorSpriteExtent(tileSize,scale,ObjectStyle("door"));
    private static bool UsesLargerMapSymbols(int? style) => style is 3 or 5 or 7 or 9 or 11 or 12 or DungeonSprites.ChiseledBronze;
    internal static double DoorSpriteExtent(double tileSize,double scale,int? style)
    {
        var (native, limit) = style switch
        {
            6 or 8 => (Math.Clamp(tileSize * .70, 10, 52), tileSize * .86),
            _ when UsesLargerMapSymbols(style) =>
                (Math.Clamp(tileSize * .56, 12, 52), tileSize * .78),
            null or 0 or 1 => (Math.Clamp(tileSize * .60, 10, 38), tileSize * .78),
            _ => (Math.Clamp(tileSize * .56, 10, 20), tileSize * .78)
        };
        return BoundedSymbolExtent(native, limit, scale);
    }

    private static double BoundedSymbolExtent(double native, double limit, double scale)
    {
        // Keep clearance for adjacent cells and jambs, without reaching a flat
        // cap halfway through the slider. Reserve headroom even at tiny zooms.
        double standard = Math.Min(native, limit * .85);
        if (scale <= 1) return standard * scale;
        double fraction = (scale - 1) / (MapSymbolSize.Maximum / 100.0 - 1);
        return standard + (limit - standard) * fraction * (1.5 - .5 * fraction);
    }

    private void DrawReferenceAssetFloor(DrawingContext dc,LevelMap map,int[] tiles)
    {
        var art=ReferenceMapAssets.For(6);
        // Full slabs include original grout, including bright chipped pixels
        // at the edges. Keep that trim under the actual stones at walls.
        foreach(int block in tiles)
        {
            var tile=Bounds(block);
            var clip=SandstoneWallClip(map,block,tile);
            if(clip!=null)dc.PushClip(clip);
            dc.DrawRectangle(art.Floors[(int)(TileVariation(block)%(uint)art.Floors.Length)],null,tile);
            if(clip!=null)dc.Pop();
        }
    }

    internal static int ReferenceFloorBoundary(LevelMap map,int block)
    {
        int mask=0,w=map.Width,x=block%w;
        for(int side=0;side<4;side++)
            if(map.Edge(block,side)==DungeonEdge.Wall)mask|=1<<side;
        // A re-entrant corner is where an east-west wall and a north-south
        // wall meet diagonally in an otherwise open tile. Trim a tiny piece
        // beneath their join, not a strip across the doorway.
        if(x>0) { Corner(4,-w,-1,1|8); Corner(7,w,-1,4|8); }
        if(x+1<w) { Corner(5,-w,1,1|2); Corner(6,w,1,4|2); }
        return mask;

        void Corner(int corner,int y,int dx,int sides)
        {
            if((mask&sides)==0 && map.Tiles.Contains(block+y) &&
                map.Tiles.Contains(block+dx) && !map.Tiles.Contains(block+y+dx))
                mask|=1<<corner;
        }
    }

    private Geometry? ReferenceFloorClip(LevelMap map,int block,Rect tile)
    {
        int mask=ReferenceFloorBoundary(map,block)&15;
        if(mask==0)return null;
        double edge=size*.15;
        double x0=tile.Left+((mask&8)!=0?edge:0), x1=tile.Right-((mask&2)!=0?edge:0);
        double y0=tile.Top+((mask&1)!=0?edge:0), y1=tile.Bottom-((mask&4)!=0?edge:0);
        var clip=new RectangleGeometry(new Rect(new Point(x0,y0),new Point(x1,y1)));
        clip.Freeze();
        return clip;
    }
    private static readonly byte[] ReferenceShadowStrength=[182,133,111,162];
    private const double ReferenceShadowReach=.60, ReferenceShadowTail=.58;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, BitmapSource> ReferenceShadowMasks = new();

    internal static double ReferenceShadowOpacity(int mask,double u,double v)
    {
        double opacity=0;
        for(int side=0;side<4;side++)
        {
            double inward=side switch {0=>v,1=>1-u,2=>1-v,_=>u};
            double d=inward/ReferenceShadowReach;
            if(d>=1)continue;
            double extent=double.PositiveInfinity;
            if((mask&(1<<side))!=0)extent=d;
            else
            {
                double tangent=(side&1)!=0?v:u;
                if((mask&(1<<(4+side*2)))!=0)
                    extent=Math.Sqrt(d*d+Math.Pow(tangent/ReferenceShadowTail,2));
                if((mask&(1<<(5+side*2)))!=0)
                    extent=Math.Min(extent,Math.Sqrt(d*d+Math.Pow((1-tangent)/ReferenceShadowTail,2)));
            }
            double darkness=extent switch
            {
                <=.38=>1-.12*extent/.38,
                <=.63=>.88-.43*(extent-.38)/.25,
                <1=>.45*(1-extent)/.37,
                _=>0
            };
            // These are estimates of the same ambient/contact shadow, not
            // independent layers. Compositing them twice makes corridor bends
            // look like black tiles; the nearest/strongest shadow wins.
            opacity=Math.Max(opacity,ReferenceShadowStrength[side]*darkness);
        }
        // Shade under the tiny diagonal overhang, without cutting a hole
        // in the walkable corner. The effect never stacks with a wall.
        for(int corner=0;corner<4;corner++)
        {
            if((mask&(1<<(12+corner)))==0)continue;
            double x=(corner is 1 or 2)?1-u:u;
            double y=(corner is 2 or 3)?1-v:v;
            double t=Math.Max(0,1-Math.Sqrt(x*x+y*y)/.29);
            opacity=Math.Max(opacity,142*t*t);
        }
        return opacity;
    }

    private static BitmapSource BuildReferenceShadowMask(int mask)
    {
        const int n=64;
        var pixels=new byte[n*n*4];
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            int p=(y*n+x)*4;
            pixels[p]=8;pixels[p+1]=16;pixels[p+2]=27;
            pixels[p+3]=(byte)Math.Round(ReferenceShadowOpacity(mask,(x+.5)/n,(y+.5)/n));
        }
        var image=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,pixels,n*4);
        image.Freeze();
        return image;
    }

    private void DrawReferenceAssetShadows(DrawingContext dc,LevelMap map,int[] tiles)
    {
        foreach(int block in tiles)
        {
            int mask=(ReferenceFloorBoundary(map,block)&240)<<8,column=block%map.Width;
            for(int side=0;side<4;side++)
            {
                if(map.Edge(block,side)==DungeonEdge.Wall)
                {
                    mask|=1<<side;
                    continue;
                }
                bool vertical=(side&1)!=0;
                int step=vertical?map.Width:1;
                if((vertical||column>0) && map.Tiles.Contains(block-step) &&
                    map.Edge(block-step,side)==DungeonEdge.Wall)
                    mask|=1<<(4+side*2);
                if((vertical||column+1<map.Width) && map.Tiles.Contains(block+step) &&
                    map.Edge(block+step,side)==DungeonEdge.Wall)
                    mask|=1<<(5+side*2);
            }
            if(mask!=0)
            {
                var tile=Bounds(block);
                var clip=SandstoneWallClip(map,block,tile);
                if(clip!=null)dc.PushClip(clip);
                dc.DrawImage(ReferenceShadowMasks.GetOrAdd(mask,BuildReferenceShadowMask),tile);
                if(clip!=null)dc.Pop();
            }
        }
    }
    // At a bend, the horizontal strip remains the foundation. The adjoining
    // vertical strip keeps only its half of the overlap, so the existing stone
    // textures meet diagonally with no new texture or square cap at the join.
    internal static Point[] SandstoneOverlap(Point joint,int horizontalDirection,int verticalDirection,double half) =>
        [joint,joint+new Vector(horizontalDirection*half,0),
         joint+new Vector(horizontalDirection*half,verticalDirection*half)];

    private HashSet<int> DrawReferenceAssetMasonry(DrawingContext dc,LevelMap map,int[] tiles)
    {
        var art=ReferenceMapAssets.For(6);
        var covered=new HashSet<int>();
        var physical=new HashSet<(int x,int y,bool vertical)>();
        double depth=size*.50, half=depth*.5;
        foreach(int block in tiles)
            for(int side=0;side<4;side++)
            {
                if(map.Edge(block,side)!=DungeonEdge.Wall)continue;
                covered.Add(block*4+side);
                physical.Add((block%map.Width+(side==1?1:0),block/map.Width+(side==2?1:0),(side&1)!=0));
            }
        var zero=Bounds(0).TopLeft;
        foreach(var (x,y,vertical) in physical.OrderBy(edge=>edge.vertical))
        {
            var a=new Point(zero.X+x*size,zero.Y+y*size);
            var variants=vertical?art.Columns:art.Walls;
            var seed=TileVariation(x+y*(map.Width+1)+(vertical?931:0));
            var sprite=variants[(int)(seed%(uint)variants.Length)];
            if(!vertical)
            {
                dc.DrawRectangle(art.Mortar,null,new Rect(a.X,a.Y-depth*.28,size,depth*.62));
                dc.DrawImage(sprite,new Rect(a.X-.45,a.Y-half,size+.9,depth));
                continue;
            }

            var bounds=new Rect(a.X-half,a.Y,depth,size);
            bool joined=false;
            var clip=new StreamGeometry { FillRule=FillRule.EvenOdd };
            using(var path=clip.Open())
            {
                path.BeginFigure(bounds.TopLeft,true,true);
                path.LineTo(bounds.TopRight,false,false);
                path.LineTo(bounds.BottomRight,false,false);
                path.LineTo(bounds.BottomLeft,false,false);
                for(int end=0;end<=1;end++)
                    foreach(int h in new[]{-1,1})
                    {
                        if(!physical.Contains((x+(h<0?-1:0),y+end,false)))continue;
                        var cut=SandstoneOverlap(new Point(a.X,a.Y+end*size),h,end==0?1:-1,half);
                        path.BeginFigure(cut[0],true,true);
                        path.LineTo(cut[1],false,false);
                        path.LineTo(cut[2],false,false);
                        joined=true;
                    }
            }
            if(joined){clip.Freeze();dc.PushClip(clip);}
            dc.DrawRectangle(art.Mortar,null,new Rect(a.X-depth*.28,a.Y,depth*.62,size));
            dc.DrawImage(sprite,bounds);
            if(joined)dc.Pop();
        }
        return covered;
    }

    private static void DrawReferenceAssetArrow(DrawingContext dc,Point center,Vector facing,double size,int theme)
    {
        double heading=Math.Atan2(facing.X,-facing.Y)*180/Math.PI-(theme==12?90:0);
        double height=Math.Clamp(size*.89,12,56),width=height*44/48;
        dc.PushTransform(new RotateTransform(heading,center.X,center.Y));
        dc.DrawImage(theme==8 ? ReferenceMapAssets.Original("quill-arrow") :
            theme==11 ? ReferenceMapAssets.Original("chalk-arrow") :
            theme==12 ? ReferenceMapAssets.Original("obsidian-arrow") : ReferenceMapAssets.Arrow,new Rect(center.X-width*.5,center.Y-height*.5,width,height));
        dc.Pop();
    }
}
