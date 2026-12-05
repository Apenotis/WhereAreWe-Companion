using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class MapHelpWindow : Window
{
    internal MapHelpWindow(bool english)
    {
        Title = english ? "WhereAreWe · Help" : "WhereAreWe · Hilfe";
        Width = 540;
        Height = 535;
        MinWidth = 330;
        MinHeight = 250;
        Background = new SolidColorBrush(Color.FromRgb(16, 25, 31));
        Foreground = new SolidColorBrush(Color.FromRgb(229, 237, 241));
        FontSize = 14;
        FontFamily = new FontFamily("Segoe UI");
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new Thickness(18), Background = Background };
        var close = new Button
        {
            Content = english ? "Close" : "Schließen", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(12, 4, 12, 4)
        };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Bottom);
        root.Children.Add(close);

        var sections = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        root.Children.Add(new ScrollViewer
        {
            Content = sections, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        Content = root;

        if (english)
        {
            AddSection(sections, "Connect to a game",
                "Start a supported game and load a save in the game. Open the mapper. The live map appears when the mapper detects the game.",
                "Choose “Example map” to try the controls. Select “Back to live map” to leave the preview.");
            AddSection(sections, "Move around the map",
                "Use the mouse wheel to zoom. Hold the left mouse button and drag to pan. “Follow party” centers the view on the party and follows its movement.",
                "“Fit map” fits the explored area to the window. In Underkeep, “Close view” returns to a readable view of the current area. Choose a level from the dropdown. “Legend” explains the symbols you have discovered.");
            AddSection(sections, "Notes and markers",
                "Right-click a map tile and choose “Edit note” or “Set symbol”. Choose “Delete symbol” to remove the icon, or “Remove marker and note” to remove both.",
                "Click a marker to jump to its note. Open the magnifying glass at the top of the note list to search. Select “All levels” to include every level.");
            AddSection(sections, "Exploration tools",
                "Click a circled stair or teleporter to see its known destination on the map.",
                "“Regions” jumps to a mapped area when available.");
            AddSection(sections, "Map library",
                "“Map library” lists explored maps for the current game and any available reference maps. Reference maps may show unexplored areas but do not reveal them on the live map.",
                "For Underkeep and Grimrock, just load your save in the game. The mapper reads saved map data automatically when it needs it.");
            AddSection(sections, "Appearance and window controls",
                "In Appearance, pick a preset to load its walls, floor and background. Choose a paper texture under Background, or click Color to open the color wheel. Save preset keeps your current combination in the selected preset.",
                "Note font size and map hint language appear when available. “Compact” makes the window smaller. “Always on top” keeps it above other windows.");
            return;
        }

        AddSection(sections, "Spiel verbinden",
            "Starte ein unterstütztes Spiel und lade eine Partie. Öffne den Mapper. Sobald das Spiel erkannt wird, erscheint die Live-Karte.",
            "Mit „Beispielkarte“ kannst du die Bedienung ausprobieren. „Zur Live-Karte“ bringt dich aus der Vorschau zurück.");
        AddSection(sections, "Karte bewegen und lesen",
            "Zoome mit dem Mausrad. Halte die linke Maustaste gedrückt und ziehe die Karte. „Gruppe folgen“ zentriert die Karte auf die Gruppe und folgt ihr beim Laufen.",
            "„Einpassen“ zeigt die erkundete Fläche im Fenster. In Underkeep bringt dich „Nahansicht“ zurück zu einem gut lesbaren Ausschnitt. Über die Ebenenauswahl wechselst du die Karte. „Legende“ erklärt die entdeckten Symbole.");
        AddSection(sections, "Notizen und Marker",
            "Rechtsklick auf ein Kartenfeld öffnet das Menü. Wähle „Notiz bearbeiten“ oder „Symbol setzen“. Zum Entfernen stehen „Symbol löschen“ und, bei einer eigenen Notiz, „Marker und Notiz entfernen“ bereit.",
            "Klicke einen Marker an, um zum Eintrag zu springen. Mit der Lupe oben in der Notizliste suchst du nach Notizen. „Alle Ebenen“ bezieht weitere Ebenen ein.");
        AddSection(sections, "Erkundung",
            "Ein Klick auf eine umrandete Treppe oder einen umrandeten Teleporter zeigt das bekannte Ziel auf der Karte.",
            "„Gebiete“ springt zu einem erkundeten Abschnitt, sofern verfügbar.");
        AddSection(sections, "Kartenbibliothek",
            "Die „Kartenbibliothek“ zeigt erkundete Karten des gewählten Spiels und vorhandene Referenzkarten. Referenzkarten können unerforschte Gebiete zeigen, decken aber nichts auf der Live-Karte auf.",
            "Lade bei Underkeep oder Grimrock deinen Spielstand wie gewohnt im Spiel. Der Mapper liest die gespeicherten Kartendaten bei Bedarf automatisch.");
        AddSection(sections, "Darstellung und Fenster",
            "Unter Darstellung lädt ein Kartenpreset Wände, Boden und Hintergrund gemeinsam. Wähle die Papierstruktur direkt unter Hintergrund. Farbe öffnet den Farbkreis. Preset speichern übernimmt deine aktuelle Kombination in das ausgewählte Preset.",
            "Notizschrift und Sprache der Kartenhinweise erscheinen dort, wenn sie für die Karte verfügbar sind. „Kompakt“ verkleinert das Fenster. „Vordergrund“ hält es über anderen Fenstern.");
    }

    private static void AddSection(Panel parent, string title, params string[] paragraphs)
    {
        var heading = new TextBlock
        {
            Text = title, FontSize = 17, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 5)
        };
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level2);
        parent.Children.Add(heading);
        for (int i = 0; i < paragraphs.Length; i++)
            parent.Children.Add(new TextBlock
            {
                Text = paragraphs[i], TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, i == paragraphs.Length - 1 ? 17 : 5)
            });
    }
}
