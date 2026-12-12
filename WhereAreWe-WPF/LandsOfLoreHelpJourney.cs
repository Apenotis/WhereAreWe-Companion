#nullable enable
namespace WhereAreWe.Wpf;

/// <summary>Manual guidance, never inferred quest state. Hint keys are native map IDs.</summary>
internal static partial class LandsOfLoreHelpJourney
{
    internal sealed record Hint(int Area, string Topic, string Nudge, string Detail, string Solution, IReadOnlyList<int> Anchors)
    {
        internal LoreHelpProgress Completion { get; init; }
        internal LoreHelpStage Stage { get; init; }
    }
    internal sealed record Chapter(string Title, string Summary);

    // Gameplay facts checked against Westwood's Clue Book (incl. addendum)
    // https://landsoflore.ru/pics/files/lol-cluebook.pdf#page=22
    // and Westwood's published hints:
    // https://cnc-redalert.ru/westwood_archive/infodir/hints/lol1hints.html
    // Area IDs 6–9 (Caves Level 1–4) checked in the GOG CD STARTUP.PAK.
    // Anchors: CD level INF/INI interaction or discovery block, y*32+x.
    internal static IReadOnlyList<Hint> Hints(bool en) => [..CaveHints(en), ..CampaignHints(en)];

    private static IReadOnlyList<Hint> CaveHints(bool en) =>
    [
        H(6, ("Drei farbige Knöpfe", "Three colored buttons"),
            ("Die Knöpfe gehören zusammen. Achte auf die Reihenfolge.", "The buttons work together. The sequence matters."),
            ("Beginne mit Blau. Die Knöpfe verändern die Gruben nordöstlich von dir.", "Start with blue. The buttons move the pits northeast of you."),
            ("Drücke Blau an der Ostwand, dann Grün an der Südwand, zuletzt Rot an der Westwand.",
             "Press blue on the east wall, then green on the south wall, then red on the west wall."),en),
        H(6, ("Eine Tür bleibt nicht offen", "A door won't stay open"),
            ("Was macht die Bodenplatte, wenn du draufstehst?", "Watch what the pressure plate does while you stand on it."),
            ("Die Tür bleibt offen, solange Gewicht auf der Platte liegt.", "The door stays open while there is weight on the plate."),
            ("Lege einen entbehrlichen Gegenstand auf die Platte und geh durch die Tür. Achte auf andere Platten: Manche lösen Fallen aus.",
             "Drop a spare item on the plate, then walk through. Watch out for other plates: some trigger traps."),en,132),
        H(6, ("Der Abstieg", "Finding a way down"),
            ("In diesen Höhlen ist eine Grube nicht immer nur eine Falle.", "In these caves a pit isn't always just a trap."),
            ("Es gibt zwei Abwürfe, die dich an unterschiedliche Stellen auf Ebene 2 bringen.", "Two drops lead to different parts of Level 2."),
            ("Die Grube bei den Farbknöpfen führt in den Nordwesten von Ebene 2. Zum Hauptbereich führt die Grube hinter dem Durchgang, den du mit einem versteckten Wandknopf öffnest. Speichere vor dem Sprung.",
             "The pit by the colored buttons leads to the northwest of Level 2. To reach the main area, use the pit beyond the passage opened by a concealed wall button. Save before dropping."),en),
        H(7, ("Nordwestlicher Höhlenabschnitt", "Northwest cave section"),
            ("Nicht jeder Weg aus diesem Abschnitt ist sofort sichtbar.", "Not every way out of this section is visible at first."),
            ("Suche nahe dem Landepunkt nach einem Wandknopf. Hier findest du auch ein Werkzeug für brüchige Wände.",
             "Check for a wall button near the landing point. There's also a tool for crumbling walls in this section."),
            ("Nimm den Schmiedehammer mit. Der versteckte Knopf an der Nordwand beim Landepunkt führt in Richtung Schotenraum. Der Knopf an der Ostwand bei der Kreuzung öffnet den südlichen Weg zur Falltür zurück auf Ebene 1. Im Schotenraum kannst du Lora aus der rechten Schote befreien.",
             "Take the sledge. The hidden north-wall button near the landing opens the way toward the pod room. The east-wall button near the junction opens a southern passage to the trapdoor back to Level 1. In the pod room, cut open the right pod to free Lora."),en,98),
        H(7, ("Schotenraum", "Pod room"),
            ("Untersuche die Schoten im Raum.", "Examine the pods in the room."),
            ("Die rechte Schote verhält sich anders.", "The right-hand pod behaves differently."),
            ("Öffne die rechte Schote, um Lora zu befreien.", "Cut open the right pod to free Lora."),en,98)
            with { Completion=LoreHelpProgress.LoraRescued },
        H(7, ("Drachenreliefs", "Dragon carvings"),
            ("Schau dir die Augen der beiden Drachen genauer an.", "Take a close look at the dragons' eyes."),
            ("Jeder Drache wartet auf einen anderen Edelstein. Du musst nur einen der beiden Wege wählen.", "Each dragon needs a different gem. You only have to choose one of the two routes."),
            ("Setze das Smaragdauge vom Rattenmenschen auf Ebene 1 beim östlichen Drachen ein oder das Saphirauge aus der Truhe auf Ebene 2 beim nördlichen Drachen. Die Wahl schließt den anderen Weg. Für beide Wege gibt es ein passendes Geschenk.",
             "Use the Emerald Eye from the ratman on Level 1 on the east dragon, or the Sapphire Eye from the chest on Level 2 on the north dragon. Choosing one seals the other route. Either route has a suitable gift."),en,262,295) with { Completion=LoreHelpProgress.DragonRouteOpened },
        H(7, ("Grube im Gang (Westseite)", "Pit in the passage (west side)"),
            ("Du musst nicht neben einem Knopf stehen, um ihn zu drücken.", "You don't need to stand next to a button to press it."),
            ("Ein Wurfgegenstand kann einen Knopf über die Grube hinweg treffen.", "A thrown object can strike a button across the pit."),
            ("Stell dich westlich der Grube auf und wirf einen Stein nach Osten gegen den Knopf. Die Grube wechselt ihre Position und der Weg zur Treppe wird frei.",
             "Stand west of the pit and throw a rock east at the button. The pit shifts, clearing the way to the stairs."),en,433),
        H(7, ("Nische und Wandknopf", "Niche and wall button"),
            ("Der Zettel in der Nische ist eine Anweisung.", "The note in the niche is an instruction."),
            ("Benutze abwechselnd die Nische an der Ostwand und den Knopf an der Nordwand. Halte einen Dolch und Dietriche bereit.",
             "Alternate between the east-wall niche and the north-wall button. Have a spare dagger and lockpicks ready."),
            ("Nimm den Zettel heraus. Lege einen Dolch hinein und drücke Nord. Zieh den erscheinenden Hebel und drücke Nord. Knacke das erscheinende Schloss mit Dietrichen und drücke Nord. Lege den Zettel in die neue Nische und drücke Nord ein letztes Mal. Im geöffneten Westgang findest du die Truhe mit dem juwelenbesetzten Dolch.",
             "Take the note out. Put a dagger in and press the north button. Pull the lever that appears and press north again. Pick the lock that appears, then press north. Put the note in the new niche and press north once more. Find the Jeweled Dagger in the chest beyond the west opening."),en,268) with { Completion=LoreHelpProgress.NichePassageOpened },
        H(7, ("Der Silberkelch", "The Silver Goblet"),
            ("Geh nicht gleich die nächste Treppe hinunter. Ein brauchbares Geschenk liegt noch auf dieser Ebene.",
             "Don't take the stairs just yet. A suitable gift is still on this level."),
            ("Suche entlang des Saphirwegs nach einem verborgenen Seitengang.", "Look for a concealed side passage along the Sapphire route."),
            ("Geh durch den Geheimgang auf dem Saphirweg und öffne die Truhe mit dem Silberkelch. Bewahre ihn als Opfergabe für das Drarakel auf.",
             "Take the hidden side passage on the Sapphire route and open the chest containing the Silver Goblet. Keep it as your offering to the Draracle."),en) with { Completion=LoreHelpProgress.SilverGobletObtained },
        H(7, ("Grube im Gang (Ostseite)", "Pit in the passage (east side)"),
            ("Der Knopf am anderen Ende ist von hier aus erreichbar, auch wenn du nicht hinlaufen kannst.",
             "The button across the pit is within reach even if you can't walk over."),
            ("Wirf etwas über die Grube. Nicht jeder Knopf in der Nähe ist sicher.", "Throw something across the pit. Not every nearby button is safe."),
            ("Wirf von der Ostseite einen Stein nach Westen auf den Knopf jenseits der Grube. Nimm den abgenutzten Schlüssel aus der Nische an der Nordwand. Er öffnet auf Ebene 3 den Durchgang nach Osten, der sich hinter dir schließt.",
             "From the east side, throw a rock west at the button past the pit. Take the Worn Key from the north-wall niche. It opens the east passage on Level 3, which closes behind you."),en,335),
        H(7, ("Warum drehe ich mich um?", "Why did my party turn around?"),
            ("Manche Felder verändern nur deine Blickrichtung.", "Some floor squares change only your facing."),
            ("Vergleiche Kompass und Karte vor und nach dem Schritt.", "Compare the compass and map before and after the step."),
            ("Du bist auf ein Drehfeld geraten. Prüfe nach dem Betreten die Blickrichtung und richte dich vor dem nächsten Schritt neu aus.",
             "You've hit a spinner. Check your facing after stepping onto it and turn back toward the passage you intended to take."),en),
        H(8, ("Rotes Schloss", "Red lock"),
            ("Der passende Schlüssel liegt auf dieser Ebene, nicht beim Drarakel.", "The matching key is on this level, not in the Draracle's lair."),
            ("Eine der Truhen enthält einen roten Schlüssel. Wenn du noch einen Eisenschlüssel hast, probiere ihn an dieser Truhe.",
             "A chest holds the Red Key. If you still have an Iron Key, try it on that chest."),
            ("Öffne die Truhe mit dem roten Schlüssel und benutze ihn am roten Schloss. Hast du den Eisenschlüssel schon für die andere Truhe verbraucht, probiere Dietriche oder zerschlage die Truhe. Geh anschließend weiter zur Treppe auf Ebene 4.",
             "Open the chest containing the Red Key and use it in the red lock. If you spent the Iron Key on the other chest, try lockpicks or bash the chest. Continue to the stairs down to Level 4."),en),
        H(8, ("Was gehört auf den Altar?", "What goes on the altar?"),
            ("Für die Audienz zählt etwas Besonderes aus den Höhlen.", "The audience calls for something special found in the caves."),
            ("Je nach gewähltem Drachenweg gibt es auf Ebene 2 eine andere passende Gabe.", "Each dragon route has a different suitable offering on Level 2."),
            ("Klicke beim Drarakel auf den Torbogen und lege den Silberkelch oder den juwelenbesetzten Dolch auf den Altar. Nimm die Rätselschriftrolle mit dem Rezept an.",
             "Click the archway in the Draracle's lair and place the Silver Goblet or Jeweled Dagger on the altar. Take the riddle scroll with the recipe."),en,254)
            with { Completion=LoreHelpProgress.DraracleOfferingAccepted },
        H(9, ("Weg zur Audienz", "Finding the lair"),
            ("Die unterste Ebene ist nicht das Ziel selbst. Suche nach einem Aufstieg.", "The deepest level isn't the destination itself. Look for a way up."),
            ("Halte dich in Richtung Nordosten und untersuche lose Steine, wenn der Gang endet.", "Head toward the northeast and examine loose stones when a corridor ends."),
            ("Nimm den Aufstieg im nordöstlichen Bereich zum Drarakel. Gib dort den Silberkelch oder den juwelenbesetzten Dolch ab und folge danach dem Ausgang über die oberen Höhlenebenen zurück in den Nordland-Wald.",
             "Take the northeast passage up to the Draracle. Offer the Silver Goblet or Jeweled Dagger there, then use the exit through the upper cave levels back to Northland Forest."),en)
    ];

