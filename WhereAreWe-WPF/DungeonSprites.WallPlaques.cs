#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // A readable wall relief for real but unclassified objects, independent of
    // the door switch and the explicit inscription marker.
    private static DrawingImage BuildWallPlaque(int preset, Finish finish)
    {
        (string shape, string marking, string top, string bottom) = preset switch
        {
            0 => ("M2,8 L6,5 H20 L22,8 V17 L19,20 H5 L2,17 Z", "M6,9 H17 M6,13 H18 M6,17 H14", "#8EC9BB", "#446A65"),
            1 => ("M5,5 Q11,7 18,5 Q23,5 21,9 L20,17 Q20,21 16,19 Q11,17 4,19 Q1,19 2,16 L3,8 Q2,5 5,5 Z", "M6,9 H17 M6,12 H16 M6,15 H13", "#FFDF9F", "#B48149"),
            3 => ("M2,8 L6,4 H18 L22,8 V16 L18,20 H6 L2,16 Z", "M7,9 L10,7 15,10 18,9 M6,13 H18 M8,16 H14", "#DBE4EB", "#73808D"),
            5 => ("M2,8 L5,5 H19 L22,8 V16 L18,20 H4 L2,17 Z", "M6,9 H17 M6,13 H17 M6,16 H13", "#D1BE97", "#827257"),
            6 => ("M1.5,9 L6,4 13,5 18,3 22,7 21,18 17,21 7,20 2,17 Z", "M6,8 H17 M5,12 H17 M8,17 L12,14 15,17", "#F5C579", "#9E622D"),
            7 => ("M2,8 L6,4 H18 L22,8 V17 L18,20 H6 L2,17 Z", "M6,9 L10,7 13,10 H18 M6,13 H18 M7,16 H15", "#B8CFE8", "#435E7D"),
            8 => ("M2,12 C2,6 7,4 12,4 C17,4 22,6 22,12 C22,18 16,21 12,21 C8,21 2,18 2,12 Z", "M6,10 Q12,7 18,10 M6,13 H18 M8,16 H15", "#F8D79E", "#936138"),
            9 => ("M5,4 Q11,6 18,4 Q23,3 22,7 L21,17 Q21,21 16,20 Q11,18 4,20 Q1,20 2,15 L3,7 Q2,4 5,4 Z", "M7,8 H17 M6,12 H17 M6,16 H13", "#DDD5AA", "#798695"),
            11 => ("M2,8 L6,4 17,5 22,8 21,16 19,19 7,21 2,17 Z", "M6,9 H17 M7,13 H17 M8,17 L11,14 14,17", "#E1DCCD", "#91917F"),
            _ => ("M2,9 L6,4 17,3 22,7 21,17 16,21 6,20 2,16 Z", "M6,10 L10,7 13,10 H18 M6,14 H17 M8,17 H13", "#748594", "#273044")
        };
        var body = FrozenGeometry(shape);
        var lines = FrozenGeometry(marking);
        var dark = preset == 12 ? Paint("#B7A1DB") : finish.Edge;
        var shade = new LinearGradientBrush(((SolidColorBrush)Paint(top)).Color,
            ((SolidColorBrush)Paint(bottom)).Color, 68);
        shade.Freeze();
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawGeometry(Brushes.Transparent, null, Frame);
            dc.PushTransform(new TranslateTransform(.45, .90));
            dc.DrawGeometry(finish.Edge, null, body);
            dc.Pop();
            dc.DrawGeometry(shade, Pen(finish.Edge, preset is 7 or 8 ? 2.45 : 1.30), body);
            if (preset is 7 or 8)
                dc.DrawGeometry(null, Pen(finish.Shine, 1.32), body);
            dc.PushTransform(new TranslateTransform(0, .45));
            dc.DrawGeometry(null, Pen(finish.Shine, 1.15), lines);
            dc.Pop();
            dc.DrawGeometry(null, Pen(dark, 1.5), lines);
        }
        drawing.Freeze();
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }
}
