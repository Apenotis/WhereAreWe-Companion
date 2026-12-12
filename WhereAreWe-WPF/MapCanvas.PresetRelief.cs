#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // One cached material image per tone. Never generate texture pixels during zoom.
    internal bool DisablePresetRelief { get; set; }
    private bool PresetRelief => !DisablePresetRelief && Theme != 5 && floorPattern != FloorPattern.Limestone;
    private static readonly ImageBrush PresetGroundTile = ReliefTile(44,68,78,1.1);
    private static readonly ImageBrush[] PresetReferenceTiles =
    [
        ReliefTile(231,237,241,.85), ReliefTile(222,230,235,.85),
        ReliefTile(192,172,124,.95), ReliefTile(176,152,100,.95),
        ReliefTile(249,249,249,.8), ReliefTile(247,247,247,.8),
        ReliefTile(248,246,238,1.35), ReliefTile(236,232,218,1.35)
    ];

    private static Brush PresetReferenceTile(int kind, bool alternate) => PresetReferenceTiles[kind * 2 + (alternate ? 1 : 0)];
    private static readonly ImageBrush PaperReliefTile = ReliefTile(0,0,0,.72, overlay: true);
    private static readonly Brush ReliefShadow = Tint(76,15,12,10);
    private static readonly Brush ReliefHighlight = Tint(92,255,247,216);
    private static readonly Brush ArrowLight = Ink(176,247,204);
    private static readonly Brush ArrowShade = Ink(64,154,124);
    private static readonly Brush ArrowCore = Ink(113,211,167);
    private static readonly Pen ArrowEdge = RivaPartyPen(Ink(20,37,29),1.2);
    private static readonly Pen ButtonEdge = RivaPartyPen(Ink(49,33,13),.8);
    private static readonly Brush ButtonFace = Ink(205,145,62);
    private static readonly Brush ButtonGlint = Ink(255,230,147);

    private bool LoreJambControls { get; set; } = true;
    internal void SetLoreJambControls(bool enabled)
    {
        if (LoreJambControls == enabled)
            return;
        LoreJambControls = enabled;
        InvalidateVisual();
    }

    // Only a button on an actual door face is a jamb control. Separate wall fixtures
    // and older archived maps keep their original, independently selectable symbols.
    internal static bool UsesLoreJambControl(LevelMap map, DungeonEdge edge, DungeonWallFeature feature, bool enabled) =>
        enabled && map.NoteProfile == LandsOfLoreSave.Profile &&
        edge is (DungeonEdge.Door or DungeonEdge.DoorOpen) && feature == DungeonWallFeature.DoorButton;

    internal static Point DoorJambControlCenter(Point start, Point end, double panelHalfWidth, double radius)
    {
        // Canonical orientation prevents mirrored faces from moving the dot.
        if (start.X > end.X || (start.X == end.X && start.Y > end.Y))
            (start,end) = (end,start);
        Vector axis = end-start;
        double length = axis.Length;
        if (length <= 0) return start;
        axis /= length;
        double reach = panelHalfWidth + radius + 1;
        double limit = Math.Max(0,length*.5-radius);
        return (start + axis*(length*.5)) + axis*Math.Min(reach,limit)
            + (reach > limit ? new Vector(-axis.Y,axis.X)*(radius*2.7+1) : default);
    }

    private void DrawDoorJambControl(DrawingContext dc, Point start, Point end, double scale)
    {
        double length = (end-start).Length;
        double radius = (UsesLargerMapSymbols(ObjectStyle("door")) || ObjectStyle("door")==6)
            ? Math.Clamp(length*.070*Math.Sqrt(scale),1.25,7)
            : Math.Clamp(length*.082*Math.Sqrt(scale),1.25,4);
        double panelHalf = length >= 15 && ConfiguredObjectSprite("door","door") != null
            ? DoorSpriteSize(length,scale)*.50
            : length*.22*scale;
        if (ObjectStyle("button")==8 && ConfiguredObjectSprite("button","button") is {} button)
        {
            radius = Math.Clamp(length*.105*Math.Sqrt(scale),2.25,8);
            var position = DoorJambControlCenter(start,end,panelHalf,radius);
            dc.DrawImage(button,CenteredSpriteRect(position,radius*2));
            return;
        }
        var center = DoorJambControlCenter(start,end,panelHalf,radius);
        dc.DrawEllipse(ButtonFace,ButtonEdge,center,radius,radius);
        dc.DrawEllipse(ButtonGlint,null,center-new Vector(radius*.25,radius*.28),radius*.33,radius*.29);
    }

    private static ImageBrush ReliefTile(int red,int green,int blue,double amount,bool overlay = false)
    {
        const int dimension = 64;
        var pixels = new byte[dimension*dimension*4];
        for (int y=0;y<dimension;y++)
        for (int x=0;x<dimension;x++)
        {
            int edge = Math.Min(x,y), back = dimension-1-Math.Max(x,y);
            int grain = ReferenceTexture.Grain(x,y,2)/3;
            double aspect = (dimension-1-x-y)/12.0;
            double lip = (edge<4 ? (4-edge)*2.1 : 0) - (back<5 ? (5-back)*3.1 : 0);
            int delta = (int)Math.Round((grain+aspect+lip)*amount);
            int i = (y*dimension+x)*4;
            if (overlay)
            {
                pixels[i] = pixels[i+1] = pixels[i+2] = delta>0 ? (byte)255 : (byte)12;
                pixels[i+3] = (byte)Math.Clamp(Math.Abs(delta)*2,0,56);
            }
            else
            {
                pixels[i] = (byte)Math.Clamp(blue+delta,0,255);
                pixels[i+1] = (byte)Math.Clamp(green+delta,0,255);
                pixels[i+2] = (byte)Math.Clamp(red+delta,0,255);
                pixels[i+3] = 255;
            }
        }
        var image = BitmapSource.Create(dimension,dimension,96,96,PixelFormats.Bgra32,null,pixels,dimension*4);
        image.Freeze();
        var brush = new ImageBrush(image) { Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    private static ImageBrush PaperGrainAt(Point origin, double step)
    {
        var brush = PaperReliefTile.Clone();
        brush.TileMode = TileMode.Tile;
        brush.ViewportUnits = BrushMappingMode.Absolute;
        brush.Viewport = new Rect(origin.X % step,origin.Y % step,step,step);
        brush.Freeze();
        return brush;
    }

    private void DrawPresetContactShadows(DrawingContext dc, LevelMap map, int[] tiles)
    {
        // Batch contact strokes into two geometries on the cached world-ink layer.
        // Doors/openings never get shadowed; both explored sides of thick walls may.
        var shadow = new StreamGeometry();
        var highlight = new StreamGeometry();
        using (var shade = shadow.Open())
        using (var edge = highlight.Open())
        {
            double depth = Math.Clamp(size*.10,1.4,4);
            foreach (int block in tiles)
            {
                Rect tile = Bounds(block);
                for (int side=0;side<4;side++)
                {
                    if (map.Edge(block,side) != DungeonEdge.Wall) continue;
                    var (a,b,into) = side switch
                    {
                        0 => (tile.TopLeft,tile.TopRight,new Vector(0,1)),
                        1 => (tile.TopRight,tile.BottomRight,new Vector(-1,0)),
                        2 => (tile.BottomRight,tile.BottomLeft,new Vector(0,-1)),
                        _ => (tile.BottomLeft,tile.TopLeft,new Vector(1,0))
                    };
                    shade.BeginFigure(a+into*depth,false,false);
                    shade.LineTo(b+into*depth,true,false);
                    if (side is 1 or 2)
                    {
                        edge.BeginFigure(a+into*depth*1.65,false,false);
                        edge.LineTo(b+into*depth*1.65,true,false);
                    }
                }
            }
        }
        shadow.Freeze();
        highlight.Freeze();
        dc.DrawGeometry(null,Stroke(ReliefShadow,Math.Clamp(size*.14,1.5,5)),shadow);
        dc.DrawGeometry(null,Stroke(ReliefHighlight,.75),highlight);
    }

    private static readonly (Brush Bed, Brush Face, Brush Light, Brush Shade)[] ReliefMasonry =
    [
        (Ink(27,42,50),Ink(82,103,116),Ink(137,160,169),Ink(56,73,84)),
        (Ink(104,75,47),Ink(166,127,83),Ink(210,172,119),Ink(128,91,55)),
        (Ink(69,75,83),Ink(142,153,161),Ink(204,214,220),Ink(101,114,126)),
        (Ink(76,68,49),Ink(147,131,97),Ink(187,170,132),Ink(110,95,71))
    ];

    private HashSet<int> DrawReliefMasonry(DrawingContext dc, LevelMap map, int[] tiles)
    {

        int palette = Theme switch { 1=>1,3=>2,6=>3,_=>0 };
        var colors = ReliefMasonry[palette];
        var bed = new StreamGeometry { FillRule = FillRule.Nonzero };
        var face = new StreamGeometry { FillRule = FillRule.Nonzero };
        var rim = new StreamGeometry();
        var foot = new StreamGeometry();
        var covered = new HashSet<int>();
        var physical = new HashSet<(int x,int y,bool vertical)>();
        double depth = Math.Clamp(size*(palette==1?.17:.22),2.7,10);
        using (var ground = bed.Open())
        using (var blocks = face.Open())
        using (var light = rim.Open())
        using (var dark = foot.Open())
        {
            foreach (int block in tiles)
            {
                Rect tile = Bounds(block);
                for (int side=0;side<4;side++)
                {
                    if (map.Edge(block,side) != DungeonEdge.Wall) continue;
                    covered.Add(block*4+side);
                    var key = (block%map.Width+(side==1?1:0),block/map.Width+(side==2?1:0),(side&1)!=0);
                    if (!physical.Add(key)) continue;
                    var (a,b) = side switch
                    {
                        0 => (tile.TopLeft,tile.TopRight), 1 => (tile.TopRight,tile.BottomRight),
                        2 => (tile.BottomLeft,tile.BottomRight), _ => (tile.TopLeft,tile.BottomLeft)
                    };
                    var tangent=(b-a)/size;
                    var low=key.Item3 ? new Vector(1,0) : new Vector(0,1);
                    var half=low*(depth*.5);
                    ground.BeginFigure(a-half,true,true);
                    ground.PolyLineTo([b-half,b+half,a+half],true,false);
                    double seam = .36 + ((TileVariation(key.Item1+key.Item2*map.Width+(key.Item3?931:0)) & 127)/127.0)*.26;
                    double gap = Math.Clamp(size*.038,.4,1.3);
                    int segments=size>=14 ? 2 : 1;
                    for (int i=0;i<segments;i++)
                    {
                        double u=i==0 ? 0 : seam;
                        double v=i==segments-1 ? 1 : seam;
                        Point start=a+tangent*(u*size+gap*.48);
                        Point end=a+tangent*(v*size-gap*.48);
                        var chip=tangent*Math.Min(1.5,depth*.23);
                        var inset=low*Math.Min(1.4,depth*.27);
                        blocks.BeginFigure(start-half+chip,true,true);
                        blocks.PolyLineTo([end-half-chip,end-half+inset,end+half-inset,
                            end+half-chip,start+half+chip,start+half-inset,start-half+inset],true,false);
                        light.BeginFigure(start-half+chip+inset*.65,false,false);
                        light.LineTo(end-half-chip+inset*.65,true,false);
                        dark.BeginFigure(start+half+chip-inset*.7,false,false);
                        dark.LineTo(end+half-chip-inset*.7,true,false);
                    }
                }
            }
        }
        bed.Freeze(); face.Freeze(); rim.Freeze(); foot.Freeze();
        dc.DrawGeometry(colors.Bed,null,bed);
        dc.DrawGeometry(colors.Face,null,face);
        dc.DrawGeometry(null,Stroke(colors.Light,Math.Clamp(depth*.13,.5,1.2)),rim);
        dc.DrawGeometry(null,Stroke(colors.Shade,Math.Clamp(depth*.2,.75,1.6)),foot);
        return covered;
    }
    private static void DrawFacetedParty(DrawingContext dc, Point center, Vector facing, Vector cross, double size)
    {
        double s = Math.Clamp(size,12,62);
        var tip = center+facing*(s*.38);
        var heel = center-facing*(s*.12);
        var left = center-facing*(s*.29)-cross*(s*.26);
        var right = center-facing*(s*.29)+cross*(s*.26);
        var arrow = new StreamGeometry();
        using (var path = arrow.Open())
        {
            path.BeginFigure(tip,true,true);
            path.PolyLineTo([right,heel,left],true,false);
        }
        arrow.Freeze();
        var offset = new Vector(1,1.55);
        Polygon(dc,ReliefShadow,tip+offset,right+offset,heel+offset,left+offset);
        dc.DrawGeometry(ArrowCore,null,arrow);
        Polygon(dc,ArrowLight,tip,left,heel);
        Polygon(dc,ArrowShade,tip,heel,right);
        dc.DrawGeometry(null,ArrowEdge,arrow);
    }
}
