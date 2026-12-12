#nullable enable
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class BookOneGuideWindow : CompanionHelpWindow
{
    private readonly StackPanel hints = new();
    private readonly bool english;
    private readonly Func<int, int, LoreHintMarkResult>? markHint;
    private readonly Action? clearHint;
    private readonly BookOneGuide.Hint[] areaHints;
    private int area;
    internal bool English => english;
    internal int NativeItemCount { get; }
    internal int VerifiedQuestAnchorCount { get; }

    internal BookOneGuideWindow(bool english, int area, BookOneDosItems.Entry[]? catalog = null, string? localManual = null,
        Func<int, int, LoreHintMarkResult>? markHint = null, Action? clearHint = null,
        IReadOnlyList<BookOneQuestAnchors.Anchor>? questAnchors = null)
    {
        this.english = english;
        this.markHint = markHint;
        this.clearHint = clearHint;
        var verified = questAnchors ?? [];
        VerifiedQuestAnchorCount = verified.Count;
        areaHints = BookOneGuide.Hints.Where(h => h.Area != 6 || h.Tile != null || !verified.Any(a => a.Area == 6))
            .Concat(verified.Select(a => a.Hint)).ToArray();
        Closed += (_, _) => this.clearHint?.Invoke();
        catalog ??= [];
        NativeItemCount = catalog.Length;
        Title = "Might & Magic I · " + Ui("Spielhilfe", "Game guide");
        Width = 650; Height = 575; MinWidth = 350; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var tabs = new TabControl { Margin = new(12) };
        Content = tabs;
        var start = Page(tabs, Ui("Einstieg", "Getting started"));
        Add(start, Ui("Starte in Sorpigal", "Start in Sorpigal"),
            Ui("Wähle im Hauptmenü Stadt 1. Im Gasthaus nimmst du mit Strg+A bis Strg+F die vorhandenen Figuren in die Gruppe auf und gehst mit X hinaus.",
               "Choose town 1 in the main menu. At the inn, use Ctrl+A through Ctrl+F to add the existing characters and press X to leave."));
        Add(start, Ui("Sichern und orientieren", "Saving and finding your way"),
            Ui("Das Gasthaus speichert im DOS-Original die Figuren, keinen Kartenstand. Beim Neustart des Mappers bleibt die Karte derselben laufenden DOSBox-Partie erhalten. Nach einem Neustart von DOSBox findest du frühere Karten und Notizen im Archiv. Die Hinweiskoordinaten folgen dem Spiel: Y wächst nach Norden.",
               "In the original DOS game, the inn saves characters, not the map. Restarting only the Mapper keeps the map of the same running DOSBox session. After restarting DOSBox, previous maps and notes are in the archive. Hint coordinates follow the game's convention: Y increases northward."));
        Page(tabs, Ui("Gebietshinweise", "Area hints"), hints);

        var spells = Page(tabs, Ui("Zauber", "Spells"));
        spells.Children.Add(Paragraph(Ui(
            "94 Zauber, Stufen 1–7. Kein Live-Zauberbuch: Im Spiel gibst du Stufe und Nummer ein.",
            "94 spells, levels 1–7. Not a live spellbook: enter the level and number in the game.")));
        var spellSearch = Search(spells, Ui("Zauber suchen", "Find a spell"));
        var spellRows = new StackPanel();
        spells.Children.Add(spellRows);
        void DrawSpells()
        {
            spellRows.Children.Clear();
            foreach (var s in BookOneGuide.Spells.Where(s => Match(spellSearch.Text, s.Name, s.Effect.En, s.Effect.De)))
            {
                string cost = s.Points + Ui(" ZP", " SP");
                if (s.VariableCost) cost += Ui(" je Erfahrungsstufe", " per experience level");
                if (s.Gems > 0) cost += $" + {s.Gems} " + (s.Gems == 1 ? Ui("Edelstein", "gem") : Ui("Edelsteine", "gems"));
                string when = s.When switch
                {
                    SpellUse.CombatAnywhere => Ui("Im Kampf", "In combat"),
                    SpellUse.NonCombatAnywhere => Ui("Außerhalb des Kampfs", "Outside combat"),
                    SpellUse.OutdoorCombat => Ui("Im Kampf im Freien", "Outdoor combat"),
                    SpellUse.OutdoorNonCombat => Ui("Draußen, außerhalb des Kampfs", "Outdoors, outside combat"),
                    _ => Ui("Jederzeit", "Anytime")
                };
                Add(spellRows, $"{(s.Cleric ? Ui("Kleriker", "Cleric") : Ui("Magier", "Sorcerer"))} {s.Level}/{s.Number} · {s.Name}",
                    $"{cost} · {when}. {s.Effect.For(english)}");
            }
        }
        spellSearch.TextChanged += (_, _) => DrawSpells();
        DrawSpells();

        var items = Page(tabs, Ui("Gegenstände", "Items"));
        items.Children.Add(Paragraph(NativeItemCount > 0
            ? Ui($"{NativeItemCount} Einträge aus deinem GOG-Spiel. Kein Live-Inventar.",
                $"{NativeItemCount} entries from your GOG game. Not your live inventory.")
            : Ui("Keine bekannte GOG-Datei erkannt. Hier ist eine kleine Auswahl, kein Live-Inventar.",
                "Recognized GOG game file not found. Showing starter items, not your live inventory.")));
        var itemSearch = Search(items, Ui("Gegenstand suchen", "Find an item"));
        var itemRows = new StackPanel();
        items.Children.Add(itemRows);
        void DrawItems()
        {
            itemRows.Children.Clear();
            if (NativeItemCount == 0)
            {
                foreach (var item in BookOneGuide.Items.Where(i => Match(itemSearch.Text, i.Name, i.Use.En, i.Use.De)))
                    Add(itemRows, item.Name, item.Use.For(english));
                return;
            }
            foreach (var item in catalog.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
            {
                string category = item.Category.For(english);
                string body = Describe(item);
                if (Match(itemSearch.Text, item.Name, item.Category.De, item.Category.En, item.Id.ToString(), body))
                    Add(itemRows, $"{item.Name} · #{item.Id} · {category}", body);
            }
        }
        itemSearch.TextChanged += (_, _) => DrawItems();
        DrawItems();

        var quest = Page(tabs, Ui("Hauptquest (Spoiler)", "Main quest (spoilers)"));
        quest.Children.Add(Paragraph(Ui("Offline-Leitfaden für die Hauptquest. Öffne nur den Abschnitt, den du nachlesen möchtest.",
            "Offline guide to the main quest. Open only the chapter you want to see.")));
        for (int i = 0; i < BookOneGuide.MainQuest.Length; i++)
        {
            var entry = BookOneGuide.MainQuest[i];
            var paragraph = Paragraph(entry.Body.For(english));
            paragraph.Margin = new(12, 6, 8, 10);
            quest.Children.Add(new Expander { Header = $"{i + 1}. {entry.Title.For(english)}", Content = paragraph, Margin = new(0, 0, 0, 8) });
        }

        var sideQuests = Page(tabs, Ui("Nebenquests (Spoiler)", "Side quests (spoilers)"));
        sideQuests.Children.Add(Paragraph(Ui(
            "Die drei Burgherren vergeben je sieben Aufträge. Öffne nur den Auftrag, den du nachlesen möchtest. Die Liste zeigt keinen Live-Fortschritt.",
            "Each lord gives seven quests. Open only the objective you want to look up. This list does not track live progress.")));
        foreach (var chain in BookOneLordQuests.All)
        {
            var orders = new StackPanel { Margin = new(10, 4, 10, 8) };
            if (chain.Area == 37)
                orders.Children.Add(Paragraph(Ui("Bei Hacker sollte der Gruppenführer den geforderten Gegenstand vorzeigen können.",
                    "At Hacker's audience, the party leader should be able to present the requested item.")));
            for (int i = 0; i < chain.Orders.Length; i++)
                orders.Children.Add(new Expander
                {
                    Header = Ui($"Auftrag {i + 1}", $"Quest {i + 1}"),
                    Content = Paragraph(chain.Orders[i].For(english)),
                    Margin = new(0, 0, 0, 4)
                });
            sideQuests.Children.Add(new Expander
            {
                Header = $"{chain.Lord} · {BookOneDosMap.KnownTitle(chain.Area, english)}",
                Content = orders, Margin = new(0, 0, 0, 8)
            });
        }

        var sources = Page(tabs, Ui("Originalquellen", "Original sources"));
        sources.Children.Add(Paragraph(Ui(
            "Die Hilfetexte und Hinweise funktionieren offline. Die folgenden Originalquellen sind englisch und öffnen sich nur auf Klick im Browser.",
            "The built-in guide and hints work offline. These English original sources open in your browser only when clicked.")));
        if (localManual != null)
            Link(sources, Ui("Lokales Originalhandbuch öffnen", "Open local original manual"), localManual);
        Link(sources, Ui("Handbuch im Internet", "Manual online"), BookOneGuide.Manual);
        Link(sources, Ui("Lösungsbuch: Karten und Quests (Spoiler)", "Clue book: maps and quests (spoilers)"), BookOneGuide.ClueBook);
        SetArea(area);
    }
    private string Describe(BookOneDosItems.Entry i)
    {
        var facts = new List<string> { Ui($"Grundwert: {i.BaseValue} Gold", $"Base value: {i.BaseValue} gold") };
        if (i.Equip == 1)
            facts.Add(Ui("Nicht ausrüstbar", "Cannot equip"));
        else
        {
            if (i.Equip == 255) facts.Add(Ui("Verflucht", "Cursed"));
            var classes = new[] { Ui("Dieb", "Robber"), Ui("Magier", "Sorcerer"), Ui("Kleriker", "Cleric"),
                Ui("Bogenschütze", "Archer"), Ui("Paladin", "Paladin"), Ui("Ritter", "Knight") };
            var allowed = classes.Where((_, bit) => (i.Forbidden & (1 << bit)) == 0).ToArray();
            if (allowed.Length < classes.Length)
                facts.Add(Ui("Klassen: ", "Classes: ") + (allowed.Length > 0 ? string.Join(", ", allowed) : Ui("keine", "none")));
            if ((i.Forbidden & 0x80) != 0) facts.Add(Ui("Nicht für gute Gesinnung", "Not for good alignment"));
            if ((i.Forbidden & 0x40) != 0) facts.Add(Ui("Nicht für böse Gesinnung", "Not for evil alignment"));
            if (i.Id <= 120 && i.DamageOrArmor > 0)
                facts.Add(Ui($"Schaden: 1–{i.DamageOrArmor}", $"Damage: 1–{i.DamageOrArmor}") +
                    (i.Extra > 0 ? $" + {i.Extra}" : ""));
            else if (i.Id is > 120 and <= 170 && i.DamageOrArmor > 0)
                facts.Add(Ui($"Rüstungsklasse: +{i.DamageOrArmor}", $"Armor class: +{i.DamageOrArmor}"));
            if (i.EquipBonus != 0 && BookOneDosItems.Attribute(i.Equip) is { } stat)
                facts.Add(Ui("Ausrüsten: ", "Equip: ") + $"{stat.For(english)} +{i.EquipBonus}");
        }
        if (i.Use == 255 && i.UseBonus < BookOneGuide.Spells.Count)
            facts.Add(Ui("Anwenden: ", "Use: ") + BookOneGuide.Spells[i.UseBonus].Name);
        else if (i.UseBonus != 0 && BookOneDosItems.Attribute(i.Use) is { } active)
            facts.Add(Ui("Anwenden: ", "Use: ") + $"{active.For(english)} +{i.UseBonus}");
        if (i.Charges > 0)
            facts.Add(Ui($"{i.Charges} Startladungen", $"{i.Charges} starting charges"));
        return string.Join(" · ", facts);
    }
    private string Ui(string de, string en) => english ? en : de;
    private static bool Match(string needle, params string[] fields) =>
        fields.Any(s => s.Contains(needle.Trim(), StringComparison.CurrentCultureIgnoreCase));
    internal void SetArea(int value)
    {
        if (area == value && hints.Children.Count > 0) return;
        area = value;
        clearHint?.Invoke();
        hints.Children.Clear();
        var rows = areaHints.Where(h => h.Area == area).ToArray();
        hints.Children.Add(Paragraph(BookOneDosMap.KnownTitle(area, english) ?? Ui("Aktuelles Gebiet", "Current area")));
        if (rows.Length == 0)
            hints.Children.Add(Paragraph(Ui("Für dieses Gebiet sind noch keine Hinweise hinterlegt.", "There are no built-in hints for this area yet.")));
        foreach (var h in rows)
        {
            var body = new StackPanel { Margin = new(10, 4, 10, 8) };
            var text = Paragraph("");
            text.Visibility = Visibility.Collapsed;
            var next = new Button { Content = Ui("Ersten Hinweis zeigen", "Show first hint"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new(8, 3, 8, 3) };
            var mark = new Button
            {
                Content = Ui("Auf der Karte markieren", "Mark on map"),
                HorizontalAlignment = HorizontalAlignment.Left, Padding = new(8, 3, 8, 3),
                Visibility = Visibility.Collapsed
            };
            var feedback = Paragraph("");
            feedback.Visibility = Visibility.Collapsed;
            mark.Click += (_, _) =>
            {
                if (h.Tile is not int target || markHint == null) return;
                feedback.Text = markHint(h.Area, target) switch
                {
                    LoreHintMarkResult.Explored => Ui("Auf der Live-Karte markiert.", "Marked on the live map."),
                    LoreHintMarkResult.Unexplored => Ui("Das Ziel liegt noch im Nebel. Erkunde das Feld, bevor du es markierst.",
                        "The target is still hidden. Explore the tile before marking it."),
                    _ => Ui("Hier ist gerade keine passende Live-Karte aktiv.", "The matching live map is not active.")
                };
                feedback.Visibility = Visibility.Visible;
            };
            int step = 0;
            next.Click += (_, _) =>
            {
                text.Visibility = Visibility.Visible;
                text.Text = string.Join("\n\n", h.Steps.Take(++step).Select(s => s.For(english)));
                next.Content = step == 1 ? Ui("Genaueren Hinweis zeigen", "Show more detail") : Ui("Lösung zeigen", "Show the solution");
                next.IsEnabled = step < h.Steps.Length;
                if (!next.IsEnabled)
                {
                    next.Visibility = Visibility.Collapsed;
                    if (h.Tile != null && markHint != null) mark.Visibility = Visibility.Visible;
                }
            };
            body.Children.Add(text); body.Children.Add(next); body.Children.Add(mark); body.Children.Add(feedback);
            hints.Children.Add(new Expander { Header = h.Name.For(english), Content = body, Margin = new(0, 0, 0, 8) });
        }
    }

    private static StackPanel Page(TabControl tabs, string name, StackPanel? content = null)
    {
        var panel = content ?? new StackPanel();
        panel.Margin = new(14);
        tabs.Items.Add(new TabItem { Header = name, Content = new ScrollViewer {
            Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } });
        return panel;
    }
    private static TextBlock Paragraph(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 10), FontSize = 14 };
    private static void Add(StackPanel panel, string title, string body)
    {
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new(0, 5, 0, 2) });
        panel.Children.Add(Paragraph(body));
    }
    private static TextBox Search(StackPanel panel, string label)
    {
        var box = new TextBox { Padding = new(5), Margin = new(0, 0, 0, 8), ToolTip = label };
        System.Windows.Automation.AutomationProperties.SetName(box, label);
        panel.Children.Add(box);
        return box;
    }
    private void Link(StackPanel panel, string label, string url)
    {
        var button = new Button { Content = label, ToolTip = url, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, 8) };
        button.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            { MessageBox.Show(this, Ui("Die Quelle konnte nicht geöffnet werden.", "Could not open the source."), Title); }
        };
        panel.Children.Add(button);
    }
}
