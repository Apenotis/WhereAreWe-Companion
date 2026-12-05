#nullable enable
using System.Diagnostics;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GatesChecks
{
    internal static void Run()
    {
        const int lead = GatesDosMap.Lead;
        var sample = new byte[GatesDosMap.SnapshotSize];
        GatesDosMap.Signature.CopyTo(sample, lead);
        sample[0] = 4;
        sample[1] = 7;
        sample[2] = 5;
        sample[lead - 3994] = 5;
        sample[lead - 4081] = (byte)'W';
        int row = GatesDosMap.Cartography + 4*32 + 5*2;
        sample[row] = 0x80; // x=8, byte for eastern half
        sample[row+1] = 0x01; // x=7, byte for western half
        sample[lead+17942+5*16+7] = 0x68;
        sample[lead+18198+5*16+7] = 0x10;
        Need(GatesDosMap.TryDecode(sample, out var pos, out var geometry), "Valid MM2 sample.");
        Need(pos.Level == 5 && pos.Block == 327 && pos.Facing == DungeonFacing.West, "Area, north-up position and facing.");
        Need(geometry.WasVisited(327) && geometry.WasVisited(328) && !geometry.WasVisited(326) && !geometry.WasVisited(329), "MM2 bit order across axis boundary.");
        var point = new Point(7,10);
        Need(geometry.EdgeAt(point,DungeonFacing.North)==DungeonEdge.Wall &&
            geometry.EdgeAt(point,DungeonFacing.East)==DungeonEdge.Door &&
            geometry.EdgeAt(point,DungeonFacing.South)==DungeonEdge.DoorOpen, "Indoor walls and doors.");
        var drawn = new LevelMap { Level = 5 };
        MainWindow.ApplyClassicVisitSnapshot(drawn,pos,geometry,true,out var rewound);
        Need(!rewound && drawn.Tiles.SetEquals(new[]{327,328}),"Native explored grid is authoritative.");
        sample[row] = 0;
        Need(GatesDosMap.TryDecode(sample,out pos,out geometry),"Older save remains valid.");
        MainWindow.ApplyClassicVisitSnapshot(drawn,pos,geometry,true,out rewound);
        Need(rewound && drawn.Tiles.SetEquals(new[]{327}),"A rewind removes an explored tile that no longer exists.");
        sample[lead-4131] = 1;
        Need(GatesDosMap.TryDecode(sample,out _,out geometry) && geometry.EdgeAt(point,DungeonFacing.East)==DungeonEdge.Wall,
            "Outdoor tile type is not interpreted as a door.");
        // No cartographer: visited bits may stay empty while the party moves.
        sample[row+1] = 0;
        sample[1] = 8;
        Need(GatesDosMap.TryDecode(sample,out pos,out geometry) && !geometry.NativeVisitsAreCurrent,
            "An absent party flag is not an authoritative native visit snapshot.");
        MainWindow.ApplyClassicVisitSnapshot(drawn,pos,geometry,geometry.NativeVisitsAreCurrent,out rewound);
        Need(!rewound && drawn.Tiles.SetEquals(new[]{327,328}),"No cartographer: record walking without dropping the previous tile.");
        int areaBase = GatesDosMap.Cartography + 4*32;
        sample[areaBase + 1] = 0x80; // x=0, y=0
        sample[areaBase + 31] = 0x01; // x=7, y=15
        Need(GatesDosMap.TryDecode(sample,out _,out geometry) && geometry.WasVisited(480) && geometry.WasVisited(7),
            "First/last source rows must land at opposite map ends.");
        sample[0] = 59;
        Need(GatesDosMap.TryPosition(sample,out pos) && pos.Level==60,"Highest area supported.");
        sample[0] = 60;
        Need(!GatesDosMap.TryPosition(sample,out _),"Unknown area rejected.");
        sample[0] = 0;
        sample[lead-3994] = 0;
        Need(!GatesDosMap.TryPosition(sample,out _),"No active group rejected.");
        sample[lead-3994] = 1;
        sample[lead-4081] = 0;
        Need(!GatesDosMap.TryPosition(sample,out _),"Invalid facing rejected.");
        Console.WriteLine("PASS MM2 position, native cartography, map rewind, doors and input validation.");
    }

    internal static void Live()
    {
        foreach (Process proc in Process.GetProcessesByName("DOSBox"))
        using (proc)
        {
            using var session=DosBoxEobSession.TryConnectGates(proc);
            if(session == null) continue;
            if(session.TryReadMap(out var pos,out var map))
            {
                Console.WriteLine($"LIVE MM2 area={pos.Level} block={pos.Block} facing={pos.Facing}; edges={map.EdgeAt(pos.Tile,DungeonFacing.North)}/{map.EdgeAt(pos.Tile,DungeonFacing.East)}/{map.EdgeAt(pos.Tile,DungeonFacing.South)}/{map.EdgeAt(pos.Tile,DungeonFacing.West)}; visited={Enumerable.Range(0,1024).Count(map.WasVisited)}");
                return;
            }
        }
        throw new InvalidOperationException("No validated MM2 session.");
    }

    private static void Need(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}



