#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Globalization;

namespace WhereAreWe.Wpf;

internal sealed class TerraGuideWindow : CompanionHelpWindow
{
    internal record Hint(int Area, int Block, string De, string En, string DetailDe, string DetailEn,
        string AnswerDe, string AnswerEn);
    internal const int WaterManeBlock = 12 * 32 + 14; // Native (14,19), 32x32 Maze from Hell.
    internal static readonly Hint[] KnownHints =
    [
        new(1, Mm3DosMap.FountainExit, "Wie verlasse ich die Stadt?", "How do I leave the city?",
            "Suche den Ausgang im Süden von Fountain Head.", "Look for the exit in the south of Fountain Head.",
            "Am Stadttor bei (4,0) nach Süden gehen und den Übergang bestätigen.",
            "At the town gate at (4,0), head south and confirm the transition."),
        new(1, Mm3DosMap.FountainPit, "Wie komme ich unter die Stadt?", "How do I get below the city?",
            "Suche im östlichen Stadtteil nach der Grube.", "Look for a pit in the eastern part of town.",
            "Betritt (12,10) und bestätige den Abstieg im Spiel. Unten liegt eine Leiter zurück zur Stadt.",
            "Step onto (12,10) and confirm the descent in the game. A ladder below leads back into town."),
        new(6, Mm3DosMap.FountainReturnLadder, "Wie komme ich wieder nach oben?", "How do I get back up?",
            "Die Stadt erreichst du am Kopf des Eingangsgangs.", "The town is at the head of the entrance corridor.",
            "Laufe von der Höhle aus auf das Leiterfeld (1,13) und bestätige den Aufstieg.",
            "Approach the ladder at (1,13) from inside the cavern and confirm the climb."),
        new(11, -1, "Wofür lohnt sich diese Höhle?", "What is worth finding here?",
            "Zwei Schlüssel liegen in der Kyklopenhöhle. Einer gehört zu einem roten und einer zu einem grünen Schloss.",
            "Two keys are hidden in Cyclops Cavern. One fits a red lock and one a green lock.",
            "Der grüne Augapfelschlüssel ist bei (23,23), der rote Kriegerschlüssel bei (14,17). Sie öffnen Halls of Insanity und Dark Warrior’s Keep.",
            "Look for the Green Eyeball Key at (23,23) and the Red Warrior Key at (14,17). They open the Halls of Insanity and Dark Warrior’s Keep."),
        new(12, -1, "Welche Beute hilft später?", "Which loot helps later?",
            "Halte Ausschau nach Schlüsseln in zwei unterschiedlichen Farben.",
            "Look for keys in two different colors.",
            "Der gelbe Schlüssel führt in die Fortress of Fear, der blaue in die Cathedral of Carnage. In beiden liegt je eine Hologrammkarte.",
            "The yellow key opens the Fortress of Fear; the blue one opens the Cathedral of Carnage. Each dungeon contains a hologram card."),
        new(15, -1, "Wie komme ich ins letzte Labyrinth?", "How do I enter the final maze?",
            "Ein Schlüssel aus dieser Höhle öffnet einen anderen Eingang auf der Oberwelt.",
            "A key from this cavern opens another entrance outdoors.",
            "Hol den goldenen Hauptschlüssel und verwende ihn am Maze from Hell in F-3.",
            "Find the Gold Master Key and bring it to the Maze from Hell in F-3."),
        new(21, -1, "Wie löse ich das Elch-Rätsel?", "How do I solve the Mighty Moose riddle?",
            "Das Rätsel ist eine Wortaufgabe. Suche den Hinweis zum Schlüssel in der Kathedrale.",
            "It's a word puzzle. Look for the sign about the key in the cathedral.",
            "Am Rätsel bei (1,26): In der deutschen Spielausgabe BÖSE eingeben (in GOG-DOSBox erzeugt * am Ziffernblock das Ö). In der englischen Spielausgabe lautet die Antwort WEEDS. Beide geben Hologramm-Sequenzkarte 004.",
            "At (1,26), enter WEEDS in the English game or BÖSE in the German game (the numeric keypad * types Ö in the tested GOG DOSBox setup). Both award Hologram Sequencing Card 004."),
        new(23, WaterManeBlock, "Wie wird die Gruppe zum Ultimate Adventurer?", "How does the party become Ultimate Adventurers?",
            "Suche die Statue von Water Mane im Inneren des Labyrinths.",
            "Find the statue of Water Mane near the middle of the maze.",
            "Betritt (14,19) und bestätige, dass die Gruppe vom Wasser des Mutes trinkt. Prüfe vor dem Finale, dass alle mitreisenden Figuren die Auszeichnung „Perfekter Abenteurer“ haben.",
            "Step onto (14,19) and accept the offer to drink. Check that everyone travelling with you has the Ultimate Adventurer award before the finale."),
        new(32, -1, "Wie befreie ich Greywind?", "How do I free Greywind?",
            "Die Sanduhren reagieren auf den Gong. Eine ist zunächst verborgen.",
            "The hourglasses respond to the gong. One starts out hidden.",
            "Drehe die drei sichtbaren Uhren mit dem Sand nach oben und schlage den Gong. Drehe danach alle vier mit dem Sand nach unten, schlage den Gong erneut und kehre zu Greywinds Geist zurück.",
            "Turn the three visible glasses sand-up and strike the gong. Then turn all four sand-down, strike it again, and return to Greywind's ghost."),
        new(33, -1, "Wie befreie ich Blackwind?", "How do I free Blackwind?",
            "Drei Statuen fordern unterschiedliche Opfer. Lege vor dem Verlies einen eigenen Spielstand an.",
            "Three statues demand different offerings. Make a separate save before entering the dungeon.",
            "Bringe den Statuen 100.000 Gold und 1.000 Edelsteine. Das dritte Opfer führt zur Auslöschung einer Figur. Nimm dafür eine entbehrliche Figur mit und kehre danach zu Blackwinds Geist zurück.",
            "Offer 100,000 gold and 1,000 gems. The third tribute eradicates one character, so bring a character you are willing to lose. Return to Blackwind's ghost afterwards."),
        new(40, -1, "Wo endet der Weg durch die Pyramide?", "Where does the route through the pyramid end?",
            "Suche die Transportröhre. Die Zahlen stammen von den beiden befreiten Zauberern.",
            "Find the transport tube. The two wizards you freed supply the digits.",
            "Bei (15,8) in die Röhre steigen. Verweigert sie wegen der Karten den Eintritt, prüfe, ob du alle sechs Hologramm-Sequenzkarten hast. Danach beim sprechenden Kopf Greywinds und Blackwinds Zahl ohne Trennzeichen eingeben: 645231.",
            "Enter the tube at (15,8). If it refuses entry because of the cards, check that you have all six Hologram Sequencing Cards. Then give the talking head Greywind’s digits followed by Blackwind’s, without a separator: 645231.")
    ];

