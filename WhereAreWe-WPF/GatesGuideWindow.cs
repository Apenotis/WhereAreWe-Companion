#nullable enable
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed class GatesGuideWindow : CompanionHelpWindow
{
    internal record Hint(int Area, int Block, string De, string En, string DetailDe, string DetailEn,
        string AnswerDe, string AnswerEn, string? FineDe = null, string? FineEn = null);
    internal static readonly Hint[] KnownHints =
    [
        new(1, 5, "Aus der Stadt", "Leaving the city", "Suche die Nordseite von Middlegate.", "Head to the north side of Middlegate.",
            "Am Tor bei (5,15) nach Norden schauen und den Ausgang bestätigen.", "At (5,15), face north and confirm the exit."),
        new(1, 488, "Unter der Stadt", "Under the city", "Die Treppe liegt am Südrand.", "The stairs are at the southern edge.",
            "Beim Ansatz (8,0) nach Westen ausrichten und den Abstieg bestätigen.", "At the approach (8,0), face west and confirm the descent."),
        new(18, 239, "Rückweg zur Stadt", "Back to town", "Kehre zum östlichen Ende des Eingangsgangs zurück.", "Return to the east end of the entry corridor.",
            "Bei (15,8) Richtung Osten drehen und den Aufstieg bestätigen.", "At (15,8), turn east and confirm the ascent."),
        new(8, 35, "Einlass nach Woodhaven", "Entering Woodhaven", "Die Wachen wollen einen Passierschlüssel sehen.", "The guards want to see a pass key.",
            "In C-1 bei (3,14) nach Norden schauen. Mit dem Castle Key kannst du die Zugbrücke herunterlassen lassen.",
            "At (3,14) in C-1, face north. Carry the Castle Key to have the guards lower the drawbridge."),
        new(57, 488, "Aus Woodhaven hinaus", "Leaving Woodhaven", "Geh zum südlichen Eingang der Burg zurück.", "Return to the southern entrance.",
            "Bei (8,0) nach Süden drehen und den Ausgang bestätigen.", "At (8,0), face south and confirm the exit."),
        new(12, 391, "Zurück nach Middlegate", "Back to Middlegate", "Die Stadt liegt am südlichen Weg in C-2.", "The city is on the southern trail in C-2.",
            "Bei (7,3) Richtung Süden schauen und Einlass bestätigen.", "At (7,3), face south and confirm entry.")
    ];

    private readonly StackPanel hints = new();
    private readonly Func<Hint, bool> mark;
    private int area;
    internal bool English { get; }
    internal int ItemCount { get; }

    internal GatesGuideWindow(bool english, int initialArea, string? folder, Func<Hint, bool> mark)
    {
        English = english;
        this.mark = mark;
        Title = Ui("Might & Magic II · Spielhilfe", "Might & Magic II · Game guide");
        Width = 690; Height = 570; MinWidth = 350; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var tabs = new TabControl { Margin = new(12) };
        Content = tabs;
        var start = Page(tabs, Ui("Einstieg", "Getting started"));
        Add(start, Ui("Eine Gruppe zusammenstellen", "Assemble a party"),
            Ui("Wähle S, dann G. Im Gasthaus fügt Strg+A bis Strg+F die sechs Startfiguren hinzu. Mit Z gehst du hinaus.",
                "Choose S, then G. At the inn, Ctrl+A through Ctrl+F adds the six starting characters. Press Z to go out."));
        Add(start, Ui("Karte und Bedienung", "Mapping and controls"),
            Ui("Das Original verwaltet Gruppe, Inventar und Magie. Cartography zeichnet die Game-Karte auf; Location zeigt sie im Spiel. Der Companion führt daneben eine Live-Karte.",
                "The original manages the party, inventory and spell casting. Cartography records the game map, and Location displays it. The Companion keeps a separate live map."));
        Add(start, Ui("Speichern im Gasthaus", "Saving at the inn"),
            Ui("Bestätige die Frage des Wirts, um den Spielstand zu speichern. Du startest später wieder im Gasthaus, nicht am letzten erkundeten Feld. Der Companion ordnet Karten und Notizen nur einem eindeutig erkannten Stand zu. Falls er ihn nicht erkennt, bleiben frühere Notizen im Archiv.",
                "Confirm the innkeeper's question to save. You restart at the inn, not at the last tile you explored. The Companion restores maps and notes only for a recognized save. If it cannot identify the save, earlier notes stay in the archive."));
        Add(start, Ui("Dunkelheit und Begegnungen", "Darkness and encounters"),
            Ui("Light (Stufe 1, Nummer 5) beleuchtet den Gang. In den Spielsteuerungsoptionen kannst du vor der Reise Inconspicuous wählen, um Zufallsbegegnungen zu reduzieren.",
                "Light (level 1, number 5) lights the passage. Before setting out, choose Inconspicuous in the game's control menu to reduce random encounters."));
        string? manual = folder == null ? null : Path.Combine(folder, "Manual.pdf");
        var manualButton = new Button { Content = Ui("Originalhandbuch öffnen", "Open original manual"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 8, 0, 0) };
        manualButton.Click += (_, _) =>
        {
            var target = File.Exists(manual) ? manual! : "https://www.mocagh.org/nwc/mm2-manual.pdf";
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            { MessageBox.Show(this, Ui("Das Handbuch ließ sich nicht öffnen.", "Could not open the manual."), Title); }
        };
        start.Children.Add(manualButton);
        Page(tabs, Ui("Gebietshinweise", "Area hints"), hints);

        var route = Page(tabs, Ui("Hauptlösung", "Main walkthrough"));
        route.Children.Add(Paragraph(Ui("Enthält Spoiler. Öffne nur das Kapitel, das du gerade brauchst. Das ist die Hauptroute, keine Liste aller Nebenaufgaben.",
            "Contains spoilers. Open only the chapter you need. This is the main route, not a list of every side quest.")));
        foreach (var chapter in GatesJourney.MainRoute)
            Chapter(route, Ui(chapter.TitleDe, chapter.TitleEn), Ui(chapter.De, chapter.En));

        var spells = Page(tabs, Ui("Zauber", "Spells"));
        spells.Children.Add(Paragraph(Ui("96 Zauber. Nachschlagewerk, keine Liste der aktuell erlernten Zauber.",
            "96 spells. Reference catalog, not the selected character’s learned spells.")));
        SearchList(spells, Ui("Zauber suchen", "Find a spell"), GatesSpells.All.Select(s =>
        {
            string cost = s.Points + Ui(" ZP", " SP") +
                (s.PerLevel ? Ui(" je Stufe", " per level") : "") +
                (s.PerMonster ? Ui(" je Gegner", " per enemy") : "") +
                (s.PerBonus ? Ui(" je Bonusstufe", " per bonus level") : "") +
                (s.Gems > 0 ? $" + {s.Gems} " + Ui("Edelstein(e)", "gem(s)") : "");
            string use = s.Use switch
            {
                GatesSpells.When.Exploring => Ui("Außerhalb des Kampfs", "Outside combat"),
                GatesSpells.When.Combat => Ui("Im Kampf", "In combat"),
                GatesSpells.When.Outdoors => Ui("Draußen, außerhalb des Kampfs", "Outdoors, outside combat"),
                GatesSpells.When.OutdoorCombat => Ui("Im Kampf im Freien", "Outdoor combat"),
                GatesSpells.When.Indoors => Ui("Drinnen, außerhalb des Kampfs", "Indoors, outside combat"),
                _ => Ui("Einsatz abhängig vom Zauber", "Use depends on the spell")
            };
            return ($"{Ui(s.Cleric ? "Kleriker" : "Magier", s.Cleric ? "Cleric" : "Sorcerer")} {s.Level}/{s.Number} · {s.Name}",
                $"{cost} · {use}. {(English ? s.En : s.De)}");
        }).ToArray());
        var items = Page(tabs, Ui("Gegenstände", "Items"));
        var catalog = GatesItems.Read(folder);
        ItemCount = catalog.Length;
        items.Children.Add(Paragraph(ItemCount > 0
            ? Ui($"{ItemCount} Grundtypen aus der GOG-Installation. Originalnamen; kein Live-Inventar und keine Varianten oder Ladungsstände.",
                $"{ItemCount} base entries from the GOG installation. Original names; not a live inventory or a list of variants and charges.")
            : Ui("Keine bekannte GOG-Gegenstandsdatei gefunden.", "No supported GOG item table found.")));
        if (ItemCount > 0)
            items.Children.Add(Paragraph(Ui(
                "Bei einer +N-Variante kommt N zum Grundschaden bzw. Rüstungswert hinzu. Der Grundwert ist kein Ladenpreis; Fluch und Ladungen gehören zum einzelnen Exemplar.",
                "A +N variant adds N to base damage or armor class. Base value is not a shop price; curses and charges belong to the individual item.")));
        SearchList(items, Ui("Gegenstand suchen", "Find an item"),
            catalog.OrderBy(i => i.Name).Select(i => (i.Name, GatesItems.Describe(i, English))).ToArray());
        area = -1;
        SetArea(initialArea);
    }

    private string Ui(string de, string en) => English ? en : de;

    internal void SetArea(int level)
    {
        if (area == level) return;
        area = level;
        hints.Children.Clear();
        var current = KnownHints.Concat(GatesJourney.AdditionalHints()).Where(h => h.Area == level).ToArray();
        if (current.Length == 0)
        {
            hints.Children.Add(Paragraph(Ui("Für dieses Gebiet ist noch kein Hinweis geprüft.",
                "No verified hint is available for this area yet.")));
            return;
        }
        foreach (var hint in current)
        {
            var panel = new StackPanel();
            var step = new Button { Content = Ui("Genaueren Hinweis zeigen", "Show a more specific hint"), HorizontalAlignment = HorizontalAlignment.Left };
            panel.Children.Add(Paragraph(Ui(hint.DetailDe, hint.DetailEn)));
            panel.Children.Add(step);
            step.Click += (_, _) =>
            {
                step.IsEnabled = false;
                panel.Children.Add(Paragraph(Ui(hint.FineDe ?? "Achte am Übergang auf Blickrichtung und den Dialog des Spiels.",
                    hint.FineEn ?? "At the passage, check your facing and the game's own prompt.")));
                var answer = new Button { Content = Ui("Lösung zeigen", "Show solution"), HorizontalAlignment = HorizontalAlignment.Left };
                panel.Children.Add(answer);
                answer.Click += (_, _) =>
                {
                    answer.IsEnabled = false;
                    panel.Children.Add(Paragraph(Ui(hint.AnswerDe, hint.AnswerEn)));
                    if (hint.Block < 0) return;
                    var button = new Button { Content = Ui("Erkundetes Feld markieren", "Mark explored square"), HorizontalAlignment = HorizontalAlignment.Left };
                    panel.Children.Add(button);
                    button.Click += (_, _) =>
                    {
                        if (!mark(hint)) button.ToolTip = Ui("Das Feld muss in der aktuellen Live-Karte erkundet sein.",
                            "The square must be explored on the current live map.");
                    };
                };
            };
            hints.Children.Add(new Expander { Header = Ui(hint.De, hint.En), Content = panel, Margin = new(0, 5, 0, 5) });
        }
    }

    private static StackPanel Page(TabControl tabs, string name, StackPanel? panel = null)
    {
        panel ??= new StackPanel { Margin = new(12) };
        tabs.Items.Add(new TabItem { Header = name, Content = new ScrollViewer
            { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        return panel;
    }

    private static TextBlock Paragraph(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 3, 0, 9) };
    private static void Add(Panel panel, string title, string body)
    {
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(Paragraph(body));
    }
    private static void Chapter(Panel panel, string title, string body) =>
        panel.Children.Add(new Expander { Header = title, Content = Paragraph(body), Margin = new(0, 5, 0, 5) });

    private static void SearchList(Panel panel, string prompt, (string Title, string Body)[] rows)
    {
        panel.Children.Add(Paragraph(prompt));
        var input = new TextBox { Margin = new(0, 0, 0, 8) };
        panel.Children.Add(input);
        var results = new StackPanel();
        panel.Children.Add(results);
        void Draw()
        {
            var query = input.Text.Trim();
            results.Children.Clear();
            foreach (var row in rows.Where(row => row.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || row.Body.Contains(query, StringComparison.OrdinalIgnoreCase)))
                Add(results, row.Title, row.Body);
        }
        input.TextChanged += (_, _) => Draw();
        Draw();
    }
}
