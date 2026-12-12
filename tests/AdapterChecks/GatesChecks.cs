#nullable enable
using System.Diagnostics;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GatesChecks
{
    internal static void Run()
    {
        Need(GatesDosMap.IsInnRosterSelection(0x9763, 0xC86C) &&
            !GatesDosMap.IsInnRosterSelection(0x9763, 0xC188) &&
            !GatesDosMap.IsInnRosterSelection(0x82aa, 0xC86C),
            "The native inn roster is not the innkeeper prompt or an ordinary walk.");
        var savedRoster = new byte[GatesSaveIdentity.FileSize];
        var liveRoster = new byte[GatesSaveIdentity.MemorySize];
        var party = new byte[17];
        party[16] = savedRoster[GatesSaveIdentity.PartyFileOffset + 16] = 1;
        savedRoster.AsSpan(GatesSaveIdentity.PartyFileOffset + 2, 14).Fill(0xff);
        var key = GatesSaveIdentity.Match(savedRoster, liveRoster, party);
        Need(key?.Length == 64, "Known roster layout and party give one exact file identity.");
        savedRoster[^1] = 1;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party) is { } changedKey && changedKey != key,
            "The identity covers the full file, including bytes outside the checked mirror.");
        party[0] = 1;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party) == null, "Reject a changed party with an otherwise matching file.");
        party[0] = 0;
        liveRoster[GatesSaveIdentity.CartographyMemoryOffset] = 2;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party) == null, "Reject even one mismatched native exploration bit.");
        liveRoster[GatesSaveIdentity.CartographyMemoryOffset] = 0;
        liveRoster[102] = 3;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party) == null &&
             GatesSaveIdentity.Match(savedRoster.AsSpan(1), liveRoster, party) == null,
            "Reject a differing character value or unsupported roster layout.");
        liveRoster[102] = 0;
        var rescued = new byte[24];
        party[16] = savedRoster[GatesSaveIdentity.PartyFileOffset + 16] = 3;
        party[2] = savedRoster[GatesSaveIdentity.PartyFileOffset + 2] = 29;
        party[4] = savedRoster[GatesSaveIdentity.PartyFileOffset + 4] = 47;
        savedRoster[GatesSaveIdentity.PartyFileOffset + 3] = 0;
        savedRoster[GatesSaveIdentity.PartyFileOffset + 5] = 0;
        rescued[5] = rescued[23] = 1;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party, rescued) != null,
            "The original roster supports two verified hirelings without aliasing regular character IDs.");
        rescued[5] = 0;
        Need(GatesSaveIdentity.Match(savedRoster, liveRoster, party, rescued) == null,
            "Do not attach notes to an unverified hireling selection.");
        foreach (bool english in new[] { false, true })
        {
            var names = Enumerable.Range(1, GatesDosMap.AreaCount)
                .Select(level => GatesAreaNames.ForLevel(level, english)).ToArray();
            Need(names.All(name => !string.IsNullOrWhiteSpace(name)) &&
                names.Distinct(StringComparer.Ordinal).Count() == GatesDosMap.AreaCount,
                "The 60 MM2 area IDs have distinct labels in both languages.");
        }
        Need(GatesAreaNames.ForLevel(0, true) == null && GatesAreaNames.ForLevel(61, false) == null,
            "Do not give script bank IDs a map label.");
        Need(GatesAreaNames.ForLevel(1, true) == "Middlegate" &&
            GatesAreaNames.ForLevel(12, false) == "C-2 · Oberwelt" &&
            GatesAreaNames.ForLevel(18, true) == "Cavern under Middlegate" &&
            GatesAreaNames.ForLevel(34, true) == "E-1 · Surface" &&
            GatesAreaNames.ForLevel(45, false) == "Ebene des Wassers" &&
            GatesAreaNames.ForLevel(52, true) == "Great Luxus Palace Royale · Basement 1" &&
            GatesAreaNames.ForLevel(60, true) == "Castle Xabran",
            "Game IDs, surface split, planes and castle levels retain their original ordering.");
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
        sample[0] = 0;
        sample[lead - 4081] = (byte)'N';
        sample[lead - 4131] = 0;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(5, 0), pos.Level) == DungeonTileFeature.AreaExit &&
            geometry.TileFeatureAt(new Point(7, 12), pos.Level) == DungeonTileFeature.None,
            "The town gate is attached only to its verified approach.");
        sample[0] = 11;
        sample[lead - 4131] = 1;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(7, 12), pos.Level) == DungeonTileFeature.AreaExit &&
            geometry.TileFeatureAt(new Point(5, 0), pos.Level) == DungeonTileFeature.None,
            "The matching surface entry has its own area and tile.");
        sample[0] = 12;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(7, 12), pos.Level) == DungeonTileFeature.None,
            "Unrelated maps do not get a town marker.");
        Need(DungeonPosition.TryDecode(1, 5, 0, out var townGate, GatesDosMap.AreaCount), "Valid town gate.");
        Need(DungeonPosition.TryDecode(12, 391, 3, out var surfaceGate, GatesDosMap.AreaCount), "Valid surface gate.");
        Need(DungeonPosition.TryDecode(12, 392, 3, out var wrongTile, GatesDosMap.AreaCount), "Valid unrelated tile.");
        Need(DungeonPosition.TryDecode(12, 391, 2, out var promptFacing, GatesDosMap.AreaCount), "The engine may keep the pre-prompt direction.");
        Need(GatesDosMap.IsKnownPassage(townGate, surfaceGate) &&
             GatesDosMap.IsKnownPassage(surfaceGate, townGate) && GatesDosMap.IsKnownPassage(promptFacing, townGate) &&
             !GatesDosMap.IsKnownPassage(townGate, wrongTile),

            "Only the live-verified endpoints form a connection.");
        sample[0] = 0;
        sample[lead - 4131] = 0;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(8, 15), pos.Level) == DungeonTileFeature.StairsDown,
            "The stairs down remain distinct from the gate in Middlegate.");
        sample[0] = 17;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(15, 7), pos.Level) == DungeonTileFeature.StairsUp &&
            geometry.TileFeatureAt(new Point(14, 7), pos.Level) == DungeonTileFeature.None,
            "The stairs up belong to the verified cavern entrance tile only.");
        Need(DungeonPosition.TryDecode(1, 488, 3, out var townStairs, GatesDosMap.AreaCount), "Valid town stairs.");
        Need(DungeonPosition.TryDecode(18, 239, 1, out var cavernStairs, GatesDosMap.AreaCount), "Valid cavern stairs.");
        Need(GatesDosMap.IsKnownPassage(townStairs, cavernStairs) &&
             GatesDosMap.IsKnownPassage(cavernStairs, townStairs) &&
             !GatesDosMap.IsKnownPassage(cavernStairs, townGate),
             "Stairs learn only the paired source and destination.");
        sample[0] = 56;
        Need(GatesDosMap.TryDecode(sample, out pos, out geometry) &&
            geometry.TileFeatureAt(new Point(8, 15), pos.Level) == DungeonTileFeature.AreaExit,
            "The live Woodhaven interior entrance is anchored to its own map.");
        Need(DungeonPosition.TryDecode(57, 488, 2, out var castle, GatesDosMap.AreaCount), "Valid castle target.");
        Need(DungeonPosition.TryDecode(8, 35, 0, out var bridge, GatesDosMap.AreaCount), "Valid drawbridge.");
        Need(GatesDosMap.IsKnownPassage(bridge, castle) && GatesDosMap.IsKnownPassage(castle, bridge)
            && !GatesDosMap.IsKnownPassage(bridge, townStairs), "Only the verified drawbridge endpoints link.");
        int[] inns = [391, 73, 135, 487, 163];
        for (int area = 1; area <= 5; area++)
        {
            var places = GatesLandmarks.At(area);
            int inn = inns[area - 1];
            var marker = places.Single(p => p.LabelTile == inn);
            Need(marker.VisibleTile(new HashSet<int> { inn + 1 }) == null &&
                marker.VisibleTile(new HashSet<int> { inn }) == inn &&
                !string.IsNullOrEmpty(marker.Name(false)) && !string.IsNullOrEmpty(marker.Name(true)),
                "Public inn marks require discovery on their own map and have both UI labels.");
        }
        Need(GatesLandmarks.At(1).Count(p => p.Kind == LandsOfLorePlaceKind.Merchant) == 2 &&
            GatesLandmarks.At(8).Length == 0 && GatesLandmarks.At(57).Length == 0,
            "Town services do not create markers in the overworld or unverified castle rooms.");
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

    internal static void CaptureGeometry(int pid, string output)
    {
        using var proc = Process.GetProcessById(pid);
        using var source = DosBoxEobSession.TryConnectGates(proc) ?? throw new InvalidOperationException("No stock MM2.");
        Need(source.TryReadMap(out var pos, out var map), "Expected live MM2 pose.");
        var snapshot = (byte[])typeof(DosBoxEobSession).GetField("gatesSnapshot",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(source)!;
        // Capture geometry only. Do not retain character, quest or inventory bytes.
        var clean = new byte[snapshot.Length];
        foreach (int i in new[] { 0, 1, 2, GatesDosMap.Lead-3994, GatesDosMap.Lead-4081, GatesDosMap.Lead-4131 })
            clean[i] = snapshot[i];
        GatesDosMap.Signature.CopyTo(clean, GatesDosMap.Lead);
        snapshot.AsSpan(GatesDosMap.Lead+17942,512).CopyTo(clean.AsSpan(GatesDosMap.Lead+17942));
        snapshot.AsSpan(GatesDosMap.Cartography, GatesDosMap.AreaCount*32).CopyTo(clean.AsSpan(GatesDosMap.Cartography));
        System.IO.File.WriteAllBytes(output, clean);
        Console.WriteLine($"Captured {pos.Level}:{pos.Block} {pos.Facing}");
        for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
                for (int d = 0; d < 4; d++)
                    if (map.EdgeAt(new Point(x, 15-y), (DungeonFacing)d) == DungeonEdge.Door)
                        Console.WriteLine($"Closed: ({x},{y}) {(DungeonFacing)d}");
    }

    internal static void LiveAt(int pid, int area, int x, int y, DungeonFacing facing)
    {
        Need(x is >= 0 and < 16 && y is >= 0 and < 16, "MM2 coordinates must be within one 16×16 map.");
        using var process = Process.GetProcessById(pid);
        Need(process.ProcessName.Equals("DOSBox", StringComparison.OrdinalIgnoreCase), "Expected original DOSBox.");
        using var session = DosBoxEobSession.TryConnectGates(process)
            ?? throw new InvalidOperationException("The selected process did not expose a validated MM2 session.");
        Need(session.TryReadMap(out var pos, out var map), "The selected process did not expose a live map.");
        int block = (15 - y) * 32 + x;
        Need(pos.Level == area && pos.Block == block && pos.Facing == facing,
            $"Expected area {area} block {block} {facing}; read area {pos.Level} block {pos.Block} {pos.Facing}.");
        Console.WriteLine($"PASS MM2 live: {GatesAreaNames.ForLevel(area, true)} ({x},{y}) {facing}; " +
            $"native cartography: {map.NativeVisitsAreCurrent}, floor: {map.TileFeatureAt(pos.Tile, pos.Level)}, N/E/S/W: {map.EdgeAt(pos.Tile, DungeonFacing.North)}/" +
            $"{map.EdgeAt(pos.Tile, DungeonFacing.East)}/{map.EdgeAt(pos.Tile, DungeonFacing.South)}/{map.EdgeAt(pos.Tile, DungeonFacing.West)}");
    }

    private static void Need(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}



