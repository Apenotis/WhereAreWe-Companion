using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static class PaperSheetEdge
{
    private static double RollHeight(Rect viewport) => Math.Clamp(viewport.Height * .072, 12, 38);

    internal static Rect ContentArea(Rect viewport, int kind)
    {
        if (kind == 0 || viewport.Width < 80 || viewport.Height < 100)
            return viewport;
        var area = viewport;
        area.Inflate(kind == 4 ? -22 : -13, kind == 4 ? -RollHeight(viewport) - 7 : -13);
        return area;
    }

    internal static void Draw(DrawingContext dc, Rect viewport, int kind, Color color, Brush texture)
    {
        if (viewport.Width < 30 || viewport.Height < 30)
        {
            dc.DrawRectangle(texture, null, viewport);
            return;
        }

        bool scroll = kind == 4;
        double roll = RollHeight(viewport);
        var sheet = viewport;
        sheet.Inflate(scroll ? -11 : -6, scroll ? -roll * .65 : -6);
        Geometry outline = Outline(sheet, scroll ? 11 : kind == 6 ? 4.6 : 2);
        if (kind == 5)
        {
            double corner = Math.Min(29, sheet.Width * .13);
            var cut = new StreamGeometry();
            using (var path = cut.Open())
            {
                path.BeginFigure(sheet.TopRight, true, true);
                path.LineTo(sheet.TopRight - new Vector(corner, 0), true, false);
                path.LineTo(sheet.TopRight + new Vector(0, corner * .82), true, false);
            }
            outline = new CombinedGeometry(GeometryCombineMode.Exclude, outline, cut);
        }
        dc.DrawRectangle(new SolidColorBrush(Color.Multiply(color, .25f) with { A = 255 }), null, viewport);
        dc.DrawGeometry(texture, null, outline);
        dc.PushClip(outline);

        var edgeShade = new RadialGradientBrush
        {
            Center = new Point(.49, .47), GradientOrigin = new Point(.49, .47),
            RadiusX = .72, RadiusY = .72
        };
        edgeShade.GradientStops.Add(new GradientStop(Colors.Transparent, .52));
        edgeShade.GradientStops.Add(new GradientStop(Color.FromArgb(scroll ? (byte)65 : (byte)22, 99, 60, 29), .86));
        edgeShade.GradientStops.Add(new GradientStop(Color.FromArgb(scroll ? (byte)195 : (byte)70, 70, 38, 17), 1));
        dc.DrawRectangle(edgeShade, null, sheet);

        if (scroll)
        {
            DrawStain(dc, sheet, .03, .76, .12, .23);
            DrawStain(dc, sheet, .19, .02, .16, .08);
            DrawStain(dc, sheet, .99, .27, .09, .18);
            DrawStain(dc, sheet, .84, .99, .16, .09);
        }
        else if (kind == 5)
        {
            DrawFold(dc, new Rect(sheet.X + sheet.Width * .35, sheet.Y, 12, sheet.Height), true);
            DrawFold(dc, new Rect(sheet.X + sheet.Width * .68, sheet.Y, 10, sheet.Height), true);
            DrawFold(dc, new Rect(sheet.X, sheet.Y + sheet.Height * .55, sheet.Width, 11), false);
        }
        dc.Pop();

        dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(110, 82, 50, 25)), .8), outline);
        if (!scroll)
            return;

        DrawRoll(dc, new Rect(sheet.X - 5, viewport.Y + 3, sheet.Width + 9, roll * .93), color, false, texture);
        DrawRoll(dc, new Rect(sheet.X - 2, viewport.Bottom - roll - 2, sheet.Width + 4, roll), color, true, texture);
    }

    private static void DrawStain(DrawingContext dc, Rect area, double x, double y, double rx, double ry)
    {
        var stain = new RadialGradientBrush(Color.FromArgb(110, 93, 46, 18), Color.FromArgb(0, 93, 46, 18));
        dc.DrawEllipse(stain, null, new Point(area.X + x * area.Width, area.Y + y * area.Height),
            rx * area.Width, ry * area.Height);
    }

    private static void DrawFold(DrawingContext dc, Rect strip, bool vertical)
    {
        var fold = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = vertical ? new Point(1, 0) : new Point(0, 1)
        };
        fold.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
        fold.GradientStops.Add(new GradientStop(Color.FromArgb(66, 74, 47, 21), .46));
        fold.GradientStops.Add(new GradientStop(Color.FromArgb(67, 255, 249, 216), .62));
        fold.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        dc.DrawRectangle(fold, null, strip);
    }

    private static void DrawRoll(DrawingContext dc, Rect bounds, Color color, bool reverse, Brush texture)
    {
        Color Shade(double factor) => Color.FromRgb((byte)Math.Min(255, color.R * factor),
            (byte)Math.Min(255, color.G * factor), (byte)Math.Min(255, color.B * factor));
        var cylinder = new LinearGradientBrush
        {
            StartPoint = new Point(0, reverse ? 1 : 0), EndPoint = new Point(0, reverse ? 0 : 1)
        };
        cylinder.GradientStops.Add(new GradientStop(Shade(.51), 0));
        cylinder.GradientStops.Add(new GradientStop(Shade(1.13), .25));
        cylinder.GradientStops.Add(new GradientStop(Shade(.93), .6));
        cylinder.GradientStops.Add(new GradientStop(Shade(.53), 1));
        var rim = new Pen(new SolidColorBrush(Shade(.53)), 1.1);
        var rollOutline = Outline(bounds, bounds.Height * .24);
        dc.DrawGeometry(cylinder, rim, rollOutline);
        dc.PushClip(rollOutline);
        dc.PushOpacity(.23);
        dc.DrawRectangle(texture, null, bounds);
        dc.Pop();
        dc.Pop();
        for (int end = 0; end < 2; end++)
        {
            double x = end == 0 ? bounds.Left + bounds.Height * .14 : bounds.Right - bounds.Height * .15;
            var center = new Point(x, bounds.Top + bounds.Height / 2);
            dc.DrawEllipse(new SolidColorBrush(Shade(.73)), rim, center, bounds.Height * .24, bounds.Height * .41);
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Shade(1.08)), .8), center, bounds.Height * .12, bounds.Height * .26);
        }
    }

    internal static Geometry Outline(Rect bounds, double wear)
    {
        var geometry = new StreamGeometry();
        Point[] corners = [bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft];
        var random = new Random(7103);
        using (var path = geometry.Open())
        {
            path.BeginFigure(corners[0], true, true);
            for (int side = 0; side < 4; side++)
            {
                var start = corners[side];
                Vector edge = corners[(side + 1) % 4] - start;
                Vector inward = new(-edge.Y / edge.Length, edge.X / edge.Length);
                int steps = Math.Clamp((int)(edge.Length / 13), 7, 90);
                for (int i = 1; i < steps; i++)
                {
                    double shake = random.NextDouble();
                    double t = (i + (random.NextDouble() - .5) * .64) / steps;
                    double depth = wear * (.24 + .38 * Math.Sin(t * Math.Tau * 2 + side) + .43 * shake);
                    if (i % 9 == 0)
                        depth += wear * .8;
                    path.LineTo(start + edge * t + inward * depth, true, false);
                }
                path.LineTo(corners[(side + 1) % 4], true, false);
            }
        }
        geometry.Freeze();
        return geometry;
    }
}
