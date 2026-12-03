#nullable enable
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

MarkerPaletteChecks.Run();

VerifyClassicReload();
Console.WriteLine("PASS classic same-save and different-save rollback, notes and archive, sector scope and AESOP fallback.");

static void VerifyClassicReload()
{
    static DungeonPosition Party(int level, int tile, int limit = DungeonPosition.LevelCount, int grid = 1024)
    {
        Require(DungeonPosition.TryDecode(level, tile, 0, out var result, limit, grid), "valid test position");
        return result;
    }

    static DungeonGeometry Snapshot(params int[] visited)
    {
        var data = new byte[DungeonGeometry.BlockDataSize];
        foreach (int block in visited)
            data[block * 12 + 8] = 2;
        return new DungeonGeometry(data, new byte[DungeonGeometry.WallFlagCount]);
    }

    var tracked = new LevelMap { Level = 1 };
    MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 11), Snapshot(10), true, out _);
    Require(MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 12), Snapshot(10), true, out bool rewound, 11)
        && !rewound && tracked.Tiles.SetEquals([10, 12]), "Unflagged party movement must not fake a save reload.");
    Require(!MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 12), Snapshot(10), true, out _),
        "Identical snapshots must not request redraw.");

    const int world = XeenSession.CloudsideSurface;
    const int area = XeenSession.SurfaceWidth * XeenSession.SurfaceHeight;
    int first(int cell) => XeenSession.SurfaceBlock(1, cell);
    int second(int cell) => XeenSession.SurfaceBlock(2, cell);
    var exterior = new LevelMap { Level = world };
    DungeonGeometry Surface(params int[] tiles) => new(new byte[DungeonGeometry.BlockDataSize],
        new byte[DungeonGeometry.WallFlagCount]) { SurfaceVisited = new(tiles) };
    MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, first(0), world, area), Surface(first(0), first(1)), true, out _);
    MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, second(0), world, area), Surface(second(0), second(1)), true, out _);
    Require(MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, first(0), world, area), Surface(first(0)), true, out rewound)
        && rewound && exterior.Tiles.SetEquals([first(0), second(0), second(1)]),
        "An older snapshot replaces only its visible overworld sector and keeps separately observed sectors.");

    var aesop = new LevelMap { Level = 1 };
    aesop.Tiles.Add(100);
    MainWindow.ApplyClassicVisitSnapshot(aesop, Party(1, 101), Snapshot(), false, out rewound);
    Require(!rewound && aesop.Tiles.SetEquals([100, 101]), "Position-only adapters must not erase exploration.");

    Exception? failure = null;
    var ui = new Thread(() =>
    {
        string profile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mapper-reload-{Guid.NewGuid():N}.json");
        try
        {
            System.IO.File.WriteAllText(profile, """
                {"Maps":{"1":{"Width":32,"Tiles":[8,18],"Edges":{"72":1}}},"Notes":{"1:18":"remain after reload"}}
                """);
            var window = new MainWindow(profile);
            var view = (MapCanvas)window.FindName("Overview");
            window.ApplyClassicLiveSample(Party(1, 8), Snapshot(8, 9));
            Require(view.Map?.Tiles.SetEquals([8, 9]) == true, "Historical tiles must not leak into current live view.");
            window.ApplyClassicLiveSample(Party(1, 18), Snapshot(8, 9, 18));
            Require(view.Map?.VisibleNoteBlocks().Contains(18) == true, "Newly explored notes should become visible.");
            window.ApplyClassicLiveSample(Party(2, 20), Snapshot(20, 21));
            window.ApplyClassicLiveSample(Party(1, 18), Snapshot(8, 9, 18));
            window.ApplyClassicLiveSample(Party(1, 8), Snapshot(8, 9));
            Require(view.Map?.Tiles.SetEquals([8, 9]) == true, "Reloading the same save must hide unsaved tiles.");
            Require(view.Map?.Notes.GetValueOrDefault(18) == "remain after reload"
                && !view.Map.VisibleNoteBlocks().Contains(18), "A hidden note is preserved without spoiling the live map.");
            var levels = (System.Windows.Controls.ComboBox)window.FindName("Levels");
            levels.SelectedIndex = 2;
            Require(view.Map == null, "After verified rollback, manually selecting an unsampled level must not spoil it.");
            window.ApplyClassicLiveSample(Party(2, 20), Snapshot(20));
            Require(view.Map?.Tiles.SetEquals([20]) == true, "Resampled levels become visible with only current discoveries.");
            levels.SelectedIndex = 0;
            window.ApplyClassicLiveSample(Party(1, 12), Snapshot(12, 13));
            Require(view.Map?.Tiles.SetEquals([12, 13]) == true, "Another save must replace discoveries, not merge them.");
            window.Close();
            using var state = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(profile));
            var archive = state.RootElement.GetProperty("Maps").GetProperty("1");
            Require(archive.GetProperty("Tiles").EnumerateArray().Select(e => e.GetInt32()).ToHashSet().SetEquals([8, 9, 12, 13, 18])
                && archive.GetProperty("Edges").GetProperty("72").GetInt32() == 1, "Previously archived tiles and geometry must survive.");
        }
        catch (Exception error) { failure = error; }
        finally { if (System.IO.File.Exists(profile)) System.IO.File.Delete(profile); }
    });
    ui.SetApartmentState(ApartmentState.STA);
    ui.Start();
    ui.Join();
    if (failure != null)
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
}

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
