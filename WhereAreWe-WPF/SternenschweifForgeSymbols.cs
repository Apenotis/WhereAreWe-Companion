#nullable enable
using WhereAreWe.EyeOfTheBeholder;
using static WhereAreWe.Wpf.SternenschweifDosLive;

namespace WhereAreWe.Wpf;

internal static class SternenschweifForgeSymbols
{
    // BINGE7.MAD stores the current automap icon, not a generic door bit.
    // These are the observed stock/changed icon pairs at the original door events.
    // For ordinary passage tiles no symbol is inferred from the icon alone.
    private static readonly (int X,int Y,int Side,byte Shut,byte Open)[] Doors=
    [
        (9,2,0,0x0f,0x34),(14,4,3,0x10,0x33),(12,7,3,0x11,0x33),
        (16,8,0,0x12,0x34),(15,9,3,0x13,0x33),(17,15,0,0x14,0x34),
        (13,2,0,0x17,0x35)
    ];

    private static readonly (int X,int Y,int Side,byte Icon)[] Chests=
    [
        (17,3,0,0x18),(11,4,1,0x19),(10,5,2,0x1a),
        (18,9,1,0x1b),(18,16,1,0x1c),(18,18,1,0x1d)
    ];

    internal static void Apply(LevelMap map,Snapshot frame)
    {
        int w=frame.Area.Width;
        foreach(var (x,y,side,shut,open) in Doors)
        {
            int tile=y*w+x;
            if(frame.Seen[tile]==0)continue;
            byte code=frame.Map[tile*2];
            if(code!=shut && code!=open)continue;
            int edge=tile*4+side;
            map.SavedEdges[edge]=code==shut ? DungeonEdge.Door : DungeonEdge.DoorOpen;
            if(code==shut)map.SavedWalls[edge]=DungeonWallFeature.Keyhole;
        }
        foreach(var (x,y,side,icon) in Chests)
        {
            int tile=y*w+x;
            if(frame.Seen[tile]==0 || frame.Map[tile*2]!=icon)continue;
            int approach=side switch {0=>tile+w,1=>tile-1,2=>tile-w,_=>tile+1};
            if(map.Tiles.Contains(approach))map.SavedWalls[approach*4+side]=DungeonWallFeature.Chest;
        }
    }
}