    // Original text, cross-checked against NWC's Secrets of the Isles and verified entry points.
    internal static readonly (string De, string En, string BodyDe, string BodyEn)[] Route =
    [
        ("1. Fountain Head", "1. Fountain Head",
         "Stell im Gasthaus eine Gruppe mit Heilung und Fernangriffen auf. Erkunde die Stadt, bevor du dich an die Kämpfe unter ihr wagst. Das südliche Tor führt auf die Oberwelt. Die Grube im Osten führt in die Höhle; benutze die Leiter für den Rückweg.",
         "Assemble a party with healing and ranged attacks at the inn. Explore town before tackling the fights below. The southern gate leads outdoors. A pit in the east leads to the cavern; use the ladder to return."),
        ("2. Einem König helfen", "2. Help one king",
         "Hole zuerst den Kreuzritter-Titel für jede mitreisende Figur bei Fire Mane im Ancient Temple of Moo (A-1). Erst dann lassen die drei Königsburgen die Gruppe ein. Suche die Kugeln der ultimativen Macht in den Verliesen: Dragon Cavern, Maze from Hell, Halls of Insanity, Cathedral of Carnage, Dark Warrior’s Keep und Tomb of Terror sind frühe Quellen. Der elfte Orb bei demselben König bringt die blaue Passkarte; speichere davor separat, denn die beiden anderen Burgen gehen dabei verloren.",
         "First get the Crusader skill for everyone travelling with you at Fire Mane in the Ancient Temple of Moo (A-1); the three kings’ castles require it. Look for Ultimate Power Orbs in Dragon Cavern, Maze from Hell, Halls of Insanity, Cathedral of Carnage, Dark Warrior’s Keep and Tomb of Terror. The eleventh orb given to one king earns the Blue Priority Pass Card; make a separate save first, as the other two castles will be lost."),
        ("3. Die beiden Zauberer", "3. The two wizards",
         "Besuche Greywind in C-4 und Blackwind in D-4. Bei Greywind: Gong und Sanduhren im Verlies bedienen, dann zu seinem Geist zurück. Bei Blackwind: drei Opfer im Verlies bringen und wieder mit seinem Geist sprechen. Die Gebietshinweise der Verliese erklären beide Rätsel. Sichere vor Blackwind separat, denn eine Figur geht beim Opfer verloren. Notiere beide Zahlen: Greywind zuerst, Blackwind danach.",
         "Visit Greywind in C-4 and Blackwind in D-4. Free Greywind with the dungeon gong and hourglasses, then return to his ghost. Free Blackwind with three dungeon offerings, then return to his ghost. The dungeon hints explain both puzzles. Save separately before Blackwind: one offering costs a character. Record both halves of the code, Greywind first, then Blackwind."),
        ("4. Die goldene Pyramidenkarte", "4. The Golden Pyramid Key Card",
         "Die goldene Pyramidenkarte ist eine eigene Zugangsvoraussetzung. Suche in A-4 nach der Vitrine und bring eine Figur mit mindestens 50 Stärke mit. Sie ist nicht dieselbe Karte wie die Belohnung des Königs.",
         "The Golden Pyramid Key Card is a separate access requirement. Look for its case in A-4 and bring a character with at least 50 Might. This is not the card awarded by the king."),
        ("5. Sechs Karten aus den Verliesen", "5. Six cards from locked dungeons",
         "Gelb und Blau liegen in Arachnoid Cavern und öffnen Fortress of Fear bzw. Cathedral of Carnage. Grün und Rot liegen in Cyclops Cavern und öffnen Halls of Insanity bzw. Dark Warrior’s Keep. Schwarz liegt in Cursed Cold Cavern (Tomb of Terror), Gold in The Magic Cavern (Maze from Hell). Die Karten stecken in der Fortress of Fear im knarrenden Sarg, in den Halls of Insanity in der Truhe mit Drachenschrift, in Dark Warrior’s Keep in der Eisentruhe, in der Cathedral of Carnage hinter dem Elch-Rätsel und im Tomb of Terror im Grab von Neshek. Im Maze from Hell steht die dunkle Kristallkiste bei (27,23). Nimm eine Figur mit, die schwierige Schlösser knacken kann.",
         "Arachnoid Cavern holds the yellow and blue keys (Fortress of Fear and Cathedral of Carnage). Cyclops Cavern holds the green and red keys (Halls of Insanity and Dark Warrior’s Keep). Find the black key to Tomb of Terror in Cursed Cold Cavern and the gold key to Maze from Hell in The Magic Cavern. Find the cards in the creaking coffin in Fortress of Fear, the chest with draconic writing in Halls of Insanity, the iron chest in Dark Warrior’s Keep, the Mighty Moose riddle in Cathedral of Carnage, and Neshek’s tomb in Tomb of Terror. In the Maze from Hell, the dark crystal chest is at (27,23). Bring someone who can pick difficult locks."),
        ("6. Prüfung im Labyrinth", "6. The maze trial",
         "Suche das Maze from Hell in F-3. Betrachte die Statue bei (14,19). Für das Finale muss jede mitreisende Figur die Auszeichnung Ultimate Adventurer haben. Kontrolliere die Auszeichnungen in der Figurenansicht, bevor du zur letzten Pyramide gehst.",
         "Find the Maze from Hell in F-3. Examine the statue at (14,19). Every active party member needs the Ultimate Adventurer award for the finale. Check each character’s awards before approaching the last pyramid."),
        ("7. Das Finale auf der Feuerinsel", "7. The finale on the Isle of Fire",
         "Nimm die goldene Zugangskarte, die blaue Passkarte und alle sechs Hologrammkarten mit. Folge ab Central Control dem nördlichen Gang nach Westen durch Forward Storage bis Main Control. Bei (15,8) in die Transportröhre steigen. Gib beim sprechenden Kopf beide Zahlenfolgen ohne Trennzeichen als 645231 ein. Speichere vorher in einem getrennten Slot.",
         "Bring the golden access card, the blue pass and all six hologram cards. From Central Control take the northern corridor west via Forward Storage into Main Control. Enter the transport tube at (15,8). Give the talking head both halves of the number without a separator: 645231. Save in a separate slot first.")
    ];

