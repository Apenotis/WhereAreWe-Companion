#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    private static ImageSource BuildEmbossedInkIcon(string key,Sprite variant)
    {
        (string path,string marks) = key switch
        {
            "door" => ("M5,4H19V20H5Z","M8,5V19 M11,5V19 M15,5V19 M5,9H19 M5,16H19"),
            "door-open" => ("M4,4H7V20H4Z M18,4H21V20H18Z","M7,4H18 M7,20 A16,16 0 0 0 18,9"),
            "chest" => ("M3,10 Q3,5 9,5H16 Q21,5 21,10V19H3Z","M3,12H21 M7,6V18 M17,6V18 M10,11H14V16H10Z"),
            "stairs-up" => ("M4,20H20L18,17H6Z M7,16H17L15,13H9Z M10,12H14L12,8Z","M12,7V2 M10,4L12,2L14,4"),
            "stairs-down" => ("M4,4H20L18,7H6Z M7,8H17L15,11H9Z M10,12H14L12,16Z","M12,17V22 M10,20L12,22L14,20"),
            "plate" => ("M12,5A7,7 0 1 1 12,19A7,7 0 1 1 12,5Z","M7,12H17"),
            _ => (variant.Outline,variant.Fill+" "+variant.Detail)
        };
        var ink=Paint(Color.FromRgb(26,45,75));
        var paper=Paint(Color.FromRgb(241,232,210));
        var wax=Paint(Color.FromRgb(124,48,57));
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            dc.PushTransform(new ScaleTransform(.80,.86,12,12));
            var shape=FrozenGeometry(path);
            dc.DrawGeometry(key=="plate"?wax:paper,Pen(ink,1.65),shape);
            if(!string.IsNullOrWhiteSpace(marks))
                dc.DrawGeometry(null,Pen(key=="plate"?paper:ink,1.15),FrozenGeometry(marks));
            dc.Pop();
        }
        group.Freeze();
        var result=new DrawingImage(group);
        result.Freeze();
        return result;
    }
}
