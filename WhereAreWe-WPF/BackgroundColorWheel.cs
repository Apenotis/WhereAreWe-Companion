#nullable enable
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal sealed class BackgroundColorWheel : FrameworkElement
{
    private const int Diameter = 190;
    private const double Radius = Diameter / 2.0;
    private static readonly BitmapSource Spectrum = CreateSpectrum();
    private Vector selection;
    private double brightness;

    internal BackgroundColorWheel(Color initial)
    {
        Width = Height = Diameter;
        HorizontalAlignment = HorizontalAlignment.Center;
        Focusable = true;
        Cursor = Cursors.Cross;
        SetColor(initial);
    }

    internal void SetColor(Color color)
    {
        double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
        brightness = Math.Max(r, Math.Max(g, b));
        double chroma = brightness - Math.Min(r, Math.Min(g, b));
        selection = new Vector();
        InvalidateVisual();
        if (chroma == 0)
            return;
        double hue = brightness == r ? (g - b) / chroma
            : brightness == g ? 2 + (b - r) / chroma : 4 + (r - g) / chroma;
        double angle = hue * Math.PI / 3;
        selection = new Vector(Math.Cos(angle), Math.Sin(angle)) * (chroma / brightness);
    }

    internal event Action<Color>? ColorChanged;

    internal double Brightness
    {
        get => brightness;
        set
        {
            brightness = value;
            ColorChanged?.Invoke(ColorAt(selection, brightness));
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        dc.DrawImage(Spectrum, new Rect(0, 0, Diameter, Diameter));
        var marker = new Point(Radius, Radius) + selection * Radius;
        dc.DrawEllipse(null, new Pen(Brushes.Black, 3), marker, 4, 4);
        dc.DrawEllipse(null, new Pen(Brushes.White, 1.5), marker, 4, 4);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Vector position = (e.GetPosition(this) - new Point(Radius, Radius)) / Radius;
        if (position.Length > 1)
            return;
        Focus();
        CaptureMouse();
        Select(position);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
            Select((e.GetPosition(this) - new Point(Radius, Radius)) / Radius);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured)
            return;
        Select((e.GetPosition(this) - new Point(Radius, Radius)) / Radius);
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        Vector step = e.Key switch
        {
            Key.Left => new(-.04, 0), Key.Right => new(.04, 0),
            Key.Up => new(0, -.04), Key.Down => new(0, .04), _ => new()
        };
        if (step.LengthSquared == 0)
            return;
        Select(selection + step);
        e.Handled = true;
    }

    private void Select(Vector point)
    {
        selection = point.Length > 1 ? point / point.Length : point;
        InvalidateVisual();
        ColorChanged?.Invoke(ColorAt(selection, brightness));
    }

    private static Color ColorAt(Vector point, double value)
    {
        double hue = Math.Atan2(point.Y, point.X) * 3 / Math.PI;
        if (hue < 0)
            hue += 6;
        double chroma = value * Math.Min(1, point.Length);
        double secondary = chroma * (1 - Math.Abs(hue % 2 - 1));
        var (r, g, b) = (int)hue switch
        {
            0 => (chroma, secondary, 0d), 1 => (secondary, chroma, 0d),
            2 => (0d, chroma, secondary), 3 => (0d, secondary, chroma),
            4 => (secondary, 0d, chroma), _ => (chroma, 0d, secondary)
        };
        double minimum = value - chroma;
        byte Channel(double component) => (byte)Math.Round((component + minimum) * 255);
        return Color.FromRgb(Channel(r), Channel(g), Channel(b));
    }

    private static BitmapSource CreateSpectrum()
    {
        var pixels = new byte[Diameter * Diameter * 4];
        for (int y = 0; y < Diameter; y++)
        for (int x = 0; x < Diameter; x++)
        {
            var point = new Vector((x + .5 - Radius) / Radius, (y + .5 - Radius) / Radius);
            if (point.Length > 1)
                continue;
            var color = ColorAt(point, 1);
            int offset = (y * Diameter + x) * 4;
            pixels[offset] = color.B;
            pixels[offset + 1] = color.G;
            pixels[offset + 2] = color.R;
            pixels[offset + 3] = 255;
        }
        var bitmap = BitmapSource.Create(Diameter, Diameter, 96, 96, PixelFormats.Bgra32, null, pixels, Diameter * 4);
        bitmap.Freeze();
        return bitmap;
    }
}
