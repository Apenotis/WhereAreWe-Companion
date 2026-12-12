#nullable enable
namespace WhereAreWe.Wpf;

internal static class GrimrockTwoGuide
{
    internal const string Profile = "GrimrockTwoGuide";
    internal record Chapter(int[] Levels,string De,string En,string[] German,string[] English);
    internal static readonly Chapter[] Chapters =
    [
        new([31,32],"Strand und Seemannshöhle","Beach and Dead Sailors' Cave",
            ["Entkomme aus dem Käfig, sammle eine Waffe und nimm den Eisenschlüssel vom Strand. An der Sperre mit zwei Platten musst du die südliche beschweren; die nördliche schließt das Gitter.",
             "Lege bei der X-Inschrift fünf Gegenstände auf die vier Eckplatten und die Mitte. Aktiviere das Windtor, beschwere am anderen Ende die Platte vor der Truhe und hole den Ornate Key. Nimm hinter dem Schloss das Rapier aus der Holzkiste.",
             "Lege das Rapier auf Kilhagans Hände und nimm es wieder mit. In der Höhle findest du hinter einem Eisenschloss das Horn of Summoning. Im Steinkreis am Strand rufst du damit die Wurzeln, weichst ihnen seitlich aus und sammelst ihren Power Gem ein. Der Nordausgang führt in den Wald."],
            ["Leave the cage, find a weapon and take the Iron Key on the beach. At the gate with two plates, weigh down the southern plate; the northern one closes the gate.",
             "At the X inscription, put five objects on the four corner plates and the centre. Activate the windgate, weigh down the plate by the chest at the far end, then take the Ornate Key. Behind its lock, take the rapier from the wooden box.",
             "Set the rapier in Kilhagan's hands and take it back. Get the Horn of Summoning beyond the iron lock in the cave. Use it at the stone circle on the beach, sidestep the roots' attacks and take their Power Gem. The north exit leads into the forest."]),
        new([19,20,21,22,23],"Wald, Fluss und Schreine","Forest, river and shrines",
            ["Im Twigroot Forest steht der Feuerschrein. In den Tunneln und dem Basement hinter dem Wald gibt es weitere Power Gems. Stecke vier in den Schrein und nimm die Essence of Fire mit.",
             "Am Forgotten River erschließt der Zugang zu den River Tunnels den Hub. Aktiviere Windtore, damit du nicht jeden Rückweg zu Fuß machen musst. Vier Power Gems ergeben jeweils eine Essenz; du brauchst 16 für die vier Elemente."],
            ["The fire shrine is in Twigroot Forest. Explore the tunnels and basement beyond the forest for more Power Gems. Offer four at the shrine and keep the Essence of Fire.",
             "At the Forgotten River, head down to the River Tunnels to find the Hub. Activate windgates to avoid retracing every route. Each shrine takes four Power Gems, so the four elements take sixteen gems."]),
        new([33,34,11,12],"Moor und Sleet Island","Bog and Sleet Island",
            ["Vom Fluss aus lohnt sich der Abstecher ins Keelbreach Bog wegen des Erdschreins; Herder's Den liefert weitere Edelsteine. Achte beim Waten auf Platten unter Wasser.",
             "Der Brückenmechanismus auf Sleet Island ist zeitgesteuert. Laufe direkt über die Brücke, wenn sie erscheint. Auf der Insel ist der Wasserschrein; im Flooded Dungeon gibt es weitere Edelsteine. Merke dir beim Tauchen den Rückweg zur Luft."],
            ["Detour from the river to Keelbreach Bog for the earth shrine; Herder's Den has additional gems. Look out for submerged plates while wading.",
             "The bridge mechanism on Sleet Island is timed. Cross as soon as the bridge appears. The island has the water shrine, and the Flooded Dungeon has more gems. Keep a route back to air while diving."]),
        new([8,9,10,7,6],"Ruinen und Stormbreach","Ruins and Stormbreach",
            ["Ruins of Desarune, Archives und Lexiconary sind eine Fundstrecke für weitere Power Gems. Knöpfe und Platten verändern teils Wege in Nachbarabschnitten; geh nach einer Schaltung die zuvor versperrte Strecke erneut ab.",
             "Über die Kanalisation erreichst du das Hamlet of Stormbreach mit dem Luftschrein. Im House of Needles öffnen Hebel weitere Wege. Erst vier Gems am Schrein ergeben die Essence of Air."],
            ["Explore the Ruins of Desarune, Archives and Lexiconary for more Power Gems. Buttons and plates can affect adjacent sections, so revisit a blocked route after toggling a mechanism.",
             "The sewers lead to the Hamlet of Stormbreach and the air shrine. Levers in the House of Needles open further routes. The air shrine needs four gems to make its essence."]),
        new([16,17,18,13,14,15],"Mine und Friedhof","Mine and cemetery",
            ["In der Crystal Mine erreichst du Core und Abyss über die Abgänge der Mine. Suche die Edelsteine in den Nebenwegen und benutze Gegenstände als Plattengewichte. Bleib bei Grubenrätseln auf der zuletzt gesicherten Route.",
             "Cemetery, Wormbound Catacombs und Orul's Crypt bieten zusätzliche Gems. Nimm gegen körperlose Gegner eine geeignete Waffe wie die Ethereal Blade oder den Zauber Dispel mit."],
            ["In the Crystal Mine, use the lower passages to reach the Core and Abyss. Search side branches for gems and use dropped objects to hold plates down. Keep track of your proven safe route through pit puzzles.",
             "The Cemetery, Wormbound Catacombs and Orul's Crypt offer more gems. Bring an appropriate weapon such as the Ethereal Blade, or Dispel, against incorporeal enemies."]),
        new([1,2,3,4,5],"Wüste und Pyramide","Desert and pyramid",
            ["Wenn dir noch Edelsteine fehlen oder du das lange Ende willst, erkunde Barren Desert und die Pyramid of Umas. Die Nebenwege führen unter anderem zu Tomb Underground, Tomb of Rites und Ceremonial Chamber.",
             "Bei Windtoren und entfernten Platten kannst du Gegenstände werfen. Prüfe, ob ein Windtor das Geschoss ablenkt, bevor du die eigentliche Platte anvisierst."],
            ["If you need more gems or want the longer ending, explore the Barren Desert and Pyramid of Umas. Side routes lead to Tomb Underground, Tomb of Rites and the Ceremonial Chamber.",
             "You can throw an object at distant plates. Check whether a windgate will redirect it before aiming at the intended plate."]),
        new([30,29,28,27,26,25],"Burg Nex und das Dach","Castle Nex and its roof",
            ["Am Forgotten River kommen Feuer nach Nordwesten, Luft nach Nordosten, Erde nach Südwesten und Wasser nach Südosten. Geh danach wieder an die Osttür: Die vier Essenzen geben Burg Nex frei.",
             "Kämpfe dich über Library, Twisted Passage und Test Chamber weiter durch den Void bis aufs Dach. Besiege den Lindworm und nimm seinen Power Gem. Das Schiffstor führt zum kürzeren Ende. Für das andere Ende kehrst du stattdessen in den Burghof zurück."],
            ["At the Forgotten River courtyard put fire northwest, air northeast, earth southwest and water southeast. Approach the east door again: the four essences grant entry to Castle Nex.",
             "Work your way through the Library, Twisted Passage, Test Chamber and Void to the roof. Defeat the lindworm and take its Power Gem. The boat portal leads to the shorter ending; go back to the courtyard instead for the other ending."]),
        new([24],"Gleichgewicht und zweites Finale","Balance and the second ending",
            ["Lass die vier Essenzen stehen und wirke in der Mitte des Vorhofs nur die mittlere Rune. Im Schrein des Gleichgewichts werden vier weitere Power Gems zur Essence of Balance.",
             "Öffne über die River Tunnels den Zugang zu Trickster's Lair und benutze die Essenz am Sockel. Besiege den Trickster und danach den Inselmeister. Setze den Master Key an der leuchtenden Pforte bei Burg Nex ein."],
            ["Leave the four essences in place and cast only the centre rune from the centre of the courtyard. Four more Power Gems make the Essence of Balance in the Shrine of Balance.",
             "Reach the Trickster's Lair from the River Tunnels and use the essence on the pedestal. Defeat the Trickster and then the Island Master. Use the Master Key at the luminous gate by Castle Nex."])
    ];

