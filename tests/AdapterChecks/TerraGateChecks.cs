#nullable enable
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class TerraGateChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const int West = Mm3DosMap.FountainGateWest, East = Mm3DosMap.FountainGateEast;
    private static readonly System.Drawing.Point WestPoint = new(8, 7), EastPoint = new(9, 7);

    private static DungeonGeometry Fixture(int code, int other, bool german = true, int area = 1,
        int storehouse = 0, int storehouseReverse = 0, int wall = 0, int reverseWall = 0,
        int cavernDoor = 0, int cavernReverse = 0)
    {
        int shift = german ? 10699 : 0;
        var data = new byte[Mm3DosMap.SnapshotSize];
        (german ? Mm3DosMap.GermanSignature : Mm3DosMap.Signature).CopyTo(data, 0);
        data[27156 - shift] = (byte)area;
        data[36305 - shift] = 6;
        data[36315 - shift] = 2; data[36316 - shift] = 8; data[36317 - shift] = 8;
        int cell = 27195 - shift + (8 * 16 + 8) * 2;
        data[cell + 1] = (byte)code; data[cell + 2] = (byte)other;
        // Exact same pair of nibbles on a different physical edge isn't evidence.
        data[cell - 1] = (byte)code; data[cell] = (byte)other;
        int north = 27195 - shift + (10 * 16 + 14) * 2;
        data[north] = (byte)(storehouse << 4);
        data[north - 31] = (byte)(storehouseReverse << 4);
        int wallWest = 27195 - shift + (3 * 16 + 1) * 2;
        data[wallWest + 1] = (byte)wall;
        data[wallWest + 2] = (byte)reverseWall;
        int cavernNorth = 27195 - shift + (4 * 16 + 1) * 2;
        data[cavernNorth] = (byte)((data[cavernNorth] & 15) | (cavernDoor << 4));
        data[cavernNorth - 31] = (byte)((data[cavernNorth - 31] & 15) | (cavernReverse << 4));
        Need(Mm3DosMap.TryDecode(data, out _, out var geometry, german: german), "valid Terra fixture");
        return geometry;
    }

    private static bool Gate(DungeonGeometry geometry, DungeonEdge expected) =>
        geometry.IsTerraPortcullis(WestPoint, DungeonFacing.East) &&
        geometry.IsTerraPortcullis(EastPoint, DungeonFacing.West) &&
        geometry.EdgeAt(WestPoint, DungeonFacing.East) == expected &&
        geometry.EdgeAt(EastPoint, DungeonFacing.West) == expected;

    internal static void Run()
    {
        var closed = Fixture(0xC, 0xC);
        var opened = Fixture(0x5, 0x5);
        Need(Gate(closed, DungeonEdge.Door) && Gate(opened, DungeonEdge.DoorOpen), "both faces report exact state");
        Need(Gate(Fixture(0xC, 0xC, false), DungeonEdge.Door), "English offsets synthetic only");
        Need(!closed.SameMap(opened) && closed.SameMap(Fixture(0xC, 0xC)), "map equality guards state refresh");
        Need(!Fixture(0xC, 0x5).ShowsTerraPortcullis && !Fixture(0xC, 0xC, area: 6).ShowsTerraPortcullis &&
            !closed.IsTerraPortcullis(new(7, 7), DungeonFacing.East), "unknown or off-anchor signal fails closed");
        var both = new LevelMap { Level = 1, Geometry = Fixture(0xC, 0xC, storehouse: 5, storehouseReverse: 5) };
        both.Tiles.Add(West);
        Need(MapCanvas.TerraGateLegendStates(both).SequenceEqual(new[] { DungeonEdge.Door }), "only explored gate in legend");
        both.Tiles.Add(Mm3DosMap.StorehouseGateNorth);
        Need(MapCanvas.TerraGateLegendStates(both).ToHashSet().SetEquals(new[] { DungeonEdge.Door, DungeonEdge.DoorOpen }),
            "open and closed gates coexist in legend without duplicate faces");
        both.Geometry = Fixture(0xC, 0xC, storehouse: 5, storehouseReverse: 0xC);
        Need(!MapCanvas.IsTerraPortcullis(both, Mm3DosMap.StorehouseGateNorth, 2), "mixed storehouse edge does not borrow the other gate's state");
        var wallMap = new LevelMap { Level = 1, Geometry = Fixture(0, 0, german: false, wall: 5, reverseWall: 5) };
        Need(!MapCanvas.ShowsOpenedTerraWall(wallMap), "fog hides even a broken wall");
        wallMap.Tiles.Add(Mm3DosMap.BrokenWallEast);
        Need(MapCanvas.ShowsOpenedTerraWall(wallMap) && wallMap.Edge(Mm3DosMap.BrokenWallEast, 3) == DungeonEdge.Open,
            "broken wall marker is an open passage, not a door");
        wallMap.Geometry = Fixture(0, 0, german: false, wall: 5, reverseWall: 0xB);
        Need(!MapCanvas.ShowsOpenedTerraWall(wallMap), "one changed face cannot reveal a hidden wall");
        wallMap.Geometry = Fixture(0, 0, german: false, wall: 0xB, reverseWall: 0xB);
        Need(!MapCanvas.ShowsOpenedTerraWall(wallMap), "closed hidden wall has no spoiler marker");
        var wood = new LevelMap { Level = 6, Geometry = Fixture(0, 0, area: 6, cavernDoor: 0xA, cavernReverse: 0xA) };
        int woodN = Mm3DosMap.CavernDoorNorth, woodS = Mm3DosMap.CavernDoorSouth;
        Need(MapCanvas.ObservedSymbols(wood) == 0, "an unexplored wood door is absent from the legend");
        wood.Tiles.Add(woodN);
        Need(wood.Edge(woodN, 2) == DungeonEdge.Door && wood.Edge(woodS, 0) == DungeonEdge.Door &&
            !MapCanvas.IsTerraPortcullis(wood, woodN, 2), "closed ordinary door is reciprocal and distinct from a grate");
        wood.Geometry = Fixture(0, 0, area: 6, cavernDoor: 6, cavernReverse: 6);
        Need(wood.Edge(woodN, 2) == DungeonEdge.DoorOpen && wood.Edge(woodS, 0) == DungeonEdge.DoorOpen,
            "open ordinary door keeps its identity on both sides");
        wood.Geometry = Fixture(0, 0, area: 6, cavernDoor: 0xA, cavernReverse: 6);
        Need(wood.Edge(woodN, 2) is not (DungeonEdge.Door or DungeonEdge.DoorOpen),
            "mismatched native faces do not fabricate an ordinary door state");
        Sta(() =>
        {
            var canvas = new MapCanvas();
            var map = new LevelMap { Level = 1, Geometry = closed };
            Need(!MapCanvas.TerraGateLegendStates(map).Any(), "fog hides the gate legend");
            map.Tiles.Add(West); map.Tiles.Add(East);
            canvas.Map = map;
            var legend = new WrapPanel();
            canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(map));
            Need(legend.Children.Count == 1, "both visible faces share the one gate legend");
            var window = new Window { Content = canvas, Width = 640, Height = 400, ShowInTaskbar = false };
            try
            {
                canvas.Map = map;
                canvas.Party = West;
                canvas.SetFixtureEffects(true, true);
                window.Show();
                canvas.Fit();
                Pump(130);
                var pulses = (IDictionary)typeof(MapCanvas).GetField("fixturePulses", Hidden)!.GetValue(canvas)!;
                Need(pulses.Count == 0, "initial render is a baseline");
                map.Geometry = opened; canvas.InvalidateVisual(); Pump(125);
                Need(pulses.Count == 1 && pulses.Contains(West * 4 + 1), "one pulse on the original gate edge");
                var visual = (System.Windows.Media.DrawingVisual)typeof(MapCanvas).GetField("reactionVisual", Hidden)!.GetValue(canvas)!;
                Need(!visual.ContentBounds.IsEmpty, "pulse draws gate ink");
                Pump(800);
                canvas.InvalidateVisual(); Pump(110);
                Need(pulses.Count == 0, "unchanged samples never replay it");
                canvas.SetFixtureEffects(false, true);
                map.Geometry = closed; canvas.InvalidateVisual(); Pump(110);
                Need(pulses.Count == 0 && map.Edge(West, 1) == DungeonEdge.Door, "static gate still closes with effects off");
            }
            finally { window.Close(); }
        });
        Console.WriteLine("PASS Terra gate: shared physical edge, verified codes only, fog, one drawable pulse and effects off.");
    }

    internal static void Live(int pid, bool open)
    {
        using var process = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectMm3(process) ?? throw new InvalidOperationException("Not a Terra process.");
        Need(session.TryReadMap(out var pos, out var geo) && pos.Level == 1 &&
            Gate(geo, open ? DungeonEdge.DoorOpen : DungeonEdge.Door), "stock game's live gate must match");
        Sta(() =>
        {
            var window = new MainWindow(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "terra-gate-"+Guid.NewGuid(), "prefs.json"));
            try
            {
                window.Show();
                var canvas = (MapCanvas)window.FindName("Overview");
                var activeSession = typeof(MainWindow).GetField("session", Hidden)!;
                var timer = Stopwatch.StartNew();
                while ((canvas.Map?.Geometry == null || canvas.Map.Level != 1) && timer.ElapsedMilliseconds < 10000) Pump(150);
                Need(activeSession.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    canvas.Map is { Level: 1, Geometry: { } state } &&
                    Gate(state, open ? DungeonEdge.DoorOpen : DungeonEdge.Door) &&
                    MapCanvas.TerraGateLegendStates(canvas.Map).Contains(open ? DungeonEdge.DoorOpen : DungeonEdge.Door),
                    "real Companion window shows the expected explored edge and legend state from the same process");
            }
            finally { window.Close(); }
        });
        Console.WriteLine($"PASS Terra live portcullis {(open ? "open" : "closed")} in exact DOSBox PID {pid} and WPF.");
    }

    internal static void LiveStorehouse(int pid)
    {
        Sta(() =>
        {
            var window = new MainWindow(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "terra-storehouse-"+Guid.NewGuid(), "prefs.json"));
            try
            {
                window.Show();
                var canvas = (MapCanvas)window.FindName("Overview");
                var activeSession = typeof(MainWindow).GetField("session", Hidden)!;
                bool Has(DungeonEdge edge, bool crossed = false)
                {
                    if (activeSession.GetValue(window) is not DosBoxEobSession dos ||
                        dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) != true ||
                        canvas.Map is not { Level: 1, Geometry: { } state } map) return false;
                    int n = Mm3DosMap.StorehouseGateNorth, s = Mm3DosMap.StorehouseGateSouth;
                    return MapCanvas.IsTerraPortcullis(map, n, 2) && MapCanvas.IsTerraPortcullis(map, s, 0) &&
                        map.Edge(n, 2) == edge && map.Edge(s, 0) == edge &&
                        MapCanvas.TerraGateLegendStates(map).Contains(edge) &&
                        (!crossed || (canvas.Party == s && map.Tiles.Contains(s)));
                }
                void Wait(Func<bool> done, string label)
                {
                    var watch = Stopwatch.StartNew();
                    while (!done() && watch.ElapsedMilliseconds < 100000) Pump(70);
                    Need(done(), label);
                    Console.WriteLine("PASS " + label);
                }
                Console.WriteLine("READY: load the isolated storehouse save and explore its approach.");
                Wait(() => Has(DungeonEdge.Door), "stock DOSBox storehouse gate is closed in the live map and legend");
                Console.WriteLine("READY: bash natively and step through (E, Up).");
                Wait(() => Has(DungeonEdge.DoorOpen, crossed: true), "same stock DOSBox gate is open with the party beyond it");
                Console.WriteLine("READY: reload the untouched storehouse save to restore the closed gate.");
                Wait(() => Has(DungeonEdge.Door), "native reload restores the closed gate on the live map");
            }
            finally { window.Close(); }
        });
    }

    internal static void LiveBrokenWall(int pid)
    {
        Sta(() =>
        {
            var window = new MainWindow(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "terra-broken-wall-"+Guid.NewGuid(), "prefs.json"));
            try
            {
                window.Show();
                var canvas = (MapCanvas)window.FindName("Overview");
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                int east = Mm3DosMap.BrokenWallEast, west = Mm3DosMap.BrokenWallWest;
                bool Has(bool open)
                {
                    if (session.GetValue(window) is not DosBoxEobSession dos ||
                        dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) != true ||
                        canvas.Map is not { Level: 1, Geometry: not null } map ||
                        canvas.Party != east || !map.Tiles.Contains(east)) return false;
                    var legend = new WrapPanel();
                    canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(map));
                    bool named = legend.Children.OfType<FrameworkElement>()
                        .Any(e => HasLabel(e, "Breached wall") || HasLabel(e, "Aufgebrochene Wand"));
                    return named == open && MapCanvas.ShowsOpenedTerraWall(map) == open &&
                        map.Edge(east, 3) == (open ? DungeonEdge.Open : DungeonEdge.Wall) &&
                        map.Wall(east, 3) == (open ? DungeonWallFeature.OpenedTerraWall : DungeonWallFeature.None) &&
                        map.Wall(west, 1) == map.Wall(east, 3);
                }
                static bool HasLabel(DependencyObject item, string label)
                {
                    if (item is TextBlock value && value.Text == label) return true;
                    foreach (var child in LogicalTreeHelper.GetChildren(item))
                        if (child is DependencyObject node && HasLabel(node, label)) return true;
                    return false;
                }
                void Wait(bool open, string label)
                {
                    var watch = Stopwatch.StartNew();
                    while (!Has(open) && watch.ElapsedMilliseconds < 100000) Pump(70);
                    Need(Has(open), label);
                    Console.WriteLine("PASS " + label);
                }
                Console.WriteLine("READY: load wall-en, slot 5, and stay at the wall.");
                Wait(false, "closed native wall is visible only as a normal wall");
                Console.WriteLine("READY: English Bash (B), don't move.");
                Wait(true, "native breach reveals a traversable marker and one legend in the live Companion");
            }
            finally { window.Close(); }
        });
    }

    internal static void LiveCavernDoor(int pid)
    {
        Sta(() =>
        {
            var window = new MainWindow(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "terra-cavern-door-"+Guid.NewGuid(), "prefs.json"));
            try
            {
                window.Show();
                var canvas = (MapCanvas)window.FindName("Overview");
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                int n = Mm3DosMap.CavernDoorNorth, s = Mm3DosMap.CavernDoorSouth;
                bool Has(DungeonEdge wanted, int party)
                {
                    if (session.GetValue(window) is not DosBoxEobSession dos ||
                        dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) != true ||
                        canvas.Map is not { Level: 6, Geometry: not null } map) return false;
                    return canvas.Party == party && map.Tiles.Contains(party) &&
                        map.Edge(n, 2) == wanted && map.Edge(s, 0) == wanted &&
                        !MapCanvas.IsTerraPortcullis(map, n, 2) &&
                        (MapCanvas.ObservedSymbols(map) & (1UL << (int)wanted)) != 0;
                }
                void Wait(DungeonEdge wanted, int party, string label)
                {
                    var watch = Stopwatch.StartNew();
                    while (!Has(wanted, party) && watch.ElapsedMilliseconds < 100000) Pump(70);
                    Need(Has(wanted, party), label);
                    Console.WriteLine("PASS " + label);
                }
                Console.WriteLine("READY: load qcClose6 (slot 9) at the closed door.");
                Wait(DungeonEdge.Door, n, "ordinary closed cavern door on both faces in the live Companion");
                Console.WriteLine("READY: Up, then F4 to open with Dark Shade; wait before crossing.");
                Wait(DungeonEdge.DoorOpen, n, "native lockpick opens the same ordinary door without moving the group");
                Console.WriteLine("READY: Up to cross the open door.");
                Wait(DungeonEdge.DoorOpen, s, "open door remains marked after crossing");
            }
            finally { window.Close(); }
        });
    }

    private static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Terra gate verification failed.", error);
    }
    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
