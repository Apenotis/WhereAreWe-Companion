#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using static WhereAreWe.Wpf.SchicksalsklingeDosLive;

namespace WhereAreWe.Wpf;

internal static class SchicksalsklingeMap
{
    internal static void Apply(LevelMap map,Snapshot frame,bool showSpoilers=false)
    {
        map.Tiles.Clear();
        map.SavedEdges.Clear();
        map.SavedWalls.Clear();
        map.SavedFloors.Clear();
        map.Markers.Clear();

        int width=frame.Width;
        var places=new Dictionary<int,string>();
        for(int p=0;!frame.Dungeon && p+6<=frame.Locations.Length;p+=6)
        {
            int xy=BinaryPrimitives.ReadUInt16LittleEndian(frame.Locations.AsSpan(p));
            if(xy==0xffff) break;
            int x=xy>>8,y=xy&255;
            if(x>=width || y>=16) continue;
            string? glyph=frame.Locations[p+2] switch
            {
                2=>"Te",3 or 7=>"In",4=>"He",5 or 8=>"St",9=>"Ma",11=>"Ha",14=>"De",
                17 when frame.Area==1 && frame.Locations[p+3]==45=>"Zw",_=>null
            };
            if(glyph!=null) places.TryAdd(y*width+x,glyph);
        }

        bool Valid(int x,int y)=>x>=0 && x<width && y>=0 && y<16;
        bool Seen(int x,int y)=>Valid(x,y) && (frame.Visited[y*4+(x>>3)]&(0x80>>(x&7)))!=0;
        int At(int x,int y)=>Valid(x,y)?frame.Tiles[y*width+x]:255;
        int CityClass(int raw)=>raw<=15 ? 0 : raw<=31 ? 1 : raw<=63 ? 2 : raw<=95 ? 3 :
            raw<=127 ? 4 : raw<=159 ? 5 : raw<=175 ? 6 : raw<=191 ? 7 : raw<=207 ? 8 : 9;
        bool StepCell(int raw)=>frame.Dungeon ? (raw>>4) is not (1 or 7 or 8 or 10 or 15) : CityClass(raw) is 0 or 7 or 8;
        var ds=new (int X,int Y)[]{(0,-1),(1,0),(0,1),(-1,0)};
        for(int y=0;y<16;y++)
        for(int x=0;x<width;x++)
        {
            int tile=y*width+x;
            if(!Seen(x,y) && tile!=frame.Block) continue;
            int value=At(x,y);
            bool symbol=places.TryGetValue(tile,out string? marker);
            bool door=frame.Dungeon && (value>>4) is 1 or 2;
            if(!StepCell(value) && !symbol && !door && tile!=frame.Block) continue;
            map.Tiles.Add(tile);
            if(symbol)map.Markers[tile]=marker!;
            for(int side=0;side<4;side++)
            {
                var (dx,dy)=ds[side];
                int adjacent=At(x+dx,y+dy);
                if(frame.Dungeon && (adjacent>>4) is 1 or 2)
                {
                    if(Seen(x+dx,y+dy))
                    {
                        bool closed=(adjacent>>4)==1;
                        int edge=tile*4+side;
                        map.SavedEdges[edge]=closed ? DungeonEdge.Door : DungeonEdge.DoorOpen;
                        int doorTile=(y+dy)*width+x+dx;
                        if(closed && !door && frame.LockTiles?.Contains(doorTile)==true)
                            map.SavedWalls[edge]=DungeonWallFeature.Keyhole;
                    }
                    else map.SavedEdges[tile*4+side]=DungeonEdge.Wall;
                }
                else if(!StepCell(adjacent)) map.SavedEdges[tile*4+side]=DungeonEdge.Wall;
                if(frame.Dungeon && adjacent>>4==8 &&
                    Seen(x+dx,y+dy))
                    map.SavedWalls[tile*4+side]=DungeonWallFeature.Chest;
            }
            if(frame.Dungeon)
            {
                var floor=(value>>4) switch
                {
                    3=>DungeonTileFeature.StairsDown,4=>DungeonTileFeature.StairsUp,
                    6=>DungeonTileFeature.Pit,_=>DungeonTileFeature.None
                };
                if(floor!=DungeonTileFeature.None)map.SavedFloors[tile]=floor;
                SchicksalsklingeSymbols.Add(map,frame,x,y,tile,showSpoilers);
            }
        }
        map.PreviewParty=frame.Block;
        map.PreviewFacing=frame.Facing;
    }

    internal static bool SameMap(Snapshot a,Snapshot b)=>
        a.Area==b.Area && a.Width==b.Width && a.FeatureFlags==b.FeatureFlags
        && ReferenceEquals(a.LockTiles,b.LockTiles) && a.Tiles.AsSpan().SequenceEqual(b.Tiles)
        && a.Visited.AsSpan().SequenceEqual(b.Visited) && a.Locations.AsSpan().SequenceEqual(b.Locations);
}
