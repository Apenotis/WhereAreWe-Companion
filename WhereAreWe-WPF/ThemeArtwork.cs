#nullable enable
using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

/// <summary>Original approved illustration pixels, normalized to the mapper's 24-DIP sprite frame.</summary>
internal static class ThemeArtwork
{
    private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new(StringComparer.Ordinal);

    internal static ImageSource? Tool(int preset, int id) => Get(FormattableString.Invariant($"tool-{preset}-{id}"));
    internal static ImageSource? Map(int preset, string key) => Get(FormattableString.Invariant($"map-{preset}-{key}"));

    private static ImageSource? Get(string name) => Cache.GetOrAdd(name, Load);

    private static ImageSource? Load(string name)
    {
        using var stream = typeof(ThemeArtwork).Assembly.GetManifestResourceStream($"ThemeArtwork.{name}.png");
        if (stream == null)
            return null;

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        double scale = 23d / Math.Max(image.PixelWidth, image.PixelHeight);
        double width = image.PixelWidth * scale, height = image.PixelHeight * scale;
        var group = new DrawingGroup();
        using (var ctx = group.Open())
        {
            ctx.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 24, 24));
            ctx.DrawImage(image, new Rect((24 - width) / 2, (24 - height) / 2, width, height));
        }
        group.Freeze();
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        return drawing;
    }

    private static readonly ConcurrentDictionary<int, ImageSource> DownVariants = new();
    private static readonly ConcurrentDictionary<int, ImageSource> NeutralLevers = new();

    internal static ImageSource? LeverNeutral(int preset)
    {
        if (Map(preset, "lever-neutral") is { } authored)
            return authored;
        if (Map(preset, "lever") is not { } lever)
            return null;
        return NeutralLevers.GetOrAdd(preset, _ =>
        {
            var group = new DrawingGroup();
            using (var ctx = group.Open())
            {
                ctx.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 24, 24));
                ctx.DrawImage(lever, new Rect(4.5, 0, 15, 24));
            }
            group.Freeze();
            var drawing = new DrawingImage(group);
            drawing.Freeze();
            return drawing;
        });
    }

    internal static ImageSource? StairsDown(int preset)
    {
        if (Map(preset, "stairs-down") is { } authored)
            return authored;
        if (Map(preset, "stairs-up") is not { } stairs)
            return null;
        return DownVariants.GetOrAdd(preset, _ =>
        {
            var group = new DrawingGroup();
            using (var ctx = group.Open())
            {
                ctx.DrawImage(stairs, new Rect(0, 0, 24, 24));
                ctx.DrawEllipse(Brushes.Black, new Pen(Brushes.White, .85), new Point(18.9, 18.9), 4.35, 4.35);
                var arrow = Geometry.Parse("M17.85,15.95 H19.95 V18.65 H21.3 L18.9,21.9 16.5,18.65 H17.85 Z");
                ctx.DrawGeometry(Brushes.White, null, arrow);
            }
            group.Freeze();
            var drawing = new DrawingImage(group);
            drawing.Freeze();
            return drawing;
        });
    }
}
