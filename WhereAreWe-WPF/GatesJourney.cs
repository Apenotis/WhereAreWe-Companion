#nullable enable
namespace WhereAreWe.Wpf;

// Independently written route. Cross-referenced against the original NWC
// maps/clue book, original DOS events and Eric VanHeest's MIT MM2 quest index.
internal static class GatesJourney
{
    internal record Chapter(string Id, string TitleDe, string TitleEn, string De, string En);
    internal static readonly Chapter[] MainRoute =
    [
        new("start", "1. In Middlegate loslegen", "1. Start in Middlegate",
            "Stelle die Gruppe im Gasthaus zusammen. Gene Eric kann Licht sprechen; der Südabstieg bei (8,0) führt in die Höhle. Speichere beim Wirt nach anstrengenden Ausflügen. Nordons Kelch, Nordonnas vermisste Söldner und der Castle Key sind lohnende frühe Ziele; der grüne Arenaschlüssel ist kein Burgpass.",
            "Assemble the party at the inn. Gene Eric can cast Light; the southern stair at (8,0) reaches the cavern. Sign in at the inn after a hard excursion. Nordon's goblet, Nordonna's missing hirelings and the Castle Key are useful early goals; the green arena key does not open castles."),
        new("farview", "2. Die Gruppe auf den Hauptauftrag vorbereiten", "2. Prepare for the main quest",
            "Lerne in Tundara bei (2,14) mit mindestens einer Figur Crusader. Reise zu den Juroren am Mount Farview (D-2, 7,0). Sie geben den Klassen unterschiedliche Aufgaben. Erledige den jeweiligen Auftrag mit dem richtigen Klassenaufgebot und kehre zur Anerkennung zu den Juroren zurück. Fortschritt einer einzelnen Klasse ersetzt nicht die Aufträge der übrigen Hauptfiguren.",
            "Teach at least one character Crusader in Tundara at (2,14). Find the Jurors of Mount Farview in D-2 at (7,0). They set different tasks by class. Complete each applicable task with the right class lineup and return to the Jurors for credit. One class's promotion does not clear the other core characters' tasks."),
        new("promotion", "3. Die Klassenaufträge auseinanderhalten", "3. Keep the class quests straight",
            "Ritter: Dread Knight. Paladin: Frost Dragon. Bogenschütze: Baron Wilfrey. Kleriker: bei Gwyndon beginnen, Coraks Seele und den Admit 8 Pass beschaffen und die Seele zu seinem Sarg bringen. Zauberer: Ybmug und Yekop befreien; Reglerpaare 23/46 bzw. 64/32. Barbar: Brutal Bruno; Ninja: Dawn. Ein Räuber begleitet eine andere Klasse bei ihrem Auftrag. Prüfe die genauen Ziele und Klassenregeln im Gespräch mit den Juroren; bring für Soloabschnitte nicht einfach die ganze gemischte Gruppe mit.",
            "Knight: Dread Knight. Paladin: Frost Dragon. Archer: Baron Wilfrey. Cleric: start with Gwyndon, secure Corak's soul and an Admit 8 Pass, and bring the soul to his coffin. Sorcerer: free Ybmug and Yekop using settings 23/46 and 64/32, respectively. Barbarian: Brutal Bruno; Ninja: Dawn. A Robber accompanies another class on its quest. Check the Jurors' exact conditions; do not bring a mixed party to a solo segment."),
        new("crown", "4. Zutritt zum Palast", "4. Earn access to the palace",
            "Gewinne die Black Ticket Triple Crown: je einen schwarzen Wettkampf in Middlegates Arena, Atlantiums Colosseum und Sandsobars Monster Bowl. Hol den schwarzen Schlüssel und befreie den Bishop of Black Battle im Luxus Palace Royale (14,14). Mit den bestätigten Klassenaufträgen erreichst du Queen Lamanda im Thronsaal (8,13).",
            "Win the Black Ticket Triple Crown: a black-ticket bout at Middlegate's Arena, Atlantium's Colosseum and Sandsobar's Monster Bowl. Get the Black Key and free the Bishop of Black Battle in Luxus Palace Royale at (14,14). With the class quests credited, visit Queen Lamanda in the throne room at (8,13)."),
        new("peabody", "5. Peabodys Auftrag und Zeitreise", "5. Peabody's task and time travel",
            "Sprich mit Lord Peabody in Castle Pinehurst (4,3). Suche Sherman bei den Amazonen in B-4. Rekrutiere ihn im Gasthaus, in das er nach der Rettung geht, und bring ihn persönlich zu Peabody zurück. Erst dann nutzt du die Wayback Machine. In die Jahre 800–899 reisen und in C-2 bei (14,8) Castle Xabran aufsuchen. Notiere dir, wie du zurückkehrst.",
            "Speak to Lord Peabody in Castle Pinehurst at (4,3). Find Sherman at the Amazon encounter in B-4. Recruit him at the inn he goes to after the rescue, then bring him back to Peabody in person. That grants use of the Wayback Machine. Travel to the 800s and visit Castle Xabran in C-2 at (14,8). Make a note of your way back."),
        new("elements", "6. Der Weg durch die vier Elemente", "6. Through the four elements",
            "Hole in Castle Xabran die vier Discs: Feuer (6,14), Wasser (15,0), Luft (15,15), Erde (6,2). Für jedes Ebenentor brauchst du die passende Vorbereitung: Transmutation schützt beim Eingang, die zum Element passende Disc gehört zu dieser Route. Suche jeweils die Talon als Gegenstand, verlass die Ebene und prüfe das Inventar. Namen und Zauberkosten stehen im Zauberlexikon.",
            "Collect the four discs in Castle Xabran: Fire (6,14), Water (15,0), Air (15,15), Earth (6,2). Prepare for each plane with its own transmutation spell and the matching disc. Seek the corresponding talon as an item, exit the plane and check your inventory. Find spell names and costs in the spell catalog."),
        new("kalohn", "7. Die Geschichte von CRON ändern", "7. Change CRON's history",
            "Mit den vier Talons holst du den Element Orb in Dawn’s Mist Cavern (D-4). Plane den Rückweg vor dem Betreten der Antimagie-Zone. Reise mit dem Orb in die Jahre 800–899, suche Kalohn in C-4 bei (14,5) und übergib ihm den Orb. Dann zurück in die Gegenwart und erneut zum Thron im Luxus Palace Royale. Folge Kalohns neuem Auftrag nach Square Lake.",
            "With all four talons, recover the Element Orb in Dawn's Mist Cavern (D-4). Plan your return before entering the anti-magic area. Take the Orb to the 800s and hand it to Kalohn in C-4 at (14,5). Return to the present and revisit the throne at Luxus Palace Royale. Follow Kalohn's new assignment to Square Lake."),
        new("final", "8. Finale: Square Lake", "8. Finale: Square Lake",
            "Überquere den See in C-2 und suche den Höhleneingang bei (10,7). Folge dem gewundenen Gang. Am Schild „This is IT!“ bei (15,15) weiter nach Osten gehen: Der Gang führt über den Kartenrand zum Schlussfeld (0,15). Starte dort den Kampf mit A und besiege Sheltem und die vier Elementare. Gib im Kontrollraum das Passwort aus Kalohns Auftrag als wafe (klein, ohne Leerzeichen) ein. Danach läuft der Timer. Das Spiel zeigt das gesuchte Wort; trage unter Code seine verschlüsselte Form ein, mit großem Anfangsbuchstaben und sonst klein. Der genaue Buchstabenhinweis steht unter Gebietshinweise.",
            "Cross the lake in C-2 and find the cavern entrance at (10,7). Follow the winding passage. At the sign that says 'This is IT!' at (15,15), keep walking east: the passage wraps to the final square (0,15). Press A to fight Sheltem and the four elementals. At the control room, enter Kalohn's password as wafe (lowercase, no spaces). The timer then starts. The game displays the target word; enter its encoded form under Code, capitalizing only the first letter. See Area hints for the exact letter positions.")
    ];

