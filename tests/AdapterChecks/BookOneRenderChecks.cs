#nullable enable
using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static partial class BookOneRenderChecks
{
    internal static void Run(string folder)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { Verify(folder); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Book One render check failed.", error);
    }

    private static void Verify(string folder)
    {
        const int west = 201, east = 202, clue = 328;
        int key = west * 4 + 1;
        const ulong clueLegend = 1UL << (4 + (int)DungeonTileFeature.Hint);
        byte[] source = new byte[BookOneDosMap.SnapshotSize];
        const int lead = BookOneDosMap.Lead;
        BookOneDosMap.Signature.CopyTo(source, lead);
        source[lead + 39] = 6;
        source[lead + 159] = 9;
        source[lead + 160] = 9;
        source[lead + 164] = 0x30;
        File.ReadAllBytes(Path.Combine(folder, "MAZEDATA.DTA")).AsSpan(0, 512).CopyTo(source.AsSpan(lead + 353));
        var signs = BookOnePublicSigns.Read(Path.Combine(folder, "MM.EXE"));
        Need(signs.Any(s => s.Area == 1 && s.Block == clue),
            "Need original GOG Sorpigal sign and door data.");
        var canvas = new MapCanvas();
        var map = new LevelMap { Level = 1 };
        canvas.Map = map;
        map.Tiles.UnionWith([west, east]);
        var pulses = (IDictionary)typeof(MapCanvas).GetField("fixturePulses", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(canvas)!;
        byte originalWest = source[lead + 609 + 9 * 16 + 9];
        byte originalEast = source[lead + 609 + 9 * 16 + 10];
        void Frame(bool open, int pixelWidth, int pixelHeight, double dpiScale)
        {
            source[lead + 609 + 9 * 16 + 9] = open ? (byte)(originalWest & ~0x10) : originalWest;
            source[lead + 609 + 9 * 16 + 10] = open ? (byte)(originalEast & ~0x01) : originalEast;
            Need(BookOneDosMap.TryDecode(source, out _, out var geometry, signs), "Original map snapshot decodes.");
            map.Geometry = geometry;
            canvas.InvalidateVisual();
            Render(pixelWidth, pixelHeight, dpiScale);
            DungeonEdge expected = open ? DungeonEdge.DoorOpen : DungeonEdge.Door;
            Need(map.Edge(west, 1) == expected && map.Edge(east, 3) == expected, "Both door faces retain their state.");
        }

        void Render(int pixelWidth, int pixelHeight, double dpiScale)
        {
            var size = new Size(pixelWidth / dpiScale, pixelHeight / dpiScale);
            canvas.Measure(size);
            canvas.Arrange(new Rect(size));
            canvas.UpdateLayout();
            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32);
            bitmap.Render(canvas);
            var bounds = (Rect)typeof(MapCanvas).GetMethod("Bounds", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(canvas, [west])!;
            var tile = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            int x = (int)(tile.X * dpiScale), y = (int)(tile.Y * dpiScale);
            Need(x >= 0 && x < pixelWidth && y >= 0 && y < pixelHeight, "The test door remains within the viewport.");
            var pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
            Need(pixel[3] != 0, "An explored tile must be rendered.");
        }

        foreach (var (walls, floor) in new[]
        {
            (WallPattern.Line, FloorPattern.Grid),
            (WallPattern.SandstoneRelief, FloorPattern.SandstoneSlabs),
            (WallPattern.Obsidian, FloorPattern.DarkSlate)
        })
        {
            canvas.SetWallPattern(walls, true);
            canvas.SetFloorPattern(floor);
            canvas.Fit();
            canvas.SetFixtureEffects(true, true);
            Frame(false, 3840, 2160, 1);
            Need(pulses.Count == 0, "A new scene must not animate its initial door state.");
            Frame(true, 3840, 2160, 1);
            Need(pulses.Count == 1 && pulses.Contains(key), "An opening pair has exactly one shared-edge pulse.");
            canvas.ZoomAt(new Point(1920, 1080), 1);
            canvas.PanFrom(new Point(9.5, 6.5), new Vector(24, 16), 40);
            Render(3840, 2160, 1.5);
            Need((MapCanvas.ObservedSymbols(map) & clueLegend) == 0, "Zoom and pan must not expose the unvisited sign.");
            canvas.SetFixtureEffects(false, true);
            Frame(false, 3840, 2160, 1.5);
            Frame(true, 3840, 2160, 1.5);
            Need(pulses.Count == 0, "Effects off: no pulse, but the door still opens.");
        }
        map.Tiles.Add(clue);
        Need((MapCanvas.ObservedSymbols(map) & clueLegend) != 0, "An explored public sign is available in the legend.");
        Console.WriteLine("PASS MM1 WPF 3840x2160 at 100% and 150% layout: 3 presets, zoom/pan, single door pulse, effects off, signs and fog.");
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
