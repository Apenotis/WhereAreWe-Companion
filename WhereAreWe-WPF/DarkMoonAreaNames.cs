#nullable enable
namespace WhereAreWe.Wpf;

internal static class DarkMoonAreaNames
{
    // Area order cross-checked against the EOB II automap in ScummVM 2026.4.
    // These are only display labels; they do not reveal or create a level.
    private static readonly (string German, string English)[] Names =
    [
        ("Katakomben I", "Catacombs I"), ("Katakomben II", "Catacombs II"), ("Katakomben III", "Catacombs III"),
        ("Wald", "Forest"), ("Tempel Darkmoon", "Darkmoon Temple"), ("Tempelquartiere", "Temple Mezzanine"),
        ("Silberturm I", "Silver Tower I"), ("Silberturm II", "Silver Tower II"), ("Silberturm III", "Silver Tower III"),
        ("Azurturm I", "Azure Tower I"), ("Azurturm II", "Azure Tower II"), ("Azurturm III", "Azure Tower III"),
        ("Azurturm IV", "Azure Tower IV"), ("Azurturm V", "Azure Tower V"),
        ("Purpurturm I", "Crimson Tower I"), ("Purpurturm II", "Crimson Tower II")
    ];

    internal static string? ForLevel(int level, bool english) =>
        level >= 1 && level <= Names.Length
            ? (english ? Names[level - 1].English : Names[level - 1].German)
            : null;
}
