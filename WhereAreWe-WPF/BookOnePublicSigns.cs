#nullable enable
using System.IO;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class BookOnePublicSigns
{
    internal readonly record struct Sign(int Area, string Overlay, int Event, int DirectionTable, int NativeTile,
        int DirectionMask, DungeonTileFeature Feature)
    {
        internal int Block => (15 - NativeTile / 16) * 32 + NativeTile % 16;
    }

    // Public game prompts only, reconciled against the ScummVM MM1 map events and original GOG overlays.
    // These are locations, not claims that a passage is currently usable. Do not mark generic special
    // squares, combat, hidden traps or item/quest triggers as known fixtures.
    private static readonly Sign[] KnownSigns =
    [
        new(1, "SORPIGAL", 1, 75, 88, 0x3f, DungeonTileFeature.Hint),
        new(1, "SORPIGAL", 4, 75, 12, 0x0c, DungeonTileFeature.AreaExit),
        new(1, "SORPIGAL", 9, 75, 14, 0x03, DungeonTileFeature.StairsDown),
        new(1, "SORPIGAL", 18, 75, 4, 0xc0, DungeonTileFeature.Hint),
        new(1, "SORPIGAL", 19, 75, 166, 0xc0, DungeonTileFeature.Hint),
        new(1, "SORPIGAL", 20, 75, 233, 0x30, DungeonTileFeature.Hint),
        new(1, "SORPIGAL", 21, 75, 173, 0xc0, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 4, 68, 241, 0xc0, DungeonTileFeature.AreaExit),
        new(2, "PORTSMIT", 9, 68, 240, 0xc0, DungeonTileFeature.StairsDown),
        new(2, "PORTSMIT", 10, 68, 177, 0x30, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 11, 68, 236, 0x0c, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 12, 68, 193, 0x30, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 13, 68, 109, 0x30, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 15, 68, 97, 0x03, DungeonTileFeature.Hint),
        new(2, "PORTSMIT", 16, 68, 230, 0x0c, DungeonTileFeature.Hint),
        new(3, "ALGARY", 4, 73, 248, 0xc0, DungeonTileFeature.AreaExit),
        new(3, "ALGARY", 9, 73, 51, 0x0c, DungeonTileFeature.Hint),
        new(3, "ALGARY", 10, 73, 235, 0x30, DungeonTileFeature.Hint),
        new(3, "ALGARY", 11, 73, 203, 0x30, DungeonTileFeature.Hint),
        new(3, "ALGARY", 12, 73, 219, 0x30, DungeonTileFeature.Hint),
        new(3, "ALGARY", 15, 73, 10, 0x03, DungeonTileFeature.Teleporter),
        new(3, "ALGARY", 18, 73, 200, 0x0c, DungeonTileFeature.Hint),
        new(3, "ALGARY", 20, 73, 87, 0x30, DungeonTileFeature.Hint),
        new(3, "ALGARY", 21, 73, 202, 0x0c, DungeonTileFeature.Hint),
        new(4, "DUSK", 4, 80, 127, 0x30, DungeonTileFeature.AreaExit),
        new(4, "DUSK", 9, 80, 14, 0x03, DungeonTileFeature.StairsDown),
        new(4, "DUSK", 10, 80, 172, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 11, 80, 76, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 12, 80, 140, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 18, 80, 204, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 20, 80, 108, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 21, 80, 44, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 27, 80, 248, 0x03, DungeonTileFeature.Hint),
        new(4, "DUSK", 28, 80, 214, 0x30, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 4, 73, 112, 0x03, DungeonTileFeature.AreaExit),
        new(5, "ERLIQUIN", 9, 73, 127, 0x30, DungeonTileFeature.StairsDown),
        new(5, "ERLIQUIN", 10, 73, 102, 0x0c, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 11, 73, 131, 0xc0, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 12, 73, 100, 0x0c, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 18, 73, 107, 0x0c, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 20, 73, 133, 0xc0, DungeonTileFeature.Hint),
        new(5, "ERLIQUIN", 21, 73, 139, 0xc0, DungeonTileFeature.Hint),
        new(6, "CAVE1", 0, 72, 14, 0x3c, DungeonTileFeature.StairsUp),
        new(6, "CAVE1", 7, 72, 15, 0x0c, DungeonTileFeature.Teleporter),
        new(6, "CAVE1", 8, 72, 241, 0x0c, DungeonTileFeature.Hint),
        new(6, "CAVE1", 20, 72, 177, 0xc0, DungeonTileFeature.Hint),
        new(7, "CAVE2", 0, 78, 7, 0x03, DungeonTileFeature.AreaExit),
        new(7, "CAVE2", 1, 78, 68, 0x30, DungeonTileFeature.Teleporter),
        new(7, "CAVE2", 9, 78, 255, 0x03, DungeonTileFeature.Hint),
        new(8, "CAVE3", 0, 69, 8, 0x0c, DungeonTileFeature.StairsUp),
        new(8, "CAVE3", 1, 69, 0, 0x0c, DungeonTileFeature.Teleporter),
        new(9, "CAVE4", 0, 75, 112, 0x03, DungeonTileFeature.StairsUp),
        new(9, "CAVE4", 1, 75, 127, 0x30, DungeonTileFeature.StairsUp),
        new(10, "CAVE5", 0, 79, 14, 0x3c, DungeonTileFeature.StairsUp),
        new(10, "CAVE5", 1, 79, 207, 0x30, DungeonTileFeature.AreaExit),
        new(11, "CAVE6", 0, 85, 15, 0x0c, DungeonTileFeature.AreaExit),
        new(12, "CAVE7", 0, 65, 87, 0xcc, DungeonTileFeature.StairsUp),
        new(13, "CAVE8", 0, 69, 136, 0xcc, DungeonTileFeature.StairsUp),
        new(14, "CAVE9", 0, 74, 8, 0x3c, DungeonTileFeature.AreaExit),
        new(19, "AREAB1", 0, 61, 29, 0x30, DungeonTileFeature.AreaExit),
        new(19, "AREAB1", 3, 61, 93, 0x30, DungeonTileFeature.AreaExit),
        new(19, "AREAB1", 8, 61, 30, 0x03, DungeonTileFeature.AreaExit),
        new(20, "AREAB2", 1, 57, 72, 0xc0, DungeonTileFeature.AreaExit),
        new(20, "AREAB2", 2, 57, 153, 0x03, DungeonTileFeature.StairsDown),
        new(21, "AREAB3", 0, 60, 51, 0x0c, DungeonTileFeature.StairsDown),
        new(21, "AREAB3", 1, 60, 112, 0xc3, DungeonTileFeature.AreaExit),
        new(24, "AREAC2", 0, 65, 170, 0xc0, DungeonTileFeature.AreaExit),
        new(24, "AREAC2", 1, 65, 191, 0x30, DungeonTileFeature.AreaExit),
        new(26, "AREAC4", 0, 54, 221, 0xff, DungeonTileFeature.Teleporter),
        new(29, "AREAD3", 1, 54, 215, 0xc0, DungeonTileFeature.AreaExit),
        new(30, "AREAD4", 0, 55, 119, 0x0c, DungeonTileFeature.AreaExit),
        new(34, "AREAE4", 1, 56, 90, 0xc0, DungeonTileFeature.AreaExit),
        new(35, "DOOM", 1, 74, 7, 0x0c, DungeonTileFeature.AreaExit),
        new(36, "BLACKRN", 1, 62, 247, 0xc0, DungeonTileFeature.AreaExit),
        new(37, "BLACKRS", 1, 66, 112, 0x03, DungeonTileFeature.AreaExit),
        new(38, "QVL1", 2, 71, 96, 0xc0, DungeonTileFeature.StairsDown),
        new(39, "QVL2", 3, 70, 111, 0x0c, DungeonTileFeature.StairsUp),
        new(40, "RWL1", 1, 70, 23, 0x3c, DungeonTileFeature.StairsUp),
        new(40, "RWL1", 2, 70, 24, 0x0c, DungeonTileFeature.StairsDown),
        new(41, "RWL2", 3, 74, 24, 0xc3, DungeonTileFeature.StairsUp),
        new(42, "ENF1", 1, 76, 136, 0xc0, DungeonTileFeature.StairsUp),
        new(42, "ENF1", 2, 76, 193, 0x03, DungeonTileFeature.StairsDown),
        new(42, "ENF1", 16, 76, 35, 0x03, DungeonTileFeature.Hint),
        new(42, "ENF1", 17, 76, 221, 0xc0, DungeonTileFeature.Hint),
        new(42, "ENF1", 18, 76, 56, 0x0c, DungeonTileFeature.Hint),
        new(42, "ENF1", 19, 76, 45, 0x30, DungeonTileFeature.Hint),
        new(42, "ENF1", 20, 76, 230, 0x03, DungeonTileFeature.Hint),
        new(43, "ENF2", 15, 76, 193, 0x30, DungeonTileFeature.StairsUp),
        new(44, "WHITEW", 1, 60, 143, 0xff, DungeonTileFeature.AreaExit),
        new(45, "DRAGAD", 1, 62, 247, 0xc0, DungeonTileFeature.AreaExit),
        new(45, "DRAGAD", 2, 62, 164, 0x0c, DungeonTileFeature.StairsDown),
        new(46, "UDRAG1", 1, 73, 0, 0x03, DungeonTileFeature.AreaExit),
        new(46, "UDRAG1", 3, 73, 164, 0xc0, DungeonTileFeature.StairsUp),
        new(46, "UDRAG1", 4, 73, 247, 0x03, DungeonTileFeature.StairsDown),
        new(46, "UDRAG1", 16, 73, 70, 0x0c, DungeonTileFeature.Hint),
        new(46, "UDRAG1", 18, 73, 172, 0xc0, DungeonTileFeature.Hint),
        new(47, "UDRAG2", 2, 58, 248, 0x03, DungeonTileFeature.StairsDown),
        new(47, "UDRAG2", 3, 58, 247, 0x30, DungeonTileFeature.StairsUp),
        new(48, "UDRAG3", 3, 77, 248, 0x30, DungeonTileFeature.StairsUp),
        new(50, "ALAMAR", 1, 74, 112, 0x03, DungeonTileFeature.AreaExit),
        new(51, "PP1", 1, 75, 0, 0x0f, DungeonTileFeature.AreaExit),
        new(51, "PP1", 2, 75, 49, 0x30, DungeonTileFeature.StairsDown),
        new(51, "PP1", 3, 75, 93, 0xc0, DungeonTileFeature.StairsDown),
        new(51, "PP1", 4, 75, 77, 0xcc, DungeonTileFeature.StairsDown),
        new(52, "PP2", 2, 71, 48, 0x0c, DungeonTileFeature.StairsDown),
        new(52, "PP2", 3, 71, 49, 0x03, DungeonTileFeature.StairsUp),
        new(53, "PP3", 3, 58, 48, 0xc0, DungeonTileFeature.StairsUp),
        new(53, "PP3", 4, 58, 93, 0x0c, DungeonTileFeature.StairsUp),
        new(54, "PP4", 3, 66, 77, 0xcc, DungeonTileFeature.StairsUp),
    ];

    internal static Sign[] Read(string? executable)
    {
        if (BookOneDosItems.Read(executable).Length == 0 || Path.GetDirectoryName(executable) is not { } folder)
            return [];
        try
        {
            var mazeInfo = new FileInfo(Path.Combine(folder, "MAZEDATA.DTA"));
            if (!mazeInfo.Exists || mazeInfo.Length != BookOneDosMap.MapLimit * 512) return [];
            var maze = File.ReadAllBytes(mazeInfo.FullName);
            var results = new List<Sign>(KnownSigns.Length);
            foreach (var group in KnownSigns.GroupBy(s => s.Overlay))
            {
                var info = new FileInfo(Path.Combine(folder, group.Key + ".OVR"));
                if (!info.Exists || info.Length is < 14 or > 65536) continue;
                var overlay = File.ReadAllBytes(info.FullName);
                results.AddRange(group.Where(sign => Matches(sign, maze, overlay)));
            }
            return results.ToArray();
        }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    internal static bool Matches(Sign sign, ReadOnlySpan<byte> maze, ReadOnlySpan<byte> overlay) =>
        maze.Length == BookOneDosMap.MapLimit * 512 &&
        (maze[(sign.Area - 1) * 512 + 256 + sign.NativeTile] & 0x80) != 0 &&
        BookOneQuestAnchors.MatchesOverlay(overlay, sign.Event, sign.DirectionTable, sign.NativeTile, sign.DirectionMask);
}
