#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WhereAreWe.Wpf;

internal sealed class MapLibraryWindow : Window
{
    internal sealed record Entry(int Level, string Label, bool Explored = false, string? AlternateLabel = null);

    private readonly TextBox search = new() { Margin = new(0, 0, 0, 8) };
    private readonly ListBox maps = new() { DisplayMemberPath = nameof(Entry.Label) };

    internal Entry? SelectedMap => maps.SelectedItem as Entry;

    internal MapLibraryWindow(string gameTitle, Entry[] entries)
    {
        Title = $"Kartenbibliothek · {gameTitle}";
        Width = 560;
        Height = 570;
        MinWidth = 360;
        MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var panel = new DockPanel { Margin = new(16) };
        var filters = new StackPanel();
        filters.Children.Add(new Label { Content = "Karte _suchen", Target = search });
        filters.Children.Add(search);
        DockPanel.SetDock(filters, Dock.Top);
        panel.Children.Add(filters);

        var footer = new DockPanel { Margin = new(0, 10, 0, 0) };
        var open = new Button { Content = "Karte öffnen", IsDefault = true, Margin = new(10, 0, 0, 0), Padding = new(12, 4, 12, 4) };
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
            var matches = entries.Where(entry => entry.Label.Contains(query, StringComparison.CurrentCultureIgnoreCase) || entry.AlternateLabel?.Contains(query, StringComparison.CurrentCultureIgnoreCase) == true).ToArray();
            maps.ItemsSource = matches;
            maps.SelectedIndex = matches.Length > 0 ? 0 : -1;
            status.Text = entries.Length == 0 ? "Für dieses Spiel sind noch keine Karten gespeichert."
                : matches.Length == 0 ? "Keine passende Karte gefunden."
                : entries.Any(entry => !entry.Explored) ? $"{matches.Length} Karten · Vollständige Karten können Spoiler enthalten."
                : $"{matches.Length} erkundete Karten";
        }

        search.TextChanged += (_, _) => Filter();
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
