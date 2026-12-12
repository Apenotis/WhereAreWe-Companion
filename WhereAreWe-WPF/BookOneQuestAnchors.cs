#nullable enable
using System.Buffers.Binary;
using System.IO;

namespace WhereAreWe.Wpf;

// Event names were matched to the published ScummVM map behavior. Coordinates and
// directions must also agree with the locally installed original GOG map and overlay.
internal static class BookOneQuestAnchors
{
    internal sealed record Anchor(int Area, string? Overlay, int Event, int DirectionTable, int X, int Y, int Mask,
        BookOneGuide.Text Name, BookOneGuide.Text[] Steps)
    {
        internal int Tile => (15 - Y) * 32 + X;
        internal BookOneGuide.Hint Hint => new(Area, Name, Steps, Tile);
    }

    internal static readonly Anchor[] All =
    [
        new(6, "CAVE1", 6, 72, 1, 2, 3,
            new("Die erste Schriftrolle", "The first scroll"),
            [new("Sprich jemanden an, statt die Arena zu durchsuchen.", "Speak to someone rather than searching the arena."),
             new("Der Auftraggeber wartet im Südwesten der Höhle.", "The courier's employer is in the southwest of the cavern."),
             new("Schau bei (1, 2) nach Westen. Nimm den Auftrag an und behalte die Schriftrolle bis Erliquin.", "Face west at (1, 2). Accept the task and keep the scroll until Erliquin.")]),
        new(5, "ERLIQUIN", 1, 73, 4, 3, 255,
            new("Die Schriftrolle abgeben", "Delivering the scroll"),
            [new("Die Schriftrolle ist eine Nachricht, keine magische Verbrauchsware.", "The scroll is a message, not a magical consumable."),
             new("Suche den Zauberer Agar im Süden der Stadt.", "Look for Agar the wizard in the south of town."),
             new("Geh mit der Schriftrolle zu Agar bei (4, 3). Danach ist Telgoran in Dusk dran.", "Bring the scroll to Agar at (4, 3). Then go to Telgoran in Dusk.")]),
        new(4, "DUSK", 1, 80, 8, 0, 12,
            new("Die Nachricht in Dusk", "The message in Dusk"),
            [new("Gib die Schriftrolle nach dem Gespräch in Erliquin noch nicht weg.", "Keep the scroll after your conversation in Erliquin."),
             new("Telgoran wartet am Südrand der Stadt.", "Telgoran is along the southern edge of town."),
             new("Schau bei (8, 0) nach Süden und sprich mit Telgoran. Seine Spur führt zu den Brüdern in Portsmith und Algary.", "Face south at (8, 0) and speak to Telgoran. His clue points to the brothers in Portsmith and Algary.")]),
        new(2, "PORTSMIT", 1, 68, 12, 2, 192,
            new("Zams Hinweis", "Zam's clue"),
            [new("Ein Gespräch in der Stadt bringt dich weiter als ein Kampf.", "A conversation in town is more useful than a fight."),
             new("Suche Zam im Südosten von Portsmith.", "Look for Zam in the southeast of Portsmith."),
             new("Schau bei (12, 2) nach Norden. Notiere dir Zams Hinweis und vergleiche ihn mit Zoms Hinweis aus Algary.", "Face north at (12, 2). Write down Zam's clue and compare it with Zom's in Algary.")]),
        new(3, "ALGARY", 1, 73, 1, 1, 48,
            new("Zoms Hinweis", "Zom's clue"),
            [new("Der zweite Bruder wartet nicht in Portsmith.", "The second brother is not in Portsmith."),
             new("Suche Zom im Südwesten von Algary.", "Look for Zom in the southwest of Algary."),
             new("Schau bei (1, 1) nach Osten. Vergleiche Zoms Hinweis mit dem von Zam.", "Face east at (1, 1). Compare Zom's clue with Zam's.")]),
        new(23, "AREAC1", 0, 65, 15, 15, 255,
            new("Die Rubin-Pfeife", "The Ruby Whistle"),
            [new("Die Spur der Brüder führt aus den Städten heraus.", "The brothers' clues lead out of the towns."),
             new("Halte im Nordosten von C-1 nach einer Truhe Ausschau.", "Look for a chest in the northeast of C-1."),
             new("Die Truhe bei (15, 15) enthält die Ruby Whistle und einen Hinweis zu B-3.", "The chest at (15, 15) holds the Ruby Whistle and a clue pointing to B-3.")]),
        new(21, "AREAB3", 3, 60, 14, 2, 48,
            new("Zugang zur Festung", "Entering the stronghold"),
            [new("Ein verschlossener Eingang ist nicht unbedingt eine Sackgasse.", "A sealed entrance is not necessarily a dead end."),
             new("Achte im Südosten von B-3 darauf, wie die Rubin-Pfeife reagiert.", "Watch how the Ruby Whistle behaves in the southeast of B-3."),
             new("Schau bei (14, 2) nach Osten, pfeife zweimal und bestätige die Treppe.", "Face east at (14, 2), blow the whistle twice and confirm the stairs.")]),
        new(43, "ENF2", 0, 76, 3, 4, 48,
            new("Goldschlüssel an der Hundestatue", "Gold key at the dog statue"),
            [new("Die Truhen im Norden enthalten Gold, aber nicht den Schlüssel für Burg Doom.", "The chests in the north hold gold, not the key to Castle Doom."),
             new("Suche die Hundestatue im Südwesten der unteren Festungsebene. Der Botenauftrag, die Truhe in C-1 und der Zugang per Rubinpfeife gehören davor erledigt.", "Look for the dog statue in the southwest of the lower stronghold. Finish the courier quest, find the C-1 chest and enter using the ruby whistle first."),
             new("Schau bei (3, 4) nach Osten. Bestätige die Belohnung der Hundestatue und benutze danach Suchen, um den Goldschlüssel aus dem Beutel zu nehmen. Entweihe die Statue nicht.", "Face east at (3, 4). Dismiss the reward message, then use Search to take the gold key from the sack. Do not desecrate the statue.")]),
        new(35, "DOOM", 7, 74, 7, 7, 192,
            new("Die goldene Tür", "The golden door"),
            [new("Die Spirale lässt dich ohne den richtigen Schlüssel nicht bis ins Zentrum.", "The spiral will not let you reach its center without the right key."),
             new("Die goldene Tür liegt nahe der Mitte von Burg Doom.", "The golden door is near the middle of Castle Doom."),
             new("Schau bei (7, 7) nach Norden. Halte den Goldschlüssel aus der Festung im Gepäck, lass einen Gauner die Tür entriegeln und geh ein Feld nach Norden.", "Face north at (7, 7). Keep the stronghold's gold key in your inventory, have a robber unlock the door, then step one tile north.")]),
        new(35, "DOOM", 2, 74, 7, 8, 192,
            new("Der wahre König", "The true king"),
            [new("Was in der Mitte der Spirale wartet, hilft dir erst in einer anderen Burg.", "What waits in the center of the spiral will help you in a different castle."),
             new("Such hinter der goldenen Tür nach dem Gefangenen.", "Look for the prisoner past the golden door."),
             new("Schau bei (7, 8) nach Norden, sprich mit König Alamar und öffne danach den Beutel mit dem Eye of Goros.", "Face north at (7, 8), speak to King Alamar, then open the sack to take the Eye of Goros.")]),
        new(33, "AREAE3", 4, 57, 9, 2, 255,
            new("Harpers Lied", "Harper's song"),
            [new("Ein Hinweis für den Zugang steht nicht an der Burgtür.", "The entry clue is not written on the castle door."),
             new("Suche den Sänger im Süden von E-3.", "Look for the singer in southern E-3."),
             new("Hör Harper bei (9, 2) zu; die gesuchte Antwort kann sich ändern.", "Listen to Harper at (9, 2); the answer may vary.")]),
        new(33, "AREAE3", 2, 57, 14, 7, 48,
            new("Eingang zu Alamars Burg", "Entrance to Alamar's castle"),
            [new("Der Zugang ist von der Begegnung mit dem Sänger getrennt.", "The entrance is separate from the encounter with the singer."),
             new("Such auf der Ostseite von E-3 nach dem Burgeingang.", "Look for the castle entrance on the east side of E-3."),
             new("Schau bei (14, 7) nach Osten. Falls der Zugang noch gesperrt ist, folge zuerst Harpers Hinweis.", "Face east at (14, 7). If entry is still barred, follow Harper's clue first.")]),
        new(50, "ALAMAR", 6, 74, 12, 7, 255,
            new("Den falschen König entlarven", "Unmasking the impostor"),
            [new("Bring mit, was dir der Gefangene in Burg Doom überlassen hat.", "Bring what the prisoner in Castle Doom gave you."),
             new("Suche Alamar in der östlichen Hälfte der Burg.", "Look for Alamar in the eastern half of the castle."),
             new("Geh mit dem Eye of Goros zu Alamar bei (12, 7). Rechne danach mit einem Gebietswechsel.", "Take the Eye of Goros to Alamar at (12, 7). Expect a change of area afterward.")]),
        new(49, null, 0, 0, 6, 0, 0,
            new("Orango im Seelenlabyrinth", "Orango in the Soul Maze"),
            [new("Das Labyrinth prüft mehr als deine Orientierung.", "The maze tests more than your sense of direction."),
             new("Die Meldung am südlichen Rand gehört zur Hauptaufgabe.", "The message at the southern edge is part of the main quest."),
             new("Bei (6, 0) spricht Orango. Antworte SHELTEM; damit kehrst du nach Sorpigal zurück.", "Orango speaks at (6, 0). Answer SHELTEM to return to Sorpigal.")]),
        new(12, "CAVE7", 1, 65, 7, 11, 255,
            new("Die Schlüsselkarte", "The key card"),
            [new("Im Vulkan wartet ein Rätsel, das nicht mit Gewalt gelöst wird.", "The volcano's riddle cannot be solved by force."),
             new("Suche den Volcano God nördlich der Kartenmitte.", "Look for the Volcano God north of the center of the map."),
             new("Der Volcano God wartet bei (7, 11). Antworte GALA und nimm die Schlüsselkarte mit.", "Find the Volcano God at (7, 11). Answer GALA and take the key card.")]),
        new(55, "ASTRAL", 0, 59, 7, 10, 12,
            new("Das Innere Heiligtum", "The Inner Sanctum"),
            [new("Die Schlüsselkarte allein reicht nicht.", "The key card alone is not enough."),
             new("Benutze erst alle fünf Projektoren. Nach jedem landest du in Sorpigal.", "Use all five projectors first. Each sends you back to Sorpigal."),
             new("Schau mit der Schlüsselkarte bei (7, 10) nach Süden, nachdem du alle Projektoren benutzt hast.", "Face south at (7, 10) with the key card after using all five projectors.")]),
        new(55, "ASTRAL", 1, 59, 4, 6, 255,
            new("Projektor 1", "Projector 1"),
            [new("Jeder der fünf Projektoren zählt einzeln.", "Each of the five projectors counts separately."),
             new("Dieser Projektor steht südwestlich vom Zentrum aus gesehen.", "This projector is southwest of the center."),
             new("Benutze Projektor 1 bei (4, 6).", "Use projector 1 at (4, 6).")]),
        new(55, "ASTRAL", 2, 59, 4, 10, 255,
            new("Projektor 2", "Projector 2"),
            [new("Jeder der fünf Projektoren zählt einzeln.", "Each of the five projectors counts separately."),
             new("Dieser Projektor steht nordwestlich vom Zentrum aus gesehen.", "This projector is northwest of the center."),
             new("Benutze Projektor 2 bei (4, 10).", "Use projector 2 at (4, 10).")]),
        new(55, "ASTRAL", 3, 59, 7, 14, 255,
            new("Projektor 3", "Projector 3"),
            [new("Jeder der fünf Projektoren zählt einzeln.", "Each of the five projectors counts separately."),
             new("Dieser Projektor steht ganz im Norden vom Zentrum aus gesehen.", "This projector is far to the north of the center."),
             new("Benutze Projektor 3 bei (7, 14).", "Use projector 3 at (7, 14).")]),
        new(55, "ASTRAL", 4, 59, 10, 10, 255,
            new("Projektor 4", "Projector 4"),
            [new("Jeder der fünf Projektoren zählt einzeln.", "Each of the five projectors counts separately."),
             new("Dieser Projektor steht nordöstlich vom Zentrum aus gesehen.", "This projector is northeast of the center."),
             new("Benutze Projektor 4 bei (10, 10).", "Use projector 4 at (10, 10).")]),
        new(55, "ASTRAL", 5, 59, 10, 6, 255,
            new("Projektor 5", "Projector 5"),
            [new("Jeder der fünf Projektoren zählt einzeln.", "Each of the five projectors counts separately."),
             new("Dieser Projektor steht südöstlich vom Zentrum aus gesehen.", "This projector is southeast of the center."),
             new("Benutze Projektor 5 bei (10, 6).", "Use projector 5 at (10, 6).")]),
        new(33, "AREAE3", 1, 57, 12, 6, 204, new("Der südliche Löwe", "The southern lion"),
            [new("Harpers Lied liefert ein Passwort, aber du musst es an anderer Stelle sagen.", "Harper's song supplies a password, but you need to say it elsewhere."),
             new("Suche die Löwen auf dem Weg zur Burg.", "Look for the lions on the way to the castle."),
             new("Schau bei (12, 6) nach Norden oder Süden und benutze Harpers aktuelles Passwort.", "Face north or south at (12, 6) and use Harper's current password.")]),
        new(33, "AREAE3", 3, 57, 12, 8, 204, new("Der nördliche Löwe", "The northern lion"),
            [new("Der Sänger gibt dir das Tagespasswort, nicht der Löwe selbst.", "The singer gives you today's password, not the lion itself."),
             new("Der zweite Löwe liegt etwas weiter nördlich.", "The second lion is a little farther north."),
             new("Schau bei (12, 8) nach Norden oder Süden und benutze Harpers aktuelles Passwort.", "Face north or south at (12, 8) and use Harper's current password.")]),
        new(55, "ASTRAL", 7, 59, 6, 7, 3, new("Der Hüter des Heiligtums", "The guardian of the sanctum"),
            [new("Die akzeptierte Schlüsselkarte ist noch nicht das Ende.", "Having your key card accepted is not the end."),
             new("Suche im Heiligtum nach dem Hüter.", "Find the guardian within the sanctum."),
             new("Schau bei (6, 7) nach Westen und sprich mit dem Hüter. Orangos Anerkennung aus dem Seelenlabyrinth zählt hier.", "Face west at (6, 7) and speak to the guardian. Orango’s recognition from the Soul Maze counts here.")]),
        new(41, "RWL2", 1, 74, 14, 1, 255, new("Nebenbegegnung: Lord Archer", "Optional encounter: Lord Archer"),
            [new("Nicht jeder Burgherr stellt einen Auftrag. Hier zählt, was die Gruppe bei sich hat.", "Not every lord gives you a quest. Here, what your party carries matters."),
             new("Suche auf der unteren Ebene im Südosten. Archer reagiert darauf, ob auch nur eine Figur Gold hat.", "Look in the southeast of the lower level. Archer reacts if even one character has gold."),
             new("Bei (14, 1) triffst du Lord Archer. Wenn du dich unterwirfst, nimmt er vorhandenes Gold. Einer völlig mittellosen Gruppe gibt er stattdessen Gold.", "Meet Lord Archer at (14, 1). If you submit, he takes any gold you have. If the entire party is penniless, he gives you gold instead.")]),
        new(44, "WHITEW", 5, 60, 1, 8, 255, new("Nebenauftrag: Lord Ironfist", "Side quest: Lord Ironfist"),
            [new("In White Wolf kannst du einen Nebenauftrag annehmen oder abgeben.", "In White Wolf you can accept or turn in a side quest."),
             new("Suche den Burgherrn an der Westseite. Ein noch offener Auftrag kann einen neuen blockieren.", "Look for the lord on the west side. Another active quest can block a new one."),
             new("Sprich bei (1, 8) mit Lord Ironfist. Der Mapper markiert den Gesprächsort, nicht den Abschluss.", "Speak with Lord Ironfist at (1, 8). The Mapper marks the meeting place, not completion.")]),
        new(2, "PORTSMIT", 8, 68, 11, 8, 255, new("Das Geheimnis von Portsmith", "The secret of Portsmith"),
            [new("Ironfists Auftrag führt zurück in die Stadt, nicht in das Verlies.", "Ironfist's quest leads back into town, not into the dungeon."),
             new("Die Begegnung liegt östlich der Stadtmitte. Stell dich auf einen Kampf ein.", "The encounter is east of the town center. Prepare for a fight."),
             new("Betritt (11, 8). Der Nebel kann die Männer der Gruppe lähmen; achte auf eine handlungsfähige Aufstellung.", "Enter (11, 8). The mist can paralyze the men in your party; make sure your formation can still act.")]),
        new(10, "CAVE5", 8, 79, 0, 15, 3, new("Okzars Schrein", "The Shrine of Okzar"),
            [new("Inspectrons Auftrag führt unter Dusk.", "Inspectron's quest takes you below Dusk."),
             new("Der Schrein liegt in der Nordwestecke der Höhle.", "The shrine is in the northwest corner of the cavern."),
             new("Schau bei (0, 15) nach Westen. Dort erscheint die Frage, ob du beten möchtest.", "Face west at (0, 15). The game asks whether you want to pray.")]),
        new(16, "AREAA2", 4, 60, 2, 4, 255, new("Südliche Piratenbucht", "Southern pirate cove"),
            [new("Südwestlich in A-2 kannst du eine Piratenbucht absuchen.", "There is a pirate cove to search in southwest A-2."),
             new("Hier passt die Schatzkarte A; für Ironfists Auftrag zählt die Entdeckung der Bucht.", "Treasure map A goes with this cove; finding the cove is the point of Ironfist's quest."),
             new("Untersuche die Bucht bei (2, 4) und bestätige die Suchabfrage.", "Search the cove at (2, 4) and confirm the prompt.")]),
        new(16, "AREAA2", 5, 60, 2, 5, 255, new("Nördliche Piratenbucht", "Northern pirate cove"),
            [new("In A-2 gibt es eine zweite Bucht.", "A-2 has a second pirate cove."),
             new("Die beiden Buchten liegen nebeneinander und gehören zu unterschiedlichen Schatzkarten.", "The coves are next to each other and use different treasure maps."),
             new("Untersuche die Bucht bei (2, 5). Für ihre Beute brauchst du Schatzkarte B.", "Search the cove at (2, 5). Its loot requires treasure map B.")]),
        new(16, "AREAA2", 6, 60, 0, 15, 3, new("Percellas Königspass", "Percella's King's Pass"),
            [new("Für die Audienz bei Alamar brauchst du einen königlichen Pass.", "For an audience with Alamar, look for a pass meant for the king."),
             new("Suche die Druidin Percella ganz im Nordwesten von A-2.", "Find Percella the druid in the far northwest of A-2."),
             new("Schau bei (0, 15) nach Westen. Stimme Percellas Bitte zu und nimm den King's Pass aus der Beute auf.", "Face west at (0, 15). Agree to Percella's request and collect the King's Pass from the treasure.")]),
        new(19, "AREAB1", 3, 61, 13, 5, 48, new("Ruinen im Quivering Forest", "Ruins in the Quivering Forest"),
            [new("In Inspectrons erstem Auftrag sollst du die Ruinen finden.", "Inspectron's first quest is to find the ruins."),
             new("Suche in B-1 südöstlich der Mitte nach einem alten Zaubererversteck.", "Look southeast of center in B-1 for an old wizard's lair."),
             new("Schau bei (13, 5) nach Osten. Die Abfrage bietet den Eintritt in die Ruinen an.", "Face east at (13, 5). The prompt offers entry into the ruins.")]),
        new(20, "AREAB2", 2, 57, 9, 9, 3, new("Festung im Ravens Wood", "Stronghold in Raven's Wood"),
            [new("Ironfists erste Spur führt in B-2 zu einer Treppe, nicht zu einem Stadttor.", "Ironfist's first lead in B-2 takes you to stairs, not a town gate."),
             new("Suche nahe der Mitte von B-2. Ein Hinweis vor Ort nennt Raven's Lair.", "Search near the center of B-2. A nearby clue names Raven's Lair."),
             new("Schau bei (9, 9) nach Westen und betrete die Festung des Kriegers.", "Face west at (9, 9) and enter the Warrior's Stronghold.")]),
        new(21, "AREAB3", 6, 60, 9, 6, 48, new("Blithes Peak", "Blithes Peak"),
            [new("Inspectrons Bericht beginnt mit der Aussicht von einem Gipfel.", "Inspectron's report begins with the view from a peak."),
             new("Der Gipfel liegt in B-3 etwas südöstlich der Mitte.", "The peak is a little southeast of the center of B-3."),
             new("Schau bei (9, 6) nach Osten. Lies die Aussichtsmeldung und melde dich wieder bei Inspectron.", "Face east at (9, 6). Read the view from the peak, then report back to Inspectron.")]),
        new(22, "AREAB4", 0, 59, 8, 7, 255, new("Das Geisterschiff Anarchist", "The ghost ship Anarchist"),
            [new("Ironfists Geisterschiff ist nicht das Wrack der Jolly Raven.", "Ironfist's ghost ship is not the wreck of the Jolly Raven."),
             new("Suche in B-4 nahe der Kartenmitte. Bereite dich auf einen Seekampf vor.", "Search near the center of B-4 and prepare for a battle."),
             new("Die Anarchist begegnet dir bei (8, 7). Für den Auftrag geht es um den Sieg, nicht bloß um das Auftauchen des Schiffs.", "The Anarchist encounter is at (8, 7). The quest calls for victory, not merely sighting the ship.")]),
        new(25, "AREAC3", 1, 61, 6, 14, 255, new("Der verbannte Lord Kilburn", "The exiled Lord Kilburn"),
            [new("Für die Wüste lohnt sich ein Gespräch mit einem verbannten Burgherrn.", "Before exploring the desert, speak to an exiled lord."),
             new("Suche im Norden von C-3 nach Kilburn.", "Look for Kilburn in northern C-3."),
             new("Bei (6, 14) bietet dir Kilburn seine Wüstenkarte an. Nimm sie an. Falls Ironfist dich geschickt hat, melde dich danach wieder bei Ironfist.", "At (6, 14), Kilburn offers his desert map. Accept it, then report back to Ironfist if this is his quest.")]),
        new(27, "AREAD1", 2, 55, 10, 13, 12, new("Handel mit Wüstennomaden", "Trade with desert nomads"),
            [new("Inspectrons Handelsprobe findest du an einem Tauschplatz.", "Inspectron's trade sample comes from a trading post."),
             new("Suche im Nordosten von D-1. Bereite einen entbehrlichen Gegenstand im Rucksack des Gruppenführers vor.", "Search northeastern D-1. Put something expendable in the party leader's pack."),
             new("Schau bei (10, 13) nach Süden. Beim Tausch wird der erste Rucksackgegenstand des Gruppenführers durch Cactus Nectar ersetzt.", "Face south at (10, 13). Trading replaces the first item in the party leader's backpack with Cactus Nectar.")]),
        new(36, "BLACKRN", 5, 62, 7, 4, 255, new("Nebenaufträge: Lord Inspectron", "Side quests: Lord Inspectron"),
            [new("Die Burg Blackridge Nord hat ihre eigene Auftragsreihe.", "Castle Blackridge North has its own quest chain."),
             new("Mit dem Händlerpass gelangst du zu der Audienz im südlichen Bereich der Burg.", "Bring the Merchants Pass to reach the audience in the southern part of the castle."),
             new("Sprich bei (7, 4) mit Lord Inspectron. Im Reiter für Nebenquests kannst du seine Aufträge einzeln nachlesen.", "Speak with Lord Inspectron at (7, 4). Look up his individual orders on the Side quests tab.")]),
        new(37, "BLACKRS", 5, 66, 11, 7, 255, new("Nebenaufträge: Lord Hacker", "Side quests: Lord Hacker"),
            [new("Hacker sammelt bestimmte Zutaten. Halte den verlangten Gegenstand beim Gruppenführer bereit.", "Hacker collects specific ingredients. Keep the requested item with the party leader."),
             new("Mit dem Händlerpass findest du Hacker östlich der Kartenmitte.", "With the Merchants Pass, find Hacker east of the center."),
             new("Sprich bei (11, 7) mit Lord Hacker. Im Reiter für Nebenquests steht seine Reihenfolge.", "Speak with Lord Hacker at (11, 7). The Side quests tab lists his orders in sequence.")]),
        new(40, "RWL1", 3, 70, 6, 11, 255, new("Das Rätsel des Rubins", "The riddle of the ruby"),
            [new("Inspectrons Rubin wartet in der Festung des Kriegers.", "Inspectron's ruby is in the Warrior's Stronghold."),
             new("Gesucht ist etwas Klares, das funkelt und das Licht in Farben aufteilen kann.", "Think of something clear that glitters and can split light into colors."),
             new("Geh auf Ebene 1 zu (6, 11) und antworte CRYSTAL.", "Go to (6, 11) on level 1 and answer CRYSTAL.")]),
        new(45, "DRAGAD", 5, 62, 13, 15, 3, new("Der sagenhafte Brunnen", "The fabled fountain"),
            [new("Inspectrons Brunnen liegt in Dragadune.", "Inspectron's fountain is in Dragadune."),
             new("Suche am nördlichen Rand der Burg. Der Brunnen bietet einen Tausch an.", "Look along the northern edge of the castle. The fountain offers a trade."),
             new("Schau bei (13, 15) nach Westen. Bestätige nur, wenn du dein gesamtes Gold gegen Erfahrung eintauschen möchtest.", "Face west at (13, 15). Accept only if you want to exchange all your gold for experience.")]),
    ];

