#nullable enable
using System.Diagnostics;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneChecks
{
    internal static void Run()
    {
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


