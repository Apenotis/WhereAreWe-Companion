#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class DemoMapChecks
{
    internal static void Run()
    {
        Require(DemoTopology.Reachable(new HashSet<int> { 3, 4 }, 4, 3, (_, _) => true).SetEquals([3]),
            "Topological checks must reject horizontal row wrapping.");
        Require(DemoTopology.Reachable(new HashSet<int> { -3, int.MaxValue }, 4, int.MaxValue, (_, _) => true)
            .SetEquals([int.MaxValue]), "Topological checks must reject overflowing neighbours.");

        string dir = Path.Combine(Path.GetTempPath(), "WhereAreWe-Demo-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        string prefs = Path.Combine(dir, "settings.json");
        File.WriteAllText(prefs, """{"EnglishUi":false,"Theme":5,"FloorPattern":6,"UseDungeonSprites":true,"ShowDungeonFog":true}""");
        var window = new MainWindow(prefs);
        try
        {
            var demo = (Button)window.FindName("DemoButton");
            demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var canvas = (MapCanvas)window.FindName("Overview");
            var upper = canvas.Map!;
            Require(upper.Level == 1 && upper.Tiles.Count >= 140, "Demo must open on the main dungeon level.");
            Verify(upper, 11 * 32 + 5, minimumDeadEnds: 6);
            Require(upper.SavedEdges.Values.Contains(DungeonEdge.Door) && upper.SavedEdges.Values.Contains(DungeonEdge.DoorOpen),
                "Show distinct open and closed doors.");
            Require(upper.SavedFloors.Values.Distinct().Count() >= 5 && upper.SavedWalls.Values.Distinct().Count() >= 7,
                "The example must demonstrate different map symbols, not only walls.");
            var stairs = upper.SavedFloors.Single(x => x.Value == DungeonTileFeature.StairsDown).Key;
            var teleporter = upper.SavedFloors.Single(x => x.Value == DungeonTileFeature.Teleporter).Key;
            Require(canvas.CanJumpTransition?.Invoke(stairs) == true && canvas.CanJumpTransition?.Invoke(teleporter) == true,
                "Both upper-level travel glyphs must be clickable.");
            Capture("Beispielkarte-Kalkstein.png", window);
            var preset = (ComboBox)window.FindName("PalettePicker");
            int oldPreset = preset.SelectedIndex;
            preset.SelectedIndex = 6;
            Require(canvas.UsesQuillWalls && canvas.ObjectStyle("lever") == 8 && canvas.ObjectStyle("button") == 8,
                "Federstein must show the revised lever and button on the real demo map.");
            Capture("Beispielkarte-Federstein.png", window);
            preset.SelectedIndex = oldPreset;

            var go = typeof(MainWindow).GetMethod("FollowMapTransition", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Require((bool)go.Invoke(window, [stairs])!, "Clicking the stairs must reach the archive.");
            var lower = canvas.Map!;
            int arrival = lower.SavedFloors.Single(x => x.Value == DungeonTileFeature.StairsUp).Key;
            Require(lower.Level == 2 && lower.Tiles.Contains(arrival), "Stairs must land on the second level.");
            Verify(lower, arrival, minimumDeadEnds: 3);
            canvas.Fit();
            Capture("Beispielkarte-Unteres-Archiv.png", window);
            Require((bool)go.Invoke(window, [arrival])! && ReferenceEquals(canvas.Map, upper), "Stairs must also lead back.");
            Require((bool)go.Invoke(window, [teleporter])! && ReferenceEquals(canvas.Map, lower), "Teleporter must land below.");
            var returnPortal = lower.SavedFloors.Single(x => x.Value == DungeonTileFeature.Teleporter).Key;
            Require((bool)go.Invoke(window, [returnPortal])! && ReferenceEquals(canvas.Map, upper), "Teleporter must lead back.");
        }
        finally
        {
            window.Close();
            File.Delete(prefs);
            Directory.Delete(dir);
        }
    }

    private static void Verify(LevelMap level, int start, int minimumDeadEnds)
    {
        bool Travel(int block, int side) => level.Edge(block, side) != DungeonEdge.Wall;
        Require(DemoTopology.Reachable(level.Tiles, level.Width, start, Travel).SetEquals(level.Tiles),
            $"Demo level {level.Level} must be connected once its doors open.");
        int exits = 0, forks = 0;
        foreach (int block in level.Tiles)
        {
            int paths = 0;
            for (int side = 0; side < 4; side++)
            {
                int neighbor = DemoTopology.Neighbor(block, level.Width, side);
                var edge = level.Edge(block, side);
                if (level.Tiles.Contains(neighbor))
                    Require(edge == level.Edge(neighbor, side ^ 2), "Interior edges must agree from both sides.");
                else
                    Require(edge == DungeonEdge.Wall, "Unexplored outside cells need an enclosing wall.");
                if (Travel(block, side)) paths++;
            }
            if (paths == 1) exits++;
            if (paths >= 3) forks++;
        }
        Require(exits >= minimumDeadEnds && forks > 5, $"Expected branching corridors, found {exits} dead ends.");
        Require(level.Notes.Keys.All(level.Tiles.Contains) && level.SavedFloors.Keys.All(level.Tiles.Contains) &&
            level.SavedWalls.Keys.All(key => level.Tiles.Contains(key / 4) && level.Edge(key / 4, key % 4) == DungeonEdge.Wall),
            "Every demo annotation and fixture must belong to valid geometry.");
        Console.WriteLine($"PASS demo level {level.Level}: {level.Tiles.Count} connected cells, {exits} dead ends, reciprocal walls and doors.");
    }

    private static void Capture(string name, MainWindow window)
    {
        if (Environment.GetEnvironmentVariable("MAPPER_DEMO_PREVIEW") is not { Length: > 0 } dir)
            return;
        Directory.CreateDirectory(dir);
        // Use the real example-map control, tool rail and legend in the actual app layout.
        var content = (FrameworkElement)window.Content;
        const int width = 1450, height = 880;
        window.Content = null;
        var surface = new Border { Background = window.Background, Resources = window.Resources, Child = content };
        System.Windows.Documents.TextElement.SetFontFamily(surface, window.FontFamily);
        System.Windows.Documents.TextElement.SetFontSize(surface, window.FontSize);
        System.Windows.Documents.TextElement.SetForeground(surface, window.Foreground);
        try
        {
            surface.Measure(new Size(width, height));
            surface.Arrange(new Rect(0, 0, width, height));
            surface.UpdateLayout();
            var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            image.Render(surface);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var stream = File.Create(Path.Combine(dir, name));
            encoder.Save(stream);
        }
        finally
        {
            surface.Child = null;
            window.Content = content;
        }
    }

    private static void Require(bool expected, string message)
    {
        if (!expected)
            throw new InvalidOperationException(message);
    }
}
