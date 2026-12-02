using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static class PaperBackground
{
    private const int Side = 192;
    private static readonly sbyte[][] Grain = [CreateGrain(1), CreateGrain(2), CreateGrain(3), CreateGrain(4)];

    internal static Brush Create(int kind, Color color)
    {
        var grain = Grain[kind - 1];
        var pixels = new byte[grain.Length * 4];
        for (int i = 0; i < grain.Length; i++)
        {
            int offset = i * 4;
            int shade = grain[i];
            pixels[offset] = (byte)Math.Clamp(color.B + shade, 0, 255);
            pixels[offset + 1] = (byte)Math.Clamp(color.G + shade, 0, 255);
            pixels[offset + 2] = (byte)Math.Clamp(color.R + shade, 0, 255);
            pixels[offset + 3] = 255;
        }

        var bitmap = BitmapSource.Create(Side, Side, 96, 96, PixelFormats.Bgra32, null, pixels, Side * 4);
        bitmap.Freeze();
        var brush = new ImageBrush(bitmap)
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, Side, Side), Stretch = Stretch.Fill
        };
        brush.Freeze();
        return brush;
    }

    private static sbyte[] CreateGrain(int kind)
    {
        var grain = new sbyte[Side * Side];
        var random = new Random(3821 + kind);
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
        {
            double u = x * Math.Tau / Side, v = y * Math.Tau / Side;
            double noise = random.NextDouble() * 2 - 1;
            double shade = kind switch
            {
                1 => 8 * Math.Sin(23 * v + .7 * Math.Sin(2 * u)) + 4 * Math.Sin(47 * v)
                    + 3 * Math.Sin(31 * u) + 4 * Math.Cos(3 * u + 2 * v) + 3 * noise,
                2 => 10 * Math.Sin(2 * u + v) * Math.Cos(3 * v - u) + 7 * Math.Sin(3 * u - 5 * v)
                    + 5 * Math.Cos(9 * u + 7 * v) + 3 * noise - (noise > .96 ? 8 : 0),
                3 => 3 * Math.Cos(48 * u) + 3 * Math.Cos(48 * v) + 2 * Math.Cos(48 * u) * Math.Cos(48 * v)
                    + 3 * Math.Sin(u - 2 * v) + 2 * noise,
                _ => 2 * Math.Sin(9 * u - 2 * v + Math.Cos(5 * v)) + 2 * Math.Cos(11 * v + 3 * u) + 3 * noise
            };
            grain[y * Side + x] = (sbyte)Math.Round(shade);
        }
        return grain;
    }
}
