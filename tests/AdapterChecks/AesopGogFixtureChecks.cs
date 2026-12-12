using System.Buffers.Binary;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;

internal static class AesopGogFixtureChecks
{
    internal static void Live(int pid, string expectedDoor = null)
    {
        using var target = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectAesop(target, Path.Combine(Path.GetTempPath(), "wa-eob3-native-fixtures")) ??
            throw new InvalidOperationException("No validated EOB III session.");
        Need(session.TryReadMap(out var position, out var map), "Missing active map.");
        Need(position.Level == 1, "Use a verified Warriors' Tomb position (area 1).");
        Need(map.TileFeatureAt(new Point(15, 14)) == DungeonTileFeature.StairsDown, "Missing real mausoleum stairs down.");
        Need(map.TileFeatureAt(new Point(15, 13)) == DungeonTileFeature.StairsUp, "Missing real mausoleum stairs up.");
        Need(map.TileFeatureAt(new Point(13, 16)) == DungeonTileFeature.AreaExit, "Missing real mausoleum exit.");
        Need(map.FeatureAt(new Point(17, 16), DungeonFacing.East) == DungeonWallFeature.None, "Decorative plaque became a control.");
        var blueDoor = map.EdgeAt(new Point(15, 12), DungeonFacing.West);
        Need(map.CenteredDoorAxes.Contains(398 * 2 + 1), "Verified two-face door not centered.");
        if (expectedDoor != null) Need(blueDoor.ToString() == expectedDoor, $"Blue-button door: expected {expectedDoor}, got {blueDoor}.");
        int doors = 0, controls = 0, plates = 0;
        for (int tile = 0; tile < 1024; tile++)
        {
            var point = new Point(tile % 32, tile / 32);
            if (map.TileFeatureAt(point) == DungeonTileFeature.PressurePlate) plates++;
            foreach (var face in Enum.GetValues<DungeonFacing>())
            {
                if (map.EdgeAt(point, face) is DungeonEdge.Door or DungeonEdge.DoorOpen) doors++;
                if (map.FeatureAt(point, face) is DungeonWallFeature.DoorButton or DungeonWallFeature.WallButton or DungeonWallFeature.Lever or DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff)
                    controls++;
            }
        }
        Need(doors > 0 && controls > 0 && plates > 0, "Missing real native fixtures.");
        Need(Enumerable.Range(0, 1024).All(i => !map.WasVisited(i)), "Native fixtures must not reveal exploration.");
        Console.WriteLine($"PASS EOB III GOG live {position.Level}/{position.Block}: {doors} door faces, {controls} control faces, {plates} visible plates; stairs, exit, plaque verified; blue-button door: {blueDoor}.");
    }

    internal static void LiveSymbol(int pid, int level, int x, int y, string face, string expected)
    {
        using var target = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectAesop(target, Path.Combine(Path.GetTempPath(), "wa-eob3-native-fixtures")) ??
            throw new InvalidOperationException("No validated EOB III session.");
        Need(session.TryReadMap(out var position, out var map) && position.Level == level, "Wrong active level.");
        var point = new Point(x, y);
        string actual = face == "floor" ? map.TileFeatureAt(point).ToString()
            : map.FeatureAt(point, Enum.Parse<DungeonFacing>(face)).ToString();
        Need(actual == expected, $"Symbol at {level}/{x},{y} {face}: expected {expected}, got {actual} (party {position.Block}).");
        Console.WriteLine($"PASS EOB III live symbol {level}/{x},{y} {face}: {actual}, party at {position.Block}.");
    }