    internal static readonly string[] Names = [
        "", "Barren Desert","Ceremonial Chamber","Tomb of Rites","Pyramid of Umas","Tomb Underground",
        "Hamlet of Stormbreach","Sewers","Ruins of Desarune","Archives","Lexiconary","Sleet Island",
        "Flooded Dungeon","Cemetery","Wormbound Catacombs","Orul's Crypt","Crystal Mine Entrance",
        "Crystal Mine Core","Crystal Mine Abyss","Twigroot Forest","Twigroot Tunnels","Twigroot Basement",
        "Forgotten River","River Tunnels","Trickster's Lair","Castle Roof","Void","Test Chamber",
        "Twisted Passage","Library","Castle Nex","Shipwreck Beach","Dead Sailors' Cave","Keelbreach Bog","Herder's Den"
    ];
    internal static bool Matches(int level,string? title)=>level>0 && level<Names.Length &&
        string.Equals(Names[level],title,StringComparison.OrdinalIgnoreCase);
    internal static int ChapterIndex(int level)=>Array.FindIndex(Chapters,c=>c.Levels.Contains(level));

    internal static readonly ArkaniaHintsWindow.Topic[] Hints = [
        new([31],"Das X im Boden","The X in the ground",
            ["Der Buchstabe gibt eine Form vor.","Schau auf die neun Platten. Es sind nicht alle gemeint.","Beschwere die vier Ecken und die Mitte, also beide Diagonalen."],
            ["The letter describes a shape.","Look at the nine plates. You do not need all of them.","Weigh down the four corners and the centre, forming both diagonals."],
            InscriptionDe:"X markiert die Stelle.",InscriptionEn:"X marks the spot."),
        new([31],"Wie komme ich vom Strand weg?","How do I leave the beach?",
            ["Ein Fund unter dem Strand hilft oben weiter.","Suche das Horn in der Seemannshöhle. Achte draußen auf die aufgestellten Steine.","Blase das Horn im Steinkreis am Strand. Besiege die Wurzeln, nimm ihren Edelstein und geh durch den Nordausgang."],
            ["Something beneath the beach helps you above ground.","Look for the horn in the cave, then find the standing stones outside.","Blow the horn in the stone circle on the beach. Defeat the roots, take their gem and leave by the north exit."]),
        new([32],"Kette am Fallgitter","The chain by the gate",
            ["Du brauchst hier nicht sofort einen Schlüssel.","Sieh rechts neben dem Gitter nach einem Bedienelement.","Zieh den Ring an der Kette rechts neben dem Gitter."],
            ["You do not need a key for this gate.","Look to the right of the gate for something you can operate.","Pull the ring on the chain to the right of the gate."],"CaveChain",32),
        new([32],"Das Horn finden","Finding the horn",
            ["Die Seemannshöhle hat mehr als Beute.","Ein Eisenschlüssel im Regal öffnet den Zugang zum Altar.","Öffne das Eisenschloss und nimm das Horn of Summoning vom Altar mit."],
            ["The cave holds more than supplies.","An iron key on a shelf opens the way to the altar.","Unlock the iron door and take the Horn of Summoning from the altar."]),
        new([19,20,21,33,34,6,7,11,12],"Wozu sind die Edelsteine?","What are the gems for?",
            ["Die Edelsteine sind keine Währung.","Die Steinfiguren an den Schreinen erklären, was sie von dir brauchen.","Lege vier Power Gems an einen Elementarschrein. Nimm die entstandene Essenz mit."],
            ["The gems are not currency.","The stone figures at the shrines explain the offering.","Place four Power Gems at an elemental shrine and take the essence it creates."]),
        new([22],"Die vier Sockel","The four pedestals",
            ["Die Statuen gehören nicht nur zur Dekoration.","Jeder Sockel nimmt eine andere Elementessenz. Die Schreine geben die Richtungen vor.","Feuer NW, Luft NO, Erde SW, Wasser SO. Geh dann an die Osttür."],
            ["The statues are not just decoration.","Each pedestal takes a different essence. The shrines tell you the directions.","Fire NW, air NE, earth SW, water SE. Then approach the east door."]),
        new([25],"Der Schild des Lindwurms","The Lindworm's shield",
            ["Wenn deine Treffer nichts bewirken, schau dich in der Arena um.","Solange die Schutzkuppel steht, sind die herbeigerufenen Gegner wichtiger als der Lindwurm.","Bekämpfe die herbeigerufenen Gegner. Sobald die Kuppel verschwindet, greif den Lindwurm an. Wiederhole das, wenn er neue Gegner ruft und sich erneut abschirmt."],
            ["If your attacks have no effect, look around the arena.","While the shield is up, the summoned enemies are more important than the Lindworm.","Fight the summoned enemies. Attack the Lindworm as soon as the shield drops. Repeat if he calls more enemies and shields himself again."]),
        new([25],"Das Portal am Dach","The portal on the roof",
            ["Nach dem Kampf gibt es mehr als einen Weg, die Insel zu verlassen.","Das Schiffstor beendet das Spiel. Den Edelstein kannst du für einen anderen Ausgang mitnehmen.","Nimm den Power Gem und gehe für das längere Ende zurück in den Burghof, statt durch das Schiffstor zu gehen."],
            ["After the fight there is more than one way off the island.","The boat portal ends the game. Keep the gem if you want to find the other exit.","For the longer ending, take the Power Gem and go back to the courtyard instead of entering the boat portal."]),
        new([23,24],"Der fünfte Schrein","The fifth shrine",
            ["Beim Gleichgewicht zählt deine Position.","Stell dich zwischen die vier bereits platzierten Elemente. Die Rune liegt ebenfalls in der Mitte.","Wirke im Zentrum des Burghofs nur die mittlere Rune. Vier weitere Gems ergeben dort die Essence of Balance."],
            ["Your position matters to the balance.","Stand between the four placed elements. The rune is also at the centre.","Cast only the centre rune from the middle of the castle courtyard. Four more gems create the Essence of Balance."])
    ];
}

