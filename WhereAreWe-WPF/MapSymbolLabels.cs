#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class MapSymbolLabels
{
    internal static string Floor(DungeonTileFeature feature, bool english) => feature switch
    {
        DungeonTileFeature.StairsUp => english ? "Stairs up" : "Treppe nach oben",
        DungeonTileFeature.StairsDown => english ? "Stairs down" : "Treppe nach unten",
        DungeonTileFeature.PressurePlate => english ? "Pressure plate" : "Druckplatte",
        DungeonTileFeature.Pit => english ? "Pit" : "Fallgrube",
        DungeonTileFeature.Teleporter => english ? "Teleporter" : "Teleporter",
        DungeonTileFeature.IllusionWall => english ? "Illusory wall" : "Illusionswand",
        DungeonTileFeature.WallOfForce => english ? "Wall of force" : "Kraftwand",
        DungeonTileFeature.Hint => english ? "Clue" : "Hinweis",
        DungeonTileFeature.CenterSwitch => english ? "Freestanding switch" : "Freistehender Schalter",
        DungeonTileFeature.AreaExit => english ? "Area exit" : "Gebietsübergang",
        DungeonTileFeature.BreakableObject or DungeonTileFeature.BreakableBarrierHorizontal or
            DungeonTileFeature.BreakableBarrierVertical => english ? "Breakable obstacle" : "Zerbrechliches Hindernis",
        _ => ""
    };

    internal static string Wall(DungeonWallFeature feature, bool english) => feature switch
    {
        DungeonWallFeature.PullChain => english ? "Pull chain" : "Zugkette",
        DungeonWallFeature.DoorButton => english ? "Door button" : "Türknopf",
        DungeonWallFeature.WallButton => english ? "Wall button" : "Wandknopf",
        DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff or DungeonWallFeature.Lever => english ? "Lever" : "Hebel",
        DungeonWallFeature.InteractiveObject => english ? "Wall object" : "Wandobjekt",
        DungeonWallFeature.Inscription => english ? "Inscription" : "Inschrift",
        DungeonWallFeature.DrainGrate => english ? "Drain grate" : "Abflussrost",
        DungeonWallFeature.Keyhole => english ? "Keyhole" : "Schlüsselloch",
        DungeonWallFeature.StarForgeDoubleLock => english ? "Double-bearded key lock" : "Schloss für Doppelbartschlüssel",
        DungeonWallFeature.StonePortal => english ? "Stone portal" : "Steinportal",
        DungeonWallFeature.Niche => english ? "Wall niche" : "Wandnische",
        DungeonWallFeature.Chest => english ? "Chest" : "Truhe",
        DungeonWallFeature.SecretDoorSpoiler => english ? "Hidden door (spoiler)" : "Verborgene Tür (Spoiler)",
        _ => ""
    };
}
