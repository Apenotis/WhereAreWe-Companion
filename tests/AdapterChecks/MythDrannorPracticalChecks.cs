#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class MythDrannorPracticalChecks
{
    internal static void Run(string archive)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { LanguageRoundTrip(); CenterDoorSelection(); Map4K(archive); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("EOB III practical check failed.", error);
        Console.WriteLine("PASS fresh English UI, German after restart, and original Tomb map 4K zoom/pan (effects on/off).");
    }

    private static void LanguageRoundTrip()
    {
        string settings = Path.Combine(Path.GetTempPath(), "myth-practical-" + Guid.NewGuid().ToString("N"), "settings.json");
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var game = typeof(MainWindow).GetField("game", Hidden)!;
        var switchGame = typeof(MainWindow).GetMethod("SwitchGame", Hidden)!;
        var mapLabel = typeof(MainWindow).GetMethod("MapLabel", Hidden)!;
        void SetMythDrannor(MainWindow window) =>
            switchGame.Invoke(window, [Enum.Parse(game.FieldType, "MythDrannor")]);
        string Label(MainWindow window, int level) => (string)mapLabel.Invoke(window, [level])!;
        var first = new MainWindow(settings);
        try
        {
            var language = (ComboBox)first.FindName("UiLanguagePicker");
            Require(language.SelectedIndex == 1, "Fresh profile did not start in English.");
            SetMythDrannor(first);
            Require(Label(first, 3) == "Burial Glen" && Label(first, 1) == "Warriors' Tomb I",
                "English game map titles do not match the confirmed live level IDs.");
            language.SelectedIndex = 0;
            Require(Label(first, 3) == "Grabhain" && Label(first, 1) == "Kriegergrab I",
                "German game map titles did not follow the UI language.");
        }
        finally { first.Close(); }
        var second = new MainWindow(settings);
        try { Require(((ComboBox)second.FindName("UiLanguagePicker")).SelectedIndex == 0, "German not retained after restart."); }
        finally { second.Close(); }
    }

    private static void CenterDoorSelection()
    {
        const int center = 398, west = 397, east = 399, axis = 1;
        var walls = new byte[DungeonGeometry.BlockDataSize];
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[2] = 8; flags[3] = 9;
        var map = new LevelMap { Level = 1 };
        map.Tiles.UnionWith([west, center, east]);

        DungeonGeometry Paint(byte state)
        {
            walls[center * 12 + 1] = walls[center * 12 + 3] =
                walls[east * 12 + 3] = walls[west * 12 + 1] = state;
            return new DungeonGeometry(walls.ToArray(), flags, distinguishOpenDoors: true)
            { CenteredDoorAxes = [center * 2 + axis] };
        }

        map.Geometry = Paint(2);
        Require(MapCanvas.TryCenteredLoreDoor(map, center, axis, out var closed) && closed == DungeonEdge.Door
            && MapCanvas.EdgeReportsCenteredLoreDoor(map, center, 1)
            && MapCanvas.EdgeReportsCenteredLoreDoor(map, center, 3)
            && MapCanvas.EdgeReportsCenteredLoreDoor(map, west, 1)
            && MapCanvas.EdgeReportsCenteredLoreDoor(map, east, 3), "Expected one centered closed door, not doubled wall sprites.");
        var before = map.Geometry;
        map.Geometry = Paint(3);
        Require(!before.SameMap(map.Geometry)
            && MapCanvas.TryCenteredLoreDoor(map, center, axis, out var open) && open == DungeonEdge.DoorOpen,
            "The same centered door must change state without changing its tile.");
        map.Tiles.Remove(center);
        Require(!MapCanvas.TryCenteredLoreDoor(map, center, axis, out _),
            "Do not draw a centered sprite on an unexplored tile.");
    }

    private static void Map4K(string archive)
    {
        var native = File.ReadAllBytes(archive);
        int directory = BitConverter.ToInt32(native, 24);
        int start = BitConverter.ToInt32(native, directory + 132 + 5 * 4) + 12;
        Require(AesopGogLiveMap.MatchesMap(1, native.AsSpan(start, 1024)), "Wrong native Tomb map.");
        var map = new LevelMap { Level = 1, Geometry = AesopSaveMap.DecodeWalls(native, start) };
        map.Tiles.UnionWith(Enumerable.Range(0, 1024).Where(i => native[start + i] == 255));
        Require(map.Tiles.Count > 300 && map.Tiles.Contains(526), "Expected actual traversable Tomb map.");
        var bitmap = new RenderTargetBitmap(3840, 2088, 144, 144, PixelFormats.Pbgra32);
        var viewport = new Size(2560, 1392);
        foreach (bool effects in new[] { false, true })
        {
            var canvas = new MapCanvas { Map = map, Theme = 5, Party = 526, ShowNotes = false };
            canvas.SetFixtureEffects(effects, true);
            canvas.SetFloorPattern(FloorPattern.DarkSlate);
            VisualTreeHelper.SetRootDpi(canvas, new DpiScale(1.5, 1.5));
            canvas.Measure(viewport);
            canvas.Arrange(new Rect(viewport));
            for (int step = 0; step < 3; step++)
            {
                double zoom = 1 + .55 * step;
                typeof(MapCanvas).GetField("zoom", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(canvas, zoom);
                var center = new Point(15, 16);
                double scale = MapCanvas.FitTileSize(2548, 1380, 32, 32, false) * zoom;
                canvas.PanFrom(center, new Vector(120 * step, -48 * step), scale);
                canvas.InvalidateVisual();
                canvas.UpdateLayout();
                bitmap.Clear();
                bitmap.Render(canvas);
                var colors = new HashSet<int>();
                var bytes = new byte[640 * 480 * 4];
                bitmap.CopyPixels(new Int32Rect(1600, 804, 640, 480), bytes, 640 * 4, 0);
                for (int i = 0; i < bytes.Length; i += 28)
                    colors.Add(bytes[i] | bytes[i + 1] << 8 | bytes[i + 2] << 16);
                Require(colors.Count > 45 && map.Tiles.Contains(canvas.Party), "4K frame missing Tomb art or player.");
            }
        }
        Console.WriteLine($"Original Tomb raster probe: {map.Tiles.Count} walkable cells; 4K at 150%, six render frames.");
    }

    private static void Require(bool good, string description)
    {
        if (!good) throw new InvalidOperationException(description);
    }
}
