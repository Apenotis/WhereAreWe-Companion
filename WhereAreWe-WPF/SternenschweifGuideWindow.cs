#nullable enable
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class SternenschweifGuideWindow : CompanionHelpWindow
{
    internal sealed record Chapter(string De,string En,int Page,string[] German,string[] English)
    {
        internal string Title(bool english)=>english?En:De;
        internal string[] Steps(bool english)=>english?English:German;
    }

    // Independently written route through the Classic game. Page numbers refer to the
    // PDF (not printed page numbers) of the official Sir-Tech clue book.
    internal static readonly Chapter[] Chapters =
    [
        new("01 · Kvirasim: Reise vorbereiten","01 · Kvirasim: before setting out",17,
            ["Verlasse mit deiner Gruppe den Peraine-Tempel. Das Gespräch draußen stößt die Suche nach Ingramosch und dem Salamanderstein an.",
             "Gib jedem Helden Proviant und einen gefüllten Wasserschlauch. Lege vor der Abreise einen separaten Spielstand an.",
             "Nach Gashok: Süden, Südwesten, Süden, Süden. Halte beim Rasten zuerst nach Wasser Ausschau."],
            ["Leave the Temple of Peraine with the party assembled. The encounter outside sets up the search for Ingramosch and the Salamander Stone.",
             "Give each hero food and a filled waterskin. Save in a separate slot before leaving town.",
             "To Gashok: south, southwest, south, south. Look for water before sleeping at camp."]),
        new("02 · Gashok und der Weg nach Finsterkoppen","02 · Gashok and the road to Finsterkoppen",17,
            ["Nebenauftrag: Untersuche die Mühle. Befrage Gerlanje über Mühle und Artherion; sein Versteck erreichst du vom Nordostausgang über den nach Norden führenden Feldweg.",
             "Wenn du den Anschlag aufklärst, sammle Beweise in Deregorns Haus und kehre zu Artherion zurück.",
             "Für die Hauptgeschichte am Südausgang weiter: S → O → NO → S → S → SW → SW → W → SW → SW → W."],
            ["Optional: investigate the mill and ask Gerlanje about it and Artherion. From the northeast exit, take the dirt track north to his refuge.",
             "If you investigate the attack, look for evidence at Deregorn’s home before returning to Artherion.",
             "For the main quest, take Gashok’s southern exit: S → E → NE → S → S → SW → SW → W → SW → SW → W."]),
        new("03 · Finsterkoppen: Zugang zur Binge","03 · Finsterkoppen: entering the Dwarven Pit",17,
            ["Teile die Gruppe vor dem inneren Tor, falls Elfen, Druiden oder Hexen den Einlass verhindern. Lass sie draußen mit Vorräten zurück.",
             "Sprich im Ingerimm-Tempel Inradon Xermosch dreimal auf die Binge an. Mit dem goldenen Schlüssel gelangst du hinunter.",
             "Der Eingang liegt im inneren Stadtbereich. Der Rückweg braucht einen anderen Schlüssel; behalte gefundene Schlüssel."],
            ["If elves, druids or witches are denied entry, leave them outside the inner gate with supplies.",
             "At Ingerimm’s temple, ask Inradon Xermosch about the pit three times. Take the golden key to the stairs within the inner town.",
             "The main exit uses a different key from the entrance. Keep the keys you find."]),
        new("04 · Binge: Schlüssel und Werkzeuge","04 · Dwarven Pit: keys and tools",18,
            ["Suche im Schacht nach dem Doppelbartschlüssel. Nimm außerdem Fackeln, Zunder, Schaufel, Brecheisen und Kette mit. Beim Ingerimm-Relief werden die Fackeln gebraucht.",
             "Auf Ebene 2 findest du Kurbel und Fett bei D9. Das Rätsel des Gnomes führt zum silbernen Schlüssel für den Rückweg. Englisch lautet das Lösungswort MOOSE.",
             "Auf Ebene 3 liegt bei B12 der große Kupferschlüssel. Fette den Wagen, bevor du ihn benutzt. K7 ist der Hebel für die Grube. Hol auf Ebene 4 bei G16 das Steinmedaillon."],
            ["Search the shaft for the Double Bearded Key. Collect torches, tinder, a shovel, a crowbar and a chain; use the torches at Ingerimm’s relief.",
             "On level 2, the crank and grease are at D9. Answer the gnome with MOOSE to get the silver exit key.",
             "Pick up the large copper key at B12 on level 3. Grease the cart before using it. The pit lever is at K7. Get the stone medallion at G16 on level 4."]),
        new("05 · Binge: Salamanderstein bergen","05 · Dwarven Pit: recovering the Salamander Stone",18,
            ["Auf Ebene 5 hilft das Brecheisen bei der Steinplatte. Lies die Pergamente bei R16 und zieh die Lederausrüstung aus der Truhe bei S10 an.",
             "Beleuchte das Bild mit einer Fackel und verwende beim Golem das Medaillon. Tausche das Artefakt gegen den Stein aus der Truhe bei S1.",
             "Lege die geliehene Lederausrüstung zurück. Verlasse die Binge durch den Haupteingang, gib den goldenen Schlüssel zurück und sammle die ganze Gruppe ein. Folge dem Reiseweg über Neu-Lowangen nach Süden, bis du das Orklager erreichst."],
            ["On level 5, use the crowbar on the slab. Read the papers at R16 and wear the leather gear from S10.",
             "Light the picture with a torch, then use the medallion when you encounter the golem. Trade the artifact for the stone from the chest at S1.",
             "Return the borrowed leather gear. Leave by the main exit, return the golden key and reunite the party. Travel via New Lowangen, then head south toward the orc camp."]),
        new("06 · Lowangen: Stein zurückholen und Stadt verlassen","06 · Lowangen: recover the stone and leave",19,
            ["Vor dem Orklager teilst du die Gruppe, wenn du nichtmagische Ausrüstung sichern willst. Mindestens ein Held bleibt mit den wertvollen Sachen draußen.",
             "Frage Dragan Escht nach Gavron. Bring ihm zuerst den Vinsalter; danach führt seine Spur zur Taverne Orkentod. Falls du Gavron verlierst, frage im Weißen Haus nach Ingramosch und Siebenquell. Hol den Stein bei Siebenquell.",
             "Besorge nachts die Brosche aus der Kunsthandwerksausstellung für Dragan. Frage den Schwarzen Jandor nach dem Geheimausgang. Meister Eolan gibt dir den Schlüssel, wenn du seine Bedingungen annimmst. Lass den Stein für diesen Auftrag zunächst in Lowangen."],
            ["Before the orc camp, split the party if you want to keep mundane equipment. Leave at least one hero outside holding it.",
             "Ask Dragan Escht about Gavron. Bring him the Vinsalter first, then follow his lead to the Orc Death tavern. If you lose Gavron, ask the White House inn about Ingramosch and Sevensprings. Recover the stone from Sevensprings.",
             "Retrieve the exhibition brooch at night for Dragan. Ask Black Jandor about the secret exit. Accept Master Eolan’s terms to receive the key. Leave the stone in Lowangen for this errand."]),
        new("07 · Sumpf des Vergessens","07 · Swamp of Forgetfulness",19,
            ["Verlasse Lowangen über den Geheimausgang. Sammle die draußen wartenden Helden ein und nimm die Fähre. Westlich hinter dem Fluss erreichst du den Sumpf.",
             "Hilf den Echsenmenschen gegen das Sumpfmonster. Kehre zu ihnen zurück und sprich mit der alten Frau. Beim Feuerelementar im Turm funktionieren drei passende Begriffe; Englisch etwa life, help, protection.",
             "Sichere die Kristallkugel und lies das Noctrox-Dokument. Versuche die Kugel der Hexe zu geben. Lies das Sumpfrantzen-Dokument aus der Truhe, fange die Rantze mit dem Netz und pflücke die achtzehnte Heidepflanze. Verwende sie später auf die Rantze, um Agdan zurückzuverwandeln. Verlasse den Sumpf nach Südosten und nimm den Geheimgang durch die Ruinen zurück nach Lowangen. Sammle die Gruppe und den dort verwahrten Stein wieder ein."],
            ["Leave via Lowangen’s secret exit, collect the waiting party members and cross by ferry. Turn west into the swamp after the crossing.",
             "Help the lizard folk against the Engulfer, then report back. Speak to the old woman and try three suitable words with the tower’s fire elemental: life, help, protection.",
             "Take the crystal ball and read the Noctrox document. Try giving the ball to the witch. Read the Rantzy document from the chest, net the creature and pick the eighteenth heather plant. Use it later to turn the Rantzy back into Agdan. Leave the swamp to the southeast and return through the secret passage in the ruins. Collect the party and the stone left in Lowangen."]),
        new("08 · Blutzinnen: Orkfestung","08 · Blood Peaks: orc stronghold",20,
            ["Suche auf Ebene 1 bei I30 die beiden Schlüssel und bei K23 die Kupferscheibe. Die Treppe bei I29 führt hinab.",
             "Auf Ebene 2 bekommst du den Zangenschlüssel im Kampf bei A26 und den Luchsschlüssel in B26. Der Zangenschlüssel öffnet die Truhe mit den drei Fläschchen. Beim Regal in A16 hilft der Speer aus O25.",
             "Geht ihr zu den Spinneneiern, trinken zuerst die drei ausgewählten Helden je ein Fläschchen. Der Weg über E36 führt auf Ebene 3; bei P27 geht es wieder hinaus."],
            ["On level 1, find the two keys at I30 and the copper disk at K23. The stairs at I29 lead down.",
             "On level 2, win the Pliers key at A26 and take the Lynx key from B26. The Pliers key opens the chest with three phials. Use the spear from O25 at the shelving in A16.",
             "Give one phial each to the three party members handling the spider eggs. Descend at E36 and leave the third level at P27."]),
        new("09 · Tiefhusen und der Phex-Tempel","09 · Tiefhusen and the Temple of Phex",20,
            ["Frag Jandor nach Sternenschweif und spendiere ihm ein paar Getränke. Sprich danach mit Hensger, zahle seine Forderung und warte bis zum Morgen. Behalte zusätzlich 80 Dukaten für den Tempel.",
             "Löse das Tafelspruch-Rätsel (NACHT / NIGHT) und richte die drei Füchse auf der Rätseltafel aus. Kämpfe für den blauen Schlüssel bei C22.",
             "Spende 80 Dukaten am Altar, hör den Priestern zu und verlasse Tiefhusen nach Norden. Über Norhus geht es westwärts nach Tjolmar."],
            ["Buy Jandor a few drinks and ask about Star Trail. Then visit Hensger, pay him and wait until morning. Keep another 80 ducats for the temple.",
             "Use NIGHT at the riddle plaque. Line up the three foxes on the puzzle board and fight for the blue key at C22.",
             "Offer 80 ducats at the altar, listen to the priests and leave Tiefhusen by the north exit. Head to Norhus, then turn west for Tjolmar."]),
        new("10 · Tjolmar: das Gewölbe öffnen","10 · Tjolmar: opening the vault",21,
            ["Suche Ingramoschs Haus und lies das Dokument des ersten Zusammentreffens. Im Ostteil der ersten Ebene sind die Zweige bei O21, N18 und P19 wichtig; hol den Flammenschlüssel vom Baum.",
             "Betätige im Westteil die Haken bei O18 und O20. Teile die Gruppe, um das Gitter anzuheben, und vereinige sie wieder.",
             "Befreie Helen mit Hartes schmelze. Such im Brunnen nach dem zweiten Flammenschlüssel und nimm die schwarze Statuette hinter dem Durchgang bei I4 mit."],
            ["Visit Ingramosch’s home and read the first encounter’s document. In the east of level 1, work the branches at O21, N18 and P19, then take the flame key from the tree.",
             "In the west, check the hooks at O18 and O20. Split the party to raise the gate and then bring everyone back together.",
             "Free Helen using Melt the Solid. Get the second flame key at the fountain and take the black statuette beyond I4."]),
        new("11 · Finale: Amulett und Arkandor","11 · Finale: the amulet and Arkandor",21,
            ["Suche auf Ebene 2 bei O28 mehrfach am Regal nach dem Bronzeschlüssel. Sammle in den vier Kämpfen alle Amulettteile und geh zügig durch die Geheimtür bei M5 im Ostteil.",
             "Auf Ebene 3 führt das Kultdokument aus dem Westteil zum Zahlenschloss. Gib eine gültige Kombination ein, etwa 1325, und geh durch die östliche Wand.",
             "Nenne beim Namensrätsel Arkandor. Nimm die Drachenklaue bei A1. Füge Arkandor Schaden zu, bis er den Kampf abbricht; du musst ihn nicht töten. Blitz kann ihn kurz blenden. Greift ein verzauberter Verbündeter die eigene Gruppe an, versuch „Beherrschung brechen“ vom Nachbarfeld. Halte einen starken Zaubertrank bereit, damit deine Zaubernden Astralenergie nachfüllen können. Hol den Salamanderstein zurück und folge dem nördlichen Durchgang zur Treppe."],
            ["On level 2, search the O28 shelves more than once for the bronze key. Win the four amulet pieces and reach the hidden door at M5 in the east before they expire.",
             "On level 3, get the cult document in the west. Try 1325 at the combination lock, then pass through the eastern wall.",
             "Name Arkandor at the last riddle. Pick up the dragon claw at A1. Deal damage until Arkandor calls off the fight; you don't need to kill him. Lightning Find Thee can briefly blind him. If a charmed ally attacks the party, try the domination-breaking spell from an adjacent square. Bring a strong magic potion so your spellcasters can restore astral energy. Recover the Salamander Stone and take the northern passage to the stairs."])
    ];

    internal static int ChapterFor(int area)=>area switch
    {
        2=>1, 3 or 1009=>2, >=1010 and <=1013=>3, >=1014 and <=1016=>4, 4=>5,
        1004=>6, >=1006 and <=1008=>7, 5 or 1005=>8, 6 or 1001=>9, 1002 or 1003=>10, _=>0
    };

    private readonly bool blade;
    private Chapter[] Catalog=>blade?SchicksalsklingeGuide.Chapters:Chapters;
    private bool english;
    private readonly ComboBox chapters=new();
    private readonly StackPanel text=new();
    private readonly TextBlock heading=new(){FontSize=22,FontWeight=FontWeights.SemiBold};
    private readonly TextBlock spoiler=new(){Foreground=Brushes.Khaki, Margin=new Thickness(0,6,0,9),TextWrapping=TextWrapping.Wrap};
    private readonly Button source=new(){HorizontalAlignment=HorizontalAlignment.Left, Padding=new Thickness(8,3,8,3)};
    private readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    internal int SelectedChapter=>chapters.SelectedIndex;
    internal string[] DisplayedSteps=>text.Children.OfType<TextBlock>().Select(t=>t.Text).ToArray();
    private string T(string de,string en)=>english?en:de;

    internal SternenschweifGuideWindow(bool english,int area,bool blade=false)
    {
        this.blade=blade;
        Width=Math.Min(760,SystemParameters.WorkArea.Width);
        Height=Math.Min(675,SystemParameters.WorkArea.Height*.88);
        MinWidth=330;MinHeight=300;
        FontFamily=new FontFamily("Segoe UI");FontSize=15;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var root=new DockPanel{Margin=new Thickness(16)};
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top); root.Children.Add(top);
        top.Children.Add(heading);top.Children.Add(spoiler);
        var toolbar=new WrapPanel{Margin=new Thickness(0,0,0,10)};
        chapters.MinWidth=260;chapters.Margin=new Thickness(0,0,7,5);toolbar.Children.Add(chapters);
        source.Margin=new Thickness(0,0,0,5);toolbar.Children.Add(source);
        top.Children.Add(toolbar);
        scroll.Content=text;root.Children.Add(scroll);Content=root;
        chapters.SelectionChanged+=(_,_)=>Render();
        source.Click+=(_,_)=>{
            if(chapters.SelectedIndex>=0) OpenClueBook(Catalog[chapters.SelectedIndex].Page);
        };
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        SetLanguage(english,blade?SchicksalsklingeGuide.ChapterFor(area):ChapterFor(area));
    }

    internal void SetLanguage(bool value,int? chapter=null)
    {
        var index=chapter??Math.Max(0,SelectedChapter);
        english=value;
        Title=heading.Text=blade?T("Schicksalsklinge: Komplettl\u00f6sung","Blade of Destiny: Walkthrough"):T("Sternenschweif: Komplettlösung","Star Trail: Walkthrough");
        spoiler.Text=T("Spoiler zur Hauptgeschichte. Kapitel wechseln, ohne das Spiel zu verändern.",
                       "Main-story spoilers. Browse chapters without changing the game.");
        source.Content=blade?(english && File.Exists(BladePasswordDocument.ClueBook)?"Original clue book (English)":T("Original-L\u00f6sungsbuch (DE)","Original clue book (German)")):T("Original-Lösungsbuch (EN)","Original clue book (EN)");
        System.Windows.Automation.AutomationProperties.SetName(chapters,T("Kapitel","Chapter"));
        chapters.ItemsSource=Catalog.Select(c=>c.Title(english)).ToArray();
        chapters.SelectedIndex=index;
        Render();
    }

    private void Render()
    {
        text.Children.Clear();
        if(chapters.SelectedIndex<0)return;
        foreach(var step in Catalog[chapters.SelectedIndex].Steps(english))
            text.Children.Add(new TextBlock{Text=step,TextWrapping=TextWrapping.Wrap,LineHeight=22,
                Margin=new Thickness(0,6,8,10),Foreground=Brushes.WhiteSmoke});
        scroll.ScrollToTop();
    }

    private void OpenClueBook(int page)
    {
        string url=blade?"https://www.mogelpower.de/walkthroughs/DSA1_Die_Schicksalsklinge_Loesungsbuch.pdf":"https://steamcdn-a.akamaihd.net/steam/apps/270750/manuals/2Cluebook.pdf?t=1447359814";
        string target=blade && english && File.Exists(BladePasswordDocument.ClueBook)
            ? BladePasswordDocument.ClueBook : url+"#page="+page;
        try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true})?.Dispose();}
        catch(System.ComponentModel.Win32Exception){MessageBox.Show(this,T("Das Lösungsbuch konnte nicht geöffnet werden.","Could not open the clue book."),Title);}
    }
}
