#nullable enable
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GatesRenderChecks
{
    internal static void LiveGeometry(int pid)
    {
        using var process = Process.GetProcessById(pid);
        using var source = DosBoxEobSession.TryConnectGates(process);
        if (source == null || !source.TryReadMap(out var pos, out var geometry) || pos.Level != 1)
            throw new InvalidOperationException("Run the original GOG MM2 in Middlegate.");
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                const int gate = 5, inn = 391, width = 3840, height = 2160;
                const ulong exitLegend = 1UL << 63;
                var canvas = new MapCanvas();
                var map = new LevelMap { Level = 1, Geometry = geometry };
                map.Tiles.Add(inn);
                canvas.Map = map;
                var bounds = typeof(MapCanvas).GetMethod("Bounds", BindingFlags.Instance | BindingFlags.NonPublic)!;
                void Need(bool condition, string message)
                {
                    if (!condition) throw new InvalidOperationException(message);
                }
                void Frame(double dpi)
                {
                    var size = new Size(width / dpi, height / dpi);
                    canvas.Measure(size);
                    canvas.Arrange(new Rect(size));
                    canvas.UpdateLayout();
                    var bitmap = new RenderTargetBitmap(width, height, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
                    bitmap.Render(canvas);
                    var tile = (Rect)bounds.Invoke(canvas, [inn])!;
                    int x = (int)((tile.X + tile.Width / 2) * dpi), y = (int)((tile.Y + tile.Height / 2) * dpi);
                    Need(x >= 0 && x < width && y >= 0 && y < height, $"The map stays in the viewport after the interaction ({x},{y}, DPI {dpi}).");
                    var px = new byte[4];
                    bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), px, 4, 0);
                    Need(px[3] != 0, "Explored tile is drawn at the requested DPI.");
                }
                foreach (var (wall, floor) in new[]
                {
                    (WallPattern.Line, FloorPattern.Grid),
                    (WallPattern.SandstoneRelief, FloorPattern.SandstoneSlabs),
                    (WallPattern.Obsidian, FloorPattern.DarkSlate)
                })
                {
                    canvas.SetWallPattern(wall, true);
                    canvas.SetFloorPattern(floor);
                    canvas.Fit();
                    map.Tiles.Remove(gate);
                    Need((MapCanvas.ObservedSymbols(map) & exitLegend) == 0, "Fog hides the untouched gate.");
                    canvas.InvalidateVisual();
                    Frame(1);
                    map.Tiles.Add(gate);
                    Need((MapCanvas.ObservedSymbols(map) & exitLegend) != 0, "An explored native gate appears in the legend.");
                    canvas.InvalidateVisual();
                    canvas.CenterTile(inn);
                    Frame(1.5);
                    canvas.ZoomAt(new Point(1280, 720), 1);
                    canvas.PanFrom(new Point(7.5, 12.5), new Vector(24, 16), 40);
                    Frame(1.5);
                }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
        Console.WriteLine("PASS MM2 original Middlegate geometry offscreen at 3840×2160: three presets, 100/150%, zoom/pan, gate legend and fog.");
    }
}
