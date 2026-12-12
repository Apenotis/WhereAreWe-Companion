namespace WhereAreWe.EyeOfTheBeholder;

/// <summary>Public exits corroborated in both GOG scripts and ScummVM's automap.</summary>
internal static class DarkMoonPublicExits
{
    internal const int Forest = 4;
    internal const int TempleEntrance = 335;
    internal const int Temple = 5;
    internal const int ForestExit = 303;

    internal static bool IsVerifiedTransition(DungeonPosition source, DungeonPosition target) =>
        (source.Level, source.Block, target.Level, target.Block) is
            (Forest, TempleEntrance, Temple, 302) or (Temple, ForestExit, Forest, 336 or 367);
}
