#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // Raised, antiqued silver with an incised dark center, like the straight
    // walls and capstones in the Silver Relief reference. Crystal and magic
    // keep their recognizable accents rather than turning uniformly gray.
    private static ImageSource BuildSilverVaultIcon(string key,Sprite variant,bool quill = false)
    {
        (string outline,string inset,string cuts) = key switch
        {
            "door" => ("M3,22V11C3,5 7,2 12,2C17,2 21,5 21,11V22Z",
                "M6,20V11C6,7 8.5,5 12,5C15.5,5 18,7 18,11V20Z",
                "M8,9V19 M11,6V19 M14,7V19 M16,12H17 M5,20H19"),
            "door-open" => ("M3,22V11C3,5 7,2 12,2C17,2 21,5 21,11V22H17V11C17,7.5 15,6 12,6C9,6 7,7.5 7,11V22Z M7,11L12,8V19L7,22Z",
                "", "M5,12V20 M19,12V20 M9,12V18"),
            "chest" => ("M2,9L5,5H19L22,9V19L20,21H4L2,19Z",
                "M5,12H19V18H5Z", "M3,10H21 M7,6V19 M17,6V19 M10,11H14V16H10Z M12,13V15"),
            "stairs-up" => ("M2,2H22V22H2Z","M4,4H20V20H4Z","M5,18H19 M5,14H19 M5,10H19 M5,6H19 M9,11L12,8L15,11"),
            "stairs-down" => ("M2,2H22V22H2Z","M4,4H20V20H4Z","M5,18H19 M5,14H19 M5,10H19 M5,6H19 M9,13L12,16L15,13"),
            "keyhole" => ("M12,1L21,6V17L12,23L3,17V6Z","M12,4L18,8V16L12,20L6,16V8Z",
                "M12,8A1.6,1.6 0 1 1 12,11A1.6,1.6 0 1 1 12,8Z M12,10L10,16H14Z"),
            "teleporter" => ("M12,1A11,11 0 1 1 12,23A11,11 0 1 1 12,1Z",
                "M12,4A8,8 0 1 1 12,20A8,8 0 1 1 12,4Z","M12,5V19 M5,12H19 M7,7L17,17 M17,7L7,17"),
            "inscription" => ("M4,2H18L21,5V19L18,22H4V18H2V6H4Z","M6,5H17V19H6Z",
                "M8,8H15 M8,12H16 M8,16H13"),
            "grate" => ("M3,5H21V18L17,22H7L3,18Z","M5,7H19V17L16,20H8L5,17Z",
                "M8,8V18 M12,8V19 M16,8V18 M6,12H18 M6,15H18"),
            "plate" => ("M2,9L9,3H15L22,9V15L15,21H9L2,15Z",
                "M6,11L10,7H14L18,11V13L14,17H10L6,13Z","M5,14L10,18H14L19,14"),
            _ => (variant.Outline, "", variant.Fill+" "+variant.Detail)
        };
        // A dark silhouette and a thin light bevel work on both lit and
        // shadowed tiles. Muted inlays identify the function without recoloring
        // the wall/floor textures or replacing the engraved look.
        var (accentLight,accentDark) = key switch
        {
            "teleporter" or "forcewall" or "crystal" or "lore-fountain" => ("#9CE5EA","#226776"),
            "pit" or "grate" => ("#C3CBDC","#374359"),
            "stairs-up" or "stairs-down" or "stairs" or "stoneportal" => ("#B8DDD2","#3B6C66"),
            "inscription" or "niche" or "switch" => ("#C7D7EE","#3F5878"),
            "door" or "door-open" or "button" or "plate" or "keyhole" or "lever" or "lever-neutral" or "chest" =>
                ("#F2C98C","#885631"),
            _ => (variant.Color,quill ? "#77482E" : "#3C5265")
        };
        bool inlayFace = inset.Length == 0 && key != "door-open";
        var dark=Paint(quill ? "#291A13" : "#151D2A");
        var bright=Paint(quill ? "#FFF0CB" : "#F2F7FC");
        var cut=Paint(quill ? "#452815" : "#253342");
        var metal=inlayFace ? Gradient(accentLight,accentDark) :
            quill ? Gradient("#F5CCA1","#926039") : Gradient("#EAF3FA","#78899A");
        var recess=Gradient(accentLight,accentDark);
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            // Leave a distinct dark margin around the new inlaid pieces at map scale.
            dc.PushTransform(new ScaleTransform(quill?.84:.90,quill?.93:.90,12,12));
            var shape=FrozenGeometry(outline);
            dc.PushTransform(new TranslateTransform(.6,1));
            dc.DrawGeometry(dark,Pen(dark,1.25),shape);
            dc.Pop();
            dc.DrawGeometry(metal,Pen(dark,2.60),shape);
            dc.DrawGeometry(null,Pen(bright,1.35),shape);
            dc.PushClip(shape);
            if(inset.Length>0) dc.DrawGeometry(recess,Pen(cut,.68),FrozenGeometry(inset));
            if(!string.IsNullOrWhiteSpace(cuts))
            {
                var etch=FrozenGeometry(cuts);
                dc.DrawGeometry(null,Pen(cut,1.90),etch);
                dc.DrawGeometry(null,Pen(bright,.92),etch);
            }
            dc.Pop();
            dc.Pop();
        }
        group.Freeze();
        var result=new DrawingImage(group);
        result.Freeze();
        return result;

        static Brush Gradient(string light,string shadow)
        {
            Color C(string value)=>(Color)ColorConverter.ConvertFromString(value);
            var brush=new LinearGradientBrush(C(light),C(shadow),new Point(.1,0),new Point(.9,1));
            brush.Freeze();
            return brush;
        }
    }
}
