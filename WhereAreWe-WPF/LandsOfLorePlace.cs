#nullable enable
namespace WhereAreWe.Wpf;

internal enum LandsOfLorePlaceKind { Person, Fountain, Merchant, RegionExit, Landmark, SpinSquare, SecretPassage }

internal sealed record LandsOfLorePlace(int DiscoveryTile,int LabelTile,LandsOfLorePlaceKind Kind,string? German,string? English,int NativeIcon=-1, int ApproachFace=-1)
{
    // Named services, people and quest rooms identified in the GOG CD automap.
    // Secret destinations, script flags and existing clue icons are excluded.
    internal static readonly HashSet<int> KnownNameIds=
    [
        0x41d0,0x41d1,0x41d2,0x41d3,0x41d4,0x41da,0x41db,0x41dc,0x41dd,
        0x41e0,0x41e2,0x41e3,0x41e5,0x41e6,0x41e7,0x41e8,0x41ea,0x41ef,
        0x41f3,0x41f4,0x41f5,0x41f6,0x41f8,0x41f9,0x41fa,0x41fb,0x4205,0x4206,
        0x41d5,0x41d6,0x41d7,0x41d8,0x41d9,0x41de,0x41e1,0x41e4,0x41f1,0x41f2,0x41ff,0x4200,0x4201,0x42d1,
        0x41df,0x41e9,0x41ed,0x41ee,0x41fc,0x41fd,0x41fe,0x4204
    ];

    internal static LandsOfLorePlaceKind Classify(int label) => label switch
    {
        0x41d0 => LandsOfLorePlaceKind.Fountain,
        // Victor, Nathaniel, Buck, the fletcher, the blacksmith and Sadie.
        0x41d3 or 0x41d4 or 0x41dc or 0x41e5 or 0x41e8 or 0x41f8 => LandsOfLorePlaceKind.Merchant,
        // Native named exits, not walls, switches or secret/script indicators.
        0x41d5 or 0x41d6 or 0x41d7 or 0x41d8 or 0x41d9 or 0x41de or 0x41e1 or 0x41e4
            or 0x41f1 or 0x41f2 or 0x41ff or 0x4200 or 0x4201 or 0x42d1 => LandsOfLorePlaceKind.RegionExit,
        0x41df or 0x41e9 or 0x41ed or 0x41ee or 0x41fc or 0x41fd or 0x41fe or 0x4204
            => LandsOfLorePlaceKind.Landmark,
        _ => LandsOfLorePlaceKind.Person
    };

    internal int? VisibleTile(IReadOnlySet<int> visited) =>
        !visited.Contains(DiscoveryTile) ? null : visited.Contains(LabelTile) ? LabelTile : DiscoveryTile;

    internal string? Name(bool english) => english ? English??German : German??English;
}
