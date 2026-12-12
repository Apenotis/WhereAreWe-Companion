#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WhereAreWe.Wpf;

internal sealed class DarkMoonItemGuideWindow : CompanionHelpWindow
{
    internal sealed record Entry(string GermanName, string EnglishName, string GermanEffect, string EnglishEffect);

    // GOG ITEM.DAT names plus independently worded effects checked against the SSI clue book.
    internal static IReadOnlyList<Entry> Entries { get; } =
    [
        new("Grauer Schlüssel", "Grey Key",
            "Passt zu den grauen Schlössern in den Katakomben.",
            "Fits matching grey locks in the catacombs."),
        new("Totenkopfschlüssel", "Skull Key",
            "Der Schädelschlüssel öffnet die passenden Totenkopfschlösser in den Katakomben.",
            "Opens matching skull locks in the catacombs."),
        new("Darkmoon-Schlüssel", "Dark Moon Key",
            "Im dritten Silberturm steuern vier einzelne Schlösser dieselbe Tür. Pro Schloss wird ein Darkmoon-Schlüssel gebraucht.",
            "On Silver Tower level 3, four separate locks control the same door. Each lock takes one Dark Moon Key."),
        new("Kristallschlüssel", "Crystal Key",
            "Öffnet das zugehörige Schloss. Die Treppe hinter der durchsichtigen Barriere im dritten Azurturm benötigt zusätzlich einen Muschelschlüssel.",
            "Opens the matching lock. The stairway behind the transparent barrier on Azure Tower level 3 also needs a Shell Key."),
        new("Muschelschlüssel", "Shell Key",
            "Der Schlüssel für das Muschelschloss. An der durchsichtigen Barriere im dritten Azurturm wird er zusammen mit einem Kristallschlüssel gebraucht.",
            "Fits the shell lock. The transparent barrier on Azure Tower level 3 needs this key as well as a Crystal Key."),
        new("Edelstein der Seele", "Soul Gem",
            "Einer der drei roten Steine, die gemeinsam in die Wandgravur auf Azurturm-Ebene II gehören.",
            "One of three red gems placed together in the wall engraving on Azure Tower level 2."),
        new("Edelstein des Herzens", "Heart Gem",
            "Öffnet die Tür an der Wandgravur im zweiten Azurturm nur zusammen mit den Steinen des Körpers und der Seele.",
            "Opens the door by the engraving on Azure Tower level 2 only when combined with the Body Gem and Soul Gem."),
        new("Edelstein des Körpers", "Body Gem",
            "Der Körperstein ist Teil des Dreiersatzes für die Wandgravur im zweiten Azurturm.",
            "The Body Gem is part of the three-piece set for the engraving on Azure Tower level 2."),
        new("Jhonas’ Umhang", "Jhonas' Cloak",
            "Schutzumhang +2. Laut SSI verkürzt er außerdem die Erholungszeit zwischen Angriffen, wenn ihn eine Kämpferfigur trägt.",
            "Cloak of protection +2. SSI also describes faster recovery between attacks when worn by a fighter."),
        new("Kupferschlüssel", "Copper Key",
            "Öffnet ein passendes Kupferschloss. Nicht jeder Schlüssel passt in jedes Schloss.",
            "Opens a matching copper lock. Different locks may need different keys."),
        new("Retropelet-Samen", "Tropelet Seed",
            "In die passende Vertiefung gelegt, lässt der Samen einen Teleporter entstehen. Stell dich beim Einsetzen nicht auf das Feld.",
            "Place the seed in the matching floor indentation to create a teleporter. Stand off the tile when placing it."),
        new("Auge von Talon", "Eye of Talon",
            "Eines von drei Talon-Teilen für das Siegel zum Purpurturm. Im zweiten Azurturm genügt kurzes Einsetzen: Nimm das Auge anschließend wieder mit.",
            "One of three Talon pieces used on the Crimson Tower seal. On Azure Tower level 2, insert the Eye briefly and take it with you again."),
        new("Heft von Talon", "Hilt of Talon",
            "Das Griffstück gehört zusammen mit Auge und Zunge in das Siegel zum Purpurturm.",
            "The hilt goes into the Crimson Tower seal along with the eye and tongue."),
        new("Zunge von Talon", "Talon's Tongue",
            "Gehört zusammen mit Auge und Heft in das Siegel zum Purpurturm.",
            "Goes into the Crimson Tower seal along with the eye and hilt."),
        new("Steinjuwel", "Stone Gem",
            "Portalschlüssel: Am Portal in den Tempelquartieren oder im Gefängnis der Frostriesen führt das Steinjuwel in die Katakomben III.",
            "Portal key: At the portal in the temple quarters or frost giant prison, the Stone Gem leads to Catacombs III."),
        new("Steindolch", "Stone Dagger",
            "Portalschlüssel: In den Tempelquartieren führt der Steindolch ins Gefängnis der Frostriesen. Am dortigen Portal bringt er dich zurück in die Tempelquartiere.",
            "Portal key: In the temple quarters, the Stone Dagger leads to the frost giant prison. At the prison portal, it takes you back to the temple quarters."),
        new("Kristallhammer", "Crystal Hammer",
            "Der grüne Kristallhammer +2 kann das Azursiegel im Tempel zerschlagen. Dafür wird er als Waffe benutzt.",
            "The green crystal hammer +2 can break the Azure Seal in the temple. Use the hammer as a weapon."),
        new("Poliertes Schild", "Polished Shield",
            "Der polierte Chromschild +2 verbessert den Schutz. SSI nennt außerdem +2 auf Rettungswürfe gegen die lähmenden Angriffe von Basilisken und Medusen. Sechs dieser Schilde öffnen den Zugang zur vierten Ebene des Azurturms.",
            "The polished chrome shield +2 improves protection. SSI also lists a +2 bonus on saves against basilisk and medusa paralysis attacks. Six of these shields open the way to Azure Tower level 4."),
        new("Amulett des Lebens", "Amulet of Life",
            "Belebt eine verstorbene Figur wieder. Gib es einer lebenden Figur in die Hand und benutze es wie eine Waffe. Eine Ladung.",
            "Brings a dead character back to life. Equip it in a living character's hand and use it like a weapon. One charge."),
        new("Amulett des Todes", "Amulet of Death",
            "Tötet beim Benutzen eine Figur. Nicht mit dem Amulett des Lebens verwechseln. Eine Ladung.",
            "Kills a character when used. Do not confuse it with the Amulet of Life. One charge.")
    ];

