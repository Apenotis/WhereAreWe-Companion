#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using WhereAreWe.EyeOfTheBeholder;
using static WhereAreWe.Wpf.SchicksalsklingeDosLive;

namespace WhereAreWe.Wpf;

internal static class SchicksalsklingeSymbols
{
    // Floor, tile, facing of the five scripted passages in the Old Fortress.
    private static readonly (int Pos,int Side)[] SecretDoors=
        [(0x040b,1),(0x0b07,1),(0x1109,2),(0x170a,3),(0x2e05,0)];

    internal static void Add(LevelMap map,Snapshot frame,int x,int y,int tile,bool showSpoilers)
    {
        int dungeon=(frame.Area-1000)/16, floor=(frame.Area-1000)%16;
        int pos=floor*4096+x*256+y;
        switch(dungeon)
        {
            case 2:
                if(pos==0x1c05)map.SavedWalls[tile*4]=DungeonWallFeature.Inscription;
                if(pos==0x1405)map.SavedWalls[tile*4+2]=DungeonWallFeature.Inscription;
                break;
            case 3:
                if(pos==0x090b)map.SavedWalls[tile*4+3]=Lever(frame.FeatureFlags,1);
                if(pos==0x130b)map.SavedWalls[tile*4+1]=Lever(frame.FeatureFlags,2);
                break;
            case 8:
                if(pos==0x0b0b)map.SavedWalls[tile*4+3]=DungeonWallFeature.Lever;
                break;
            case 14:
                for(int i=0;i<SecretDoors.Length;i++)
                {
                    if(SecretDoors[i].Pos!=pos)continue;
                    int state=(frame.FeatureFlags>>(2*i))&3;
                    int edge=tile*4+SecretDoors[i].Side;
                    if(state!=0)
                        map.SavedEdges[edge]=state==1 ? DungeonEdge.Door : DungeonEdge.DoorOpen;
                    else if(showSpoilers && map.SavedEdges.GetValueOrDefault(edge)==DungeonEdge.Wall)
                        map.SavedWalls[edge]=DungeonWallFeature.SecretDoorSpoiler;
                    break;
                }
                // Visible storerooms in the game's own facing-dependent interaction.
                if(pos==0x0706)map.SavedWalls[tile*4]=DungeonWallFeature.Chest;
                if(pos==0x060b)map.SavedWalls[tile*4+1]=DungeonWallFeature.Chest;
                if(pos==0x1d0d || pos==0x240d)
                    map.SavedFloors.TryAdd(tile,DungeonTileFeature.StairsDown);
                if((pos==0x1d0a && (frame.FeatureFlags&(1<<10))!=0) ||
                   (pos==0x0d07 && (frame.FeatureFlags&(1<<11))!=0))
                    map.SavedFloors.TryAdd(tile,DungeonTileFeature.Hint);
                break;
            case 15:
                if(pos==0x1801)map.SavedWalls[tile*4]=DungeonWallFeature.Lever;
                if(pos==0x1805)map.SavedWalls[tile*4+2]=DungeonWallFeature.Lever;
                break;
        }
    }

    private static DungeonWallFeature Lever(int flags,int mask)=>
        (flags&mask)==0 ? DungeonWallFeature.LeverOff : DungeonWallFeature.LeverOn;

    // Optional lock metadata. The archive stays local and is opened read-only once per
    // attached session. Different editions keep the normal door icons without this overlay.
    internal static IReadOnlyDictionary<int,HashSet<int>> ReadLockTables(string? folder)
    {
        var result=new Dictionary<int,HashSet<int>>();
        if(folder is null)return result;
        string path=Path.Combine(folder,"DSA1","SCHICK.DAT");
        bool isEnglish=false;
        if(!File.Exists(path))
        {
            path=Path.Combine(folder,"BLADE.DAT");
            isEnglish=true;
        }
        try
        {
            if(!File.Exists(path) || new FileInfo(path).Length is <4_000_000 or >6_000_000)return result;
            byte[] archive=File.ReadAllBytes(path);
            if(!Convert.ToHexString(SHA256.HashData(archive)).Equals(
                isEnglish?"392545C035127C7F533A0D006EF07BF93318907824A961764B54A8D10136E1B7":
                "0E596E18DA7C890001A046EB203CEBBF63B15F253A1672E85D86DDE75F2AF981",StringComparison.Ordinal))
                return result;
            for(int dungeon=1;dungeon<=15;dungeon++)
            {
                int entry=(0x100+dungeon)*4;
                int start=BinaryPrimitives.ReadInt32LittleEndian(archive.AsSpan(entry));
                int end=BinaryPrimitives.ReadInt32LittleEndian(archive.AsSpan(entry+4));
                if(start<0 || end>archive.Length || end-start<4)continue;
                int low=BinaryPrimitives.ReadUInt16LittleEndian(archive.AsSpan(start));
                int high=BinaryPrimitives.ReadUInt16LittleEndian(archive.AsSpan(start+2));
                if(high<low || high>end-start-4 || (high-low)%5!=0)continue;
                for(int i=start+4+low;i+5<=start+4+high;i+=5)
                {
                    int pos=BinaryPrimitives.ReadUInt16LittleEndian(archive.AsSpan(i));
                    if(pos==0xffff)break;
                    // Zero records are also used by scripted objects and treasure.
                    if((pos&0xff)>15 || archive[i+2]==0 || archive[i+3]==0xff)continue;
                    int area=1000+dungeon*16+(pos>>12), tile=(pos&15)*16+((pos>>8)&15);
                    if(!result.TryGetValue(area,out var tiles))result[area]=tiles=new();
                    tiles.Add(tile);
                }
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
        return result;
    }
}

