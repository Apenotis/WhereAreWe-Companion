#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal static class UnderkeepGuide
{
    internal const string Profile = "underkeep-guide";
    internal record Chapter(string De, string En, string[] German, string[] English, string[] Areas);
    internal static readonly Chapter[] Chapters =
    [
        new("Ankunft und Dorf","Arrival and village",
            ["Folge dem Fangwurzelwald bis zum Dorf. Sprich dort mit Aldren und den Leuten, die mit der vermissten Zwergenexpedition zu tun hatten: Barlo, Ronan, Khelebar und der Wirt.",
             "Die Zwerge zogen nach Westen. Der direkte Waldweg kann versperrt sein; suche dann einen anderen Zugang zu den Duskhollow Woods. Im Dorf führen Westausgang ins Umland, Südausgang zum Friedhof und Nordausgang in den Caerlin-Wald."],
            ["Follow Fangroot Forest to the village. Speak to Aldren and those who met the missing dwarven expedition: Barlo, Ronan, Khelebar and the innkeeper.",
             "The dwarves went west. If the direct woodland road is barred, look for another way into Duskhollow Woods. The village's west exit leads to the surroundings, its south exit to the cemetery and its north exit to Caerlin Woods."],
             ["Starting_forest","Mines_under_forest","Abandoned_Mines_Cave","Rat_nest","Under_Abandoned_Cave","Village_of_Underkeep","Underkeep_Surroundings"]),
        new("Vier Fragmente für das Turmsiegel","Four fragments for the tower seal",
            ["Erstes Fragment: Nimm am Friedhof den Weg durch das Mausoleum. Die Truhe im tieferen Mausoleum (Mausoleum_3_2) enthält das Fragment. Nicht alle Entscheidungen um die Quelle erfordern denselben Kampf.",
             "Zweites Fragment: Erkunde den Sumpf und den ersten Sumpfdungeon. Dort liegt das Fragment auf einem Sockel. Die Entscheidungen um das Sumpfwesen verändern den Verlauf.",
             "Drittes Fragment: Gehe zum Zwergenlager in den westlichen Wäldern und sprich mit Durok und Korr. Das Fragment liegt tief im Drachenhort. Höre Duroks Warnung an, bevor du über das Schicksal des Drachen entscheidest.",
             "Viertes Fragment: Sprich bei der zweiten Begegnung mit Torren über sein Fragment. Es gibt je nach Gespräch und Gruppe verschiedene Wege; regulär verlangt er 300 Gold, bei erfolgreichem Handeln 250. Setze alle vier Fragmente am Turmtor ein."],
            ["First fragment: Take the cemetery route into the Mausoleum. A chest deep in the Mausoleum (Mausoleum_3_2) holds the fragment. Choices around the Source do not all require the same fight.",
             "Second fragment: Explore the swamp and the first swamp dungeon. The fragment is on a pedestal there. Choices about the marsh creature change how this area plays out.",
             "Third fragment: Find the dwarven camp in the western woods and speak with Durok and Korr. The fragment lies deep in the dragon's den. Hear Durok out before deciding the dragon's fate.",
             "Fourth fragment: Ask Torren about his fragment during the second meeting. Options depend on the conversation and party; the price is normally 300 gold, or 250 after successful bargaining. Insert all four fragments at the tower gate."],
             ["Underkeep_Cemetery","Mausoleum","Mausoleum_2","Mausoleum_3","Mausoleum_3_2","Caerlin_Woods","Swamp","Swamp_Dungeon1","Swamp_Dungeon2","Swamp_Lost_City","West_woods","Caerlin_West_Dungeon","Dragon_den","Forgotten_Vein"]),
        new("Der Turm und der Erzmagier","The tower and the Archmage",
            ["Steige nach Öffnen des Siegels durch die Turmebenen auf. Wenn ein Korridor oder eine Treppe scheinbar ins falsche Gebiet führt, prüfe den Ebenennamen: Die verdorbene zweite Ebene und die normale zweite Ebene sind getrennt.",
             "Auf Ebene fünf führt der mittlere Gang nach Norden zum Altar. Die Begegnung hängt von früheren Entscheidungen ab. Folge dem Auftrag des Erzmagiers, wenn er ihn anbietet; der Kampfzweig beginnt, wenn die Begegnung in Feindschaft endet.",
             "Im Kampf fangen die Schildsymbole direkte Treffer ab. Nutze verfügbare Aktionen mehrerer Figuren und achte darauf, wann echter Schaden im Log auftaucht. Das Spiel erklärt Heilung, Wirkungen und Abklingzeiten direkt an den Fertigkeiten.",
             "Der Erzmagier kann den Abstieg im Gespräch öffnen. Wenn ihr ihn besiegt, achtet auf die Seelenschmiede-Axt: Ohne sie zerstört der sterbende Erzmagier den Turm, mit ihr öffnet er den Weg nach unten. Durok überreicht die Axt nach der Entdeckung der Seelenschmiede. Ist der Abstieg offen, nehmt auf Ebene eins den Ostgang hinter der Steintür."],
            ["Once the seal opens, climb through the tower. If a hallway or stair seems to take you somewhere unexpected, check the floor name: corrupted level two and regular level two are separate maps.",
             "On level five, follow the central hallway north to the altar. The encounter depends on earlier choices. Accept the Archmage's task if he offers it; the combat branch begins if the confrontation turns hostile.",
             "In combat, the shield icons absorb direct hits. Use available actions across the party and watch the log for actual damage. The native skill tooltips explain healing, effects and cooldowns.",
             "The Archmage can open the descent in conversation. If you defeat him, the Soulforge Axe matters: without it, the dying Archmage destroys the tower; with it, he opens the descent. Durok awards the axe after you discover the Soulforge. Once the descent opens, take the east corridor behind the stone door on level one."],
             ["Tower_Level1","Tower_Level2","Tower_Level2_Corrupted","Tower_Level3","Tower_Level4","Tower_Level5"]),
        new("Unter dem Turm","Beneath the tower",
            ["Folge dem Abstieg bis zur Halle mit dem roten Portal. Der Mann davor ist Torren Malik. Im Gespräch erklärt er, wie die vier alten Wächter mit dem Siegel verbunden waren; die Antworten ändern sich mit euren früheren Entscheidungen.",
             "Stelle Torren am Portal. Du kannst im Gespräch direkt zum Kampf übergehen. Halte die Gruppe zusammen und beseitige die Dämonen, die dir den Weg zu Torren versperren. Wenn du Torren im Kampf regulär besiegst, beginnt die Schlusssequenz von selbst. Auf dem geprüften Weg bleibt das Portal lange genug offen, damit die Gruppe hindurchgehen kann."],
            ["Follow the descent into the hall with the red portal. The figure in front of it is Torren Malik. He explains how the four ancient guardians were tied to the seal, with details reflecting your earlier choices.",
             "Confront Torren at the portal. You can proceed straight to combat during the dialogue. Keep the party together and clear the demons blocking the way to him. Defeating Torren in combat starts the ending automatically. On the verified route, the gate stays open long enough for the party to step through."],
             ["Undertower"])
    ];

    private static readonly string[] KnownAreas = Chapters.SelectMany(chapter => chapter.Areas).Distinct(StringComparer.Ordinal).ToArray();
    internal static int? AreaId(string? area)
    {
        int index = Array.IndexOf(KnownAreas, area);
        return index >= 0 ? index + 1 : null;
    }
    private static int[] Ids(params string[] areas) => areas.Select(area => AreaId(area)!.Value).ToArray();
    internal static readonly ArkaniaHintsWindow.Topic[] Hints =
    [
        new(Ids("Village_of_Underkeep"),"Die Spur der Zwerge","The dwarves' trail",
            ["Die Dorfleute haben unterschiedliche Teile derselben Geschichte.","Frage Aldren und jemanden, der den Priester der Zwerge kannte.","Sprich mit Aldren, Barlo und Khelebar: Duroks Gruppe zog westwärts. Das Turmsiegel ist ein anderer Schritt."],
            ["The villagers each know a different piece of the story.","Ask Aldren and someone who knew the dwarven priest.","Speak to Aldren, Barlo and Khelebar: Durok's party went west. The tower seal is a separate step."]),
        new(Ids("Mausoleum_3_2"),"Das erste Fragment","The first fragment",
            ["Nicht jeder Fund liegt bei der auffälligsten Gestalt.","Suche im tiefen Mausoleum nach einem Behälter.","Öffne die Truhe im tiefen Mausoleum. Darin liegt das erste Fragment."],
            ["Not every important item is next to the most conspicuous figure.","Look for a container deep in the Mausoleum.","Open the chest in the deep Mausoleum. It holds the first fragment."],
            "MausoleumChest",AreaId("Mausoleum_3_2")),
        new(Ids("Swamp_Dungeon1"),"Das zweite Fragment","The second fragment",
            ["Schau nach einem Ort, an dem etwas ausgestellt sein könnte.","Suche im ersten Sumpfdungeon nach einem Sockel.","Nimm das Fragment vom Sockel im ersten Sumpfdungeon."],
            ["Look for a place where something might be displayed.","Look for a pedestal in the first swamp dungeon.","Take the fragment from the pedestal in the first swamp dungeon."]),
        new(Ids("Dragon_den"),"Das dritte Fragment","The third fragment",
            ["Sprich mit Durok, bevor du eine endgültige Entscheidung triffst.","Der gesuchte Gegenstand liegt im Hort, nicht im Zwergenlager.","Suche tief im Drachenhort nach dem dritten Fragment und nimm es mit."],
            ["Talk to Durok before making a final decision.","The item is in the den, not in the dwarven camp.","Find the third fragment deep in the dragon's den and take it with you."]),
        new(Ids("Underkeep_Surroundings"),"Das Turmsiegel","The tower seal",
            ["Das Siegel ist unvollständig, nicht kaputt.","Die vier Aussparungen passen zu vier verschiedenen Fragmenten.","Bringe die Fragmente aus Mausoleum, Sumpfdungeon und Drachenhort sowie Torrens Fragment zum Turmtor und setze sie ein."],
            ["The seal is incomplete rather than broken.","The four recesses match four separate fragments.","Bring the fragments from the Mausoleum, swamp dungeon and dragon's den, plus Torren's fragment, to the tower gate and insert them."]),
        new(Ids("Tower_Level1"),"Der Abstieg unter den Turm","The descent beneath the tower",
            ["Nicht jede Tür auf der ersten Ebene öffnet sich beim ersten Besuch.","Nach der Begegnung oben kann sich hinter einer Steintür ein neuer Weg öffnen.","Wenn der Abstieg freigegeben wurde: Geh durch den Ostgang auf Ebene eins und nimm die Treppe nach unten."],
            ["Not every door on the first floor opens on the first visit.","After the encounter upstairs, a route behind a stone door can become available.","If the descent has opened, take the east corridor on the first floor and go down the stairs."],
            "UndertowerStair",AreaId("Tower_Level1")),
        new(Ids("Tower_Level5"),"Der Schutz des Erzmagiers","The Archmage's protection",
            ["Ein Treffer ist noch kein Zeichen, dass der Magier schon verwundbar ist.","Achte auf die Schildsymbole unter seinem Namen und auf die Meldungen im Protokoll.","Setze mehrere Aktionen der Gruppe ein, bis die Schilde verschwinden. Danach können direkte Treffer Schaden verursachen."],
            ["Landing a hit does not mean the Archmage is vulnerable yet.","Watch the shield icons below his name and read the combat log.","Use several party actions until the shields are gone. Direct hits can deal damage afterwards."]),
        new(Ids("Undertower"),"Die Halle am Ende des Abstiegs","The hall at the end of the descent",
            ["Der Mann vor dem Tor ist kein Fremder.","Seine Hinweise verbinden das Tor mit den Wächtern der Siegel.","Sprich Torren Malik vor dem roten Portal an und halte die Gruppe für den Kampf bereit."],
            ["The man by the gate is not a stranger.","His clues connect the portal to the guardians of the seals.","Speak to Torren Malik by the red portal and prepare your party for the fight."])
    ];
}

