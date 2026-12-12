#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class MapperInfoWindow : Window
{
    private static readonly Brush PanelBackground = new SolidColorBrush(Color.FromRgb(26, 42, 51));
    private static readonly Brush TextColor = new SolidColorBrush(Color.FromRgb(229, 237, 241));
    private static readonly Brush SecondaryColor = new SolidColorBrush(Color.FromRgb(190, 211, 221));
    private readonly TabControl tabs = new() { Background = PanelBackground };
    private readonly Button close = new() { Padding = new Thickness(14, 5, 14, 5), HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock tagline = new() { TextWrapping = TextWrapping.Wrap, Foreground = SecondaryColor, Margin = new Thickness(0, 3, 0, 12) };

    internal MapperInfoWindow(bool english)
    {
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(635, SystemParameters.WorkArea.Height * .9);
        MinWidth = 315;
        MinHeight = 245;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.FromRgb(16, 25, 31));
        Foreground = TextColor;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;

        var root = new DockPanel { Margin = new Thickness(16) };
        var intro = new StackPanel();
        var name = new TextBlock { Text = "WhereAreWe Companion", FontSize = 24, FontWeight = FontWeights.SemiBold };
        AutomationProperties.SetHeadingLevel(name, AutomationHeadingLevel.Level1);
        intro.Children.Add(name);
        intro.Children.Add(tagline);
        AddDocked(root, intro, Dock.Top);

        close.Margin = new Thickness(0, 10, 0, 0);
        close.Click += (_, _) => Close();
        AddDocked(root, close, Dock.Bottom);
        root.Children.Add(tabs);
        Content = root;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Close();
        };
        SetLanguage(english);
    }

    private static void AddDocked(DockPanel parent, UIElement child, Dock dock)
    {
        DockPanel.SetDock(child, dock);
        parent.Children.Add(child);
    }

    internal void SetLanguage(bool english)
    {
        string L(string de, string en) => english ? en : de;
        int previous = tabs.SelectedIndex;
        tabs.Items.Clear();
        Title = L("Über WhereAreWe Companion", "About WhereAreWe Companion");
        close.Content = L("Schließen", "Close");
        tagline.Text = L("Dein Begleiter für klassische Rollenspiele", "Your companion for classic role-playing games");

        var basic = AddTab(L("Funktionen", "Features"));
        Add(basic, L("Live-Karte", "Live map"), L("Zeigt Position, Blickrichtung und erkundete Bereiche. Welche Wände, Türen, Treppen und weiteren Symbole sichtbar sind, hängt vom Spiel ab.", "Shows position, facing and explored areas. Available walls, doors, stairs and other symbols depend on the game."));
        Add(basic, L("Eigene Kartenansicht", "Your map view"), L("Mit dem Mausrad zoomen, die Karte ziehen oder der Gruppe folgen. Presets ändern Wände, Boden und Hintergrund gemeinsam. Kartennebel und viele Symbole lassen sich separat einstellen.", "Zoom with the mouse wheel, drag the map or follow the party. Presets change walls, floor and background together. Map fog and many icons can be adjusted separately."));
        Add(basic, L("Marker, Notizen und Bibliothek", "Markers, notes and library"), L("Rechtsklick auf ein Kartenfeld setzt Marker oder Notizen. Die Kartenbibliothek sammelt erkundete Karten und verfügbare Referenzkarten. Referenzkarten können Spoiler enthalten.", "Right-click a map tile to add a marker or note. The map library collects explored maps and available reference maps. Reference maps may contain spoilers."));
        Add(basic, L("Spieloptionen", "Game options"), L("Je nach Spiel stehen Zusatzhilfen bereit, etwa Zauberlisten und Komplettlösungen bei der Nordlandtrilogie, ein Gegenstandslexikon bei Lands of Lore oder die Inselübersicht bei Grimrock 2.", "Extras depend on the game: for example, spell lists and walkthroughs for Realms of Arkania, an item guide for Lands of Lore, or the island overview in Grimrock 2."));

        var games = AddTab(L("Spiele", "Games"));
        Add(games, "Eye of the Beholder I & II", L("DOS-Ausgaben mit von GOG mitgelieferter DOSBox oder ScummVM 2026.4.0 (Windows x64).", "DOS editions with GOG-bundled DOSBox or ScummVM 2026.4.0 (Windows x64)."));
        Add(games, "Eye of the Beholder III: Assault on Myth Drannor", L("Englische GOG-Ausgabe mit mitgelieferter DOSBox. Der Mapper speichert seine Erkundung je Spielstand, wenn er beim Speichern mitläuft.", "English GOG edition with bundled DOSBox. The mapper tracks exploration per save when it is open while you save."));
        Add(games, "Might and Magic I & II", L("Getestete GOG-DOSBox-Ausgaben.", "Tested GOG DOSBox editions."));
        Add(games, "Might and Magic III: Isles of Terra", L("DOS-Ausgaben mit von GOG mitgelieferter DOSBox.", "DOS editions with GOG-bundled DOSBox."));
        Add(games, "Might and Magic IV–V: World of Xeen", L("ScummVM 2026.4.0 (DE/EN, Windows x64) oder GOG World of Xeen (DE und englische CD-Ausgabe) mit Original-DOSBox 0.74-3.", "ScummVM 2026.4.0 (DE/EN, Windows x64) or GOG World of Xeen (DE and English CD edition) with original DOSBox 0.74-3."));
        Add(games, L("Das Schwarze Auge: Nordlandtrilogie (Classic)", "Realms of Arkania trilogy (Classic)"),
            L("Schicksalsklinge, Sternenschweif und Schatten über Riva. Getestete Steam-Classic-Ausgaben (DE/EN) mit DOSBox.",
              "Blade of Destiny, Star Trail and Shadows over Riva. Tested Steam Classic editions (DE/EN) with DOSBox."));
        Add(games, "Lands of Lore: The Throne of Chaos", L("DOS-CD auf Deutsch und Englisch mit der von GOG mitgelieferten DOSBox oder ScummVM 2026.4.0 (Windows x64).", "German and English DOS CD with GOG-bundled DOSBox or ScummVM 2026.4.0 (Windows x64)."));
        Add(games, "Legend of Grimrock 1 & 2", L("Windows-Steam-Ausgaben, Builds 687244 und 588981. Lade den Spielstand im Spiel, damit der Mapper bei Bedarf dessen Kartendaten lesen kann.", "Windows Steam editions, builds 687244 and 588981. Load a save in the game so the mapper can read its map data when needed."));
        Add(games, "Underkeep", L("Windows-Steam-Ausgabe, Build 26770834. Kartenbeschriftungen auf Deutsch und Englisch.", "Windows Steam edition, build 26770834. Map labels in German and English."));

        var start = AddTab(L("Erste Schritte", "Getting started"));
        Add(start, L("1. Spiel und Mapper öffnen", "1. Open the game and the mapper"), L("Starte das Spiel separat und beginne eine Partie oder lade einen Spielstand im Spiel. Die Live-Karte erscheint, sobald der Mapper eine unterstützte Partie erkannt hat.", "Start the game separately and begin a new game or load a save in the game. The live map appears when the mapper detects a supported session."));
        Add(start, L("2. Ohne Spiel ausprobieren", "2. Try it without a game"), L("„Beispielkarte“ öffnet eine Vorschau zum Ausprobieren der Kartenwerkzeuge. Unter „Mehr → Hilfe“ findest du die Bedienung im Detail.", "“Example map” opens a preview where you can try the mapping tools. Find detailed controls under “More → Help”."));
        string version = typeof(MapperInfoWindow).Assembly.GetName().Version?.ToString(3) ?? "–";
        Add(start, L("Version und Mitwirkende", "Version and credits"), L($"Mapper-Version {version}. Einige Spielanbindungen und Kartenbuchdaten stammen aus Eric VanHeests ursprünglichem WhereAreWe und aus unserem WhereAreWe-Fork. Unser Fork ergänzt das Original um ScummVM-Unterstützung für kompatible Spiele. Einige Symbolformen sind von John Novaks Gridmonger inspiriert.", $"Mapper version {version}. Some adapters and map book data come from Eric VanHeest's original WhereAreWe and from our WhereAreWe fork. Our fork adds ScummVM support for compatible games. Some symbol shapes are inspired by John Novak's Gridmonger."));

        AddHistoryTab(english);
        tabs.SelectedIndex = Math.Clamp(previous, 0, tabs.Items.Count - 1);
    }

    private IReadOnlyList<MapperUpdates.ReleaseNote>? releaseHistory;

    private void AddHistoryTab(bool english)
    {
        string L(string de, string en) => english ? en : de;
        var sections = AddTab(L("Versionsverlauf", "Release history"));

        var load = new Button { Content = L("Versionsverlauf laden", "Load release history"),
            HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 4, 10, 4) };
        sections.Children.Add(load);
        void Render()
        {
            sections.Children.Clear();
            if (releaseHistory is { Count: > 0 })
            {
                foreach (var release in releaseHistory)
                {
                    var note = MapperUpdates.LocalizedNotes(release.Notes, english);
                    Add(sections, release.Tag, note.Length > 0 ? note :
                        L("Kein Änderungsprotokoll hinterlegt.", "No release notes were provided."));
                }
            }
            else Add(sections, L("Versionsverlauf", "Release history"),
                L("Keine veröffentlichten Versionen gefunden.", "No published versions found."));
        }

        if (releaseHistory != null) { Render(); return; }
        async Task Load()
        {
            if (!load.IsEnabled || releaseHistory != null) return;
            load.IsEnabled = false;
            load.Content = L("Lädt …", "Loading…");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            try
            {
                releaseHistory = await MapperUpdates.HistoryAsync(timeout.Token);
                Render();
            }
            catch (Exception ex) when (ex is System.IO.IOException or System.IO.InvalidDataException or
                System.Net.Http.HttpRequestException or System.Text.Json.JsonException or OperationCanceledException or InvalidOperationException)
            {
                load.IsEnabled = true;
                load.Content = L("Nicht verfügbar. Erneut versuchen", "Unavailable. Try again");
            }
        }

        load.Click += async (_, _) => await Load();
        sections.Loaded += async (_, _) => await Load();
    }

    private StackPanel AddTab(string title)
    {
        var sections = new StackPanel { Margin = new Thickness(12, 12, 16, 12) };
        var view = new ScrollViewer
        {
            Content = sections, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Background = PanelBackground
        };
        tabs.Items.Add(new TabItem { Header = title, Content = view });
        return sections;
    }

    private static void Add(Panel parent, string title, string body)
    {
        var heading = new TextBlock
        {
            Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = TextColor,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level2);
        parent.Children.Add(heading);
        parent.Children.Add(new TextBlock
        {
            Text = body, Foreground = SecondaryColor, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 15)
        });
    }
}
