using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

// Screen-space decoration for the map heading, independent of the map's zoom and preset.
public sealed class MapTitleScroll : FrameworkElement
{
    private static readonly Brush Paper = PaperBackground.Create(2, Color.FromRgb(218, 183, 133));
    private static readonly Brush Shadow = Brush(125, 22, 13, 8);
    private static readonly Pen Rim = Stroke(255, 104, 67, 39, 1);
    private static readonly Pen Glint = Stroke(150, 255, 234, 187, .8);
    private static readonly Pen Curl = Stroke(255, 100, 59, 32, 1.15);
    private static readonly Brush Lip = Brush(255, 183, 129, 76);
    private static readonly Brush Roll = Gradient(new(0, .5), new(1, .5),
        (0, 157, 102, 59), (.17, 203, 152, 100), (.4, 239, 205, 152),
        (.65, 213, 171, 116), (1, 142, 91, 52));
    private static readonly Brush Wash = Gradient(new(.5, 0), new(.5, 1),
        (0, 169, 119, 68), (.22, 244, 212, 160), (.66, 234, 198, 145), (1, 155, 102, 60));
    private static readonly double[] TopEdge = [1, 0, 1, 0, .5, 2, 1, 0, .7, 0, 2, 0, 0, 1];
    private static readonly double[] BottomEdge = [0, 1, 3, 0, .7, 0, 1, 2, 0, 1, 0, 3, 1, 0];

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double width = ActualWidth;
        if (width < 44 || ActualHeight < 44)
            return;

        var sheet = new StreamGeometry();
        using (var path = sheet.Open())
        {
            double length = width - 36;
            path.BeginFigure(new(18, 8 + TopEdge[0]), true, true);
            for (int i = 1; i < TopEdge.Length; i++)
                path.LineTo(new(18 + length * i / (TopEdge.Length - 1), 8 + TopEdge[i]), true, false);
            for (int i = BottomEdge.Length - 1; i >= 0; i--)
                path.LineTo(new(18 + length * i / (BottomEdge.Length - 1), 38 - BottomEdge[i]), true, false);
        }
        sheet.Freeze();
        dc.PushTransform(new TranslateTransform(0, 3));
        dc.DrawGeometry(Shadow, null, sheet);
        dc.Pop();
        dc.DrawGeometry(Wash, Rim, sheet);
        dc.PushOpacity(.62);
        dc.DrawGeometry(Paper, null, sheet);
        dc.Pop();
        dc.DrawLine(Glint, new(25, 12), new(width - 25, 12));

        DrawRoll(dc, 7);
        dc.PushTransform(new MatrixTransform(-1, 0, 0, 1, width, 0));
        DrawRoll(dc, 7);
        dc.Pop();
    }

    private static void DrawRoll(DrawingContext dc, double x)
    {
        dc.DrawEllipse(Shadow, null, new(x + 9, 41), 10.5, 3.2);
        dc.DrawRoundedRectangle(Roll, Rim, new Rect(x, 3.5, 16, 36), 4, 4);
        dc.DrawLine(Glint, new(x + 4.5, 8), new(x + 4.5, 34));
        dc.DrawEllipse(Lip, Rim, new(x + 8, 38), 8.5, 4.5);
        var spiral = new StreamGeometry();
        using (var path = spiral.Open())
        {
            path.BeginFigure(new(x + 2.5, 38.8), false, false);
            path.BezierTo(new(x + .8, 33.6), new(x + 17, 35), new(x + 14, 38.8), true, false);
            path.BezierTo(new(x + 12.5, 40.3), new(x + 5.2, 40.4), new(x + 6, 37.6), true, false);
            path.LineTo(new(x + 10.4, 37.6), true, false);
        }
        dc.DrawGeometry(null, Curl, spiral);
    }

    private static SolidColorBrush Brush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static Pen Stroke(byte a, byte r, byte g, byte b, double width)
    {
        var pen = new Pen(Brush(a, r, g, b), width) { LineJoin = PenLineJoin.Round };
        pen.Freeze();
        return pen;
    }

    private static LinearGradientBrush Gradient(Point start, Point end,
        params (double Stop, byte R, byte G, byte B)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var (stop, r, g, b) in stops)
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(r, g, b), stop));
        brush.Freeze();
        return brush;
    }
}
