#nullable enable
using System.Diagnostics;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class ReleaseSaveChecks
{
    internal static void UnderkeepSnapshot()
    {
        var map = new LevelMap { Underkeep = true, CustomWidth = 3, CustomHeight = 3, OriginX = 10, OriginY = 20 };
        map.UnderkeepSolidTiles.Add(2);
        map.Notes.Add(4, "keep this note");
        var sample = new UnderkeepLive.Sample(10, 20, DungeonFacing.North, (10, 20, 3, 3), "test");
        HashSet<(int, int)> older = [(10, 20), (11, 20), (12, 20)];
        HashSet<(int, int)> newer = [.. older, (11, 21)];
        Need(MainWindow.ApplyUnderkeepFog(map, sample, newer) && map.Tiles.SetEquals([0, 1, 4]),
            "Use the native fog, except solid cells.");
        Need(MainWindow.ApplyUnderkeepFog(map, sample, older) && map.Tiles.SetEquals([0, 1]),
            "Reload removes explored floor that is absent from the older save.");
        Need(map.Notes.GetValueOrDefault(4) == "keep this note" && !map.VisibleNoteBlocks().Contains(4),
            "Rollback hides the annotation without deleting it.");
        Need(!MainWindow.ApplyUnderkeepFog(map, sample, older), "Repeated snapshot must not repaint.");
        Need(MainWindow.ApplyUnderkeepFog(map, sample, new HashSet<(int,int)>{ (10,20), (10,21), (12,20) }) &&
            map.Tiles.SetEquals([0, 3]), "Two slots with equal counts must still replace the fog.");
        Need(MainWindow.ApplyUnderkeepFog(map, sample, new HashSet<(int,int)>()) && map.Tiles.SetEquals([0]),
            "Valid empty fog is distinct from a failed read.");
        Console.WriteLine("PASS Underkeep native snapshot rollback, same-size replacement, bounds, notes and empty fog.");
    }

    internal static void UnderkeepSavePairs(string folder)
    {
        var saves = Directory.GetFiles(folder, "save_*").Order().Select(path => (Name: Path.GetFileName(path), Data: UnderkeepSave.Load(path))).ToArray();
        var rows = saves.SelectMany(row => row.Data.Maps.Values.Select(map => (row.Name, Map: map))).ToArray();
        HashSet<(int, int)> Cells(LevelMap map) => map.Tiles.Select(tile =>
            (map.OriginX + tile % map.Width, map.OriginY + tile / map.Width)).ToHashSet();
        foreach (var row in rows)
            Console.WriteLine($"{row.Name}: {row.Map.UnderkeepLevelName}, {row.Map.Tiles.Count} explored tiles");
        foreach (var lower in rows.OrderBy(r=>r.Map.Tiles.Count))
        foreach (var higher in rows.OrderByDescending(r=>r.Map.Tiles.Count))
        {
            var a=lower.Map; var b=higher.Map;
            if (a.UnderkeepLevelName != b.UnderkeepLevelName || a.UnderkeepBounds != b.UnderkeepBounds ||
                a.Tiles.Count >= b.Tiles.Count || a.Tiles.Count == 0 ||
                a.UnderkeepBounds is not {} bounds) continue;
            var older = Cells(a); var newer = Cells(b);
            if (!older.IsSubsetOf(newer)) continue;
            int anchor = a.PreviewParty >= 0 ? a.PreviewParty : a.Tiles.Min();
            var sample=new UnderkeepLive.Sample(a.OriginX+anchor%a.Width,
                a.OriginY+anchor/a.Width, a.PreviewFacing,bounds,a.UnderkeepLevelName);
            var view=UnderkeepSave.CreateLiveMap(1,sample);
            MainWindow.ApplyUnderkeepFog(view,sample,newer);
            Need(Cells(view).SetEquals(newer),"Initial visibility differs from the later real save.");
            Need(MainWindow.ApplyUnderkeepFog(view,sample,older) && Cells(view).SetEquals(older),
                "Restoring the older real save must remove exactly the later tiles.");
            Console.WriteLine($"PASS Underkeep real save data {a.UnderkeepLevelName} with same-area rollback {higher.Name} -> {lower.Name}: {newer.Count}->{older.Count}.");
            return;
        }
        throw new InvalidOperationException("No comparable subset pair in same-area saves.");
    }

    internal static void UnderkeepSavedDoors(string folder)
    {
        var saves = Directory.GetFiles(folder, "save_*").Order().Select(UnderkeepSave.Load).ToArray();
        Need(saves.Length >= 2, "Two real save files are required.");
        var states = new Dictionary<(string Area, int X, int Y), HashSet<string>>();
        int knownMarkers=0;
        foreach (var save in saves)
        {
            Need(save.Maps.ContainsKey(save.Current), "Saved active map must exist.");
            foreach (var map in save.Maps.Values)
            foreach (var (index, marker) in map.Markers)
            {
                if (marker is not ("UnderkeepDoorOpen" or "UnderkeepDoorClosed"))
                    continue;
                Need(index >= 0 && index < map.Width * map.Height, "Door must be inside the saved map.");
                Need(map.UnderkeepDoorDirections.ContainsKey(index), "Saved door direction is missing.");
                var key = (map.UnderkeepLevelName ?? "", map.OriginX + index % map.Width,
                    map.OriginY + index / map.Width);
                if (!states.TryGetValue(key, out var variants))
                    states[key] = variants = new(StringComparer.Ordinal);
                variants.Add(marker);
                knownMarkers++;
            }
        }
        Need(states.Values.Any(x => x.Contains("UnderkeepDoorOpen")) &&
            states.Values.Any(x => x.Contains("UnderkeepDoorClosed")), "Need both saved door states.");
        int changed = states.Values.Count(x => x.Count > 1);
        Need(changed > 0, "No same door candidate differs between real saves.");
        Console.WriteLine($"PASS Underkeep {saves.Length} real saves, {knownMarkers} valid door states, {changed} same doors differ between saves.");
    }

    internal static void UnderkeepTowerDoor(string closedPath, string openPath)
    {
        Exception? error = null;
        var ui = new Thread(() =>
        {
            try
            {
                var canvas = new MapCanvas();
                foreach (var (path, open) in new[] { (closedPath, false), (openPath, true) })
                {
                    var (maps, current) = UnderkeepSave.Load(path);
                    var level = maps[current];
                    Need(level.UnderkeepLevelName == "Tower_Level4", "Incorrect native fixture area.");
                    int cell = (-9 - level.OriginY) * level.Width + 2 - level.OriginX;
                    string state = open ? "UnderkeepDoorOpen" : "UnderkeepDoorClosed";
                    Need(level.Tiles.Contains(cell) && level.MarkerAt(cell) == state &&
                        level.UnderkeepDoorDirections.ContainsKey(cell), "Wrong marker or direction at the real stone door.");
                    var isolated = new LevelMap { Underkeep = true, CustomWidth = 3, CustomHeight = 3 };
                    isolated.Tiles.Add(4);
                    isolated.Markers.Add(4, level.MarkerAt(cell)!);
                    foreach (bool english in new[] { false, true })
                    {
                        canvas.EnglishUi = english;
                        var legend = new System.Windows.Controls.WrapPanel();
                        canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(isolated));
                        var labels = legend.Children.OfType<System.Windows.Controls.StackPanel>()
                            .SelectMany(p => p.Children.OfType<System.Windows.Controls.TextBlock>())
                            .Select(p => p.Text).ToArray();
                        var expected = english ? (open ? "Open door" : "Closed door")
                            : (open ? "Tür offen" : "Tür geschlossen");
                        Need(labels.SequenceEqual([expected]), "Legend must show a single state with no foreign entries.");
                    }
                }
            }
            catch (Exception failure) { error = failure; }
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start();
        ui.Join();
        if (error != null) throw new InvalidOperationException("Native tower door check failed.", error);
        Console.WriteLine("PASS native Tower Level 4 stone door: one real marker, closed/open, matching DE/EN legend.");
    }

    internal static void UnderkeepWatch(int pid, string folder, int seconds)
    {
        using var process = Process.GetProcessById(pid);
        using var connection = UnderkeepLive.Connect(process, out string? reason);
        Need(connection != null, reason ?? "No live connection");
        var saves = Directory.GetFiles(folder, "save_*").Select(path => (Name: Path.GetFileName(path), Data: UnderkeepSave.Load(path))).ToArray();
        string? previous = null;
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until && !process.HasExited)
        {
            if (connection!.Read() is { } sample && connection.ReadFog(sample) is {} fog)
            {
                var map = UnderkeepSave.CreateLiveMap(1, sample);
                MainWindow.ApplyUnderkeepFog(map, sample, fog);
                var actual = map.Tiles.Select(tile => (map.OriginX + tile % map.Width, map.OriginY + tile / map.Width)).ToHashSet();
                var matches = saves.Where(save => save.Data.Maps.GetValueOrDefault(save.Data.Current) is {} expected &&
                    expected.UnderkeepLevelName == sample.LevelName && expected.PreviewParty >= 0 &&
                    sample.X == expected.OriginX + expected.PreviewParty % expected.Width &&
                    sample.Y == expected.OriginY + expected.PreviewParty / expected.Width &&
                    actual.SetEquals(expected.Tiles.Select(tile => (expected.OriginX + tile % expected.Width, expected.OriginY + tile / expected.Width))))
                    .Select(save => save.Name);
                string updated = $"{sample.LevelName} {sample.X},{sample.Y} {sample.Facing}: fog={fog.Count} floor={actual.Count} exact={string.Join(",", matches)}";
                if (previous != updated) Console.WriteLine(updated);
                previous = updated;
            }
            Thread.Sleep(500);
        }
    }

    internal sealed record GatesSample(int Area, int Party, int Facing, int[] Visited);

    internal static void GatesRecord(int pid, string output)
    {
        using var process = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectGates(process)
            ?? throw new InvalidOperationException("No valid MM2 session.");
        Need(session.TryReadMap(out var pos, out var map) && map.NativeVisitsAreCurrent,
            "The live game must provide native cartographer data.");
        var sample = new GatesSample(pos.Level, pos.Block, (int)pos.Facing,
            Enumerable.Range(0, 1024).Where(map.WasVisited).ToArray());
        var json = System.Text.Json.JsonSerializer.Serialize(sample);
        File.WriteAllText(output, json);
        Console.WriteLine(json);
    }

    internal static void GatesRewind(string before, string expanded, string restored)
    {
        GatesSample Read(string path) => System.Text.Json.JsonSerializer.Deserialize<GatesSample>(File.ReadAllText(path))
            ?? throw new InvalidDataException("Missing live MM2 observation.");
        var older=Read(before); var later=Read(expanded); var reload=Read(restored);
        var oldTiles=older.Visited.ToHashSet(); var laterTiles=later.Visited.ToHashSet();
        Need(older.Area==later.Area && later.Area==reload.Area, "All samples must be from the same real area.");
        Need(oldTiles.IsProperSubsetOf(laterTiles), "The party must actually uncover new native tiles.");
        Need(reload.Visited.ToHashSet().SetEquals(oldTiles) && reload.Party==older.Party,
            "The loaded native tile set and party must equal the older observation.");
        var view = new LevelMap { Level=older.Area };
        Apply(older, out _);
        Apply(later, out _);
        Apply(reload, out bool rewound);
        Need(rewound && view.Tiles.SetEquals(oldTiles), "Mapper must remove only tiles missing from the old save.");
        Console.WriteLine($"PASS MM2 real DOSBox save rewind: {oldTiles.Count} -> {laterTiles.Count} -> {view.Tiles.Count} native tiles.");
        void Apply(GatesSample sample, out bool rewind)
        {
            Need(DungeonPosition.TryDecode(sample.Area,sample.Party,sample.Facing,out var pos,GatesDosMap.AreaCount),
                "Invalid recorded position.");
            var blocks=new byte[DungeonGeometry.BlockDataSize];
            foreach(int tile in sample.Visited) blocks[tile * 12 + 8]=2;
            MainWindow.ApplyClassicVisitSnapshot(view,pos,new DungeonGeometry(blocks,new byte[DungeonGeometry.WallFlagCount]),true,out rewind);
        }
    }

    internal static void GatesRoute(int pid, int tx, int ty)
    {
        using var process = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectGates(process) ?? throw new InvalidOperationException("No valid MM2 session.");
        Need(session.TryReadMap(out var pos, out var map), "Missing active MM2 map.");
        var queue = new PriorityQueue<(int Cell, int Dir, string Keys), int>();
        var seen = new HashSet<(int, int)>();
        queue.Enqueue((pos.Block, (int)pos.Facing, ""),0);
        int target = (15-ty)*32+tx;
        while(queue.TryDequeue(out var state,out int distance))
        {
            if(!seen.Add((state.Cell,state.Dir))) continue;
            if (tx >= 0 && ty >= 0 && state.Cell == target)
            {
                Console.WriteLine($"start={pos.Block} {pos.Facing}; target={target}; keys {state.Keys}");
                return;
            }
            queue.Enqueue((state.Cell, (state.Dir + 3) % 4, state.Keys + " L"), distance + 1);
            queue.Enqueue((state.Cell, (state.Dir + 1) % 4, state.Keys + " R"), distance + 1);
            int x = state.Cell % 32, y = state.Cell / 32;
            var edge = map.EdgeAt(new System.Drawing.Point(x, y), (DungeonFacing)state.Dir);
            if (edge == DungeonEdge.Wall) continue;
            bool boundary = state.Dir switch { 0 => y == 0, 1 => x == 15, 2 => y == 15, _ => x == 0 };
            if (boundary)
            {
                if (tx == -1 && (ty < 0 || ty == state.Dir))
                {
                    Console.WriteLine($"start={pos.Block} {pos.Facing}; frontier={(DungeonFacing)state.Dir} at ({x},{15-y}); keys {state.Keys} F");
                    return;
                }
                continue;
            }
            int next = state.Cell + new[] { -32, 1, 32, -1 }[state.Dir];
            queue.Enqueue((next, state.Dir, state.Keys + (edge == DungeonEdge.Door ? " U F" : " F")),
                distance + (edge == DungeonEdge.Door ? 5 : 1));
        }
        throw new InvalidOperationException("No path.");
    }
    internal static void AesopLive(int pid)
    {
        using var process = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectAesop(process)
            ?? throw new InvalidOperationException("No valid EOB III session.");
        Need(session.TryReadMap(out var pos, out var map), "Missing active EOB III map.");
        Console.WriteLine($"LIVE EOB III area={pos.Level} block={pos.Block} facing={pos.Facing}; native visited candidates={Enumerable.Range(0,1024).Count(map.WasVisited)}");
    }

    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
