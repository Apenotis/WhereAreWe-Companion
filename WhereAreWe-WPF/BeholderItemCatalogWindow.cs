#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal sealed class BeholderItemCatalogWindow : CompanionHelpWindow
{
    private readonly bool english;
    private readonly TextBox search = new() { Name = "BeholderItemSearch", Padding = new(7, 5, 7, 5) };
    private readonly CheckBox originalNames = new() { Name = "BeholderOriginalItemMode", IsEnabled = false, Margin = new(0, 7, 0, 0) };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 8, 0, 6) };
    private readonly StackPanel rows = new() { Name = "BeholderItemRows" };
    private readonly ScrollViewer scroll;
    private BeholderItemCatalog.Data? catalog;
    private IReadOnlyDictionary<string, BitmapSource> icons = new Dictionary<string, BitmapSource>();
    private bool allRequested, sourceAttempted;

    internal BeholderItemCatalogWindow(bool english)
    {
        this.english = english;
        Title = "Eye of the Beholder I: " + L("Gegenstandslexikon", "Item reference");
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(590, SystemParameters.WorkArea.Height * .9);
        MinWidth = 315; MinHeight = 250; FontSize = 14;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new(14) };
        var top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        top.Children.Add(new TextBlock
        {
            Text = L("Nachschlagewerk, kein Inventar. Gegenstandswirkungen können Spoiler enthalten.",
                "Reference guide, not inventory. Item effects may contain spoilers."),
            TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 9)
        });
        var filter = new DockPanel();
        var all = new Button { Name = "BeholderShowCuratedItems", Content = L("Alle anzeigen", "Show all"), Padding = new(8, 4, 8, 4), Margin = new(8, 0, 0, 0) };
        DockPanel.SetDock(all, Dock.Right); filter.Children.Add(all); filter.Children.Add(search);
        AutomationProperties.SetName(search, L("Gegenstände suchen", "Find items"));
        top.Children.Add(filter);
        var load = new Button
        {
            Content = L("Eigene Originaldaten öffnen …", "Open your original game data …"),
            ToolTip = L("Liest ausschließlich lokale Spieldaten. Es werden keine Originaldateien kopiert oder hochgeladen.",
                "Reads local game files only. No original files are copied or uploaded."),
            Margin = new(0, 8, 0, 1), Padding = new(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left
        };
        top.Children.Add(load);
        originalNames.Content = L("Original-Gegenstandsindex anzeigen (Spoiler)", "Show original item index (spoilers)");
        top.Children.Add(originalNames); top.Children.Add(status);
        scroll = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        root.Children.Add(scroll); Content = root;

        load.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = L("ITEM.DAT, ITEMICN.CPS oder EOBDATA6.PAK aus dem Spielordner auswählen",
                    "Select ITEM.DAT, ITEMICN.CPS or EOBDATA6.PAK from the game folder"),
                Filter = "Eye of the Beholder I|ITEM.DAT;ITEMICN.CPS;EOBDATA6.PAK",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) == true) LoadLocal(dialog.FileName);
        };
        search.TextChanged += (_, _) => { allRequested = false; Render(); };
        all.Click += (_, _) => { search.Clear(); allRequested = true; Render(); };
        originalNames.Checked += (_, _) => { all.IsEnabled = false; Render(); };
        originalNames.Unchecked += (_, _) => { all.IsEnabled = true; Render(); };
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; Close(); } };
        Loaded += (_, _) => search.Focus();
        Render();
    }

    internal void LoadLocal(string path)
    {
        catalog = BeholderItemCatalog.Read(path);
        icons = BeholderItemIcons.Read(path);
        sourceAttempted = true;
        originalNames.IsEnabled = catalog is not null;
        if (catalog is null) originalNames.IsChecked = false;
        Render();
    }

    private string L(string de, string en) => english ? en : de;

    private void Render()
    {
        rows.Children.Clear();
        var needle = search.Text.Trim();
        const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        bool Match(string field) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(field, needle, comparison) >= 0;
        var curated = BeholderReferenceWindow.Items;
        if (catalog is { } data && originalNames.IsChecked == true)
        {
            var listed = data.Entries.Where(x => needle.Length == 0 || Match(x.Name) ||
                x.Variants.Any(v => Match(v.De) || Match(v.En))).OrderBy(x => x.Name, Sort(data.English)).ToArray();
            string locale = data.English ? "EN" : "DE";
            status.Text = L($"{listed.Length} Originalnamen ({locale}); Werte bezeichnen belegte Varianten.",
                $"{listed.Length} original names ({locale}); values describe verified variants.");
            foreach (var item in listed)
            {
                string key = Normalize(item.Name);
                var guide = curated.FirstOrDefault(x => Normalize(x.Name.Text(data.English)) == key);
                string? basic = guide.Description?.Text(english) ?? (english ? item.En : item.De);
                var descriptions = (basic is null ? Enumerable.Empty<string>() : [basic])
                    .Concat(item.Variants.Select(x => L(x.De, x.En)));
                Add(item.Name, string.Join("\n", descriptions), item.Art);
            }
        }
        else
        {
            if (needle.Length == 0 && !allRequested)
            {
                status.Text = sourceAttempted && catalog is null && icons.Count == 0
                    ? L("Ausgabe nicht erkannt. Das zweisprachige Lexikon bleibt verfügbar.", "Edition not recognized. The bilingual guide remains available.")
                    : L("Suchbegriff eingeben oder alle Spezialgegenstände bewusst öffnen.", "Enter a search term or choose to reveal the specialist items.");
                return;
            }
            var entries = curated.Where(x => allRequested || Match(x.Name.De) || Match(x.Name.En) || Match(x.Description.De) || Match(x.Description.En))
                .OrderBy(x => x.Name.Text(english), Sort(english)).ToArray();
            status.Text = entries.Length == 0 ? L("Keine passenden Einträge.", "No matching entries.") : "";
            foreach (var item in entries) Add(item.Name.Text(english), item.Description.Text(english), icons.GetValueOrDefault(item.Name.En));
        }
        scroll.ScrollToTop();
    }

    private static StringComparer Sort(bool english) => StringComparer.Create(CultureInfo.GetCultureInfo(english ? "en-US" : "de-DE"), true);
    private static string Normalize(string input) => new(input.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    private void Add(string name, string detail, BitmapSource? art)
    {
        var row = new StackPanel { Margin = new(0, 0, 0, 12) };
        var heading = new DockPanel();
        if (art is not null)
        {
            var image = new Image { Source = art, Width = 32, Height = 32, Margin = new(0, 0, 8, 0) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
            DockPanel.SetDock(image, Dock.Left); heading.Children.Add(image);
        }
        heading.Children.Add(new TextBlock
        { Text = name, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(heading);
        if (detail.Length > 0) row.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap });
        rows.Children.Add(row);
    }
}
