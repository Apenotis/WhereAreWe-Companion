#nullable enable

using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;
namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private static readonly Brush[] LimestoneStippleInk = Enumerable.Range(0, 256).Select(i => Tint((byte)i,29,29,29)).ToArray();
    static readonly Brush[] GrayInk = Enumerable.Range(0, 256).Select(i => Ink((byte)i,(byte)i,(byte)i)).ToArray();
    static uint StoneHash(int a, int b, int c)
    {
        uint h = unchecked((uint)a * 0x9E3779B9u ^ (uint)b * 0x85EBCA6Bu ^ (uint)c * 0xC2B2AE35u);
        h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; return h ^ (h >> 16);
    }
    static void InkPath(DrawingContext dc, Brush? fill, Pen? edge, bool close, params Point[] points)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(points[0], fill != null, close);
            for (int i = 1; i < points.Length; i++) ctx.LineTo(points[i], true, false);
        }
        dc.DrawGeometry(fill, edge, g);
    }
    static Point Fragment(Rect b, double x, double y) => new(b.X + b.Width * x, b.Y + b.Height * y);
    private void DrawLimestoneSlab(DrawingContext dc, LevelMap map, int block, Rect r)
    {
        double slabSize = r.Width;
        int x = block % map.Width, y = block / map.Width;
        var rng = new Random((int)StoneHash(x,y,7));
        rng.Next(9);
        byte shade = (byte)(247 + StoneHash(x, y, 263) % 6);
        dc.DrawRectangle(GrayInk[shade], null, r);
        PaintFloorWeathering(dc, map, r, x, y);
        if (slabSize < 9) return;
        var joint = Stroke(Tint(192,35,35,35), Math.Clamp(slabSize * .026,.53,1.05));
        var wear = Stroke(Tint(155,43,43,43), Math.Clamp(slabSize * .016,.45,.72));
        if (floorPattern is FloorPattern.Grid or FloorPattern.Limestone)
        {
            void Joint(bool vertical, int sx, int sy, Point a, Vector axis, Vector wobble)
            {
                var j = new Random((int)StoneHash(sx,sy,vertical ? 63 : 36));
                Point At(double k, double w = 0) => a + axis*k + wobble*w;
                double n = (j.NextDouble()-.5)*slabSize*.09;
                double gap = .42 + j.NextDouble()*.24;
                InkPath(dc,null,joint,false,At(0),At(.19,-n*.35),At(gap-.05,n));
                InkPath(dc,null,joint,false,At(gap+.025,n*.8),At(.82,n*.45),At(1));
                if (j.Next(4)==0) dc.DrawLine(wear,At(.19,-n*.35),At(.23,slabSize*.13));
            }
            Joint(false,x,y,r.TopLeft,new Vector(slabSize,0),new Vector(0,1));
            Joint(true,x,y,r.TopLeft,new Vector(0,slabSize),new Vector(1,0));
            if (!map.Tiles.Contains(block+map.Width))
                Joint(false,x,y+1,r.BottomLeft,new Vector(slabSize,0),new Vector(0,1));
            if (x==map.Width-1 || !map.Tiles.Contains(block+1))
                Joint(true,x+1,y,r.TopRight,new Vector(0,slabSize),new Vector(1,0));
        }
        for (int i=0, n=rng.Next(1,5); i<n; i++)
        {
            double px=.14+rng.NextDouble()*.71, py=.13+rng.NextDouble()*.73;
            Point p=Fragment(r,px,py);
            double z=Math.Clamp(slabSize*(.011+rng.NextDouble()*.019),.33,1.07);
            if (i==0 && rng.Next(4)==0)
                InkPath(dc,null,wear,false,p,p+new Vector(slabSize*.065,-slabSize*.052),p+new Vector(slabSize*.123,-slabSize*.031));
            else dc.DrawEllipse(Tint((byte)rng.Next(56,162),36,36,36),null,p,z,z*.69);
        }
        if (rng.Next(4)==0)
        {
            double px=.18+rng.NextDouble()*.48, py=.18+rng.NextDouble()*.54;
            InkPath(dc,null,wear,false,Fragment(r,px,py),Fragment(r,px+.08,py+.033),
                Fragment(r,px+.12,py-.035),Fragment(r,px+.19,py-.024));
        }
    }


    static double UnitHash(int x, int y, int seed) => (StoneHash(x,y,seed) & 0xFFFF) / 65535.0;
    private void PaintFloorWeathering(DrawingContext dc, LevelMap map, Rect r, int x, int y)
    {
        double slabSize = r.Width;
        int seed = map.Level * 137 + 8347;
        double fX = (x + .5) / 3.8, fY = (y + .5) / 3.8;
        int gx=(int)Math.Floor(fX), gy=(int)Math.Floor(fY);
        double Smooth(double v) => v*v*(3-2*v);
        double Lerp(double a,double b,double t) => a+(b-a)*t;
        double u=Smooth(fX-gx), v=Smooth(fY-gy);
        double field = Lerp(Lerp(UnitHash(gx,gy,seed),UnitHash(gx+1,gy,seed),u),
            Lerp(UnitHash(gx,gy+1,seed),UnitHash(gx+1,gy+1,seed),u),v);
        double score = field*.65 + UnitHash(x,y,seed+7)*.35;
        int grade = score < .39 ? 0 : score < .52 ? 1 : score < .66 ? 2 : 3;
        if (grade==0 || slabSize<8) return;
        var rng=new Random((int)StoneHash(x,y,seed+31));
        double ax=.20+rng.NextDouble()*.57, ay=.19+rng.NextDouble()*.57;
        double turn=rng.NextDouble()*Math.PI;
        Point Mark(double a,double b) => Fragment(r,a,b);
        byte V(int value) => (byte)Math.Clamp(value,0,255);
        dc.PushClip(new RectangleGeometry(r));
        for (int k=0;k<(grade==3?2:1);k++)
        {
            double px=k==0?ax:Math.Clamp(ax+(rng.NextDouble()-.5)*.81,.10,.9);
            double py=k==0?ay:Math.Clamp(ay+(rng.NextDouble()-.5)*.81,.10,.9);
            double spread=(.077+grade*.052)*(k==0?1.0:.67);
            if (grade >= 2)
            {
                var blot = new Point[13];
                for(int i=0;i<blot.Length;i++)
                {
                    double a = i * (Math.PI*2/blot.Length) + turn;
                    double radius=spread*(.64+rng.NextDouble()*.61);
                    blot[i]=Mark(px+Math.Cos(a)*radius*1.17,py+Math.Sin(a)*radius*.78);
                }
                InkPath(dc,Tint(V(grade==3?36:20),38,38,38),null,true,blot);
            }
            if (slabSize >= 12)
            {
                int dots = (grade==1?7:grade==2?22:47) * (k==0?2:1)/2;
                for(int i=0;i<dots;i++)
                {
                    double angle = rng.NextDouble()*Math.PI*2;
                    double radius=spread*Math.Pow(rng.NextDouble(),.63)*1.46;
                    double xx=px+Math.Cos(angle)*radius*1.28, yy=py+Math.Sin(angle)*radius*.89;
                    double sz=Math.Clamp(slabSize*(.008+rng.NextDouble()*.020),.26,.86);
                    dc.DrawEllipse(Tint(V(48+grade*18+(int)(rng.NextDouble()*95)),30,30,30),null,Mark(xx,yy),sz,sz*.72);
                }
                if (grade>=2)
                {
                    var hatch = Stroke(Tint(V(grade==3?122:84),39,39,39),Math.Clamp(slabSize*.019,.49,.79));
                    for(int i=0;i<(grade==3?7:3);i++)
                    {
                        double t=(i-(grade==3?3:1))*.043;
                        double len=.03+rng.NextDouble()*(grade==3?.115:.065);
                        double lift=(rng.NextDouble()-.5)*.135;
                        Point p=Mark(px+t,py+lift);
                        dc.DrawLine(hatch,p,p+new Vector(slabSize*len,-slabSize*len*.66));
                    }
                }
            }
        }
        dc.Pop();
    }


    private void DrawLimestoneWalls(DrawingContext dc, int[] tiles, int width, Func<Point,Point> pixel,
        List<(int Key, Point Start, Point End)> edges, List<(Point Start, Point End)> doors, bool boundedStipple)
    {
        var floors = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (int block in tiles)
            floors.Children.Add(new RectangleGeometry(new Rect(pixel(new Point(block%width,block/width)),new Size(size,size))));
        foreach (var door in doors)
        {
            var gap=new Rect(pixel(door.Start),pixel(door.End));
            gap.Inflate(door.Start.X==door.End.X?size*.82:size*.05,door.Start.Y==door.End.Y?size*.82:size*.05);
            floors.Children.Add(new RectangleGeometry(gap));
        }
        var cast = Stroke(Tint(45,28,28,28), Math.Clamp(size*.24,1.6,7.5));
        foreach (var edge in edges)
        {
            Point a=pixel(edge.Start),b=pixel(edge.End);
            Vector t=edge.End-edge.Start, outward=new(t.Y,-t.X);
            dc.DrawLine(cast,a-outward*size*.10,b-outward*size*.10);
        }

        if (edges.Count == 0)
            return;
        // Bound the clip by the geometry rather than by the viewport: the cached
        // layer can then follow camera moves without losing stipple at the edge.
        var first = pixel(edges[0].Start);
        var extent = new Rect(first, first);
        foreach (var edge in edges)
        {
            extent.Union(pixel(edge.Start));
            extent.Union(pixel(edge.End));
        }
        extent.Inflate(size, size);
        dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(extent), floors));
        foreach (var (key, start, end) in edges)
        {
            var rng = new Random((int)StoneHash(key,188,11));
            Point a=pixel(start), b=pixel(end);
            Vector t=end-start, outwards=new(t.Y,-t.X);
            // Keep the original shadows, outlines and chips, but bound decorative density on large live maps.
            int dotLimit = boundedStipple ? Math.Clamp(8500 / edges.Count, 12, 72) : 245;
            int dotCount=Math.Clamp((int)(size*size*.21),12,dotLimit);
            for (int j=0;j<dotCount;j++)
            {
                double d=.17+.62*Math.Pow(rng.NextDouble(),1.82);
                Point p=a+t*(size*(rng.NextDouble()*1.23-.115))+outwards*(size*d);
                double radius=Math.Clamp(size*(.010+rng.NextDouble()*.021),.28,.92);
                dc.DrawEllipse(LimestoneStippleInk[(byte)(90+(1-d)*120)],null,p,radius,radius*.79);
            }
        }
        dc.Pop();

        var ink=Stroke(wallPen.Brush,
            Math.Clamp(Math.Clamp(size*.043,.75,1.58) * wallWidth / 2.5, .45, size*.16));
        var fleck=Stroke(GrayInk[76],Math.Clamp(size*.019,.49,.79));
        foreach (var (key, start, end) in edges)
        {
            var rng = new Random((int)StoneHash(key,17,28));
            Point a=pixel(start);
            Vector t=end-start, n=new(t.Y,-t.X);
            double[] divisions = size < 16 ? [0,.5,1] : [0,.27+rng.NextDouble()*.115,.62+rng.NextDouble()*.11,1];
            for(int i=1;i<divisions.Length;i++)
            {
                double l=divisions[i-1]+(i==1?0:.013), r=divisions[i]-(i==divisions.Length-1?0:.013);
                double outer=.185+rng.NextDouble()*.071, inner=-.026-rng.NextDouble()*.038;
                double cut=Math.Min(.043,(r-l)*.19);
                Point At(double u,double v) => a+(t*u+n*v)*size;
                int value = rng.Next(155,243);
                InkPath(dc,GrayInk[value],ink,true,At(l,inner+.037),At(l+cut,inner),At(r-cut,inner+.006),
                    At(r,inner+.033),At(r-.007,outer-.023),At(r-cut,outer),At(l+cut,outer-.014),At(l,outer-.049));
                if (size >= 14)
                {
                    double center=(l+r)*.5;
                    if (rng.Next(3)==0) InkPath(dc,null,fleck,false,At(center-.042,.09),At(center,.125),At(center+.034,.092));
                    else
                    {
                        dc.DrawLine(fleck,At(center-.052,.059),At(center-.011,.078));
                        dc.DrawEllipse(GrayInk[91],null,At(center+.053,.143),Math.Clamp(size*.019,.39,.66),Math.Clamp(size*.013,.30,.52));
                    }
                }
            }
        }
    }
}