    internal static IReadOnlyList<Chapter> Chapters(bool en) =>
    [
        C(("Gladstone und Rolands Landsitz", "Gladstone and Roland's Manor"),
          ("Sprich mit König Richard und hole bei Geron den königlichen Passierschein. Zeige ihn an der Anlegestelle im Nordland-Wald für die Überfahrt. Suche Roland auf seinem Landsitz im Südland-Wald und melde dem König, dass die Dunkle Armee den Rubin mitgenommen hat. Nimm danach Baccata mit zum Eingang der Drarakel-Höhlen.",
           "Speak to King Richard and obtain the Royal Writ from Geron. Show it at the Northland marina to cross the water. Find Roland at his Southland manor and report to the king that the Dark Army took the ruby. Then take Baccata to the entrance of the Draracle Caves."),en),
        C(("Das Rezept des Drarakels", "The Draracle's recipe"),
          ("Auf Höhlenebene 2 wählst du mit einem Drachenauge den Smaragd- oder Saphirweg. Nimm den juwelenbesetzten Dolch beziehungsweise den Silberkelch als Gabe mit. Steige über Ebene 3 nach Ebene 4 hinab und im Nordosten zur Audienz wieder hinauf. Lege die Gabe auf den Altar und nimm die Rätselschriftrolle. Zurück im Nordland-Wald geht es weiter nach Opinwald.",
           "On Cave Level 2 use a dragon eye to choose the Emerald or Sapphire route. Take the Jeweled Dagger or Silver Goblet respectively as an offering. Descend via Level 3 to Level 4, then take the northeast stairs to the lair. Leave the offering on the altar and take the riddle scroll. Back in Northland Forest, continue to Opinwood."),en),
        C(("Opinwald und Gorkha-Sumpf", "Opinwood and the Gorkha Swamp"),
          ("Geh durch den Opinwald in den Gorkha-Sumpf. Für einen friedlichen Handel bringst du dem Häuptling die Zeremonienmaske zurück, die einer der Hurzel trägt. Dafür erhältst du den Rubin der Wahrheit. Fülle ein leeres Fläschchen mit Wasser aus einer Sumpfgrube; für die Überquerung einer Grube hilft Gefrieren I. Besuche mit Rubin und Rätselschriftrolle Dawn am Wagen im Opinwald.",
           "Go through Opinwood to the Gorkha Swamp. For a peaceful trade, return the ceremonial mask carried by a Hurzel to the chief to receive the Ruby of Truth. Fill an empty vial from a swamp sinkhole; Freeze I makes a sinkhole safe to cross. Visit Dawn at the wagon in Opinwood with the ruby and riddle scroll."),en),
        C(("Urbish-Bergwerk", "Urbish Mines"),
          ("Hol dir die Spitzhacke und bring die Wasserpumpe mit Zahnrad und Kohle in Gang. Rette Paulson auf Ebene 4 und nimm seinen Pyramidenschlüssel. Sammle einen Blutstein von einem Felsling. Vaelans Würfel findest du je nach bisherigem Weg in Paulsons Versteck oder bei Dawn am Wagen.",
           "Get a pickaxe and restore the water pump with its gear and coal. Rescue Paulson on Level 4 and collect his pyramid key. Recover a bloodstone from a Rockling. Depending on your previous route, Vaelan's Cube is either in Paulson's cache or with Dawn at the wagon."),en),
        C(("Oberer Opinwald, Weißer Turm und Yvel", "Upper Opinwood, White Tower and Yvel"),
          ("Benutze Vaelans Würfel gegen Scotias Barriere im Oberen Opinwald. Sammle Hornissenhonig in einem leeren Fläschchen. Suche im Untergeschoss des Weißen Turms den Tiegel des Glaubens; ein Smaragdschwert oder der Würfel helfen dort gegen Geister. Zeige Sadie in Yvel das entzifferte Rezept, um Erdpulver zu erhalten.",
           "Use Vaelan's Cube against Scotia's barrier in Upper Opinwood. Collect hornet honey in an empty vial. Find the Crucible of Faith in the White Tower's sublevel; an Emerald Sword or the cube helps against its wraiths. Show the deciphered recipe to Sadie in Yvel for the earth powder."),en),
        C(("Das Elixier und der Angriff auf Yvel", "The elixir and the attack on Yvel"),
          ("Setze den Tiegel am Altar DeBlanca im Weißen Turm ein und mische Sumpfwasser, Blutstein, Hornissenhonig und Erdpulver. Nimm das Elixier zu Geron in Yvel. Suche auf seinen Rat hin Dawn im Yvel-Wald und kehre zurück. Vertreibe danach die Angreifer in der Stadt. Folge Gerons Nachricht zum Geheimgang in Brunos Schenke.",
           "Place the crucible on the DeBlanca altar in the White Tower and add swamp water, bloodstone, hornet honey and earth powder. Take the elixir to Geron in Yvel. He sends you to find Dawn in Yvel Woods; return to him afterwards. Drive off the invaders in the city, then follow Geron's note to the secret passage in Bruno's lodge."),en),
        C(("Katzengänge und Kerker", "Catwalk Caverns and dungeons"),
          ("Besiege Frendor. Nimm Gerons Pyramidenschlüssel, den Krafthandschuh und die Statuette. Die Statuette gehört auf den Sockel; der Handschuh öffnet passende Handabdrücke. Schließe dich den Knowles oder Xeobs an und besiege ihre Gegner, um in die Kerker zu gelangen. Nimm dort Nathaniels Pyramidenschlüssel und einen Diamanten mit.",
           "Defeat Frendor and take Geron's pyramid key, the Gauntlet of Force and the statuette. Use the statuette on the pedestal and the gauntlet on matching handprints. Side with either the Knowles or the Xeobs and defeat their rivals to reach the dungeons. Pick up Nathaniel's pyramid key and a diamond there."),en),
        C(("Schloss Cimmeria: König Richard", "Castle Cimmeria: King Richard"),
          ("Befreie Dawn mit dem Diamanten aus der Kristallkugel. Falls du ihren Pyramidenschlüssel im Yvel-Wald abgegeben hast, hole ihn auf Ebene 3 zurück. Sammle Kobra und Drache auf Ebene 1, das Einhorn auf Ebene 2 und die Menschenfigur auf Ebene 3. Am Sarg auf Ebene 2 stellst du die Figuren von hinten nach vorn als Einhorn, Drache, Kobra, Mensch auf. Die Pyramidenschlüssel am Sarg kommen von hinten nach vorn in der Reihenfolge Dawn, Geron, Nathaniel, Paulson. Gib Richard sofort das Elixier.",
           "Free Dawn from the crystal ball with the diamond. If you gave away her pyramid key in Yvel Woods, recover it on Level 3. Find the Cobra and Dragon on Level 1, the Unicorn on Level 2 and the Humanoid on Level 3. At the casket on Level 2, place the figures from back to front: Unicorn, Dragon, Cobra, Humanoid. Place the pyramid keys from back to front: Dawn, Geron, Nathaniel, Paulson. Give Richard the elixir immediately."),en),
        C(("Scotias Maske", "Scotia's mask"),
          ("Verbinde Richards Splitter der Wahrheit mit dem Rubin der Wahrheit. Begegne Scotia auf Ebene 3 und benutze die vereinte Wahrheit per Rechtsklick auf ein Gruppenporträt, während sie zwischen zwei Gestalten wechselt. Warte nicht bis zu ihrer letzten Gestalt.",
           "Combine Richard's Shard of Truth with the Ruby of Truth. Find Scotia on Level 3 and use the Whole Truth by right-clicking a party portrait while she is changing forms. Do not wait until her final form."),en)
    ];

    // Keep language pairs and their stable ordering together.
    private static Hint H(int area, (string De, string En) topic, (string De, string En) nudge,
        (string De, string En) detail, (string De, string En) solution, bool en, params int[] anchors) =>
        new(area, Pick(topic,en),Pick(nudge,en),Pick(detail,en),Pick(solution,en),anchors);

    private static Chapter C((string De, string En) title, (string De, string En) summary, bool en) =>
        new(Pick(title,en),Pick(summary,en));

    private static string Pick((string De, string En) pair, bool en) => en ? pair.En : pair.De;
}
