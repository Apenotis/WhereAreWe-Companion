#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WhereAreWe.Wpf;

internal static class GrimrockOneGuide
{
    internal const string Profile = "GrimrockOneGuide";
    internal record Chapter(string Name,string[] German,string[] English);
    internal static readonly Chapter[] Chapters =
    [
        new("Into the Dark", [
            "Nimm die Fackel links am ersten Gitter aus der Halterung und rüste sie aus. Halte das nächste Gitter mit einem Gegenstand auf der Bodenplatte offen.",
            "Hol den Messingschlüssel von der Ablage. Suche in der Sackgasse nach dem Wandknopf für den ersten Eisenschlüssel. Schließe die Grube, indem du einen Stein auf die Platte dahinter wirfst; dort liegt ein weiterer Eisenschlüssel.",
            "Sammle beide blauen Edelsteine: einer liegt hinter dem Hebelgitter bei den Pilzwesen, der andere hinter dem Schneckengitter. Stecke sie in das steinerne Gesicht. Hinter dem Skelett gelangst du zum Lebenskristall und zur Treppe."
        ], [
            "Take the torch out of its bracket to the left of the first gate and equip it. Leave an object on the pressure plate to keep the next gate open.",
            "Get the Brass Key from the shelf. Look for a wall switch in the dead end to find the first Iron Key. Throw a rock onto the plate beyond the pit to close it and reach another Iron Key.",
            "Collect both Blue Gems, one beyond the lever gate near the herders and the other beyond the snail gate. Fit them in the stone face. Beyond the skeleton are the Crystal of Life and stairs."
        ]),
        new("Old Tunnels", [
            "Suche die zwei Messingschlüssel zum Doppelschloss. Um die Grube unterwegs zu schließen, wirf einen Gegenstand auf die Bodenplatte jenseits der Grube.",
            "Geh durch das Doppeltor und benutze den Teleporter. Der nächste Messingschlüssel liegt im Bereich mit den Pilzwesen; er öffnet den späteren Durchlass. Nimm nach Möglichkeit den Schädel mit, bevor du zu Ebene 3 gehst."
        ], [
            "Find two Brass Keys for the double lock. Throw an object onto the pressure plate across the pit to close it.",
            "Use the portal beyond the double gate. Find the next Brass Key around the herders and use it at the later lock. If you can, take a skull before continuing to level 3."
        ]),
        new("Pillars of Light", [
            "Entferne die Fackel von der Wand und besetze alle drei Fackelhalter am Mittelpfeiler. Besorge danach im ersten Abschnitt den Messingschlüssel und halte Ersatzfackeln bereit.",
            "Für das Tor mit zwei Eisenschlössern brauchst du je einen Schlüssel aus den benachbarten Prüfungen. Bei der Opferprüfung legst du einen Gegenstand durch das Gitter auf die Klappe und drückst den Knopf. Dreh dich nach der Belohnung um und hole den Schlüssel von der Ablage.",
            "Beim späteren Zeittor öffnet der nördliche Knopf am Pfeiler eine Abkürzung. Nutze danach den westlichen Knopf und den kürzeren südlichen Weg; drinnen hält ein weiterer Knopf das Gitter offen."
        ], [
            "Remove the torch from the wall and fill all three brackets on the middle pillar. Find the Brass Key in the first section and keep some spare torches.",
            "The double iron lock needs one key from each of the nearby trials. At the sacrifice puzzle, place something through the grate on the hatch and press the switch. Turn around to find the rewarded key.",
            "The pillar's northern switch opens a shortcut by the later timed gate. Then use the western switch and take the shorter southern route. A switch on the far side keeps the gate open."
        ]),
        new("Archives", [
            "Blockiere die Energiekugel am Eingang, nachdem du das Gitter per Knopf geöffnet hast. Fange dann je ein Skelett in den drei Zellen, damit es die jeweilige Bodenplatte unten hält. Gegenstände genügen hier nicht.",
            "Im Archiv gehören die vier Schriftrollen aus den Nebenwegen zu den passenden Satzanfängen im Pfeilersaal. Bei Time and Tide schickst du nach den drei Klicks einen Wurfgegenstand durch den kurz erscheinenden Teleporter. In The Catacomb entlastest du drei Platten und lässt die Skelette mit dem Hebel aus dem Gehege.",
            "Bei Trails of Thought schalten die Platten die Teleporter um; arbeite dich zuerst zum Knopf hinten links im Feldraster, danach zur gegenüberliegenden Tür. In der Grubenfolge dahinter gehst du vom Tor vor, vor, zurück, seitwärts rechts, seitwärts links.",
            "Ordne den Rollen die sinngemäßen Anfänge zu: Gefangenschaft und Tiefe; vergessene Verbrechen und fehlende Vergebung; hallende Höhlen und sein Ruf. Die Rolle aus Beast Gardens gehört zum Schlaf: Der Gefangene schläft, träumt aber weiter."
        ], [
            "Block the energy bolt after opening the entrance gate. Then lure one skeleton onto the plate in each of the three cells. Inventory items will not keep these plates down.",
            "The four side routes give you scrolls whose endings match the inscriptions in the pillar hall. In Time and Tide, send a throwable through the briefly appearing portal after the three clicks. In The Catacomb, unload the three plates and let the skeletons out with the lever.",
            "In Trails of Thought, the plates toggle portals. Reach the rear-left wall switch of the grid before heading to the door on the far side. In the following pit section, from the gate move forward, forward, back, strafe right, strafe left.",
            "Match the endings by meaning: imprisonment with the depths, forgotten crimes with no forgiveness, and echoing caverns with his call. The Beast Gardens scroll goes in the sleeping alcove: the prisoner sleeps but is still dreaming."
        ]),
        new("Hallways", [
            "Erkunde die beiden Zweige nach den Ornate Keys. Im Grubenraum startet der Knopf eine wandernde Brücke; der Hebel legt ihre Richtung fest. Folge dem Schließen der Falltüren statt über offene Gruben zu laufen.",
            "Lege einen Gegenstand auf die Ablage, bevor du den Schlüssel im Raum mit den versteckten Gegnern nimmst. Öffne am Ende beide Sperren mit den beiden Ornate Keys."
        ], [
            "Explore both branches for the Ornate Keys. In the pit room the switch starts a moving bridge and the lever controls its direction. Follow the closing hatches.",
            "Put an object on the shelf before removing the key in the ambush room. Use the two Ornate Keys on the locks leading downstairs."
        ]),
        new("Trapped", [
            "Sammle die runden Schlüssel aus den abzweigenden Prüfungen. Drei öffnen den Hauptweg; der vierte Schlüssel führt zur optionalen Eisentür.",
            "Bei der schnellen Grubenprobe: Betätige zuerst den äußeren Knopf, dann die Ostseite am Pfeiler und lauf am südlichen Loch vorbei zum Schlüssel. Entferne dort die Fackel, damit du über die geschlossene Grube zurückkommst. Goldschlüssel für die Wahlbeute sind nicht nötig, um weiterzugehen."
        ], [
            "Collect the Round Keys from the branching trials. Three open the main route; the fourth is for the optional Iron Door.",
            "For the timed pit trial, use the outer switch, then the east face of the pillar, then run around the southern pit to the key. Remove the torch there to close your return route. The gold-key reward vault is optional."
        ]),
        new("Ancient Chambers", [
            "Nutze die Portale, um die getrennten Gänge zu erschließen. Bei der Grubenreihe geh auf das mittlere Feld, sobald es sicher ist, und fang die Energiekugel ab, bevor sie die Klappen wieder öffnet. Am Ende öffnet der Knopf in der nordwestlichen Ecke die Tür.",
            "Der normale Abstieg reicht für die Hauptgeschichte. Für den Dismantler musst du stattdessen den zeitgesteuerten Geheimgang nach einem Runenknopf im Nordwesten erreichen und dessen Treppe benutzen."
        ], [
            "Use the portals to reach the separated passages. At the pits, step onto the central tile when safe and intercept the energy bolt before it reopens the hatches. The northwest corner switch opens the exit gate.",
            "The ordinary stairway is enough for the main story. To reach the Dismantler, use the stairs beyond the timed passage controlled by the hidden rune switch in the northwest."
        ]),
        new("The Vault", [
            "Folge dem Abstieg aus Ancient Chambers. Die meisten Abzweige hier sind Beutewege und hängen vom Eingang ab. Kommst du auf der normalen Treppe an, ist der seltene Dismantler nicht von hier erreichbar: geh für ihn zu Ebene 7 zurück.",
            "Für den Hauptweg brauchst du den Gear Key der Eisentür nicht. Nimm die abwärts führende Treppe in den ersten Goromorg-Tempel."
        ], [
            "Descend from Ancient Chambers. Most branches here are optional and depend on where you entered. The Dismantler is inaccessible from the ordinary staircase; go back to level 7 for its separate entrance.",
            "The Gear Key and Iron Door are optional. Take the stairs down into the first Goromorg temple."
        ]),
        new("Goromorg Temple I", [
            "Entferne den Wandbehang beim ersten Tor, um den Knopf für den Wächter mit dem Ornate Key zu finden. Gewichte im Schachbrettraum die abwechselnd markierten Felder. Hebe einen Bolzen oder Pfeil, einen Stein, einen Schädel und einen übrigen Schlüssel auf.",
            "Öffne das Outer Sanctum mit dem ersten Ornate Key. Benutze die Portale in der Reihenfolge West, Nord, Süd, West. Halte im folgenden Abschnitt die Bodenplatten mit Gegenständen gedrückt, überquere die zeitgesteuerte Klappe und ziehe beide Hebel für den nächsten Ornate Key.",
            "Im Pfeilergang nimm in jeder Hälfte diese Spur: links, links, rechts, links, rechts, rechts, rechts, links, links. Verteile an den vier Inschriften Geschoss, Stein, Schädel und Schlüssel nach ihrem Sinn. Zum Abstieg öffnest du das Spiraltor mit dem Ornate Key."
        ], [
            "Cut the drape at the first gate to expose the switch for the guardian carrying an Ornate Key. Weigh down the alternate marked tiles in the checkerboard room. Keep one arrow or quarrel, a rock, a skull and a spare key.",
            "Use the first Ornate Key at the Outer Sanctum. Take the portals west, north, south, west. Then use objects to keep the pressure plates down, cross the timed hatch, and pull both levers to reach the next Ornate Key.",
            "Use this track in each half of the pillared corridor: left, left, right, left, right, right, right, left, left. Match the four inscriptions with projectile, rock, skull and key. Use the Ornate Key to enter the spiral leading down."
        ]),
        new("Goromorg Temple II", [
            "Sammle die runden Schlüssel. Leg den roten Edelstein auf die Ablage im Nordosten und beschwere die Platte für den zugehörigen Gang. Nimm den Stein später wieder mit.",
            "Beim Inner Sanctum öffnest du zuerst die westliche Sperre, löst die Kugel aus und schaltest dann mit dem nördlichen Knopf den östlichen Abschnitt frei. Aktiviere danach den Teleporter am südöstlichen Wandknopf.",
            "Hole beide Ornate Keys. Am Altar vermeidest du die Falle mit einem Ersatzgegenstand; die fünf Hebel stellst du von links auf unten, unten, oben, unten, oben. Hinter dem Doppelschloss führt der Weg zum Prison Key. Ohne ihn öffnet sich die Gefängnistür nicht."
        ], [
            "Get the Round Keys. Place the Red Gem on the northeast shelf and weigh down the plate to open that branch. Retrieve the gem before leaving.",
            "At the Inner Sanctum, open the western gate, launch the bolt, then use the northern switch to clear the eastern section. Use the southeast wall switch afterwards to activate the teleporter.",
            "Get both Ornate Keys. Leave a substitute on the altar to avoid the ambush, and set the five levers left to right down, down, up, down, up. Beyond the paired locks, collect the Prison Key for level 12."
        ]),
        new("The Tomb", [
            "Beim Abstieg vom Tempel führt der sichtbare Hauptweg zunächst weiter ins Gefängnis. Den abgetrennten Bereich Tomb of Designers erreichst du erst vom Gefängnis aus.",
            "Im Tomb of Designers wird die Weapon of Power erst in Dunkelheit sichtbar: nimm die Wandfackel ab und entferne auch eigene Lichtquellen. Nimm die Waffe und kehre durch den neuen Teleporter zur Ebene 12 zurück."
        ], [
            "The main descent from the temple first takes you toward the prison. Enter the separated Tomb of Designers later from the prison side.",
            "The Weapon of Power appears only in darkness. Take the torch out of the wall bracket and extinguish or unequip your other light sources. Pick up the weapon and use the new teleporter back to level 12."
        ]),
        new("The Prison", [
            "Öffne die Gefängnistür mit dem Prison Key vom Tempel. Lass dich in eine der Gruben fallen, um die vier fehlenden Teile aus The Cemetery zu holen. Kläre offene Abstecher, bevor du den Würfel zusammensetzt.",
            "Setze die Teile nach Seiten ein: die Kugel („Ore“) im Norden, Bladed Gear im Osten, Infusor im Süden, Steel Gear im Westen. Weiche dem aktivierten Würfel aus und geh durch den neu geöffneten Teleporter zur Treppe zum Tomb of Designers.",
            "Kehre mit der Weapon of Power zurück. Ihr Blitz stoppt den Würfel kurz. Laufe um ihn herum und nimm in mehreren solchen Pausen alle vier Teile wieder heraus. Erst dann leuchtet er orange und lässt sich mit Blitzangriffen oder normalen Waffen besiegen. Bleib nicht in seiner Fahrspur: Der Würfel kann die ganze Gruppe überrollen. Nach dem Sieg startet die Fluchtsequenz automatisch."
        ], [
            "Unlock the prison using the Temple's Prison Key. Drop through a pit to collect the four missing parts in The Cemetery. Finish any excursions you want before assembling the cube.",
            "Fit the Ore north, Bladed Gear east, Infusor south and Steel Gear west. Dodge the animated cube and take the newly opened teleporter to the stairs into the Tomb of Designers.",
            "Return with the Weapon of Power. Its bolt stops the cube briefly. Circle it and remove all four parts during those pauses. Once it glows orange, it can take damage from lightning or ordinary attacks. Stay out of its path: the cube can crush the whole party. The escape sequence starts automatically after the fight."
        ]),
        new("The Cemetery", [
            "Suche in den Seitenbereichen Ore, Bladed Gear, Infusor und Steel Gear. Nimm alle vier mit. Die Vorratskammern mit Goldschlössern sind Zusatzbeute.",
            "Kehre durch den Teleporter ins Gefängnis zurück. Falls du später im Finale herunterfällst, kannst du hier am Lebenskristall heilen, bevor du zurückkehrst."
        ], [
            "Search the side passages for the Ore, Bladed Gear, Infusor and Steel Gear. Collect all four; the gold-key supply rooms are optional.",
            "Use the portal back to the prison. If you fall here during the finale, the Crystal of Life can help before you return."
        ])
    ];