internal sealed class UnderkeepGuideWindow : CompanionHelpWindow
{
    internal UnderkeepGuideWindow(bool english, string? area)
    {
        Title=english?"Underkeep: Walkthrough":"Underkeep: Lösungsweg";
        Width=640; Height=500; MinWidth=350; MinHeight=300;
        ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var body=new DockPanel{Margin=new Thickness(16)};
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top);
        body.Children.Add(top);
        top.Children.Add(new TextBlock{Text=english?"Main-route spoilers. Optional quests are not exhaustive.":"Spoiler zum Hauptweg. Nebenquests sind nicht vollständig aufgelistet.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        var choices=new ComboBox{ItemsSource=UnderkeepGuide.Chapters.Select(c=>english?c.En:c.De).ToArray()};
        System.Windows.Automation.AutomationProperties.SetName(choices,english?"Chapter":"Kapitel");
        top.Children.Add(choices);
        var steps=new TextBlock{TextWrapping=TextWrapping.Wrap,LineHeight=23};
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=steps};
        body.Children.Add(scroll);Content=body;
        choices.SelectionChanged+=(_,_)=>{
            if(choices.SelectedIndex<0)return;
            var chapter=UnderkeepGuide.Chapters[choices.SelectedIndex];
            steps.Text=string.Join("\n\n",(english?chapter.English:chapter.German).Select((step,i)=>$"{i+1}. {step}"));
            scroll.ScrollToTop();
        };
        choices.SelectedIndex=Math.Max(0,Array.FindIndex(UnderkeepGuide.Chapters,c=>area!=null&&c.Areas.Contains(area)));
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;Close();}};
    }
}
