#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class EobSpellLibraryWindow : CompanionHelpWindow
{
    internal int Part { get; }
    private readonly string gameTitle;
    private readonly IReadOnlyList<EobSpellLibraryData.Spell> spells;
    private readonly TextBox query = new() { Padding = new(7, 5, 7, 5), MinWidth = 100 };
    private readonly ComboBox school = new() { MinWidth = 112, Margin = new(10, 0, 0, 0) };
    private readonly TextBlock summary = new() { Margin = new(0, 10, 0, 9), TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel rows = new();
    private readonly ScrollViewer scroll;
    private bool english;
    private bool settingLanguage;

    internal EobSpellLibraryWindow(int part, string gameTitle, bool english)
    {
        Part = part;
        this.gameTitle = gameTitle;
        spells = EobSpellLibraryData.ForGame(part);
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(620, SystemParameters.WorkArea.Height * 0.88);
        MinWidth = 310; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        var body = new DockPanel { Margin = new(16), LastChildFill = true };
        var top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top); body.Children.Add(top);
        var filter = new DockPanel();
        DockPanel.SetDock(school, Dock.Right);
        filter.Children.Add(school); filter.Children.Add(query);
        top.Children.Add(filter); top.Children.Add(summary);
        scroll = new ScrollViewer
        {
            Content = rows, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        body.Children.Add(scroll); Content = body;
        query.TextChanged += (_, _) => Render();
        school.SelectionChanged += (_, _) => { if (!settingLanguage) Render(); };
        Loaded += (_, _) => query.Focus();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        SetLanguage(english);
    }

    private string Ui(string de, string en) => english ? en : de;
    private string SchoolName(string value) => value switch
    {
        "Mage" => Ui("Magier", "Mage"),
        "Cleric" => Ui("Kleriker", "Cleric"),
        _ => Ui("Klassenfähigkeiten", "Class abilities")
    };

    internal void SetLanguage(bool value)
    {
        english = value;
        settingLanguage = true;
        int previous = Math.Max(0, school.SelectedIndex);
        school.Items.Clear();
        foreach (var label in new[] { Ui("Alle Einträge", "All entries"), SchoolName("Mage"), SchoolName("Cleric"), SchoolName("Ability") })
            school.Items.Add(label);
        school.SelectedIndex = previous;
        settingLanguage = false;
        Title = $"{gameTitle} · {Ui("Zauberbibliothek", "Spell library")}";
        query.ToolTip = Ui("Nach Name oder Wirkung suchen (DE/EN)", "Search by name or effect (DE/EN)");
        AutomationProperties.SetName(query, (string)query.ToolTip);
        AutomationProperties.SetName(school, Ui("Eintragskategorie", "Entry category"));
        Render();
    }

    internal static IReadOnlyList<EobSpellLibraryData.Spell> Filter(
        IReadOnlyList<EobSpellLibraryData.Spell> entries, string needle, string? arcana)
    {
        string trimmed = needle.Trim();
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        bool Match(string field) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(field, trimmed, options) >= 0;
        return entries.Where(x => (arcana == null || x.Arcana == arcana)
            && (trimmed.Length == 0 || Match(x.GermanName) || Match(x.EnglishName)
                || Match(x.GermanEffect) || Match(x.EnglishEffect))).ToArray();
    }

    private void Render()
    {
        var filtered = Filter(spells, query.Text, school.SelectedIndex switch { 1 => "Mage", 2 => "Cleric", 3 => "Ability", _ => null });
        summary.Text = filtered.Count == 0 ? Ui("Keine passenden Einträge.", "No matching entries.")
            : Ui($"{filtered.Count} Einträge · Zauber und Klassenfähigkeiten", $"{filtered.Count} entries · spells and class abilities");
        rows.Children.Clear();
        foreach (var group in filtered.GroupBy(s => (s.Arcana, s.Level))
                     .OrderBy(g => g.Key.Arcana == "Mage" ? 0 : g.Key.Arcana == "Cleric" ? 1 : 2).ThenBy(g => g.Key.Level))
        {
            rows.Children.Add(new TextBlock
            {
                Text = group.Key.Arcana == "Ability" ? SchoolName("Ability")
                    : $"{SchoolName(group.Key.Arcana)} · {Ui("Grad", "Level")} {group.Key.Level}",
                Foreground = new SolidColorBrush(Color.FromRgb(173, 210, 197)),
                FontWeight = FontWeights.SemiBold, Margin = new(0, 10, 0, 4)
            });
            foreach (var spell in group.OrderBy(s => Ui(s.GermanName, s.EnglishName), StringComparer.CurrentCultureIgnoreCase))
            {
                var cell = new StackPanel();
                cell.Children.Add(new TextBlock { Text = Ui(spell.GermanName, spell.EnglishName), FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap });
                cell.Children.Add(new TextBlock { Text = Ui(spell.GermanEffect, spell.EnglishEffect), TextWrapping = TextWrapping.Wrap,
                    Margin = new(0, 3, 0, 0) });
                var illustrated = new DockPanel();
                var icon = EobSpellIcon.Create(spell, english);
                DockPanel.SetDock(icon, Dock.Left);
                illustrated.Children.Add(icon);
                illustrated.Children.Add(cell);
                rows.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(28, 42, 48)),
                    CornerRadius = new(5), Padding = new(9, 6, 9, 6), Margin = new(0, 0, 2, 5), Child = illustrated
                });
            }
        }
        scroll.ScrollToTop();
    }
}
