#nullable enable
namespace WhereAreWe.Wpf;

// Order checked against the three lord audiences in the English GOG overlays
// WHITEW, BLACKRN and BLACKRS. These are instructions, not live quest states.
internal static class BookOneLordQuests
{
    internal sealed record Chain(string Lord, int Area, BookOneGuide.Text[] Orders);

    internal static readonly Chain[] All =
    [
        new("Lord Ironfist", 44,
        [
            new("Finde die Festung im Ravens Wood. Das Auffinden und das spätere Besiegen sind zwei Aufträge.",
                "Locate the stronghold in Raven's Wood. Locating and defeating it are separate quests."),
            new("Suche den verbannten Lord Kilburn in C-3. Nimm seine Wüstenkarte an und melde dich wieder bei Ironfist.",
                "Meet the exiled Lord Kilburn in C-3. Accept his desert map and report back to Ironfist."),
            new("Entdecke das Geheimnis von Portsmith. Ein Gebietshinweis warnt vor der Begegnung.",
                "Discover Portsmith's secret. The area hints warn you about the encounter."),
            new("Suche eine der Piratenbuchten in A-2 ab. Bring die passende Schatzkarte, wenn du auch die Beute suchst.",
                "Search one of the pirate coves in A-2. Bring the matching treasure map if you are after the loot as well."),
            new("Finde das Wrack der Jolly Raven, nicht das Geisterschiff.",
                "Find the wreck of the Jolly Raven, not the ghost ship."),
            new("Besiege die Anarchist, das Geisterschiff der Piraten.",
                "Defeat the Anarchist, the pirate ghost ship."),
            new("Kehre für den letzten Auftrag zur Festung im Ravens Wood zurück und besiege sie.",
                "Return to the stronghold in Raven's Wood and defeat it for the final quest.")
        ]),
        new("Lord Inspectron", 36,
        [
            new("Finde die alten Ruinen im Quivering Forest.",
                "Find the ancient ruins in the Quivering Forest."),
            new("Besuche Blithes Peak und erstatte anschließend Bericht.",
                "Visit Blithes Peak and then report back."),
            new("Bring Inspectron eine Probe der Handelsware aus der Wüste. Kilburns Karte hilft dir bei der Orientierung.",
                "Bring Inspectron a sample of the desert people's trade goods. Kilburn's map helps you navigate."),
            new("Suche Okzars Schrein in den Höhlen unter Dusk.",
                "Find the Shrine of Okzar in the caverns under Dusk."),
            new("Suche den sagenhaften Brunnen in Dragadune.",
                "Find Dragadune's fabled fountain."),
            new("Löse das Rätsel des Rubins.",
                "Solve the riddle of the ruby."),
            new("Besiege die Festung im Enchanted Forest. Sie ist nicht Ironfists Ziel im Ravens Wood.",
                "Defeat the stronghold in the Enchanted Forest. It is not Ironfist's target in Raven's Wood.")
        ]),
        new("Lord Hacker", 37,
        [
            new("Bring Knoblauch (Garlic).", "Bring garlic."),
            new("Bring Eisenhut (Wolfsbane).", "Bring wolfsbane."),
            new("Bring Tollkirsche (Belladonna).", "Bring belladonna."),
            new("Bring den Kopf einer Medusa (Medusa Head).", "Bring a medusa's head."),
            new("Bring das Auge eines Wyvern (Wyvern Eye).", "Bring a wyvern's eye."),
            new("Bring einen Drachenzahn (Dragon's Tooth).", "Bring a dragon's tooth."),
            new("Bring den Ring of Okrim. Gib Hacker danach nicht ohne Vorbereitung den Anlass für einen weiteren Auftrag.",
                "Bring the Ring of Okrim. After that, don't ask Hacker for another quest unless you are prepared.")
        ])
    ];
}
