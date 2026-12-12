#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    internal static LevelMap WorkshopSampleMap(int columns, Func<int, bool> toolVisible)
    {
        int fixtureRows = (MapCanvas.MapSymbolKinds.Length + columns - 1) / columns;
        var corridor = new DemoPlan(1, 0, 0);
        corridor.Chamber(0, 0, columns - 1, fixtureRows);
        // Fold the hall on narrow drawers, keeping an open turn at alternating ends.
        // Each fixture gets a wall or tile of its own even around the turns.
        for (int y = 0; y < fixtureRows; y++)
        {
            int turn = y % 2 == 0 ? columns - 1 : 0;
            for (int x = 0; x < columns; x++)
            {
                if (x == turn) continue;
                corridor.Map.SavedEdges[corridor.Block(x, y)*4+2] = DungeonEdge.Wall;
                corridor.Map.SavedEdges[corridor.Block(x, y+1)*4] = DungeonEdge.Wall;
            }
        }
        for (int index = 0; index < MapCanvas.MapSymbolKinds.Length; index++)
            PlaceWorkshopFixture(corridor, MapCanvas.MapSymbolKinds[index].Key, index % columns, index / columns);
        for (int index = 0; index < MarkerTools.Length; index++)
        {
            int id = MarkerTools[index].Id;
            if (!toolVisible(id)) continue;
            int x = (int)((index + .5) * columns / MarkerTools.Length);
            int tile = corridor.Block(x, fixtureRows);
            corridor.Map.Notes[tile] = "";
            corridor.Map.Categories[tile] = NoteCategories[id];
        }
        return corridor.Map;
    }

    private static void PlaceWorkshopFixture(DemoPlan corridor, string kind, int x, int y)
    {
        int tile = corridor.Block(x, y);
        var wall = kind switch
        {
            "button" => DungeonWallFeature.DoorButton,
            "lever" => DungeonWallFeature.LeverOn,
            "switch" => DungeonWallFeature.InteractiveObject,
            "keyhole" => DungeonWallFeature.Keyhole,
            "niche" => DungeonWallFeature.Niche,
            "inscription" => DungeonWallFeature.Inscription,
            "grate" => DungeonWallFeature.DrainGrate,
            "stoneportal" => DungeonWallFeature.StonePortal,
            "chest" => DungeonWallFeature.Chest,
            _ => DungeonWallFeature.None
        };
        if (wall != DungeonWallFeature.None)
            corridor.Wall(x, y, 0, wall);
        else if (kind == "door")
            corridor.Door(x, y, 1, open:false);
        else if (kind == "crystal")
            corridor.Map.Markers[tile] = "GrimrockCrystal";
        else
            corridor.Floor(x, y, kind switch
            {
                "stairs" => DungeonTileFeature.StairsUp,
                "plate" => DungeonTileFeature.PressurePlate,
                "pit" => DungeonTileFeature.Pit,
                "teleporter" => DungeonTileFeature.Teleporter,
                "forcewall" => DungeonTileFeature.WallOfForce,
                _ => DungeonTileFeature.None
            });
    }
}

public sealed partial class MapCanvas
{
    internal void CopyWorkshopTerrain(MapCanvas source)
    {
        Theme = source.Theme;
        SetWallPattern(source.wallPattern, source.manualWallPattern);
        SetFloorPattern(source.floorPattern);
    }
}