    private readonly StackPanel hints = new() { Margin = new(12) };
    private readonly Func<Hint,bool> mark;
    private readonly Action clear;
    private readonly TabControl tabs;
    private readonly TerraPartySpellPanel partySpells;
    private int area = -1;
    internal bool English { get; }

    internal TerraGuideWindow(bool english, int initialArea, Func<Hint,bool> mark, Action? clear = null)
    {
        English = english; this.mark = mark; this.clear = clear ?? (() => {});
        Title = T("Might & Magic III: Terra – Spielhilfe", "Might & Magic III: Terra – Game guide");
        Width = 660; Height = 530; MinWidth = 350; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        tabs = new TabControl { Margin = new(12) };
        Content = tabs;
        var start = Page(tabs, T("Einstieg", "Getting started"));
        start.Children.Add(Text(T("Das Spiel selbst steuert Gruppe, Inventar und Magie. Speichern und Laden findest du im nativen Steuermenü (Tab). In der deutschen Ausgabe öffnet K die Automap. Der Companion führt daneben die Live-Karte.",
            "Use the game itself to manage your party, inventory and spell casting. Save and load from its control menu (Tab). The Companion tracks a separate live map.")));
        start.Children.Add(Text(T("Erkunde kurze Wege und speichere vor schwierigen Kämpfen. Eine schlagbare Tür oder Wand öffnest du mit der Spielaktion zum Eintreten; die Stärke der ersten beiden handlungsfähigen Figuren zählt.",
            "Explore in short trips and save before difficult fights. Use the game's Bash action for bashable barriers; it uses the Might of the first two conscious party members.")));
        Page(tabs, T("Gebietshinweise", "Area hints"), hints);
        var route = Page(tabs, T("Komplettlösung (Spoiler)", "Walkthrough (spoilers)"));
        route.Children.Add(Text(T("Der Hauptweg bis zum Finale. Die Gebietshinweise vertiefen einzelne Rätsel. Öffne nur das Kapitel, dessen Lösung du sehen möchtest.",
            "The main quest through the finale. Area hints explain individual puzzles in more detail. Open only the chapter you need.")));
        foreach (var chapter in Route)
            route.Children.Add(new Expander { Header = T(chapter.De, chapter.En), Content = Text(T(chapter.BodyDe, chapter.BodyEn)), Margin = new(0,4,0,4) });
        var spells = Page(tabs, T("Zauberlexikon", "Spell reference"));
        AddReference(spells, T("Statisches Nachschlagewerk, keine Live-Zauberliste. Gildenstufe bedeutet die übliche Mindeststufe zum Kauf, nicht zwingend zum Wirken.",
            "Static reference, not your character’s current spells. Guild level is the usual minimum to buy a spell, not necessarily to cast it."),
            TerraReference.Spells.Select(s => (s.De, s.En, T(s.EffectDe, s.EffectEn) + "\n" +
                string.Join("\n", s.Lessons.Select(DescribeLesson)), false)));
        var items = Page(tabs, T("Gegenstandslexikon", "Item reference"));
        AddReference(items, T("Auswahl an Grundausrüstung und Questobjekten. Materialien, Verzauberungen und Ladungen können je Exemplar abweichen.",
            "Selected base equipment and quest items. Materials, enchantments and charges may differ by instance."),
            TerraReference.Items.Select(i => (i.De, i.En, T(i.DetailDe, i.DetailEn), i.Quest)), hideQuest: true);
        partySpells = new TerraPartySpellPanel(English) { Margin = new(12) };
        Page(tabs, T("Gruppenzauber", "Party spells"), partySpells);
        SetArea(initialArea);
    }

