#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal sealed class BeholderReferenceWindow : CompanionHelpWindow
{
    internal enum Page { Hints, Walkthrough, Items }
    internal sealed record Pair(string De, string En) { internal string Text(bool english) => english ? En : De; }
    internal sealed record Chapter(Pair Name, Pair Nudge, Pair Clue, Pair Route);
    internal static readonly Chapter[] Chapters =
    [
        new(new("Obere Kanalisation", "Upper sewers"),
            new("Eine Tür bleibt nur offen, solange du danebenstehst?", "A door closes as soon as you step away?"),
            new("Sieh dir den Boden vor der Tür an. Nicht nur deine Gruppe wiegt etwas.", "Look at the floor by the door. Your party is not the only thing with weight."),
            new("Öffne den ersten Durchgang am Hebel. Lege später einen Stein auf die Platte, die das Südtor nur unter Gewicht offen hält. Für die Tür vor der Leiter beschwere eine weitere Platte und drücke den Knopf an der Ostwand. Hinter der Westtür führt die Leiter in Ebene 2.", "Use the lever for the first passage. Later, leave a rock on the plate that holds the southern door open only while weighted. At the door by the ladder, weigh down the other plate and press the east-wall button. Behind the west door, the ladder leads to level 2.")),
        new(new("Mittlere Kanalisation", "Middle sewers"),
            new("Betrachte die Gruben als Schalterrätsel, nicht als Sprungstrecke.", "Treat the pits as a switch puzzle, not a jumping course."),
            new("Eine Druckplatte lässt sich auch von der anderen Seite der Grube aus beschweren.", "You can weigh down a plate from across the pit."),
            new("Wirf einen entbehrlichen Gegenstand über die Grube auf die Platte dahinter. Folge den Durchgangsrunen durch Scheinwände und nimm die Silberschlüssel aus den Nischen mit. Kontrolliere nach Drehfallen den Kompass. An der separat markierbaren Platte bleibt die Grube im Süden nur unter Gewicht geschlossen.", "Throw an expendable item across the pit onto the plate beyond it. Follow the passage runes through illusory walls and collect the silver keys from the shelves. Recheck the compass after a spinner. At the separately markable plate, the pit to the south stays closed only while the plate is weighted.")),
        new(new("Untere Kanalisation", "Lower sewers"),
            new("Schau, was den steinernen Gesichtern fehlt.", "Look for what the carved faces are missing."),
            new("Gleichfarbige Steine gehören zusammen. Der rote Stein wird an anderer Stelle gebraucht.", "The matching stones go together. The red one is used elsewhere."),
            new("Setze den roten Edelstein in seine Fassung. Sammle im Museumsabschnitt vier blaue Edelsteine und setze sie jeweils in das linke Auge der vier Wandgesichter ein. Die geöffneten Passagen führen weiter Richtung Zwergenruinen.", "Use the red gem in its socket. In the museum section, gather four blue gems and place one in each of the four carvings' left eyes. The opened passages lead onward toward the dwarven ruins.")),
        new(new("Obere Zwergenruinen", "Upper dwarven ruins"),
            new("Prüfe, welche Wasserspeier nur Schmuck und welche bedienbar sind.", "Check which gargoyles are decoration and which can be operated."),
            new("Einige haben ein Schloss. Ein anderer Bereich ist von mehreren Seiten zugänglich.", "Some have a keyhole. Another chamber can be reached from multiple sides."),
            new("Benutze Zwergenschlüssel an den passenden Wasserspeierschlössern. Halte Heilung gegen das Gift der Spinnen bereit. Die Abgänge hinter dem Spinnenbereich und bei der Kammer mit mehreren Türen führen beide zur nächsten Ebene.", "Use dwarven keys at the matching gargoyle locks and keep poison remedies ready for the spiders. The descent beyond the spider area and the one near the multi-door chamber both lead to the next floor.")),
        new(new("Zwergenlager", "Dwarven camp"),
            new("Hier unten ist nicht jeder ein Gegner.", "Not everyone down here is hostile."),
            new("Wenn du dem Lager hilfst, erhältst du mehr als nur Vorräte.", "Helping the camp earns you more than supplies."),
            new("Sprich mit Armun und sage dem Lager Hilfe zu. Das steinerne Medaillon ist ein Portalschlüssel. Untersuche auch die Nähe des Lagerportals nach einer steinernen Halskette. Der Kleriker im Lager ist für Verwundete und gefundene Gebeine nützlich.", "Talk to Armun and agree to help the camp. The stone medallion opens a portal. Search near the camp portal for a stone necklace as well. The camp cleric can help the wounded and revive companions whose bones you found.")),
        new(new("Untere Zwergenruinen", "Lower dwarven ruins"),
            new("Lies die Anweisung an der Wand wörtlich.", "Take the wall's instruction literally."),
            new("Es gibt zwei Stellen am Boden, an denen du etwas ablegen kannst.", "There are two places on the floor where you can leave something."),
            new("Lege Waffen auf beide Platten am Eingang und nimm sie nach dem Öffnen wieder mit. Hebe später den steinernen Ring auf; das passende Portal verbindet diese Ebene mit Ebene 10. Die Treppen führen alternativ in die oberen Drow-Gänge.", "Put weapons on both entrance plates and retrieve them once the door opens. Pick up the stone ring farther in; the matching portal links this floor with level 10. Stairs also lead into the upper drow halls.")),
        new(new("Obere Drow-Gänge", "Upper drow halls"),
            new("Manche Inschriften beschreiben, was du tun sollst.", "Some inscriptions describe an action rather than a place."),
            new("Beim Opfer geht es um die Wandnische und den Knopf daneben.", "The sacrifice involves the shelf and the button nearby."),
            new("Lege einen entbehrlichen Gegenstand in die Nische und drücke dann den Spinnenknopf für den südlichen Weg. Mehrere Treppen führen auf Ebene 8. Das Portal mit der steinernen Halskette führt zurück zum Zwergenlager.", "Put an expendable item on the shelf, then press the spider button to open the southern route. Several stairs lead to level 8. The stone-necklace portal goes back to the dwarven camp.")),
        new(new("Drow-Ausgestoßene", "Drow outcasts"),
            new("Bei der Edelsteininschrift könnte ein Tausch helfen.", "A trade may help with the gem inscription."),
            new("Suche nach einer Nische mit einem Spinnenknopf.", "Look for a shelf paired with a spider button."),
            new("Lege einen Schlüssel in die Tauschnische und drücke den Spinnenknopf. Der rote Edelstein öffnet die Tür an der Edelsteininschrift. Achte auf Drehfelder und benutze einen der Abgänge zu Ebene 9.", "Put a key on the exchange shelf and press the spider button. Use the resulting red gem at the gem carving. Watch for spinners and take one of the stairs to level 9.")),
        new(new("Untere Drow-Gänge", "Lower drow halls"),
            new("Ein geschlossenes Stück Wand reagiert nicht unbedingt auf einen Schlüssel.", "A blocked wall may not be waiting for a key."),
            new("Ein Gegenstand in der freien Nische und der Knopf sind Teil desselben Mechanismus.", "The empty shelf and the button belong to the same mechanism."),
            new("Lege dort etwas Entbehrliches ab und betätige den Spinnenknopf; der Gegenstand geht verloren und der Gang im Norden wird frei. Von hier führen mehrere Treppen weiter in Xanathars äußeres Heiligtum.", "Leave something expendable on that shelf and press the spider button; the item is consumed and the passage to the north opens. Several stairs descend into Xanathar's outer sanctum.")),
        new(new("Äußeres Heiligtum", "Outer sanctum"),
            new("Im Teleportergang ist die Blickrichtung wichtiger als Tempo.", "In the teleporter hall, facing matters more than speed."),
            new("Dreh dich nach dem ersten Teleport um. Suche für den tieferen Abstieg später nach einer ausdrücklichen Aufforderung zum Springen.", "Turn around after the first teleport. Deeper in, look for a sign inviting you to jump."),
            new("Betritt vom Hinweisschild aus den ersten Teleporter westlich, dreh dich am Ziel um 180 Grad und geh in den nächsten. Die Platte am Ende schaltet die Teleporter ab. Du kannst Prinz Keirgar zum Lager auf Ebene 5 bringen. Die markierte Grube führt auf Ebene 11; ein Ring des Federfalls liegt in der Nähe.", "Enter the first teleporter west of the sign, turn 180 degrees at the destination and step into the next. The plate at the end disables the teleporters. You can escort Prince Keirgar back to the camp on level 5. The marked pit leads to level 11; a ring of feather fall is nearby.")),
        new(new("Unteres Heiligtum", "Lower sanctum"),
            new("Denk bei den Sternen an mehrere Türen im selben Kreis.", "Think of the stars as gateways arranged in rings."),
            new("Stell die Öffnungen von innen nach außen ein.", "Align the openings from the inside outward."),
            new("Die Knöpfe drehen jeweils eine Öffnung um eine Vierteldrehung. Richte die Ringe für jeden Abschnitt neu aus. Nimm die steinerne Kugel zum so geformten Portal auf Ebene 12. Für den Zwergenkönig kannst du den Zwergenheiltrank zum Lager auf Ebene 5 zurückbringen.", "The buttons rotate an opening one quarter-turn at a time. Realign the rings for each section. Take the stone orb to its matching portal to level 12. You can bring the dwarven healing potion back to the camp on level 5 for the king.")),
        new(new("Xanathars inneres Heiligtum", "Xanathar's inner sanctum"),
            new("Vielleicht ist seine eigene Verteidigung gegen ihn verwendbar.", "His own defenses might be turned against him."),
            new("Der Stab als Belohnung des Zwergenkönigs stößt sein Ziel zurück.", "The wand awarded by the dwarven king pushes its target back."),
            new("Hol nach dem Aufwecken des Königs den Stab von Silvias. Locke Xanathar so, dass die Stachelfalle hinter ihm liegt, und dränge ihn mit dem Stab hinein. Tritt nicht selbst sichtbar durch die Lichtschranke.", "After reviving the king, obtain the Wand of Silvias. Lure Xanathar until the spike trap is behind him and use the wand to drive him into it. Do not cross the beam yourself while visible."))
    ];

    internal static readonly (Pair Name, Pair Description)[] Items =
    [
        (new("Silberschlüssel", "Silver key"), new("Öffnet ein passendes Schloss in der Kanalisation.", "Opens a matching lock in the sewers.")),
        (new("Zwergenschlüssel", "Dwarven key"), new("Passt in bestimmte Wasserspeierschlösser der Zwergenruinen.", "Fits certain gargoyle locks in the dwarven ruins.")),
        (new("Rubinschlüssel", "Ruby key"), new("Öffnet bestimmte Spinnenschlösser. Nicht mit einem losen roten Edelstein verwechseln.", "Opens certain spider locks. Not the same item as a loose red gem.")),
        (new("Dunkelelfen-Schlüssel", "Drow key"), new("Öffnet dafür vorgesehene Schlösser in den Drow-Gängen und tieferen Ebenen.", "Opens designated locks in the drow halls and deeper levels.")),
        (new("Roter Edelstein", "Red gem"), new("Wird an passenden Wandfassungen eingesetzt, auch in den Drow-Gängen.", "Fits matching wall sockets, including ones in the drow halls.")),
        (new("Blauer Edelstein", "Blue gem"), new("Vier Stück werden für die Wandgesichter der unteren Kanalisation gebraucht.", "Four are needed for the wall faces in the lower sewers.")),
        (new("Steinkette", "Stone necklace"), new("Portalschlüssel zwischen dem Zwergenlager und Ebene 7.", "Portal key linking the dwarven camp and level 7.")),
        (new("Steinernes Medaillon", "Stone medallion"), new("Portalschlüssel zwischen Ebene 4 und Ebene 7.", "Portal key linking level 4 and level 7.")),
        (new("Steinerner Ring", "Stone ring"), new("Portalschlüssel zwischen Ebene 6 und Ebene 10.", "Portal key linking level 6 and level 10.")),
        (new("Steinkugel", "Stone orb"), new("Portalschlüssel zwischen Ebene 11 und dem inneren Heiligtum.", "Portal key linking level 11 and the inner sanctum.")),
        (new("Steinernes Weihesymbol", "Stone holy symbol"), new("Portalschlüssel zwischen Ebene 7 und Ebene 11.", "Portal key linking level 7 and level 11.")),
        (new("Zwergen-Heiltrank", "Dwarven healing potion"), new("Besonderer Trank, der für den Zwergenkönig bestimmt ist.", "Special potion intended for the dwarven king.")),
        (new("Stab der Silvias", "Wand of Slivias"), new("Stößt das Ziel zurück; nützlich, wenn die Gruppe gegen Xanathar antritt.", "Pushes its target back; useful when facing Xanathar.")),
        (new("Ring des Federfalls", "Ring of Feather Fall"), new("Schützt beim Sturz. Nicht der steinerne Portalschlüssel.", "Protects against falling. Not the stone portal key."))
    ];

    private readonly bool mythDrannor;
    private Chapter[] ActiveChapters => mythDrannor ? MythDrannorReference.Chapters : Chapters;
    private (Pair Name, Pair Description)[] ActiveItems => mythDrannor ? MythDrannorReference.Items : Items;
    private readonly Page page;
    private readonly bool english;
    private readonly ListBox list;
    private readonly TextBlock answer;
    private readonly Button reveal;
    private readonly Button mapAnchor;
    private readonly Func<int, int, bool>? canMarkHint;
    private readonly Action<int, int>? markHint;
    private readonly Action? clearHint;

    // MAZ identifies the pressure plates; ELO/INF identifies their controlled destinations.
    // The marker is the already explored source, not a destination tile or proof of completion.
    internal static int? HintAnchor(int level) => level switch { 1 => 566, 2 => 696, _ => null };
    // Compared each SSI Explorer's Guide map with the corresponding GOG EYE.RES
    // terrain grid. Burial Glen is chapter 0 but runtime level 3, not level 1.
    internal static int? MythDrannorHintChapter(int level) => level switch
    {
        3 => 0,
        1 => 1,
        2 => 2,
        >= 4 and <= 14 => level - 1,
        _ => null
    };

    // The pins are live-observed approach/arrival tiles, not puzzle solution coordinates.
    internal static int? MythDrannorHintAnchor(int level) => level switch { 3 => 494, 1 => 526, _ => null };
    private readonly Image itemImage = new() { Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, 8), Visibility = Visibility.Collapsed };
    private IReadOnlyDictionary<string, BitmapSource> icons = new Dictionary<string, BitmapSource>();
    private readonly ScrollViewer reading;
    private int level;
    private int stage;

    internal BeholderReferenceWindow(Page page, bool english, int level, Func<int, int, bool>? canMarkHint = null,
        Action<int, int>? markHint = null, Action? clearHint = null, bool mythDrannor = false)
    {
        this.page = page;
        this.mythDrannor = mythDrannor;
        this.english = english;
        this.canMarkHint = canMarkHint;
        this.markHint = markHint;
        this.clearHint = clearHint;
        if (page == Page.Hints) Closed += (_, _) => this.clearHint?.Invoke();
        Title = (mythDrannor ? "Eye of the Beholder III: " : "Eye of the Beholder I: ") + (page switch
        {
            Page.Hints => L("Gebietshinweise", "Area hints"),
            Page.Walkthrough => L("Offline-Lösungsweg", "Offline walkthrough"),
            _ => L("Gegenstandslexikon", "Item reference")
        });
        Width = Math.Min(630, SystemParameters.WorkArea.Width);
        Height = Math.Min(550, SystemParameters.WorkArea.Height * .9);
        MinWidth = 315; MinHeight = 250; FontSize = 14;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new(14) };
        void Add(UIElement el, Dock dock) { DockPanel.SetDock(el, dock); root.Children.Add(el); }
        var heading = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 12), Text = page switch
        {
            Page.Hints when mythDrannor => L("Das aktuelle Gebiet ist vorausgewählt. Du kannst auch ein anderes Gebiet wählen.", "Your current area is preselected. You can choose a different area manually."),
            Page.Hints => L("Drei Stufen, vom kleinen Tipp bis zur Lösung für deine aktuelle Ebene.", "Three steps, from a small nudge to a solution for your current level."),
            Page.Walkthrough => L("Hauptweg nach Gebiet. Kapitel erst auf Klick aufdecken.", "Main route by area. Click to reveal a chapter."),
            _ => L("Ausgewählte Gegenstände zum Nachschlagen, nicht das Live-Inventar. Enthält einzelne Spoiler.", "Selected items for reference, not your live inventory. Contains minor spoilers.")
        }};
        Add(heading, Dock.Top);
        var bar = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 10, 0, 0) };
        reveal = new Button { Name = "BeholderReveal", Padding = new(10, 5, 10, 5), Visibility = page == Page.Items ? Visibility.Collapsed : Visibility.Visible };
        var close = new Button { Content = L("Schließen", "Close"), Margin = new(8, 0, 0, 0), Padding = new(10, 5, 10, 5), IsCancel = true };
        mapAnchor = new Button
        {
            Name = "BeholderHintAnchor", Content = mythDrannor
                ? L("Entdeckten Grabeingang markieren", "Mark the discovered tomb entrance")
                : L("Druckplatte auf Karte zeigen", "Show pressure plate on map"),
            Margin = new(8, 0, 0, 0), Padding = new(10, 5, 10, 5), Visibility = Visibility.Collapsed
        };
        mapAnchor.Click += (_, _) =>
        {
            if (MarkableHint() is int tile) this.markHint?.Invoke(this.level, tile);
        };
        bar.Children.Add(reveal); bar.Children.Add(mapAnchor); bar.Children.Add(close); Add(bar, Dock.Bottom);
        if (page == Page.Items && !mythDrannor)
        {
            var load = new Button { Content = L("Lokale Spielgrafiken öffnen …", "Open local game art …"), Margin = new(8, 0, 0, 0), Padding = new(10, 5, 10, 5) };
            load.Click += (_, _) =>
            {
                var files = new Microsoft.Win32.OpenFileDialog
                {
                    Title = L("EOB I: ITEMICN.CPS oder EOBDATA6.PAK aus dem Spielordner auswählen",
                              "EOB I: select ITEMICN.CPS or EOBDATA6.PAK in the game folder"),
                    Filter = "Eye of the Beholder I|ITEMICN.CPS;EOBDATA6.PAK", CheckFileExists = true, Multiselect = false
                };
                if (files.ShowDialog(this) != true) return;
                icons = BeholderItemIcons.Read(files.FileName);
                if (icons.Count == 0)
                    MessageBox.Show(this, L("Keine bestätigten Spielgrafiken erkannt. Die Texte bleiben verfügbar.",
                        "No verified game art found. The text remains available."), Title);
                Render();
            };
            bar.Children.Insert(0, load);
            RenderOptions.SetBitmapScalingMode(itemImage, BitmapScalingMode.NearestNeighbor);
        }
        if (mythDrannor && page == Page.Walkthrough)
        {
            void OpenExternal(string path)
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                { MessageBox.Show(this, L("Die PDF konnte nicht geöffnet werden.", "Could not open the PDF."), Title); }
            }
            var online = new Button { Content = L("SSI-Original (EN, online)", "SSI original (EN, online)"), Margin = new(8, 0, 0, 0), Padding = new(10, 5, 10, 5) };
            online.Click += (_, _) => OpenExternal("https://www.mocagh.org/ssi/eob3-cluebook.pdf");
            var local = new Button { Content = L("Eigene PDF öffnen …", "Open your local PDF …"), Margin = new(8, 0, 0, 0), Padding = new(10, 5, 10, 5) };
            local.Click += (_, _) =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "PDF (*.pdf)|*.pdf", CheckFileExists = true, Multiselect = false };
                if (dlg.ShowDialog(this) == true && System.IO.Path.GetExtension(dlg.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                    OpenExternal(dlg.FileName);
            };
            bar.Children.Insert(1, online);
            bar.Children.Insert(2, local);
        }
        close.Click += (_, _) => Close();
        list = new ListBox { Name = "BeholderEntries", MaxHeight = 190 };
        if (page != Page.Hints || mythDrannor) Add(list, Dock.Top);
        answer = new TextBlock { Name = "BeholderAnswer", TextWrapping = TextWrapping.Wrap, LineHeight = 23 };
        reading = new ScrollViewer { Content = page == Page.Items ? null : answer, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new(0, 12, 0, 0) };
        if (page == Page.Items)
            list.ItemsSource = ActiveItems.Select(x => x.Name.Text(english)).OrderBy(x => x, StringComparer.Create(
                System.Globalization.CultureInfo.GetCultureInfo(english ? "en" : "de"), true)).ToArray();
        else if (page == Page.Walkthrough || mythDrannor)
            list.ItemsSource = ActiveChapters.Select((x, i) => $"{i + 1}. {x.Name.Text(english)}").ToArray();
        list.SelectionChanged += (_, _) => Reset();
        reveal.Click += (_, _) => { if (reveal.IsEnabled) { stage++; Render(); } };
        if (page == Page.Items)
        {
            var artAndText = new StackPanel();
            artAndText.Children.Add(itemImage);
            artAndText.Children.Add(answer);
            reading.Content = artAndText;
        }
        root.Children.Add(reading);
        Content = root;
        SetLevel(level);
        if (!mythDrannor && page == Page.Walkthrough && level >= 1 && level <= ActiveChapters.Length) list.SelectedIndex = level - 1;
    }

    private string L(string de, string en) => english ? en : de;
    internal void SetLevel(int value)
    {
        if (value == level && answer.Text.Length > 0) return;
        level = value;
        if (mythDrannor && page == Page.Hints)
            list.SelectedIndex = MythDrannorHintChapter(level) ?? -1;
        if (page == Page.Hints || answer.Text.Length == 0) Reset();
    }
    private void Reset()
    {
        if (page == Page.Hints) clearHint?.Invoke();
        stage = 0;
        Render();
    }

    private int? MarkableHint() => page == Page.Hints && stage == 3 && markHint != null &&
        (!mythDrannor || MythDrannorHintChapter(level) == list.SelectedIndex) &&
        (mythDrannor ? MythDrannorHintAnchor(level) : HintAnchor(level)) is int tile &&
        canMarkHint?.Invoke(level, tile) == true ? tile : null;

    internal void RefreshHintAnchor()
    {
        if (page != Page.Hints) return;
        bool available = MarkableHint() != null;
        mapAnchor.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        if (!available) clearHint?.Invoke();
    }
    private void Render()
    {
        reading.ScrollToTop();
        RefreshHintAnchor();
        if (page == Page.Items)
        {
            var item = ActiveItems.FirstOrDefault(x => x.Name.Text(english) == list.SelectedItem as string);
            answer.Text = item.Description?.Text(english) ?? L("Wähle einen Gegenstand.", "Choose an item.");
            itemImage.Source = item.Name != null ? icons.GetValueOrDefault(item.Name.En) : null;
            itemImage.Visibility = itemImage.Source == null ? Visibility.Collapsed : Visibility.Visible;
            return;
        }
        int index = page == Page.Hints && !mythDrannor ? level - 1 : list.SelectedIndex;
        reveal.IsEnabled = index >= 0 && index < ActiveChapters.Length && stage < (page == Page.Hints ? 3 : 1);
        reveal.Content = page == Page.Walkthrough ? L("Kapitel zeigen (Spoiler)", "Reveal chapter (spoilers)")
            : stage switch { 0 => L("Tipp zeigen", "Show hint"), 1 => L("Genauerer Hinweis", "More detail"), _ => L("Lösung zeigen", "Show solution") };
        if (index < 0 || index >= ActiveChapters.Length)
        {
            answer.Text = L("Keine Ebene ausgewählt.", "No level selected.");
            return;
        }
        var chapter = ActiveChapters[index];
        answer.Text = chapter.Name.Text(english) + "\n\n" + (stage == 0
            ? L("Der Spoiler bleibt verborgen.", "The spoiler stays hidden.")
            : page == Page.Walkthrough || stage >= 3 ? chapter.Route.Text(english)
            : stage == 1 ? chapter.Nudge.Text(english) : chapter.Clue.Text(english));
    }
}
