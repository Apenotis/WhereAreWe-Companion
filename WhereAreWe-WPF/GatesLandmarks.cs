#nullable enable
namespace WhereAreWe.Wpf;

internal static class GatesLandmarks
{
    // Five native inns were matched at sign-in in the GOG DOS engine.
    // The other public Middlegate services are on NWC's printed town map.
    private static LandsOfLorePlace Place(int x, int y, LandsOfLorePlaceKind kind, string de, string en)
    {
        int tile = (15-y)*32+x;
        return new(tile, tile, kind, de, en);
    }

    private static readonly LandsOfLorePlace[][] Towns =
    [
        [
            Place(7,3,LandsOfLorePlaceKind.Landmark,"Gasthaus von Middlegate","Middlegate Inn"),
            Place(4,4,LandsOfLorePlaceKind.Merchant,"S. J. Schmied","S. J. Blacksmith"),
            Place(4,6,LandsOfLorePlaceKind.Merchant,"Taverne Slaughtered Lamb","Slaughtered Lamb Tavern"),
            Place(7,7,LandsOfLorePlaceKind.Landmark,"Gateway-Tempel","Gateway Temple"),
            Place(10,7,LandsOfLorePlaceKind.Landmark,"Turkovs Übungsplatz","Turkov's Training Grounds")
        ],
        [ Place(9,13,LandsOfLorePlaceKind.Landmark,"Gasthaus von Atlantium","Carriage Inn") ],
        [ Place(7,11,LandsOfLorePlaceKind.Landmark,"Gasthaus von Tundara","Tundaran Arms Inn") ],
        [ Place(7,0,LandsOfLorePlaceKind.Landmark,"Hotel Four (Vulcania)","Hotel Four (Vulcania)") ],
        [ Place(3,10,LandsOfLorePlaceKind.Landmark,"Stundenglas-Gasthaus","Hourglass Inn") ]
    ];

    internal static LandsOfLorePlace[] At(int area) =>
        area is >= 1 and <= 5 ? Towns[area-1] : [];
}
