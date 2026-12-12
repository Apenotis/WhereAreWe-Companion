using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BeholderHintChecks
{
    [STAThread]
    public static void Main()
    {
        foreach (bool english in new[] { false, true })
        {
            CheckOfflineChapters(english);
            CheckMythDrannorHints(english);
            var canvas = new MapCanvas { LiveBeholderHintContext = true, Map = PlateMap(1, 566, discovered: true) };
            using var test = new WindowScope(new BeholderReferenceWindow(BeholderReferenceWindow.Page.Hints, english, 1,
                canvas.CanMarkBeholderHintTile, (area, tile) => canvas.MarkBeholderHintTile(area, tile), canvas.ClearBeholderHint));
            var buttons = ((DockPanel)test.Window.Content).Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
            var reveal = buttons.Single(x => x.Name == "BeholderReveal");
            var marker = buttons.Single(x => x.Name == "BeholderHintAnchor");
            Require(marker.Visibility == Visibility.Collapsed, "No marker on opening the dialog.");
            for (int i = 0; i < 2; i++)
            {
                Click(reveal);
                Click(marker);
                Require(canvas.BeholderMarkedTile == null && marker.Visibility == Visibility.Collapsed, "No earlier hints may mark a tile.");
            }
            Click(reveal);
            Require(marker.Visibility == Visibility.Visible && canvas.BeholderMarkedTile == null, "Needs separate map action.");
            Require(((string)marker.Content).Contains(english ? "pressure plate" : "Druckplatte"), "Localized action.");
            Click(marker);
            Require(canvas.BeholderMarkedTile == 566, "Level 1 source plate should appear.");
            canvas.Map = PlateMap(1, 566, discovered: false);
            test.Window.RefreshHintAnchor();
            Click(marker);
            Require(canvas.BeholderMarkedTile == null && marker.Visibility == Visibility.Collapsed, "Exploration rollback removes the marker.");

            canvas.Map = PlateMap(2, 696, discovered: true);
            test.Window.SetLevel(2);
            Require(canvas.BeholderMarkedTile == null && marker.Visibility == Visibility.Collapsed, "Changing level erases stale spoilers.");
            for (int i = 0; i < 3; i++) Click(reveal);
            Click(marker);
            Require(canvas.BeholderMarkedTile == 696, "Level 2 source plate should appear.");
            Require(!canvas.MarkBeholderHintTile(2, 695), "Arbitrary tiles are rejected.");
            canvas.Map = PlateMap(2, 696, discovered: true, isPlate: false);
            test.Window.RefreshHintAnchor();
            Require(canvas.BeholderMarkedTile == null && marker.Visibility == Visibility.Collapsed, "Unexpected map geometry is rejected.");
            canvas.Map = PlateMap(2, 696, discovered: true);
            canvas.LiveBeholderHintContext = false;
            test.Window.RefreshHintAnchor();
            Click(marker);
            Require(canvas.BeholderMarkedTile == null && marker.Visibility == Visibility.Collapsed, "Library preview or another game may not show marks.");
        }
        Console.WriteLine("PASS EOB I/III: bilingual, explicit stage-three anchors, original coordinates, fog, fixture, context and rewind guards.");
    }

    private static void CheckMythDrannorHints(bool english)
    {
        var canvas = new MapCanvas
        {
            LiveMythDrannorHintContext = true,
            Map = PlateMap(3, 494, discovered: false, isPlate: false)
        };
        using var test = new WindowScope(new BeholderReferenceWindow(BeholderReferenceWindow.Page.Hints,
            english, 3, canvas.CanMarkBeholderHintTile,
            (area, tile) => canvas.MarkBeholderHintTile(area, tile), canvas.ClearBeholderHint, mythDrannor: true));
        var dock = (DockPanel)test.Window.Content;
        var list = dock.Children.OfType<ListBox>().Single();
        var output = (TextBlock)dock.Children.OfType<ScrollViewer>().Single().Content;
        var buttons = dock.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
        var reveal = buttons.Single(x => x.Name == "BeholderReveal");
        var marker = buttons.Single(x => x.Name == "BeholderHintAnchor");
        Require(list.SelectedIndex == 0 && !output.Text.Contains(MythDrannorReference.Chapters[0].Route.Text(english)),
            "Runtime level 3 selects Burial Glen, but not its spoiler.");
        Require(((string)marker.Content).Contains(english ? "tomb entrance" : "Grabeingang"), "Localized tomb action.");
        for (int i = 0; i < 3; i++)
        {
            Click(reveal);
            Click(marker);
            Require(marker.Visibility == Visibility.Collapsed && canvas.BeholderMarkedTile == null,
                "Even fully revealed text must not mark an undiscovered tile.");
        }
        canvas.Map = PlateMap(3, 494, discovered: true, isPlate: false);
        test.Window.RefreshHintAnchor();
        Require(marker.Visibility == Visibility.Visible && canvas.BeholderMarkedTile == null, "Needs a separate map action.");
        Click(marker);
        Require(canvas.BeholderMarkedTile == 494 && !canvas.MarkBeholderHintTile(3, 495), "Only the measured approach is valid.");
        canvas.Map = PlateMap(1, 526, discovered: true, isPlate: false);
        test.Window.SetLevel(1);
        Require(list.SelectedIndex == 1 && marker.Visibility == Visibility.Collapsed && canvas.BeholderMarkedTile == null,
            "The live transition preselects Warriors' Tomb I and removes the old marker and spoiler.");
        for (int i = 0; i < 3; i++) Click(reveal);
        Click(marker);
        Require(canvas.BeholderMarkedTile == 526, "Only the measured tomb arrival is valid.");
        canvas.Map = PlateMap(1, 526, discovered: false, isPlate: false);
        test.Window.RefreshHintAnchor();
        Require(marker.Visibility == Visibility.Collapsed && canvas.BeholderMarkedTile == null, "Rewind removes the old discovery and pin.");
        canvas.Map = PlateMap(1, 526, discovered: true, isPlate: false);
        list.SelectedIndex = 0;
        for (int i = 0; i < 3; i++) Click(reveal);
        Require(marker.Visibility == Visibility.Collapsed, "A manually chosen chapter on another area may not point to this map.");
        int[] runtimeByChapter = [3, 1, 2, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14];
        for (int chapter = 0; chapter < runtimeByChapter.Length; chapter++)
        {
            test.Window.SetLevel(runtimeByChapter[chapter]);
            Require(list.SelectedIndex == chapter && marker.Visibility == Visibility.Collapsed
                && !output.Text.Contains(MythDrannorReference.Chapters[chapter].Route.Text(english)),
                "Each matched live map selects the correct chapter without revealing it.");
        }
        test.Window.SetLevel(15);
        Require(list.SelectedIndex == -1 && !reveal.IsEnabled, "An unknown level stays unassigned.");
        list.SelectedIndex = 2;
        for (int i = 0; i < 3; i++) Click(reveal);
        Require(marker.Visibility == Visibility.Collapsed && output.Text.EndsWith(MythDrannorReference.Chapters[2].Route.Text(english)),
            "Manual hints remain readable without guessed markers.");
        canvas.LiveMythDrannorHintContext = false;
        Require(!canvas.MarkBeholderHintTile(1, 526), "Library/replay views may not show marks.");
    }

    private static void CheckOfflineChapters(bool english)
    {
        using var test = new WindowScope(new BeholderReferenceWindow(BeholderReferenceWindow.Page.Walkthrough, english, 6));
        var dock = (DockPanel)test.Window.Content;
        var list = dock.Children.OfType<ListBox>().Single();
        var output = (TextBlock)dock.Children.OfType<ScrollViewer>().Single().Content;
        var reveal = dock.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single(x => x.Name == "BeholderReveal");
        Require(list.Items.Count == 12 && list.SelectedIndex == 5, "Start on the matching chapter.");
        var routes = new HashSet<string>();
        for (int i = 0; i < 12; i++)
        {
            list.SelectedIndex = i;
            var route = BeholderReferenceWindow.Chapters[i].Route.Text(english);
            Require(reveal.IsEnabled && routes.Add(route) && !output.Text.Contains(route), "No automatic chapter spoilers.");
            Click(reveal);
            Require(!reveal.IsEnabled && output.Text.EndsWith(route), "Each localized chapter must open offline.");
        }
    }

    private static LevelMap PlateMap(int level, int tile, bool discovered, bool isPlate = true)
    {
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        if (isPlate) for (int side = 0; side < 4; side++) blocks[tile * 12 + side] = 28;
        var flags = new byte[DungeonGeometry.WallFlagCount];
        flags[0] = flags[28] = 1;
        var map = new LevelMap { Level = level, Geometry = new DungeonGeometry(blocks, flags) };
        if (discovered) map.Tiles.Add(tile);
        return map;
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Require(bool expected, string message) { if (!expected) throw new InvalidOperationException(message); }
    private sealed record WindowScope(BeholderReferenceWindow Window) : IDisposable { public void Dispose() => Window.Close(); }
}