    internal static Anchor[] ReadVerified(string? folder)
    {
        if (folder == null) return [];
        try
        {
            var mazeInfo = new FileInfo(Path.Combine(folder, "MAZEDATA.DTA"));
            if (!mazeInfo.Exists || mazeInfo.Length != BookOneDosMap.MapLimit * 512) return [];
            var maze = File.ReadAllBytes(mazeInfo.FullName);
            var overlays = new Dictionary<string, byte[]>();
            return All.Where(anchor =>
            {
                if (anchor.Overlay == null) return Match(anchor, maze, []);
                if (!overlays.TryGetValue(anchor.Overlay, out byte[]? overlay))
                {
                    var info = new FileInfo(Path.Combine(folder, anchor.Overlay + ".OVR"));
                    overlay = info.Exists && info.Length is >= 14 and <= 65536 ? File.ReadAllBytes(info.FullName) : [];
                    overlays.Add(anchor.Overlay, overlay);
                }
                return Match(anchor, maze, overlay);
            }).ToArray();
        }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    internal static bool Match(Anchor anchor, ReadOnlySpan<byte> maze, ReadOnlySpan<byte> overlay)
    {
        if (maze.Length != BookOneDosMap.MapLimit * 512) return false;
        int tile = anchor.Y * 16 + anchor.X;
        var states = maze.Slice((anchor.Area - 1) * 512 + 256, 256);
        if ((states[tile] & 0x80) == 0) return false;
        if (anchor.Overlay == null) // Soul Maze: one and only one triggering square.
        {
            for (int i = 0; i < states.Length; i++)
                if (i != tile && (states[i] & 0x80) != 0) return false;
            return true;
        }

        return MatchesOverlay(overlay, anchor.Event, anchor.DirectionTable, tile, anchor.Mask);
    }

    internal static bool MatchesOverlay(ReadOnlySpan<byte> overlay, int eventIndex, int directionTable, int tile, int mask)
    {
        if (overlay.Length < 14 || BinaryPrimitives.ReadUInt16LittleEndian(overlay) != 0xF2 ||
            BinaryPrimitives.ReadUInt16LittleEndian(overlay[2..]) is not (0xF48F or 0xF47C)) return false;
        int start = 14 + BinaryPrimitives.ReadUInt16LittleEndian(overlay[4..]);
        int size = BinaryPrimitives.ReadUInt16LittleEndian(overlay[8..]);
        int position = 51 + eventIndex, direction = directionTable + eventIndex;
        return start + size <= overlay.Length && position < size && direction < size
            && overlay[start + position] == tile && overlay[start + direction] == mask;
    }
}