    internal bool IsPartySpellPage => tabs.SelectedItem is TabItem { Content: ScrollViewer scroll } &&
        ReferenceEquals(scroll.Content, partySpells);

    internal void SetPartySpells(TerraPartySpells.Character[] party) => partySpells.UpdateParty(party);

    internal void SetArea(int value)
    {
        if (area == value) return;
        area = value;
        clear();
        hints.Children.Clear();
        var rows = KnownHints.Where(h => h.Area == value).ToArray();
        if (rows.Length == 0)
            hints.Children.Add(Text(T("Für diese Live-Karte gibt es noch keinen Gebietshinweis.", "There is no area hint for this live map yet.")));
        foreach (var hint in rows)
        {
            var panel = new StackPanel();
            var detail = new Button { Content = T("Genaueren Hinweis zeigen", "Show a closer hint"), HorizontalAlignment = HorizontalAlignment.Left };
            panel.Children.Add(detail);
            detail.Click += (_, _) =>
            {
                detail.IsEnabled = false;
                panel.Children.Add(Text(T(hint.DetailDe, hint.DetailEn)));
                var answer = new Button { Content = T("Lösung zeigen", "Show solution"), HorizontalAlignment = HorizontalAlignment.Left };
                panel.Children.Add(answer);
                answer.Click += (_, _) =>
                {
                    answer.IsEnabled = false;
                    panel.Children.Add(Text(T(hint.AnswerDe, hint.AnswerEn)));
                    if (hint.Block < 0) return; // Reference-only advice, no unverified live pin.
                    var pin = new Button { Content = T("Erkundetes Feld markieren", "Mark explored square"), HorizontalAlignment = HorizontalAlignment.Left };
                    panel.Children.Add(pin);
                    var feedback = Text("");
                    panel.Children.Add(feedback);
                    pin.Click += (_, _) => feedback.Text = mark(hint)
                        ? T("Auf der Karte markiert.", "Marked on the map.")
                        : T("Nur auf der aktuellen Live-Karte und nach Erkundung möglich.", "Only available on the current live map after exploration.");
                };
            };
            hints.Children.Add(new Expander { Header = T(hint.De, hint.En), Content = panel, Margin = new(0,5,0,5) });
        }
    }

