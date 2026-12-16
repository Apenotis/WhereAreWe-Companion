#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed class ArkaniaHintsWindow : CompanionHelpWindow
{
    internal sealed record Topic(int[] Areas, string De, string En, string[] German, string[] English, string? Landmark = null, int? LandmarkArea = null, string? InscriptionDe = null, string? InscriptionEn = null, bool HasRouteMap = false);
    internal static readonly Dictionary<string, Topic[]> Catalog = new()
    {
        [GrimrockOneGuide.Profile] = GrimrockOneGuide.Hints,
        [GrimrockTwoGuide.Profile] = GrimrockTwoGuide.Hints,
        [UnderkeepGuide.Profile] = UnderkeepGuide.Hints,
        [SchicksalsklingeDosLive.Profile] = [
            new([1], "Auftrag in Thorwal", "The assignment in Thorwal",
                ["Hör dich in der Stadt nach Neuigkeiten um.", "Die Stadtwache ist nicht dein Auftraggeber. Achte auf den Herold und seine Einladung.", "Triff den Hetmann, nimm seinen Auftrag an und frage nach Bezahlung. Sein Schreiben gilt im Zeughaus."],
                ["Listen for news around town.", "The city guard is not your employer. Listen for the herald and his summons.", "Meet the hetman, take his commission and ask about payment. His written order works at the armoury."]),
            new([1,1224,1225,1226], "Alte Zwingfeste", "Old Fortress",
                ["Hier lohnt sich der Rückweg in die Stadt, bevor dir die Vorräte ausgehen.", "Suche für den Auftrag zuerst einen Ansprechpartner, statt blind in die Keller zu gehen.", "Verlange Meister Dramosch in der Zwingfeste und nimm seine Aufgabe an. Geh danach erneut hinein; bring Licht und Ersatzdietriche mit."],
                ["This is a good place to resupply in town before you run out.", "Look for someone who can give you a job rather than rushing downstairs.", "Ask for Master Dramosch in the fortress and accept his assignment. Enter again with light and spare lockpicks."], "Zw", 1),
            new([1048], "Verschlossene Truhen in der Spinnenhöhle", "Locked chests in the Cave of the Spiders",
                ["Nicht jede Truhe in der Höhle lässt sich einfach öffnen.", "Nimm einen Dietrich mit und prüfe, wer ganz vorne in deiner Gruppe steht.",
                 "In der südlichen Nische neben dem offenen Durchgang steht eine verschlossene Truhe. Stell einen Helden mit Dietrich nach vorne, wende dich der Truhe zu und benutze das Truhensymbol im Spiel."],
                ["Not every chest in the cave opens freely.", "Bring a lockpick and check who is leading your party.",
                 "There is a locked chest in the southern alcove next to the open passage. Put a character with a lockpick in front, face the chest and select the chest action in the game."], "SpiderChest", 1048),
            new([3,13,20,25,28,31,37,38,43,46,47], "Ein Informantenhaus finden", "Finding an informant's house",
                ["Hör dich in der Stadt nach Leuten um, die von der alten Karte gehört haben.", "Wenn du den Namen kennst, frag in der Taverne nach der Adresse.", "Sobald du die Adresse im Spiel erfahren hast, kannst du das Haus hier auf der Karte zeigen. Der Companion markiert nur ein eindeutig zugeordnetes Haus in einem bereits erkundeten Bereich."],
                ["Ask around town about people who have heard of the old map.", "Once you know the name, ask for the address at the tavern.", "Once the game tells you the address, you can show the house here. The Companion only marks a uniquely identified house in an explored area."], "BladeInformer"),
            new([1128], "Die schwere Tür in der Orkhöhle", "The heavy door in the orc cave",
                ["Versuch es nicht weiter mit Gewalt. Schau dich im Gang nach einem anderen Weg um.",
                 "Ein Hebel öffnet die Tür, aber er muss festgehalten werden.",
                 "Teile die Gruppe: Lass einen Helden den Hebel gedrückt halten und geh mit dem Rest durch die Tür. Such in der Höhle nach der Truhe mit dem Orkdokument."],
                ["Do not keep trying to force it. Check the corridor for another way past.",
                 "A lever opens the door, but it has to be held down.",
                 "Split the party. Leave one hero holding the lever and go through with the rest. Search the cave for the chest containing the orc document."]),
            new([15,18,21], "Grimring und das Orklager", "Grimring and the orc camp",
                ["Die gesuchte Waffe und der Ort für das Finale liegen nicht am selben Weg.", "Suche zuerst auf der Strecke Vilnheim–Phexcaer nach einem markanten Baum. Bereite danach einen einzelnen Kämpfer vor.", "Die Dracheneiche weist den Weg zu Hyggelik und Grimring. Lass das Orkdokument lesen und gib Grimring deinem vorgesehenen Kämpfer. Reise dann von Phexcaer zum Einsiedlersee."],
                ["The sword and the final encounter are not on the same road.", "Look for a striking tree between Vilnheim and Phexcaer. Afterwards, prepare a single champion.", "The dragon oak leads to Hyggelik and Grimring. Read the orc document and give Grimring to the intended champion. Then travel from Phexcaer towards Hermit's Lake."])
        ],
        [SternenschweifDosLive.Profile] = [
            new([1], "Aufbruch aus Kvirasim", "Leaving Kvirasim",
                ["Bevor du losziehst, sichere die Versorgung aller Helden.", "Der erste wichtige Hinweis wartet vor einem Tempel. Nimm danach den Südausgang Richtung Gashok.", "Verlasse den Peraine-Tempel mit der fertigen Gruppe. Nach dem Gespräch gehst du nach Süden, Südwesten, Süden, Süden."],
                ["Equip everyone for the journey before leaving.", "The first lead waits outside a temple. Then take the southern route towards Gashok.", "Leave the Temple of Peraine with the party assembled. After the encounter, take south, southwest, south, south."], "Te", 1),
            new([1016], "Rückweg aus Ingerimms Schmiede", "Leaving Ingerimm's forge",
                ["Die Treppe aus der Schmiede liegt nicht bei den Truhen.", "Suche einen Abzweig am langen Gang im Norden.",
                 "Geh im oberen Quergang bis zur Treppenöffnung und wende dich nach Süden. Die Stufen führen zurück in den vorherigen Abschnitt."],
                ["The stairs out of the forge are not near the chests.", "Look for a turn-off along the long corridor in the north.",
                 "Follow the upper corridor to the opening, then face south. The stairs lead back to the previous section."], "BingeForgeStair", 1016),
            new([3,1009,1010,1011,1012,1013,1014,1015,1016], "Die Finsterkoppbinge", "The Dwarven Pit",
                ["Ein Schlüssel zum Hineingehen garantiert noch keinen Rückweg.", "Sprich den Zwerg im Ingerimm-Tempel wiederholt auf die Binge an. Drinnen gibt es einen eigenen Rückwegschlüssel.", "Frage Inradon Xermosch dreimal nach der Binge. Nimm den goldenen Schlüssel für den Eingang; der silberne Schlüssel kommt vom Gnom auf Ebene 2."],
                ["The key that gets you in may not get you out.", "Ask the dwarf at Ingerimm's temple about the pit more than once. There is a separate exit key inside.", "Ask Inradon Xermosch about the pit three times. Use the golden key to enter; the gnome on level 2 has the silver exit key."]),
            new([4,1004], "Den Salamanderstein zurückholen", "Recovering the Salamander Stone",
                ["Nicht jede Spur zum Stein führt direkt zum Dieb.", "Dragan Escht kennt einen Ansatz. Das Weiße Haus hilft, wenn du Gavron aus den Augen verlierst.", "Bring Dragan den Vinsalter. Suche Gavron in der Taverne Orkentod oder frage im Weißen Haus nach Siebenquell. Hol den Stein bei Siebenquell."],
                ["Not every trail to the stone leads directly to the thief.", "Start with Dragan Escht. If Gavron slips away, ask around at the White House.", "Bring Dragan the Vinsalter. Find Gavron at the Orc Death tavern or ask at the White House about Sevensprings. Recover the stone from Sevensprings."]),
            new([6,1001], "Das Gewölbe von Tjolmar", "Tjolmar's vault",
                ["Ingramoschs Haus ist der Ausgangspunkt für die Suche.", "Lies das Dokument vom ersten Zusammentreffen. Im Ostteil fallen die Zweige auf, im Westteil die Haken.", "Betätige die Zweige bei O21, N18 und P19, nimm den Flammenschlüssel vom Baum. Prüfe im Westteil die Haken bei O18 und O20 und teile die Gruppe, um das Gitter anzuheben."],
                ["Start your search at Ingramosch's house.", "Read the document from your first encounter. Look for branches in the east and hooks in the west.", "Work the branches at O21, N18 and P19, then take the flame key from the tree. Check the hooks at O18 and O20 and split the party to raise the gate."]),
            new([1002], "Das Amulett im Gewölbe", "The amulet in the vault",
                ["Die Teile bleiben nicht unbegrenzt bei dir. Plane den Weg, bevor du sammelst.", "Suche mehrfach an einem Regal im Ostteil. Vier getrennte Kämpfe liefern die Amulettteile.", "Das Regal bei O28 gibt den Bronzeschlüssel frei. Mit allen vier Teilen gehst du zügig durch die Geheimtür bei M5 im Ostteil."],
                ["The pieces will not last forever. Plan your route before collecting them.", "Search one set of shelves repeatedly in the east. Four separate fights supply the pieces.", "Find the bronze key at O28. With all four pieces, head straight through the hidden door at M5 in the east."]),
            new([1003], "Arkandor und der Ausgang", "Arkandor and the exit",
                ["Schau dir die Säulen an, bevor du die erste beantwortest. Nicht jeder Kampf ist ein Kampf bis zum Tod.", "Das Kultdokument hilft beim Zahlenschloss. Die Buchstaben der Säulen ergeben den Namen. Hinter der Geheimtür liegt etwas für weitere Türen.", "Probiere 1325 am Zahlenschloss und geh ostwärts durch die Wand. Nenne Arkandor, nimm die Drachenklaue und halte im Kampf durch, bis der Drache abbricht. Hol den Stein zurück und nimm den Weg nach Norden zur Treppe."],
                ["Look at the columns before you answer the first one. Not every fight is to the death.", "Use the cult document at the combination lock. The columns spell a name. Behind the secret door is something that opens other doors.", "Try 1325 at the combination lock and pass through the eastern wall. Answer Arkandor, take the dragon claw, and fight until the dragon stops. Recover the stone and take the northern passage to the stairs."], "StarFinalPillarApproach", 1003),
            new([2], "Was in Gashok geschah", "What happened in Gashok",
                ["Die Mühle ist wichtiger, als sie auf der Durchreise aussieht.", "Frag Gerlanje nach der Mühle und nach Artherion. Das Versteck liegt abseits des Hauptwegs.", "Nimm vom Nordostausgang den Feldweg nach Norden. Sammle Beweise in Deregorns Haus und bringe sie zu Artherion."],
                ["The mill matters more than it seems as you pass through town.", "Ask Gerlanje about the mill and Artherion. The hideout is off the main road.", "Take the dirt track north from the northeast exit. Gather evidence at Deregorn's house and return to Artherion."]),
            new([1006,1007,1008], "Die Orkfestung", "The orc stronghold",
                ["In der Festung gehört zu manchen Hindernissen ein Werkzeug aus einem anderen Raum.", "Halte nach zwei Schlüsseln und einer Kupferscheibe Ausschau. Für die Eier brauchst du eine Vorbereitung.", "Auf der zweiten Ebene öffnet der Zangenschlüssel die Truhe mit drei Fläschchen. Gib jedem der drei Helden, die zu den Spinneneiern gehen, vorher eines."],
                ["Some obstacles in the stronghold need an item from another room.", "Look for two keys and a copper disk. The eggs take some preparation.", "On level two, use the Pliers key on the chest with three phials. Give one to each of the three heroes handling the spider eggs."]),
            new([5,1005], "Der Phex-Tempel", "The Temple of Phex",
                ["Für diesen Besuch reicht ein gutes Gedächtnis nicht. Nimm Geld mit.", "Über Jandor und Hensger kommst du weiter. Halte später 80 Dukaten für den Tempel bereit.", "Löse den Tafelspruch mit NACHT, stelle die drei Füchse auf der Rätseltafel ein und spende insgesamt 80 Dukaten am Altar."],
                ["Memory alone won't get you through this visit. Bring money.", "Jandor and Hensger can help you reach the next step. Keep 80 ducats for the temple.", "Answer the plaque with NIGHT, line up the three foxes on the puzzle board and offer 80 ducats at the altar."])
        ],
        [RivaDosLive.Profile] = [
            new([0,13], "Auftrag am Boronsacker", "The Boron's Field assignment",
                ["Frag zuerst nach dem Friedhof, bevor du dort etwas öffnest.", "Die Geweihte im Süden der Stadt weiß mehr. Besorge danach Werkzeug und Licht.", "Sprich im Firun-Tempel mit der Geweihten über den Friedhof. Nimm Schaufel und Licht mit. Untersuche das mittlere der drei Gräber gegenüber dem Friedhofseingang und grabe bis zu den Planken."],
                ["Ask about the cemetery before trying to open anything there.", "The priestess in the south of town knows more. Bring tools and light.", "Ask the priestess at the Temple of Firun about the cemetery. Take a shovel and light. Check the middle of the three graves opposite the cemetery entrance and dig down to the boards."], "Firun", 0),
            new([14], "Der wirkliche Totengräber", "The real gravedigger",
                ["Die Suche endet nicht mit dem nächsten Kampf.", "Untersuche nach dem Golem die Kammer genauer. Der entscheidende Hinweis ist kein Schlüssel.", "Untersuche die Leichen in der Kammer des Golems. Kehre über die Leiter am Eingang zum Boronsacker zurück und stelle den falschen Totengräber in seinem Haus."],
                ["The search does not end with the next fight.", "Look around the chamber after fighting the golem. The key clue is not a key.", "Examine the bodies in the golem's chamber. Use the ladder by the entrance to return to Boron's Field, then confront the impostor at the gravedigger's house."], "CryptExit", 14),
            new([14], "Die verriegelte Seitengruft", "The locked side crypt",
                ["Der Schlüssel allein öffnet diese Gruft nicht.", "In der persönlichen Truhe des Druiden liegen zwei nützliche Gegenstände. Achte vor der Gruft auf die Wand.", "Nimm Zange und schwarzen Gruftschlüssel aus der Truhe. Entferne das Wandamulett mit der Zange und benutze dann den Schlüssel. Die Schutzamulette liegen am Sarg; er muss nicht geöffnet werden."],
                ["The key alone does not open this crypt.", "The druid's personal chest has two useful items. Check the wall outside the crypt.", "Take the pliers and black crypt key from the chest. Remove the wall amulet with the pliers, then use the key. Take the protective amulets by the coffin; it need not be opened."]),
            new([5,15,16,17], "Die überfallene Zwergenmine", "The raided dwarven mine",
                ["Hör zuerst an, wer Hilfe braucht. Die Spur führt aus der Stadt.", "Ein verwundeter Zwerg weist zur Mine. Wenn du drinnen den Zwergenfürsten findest, such weiter nach einem Abstieg.", "Verlasse Riva ins Umland, betrete die Binge und suche jenseits der Begegnung mit dem Zwergenfürsten nach dem Gang in die tieferen Ebenen."],
                ["Find out who needs help before leaving town.", "A wounded dwarf points you towards the mine. Inside, keep looking for a way down after you find the dwarven lord.", "Cross Riva's outskirts to the mine. After finding the dwarven lord, look for the passage to the lower levels."]),
            new([1], "Mandara und die Gilde", "Mandara and the guild",
                ["Hier geht es nicht nur um einen geheimen Ausgang. Achte darauf, wem du unten begegnest.", "Untersuche nach dem Vorfall bei Ariana die Kanäle erneut. Im Boronsacker gibt es etwas, das gegen Mandaras Einfluss hilft.", "Nimm die Praiosamulette aus der Gruft mit, finde Mandara in der Kanalisation und lass sie mitkommen. Sie kann den verborgenen Zugang der Gilde öffnen."],
                ["Look for people down here, not just for a hidden exit.", "After the incident at Ariana's house, look in the sewers again. Something from Boron's Field can protect you from Mandara.", "Take the Praios amulets from the crypt and let Mandara join you in the sewers. She can open the guild's hidden entrance."]),
            new([4,18,19,20,21,22], "Aufstieg im Magierturm", "Climbing the wizard's tower",
                ["Der direkte Weg durch den Sumpf ist nicht automatisch der Eingang zum Turm.", "Achte im Garten zuerst auf den Schuppen. Im Turm geht es nicht nur über Treppen weiter.", "Der Schuppen führt in den Garten. Befreie dort die gefangenen Tiere; suche innen nach Schlüsseln und benutze den Aufzug. Das Mosaik in der oberen Etage ist der letzte Schritt zu Pergor."],
                ["The obvious path through the swamp is not necessarily the entrance to the tower.", "Look for the garden shed first. Inside the tower, stairs are not the only way up.", "Enter by the shed and free the trapped animals. Search inside for keys and use the lift. The mosaic on the upper floor is the last obstacle before Pergor."]),
            new([2,3], "Die Feylamia stellen", "Facing the Feylamia",
                ["Bereite dich vor, bevor du die Truhe öffnest. Ein Schlüssel ist hier nicht genug.", "Du brauchst die Mondlaterne. Sorge auch dafür, dass die Gruppe wach bleibt.", "Nimm vor der Truhe mit dem Mondkristall ein Antihypnotikum ein. Setze den Kristall in die Mondlaterne ein, um den Spiegelsaal und den Endkampf zu erreichen."],
                ["Get ready before opening the chest. A key alone will not help.", "You need the Moon Lantern. You also need a way to stay awake.", "Take an antihypnotic before opening the Moon Crystal chest. Fit the crystal into the lantern to reach the hall of mirrors and the fight."]),
            new([10], "Am Teleporter im Bau", "At the lair teleporter",
                ["Sieh nach dem Kampf noch einmal gründlich nach, bevor du weitergehst.", "Ein Fund aus dem ersten Wurmkampf hilft an der nächsten Sperre.", "Nimm nach dem ersten Wurmkampf das Ei mit und benutze es am Teleporter."],
                ["Check the area carefully after the fight before moving on.", "Something from the first worm fight will get you past the next obstacle.", "Take the egg after the first worm fight and use it at the teleporter."]),
            new([11], "In den Gemächern der Königin", "In the queen's chambers",
                ["Sieh dich nach dem Kampf um, bevor du den Bau verlässt.", "Die erste Königin ist nicht das eigentliche Ziel. Suche einen verborgenen Durchgang.", "Geh nach der falschen Königin durch die Geheimtür weiter. Benutze das Amulett der Magier erst nach dem Sieg über die echte Königin."],
                ["Look around after the battle before leaving the lair.", "The first queen is not your real target. Look for a hidden passage.", "After defeating the decoy queen, continue through the secret door. Only use the mages' amulet after beating the true queen."]),
            new([27], "Richtung im Labyrinth", "Finding your way through the maze",
                ["Nutze deine Karte, um geprüfte Wege und Sackgassen auseinanderzuhalten.", "Der Weg macht erst einen Bogen durch den Norden, bevor er wieder in den S\u00fcdwesten f\u00fchrt.", "Der Ausgang ist auf der Originalkarte mit 2 markiert. Vom Eingang 1 aus geht es erst nach Norden und Westen, dann nach S\u00fcden. Die vollst\u00e4ndige Wegkarte kannst du unten \u00f6ffnen."],
                ["Use your map to tell explored routes from dead ends.", "The route loops through the north before it leads back down to the southwest.", "The exit is marked 2 on the original map. The route from entrance 1 detours north and then west before turning south. You can open the full route map below."], HasRouteMap:true)
        ]
    };

    private readonly Topic[] catalog;
    private Topic[] visibleCatalog=[];
    private readonly bool localOnly, showRouteMapAvailable;
    private readonly Func<Topic,bool> mark;
    private readonly Action clear;
    private readonly ComboBox topics = new();
    private readonly TextBlock copy = new() { TextWrapping=TextWrapping.Wrap, LineHeight=22 };
    private readonly Button next = new(), pin = new(), routeMap = new();
    private readonly TextBlock feedback = new() { TextWrapping=TextWrapping.Wrap };
    private bool english, inscriptionVisible;
    private readonly TextBlock inscriptionText = new() {TextWrapping=TextWrapping.Wrap};
    private readonly Button inscription = new();
    private int? area;
    private int stage;
    private string T(string de,string en)=>english?en:de;
    internal int Stage => stage;
    internal string RevealedText => copy.Text;

    internal ArkaniaHintsWindow(string profile, bool english, int? area, Func<Topic,bool> mark, Action clear, Func<bool>? showRouteMap=null)
    {
        catalog=Catalog[profile];this.mark=mark;this.clear=clear;
        showRouteMapAvailable=showRouteMap!=null;
        localOnly=profile is GrimrockOneGuide.Profile or GrimrockTwoGuide.Profile or UnderkeepGuide.Profile;
        Width=505;Height=315;MinWidth=320;MinHeight=265;
        ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var body=new StackPanel{Margin=new Thickness(16)};
        body.Children.Add(topics);
        foreach (var child in new FrameworkElement[]{inscription,inscriptionText,copy,next,pin,routeMap,feedback})
        {
            child.Margin=new Thickness(0,8,0,0);
            body.Children.Add(child);
        }
        Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        topics.SelectionChanged+=(_,_)=>{stage=0;inscriptionVisible=false;feedback.Text="";clear();Render();};
        next.Click+=(_,_)=>Advance();
        inscription.Click+=(_,_)=>{inscriptionVisible=!inscriptionVisible;Render();};
        pin.Click+=(_,_)=>{
            feedback.Text=topics.SelectedIndex>=0 && mark(visibleCatalog[topics.SelectedIndex])
                ? T("Auf der Karte markiert.","Marked on the map.")
                : T("Hier ist kein bestätigter, entdeckter Zielpunkt verfügbar.","No verified, explored target is available here.");
        };
        routeMap.Click+=(_,_)=>{
            if(showRouteMap?.Invoke()!=true)
                feedback.Text=T("Die Original-Wegkarte ist in der lokalen Riva-Hilfe nicht verf\u00fcgbar.",
                    "The original route map is not available in the local Riva hint book.");
        };
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;Close();}};
        UpdateContext(english,area);
    }
    internal void UpdateContext(bool language,int? currentArea)
    {
        if(topics.Items.Count>0 && english==language && area==currentArea)return;
        (english,area)=(language,currentArea);
        Title=localOnly?T("Rätselhinweise","Puzzle hints"):T("Gebietshinweise","Area hints");
        System.Windows.Automation.AutomationProperties.SetName(topics,T("Hinweisthema","Hint topic"));
        visibleCatalog=localOnly ? catalog.Where(t=>area is int id && t.Areas.Contains(id)).ToArray() : catalog.Where(t=>t.Landmark!="BladeInformer" || (area is int town && t.Areas.Contains(town))).ToArray();
        topics.ItemsSource=visibleCatalog.Select(t=>T(t.De,t.En)).ToArray();
        int match=Array.FindIndex(visibleCatalog,t=>area is int id && t.Areas.Contains(id));
        topics.SelectedIndex=match;
        stage=0;inscriptionVisible=false;feedback.Text="";clear();Render();
    }
    internal void Advance()
    {
        if(topics.SelectedIndex<0 || stage>=3)return;
        stage++;Render();
    }
    private void Render()
    {
        bool selected=topics.SelectedIndex>=0;
        var topic=selected?visibleCatalog[topics.SelectedIndex]:null;
        var text=english?topic?.InscriptionEn:topic?.InscriptionDe;
        inscription.Visibility=string.IsNullOrEmpty(text)?Visibility.Collapsed:Visibility.Visible;
        inscription.Content=inscriptionVisible?T("Inschrift ausblenden","Hide inscription"):T("Inschrift lesen","Read inscription");
        inscriptionText.Text=inscriptionVisible?text:null;
        inscriptionText.Visibility=inscriptionVisible && !string.IsNullOrEmpty(text)?Visibility.Visible:Visibility.Collapsed;
        copy.Text=topic==null
            ? (localOnly?T("Für diese Ebene gibt es keinen bestätigten Hinweis.","There is no verified hint for this floor."):T("Für dieses Gebiet ist kein eigener Tipp hinterlegt. Wähle bei Bedarf ein Thema.", "There is no dedicated hint for this area. Choose a topic if needed."))
            : stage==0?T("Der Hinweis bleibt bis zum Klick verborgen.","The hint stays hidden until you ask for it.")
            :(english?topic.English:topic.German)[stage-1];
        next.Content=stage switch {0=>T("Groben Tipp anzeigen","Show a general hint"),1=>T("Genaueren Hinweis anzeigen","Show a more specific hint"),_=>T("Lösung anzeigen","Show solution")};
        next.Visibility=selected && stage<3?Visibility.Visible:Visibility.Collapsed;
        routeMap.Content=T("Original-Wegkarte anzeigen (Spoiler)","Show original route map (spoilers)");
        routeMap.Visibility=stage==3 && topic?.HasRouteMap==true && area==27 && showRouteMapAvailable
            ? Visibility.Visible : Visibility.Collapsed;
        pin.Content=topic?.Landmark=="BladeInformer"
            ? T("Adresse erfahren: Haus auf Karte zeigen","I know the address: Show house on map")
            : T("Entdeckten Ort auf der Karte zeigen","Show explored location on map");
        pin.Visibility=stage==3 && topic?.Landmark!=null && (area==topic.LandmarkArea || (topic.Landmark=="BladeInformer" && area is int town && topic.Areas.Contains(town)))?Visibility.Visible:Visibility.Collapsed;
    }
}
