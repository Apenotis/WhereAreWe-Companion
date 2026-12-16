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
        map.CenteredTileDoors.Clear();
        map.SavedWalls.Clear();
        map.SavedFloors.Clear();
        map.Markers.Clear();
        map.ThorwalBuildings = !frame.Dungeon && frame.Area==1 ? new() : null;
        map.ThorwalMarketSites.Clear();
        map.ThorwalTerrain.Clear();

        int width=frame.Width;
        var informerHouses=new HashSet<int>();
        var places=new Dictionary<int,string>();
        var buildingSites=new Dictionary<int,byte>();
        var marketSites=new Dictionary<int,byte>();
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
            int block=y*width+x;
            if(glyph!=null) places.TryAdd(block,glyph);
            byte kind=frame.Locations[p+2];
            if(kind==13)informerHouses.Add(block);
            if(map.ThorwalBuildings!=null && kind==9)
                marketSites.TryAdd(block,frame.Locations[p+3]);
            // Only native establishment records prove a building site. The
            // blocked-cell bit alone cannot distinguish a house from scenery.
            if(map.ThorwalBuildings!=null && kind is 2 or 3 or 4 or 5 or 7 or 8 or 11)
                buildingSites.TryAdd(block,kind);
        }

        bool Valid(int x,int y)=>x>=0 && x<width && y>=0 && y<16;
        bool Seen(int x,int y)=>Valid(x,y) && (frame.Visited[y*4+(x>>3)]&(0x80>>(x&7)))!=0;
        // The DOS location table identifies the house but not whether tavern directions
        // were shown. Keep the coordinate only for an explicitly requested, explored pin.
        map.BladeInformerTile=informerHouses.Count==1 && informerHouses.First() is int house &&
            Seen(house%width,house/width) ? house : null;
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
            if(map.ThorwalBuildings!=null && Seen(x,y) && !symbol)
            {
                // The native automap marks class 6 blue, class 7 green;
                // classes 1–5 select the four city house texture sets.
                var terrain=CityClass(value) switch
                {
                    6=>ThorwalGround.Water, 7=>ThorwalGround.Grass,
                    >=1 and <=5=>ThorwalGround.HouseBlock, _=>ThorwalGround.None
                };
                if(terrain!=ThorwalGround.None)map.ThorwalTerrain[tile]=terrain;
            }
            if(!StepCell(value) && !symbol && !door && tile!=frame.Block) continue;
            map.Tiles.Add(tile);
            if(door)
            {
                // In Blade both approach edges carry the same door TILE. Keep
                // those edges for topology/legend, but paint just one in its middle.
                int Score(int dx,int dy) =>
                    (StepCell(At(x-dx,y-dy)) || (At(x-dx,y-dy)>>4)==1 ? 1 : 0) +
                    (StepCell(At(x+dx,y+dy)) || (At(x+dx,y+dy)>>4)==1 ? 1 : 0);
                int axis=Score(1,0)>Score(0,1)?1:0;
                bool closed=(value>>4)==1;
                map.CenteredTileDoors[tile*2+axis]=(closed?DungeonEdge.Door:DungeonEdge.DoorOpen,
                    closed && frame.LockTiles?.Contains(tile)==true);
            }
            if(symbol)map.Markers[tile]=marker!;
            if(buildingSites.TryGetValue(tile,out byte building)) map.ThorwalBuildings![tile]=building;
            if(marketSites.TryGetValue(tile,out byte market)) map.ThorwalMarketSites[tile]=market;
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
