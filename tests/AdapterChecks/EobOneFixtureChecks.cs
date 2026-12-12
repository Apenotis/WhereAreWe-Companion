#nullable enable
using System.Collections;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class EobOneFixtureChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                VerifySymbols();
                VerifyStates();
            }
            catch(Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        Console.WriteLine("PASS EOB I: original-shaped fixtures and DE/EN visible legend; doors/levers animate with effects on and retain state with effects off.");
    }

    private static void VerifySymbols()
    {
        const int tile = 490;
        var center = new System.Drawing.Point(tile % 32, tile / 32);
        var floors = new (byte Wall, DungeonTileFeature Feature, string DE, string EN)[]
        {
            (23, DungeonTileFeature.StairsUp, "Treppe nach oben", "Stairs up"),
            (24, DungeonTileFeature.StairsDown, "Treppe nach unten", "Stairs down"),
            (27, DungeonTileFeature.Pit, "Fallgrube", "Pit"),
            (28, DungeonTileFeature.PressurePlate, "Druckplatte", "Pressure plate"),
            (52, DungeonTileFeature.Teleporter, "Teleporter", "Teleporter"),
            (57, DungeonTileFeature.IllusionWall, "Illusionswand", "Illusory wall"),
            (64, DungeonTileFeature.IllusionWall, "Illusionswand", "Illusory wall"),
            (66, DungeonTileFeature.IllusionWall, "Illusionswand", "Illusory wall"),
            (67, DungeonTileFeature.IllusionWall, "Illusionswand", "Illusory wall"),
        };
        var map = new LevelMap();
        var canvas = new MapCanvas();
        var legend = new WrapPanel();
        foreach (var (id, feature, de, en) in floors)
        {
            var blocks = new byte[DungeonGeometry.BlockDataSize];
            var flags = new byte[DungeonGeometry.WallFlagCount];
            blocks[tile * 12] = id;
            // The neighboring opposite face controls passability in Kyra.
            flags[0] = 1;
            var geometry = new DungeonGeometry(blocks, flags);
            Require(geometry.TileFeatureAt(center, 1) == feature, $"Wrong native tile feature for ID {id}.");
            if (feature == DungeonTileFeature.IllusionWall)
            {
                Require(new DungeonGeometry(blocks, flags, darkMoon: true).TileFeatureAt(center, 1) != feature,
                    "Do not classify EOB II IDs as EOB I illusion walls.");
                Require(new DungeonGeometry(blocks, new byte[DungeonGeometry.WallFlagCount]).TileFeatureAt(center, 1) != feature,
                    "An impassable opposite face must not become an illusion-wall clue.");
            }
            map.SavedFloors[tile] = feature;
            CheckVisibility(map, canvas, legend, tile, de, en);
        }
        foreach (var (level, block, id, type, feature, de, en) in new (int, int, byte, byte, DungeonWallFeature, string, string)[]
        {
            (2, 563, 63, 2, DungeonWallFeature.None, "", ""),
            (1, 403, 65, 2, DungeonWallFeature.Inscription, "Inschrift", "Inscription"),
            (1, 463, 44, 2, DungeonWallFeature.DrainGrate, "Abflussrost", "Drain grate"),
            (3, 462, 41, 2, DungeonWallFeature.Keyhole, "Schlüsselloch", "Keyhole"),
            (4, 463, 46, 2, DungeonWallFeature.StonePortal, "Steinportal", "Stone portal"),
            (1, 463, 70, 10, DungeonWallFeature.Niche, "Wandnische", "Wall niche"),
            (1, 463, 70, 1, DungeonWallFeature.DoorButton, "Türknopf", "Door button"),
        })
        {
            var blocks = new byte[DungeonGeometry.BlockDataSize];
            var types = new byte[DungeonGeometry.WallFlagCount];
            blocks[block * 12 + 2] = id;
            types[id] = type;
            var geometry = new DungeonGeometry(blocks, new byte[DungeonGeometry.WallFlagCount], types);
            var position = new System.Drawing.Point(block % 32, block / 32 + 1);
            Require(geometry.FeatureAt(position, DungeonFacing.North, level) == feature, $"Wrong wall feature for level {level}/{block}.");
            map.SavedFloors.Clear();
            if (feature == DungeonWallFeature.None) continue;
            map.SavedWalls[tile * 4] = feature;
            CheckVisibility(map, canvas, legend, tile, de, en);
        }
    }

    private static void CheckVisibility(LevelMap map, MapCanvas canvas, WrapPanel legend, int tile, string de, string en)
    {
        map.Tiles.Clear();
        Require(MapCanvas.ObservedSymbols(map) == 0, $"Unexplored map exposed {en}.");
        map.Tiles.Add(tile);
        foreach (bool english in new[] { false, true })
        {
            legend.Children.Clear();
            canvas.EnglishUi = english;
            canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(map));
            Require(legend.Children.OfType<StackPanel>().SelectMany(e => e.Children.OfType<TextBlock>())
                .Select(label => label.Text).SequenceEqual(new[] { english ? en : de }), $"Wrong legend for {en} ({english}).");
        }
        map.Tiles.Clear();
        Require(MapCanvas.ObservedSymbols(map) == 0, $"Removed tile exposed {en} after rewind.");
    }

    private static void VerifyStates()
    {
        const int tile = 490;
        var prefs = Path.Combine(Path.GetTempPath(), "wa-eob1-fixtures-" + Guid.NewGuid(), "prefs.json");
        var window = new MainWindow(prefs);
        try
        {
            var switchGame = typeof(MainWindow).GetMethod("SwitchGame", Hidden)!;
            switchGame.Invoke(window, [Enum.Parse(switchGame.GetParameters()[0].ParameterType, "Beholder")]);
            var canvas = (MapCanvas)window.FindName("Overview");
            var toggle = (CheckBox)window.FindName("FixtureEffectsToggle");
            toggle.IsChecked = true;
            toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            var pulses = (IDictionary)typeof(MapCanvas).GetField("fixturePulses", Hidden)!.GetValue(canvas)!;
            DungeonPosition.TryDecode(1, tile, 0, out var party, 16);

            void Frame(bool active, bool enabled, bool restored, int expected)
            {
                var blocks = new byte[DungeonGeometry.BlockDataSize];
                var flags = new byte[DungeonGeometry.WallFlagCount];
                var types = new byte[DungeonGeometry.WallFlagCount];
                blocks[(tile - 32) * 12 + 2] = 61;
                blocks[(tile + 32) * 12] = blocks[tile * 12 + 2] = 50;
                flags[50] = active ? (byte)9 : (byte)8;
                types[61] = active ? (byte)3 : (byte)4;
                foreach (int block in new[] { tile, tile + 32 }) blocks[block * 12 + 8] = 2;
                window.ApplyClassicLiveSample(party, new DungeonGeometry(blocks, flags, types), restored);
                canvas.SetFixtureEffects(enabled, true);
                canvas.Measure(new Size(400, 320));
                canvas.Arrange(new Rect(0, 0, 400, 320));
                canvas.UpdateLayout();
                new RenderTargetBitmap(400, 320, 96, 96, PixelFormats.Pbgra32).Render(canvas);
                Require(canvas.Map?.Edge(tile, 2) == (active ? DungeonEdge.DoorOpen : DungeonEdge.Door) &&
                    canvas.Map.Wall(tile, 0) == (active ? DungeonWallFeature.LeverOn : DungeonWallFeature.LeverOff),
                    "A fixture lost its current state.");
                Require(pulses.Count == expected && (expected == 0 || pulses.Contains(int.MinValue + tile * 4)),
                    $"Expected {expected} pulses, got {pulses.Count} (effects {enabled}, restored {restored}).");
            }
            Frame(false, true, false, 0);
            Frame(true, true, false, 2);
            Frame(false, true, false, 2);
            Frame(true, true, true, 0);
            Frame(false, false, false, 0);
            Frame(true, false, false, 0);
        }
        finally { window.Close(); }
    }

    private static void Require(bool good, string message)
    {
        if (!good) throw new InvalidOperationException(message);
    }
}
