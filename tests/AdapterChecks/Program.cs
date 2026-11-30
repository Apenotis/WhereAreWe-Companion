using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

const string underkeepHash = "556F696519DB3A948F1EF1F37E4FDC23293C330D00D93399380DD2C3606055BA";
var profile = UnderkeepBuildProfile.Find(underkeepHash.ToLowerInvariant());
Require(profile is { SteamBuild: 26770834, MapStateRva: 0x43F630, LevelNameRva: 0x43F558,
    FogStateRva: 0x43F610, FogEntrySize: 20 }, "The validated Underkeep build must retain its layout.");
Require(UnderkeepBuildProfile.Find(new string('0', 64)) == null, "Unknown builds must not select a live profile.");
Require(profile!.FitsModule(0x43F630 + 28, 28, 12, 16), "The verified profile must fit its module.");
Require(!profile.FitsModule(0x43F630 + 27, 28, 12, 16), "All profiled reads must fit inside the module.");
Require(!(profile with { FogEntrySize = 4 }).FitsModule(0x43F630 + 28, 28, 12, 16),
    "A fog entry must contain two coordinates.");
Console.WriteLine("PASS Underkeep build selection and profile bounds.");

double nearScale = MapCanvas.FitTileSize(800, 560, 40, 40, detail: true);
Require(nearScale == 40 && nearScale == MapCanvas.FitTileSize(800, 560, 80, 100, detail: true),
    "Discovering remote areas must not shrink the close view.");
Require(MapCanvas.FitTileSize(800, 560, 80, 100, detail: false) == 5.6,
    "Fit must still display the entire discovered map.");
Console.WriteLine("PASS stable Underkeep close view and full map fit.");

var map = new LevelMap { Underkeep = true, CustomWidth = 3, CustomHeight = 3 };
map.Tiles.UnionWith([1, 4, 7]);

var layout = new Dictionary<object, object>
{
    ["tiles"] = new Dictionary<object, object>
    {
        [0] = Tile(1, 0, "mine_wall"),
        [1] = Tile(1, 2, "mine_wall_brace")
    },
    ["entities"] = new Dictionary<object, object>
    {
        [0] = Door(0)
    }
};

UnderkeepSave.ApplyLayout(layout, ["mine_wall", "mine_wall_brace"], new(), map, Block, default);
Require(map.Tiles.SetEquals([4]), "Solid wall fields must not be displayed as explored floor.");
Require(map.Edge(4, 0) == DungeonEdge.Wall && map.Edge(4, 2) == DungeonEdge.Wall,
    "The doorway must have both wall flanks.");
Require(map.Markers[4] == "UnderkeepDoorClosed", "Closed doors must have a closed marker.");
Require(map.UnderkeepDoorDirections[4] == DungeonFacing.East, "Door orientation must come from the layout.");

var savedLevel = new Dictionary<object, object>
{
    ["entities"] = new Dictionary<object, object> { [0] = Door(1) }
};
UnderkeepSave.ApplyLayout(layout, ["mine_wall", "mine_wall_brace"], savedLevel, map, Block, default);
Require(map.Markers[4] == "UnderkeepDoorOpen", "The saved state must override the layout state.");

Console.WriteLine("PASS Underkeep wall geometry, door orientation and saved door states.");

static int Block((int X, int Y) point) => point.Y * 3 + point.X;

static Dictionary<object, object> Tile(int x, int y, string name) =>
    new() { ["x"] = x, ["y"] = y, ["def"] = name };

static Dictionary<object, object> Door(int state)
{
    var door = Tile(1, 1, "mine_door");
    door["dir"] = 1;
    door["state"] = new Dictionary<object, object> { ["mtile_state"] = state };
    return door;
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
