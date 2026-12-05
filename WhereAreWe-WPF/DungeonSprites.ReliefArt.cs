#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // Plates, wood grain, masonry courses and inset markings are individual vector
    // layers. The images are frozen once per preset; drawing a symbol does no work.
    private sealed record ReliefGlyph(string Material,string Accent,string AccentColor,string Marks);

    private static Dictionary<string,ReliefGlyph> ReliefGlyphs() => new()
    {
        ["door"]=new("#96836b",
            "M6,21V9 Q6,5 12,5 Q18,5 18,9V21Z","#b57a41",
            "M7,9H17 M8,8V20 M11,6V20 M14,7V20 M7,15H17 M5,19H6 M18,19H20 M15,13h1"),
        ["door-open"]=new("#96836b",
            "M7,9L12,7V18L7,21Z","#b57a41","M5,9H7 M17,9H19 M9,10V18 M10,13H11"),
        ["button"]=new("#79654c",
            "M12,6 A6,6 0 1 1 12,18 A6,6 0 1 1 12,6Z","#e2ad4e",
            "M4,8V16 M20,8V16 M9,10 Q10,8 13,8 M10,15 Q13,17 15,14"),
        ["switch"]=new("#69817d",
            "M8,6H16V12L14,15H10L8,12Z","#9ec899","M6,5H7 M17,19H18 M10,8H14 M10,18H14"),
        ["pit"]=new("#8e8070",
            "M5,9L8,7H16L19,9V16L16,18H8L5,16Z","#263341",
            "M4,7L7,5 M17,20L20,17 M7,9L10,12 M16,9L13,12 M10,15H14"),
        ["lever"]=new("#8b7765",
            "M10,16L16,6 Q17,4 19,5 L12,17Z M5,18H19V20H5Z","#c38c49","M6,18H9 M14,18H17 M16,4L18,3"),
        ["lever-neutral"]=new("#8b7765",
            "M11,6H13V17H11Z M5,18H19V20H5Z","#c38c49","M6,18H9 M15,18H18 M11,4H13"),
        ["niche"]=new("#a39173",
            "M7,18V9 Q7,6 12,6 Q17,6 17,9V18Z","#2b2830","M4,12H7 M17,12H20 M5,18H19 M8,16H15"),
        ["inscription"]=new("#a2a3a0",
            "M6,6H18V18H6Z","#c5c6b5","M8,8H15 M8,11H17 M8,14H13 M8,17H15 M17,3L19,6"),
        ["grate"]=new("#7c8790",
            "M6,5H18V19H6Z","#273b47","M8,6V18 M12,6V18 M16,6V18 M6,9H18 M6,15H18"),
        ["stoneportal"]=new("#80758e",
            "M6,19V11L8,8L10,5H14L17,8L18,11V19Z","#454578","M4,11H6 M18,11H20 M6,7L8,9 M16,9L18,7 M10,13L12,11L14,13L12,16Z"),
        ["stairs-up"]=new("#9c8b6e",
            "M2,19H7V14H12V9H17V4H22V6H19V11H14V16H9V21H2Z","#c9b692",
            "M4,19H6 M9,14H11 M14,9H16 M18,5H21 M4,12L4,6L1.7,8 M4,6L6.3,8"),
        ["stairs-down"]=new("#887762",
            "M2,5H7V10H12V15H17V20H22V22H15V17H10V12H5V7H2Z","#baaa8c",
            "M2.5,6H5 M7.5,11H10 M12.5,16H15 M20,5V12L17.7,9.7 M20,12L22.3,9.7"),
        ["plate"]=new("#9a8b76",
            "M12,5L19,9L12,14L5,9Z M12,16L19,12V15L12,19Z","#c1a77f",
            "M4,12L11,17 M8,9L12,7L16,9L12,11Z"),
        ["teleporter"]=new("#687c9d",
            "M12,6L16,8L18,12L16,16L12,18L8,16L6,12L8,8Z","#314574",
            "M9,12L12,9L15,12L12,15Z M12,3V5 M12,19V21 M3,12H5 M19,12H21"),
        ["forcewall"]=new("#657d8a",
            "M6,7H18V18H6Z","#375d87","M7,16L11,11L13,14L17,9 M9,17L15,17 M8,8H10"),
        ["chest"]=new("#91542d",
            "M5,8H19V10H5Z M5,12H19V14H5Z M7,6H9V19H7Z M15,6H17V19H15Z M10,12H14V17H10Z","#d9a747",
            "M6,15H9 M15,15H19 M6,18H9 M15,18H18 M12,14V15"),
        ["crystal"]=new("#62abda",
            "M12,2L9,9L8,20L4,14L7,7Z M13,3L17,7L20,14L16,20L15,9Z","#316b9e",
            "M12,3L11,10L12,19 M7,8L10,10 M14,10L17,8 M9,13L12,15L15,13"),
        ["lore-merchant"]=new("#9a6942",
            "M2,9L5,3H19L22,9V11Q19,14 17,11Q15,14 12,11Q9,14 7,11Q5,14 2,11Z","#bb6952",
            "M6,18H18 M8,4L7,10 M12,4V10 M16,4L17,10 M9,16H11 M14,16H16"),
        ["lore-person"]=new("#d5a873",
            "M4,18Q6,14 10,14L12,17L14,14Q18,14 20,18V21H4Z","#8c6553","M9,6 Q10,5 12,5 M7,18H9 M15,18H17 M12,17V20"),
        ["lore-fountain"]=new("#8ca3a9",
            "M4,13Q12,10 20,13Q12,18 4,13Z","#56aacc","M12,12V3 M7,10Q7,5 12,5Q17,5 17,10 M7,14 Q12,16 17,14")
    };

    private static Sprite PlaceSilhouette(int preset,string key,Sprite sprite)
    {
        string? outline = (key,preset) switch
        {
            ("lore-person",1) => "M2,21L4,17L7,13L6,7L9,3L15,2L19,7L17,13L21,17L22,21Z",
            ("lore-person",3) => "M9,2H15L17,6V10L15,12L20,15L22,21H2L4,15L9,12L7,10V6Z",
            ("lore-person",6) => "M2,21L3,17L7,16L8,11L6,7L9,5L12,1L16,5L18,7L16,12L18,16L21,17L22,21Z",
            ("lore-fountain",1) => "M2,11Q12,8 22,11L18,17H15V20H19V22H5V20H9V17H6Z",
            ("lore-fountain",3) => "M3,10H21L19,16L15,18V20L18,22H6L9,20V18L5,16Z",
            ("lore-fountain",6) => "M2,12L5,10L17,9L22,12L20,17L15,19L16,22H7L8,19L4,17Z",
            _=>null
        };
        return outline==null?sprite:sprite with { Outline=outline };
    }

    private static ImageSource BuildReliefArt(ReliefGlyph art,Sprite variant,Finish style)
    {
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            // Keep each preset's individually recognizable silhouette and engrave
            // common material details inside it; this is not a color-only variant.
            var shape=FrozenGeometry(variant.Outline);
            dc.PushTransform(new TranslateTransform(.65,1.05));
            dc.DrawGeometry(style.Edge,Pen(style.Edge,.8),shape);
            dc.Pop();
            dc.DrawGeometry(Shade(art.Material,style),Pen(style.Edge,1.65),shape);
            dc.PushClip(shape);
            if(art.Accent.Length>0)
                dc.DrawGeometry(Shade(art.AccentColor,style),Pen(style.Edge,.46),FrozenGeometry(art.Accent));
            if(variant.Fill.Length>0)
                dc.DrawGeometry(null,Pen(style.Shine,.62),FrozenGeometry(variant.Fill));
            if(art.Marks.Length>0)
            {
                var marks=FrozenGeometry(art.Marks);
                dc.DrawGeometry(null,Pen(style.Edge,1.30),marks);
                dc.DrawGeometry(null,Pen(style.Shine,.62),marks);
            }
            if(variant.Detail.Length>0)
                dc.DrawGeometry(null,Pen(style.Shine,.85),FrozenGeometry(variant.Detail));
            dc.Pop();
        }
        group.Freeze();
        var image=new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static Brush Shade(string material,Finish style)
    {
        Color basis=(Color)ColorConverter.ConvertFromString(material);
        double n=style.Mix*.51;
        byte Tone(byte a,byte b,int delta)=>(byte)Math.Clamp(Math.Round(a+(b-a)*n+delta),0,255);
        Color Shift(int light)=>Color.FromRgb(Tone(basis.R,style.Tint.R,light),
            Tone(basis.G,style.Tint.G,light),Tone(basis.B,style.Tint.B,light));
        var brush=new LinearGradientBrush
        {
            StartPoint=new Point(.18,0), EndPoint=new Point(.82,1),
            GradientStops=[new(Shift(46),0),new(Shift(13),.35),new(Shift(-10),.62),new(Shift(-62),1)]
        };
        brush.Freeze();
        return brush;
    }
}
