#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

internal static class UnderkeepPassageLayoutChecks
{
    internal static void Run(string output)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var canvas = new MapCanvas();
                var testSizes = new[] { 4d, 12d, 24d, 41d, 80d };
                UnderkeepDetail[] landmarks = [UnderkeepDetail.Passage, UnderkeepDetail.Chest, UnderkeepDetail.Shrine,
                    UnderkeepDetail.Portal, UnderkeepDetail.Teleporter, UnderkeepDetail.Statue];
                foreach (var detail in landmarks)
                foreach (double tile in testSizes)
                foreach (int percent in new[] { 50, 100, 200, 400 })
                {
                    canvas.PreviewMapSymbolSize(percent);
                    var a = Draw(canvas, detail, new Point(tile, tile), tile);
                    var b = Draw(canvas, detail, new Point(2 * tile, tile), tile);
                    if (a.Bounds.IsEmpty || a.Bounds.Width > tile * .84 + .001 ||
                        a.Bounds.Height > tile * .84 + .001 || a.Bounds.IntersectsWith(b.Bounds))
                        throw new InvalidOperationException($"{detail} covers another cell (tile {tile}, {percent}%).");
                }

                const double size = 41;
                canvas.PreviewMapSymbolSize(200);
                var first = Draw(canvas, UnderkeepDetail.Passage, new Point(45, 50), size);
                var next = Draw(canvas, UnderkeepDetail.Chest, new Point(86, 50), size);
                var png = new RenderTargetBitmap(132, 100, 96, 96, PixelFormats.Pbgra32);
                var visual = new DrawingVisual();
                using (var context = visual.RenderOpen())
                {
                    context.DrawRectangle(Brushes.DimGray, null, new Rect(0, 0, 132, 100));
                    context.DrawRectangle(Brushes.WhiteSmoke, new Pen(Brushes.Black, 1), new Rect(24.5, 29.5, size, size));
                    context.DrawRectangle(Brushes.WhiteSmoke, new Pen(Brushes.Black, 1), new Rect(65.5, 29.5, size, size));
                    context.DrawDrawing(first);
                    context.DrawDrawing(next);
                }
                png.Render(visual);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(png));
                using (var stream = File.Create(output)) encoder.Save(stream);

                Console.WriteLine($"PASS {landmarks.Length} Underkeep landmark types across {testSizes.Length} zoom sizes and four symbol sizes.");
                if (UnderkeepMapSprites.Get("etile_chest") is { } chest &&
                    Math.Abs(next.Bounds.Width / next.Bounds.Height - (double)chest.PixelWidth / chest.PixelHeight) > .015)
                    throw new InvalidOperationException("The native chest must retain its proportions.");
                if (UnderkeepMapSprites.Get("etile_passage") is { } sprite)
                {
                    double oldSize = size * 2 * .85;
                    double newSize = Math.Max(first.Bounds.Width, first.Bounds.Height);
                    if (oldSize <= size || newSize >= size || Math.Abs(first.Bounds.Width / first.Bounds.Height -
                        (double)sprite.PixelWidth / sprite.PixelHeight) > .015)
                        throw new InvalidOperationException("The native passage sprite must retain its proportions inside one tile.");
                    Console.WriteLine($"PASS Underkeep native passage at 200%: {oldSize:0.0} -> {newSize:0.0} for a {size:0} tile; no overlap.");
                }
                else Console.WriteLine("PASS Underkeep passage fallback remains inside one tile without overlap.");
            }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Underkeep passage rendering check failed.", error);
    }

    private static DrawingGroup Draw(MapCanvas canvas, UnderkeepDetail detail, Point center, double tileSize)
    {
        var group = new DrawingGroup();
        using (var context = group.Open()) canvas.DrawUnderkeepLandmark(context, detail, center, tileSize);
        return group;
    }
}
