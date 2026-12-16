#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

internal static class ThemeArtworkChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { Check(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new InvalidOperationException("Approved artwork check failed.", error);
    }

    private static void Check()
    {
        int maps = 0, tools = 0;
        var backgrounds = new[] { Color.FromRgb(18, 30, 40), Color.FromRgb(212, 197, 160) };
        int lowestCoverage = int.MaxValue;
        foreach (int theme in DungeonSprites.Presets)
        {
            foreach (var (kind, _, _) in MapCanvas.MapSymbolKinds)
            {
                string key = kind == "stairs" ? "stairs-up" : kind;
                var art = ThemeArtwork.Map(theme, key);
                Verify(art, DungeonSprites.Object(key, theme), backgrounds, $"map {theme}/{key}", ref lowestCoverage);
                maps++;
            }
            if (ReferenceEquals(DungeonSprites.Object("stairs-up", theme), DungeonSprites.Object("stairs-down", theme)))
                throw new InvalidOperationException($"Up and down stairs must look different: {theme}.");
        }
        foreach (int theme in new[] { 1, 8, 12 })
            for (int id = 0; id < 8; id++)
            {
                Verify(ThemeArtwork.Tool(theme, id), DungeonSprites.Tool(id, theme), backgrounds,
                    $"tool {theme}/{id}", ref lowestCoverage);
                tools++;
            }
        for (int id = 0; id < 8; id++)
        {
            if (!ReferenceEquals(DungeonSprites.Tool(id, DungeonSprites.BrassNotes),
                ReferenceMapAssets.Original($"brass-note-{id}")))
                throw new InvalidOperationException("Brass relief icon must stay pixel-identical.");
        }
        if (DungeonSprites.ToolPresets.Contains(DungeonSprites.ChiseledBronze))
            throw new InvalidOperationException("Chiseled bronze is a map-symbol theme only.");
        Console.WriteLine($"PASS {maps} approved map and {tools} approved toolbar assets, 18/23 px on dark/light; minimum contrast coverage {lowestCoverage}px. Brass remains original and stairs retain direction.");
    }

    private static void Verify(ImageSource? art, ImageSource selected, Color[] backgrounds, string label,
        ref int lowestCoverage)
    {
        if (art is null || !art.IsFrozen || !ReferenceEquals(art, selected) || art.Width != 24 || art.Height != 24)
            throw new InvalidOperationException($"Missing or invalid loaded artwork: {label}.");
        foreach (int side in new[] { 18, 23 })
        {
            var alpha = Render(art, side, null);
            int solid = alpha.Where((_, idx) => idx % 4 == 3).Count(x => x >= 128);
            if (solid < side ||
                !alpha.Where((_, idx) => idx % 4 == 3).Any(x => x == 0))
                throw new InvalidOperationException($"Missing silhouette or transparency: {label} at {side}px.");
            foreach (var bg in backgrounds)
            {
                var bytes = Render(art, side, bg);
                int coverage = 0;
                for (int i = 0; i < bytes.Length; i += 4)
                    if (Math.Max(Math.Abs(bytes[i] - bg.B), Math.Max(Math.Abs(bytes[i+1] - bg.G), Math.Abs(bytes[i+2] - bg.R))) >= 42)
                        coverage++;
                // Narrow designs (e.g. the classic wand-like lever) naturally
                // have fewer pixels. Require both a contrast floor and a useful
                // proportion of the actual silhouette, not the transparent tile.
                if (coverage < Math.Max((int)Math.Ceiling(side * .65), (int)Math.Ceiling(solid * .18)))
                    throw new InvalidOperationException($"Low visibility: {label} at {side}px on {bg}; contrast covers {coverage} pixels.");
                lowestCoverage = Math.Min(lowestCoverage, coverage);
            }
        }
    }

    private static byte[] Render(ImageSource image, int side, Color? bg)
    {
        var visual = new DrawingVisual();
        var rect = new Rect(0, 0, side, side);
        using (var ctx = visual.RenderOpen())
        {
            if (bg is { } color) ctx.DrawRectangle(new SolidColorBrush(color), null, rect);
            ctx.DrawImage(image, rect);
        }
        var render = new RenderTargetBitmap(side, side, 96, 96, PixelFormats.Pbgra32);
        render.Render(visual);
        var bytes = new byte[side * side * 4];
        render.CopyPixels(bytes, side * 4, 0);
        return bytes;
    }
}
