#nullable enable
using System.Windows;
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

    // The engine commits changed door codes to BINGE7.MAD. The view's RAM
    // geometry can keep the pre-event code until an area reload. Accept the
    // native scratch state only if every other byte matches the live map.
    internal static bool MergeNativeDoorState(Span<byte> live,ReadOnlySpan<byte> scratch)
    {
        if(live.Length!=800 || scratch.Length!=804 || !scratch[..4].SequenceEqual(new byte[]{20,0,20,0}))
            return false;
        int changed=0;
        for(int i=0;i<live.Length;i++)
        {
            byte value=scratch[i+4];
            if(live[i]==value)continue;
            byte old=live[i];
            if((i&1)!=0 || !Doors.Any(d=>2*(d.Y*20+d.X)==i &&
                ((old==d.Shut && value==d.Open) || (old==d.Open && value==d.Shut))))
                return false;
            changed++;
        }
        if(changed==0)return false;
        foreach(var door in Doors)
        {
            int i=2*(door.Y*20+door.X);
            live[i]=scratch[i+4];
        }
        return true;
    }

    // The side identifies the axis, not the physical edge. Render every door
    // at the center of the tile which BINGE7.MAD updates, even when the stock
    // automap offsets its art. Static doors, locks and animation use one anchor.
    internal static (Point Start,Point End) DoorSpan(LevelMap map,int tile,int side,Point start,Point end)
    {
        if(map.Level!=BingeForge || map.NoteProfile!=Profile || map.Width!=Forge.Width ||
            map.Height!=Forge.Height || !Doors.Any(d=>tile==d.Y*map.Width+d.X && side==d.Side))
            return (start,end);
        Vector axis=end-start;
        Vector inset=new Vector(-axis.Y,axis.X)*.5;
        return (start+inset,end+inset);
    }

    private static readonly (int X,int Y,int Side,byte Icon)[] Chests=
    [
        (17,3,0,0x18),(11,4,1,0x19),(10,5,2,0x1a),
        (18,9,1,0x1b),(18,16,1,0x1c),(18,18,1,0x1d)
    ];

    // Native passage observed in both directions. 0x0e and 0x1b mean other
    // things elsewhere, so neither icon alone proves that a cell is a stair.
    internal const int ForgeStair = 2*20+15;
    internal const int DoubleLockTile = 2*20+13;
    internal static bool ShowsDoubleLock(LevelMap? map) =>
        map?.NoteProfile==Profile && map.Level==BingeForge && map.Tiles.Contains(DoubleLockTile) &&
        map.Wall(DoubleLockTile,0)==DungeonWallFeature.StarForgeDoubleLock;
    internal static void ApplyVerifiedStair(LevelMap map,Snapshot frame)
    {
        (int tile,byte icon,DungeonTileFeature feature) = frame.Area.Id switch
        {
            BingeForge => (ForgeStair,(byte)0x0e,DungeonTileFeature.StairsUp),
            1014 => (2*9+4,(byte)0x1b,DungeonTileFeature.StairsDown),
            _ => (-1,(byte)0,DungeonTileFeature.None)
        };
        if(tile>=0 && frame.Seen[tile]!=0 && frame.Map[2*tile]==icon && map.Tiles.Contains(tile))
            map.SavedFloors[tile]=feature;
    }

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
            if(code==shut)map.SavedWalls[edge]=tile==DoubleLockTile
                ? DungeonWallFeature.StarForgeDoubleLock : DungeonWallFeature.Keyhole;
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
