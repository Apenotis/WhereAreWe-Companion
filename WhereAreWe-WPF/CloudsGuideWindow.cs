#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed partial class CloudsGuideWindow : CompanionHelpWindow
{
    internal sealed record Localized(string De, string En);
    internal sealed record Hint(int[] Levels, Localized Topic, Localized Direction, Localized Solution);
    internal static bool IsCloudside(int area) => area is > 0 and < 256 or XeenSession.CloudsideSurface;
    private static readonly Hint[] Known =
    [
        new([28], new("Wer steckt hinter der Seuche?", "Who is behind the plague?"),
            new("Gunther braucht einen Beleg, nicht bloß besiegte Monster. Suche in Joes Lager.",
                "Gunther needs evidence, not just defeated monsters. Search Joe’s warehouse."),
            new("Öffne die Kiste mit Joes Rechnung und bring den Fund zu Bürgermeister Gunther zurück. Danach schickt er dich zu den Zwergenminen.",
                "Open the crate holding Joe’s invoice and return the evidence to Mayor Gunther. He will direct you to the dwarf mines.")),
        new([42, 43, 44, 45], new("Wie öffne ich den nächsten Turm?", "How do I open the next tower?"),
            new("Der Schlüssel befindet sich tiefer unten. Nimm Edelsteine mit.", "The key is deeper down. Bring gems."),
            new("Auf Ebene 4 der Höhle der Illusionen kannst du den Schlüssel zum Turm der Hohen Magie für 300 Edelsteine kaufen.",
                "On the fourth level of the Cave of Illusion, buy the Key to the Tower of High Magic for 300 gems.")),
        new([55, 56, 57, 58], new("Wo ist Darzogs Schlüssel?", "Where is the key to Darzog’s Tower?"),
            new("Suche im obersten Stockwerk nach einer Truhe.", "Look for a chest on the highest floor."),
            new("Die Schlüsseltruhe ist auf Ebene 4. Mit dem Schlüssel gelangst du danach in Darzogs Turm im Sektor D-3.",
                "The key chest is on level four. Use its key to enter Darzog’s Tower in sector D-3.")),
        new([59, 60, 61, 62], new("Wer muss aus dem Turm befreit werden?", "Who needs rescuing from this tower?"),
            new("Artemus wartet auf Nachricht über Crodo.", "Artemus is waiting for news of Crodo."),
            new("Befreie Crodo und melde dich bei Artemus in Schloss Burlock. Die Belohnung ist die Erlaubnis für das Verlies unter Neuburg.",
                "Free Crodo, then return to Artemus in Castle Burlock. He gives you the permit to dig the dungeon beneath Newcastle.")),
        new([63, 64, 65, 66, 72, 73, 74], new("Wie geht der Ausbau von Neuburg weiter?", "How do I finish building Newcastle?"),
            new("Ausbau und Besuche wechseln sich ab. Verlasse dich nicht allein auf den Kauf der Urkunde.",
                "Alternate castle upgrades with visits to Newcastle. The deed alone does not finish it."),
            new("Bezahle den Ausbau in Burlock und besuche Neuburg danach erneut: zuerst für den Grabstein, später für den Golemstein. Nach Crodos Rettung gibt Artemus die Grabung frei.",
                "Pay for upgrades in Burlock, then visit Newcastle again for the Tomb stone and later the Golem stone. After you rescue Crodo, Artemus authorizes the excavation.")),
        new([71], new("Welche Waffe kann Xeen verletzen?", "What weapon can hurt Xeen?"),
            new("Das Verlies unter Neuburg enthält keine gewöhnliche Waffe.", "The weapon below Newcastle is no ordinary sword."),
            new("Suche das Xeen-Töter-Schwert im ausgebauten Verlies. Rüste es für den Endkampf aus: Normale Waffen erledigen Lord Xeen nicht.",
                "Find the Xeen Slayer Sword in the completed dungeon. Equip it for the final battle; ordinary weapons cannot defeat Lord Xeen.")),
        new([75, 76, 77, 78], new("Was fehlt für den Schlusskampf?", "What do I need for the final battle?"),
            new("Erst die Treppe sichern und dann die passende Waffe ausrüsten.", "Make the stairs safe, then equip the right weapon."),
            new("Schalte die Fallen der zentralen Treppe ab und besiege Lord Xeen mit dem Xeen-Töter. Untersuche danach den Spiegel; der Kampf allein ist nicht das Ende.",
                "Disable the central stairway traps and defeat Lord Xeen with the Xeen Slayer. Examine the mirror afterwards; the fight alone is not the ending."))
    ];
    private static readonly (Localized Name, Localized Text)[] Chapters =
    [
        (new("1. Vertigo und die erste Ausrüstung", "1. Vertigo and early equipment"),
         new("Stell im Gasthaus eine Gruppe mit Heilung und Fernangriffen zusammen. Rede mit Bürgermeister Gunther, finde Joes Rechnung und bring sie zurück. Die Zwergenminen sind eine frühe Gelegenheit, die Gruppe zu stärken.",
             "Build a party with healing and ranged attacks at the inn. Speak to Mayor Gunther, find Joe’s invoice and bring it back. The dwarf mines are an early chance to strengthen the party.")),
        (new("2. Burlock und der Bauplatz", "2. Burlock and the building site"),
         new("Ein Paladin bringt den Zugang zu Burlock mit. Ohne ihn: Finde Falistas Alacorn auf Ebene 4 des Hexenturms und gib ihn Valia in F-4. Kaufe beim Steuereintreiber in C-4 für 50.000 Gold die Urkunde für Neuburg. Besorge den Yak-Stein von Mirabeth in D-4 und hole aus dem Yak-Tempel die ersten Megakredite. Rede in Burlock mit Artemus und bezahle die erste Ausbaustufe mit fünf Megakrediten.",
             "A Paladin meets Burlock’s entry requirement. Otherwise, retrieve Falista’s Alacorn on Witch Tower level four and take it to Valia in F-4. Buy the Newcastle deed from the taxman in C-4 for 50,000 gold. Get the Yak Stone from Mirabeth in D-4 and collect your first Megacredits in the Temple of Yak. Speak to Artemus in Burlock and fund the first upgrade with five Megacredits.")),
        (new("3. Baustufen und Megakredite", "3. Upgrades and Megacredits"),
         new("Nach dem Ausbau in Burlock nach Neuburg zurückkehren: Nimm den Stein für das Grab des Terrors, hol dort mindestens fünf Megakredite und bezahle den nächsten Ausbau. Beim nächsten Besuch bekommst du den Golemstein. Falls dir später Geld für die letzte Baustufe fehlt, suche im Golem-Dungeon nach weiteren Megakrediten.",
             "Return to Newcastle after paying for construction at Burlock. Take the Tomb of Terror stone, recover at least five Megacredits there, and fund the next upgrade. Pick up the Golem Stone on your next visit. If you still need Megacredits for the last upgrade, look in the Golem Dungeon.")),
        (new("4. Zwei Schlüssel und Crodos Rettung", "4. Two keys and Crodo’s rescue"),
         new("Kaufe auf Ebene 4 der Höhle der Illusionen den Turmschlüssel für 300 Edelsteine. Im Turm der Hohen Magie liegt auf Ebene 4 der Schlüssel zu Darzogs Turm. Befreie dort Crodo und kehre zu Artemus zurück, damit er das Verlies von Neuburg genehmigt.",
             "Buy the tower key on the fourth level of the Cave of Illusion for 300 gems. The fourth level of the Tower of High Magic holds the key to Darzog’s Tower. Rescue Crodo there, then return to Artemus for permission to build Newcastle’s dungeon.")),
        (new("5. Das Schwert gegen Xeen", "5. The sword that can defeat Xeen"),
         new("Falls du noch keine fünf Megakredite für die letzte Baustufe hast, hole die übrigen im Yak-Tempel oder im Golem-Dungeon. Bezahle den letzten Ausbau in Burlock erst nach Artemus’ Genehmigung. Suche anschließend im Verlies von Neuburg das Xeen-Töter-Schwert; bring es ausgerüstet zum Endkampf mit.",
             "If you still need Megacredits for the last upgrade, look for the rest in the Temple of Yak or the Golem Dungeon. Pay for the final upgrade in Burlock after Artemus grants his permit. Retrieve the Xeen Slayer Sword from Newcastle’s dungeon and equip it before the fight.")),
        (new("6. Auf die Wolke von Schloss Xeen", "6. Reaching Castle Xeen’s cloud"),
         new("Gewinne beim Wolkenjahrmarkt die vier Spiele und tausche die Preise gegen eine Lord-Xeen-Puppe ein. Steige über Darzogs Turm zu den Wolken. Vom Schild mit dem Hinweis auf Xeen aus nach Norden blicken und neun Felder teleportieren. Die Puppe ermöglicht den Einlass.",
             "Win the four Cloud Carnival games and exchange the prizes for a Lord Xeen doll. Climb Darzog’s Tower to the clouds. From the sign pointing to Xeen, face north and teleport nine squares. The doll gets you through the entrance.")),
        (new("7. Lord Xeen und der Spiegel", "7. Lord Xeen and the mirror"),
         new("Speichere separat. Entschärfe die Fallen an der zentralen Treppe, bevor du nach oben gehst. Benutze im Kampf den Xeen-Töter. Nimm nach dem Sieg Xeens Zepter und untersuche den Spiegel, um die Clouds-Kampagne abzuschließen. Der Wechsel zur anderen Welthälfte ist eine eigene Aufgabe.",
             "Make a separate save. Disable the central stair traps before climbing. Use the Xeen Slayer against Lord Xeen. Take Xeen’s sceptre after the fight and examine the mirror to finish the Clouds campaign. Travelling to the other half of the world is a separate task."))
    ];

    private readonly StackPanel hints = new() { Margin = new(12) };
    private int area = -1;
    internal bool English { get; }
    internal bool IsDark { get; }

    internal CloudsGuideWindow(bool english, int initialArea, bool darkside = false, bool combined = false)
    {
        English = english;
        IsDark = darkside;
        Title = darkside ? T("Might & Magic V: Darkside of Xeen – Spielhilfe", "Might & Magic V: Darkside of Xeen – Game guide") :
            T("Might & Magic IV: Clouds of Xeen – Spielhilfe", "Might & Magic IV: Clouds of Xeen – Game guide");
        Width = 660; Height = 520; MinWidth = 350; MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var tabs = new TabControl { Margin = new(12) };
        Content = tabs;
        var intro = Page(tabs, T("Einstieg", "Getting started"));
        intro.Children.Add(Text(darkside ? T("Diese Spielhilfe begleitet die Darkside-Kampagne.", "This guide covers the Darkside campaign.") :
            T("Diese Spielhilfe begleitet die Clouds-Kampagne.", "This guide covers the Clouds campaign.")));
        intro.Children.Add(Text(T("Gruppe, Inventar und Magie bleiben im Originalspiel. Tab öffnet das Steuermenü für Speichern und Laden.",
            "The original game handles the party, inventory and magic. Tab opens the native control panel to save or load.")));
        intro.Children.Add(Text(T("Die Live-Karte zeigt den erkundeten Weg. Gebietshinweise verraten die Lösung erst auf Wunsch. Die Kapitel helfen dir, wenn du zwischen mehreren Aufgaben den Überblick verlierst.",
            "The live map tracks explored ground. Area hints hide the answer until you ask. The walkthrough chapters help when you have several quests on the go.")));
        Page(tabs, T("Gebietshinweise", "Area hints"), hints);
        var route = Page(tabs, T("Komplettlösung (Spoiler)", "Walkthrough (spoilers)"));
        route.Children.Add(Text(darkside
            ? T("Hauptquest von Schlossblick bis Alamar. Öffne nur das gewünschte Kapitel.", "Main quest from Castleview to Alamar. Open only the chapter you need.")
            : T("Hauptquest von Vertigo bis zum Spiegel. Öffne nur das gewünschte Kapitel.", "Main quest from Vertigo to the mirror. Open only the chapter you need.")));
        foreach (var c in darkside ? DarkChapters : Chapters)
            route.Children.Add(new Expander { Header = Tr(c.Name), Content = Text(Tr(c.Text)), Margin = new(0,4,0,4) });
        if (combined)
        {
            var travel = Page(tabs, T("Weltenwechsel", "Between worlds"));
            travel.Children.Add(Text(T("In World of Xeen verbindet die Pyramide vor Vertigo beide Welthälften. In Schlossblick steht die Rückreisepyramide nahe Zelda. Betritt das Feld, drehe dich zur sichtbaren Öffnung und klicke sie an. Falls die CD-Fassung einen Datenträgerwechsel verlangt, drücke in der GOG-DOSBox Strg+F4 und danach Eingabe.",
                "In World of Xeen the pyramid outside Vertigo links both halves. The return pyramid in Castleview is near Zelda. Step onto its square, face the visible entrance and click it. If the GOG CD edition asks you to change discs, press Ctrl+F4 in DOSBox, then Enter.")));
            travel.Children.Add(new Expander
            {
                Header = T("Gemeinsames Finale (Spoiler)", "Combined ending (spoilers)"),
                Margin = new(0,8,0,4),
                Content = Text(T(
                    "Beende zuerst beide Kampagnen und behalte Xeens Zepter und den Würfel der Macht. Aktiviere auf Cloudside die vier Geräte in den Ecken der Oberwelt und wecke auf Darkside die vier Elementarschläfer.\n\n"
                    + "Hol den Schlüssel zum Drachenturm aus Alamars Verlies. Steige auf die Drachenwolke, nimm die silberne Karte und zeige sie dem Schädel im Verlies. Hinter der geöffneten Platte liegt der Schlüssel zum Dunklen Turm. Hol dort auf Ebene 4 die goldene Karte und kehre zum zweiten Schädel zurück. Roland gibt dir danach das Amulett für die Südliche Sphinx.\n\n"
                    + "Bring Halons Apparat aus Clouds zu Picard in der Südlichen Sphinx. Sein Öffnungsklang hebt die Sperre im Dunklen Turm auf. Folge auf den Wolken der Ahnen der Spirale zur mittleren Pyramide. Halte Schweben aktiv und überquere einzelne Lücken mit Sprung. Plane den Aufstieg so, dass du nicht um 5 Uhr morgens von den Wolken fällst. Stehst du schon direkt vor der Pyramide und siehst ihren Eingang, brauchst du keinen weiteren Sprung: Klicke die Pyramide an. Sind die Voraussetzungen erfüllt, lädt der Drachenpharao zur Vereinigungszeremonie ein.",
                    "Finish both campaigns first, keep the Sceptre and Cube of Power, activate the four devices in the corners of the Cloudside overworld, and awaken the four elemental Sleepers on Darkside.\n\n"
                    + "Fetch the Dragon Tower key from Alamar’s dungeon and collect the silver card on Dragon Cloud. Show the card to the skull in the dungeon; beyond it is the Darkstone Tower key. Retrieve the gold card on Darkstone Tower level four, then return to the second skull. Roland gives you the Southern Sphinx amulet.\n\n"
                    + "Take Halon's widget from Clouds to Picard in the Southern Sphinx. His chime opens the Darkstone Tower barrier. Follow the spiral through the Clouds of the Ancients to the central pyramid. Keep Levitate active and use Jump over single-square gaps. Plan your ascent to avoid falling from the clouds at 5 a.m. If you are already in front of the pyramid and can see its entrance, you do not need another Jump: click the pyramid. If the requirements are met, the Dragon Pharaoh invites you to the ceremony."))
            });
        }
        AddFieldReference(tabs,combined);
        SetArea(initialArea);
    }

    internal void SetArea(int value)
    {
        if (area == value) return;
        area = value;
        hints.Children.Clear();
        foreach (var hint in (IsDark ? DarkHints : Known).Where(h => h.Levels.Contains(value)))
        {
            var panel = new StackPanel();
            var detail = Button(T("Genaueren Hinweis zeigen", "Show a closer hint"));
            panel.Children.Add(detail);
            detail.Click += (_, _) =>
            {
                detail.IsEnabled = false;
                panel.Children.Add(Text(Tr(hint.Direction)));
                var answer = Button(T("Lösung zeigen", "Show solution"));
                panel.Children.Add(answer);
                answer.Click += (_, _) =>
                {
                    answer.IsEnabled = false;
                    panel.Children.Add(Text(Tr(hint.Solution)));
                };
            };
            hints.Children.Add(new Expander { Header = Tr(hint.Topic), Content = panel, Margin = new(0,5,0,5) });
        }
        if (hints.Children.Count == 0)
            hints.Children.Add(Text(T("Für diese Live-Karte ist kein eigener Hinweis hinterlegt. In der Komplettlösung findest du den Hauptweg.",
                "There is no dedicated hint for this live map. See the walkthrough for the main quest.")));
    }

    private string Tr(Localized value) => T(value.De, value.En);
    private string T(string de, string en) => English ? en : de;
    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0,4,0,9) };
    private static Button Button(string label) => new() { Content = label, HorizontalAlignment = HorizontalAlignment.Left };
    private static StackPanel Page(TabControl tabs, string name, StackPanel? panel = null)
    {
        panel ??= new StackPanel { Margin = new(12) };
        tabs.Items.Add(new TabItem { Header = name, Content = new ScrollViewer
            { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        return panel;
    }
}