    private readonly TextBox query = new() { Padding = new(7, 5, 7, 5), MinWidth = 100 };
    private readonly Button all = new() { Padding = new(8, 5, 8, 5), Margin = new(8, 0, 0, 0) };
    private readonly TextBlock intro = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 10) };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 8, 0, 8) };
    private readonly Button localIcons = new() { Padding = new(8, 4, 8, 4), Margin = new(0, 7, 0, 4), HorizontalAlignment = HorizontalAlignment.Left };
    private readonly CheckBox localNames = new() { Visibility = Visibility.Collapsed, Margin = new(0, 5, 0, 3) };
    private DarkMoonItemIcons.OriginalCatalog? originalCatalog;
    private readonly TextBlock iconStatus = new() { TextWrapping = TextWrapping.Wrap, Opacity = .8 };
    private IReadOnlyDictionary<string, BitmapSource> icons = new Dictionary<string, BitmapSource>();
    private bool triedIcons;
    private readonly StackPanel rows = new();
    private readonly ScrollViewer scroll;
    private bool english;
    private bool allRequested;

    internal DarkMoonItemGuideWindow(bool english)
    {
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(580, SystemParameters.WorkArea.Height * .85);
        MinWidth = 320; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        FontSize = 14;

        var body = new DockPanel { Margin = new(16) };
        var top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top); body.Children.Add(top);
        top.Children.Add(intro);
        var controls = new DockPanel();
        DockPanel.SetDock(all, Dock.Right);
        controls.Children.Add(all); controls.Children.Add(query);
        top.Children.Add(controls); top.Children.Add(localIcons); top.Children.Add(iconStatus); top.Children.Add(localNames); top.Children.Add(status);
        scroll = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(scroll); Content = body;
        query.TextChanged += (_, _) => { allRequested = false; Render(); };
        all.Click += (_, _) => { query.Clear(); allRequested = true; Render(); };
        localIcons.Click += (_, _) => ChooseLocalIcons();
        localNames.Checked += (_, _) => Render();
        localNames.Unchecked += (_, _) => Render();
        Loaded += (_, _) => query.Focus();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        SetLanguage(english);
    }

    private string L(string de, string en) => english ? en : de;

    internal void SetLanguage(bool value)
    {
        english = value;
        Title = L("Darkmoon: Gegenstandslexikon", "Darkmoon: Item reference");
        intro.Text = L("Nachschlagewerk für ausgewählte Gegenstände, kein Inventar. Beschreibungen können Rätselhinweise enthalten.",
            "Reference for selected items, not your inventory. Descriptions may contain puzzle spoilers.");
        localIcons.Content = L("Lokale Originalsymbole laden …", "Load local original icons …");
        localIcons.ToolTip = L("ITEMICN.CPS im eigenen Darkmoon-Spielordner wählen. Es werden keine Dateien kopiert oder hochgeladen.",
            "Choose ITEMICN.CPS from your own Darkmoon game directory. No files are copied or uploaded.");
        localNames.Content = L("Original-Gegenstandsnamen anzeigen", "Show original item names");
        all.IsEnabled = localNames.IsChecked != true;
        ShowIconStatus();
        all.Content = L("Alle Einträge zeigen", "Show all entries");
        var search = L("Gegenstandsname oder Wirkung (DE/EN)", "Item name or effect (DE/EN)");
        query.ToolTip = search;
        AutomationProperties.SetName(query, search);
        Render();
    }

    private void ChooseLocalIcons()
    {
        var dialog = new OpenFileDialog
        {
            Title = L("Darkmoon: lokale ITEMICN.CPS auswählen", "Darkmoon: select the local ITEMICN.CPS"),
            Filter = "Darkmoon (ITEMICN.CPS)|ITEMICN.CPS",
            FileName = "ITEMICN.CPS",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true) LoadLocalIcons(dialog.FileName);
    }

    internal void LoadLocalIcons(string atlas)
    {
        icons = DarkMoonItemIcons.Load(atlas);
        originalCatalog = DarkMoonItemIcons.LoadOriginalCatalog(atlas);
        localNames.Visibility = originalCatalog is null ? Visibility.Collapsed : Visibility.Visible;
        if (originalCatalog is null) localNames.IsChecked = false;
        triedIcons = true;
        ShowIconStatus();
        Render();
    }

    private void ShowIconStatus()
    {
        iconStatus.Text = !triedIcons ? "" : icons.Count == 0
            ? L("Keine passende VGA-Datei gefunden. Alle Texte bleiben verfügbar.",
                "No matching VGA data found. All text remains available.")
            : L($"{icons.Count} Originalsymbole zugeordnet (VGA-Fassung).",
                $"{icons.Count} entries matched to original icons (VGA edition).");
    }

    private void Render()
    {
        rows.Children.Clear();
        var needle = query.Text.Trim();
        const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        bool Match(string field) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(field, needle, comparison) >= 0;
        all.IsEnabled = localNames.IsChecked != true;
        if (localNames.IsChecked == true && originalCatalog is { } catalog)
        {
            var language = catalog.English ? "EN" : "DE";
            var comparer = StringComparer.Create(CultureInfo.GetCultureInfo(catalog.English ? "en-US" : "de-DE"), true);
            var names = catalog.Names.Where(entry => needle.Length == 0 || Match(entry.Name))
                .OrderBy(entry => entry.Name, comparer).ToArray();
            status.Text = L($"Originaldaten ({language}): {names.Length} Namen. Keine vollständige Wirkungs- oder Fundortliste.",
                $"Original data ({language}): {names.Length} names. Not a complete effects or locations guide.");
            foreach (var entry in names)
            {
                string key = NormalizeOriginalName(entry.Name);
                var guide = Entries.SingleOrDefault(x => NormalizeOriginalName(catalog.English ? x.EnglishName : x.GermanName) == key);
                var bullets = new List<string>();
                if (guide is not null) bullets.Add(L(guide.GermanEffect, guide.EnglishEffect));
                else if ((english ? entry.EnglishUse : entry.GermanUse) is { } use) bullets.Add(use);
                bullets.AddRange(entry.Variants.Select(x => L(x.German, x.English)));
                AddRow(entry.Name, bullets.Count == 0 ? null : string.Join("\n", bullets), entry.Art);
            }
            scroll.ScrollToTop();
            return;
        }

        if (needle.Length == 0 && !allRequested)
        {
            status.Text = L("Suchbegriff eingeben oder alle Einträge bewusst öffnen.", "Enter a search term or choose to show all entries.");
            return;
        }
        var entries = Entries.Where(entry => allRequested || Match(entry.GermanName) || Match(entry.EnglishName) ||
            Match(entry.GermanEffect) || Match(entry.EnglishEffect))
            .OrderBy(entry => L(entry.GermanName, entry.EnglishName),
                StringComparer.Create(CultureInfo.GetCultureInfo(english ? "en-US" : "de-DE"), true)).ToArray();
        status.Text = entries.Length == 0 ? L("Keine passenden Einträge.", "No matching entries.") : "";
        foreach (var entry in entries)
            AddRow(L(entry.GermanName, entry.EnglishName), L(entry.GermanEffect, entry.EnglishEffect),
                icons.GetValueOrDefault(entry.EnglishName));
        scroll.ScrollToTop();
    }

    private static string NormalizeOriginalName(string name) =>
        new string(name.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    private void AddRow(string name, string? effect, BitmapSource? icon)
    {
        var row = new StackPanel { Margin = new(0, 0, 0, 12) };
        var title = new TextBlock { Text = name, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (icon is not null)
        {
            var heading = new DockPanel { Margin = new(0, 0, 0, 3) };
            var image = new Image { Source = icon, Width = 32, Height = 32, Margin = new(0, 0, 9, 0) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
            DockPanel.SetDock(image, Dock.Left);
            heading.Children.Add(image);
            heading.Children.Add(title);
            row.Children.Add(heading);
        }
        else row.Children.Add(title);
        if (effect is not null)
            row.Children.Add(new TextBlock { Text = effect, TextWrapping = TextWrapping.Wrap });
        rows.Children.Add(row);
    }
}
