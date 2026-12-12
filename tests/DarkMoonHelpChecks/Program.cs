using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class DarkMoonHelpChecks
{
    [STAThread]
    public static void Main()
    {
        foreach (bool english in new[] { false, true })
        {
            CheckOfflineWalkthrough(english);
            var explored = new HashSet<(int Level, int Tile)>();
            (int Level, int Tile)? marked = null;
            var window = new DarkMoonHintsWindow(english, 1, (level, tile) => explored.Contains((level, tile)),
                (level, tile) => marked = (level, tile), () => marked = null);
            try
            {
                var layout = (DockPanel)window.Content;
                var topic = layout.Children.OfType<StackPanel>().Single().Children.OfType<ComboBox>().Single();
                var buttons = layout.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
                var steps = (StackPanel)layout.Children.OfType<ScrollViewer>().Single().Content;
                var reveal = buttons[0];
                var map = buttons[2];
                void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                void Advance() { for (int i = 0; i < 3; i++) Click(reveal); }
                void Check(bool yes, string name) { if (!yes) throw new InvalidOperationException(name); }

                Check(topic.Items.Count == 2 && topic.SelectedIndex == 0 && steps.Children.Count == 0, "Default topic");
                explored.Add((1, 526));
                Advance();
                Check(map.Visibility == Visibility.Collapsed, "Unrelated topic cannot use pit anchor");
                topic.SelectedIndex = 1;
                Check(steps.Children.Count == 0, "Topic change hides previous hints");
                for (int i = 0; i < 2; i++)
                {
                    Click(reveal);
                    Click(map); // Even a stale queued click cannot bypass the validation.
                    Check(marked == null && map.Visibility == Visibility.Collapsed, "No early map spoiler");
                }
                explored.Clear();
                Click(reveal);
                Check(((TextBlock)steps.Children[2]).Text.Contains(english ? "pressure plate" : "Druckplatte"), "Localized solution");
                Check(map.Visibility == Visibility.Collapsed, "No fog spoiler");
                Click(map);
                Check(marked == null, "No synthetic click through fog");
                explored.Add((1, 526));
                window.RefreshMapButton();
                Check(map.Visibility == Visibility.Visible, "Show explored lever");
                Click(map);
                Check(marked == (1, 526), "Actual source tile");
                explored.Clear();
                window.RefreshMapButton();
                Check(marked == null && map.Visibility == Visibility.Collapsed, "Rollback clears marker");
                explored.Add((1, 526));
                window.RefreshMapButton();
                Click(map);
                topic.SelectedIndex = 0;
                Check(marked == null && steps.Children.Count == 0, "Topic switch clears visible marker");

                window.SetLevel(2);
                explored.Add((2, 355));
                Advance();
                Click(map);
                Check(marked == (2, 355), "West-wall lever source tile");
                window.SetLevel(3);
                Check(marked == null && steps.Children.Count == 0 && topic.Visibility == Visibility.Collapsed, "Area switch clears spoilers");
            }
            finally { window.Close(); }
        }
        Console.WriteLine("PASS Darkmoon DE/EN: two Catacombs I topics; explicit step 3; explored source anchors; no fog or stale markers.");
    }

    private static void CheckOfflineWalkthrough(bool english)
    {
        var chapters = DarkMoonClueBookWindow.Chapters;
        if (chapters.Count != 17 || DarkMoonOfflineWalkthrough.Count != chapters.Count)
            throw new InvalidOperationException("Each of the 17 chapters must have offline content.");
        var window = new DarkMoonClueBookWindow(english, 7);
        try
        {
            var root = (DockPanel)window.Content;
            var list = root.Children.OfType<ListBox>().Single();
            var text = (TextBlock)root.Children.OfType<ScrollViewer>().Single().Content;
            var reveal = root.Children.OfType<WrapPanel>().Single().Children.OfType<Button>()
                .Single(x => x.Name == "DarkMoonRevealOffline");
            if (chapters[list.SelectedIndex].Level != 7)
                throw new InvalidOperationException("Current area is not selected.");
            string hidden = text.Text;
            var seen = new HashSet<string>();
            // No browser button, network or filesystem source is used.
            foreach (int i in Enumerable.Range(0, chapters.Count))
            {
                list.SelectedIndex = i;
                if (text.Text != hidden || !reveal.IsEnabled)
                    throw new InvalidOperationException("Changing chapters must hide the previous answer.");
                reveal.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var chapter = chapters[i];
                var guide = DarkMoonOfflineWalkthrough.For(chapter);
                var localized = guide.Text(english);
                if (guide.German == guide.English || localized.Length < 100 || !seen.Add(localized) ||
                    text.Text != chapter.Label(english) + "\n\n" + localized || reveal.IsEnabled)
                    throw new InvalidOperationException("Missing, repeated or not localized chapter content.");
            }
            list.SelectedIndex = -1;
            if (reveal.IsEnabled || text.Text != hidden)
                throw new InvalidOperationException("No selection must not show a stale spoiler.");
        }
        finally { window.Close(); }
        Console.WriteLine($"PASS Darkmoon offline {(english ? "EN" : "DE")}: all 17 chapter selections and reveals, no external click.");
    }
}
