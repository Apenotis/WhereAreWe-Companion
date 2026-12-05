#nullable enable
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    private static ImageSource BuildKeyholeArt(int preset, Finish finish)
    {
        // The large, shared cutout carries the meaning at 18 px. The plate
        // changes its silhouette and material, not the symbol's semantics.
        var (plate,material,bevel,details) = preset switch
        {
            0 => ("M12,1.8 L21,6 L19,14.4 Q17,19 12,22 L6,17.4 L3,6Z", "#37596d",
                "M5.2,7.6L12,4L18.9,7.4 M6,9L7.8,15.9L12,19.5",
                "M5.8,7.6h.7 M17.8,7.6h.7 M11.7,19.1h.6"),
            1 => ("M12,1.8 C15.6,1.8 17.1,4.2 16.3,6.6 C22.1,5 23.8,13.2 18.1,14.6 Q20,18 16,19.4 L12,22.2 L7.8,19.4 Q4,18 5.9,14.6 C.2,13.4 1.8,5.1 7.7,6.6 C6.9,4.2 8.5,1.8 12,1.8Z", "#b6873e",
                "M9.8,6 C9.7,3.8 14.3,3.6 14.3,6 M7,9 C4.3,7.4 3.2,12.4 6.7,12.6 M17,9 C19.8,7.4 20.7,12.4 17.4,12.6 M8,18L12,20L16,18",
                "M6,10.7h.6 M17.4,10.7h.6"),
            3 => ("M12,2 C14.8,2 16,3.5 16.5,5.5 Q21.3,4.8 22,9.3 Q23,14 17.6,15.3 L12,22 L6.4,15.3 Q1,14 2,9.3 Q2.7,4.8 7.5,5.5 C8,3.5 9.2,2 12,2Z", "#929eb1",
                "M8,7L10,4.6 M12,6V4 M16,7L14,4.6 M6.8,8.2Q2.9,8.1 5.1,12L7,12.8 M17.2,8.2Q21.1,8.1 18.9,12L17,12.8 M9,17.2L12,20L15,17.2",
                "M6,10l1,1 M18,10l-1,1 M11.5,18.3h1"),
            _ => ("M3,20.6 L3.7,10L6,5L11,2.1L16.3,3.5L20.4,8L21.2,12L20.2,20.7L13,21.1L9.3,20.2L6.6,21.4Z", "#938575",
                "M5.5,11L7.8,6.2L11.8,4.2L15.5,5.8L18.3,9.2 M5.4,15L5,18.7 M17.4,19.4L18.1,16.3",
                "M7,6L8,8 M4.1,11.7L6,12.6L6.8,14.4 M18.8,10.3L17.6,12L19.7,13.5 M6.6,21.1L8.3,17.9 M15.5,18L17.2,20.1"),
        };
        var shape = FrozenGeometry(plate);
        var opening = FrozenGeometry("M12,7.2 C14.1,7.2 15.6,8.8 15.6,10.8 C15.6,12.1 14.9,13.3 13.7,14L15.2,17.4H8.8L10.3,14 C9.1,13.3 8.4,12.1 8.4,10.8 C8.4,8.8 9.9,7.2 12,7.2Z");
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent, null, Frame);
            dc.PushTransform(new TranslateTransform(.55,.7));
            dc.DrawGeometry(finish.Edge, null, shape);
            dc.Pop();
            dc.DrawGeometry(Shade(material,finish), Pen(finish.Edge,1.25), shape);
            dc.PushClip(shape);
            dc.DrawGeometry(null, Pen(finish.Shine,.62), FrozenGeometry(bevel));
            dc.DrawGeometry(null, Pen(preset == 6 ? finish.Edge : finish.Shine,.7), FrozenGeometry(details));
            dc.DrawGeometry(Brushes.Black, Pen(finish.Shine,.8), opening);
            dc.Pop();
        }
        group.Freeze();
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }
}