    internal static int SquareLakeCaveArea => Enumerable.Range(1, GatesDosMap.AreaCount)
        .Single(id => GatesAreaNames.ForLevel(id, true)?.Contains("Square Lake", StringComparison.OrdinalIgnoreCase) == true);

    internal static GatesGuideWindow.Hint[] AdditionalHints() =>
    [
        new(3, -1, "Eine Voraussetzung für spätere Aufträge", "A requirement for later quests",
            "Nicht alles ist eine Frage der Stufe.", "Levels are not the only requirement.",
            "Lerne Crusader in Tundara bei (2,14), damit die Gruppe die Burgherren und den Hof um Aufträge bitten kann.",
            "Learn Crusader in Tundara at (2,14) so the party can take key assignments from the lords and court.",
            "Suche in Tundara nach einer erlernbaren Fertigkeit.", "Look for a learnable skill in Tundara."),
        new(12, -1, "Spätes Ziel am See", "Late-game destination by the lake",
            "Der See ist nicht nur ein Hindernis.", "The lake is more than an obstacle.",
            "Nimm Kalohns Auftrag an und erreiche in C-2 den Höhleneingang bei (10,7). Walk on Water kann beim Überqueren helfen.",
            "Take Kalohn's assignment and reach the cave entrance in C-2 at (10,7). Walk on Water can help with the crossing.",
            "Bereite vor dem Aufbruch vom Ufer eine Überquerungsmöglichkeit vor.", "Arrange a way across before leaving the shore."),
        new(SquareLakeCaveArea, -1, "Letztes Rätsel", "Last riddle",
            "Lies erst, bevor du tippst. Es gibt keine universelle Buchstabenfolge für jede Partie.",
            "Read before typing. There is no single encoded string for every run.",
            "Unter Answer steht Preamble. Zähle im verschlüsselten Absatz ab 1, ohne Satzzeichen: Zeile 1: Wort 3 Buchstabe 1, Wort 5 Buchstabe 3, Wort 1 Buchstabe 2; Zeile 2: Wort 2 Buchstabe 1, Wort 3 Buchstabe 1, Wort 6 Buchstabe 5; zurück zu Zeile 1: Wort 3 Buchstabe 5 und Wort 1 Buchstabe 2. Tippe die acht Zeichen in dieser Reihenfolge, nur das erste groß.",
            "The Answer field reads Preamble. In the encoded paragraph, count from 1 and ignore punctuation: line 1, word 3 letter 1, word 5 letter 3, word 1 letter 2; line 2, word 2 letter 1, word 3 letter 1, word 6 letter 5; back on line 1, word 3 letter 5 and word 1 letter 2. Type those eight characters in order, capitalizing only the first.",
            "Unter Answer steht das Lösungswort. Unter Code gehört nicht dasselbe Wort, sondern seine verschlüsselte Schreibweise.", "Answer shows the plain word. Code needs its encoded spelling, not the plain word again.")
    ];
}