    internal static readonly ArkaniaHintsWindow.Topic[] Hints =
    [
        Hint(1,"Gitter am Eingang","Entrance gate",
            ["Nicht alles an der Wand ist nur Dekoration.","Schau auf die Lichtquelle links vom Gitter.","Tritt direkt vor das Gitter, dreh nach links und nimm die Fackel aus der Halterung."],
            ["Not everything on the wall is decoration.","Look at the light on the left of the gate.","Stand in front of the gate, turn left and take the torch out of its bracket."],"TorchGate"),
        Hint(1,"Das Gitter fällt wieder zu","The gate closes again",
            ["Der Mechanismus reagiert auf Gewicht.","Die Gruppe muss nicht selbst auf der Platte bleiben.","Lass einen Stein oder einen leichten Gegenstand auf der Platte liegen und geh durchs Gitter."],
            ["The mechanism responds to weight.","Your party does not have to stay on the plate.","Leave a rock or another item on the plate and walk through the gate."],"EntrancePlate"),
        Hint(1,"Die Augen des Steingesichts","The stone face's eyes",
            ["Schau auf die Form der beiden Vertiefungen.","Zwei Funde dieser Ebene sind gleichfarbig.","Setze beide blauen Edelsteine in die Augen ein. Einer liegt bei den Pilzwesen hinter dem Hebelgitter, der andere im Abschnitt mit den Schnecken."],
            ["Look at the shape of the two recesses.","Two items on this floor share a colour.","Fit the two Blue Gems in the eyes. Find one beyond the herder-area lever gate and one in the snail section."],"StoneFace"),
        Hint(2,"Über die erste Grube","Across the first pit",
            ["Du musst nicht hinüberspringen.","Jenseits der Lücke ist ein Mechanismus am Boden.","Wirf einen Gegenstand auf die Bodenplatte gegenüber; sie schließt die Grube."],
            ["You do not need to jump.","There is a floor mechanism across the gap.","Throw an object onto the far plate to close the pit."]),
        Hint(3,"Fackeln am Pfeiler","Torches on the pillar",
            ["Nicht jedes Licht muss an seinem Platz bleiben.","Vergleiche den Pfeiler mit den Halterungen an der Wand.","Nimm die Fackel von der Wand und fülle alle drei Halterungen am Mittelpfeiler."],
            ["Some lights are meant to be moved.","Compare the pillar with the brackets on the walls.","Take the torch off the wall and fill all three brackets on the central pillar."],"Pillar"),
        Hint(4,"Drei Käfige","Three cages",
            ["Überlege, was gleichzeitig in allen drei Käfigen stehen könnte.","Ein Gegenstand reicht hier nicht. Die Skelette folgen dir.","Locke je ein Skelett auf die Platte in jedem Käfig und lass es dort eingeschlossen. Das Ausgangstor öffnet sich."],
            ["Think what could stand in all three cages at once.","Objects will not do. The skeletons follow you.","Lure one skeleton onto each cage plate and leave it imprisoned. The exit opens."],"BeastGardens"),
        Hint(5,"Eine Brücke auf Zeit","A bridge on a timer",
            ["Achte darauf, welche Klappe sich als Nächstes schließt.","Knopf und Hebel haben unterschiedliche Aufgaben.","Wähle die Laufrichtung mit dem Hebel, starte die Folge am Knopf und folge den sich schließenden Klappen."],
            ["Watch which hatch closes next.","The switch and lever do different things.","Set the direction with the lever, start the sequence with the button, and follow the closing hatches."],"ChamberOfPits"),
        Hint(6,"Der runde Schlüssel hinter den Klappen","The Round Key beyond the hatches",
            ["Verringere zuerst das Gepäck, falls die Gruppe zu langsam ist.","Die beiden Knöpfe müssen kurz nacheinander gedrückt werden.","Drück den äußeren Knopf, dann den Knopf an der Ostseite des Pfeilers. Lauf um das südliche Loch zum Schlüssel; nimm dann die Fackel für den Rückweg ab."],
            ["If the party is slow, lighten the load first.","The two switches must be pressed in quick succession.","Press the outer switch, then the one on the pillar's east face. Run around the southern pit, take the key, then remove the torch for the way back."],"HallsOfFire"),
        Hint(7,"Was öffnet die Gruben wieder?","What reopens the pits?",
            ["Beobachte den Raum, statt sofort loszulaufen.","Die Energiekugel ist genauso wichtig wie die Bodenfelder.","Geh beim Schließen der Klappen in die Mitte und fang die Kugel ab. Der Knopf in der nordwestlichen Ecke öffnet die Ausgangstür."],
            ["Watch the room before rushing in.","The energy bolt is as important as the floor tiles.","Move to the middle when the hatches close and intercept the bolt. The northwest corner switch opens the exit."]),
        Hint(8,"Ein anderer Abstieg","A different way down",
            ["Nicht alle Treppen von oben führen in denselben Bereich.","Für die besondere Waffe musst du den Zugang auf Ebene 7 wechseln.","Auf Ebene 7 den nordwestlichen Runenknopf drücken und schnell durch den zeitgesteuerten Gang zur verborgenen Treppe. Der normale Abstieg genügt für die Hauptgeschichte."],
            ["Not all stairs from above reach the same place.","For the special sword, change your entrance on level 7.","On level 7, use the northwest rune switch and hurry through the timed passage to its hidden staircase. The ordinary route is enough for the story."]),
        Hint(9,"Portale im Outer Sanctum","Outer Sanctum portals",
            ["Wiederholte Rückkehr in die Mitte bedeutet nicht, dass die Portale nutzlos sind.","Das Rätsel merkt sich die Reihenfolge der Räume.","Benutze West, Nord, Süd, West, um den nächsten Abschnitt zu erreichen."],
            ["Being returned to the middle does not make the portals pointless.","The puzzle remembers the order in which you enter the rooms.","Take west, north, south, west to reach the next section."],"OuterSanctum"),
        Hint(10,"Die fünf Hebel","The five levers",
            ["Vergleiche die gegenüberliegenden Steinsäulen.","Der Abstand jeder Säule bestimmt die Stellung ihres Hebels.","Von links nach rechts: unten, unten, oben, unten, oben."],
            ["Compare the stone pillars opposite you.","The distance of each pillar determines its lever position.","From left to right: down, down, up, down, up."]),
        Hint(11,"Eine unsichtbare Waffe","An invisible weapon",
            ["Manchmal macht mehr Licht die Suche schwieriger.","Alle Lichtquellen zählen, nicht nur deine eigene Fackel.","Entferne die Wandfackel und lösche oder verstaue andere Lichtquellen: Die Weapon of Power erscheint."],
            ["Sometimes more light makes the search harder.","All light sources count, not just your own torch.","Remove the wall torch and put away or extinguish other lights to reveal the Weapon of Power."],"TombOfDesigners"),
        Hint(12,"Den Würfel vorbereiten","Preparing the cube",
            ["Hier fehlen Teile, die nicht auf diesem Boden liegen.","Der scheinbare Umweg unter das Gefängnis ist notwendig.","Hol die vier Teile unten. Setze Ore Nord, Bladed Gear Ost, Infusor Süd und Steel Gear West ein; weiche dann zum Teleporter aus."],
            ["Some of the parts are not on this floor.","The detour under the prison is essential.","Collect the four parts below. Fit Ore north, Bladed Gear east, Infusor south and Steel Gear west, then evade the cube via the portal."],"PrisonApproach"),
        Hint(12,"Der Würfel ist unverwundbar","The cube is invulnerable",
            ["Normale Waffen allein helfen hier nicht.","Die Waffe aus der Grabkammer kann den Würfel kurz stoppen.","Stoppe ihn mit der Weapon of Power und zieh alle vier Teile wieder heraus. Sobald er orange leuchtet, kannst du ihm Schaden zufügen."],
            ["Ordinary weapons alone will not help.","The weapon from the tomb can stop the cube briefly.","Stun it with the Weapon of Power and pull all four parts back out. Once it glows orange you can damage it."]),
        Hint(13,"Die vier Maschinenteile","The four machine parts",
            ["Die Wege unter dem Gefängnis führen nicht nur zu Vorräten.","Für die Hauptsache brauchst du keine Goldschlösser zu öffnen.","Sammle Ore, Bladed Gear, Infusor und Steel Gear und nutze den Rückteleporter zum Gefängnis."],
            ["The paths beneath the prison lead to more than supplies.","You do not need to open the gold locks for the main route.","Collect the Ore, Bladed Gear, Infusor and Steel Gear and use the portal back to the prison."])
    ];