    internal static void Profile(string archive)
    {
        var file = File.ReadAllBytes(archive);
        int directory = BitConverter.ToInt32(file, 24), entry = BitConverter.ToInt32(file, directory + 132 + 5 * 4);
        var cells = file.AsSpan(entry + 12, 1024);
        var memory = new byte[AesopGogFixtures.WindowLength];
        const int anchor = 0x62000;
        const int kernel = anchor + 18 - 243;
        int map = anchor + 18 + AesopGogLiveMap.RelocatedMapFromPosition;
        AesopGogLiveMap.Anchor.CopyTo(memory.AsSpan(anchor));
        memory[anchor + 18] = 14; memory[anchor + 19] = 16;
        memory[anchor + 20] = 1; memory[anchor + 21] = 1;
        cells.CopyTo(memory.AsSpan(map));
        memory.AsSpan(map + 1024, 2048).Fill(255);
        Need(DungeonPosition.TryDecode(1, 526, 1, out var expected), "Invalid fixture test position.");
        PutResource(memory, 0, 1382, kernel, 273);
        Put(memory, map, 1000, 2304, 15, 14, 15);
        Put(memory, map, 1001, 2208, 15, 16, 10);
        Put(memory, map, 1002, 2238, 16, 16, 15);
        Put(memory, map, 1003, 2247, 17, 16, 1);
        Put(memory, map, 1004, 2271, 15, 16, 8, 1001);
        Put(memory, map, 1005, 1997, 18, 16, 8);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var map1), "Valid live fixture snapshot rejected.");
        Need(map1.TileFeatureAt(new Point(15, 14)) == DungeonTileFeature.StairsDown, "Fixture staircase lost.");
        Need(map1.TileFeatureAt(new Point(16, 16)) == DungeonTileFeature.None, "Invisible plate leaked.");
        Need(map1.EdgeAt(new Point(14, 16), DungeonFacing.East) == DungeonEdge.Wall, "Concealed door leaked.");
        Need(map1.FeatureAt(new Point(17, 16), DungeonFacing.North) == DungeonWallFeature.Lever, "Neutral wall lever lost.");
        Need(map1.FeatureAt(new Point(17, 16), DungeonFacing.East) == DungeonWallFeature.None, "Plaque incorrectly classified.");
        const int nativeLeverData = 0x80000 + 32 * (1003 - 1000);
        W16(memory, nativeLeverData + 10, 0x0001);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var up) &&
             up.FeatureAt(new Point(17, 16), DungeonFacing.North) == DungeonWallFeature.LeverOff, "Observed lever-up state lost.");
        W16(memory, nativeLeverData + 10, 0x0010);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var down) &&
             down.FeatureAt(new Point(17, 16), DungeonFacing.North) == DungeonWallFeature.LeverOn, "Observed lever-down state lost.");
        W16(memory, nativeLeverData + 10, 0x8001);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var hidden) &&
             hidden.FeatureAt(new Point(17, 16), DungeonFacing.North) == DungeonWallFeature.None, "Invisible lever leaked.");
        const int leverDescriptorClass = 0x42000 + 1003 * 24 + 20;
        foreach (var (fixtureClass, nativeState, label) in new (int, int, DungeonWallFeature)[]
        {
            (2259, 1, DungeonWallFeature.Lever), (2259, 2, DungeonWallFeature.LeverOff),
            (2259, 16, DungeonWallFeature.LeverOn), (2244, 0, DungeonWallFeature.LeverOn),
            (2244, 1, DungeonWallFeature.LeverOff), (2244, 16, DungeonWallFeature.LeverOn), (2250, 0, DungeonWallFeature.LeverOn),
            (2250, 1, DungeonWallFeature.LeverOff), (2250, 16, DungeonWallFeature.LeverOn), (2253, 1, DungeonWallFeature.Lever)
        })
        {
            W32(memory, leverDescriptorClass, fixtureClass);
            W16(memory, nativeLeverData + 10, nativeState);
            Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var variants) &&
                 variants.FeatureAt(new Point(17, 16), DungeonFacing.North) == label, "Wrong native lever variant or unverified posture exposed.");
        }
        const int openDoorData = 0x80000 + 32 * (1001 - 1000);
        const int hiddenHandleData = 0x80000 + 32 * (1004 - 1000);
        W16(memory, hiddenHandleData + 10, 0x8000);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var stillConcealed) &&
            stillConcealed.EdgeAt(new Point(14, 16), DungeonFacing.East) == DungeonEdge.Wall, "Inactive secret handle leaked.");
        W16(memory, map + 1024 + (16 * 32 + 15) * 2, 1001);
        W16(memory, openDoorData + 8, 65535);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var closed) &&
            closed.EdgeAt(new Point(14, 16), DungeonFacing.East) == DungeonEdge.Door, "Visible closed door lost.");
        W16(memory, openDoorData + 10, 0x0013);
        Need(AesopGogFixtures.TryRead(memory, anchor, expected, out var open) &&
            open.EdgeAt(new Point(14, 16), DungeonFacing.East) == DungeonEdge.DoorOpen, "Observed native open-door state was not recognized.");
        W16(memory, openDoorData + 6, 1001);
        Need(!AesopGogFixtures.TryRead(memory, anchor, expected, out _), "Cycle in native objects accepted.");
        Console.WriteLine("PASS EOB III native fixture decoder: authenticated position, stairs, lever, door state, hidden objects and corrupt links.");
    }

    private static void PutResource(byte[] b, int slot, int kind, int body, int size = 16)
    {
        int hd = 0x42000 + slot * 24;
        W32(b, 0x1a1c0 + slot * 4, hd + AesopGogFixtures.WindowStart - 32);
        W32(b, hd, body - 4 + AesopGogFixtures.WindowStart - 32);
        W32(b, hd + 4, size);
        W32(b, hd + 8, 0x20);
        W32(b, hd + 20, kind);
    }
    private static void Put(byte[] b, int map, int slot, int kind, int x, int y, int faces, int next = 65535)
    {
        int data = 0x80000 + 32 * (slot - 1000);
        PutResource(b, slot, kind, data);
        W16(b, map + 1024 + (y * 32 + x) * 2, slot);
        b[data + 2] = (byte)x; b[data + 3] = (byte)y; b[data + 4] = 1; b[data + 5] = (byte)faces;
        W16(b, data + 6, next);
        W16(b, data + 8, 65535);
        if (next != 65535) W16(b, 0x80000 + 32 * (next - 1000) + 8, slot);
    }
    private static void W16(byte[] b, int i, int v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(i), (ushort)v);
    private static void W32(byte[] b, int i, int v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(i), (uint)v);
    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
