#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WhereAreWe.Wpf;

internal sealed class MapLibraryWindow : Window
{
    internal sealed record Entry(int Level, string Label, bool Explored = false, string? AlternateLabel = null, bool Archived = false);

    private readonly TextBox search = new() { Margin = new(0, 0, 0, 8) };
    private readonly ListBox maps = new() { DisplayMemberPath = nameof(Entry.Label) };

    internal Entry? SelectedMap => maps.SelectedItem as Entry;

    internal MapLibraryWindow(string gameTitle, Entry[] entries, bool english, bool hideReferencesByDefault = false)
    {
        string L(string de, string en) => english ? en : de;
        Title = $"{L("Kartenbibliothek", "Map library")} · {gameTitle}";
        Width = 560;
        Height = 570;
        MinWidth = 360;
        MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var panel = new DockPanel { Margin = new(16) };
        var filters = new StackPanel();
        bool hasReferences = entries.Any(entry => !entry.Explored);
        filters.Children.Add(new TextBlock
        {
            Text = hasReferences
                ? L("Die Bibliothek enthält erkundete Karten und Referenzkarten. Referenzkarten können unerforschte Gebiete zeigen (Spoiler). Sie decken nichts auf deiner Live-Karte auf.",
                    "The library contains explored maps and reference maps. Reference maps may show unexplored areas (spoilers). They do not uncover anything on your live map.")
                : L("Hier siehst du die bereits erkundeten Karten dieses Spiels. Bei manchen Spielen gibt es zusätzlich Referenzkarten.",
                    "This shows the areas you have already explored in this game. Some games also have reference maps."),
            TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 6)
        });
        var archiveToggle = new CheckBox
        {
            Name = "ShowArchivedMaps",
            Content = L("Auch Karten aus früheren Partien zeigen", "Show maps from earlier runs too"),
            Margin = new(0, 0, 0, 8)
        };
        var referenceToggle = new CheckBox
        {
            Name = "ShowReferenceMaps",
            Content = L("Auch Referenzkarten zeigen (Spoiler)", "Show reference maps too (spoilers)"),
            Margin = new(0, 0, 0, 8),
            IsChecked = !hideReferencesByDefault
        };
        if (hasReferences && hideReferencesByDefault)
            filters.Children.Add(referenceToggle);

        if (entries.Any(entry => entry.Archived))
            filters.Children.Add(archiveToggle);
        filters.Children.Add(new Label { Content = L("Karte _suchen", "_Find a map"), Target = search });
        filters.Children.Add(search);
        DockPanel.SetDock(filters, Dock.Top);
        panel.Children.Add(filters);

        var footer = new DockPanel { Margin = new(0, 10, 0, 0) };
        var open = new Button { Content = L("Karte öffnen", "Open map"), IsDefault = true, Margin = new(10, 0, 0, 0), Padding = new(12, 4, 12, 4) };
        DockPanel.SetDock(open, Dock.Right);
        footer.Children.Add(open);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        footer.Children.Add(status);
        DockPanel.SetDock(footer, Dock.Bottom);
        panel.Children.Add(footer);
        panel.Children.Add(maps);
        Content = panel;

        void Filter()
        {
            string query = search.Text.Trim();
            var visible = entries.Where(entry => (!entry.Archived || archiveToggle.IsChecked == true) && (entry.Explored || referenceToggle.IsChecked == true)).ToArray();
            var matches = visible.Where(entry => entry.Label.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                entry.AlternateLabel?.Contains(query, StringComparison.CurrentCultureIgnoreCase) == true).ToArray();
            maps.ItemsSource = matches;
            maps.SelectedIndex = matches.Length > 0 ? 0 : -1;
            status.Text = visible.Length == 0
                ? L("Für dieses Spiel sind noch keine Karten gespeichert.", "No maps have been saved for this game yet.")
                : matches.Length == 0
                    ? L("Keine passende Karte gefunden.", "No matching maps found.")
                    : L($"Karten: {matches.Length}", $"Maps: {matches.Length}");
        }

        search.TextChanged += (_, _) => Filter();
        archiveToggle.Checked += (_, _) => Filter();
        archiveToggle.Unchecked += (_, _) => Filter();
        referenceToggle.Checked += (_, _) => Filter();
        referenceToggle.Unchecked += (_, _) => Filter();
        maps.SelectionChanged += (_, _) => open.IsEnabled = SelectedMap != null;
        open.Click += (_, _) => OpenSelection();
        maps.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(maps, source) is ListBoxItem)
                OpenSelection();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                DialogResult = false;
        };

        Filter();
        open.IsEnabled = SelectedMap != null;
    }

    private void OpenSelection()
    {
        if (SelectedMap != null)
            DialogResult = true;
    }
}