    private static ArkaniaHintsWindow.Topic Hint(int level,string de,string en,string[] german,string[] english,string? anchor=null) =>
        new([level],de,en,german,english,anchor,anchor==null?null:level);

    internal static bool Matches(int level,string? title) =>
        level>=1 && level<=Chapters.Length && string.Equals(title,Chapters[level-1].Name,StringComparison.OrdinalIgnoreCase);
}

internal sealed class GrimrockOneGuideWindow : CompanionHelpWindow
{
    private readonly ComboBox chapters = new();
    private readonly TextBlock steps = new() {TextWrapping=TextWrapping.Wrap, LineHeight=23};
    private readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
    private readonly bool english, secondGame;

    internal GrimrockOneGuideWindow(bool english,int level,bool secondGame=false)
    {
        this.english=english;this.secondGame=secondGame;
        Title=(secondGame?"Legend of Grimrock II":"Legend of Grimrock")+(english?": Walkthrough":": Lösungsweg");
        Width=640; Height=500; MinWidth=350; MinHeight=300;
        ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var body=new DockPanel{Margin=new Thickness(16)};
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top);
        body.Children.Add(top);
        top.Children.Add(new TextBlock{Text=english?"Main-route spoilers. Optional treasures and secrets are not exhaustive.":"Spoiler zum Hauptweg. Optionale Schätze und Geheimnisse sind nicht vollständig aufgelistet.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        chapters.ItemsSource=secondGame?GrimrockTwoGuide.Chapters.Select(c=>english?c.En:c.De).ToArray():GrimrockOneGuide.Chapters.Select((c,i)=>$"{i+1:00} · {c.Name}").ToArray();
        System.Windows.Automation.AutomationProperties.SetName(chapters,english?"Floor":"Ebene");
        top.Children.Add(chapters);
        scroll.Content=steps; body.Children.Add(scroll); Content=body;
        chapters.SelectionChanged+=(_,_)=>Render();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        SetLevel(level);
    }

    internal void SetLevel(int level)=>chapters.SelectedIndex=secondGame?Math.Max(0,GrimrockTwoGuide.ChapterIndex(level)):Math.Clamp(level-1,0,GrimrockOneGuide.Chapters.Length-1);
    internal string VisibleSteps=>steps.Text;
    private void Render()
    {
        if(chapters.SelectedIndex<0)return;
        var (german,translated)=secondGame
            ? (GrimrockTwoGuide.Chapters[chapters.SelectedIndex].German,GrimrockTwoGuide.Chapters[chapters.SelectedIndex].English)
            : (GrimrockOneGuide.Chapters[chapters.SelectedIndex].German,GrimrockOneGuide.Chapters[chapters.SelectedIndex].English);
        steps.Text=string.Join("\n\n",(english?translated:german).Select((step,i)=>$"{i+1}. {step}"));
        scroll.ScrollToTop();
    }
}