    private string DescribeLesson(TerraReference.Lesson lesson)
    {
        string school = lesson.School switch
        {
            TerraReference.School.Cleric => T("Klerikale Magie", "Cleric magic"),
            TerraReference.School.Druid => T("Druidenmagie", "Druid magic"),
            _ => T("Magierzauber", "Sorcerer magic")
        };
        string cost = lesson.Points + T(" ZP", " SP") +
            (lesson.PerLevel ? T(" je Stufe", " per level") : "") +
            (lesson.Gems > 0 ? $" + {lesson.Gems} " + T("Edelstein(e)", "gem(s)") : "");
        string context = lesson.Use switch
        {
            TerraReference.Use.Combat => T(" · Im Kampf", " · In combat"),
            TerraReference.Use.OutOfCombat => T(" · Außerhalb des Kampfes", " · Outside combat"),
            TerraReference.Use.OutOfCombatOnLand => T(" · An Land, außerhalb des Kampfes", " · On land, outside combat"),
            _ => ""
        };
        return $"{school} · {cost} · {T("Gildenstufe", "Guild level")} {lesson.GuildLevel}{context}";
    }

    private void AddReference(Panel panel, string intro,
        IEnumerable<(string De, string En, string Body, bool Quest)> rows, bool hideQuest = false)
    {
        panel.Children.Add(Text(intro));
        panel.Children.Add(Text(T("Deutschen oder englischen Namen eingeben:", "Enter a German or English name:")));
        var query = new TextBox { Padding = new(6), Margin = new(0,0,0,8) };
        System.Windows.Automation.AutomationProperties.SetName(query, T("Lexikon durchsuchen", "Search reference"));
        panel.Children.Add(query);
        var spoilers = new CheckBox { Content = T("Questobjekte anzeigen (Spoiler)", "Show quest items (spoilers)"), Margin = new(0,0,0,8) };
        if (hideQuest) panel.Children.Add(spoilers);
        var results = new StackPanel();
        panel.Children.Add(results);
        var culture = CultureInfo.GetCultureInfo(English ? "en-US" : "de-DE");
        var ordered = rows.OrderBy(r => T(r.De,r.En), StringComparer.Create(culture,true)).ToArray();
        bool Contains(string value, string term) => culture.CompareInfo.IndexOf(value.Replace('’','\''), term,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        void Draw()
        {
            var term = query.Text.Trim().Replace('’','\'');
            results.Children.Clear();
            foreach (var row in ordered.Where(r => (!hideQuest || !r.Quest || spoilers.IsChecked == true) &&
                (term.Length == 0 || Contains(r.De,term) || Contains(r.En,term))))
            {
                string title = English || row.De == row.En ? row.En : $"{row.De} · {row.En}";
                results.Children.Add(new Expander { Header = title, Content = Text(row.Body), Margin = new(0,4,0,4) });
            }
            if (results.Children.Count == 0) results.Children.Add(Text(T("Keine Treffer.", "No matches.")));
        }
        query.TextChanged += (_,_) => Draw();
        spoilers.Checked += (_,_) => Draw();
        spoilers.Unchecked += (_,_) => Draw();
        Draw();
    }

    private string T(string de, string en) => English ? en : de;
    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 4, 0, 9) };
    private static StackPanel Page(TabControl tabs, string name, StackPanel? panel = null)
    {
        panel ??= new StackPanel { Margin = new(12) };
        tabs.Items.Add(new TabItem { Header = name, Content = new ScrollViewer
            { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        return panel;
    }
}
