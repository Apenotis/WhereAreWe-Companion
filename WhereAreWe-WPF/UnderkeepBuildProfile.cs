#nullable enable
namespace WhereAreWe.Wpf;

internal sealed record UnderkeepBuildProfile(int SteamBuild, string Sha256, int MapStateRva,
    int LevelNameRva, int FogStateRva, int FogEntrySize)
{
    private static readonly UnderkeepBuildProfile[] Profiles =
    [
        new(SteamBuild: 26770834,
            Sha256: "556F696519DB3A948F1EF1F37E4FDC23293C330D00D93399380DD2C3606055BA",
            MapStateRva: 0x43F630, LevelNameRva: 0x43F558, FogStateRva: 0x43F610, FogEntrySize: 20),
        new(SteamBuild: 27294428,
            Sha256: "97D0124CDC079FC206D439935941A959C75AE29FCAD4482ABE759CA7F1DDBC15",
            MapStateRva: 0x441718, LevelNameRva: 0x441640, FogStateRva: 0x4416F8, FogEntrySize: 20)
    ];

    internal static UnderkeepBuildProfile? Find(string sha256) =>
        Array.Find(Profiles, profile => string.Equals(profile.Sha256, sha256, StringComparison.OrdinalIgnoreCase));

    internal bool FitsModule(int moduleSize, int mapStateSize, int levelNameSize, int fogStateSize) =>
        FitsInModule(MapStateRva, mapStateSize, moduleSize) && FitsInModule(LevelNameRva, levelNameSize, moduleSize)
        && FitsInModule(FogStateRva, fogStateSize, moduleSize) && FogEntrySize is >= 8 and <= 256;

    private static bool FitsInModule(int rva, int size, int moduleSize) =>
        rva >= 0 && (long)rva + size <= moduleSize;
}
