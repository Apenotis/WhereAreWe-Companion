#nullable enable
namespace WhereAreWe.Wpf;

// The zero-based MM2Map order comes from Eric VanHeest's MIT-licensed WhereAreWe.
// Companion level IDs are one-based; surface regions do not form one contiguous range.
internal static class GatesAreaNames
{
    internal static string? ForLevel(int level, bool english) => level switch
    {
        >= 1 and <= 5 => Towns[level - 1],
        >= 6 and <= 17 => Surface(Sectors[level - 6], english),
        >= 18 and <= 22 => english ? $"Cavern under {Towns[level - 18]}" : $"Höhle unter {Towns[level - 18]}",
        >= 23 and <= 33 => Name(Caverns[level - 23], english),
        >= 34 and <= 41 => Surface(Sectors[level - 22], english),
        >= 42 and <= 45 => Name(Planes[level - 42], english),
        >= 46 and <= 53 => $"{Name(Castles[(level - 46) / 2], english)} · {(english ? "Basement" : "Untergeschoss")} {(level - 46) % 2 + 1}",
        54 => english ? "Castle of Evil" : "Burg des Bösen",
        55 => english ? "Castle of Good" : "Burg des Guten",
        >= 56 and <= 59 => Name(Castles[level - 56], english),
        60 => english ? "Castle Xabran" : "Burg Xabran",
        _ => null
    };

    private static string Surface(string sector, bool english) => english ? $"{sector} · Surface" : $"{sector} · Oberwelt";
    private static string Name((string De, string En) pair, bool english) => english ? pair.En : pair.De;

    private static readonly string[] Towns = ["Middlegate", "Atlantium", "Tundara", "Vulcania", "Sandsobar"];

    private static readonly string[] Sectors =
    [
        "A-1", "B-1", "C-1", "D-1", "A-2", "B-2", "C-2", "A-3", "B-3", "C-3", "A-4", "B-4",
        "E-1", "D-2", "E-2", "D-3", "E-3", "C-4", "D-4", "E-4"
    ];

    private static readonly (string De, string En)[] Caverns =
    [
        ("Coraks Höhle", "Corak's Cave"),
        ("Höhle am Square Lake", "Square Lake Cave"),
        ("Eishöhle", "Ice Cavern"),
        ("Sarakins Mine", "Sarakin's Mine"),
        ("Murrays Höhle", "Murray's Cave"),
        ("Druidenhöhle", "Druid's Cave"),
        ("Höhle im Verbotenen Wald", "Forbidden Forest Cavern"),
        ("Reich des Drachen", "Dragon's Dominion"),
        ("Dawns Höhle", "Dawn's Cavern"),
        ("Höhle des Edelsteinschleifers", "Gemmaker's Cave"),
        ("Höhle der Nomadenschlucht", "Nomadic Rift Cave")
    ];

    private static readonly (string De, string En)[] Planes =
    [
        ("Ebene der Luft", "Plane of Air"),
        ("Ebene des Feuers", "Plane of Fire"),
        ("Ebene der Erde", "Plane of Earth"),
        ("Ebene des Wassers", "Plane of Water")
    ];

    private static readonly (string De, string En)[] Castles =
    [
        ("Burg Hillstone", "Castle Hillstone"),
        ("Burg Woodhaven", "Castle Woodhaven"),
        ("Burg Pinehurst", "Castle Pinehurst"),
        ("Great Luxus Palace Royale", "Great Luxus Palace Royale")
    ];
}
