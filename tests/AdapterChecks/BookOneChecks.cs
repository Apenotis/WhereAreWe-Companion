#nullable enable
using System.Diagnostics;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneChecks
{
    internal static void Run()
    {
        var areas = Enumerable.Range(1, BookOneDosMap.MapLimit).ToArray();
        foreach (bool english in new[] { true, false })
        {
            var labels = areas.Select(id => BookOneDosMap.KnownTitle(id, english)).ToArray();
            Need(labels.All(label => !string.IsNullOrWhiteSpace(label)) && labels.Distinct().Count() == 55,
                "All 55 DOS map IDs need non-empty, distinct titles in both Mapper languages.");
        }
        Need(BookOneDosMap.KnownTitle(15) == "Area A-1" && BookOneDosMap.KnownTitle(24, false) == "Gebiet C-2" &&
            BookOneDosMap.KnownTitle(34) == "Area E-4", "Overworld starts at 15, with four maps per row.");
        Need(BookOneDosMap.KnownTitle(49) == "Soul Maze" && BookOneDosMap.KnownTitle(55, false) == "Astralebene" &&
            BookOneDosMap.KnownTitle(0) == null && BookOneDosMap.KnownTitle(56) == null,
            "DOS Demon and Astral overlays must not inherit reindexed ScummVM labels.");
        DungeonPosition At(int level, int tile)
        {
            Need(DungeonPosition.TryDecode(level, tile, 2, out var value, BookOneDosMap.MapLimit), "Synthetic transition point.");
            return value;
        }
        var guard = new BookOneDosMap.TransitionGuard();
        var exit = At(1, 492);
        Need(!guard.Hold(exit, At(1, 460), 0), "Ordinary steps are immediate.");
        Need(guard.Hold(exit, At(1, 170), 160) && guard.Hold(exit, At(1, 170), 480), "New coordinates must not reveal a tile on the old level.");
        Need(guard.Hold(exit, At(24, 170), 640) && !guard.Hold(exit, At(24, 170), 1120), "The new overlay replaces, rather than commits, the torn sample.");
        Need(guard.Hold(exit, At(1, 170), 1200) && !guard.Hold(exit, At(1, 171), 2400), "A genuine in-level jump must eventually display, even if the party keeps moving.");
        const int lead = BookOneDosMap.Lead;
        byte[] source = new byte[BookOneDosMap.SnapshotSize];
        BookOneDosMap.Signature.CopyTo(source, lead);
        source[lead + 39] = 3;
        source[lead + 159] = 4;
        source[lead + 160] = 11;
        source[lead + 164] = 0xc0;
        int tile = (11 * 16 + 4);
        // North wall, east closed door, south open door, west open.
        source[lead + 353 + tile] = 0x68;
        source[lead + 609 + tile] = 0x10;
        Need(BookOneDosMap.TryDecode(source, out var pos, out var map), "Valid Book One capture.");
        Need(pos.Level == 1 && pos.Block == 132 && pos.Facing == DungeonFacing.North, "Game ID 0 maps to first area; y climbs north.");
        var point = new Point(4,4);
        Need(map.EdgeAt(point,DungeonFacing.North) == DungeonEdge.Wall &&
             map.EdgeAt(point,DungeonFacing.East) == DungeonEdge.Door &&
             map.EdgeAt(point,DungeonFacing.South) == DungeonEdge.DoorOpen &&
             map.EdgeAt(point,DungeonFacing.West) == DungeonEdge.Open, "Four edges must use the right face and door solidity.");
        Need(!map.WasVisited(pos.Block) && !map.WasVisited(0), "No native explored flags are invented.");
        var exitPoint = new Point(12, 15);
        Need(map.TileFeatureAt(exitPoint, 1) == DungeonTileFeature.None, "An unverified passage is not inferred.");
        source[lead + 609 + 12] = 0x95;
        Need(BookOneDosMap.TryDecode(source, out pos, out map) &&
            map.TileFeatureAt(exitPoint, 1) == DungeonTileFeature.AreaExit && !map.WasVisited(492),
            "An original public exit never marks an unvisited tile explored.");
        source[0] = 46;
        source[lead + 609 + 170] = 0xd1;
        Need(BookOneDosMap.TryDecode(source, out pos, out map) &&
            map.TileFeatureAt(new Point(10, 5), 24) == DungeonTileFeature.AreaExit &&
            map.TileFeatureAt(exitPoint, 24) == DungeonTileFeature.None, "Only the matching area receives its own passage.");
        source[0] = 0;
        source[lead + 609 + 14] = 0x94;
        source[0] = 10;
        Need(BookOneDosMap.TryDecode(source, out pos, out map) &&
            map.TileFeatureAt(new Point(14, 15), 6) == DungeonTileFeature.StairsUp, "Cavern's return stairs.");
        source[0] = 0;
        Need(BookOneDosMap.TryDecode(source, out pos, out map) &&
            map.TileFeatureAt(new Point(14, 15), 1) == DungeonTileFeature.StairsDown, "Sorpigal's descent.");
        Need(BookOneDosMap.IsKnownPassage(At(1, 492), At(24, 170)) &&
            BookOneDosMap.IsKnownPassage(At(24, 170), At(1, 492)) &&
            !BookOneDosMap.IsKnownPassage(At(1, 492), At(24, 171)), "Passage links require exact paired points.");
        var drawn = new LevelMap { Level = 1 };
        MainWindow.ApplyClassicVisitSnapshot(drawn, pos, map, false, out var rewound);
        Need(!rewound && drawn.Tiles.SetEquals(new[]{132}), "Only the first witnessed tile should be revealed.");
        source[lead + 159] = 5;
        source[lead + 164] = 0x30;
        Need(BookOneDosMap.TryDecode(source, out pos, out map) && pos.Facing == DungeonFacing.East && pos.Block == 133, "Move and turn follow DOS state.");
        MainWindow.ApplyClassicVisitSnapshot(drawn, pos, map, false, out rewound);
        Need(!rewound && drawn.Tiles.SetEquals(new[]{132,133}), "Walking keeps the previous tile without claiming rollback.");
        source[0] = 108;
        Need(BookOneDosMap.TryPosition(source, out pos) && pos.Level == 55, "Highest supported game map gets its own area.");
        source[0] = 1;
        Need(!BookOneDosMap.TryPosition(source, out _), "Odd map index must not attach.");
        source[0] = 0;
        source[lead + 39] = 0;
        Need(!BookOneDosMap.TryPosition(source, out _), "No playable party must not attach.");
        source[lead + 39] = 1;
        source[lead + 164] = 0;
        Need(!BookOneDosMap.TryPosition(source, out _), "Invalid direction must not attach.");
        source[lead + 164] = 0xc0;
        source[lead + 160] = 16;
        Need(!BookOneDosMap.TryPosition(source, out _), "Outside 16x16 must not attach.");
        source[lead + 160] = 15;
        source[lead + 159] = 16;
        Need(!BookOneDosMap.TryPosition(source, out _), "Outside 16x16 on x must not attach.");
        source[lead + 159] = 0;
        source[lead + 160] = 0;
        Need(BookOneDosMap.TryPosition(source, out pos) && pos.Block == 480, "The southwest corner is block 480, not the area ID.");
        Need(!BookOneDosMap.TryPosition(source.AsSpan(0,source.Length-1), out _), "Truncated sample must not attach.");
        source[lead] ^= 1;
        Need(!BookOneDosMap.TryPosition(source, out _), "Wrong game signature must not attach.");
        Console.WriteLine("PASS Book One map IDs, position, facing, walls, door states, fog and validation.");
    }

    internal static void Live()
    {
        foreach (Process proc in Process.GetProcessesByName("DOSBox"))
        using (proc)
        {
            using var session=DosBoxEobSession.TryConnectBookOne(proc);
            if(session == null) continue;
            for (int i=0;i<20;i++)
            {
                if(session.TryReadMap(out var pos,out var map))
                    Console.WriteLine($"LIVE Book One area={pos.Level} block={pos.Block} facing={pos.Facing}; edges={map.EdgeAt(pos.Tile,DungeonFacing.North)}/{map.EdgeAt(pos.Tile,DungeonFacing.East)}/{map.EdgeAt(pos.Tile,DungeonFacing.South)}/{map.EdgeAt(pos.Tile,DungeonFacing.West)}");
                Thread.Sleep(150);
            }
            return;
        }
        throw new InvalidOperationException("Book One session not ready - no validated mapped party");
    }

    private static void Need(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}


