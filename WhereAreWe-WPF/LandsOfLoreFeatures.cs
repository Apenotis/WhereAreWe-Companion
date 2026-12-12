#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// Labels were checked against the German and English CD automap legend.
// WLL class values and CD script witnesses are game data, not EOB wall IDs.
internal sealed class LandsOfLoreFeatures
{
    internal const int Cells=1024, WallBytes=Cells*4;
    private readonly byte[] flags=new byte[256];
    private readonly bool[] spinTiles=new bool[256];
    private readonly bool[] secretPassage=new bool[256];
    private readonly bool[] noAutomapFloor=new bool[256];
    private readonly DungeonWallFeature[] wallKinds=new DungeonWallFeature[256];
    private readonly DungeonTileFeature[] floorKinds=new DungeonTileFeature[256];
    private readonly (int From,int Target)[] warnings;
    private readonly LandsOfLorePlace[] places;
    private readonly (int From,int Target,int Physical,int FaceMask)? barrier;
    private readonly int area;

    internal LandsOfLoreFeatures(int area,ReadOnlySpan<byte> wll,ReadOnlySpan<byte> legend,
        IReadOnlyDictionary<int,(string? German,string? English)>? placeNames=null)
    {
        if(wll.Length<14 || (wll.Length-2)%12!=0) throw new InvalidDataException("Invalid Lands of Lore wall definitions.");
        this.area=area;
        Array.Fill(flags,(byte)1);
        for(int p=2;p<wll.Length;p+=12)
        {
            int id=Word(wll,p);
            if(id>=256) throw new InvalidDataException("Invalid Lands of Lore wall ID.");
            int shape=Word(wll,p+4), spec=wll[p+6], nativeFlags=wll[p+8], rawMap=wll[p+10], kind=rawMap&31;
            bool door=(nativeFlags&8)!=0;
            spinTiles[id]=kind==23; // Native Spin Square / Drehplatte.
            secretPassage[id]=kind==22; // Native Secret Wall / Geheimgang (S).
            noAutomapFloor[id]=(rawMap&0xc0)!=0;
            flags[id]=door ? (byte)(8+((nativeFlags&0x10)!=0?1:0))
                : (byte)(((nativeFlags&1)==0 && (rawMap&0xc0)==0)?1:0);
            wallKinds[id]=(spec,kind) switch
            {
                (5,_) => door ? DungeonWallFeature.DoorButton : DungeonWallFeature.WallButton,
                (_,14) or (6,_) => DungeonWallFeature.Niche,
                (2,15) => DungeonWallFeature.LeverOff,
                (3,15) => DungeonWallFeature.LeverOn,
                (2,_) or (3,_) when shape!=0 => spec==2 ? DungeonWallFeature.LeverOff : DungeonWallFeature.LeverOn,
                (_,15) when spec!=0 => door ? DungeonWallFeature.DoorButton : DungeonWallFeature.WallButton,
                _ => DungeonWallFeature.None
            };
            floorKinds[id]=kind switch
            {
                10=>DungeonTileFeature.PressurePlate,
                11=>DungeonTileFeature.Pit,
                17=>DungeonTileFeature.Teleporter,
                25=>DungeonTileFeature.StairsUp,
                26=>DungeonTileFeature.StairsDown,
                _=>DungeonTileFeature.None
            };
            if(kind==18 && shape!=0) wallKinds[id]=DungeonWallFeature.Chest;
        }
        var available=new List<(int,int)>();
        var locations=new List<LandsOfLorePlace>();
        for(int p=0;p+12<=legend.Length && p<32*12;p+=12)
        {
            int sx=Word(legend,p),sy=Word(legend,p+2),icon=Word(legend,p+4);
            int gx=Word(legend,p+6),gy=Word(legend,p+8),label=Word(legend,p+10);
            if(gx==ushort.MaxValue) break;
            // The CD legend supplies both a drawing location and its discovery condition.
            // These barriers are stateful: the original map's label alone is not evidence that
            // the force field still exists. Read the actual wall faces changed by the INF script.
            if(label==0x41f0 && icon==4)
            {
                if((area,sx,sy,gx,gy)==(17,16,8,16,7)) barrier=(240,272,240,0x06);
                else if((area,sx,sy,gx,gy)==(24,10,24,10,24)) barrier=(778,778,746,0x0f);
            }
            if (icon < 10 && sx<32 && sy<32 && gx<32 && gy<32 &&
                LandsOfLorePlace.KnownNameIds.Contains(label) &&
                placeNames?.TryGetValue(label,out var placeName)==true)
                locations.Add(new(gy*32+gx,sy*32+sx,LandsOfLorePlace.Classify(label),placeName.German,placeName.English,icon));
            // Gas Smell / Warning Spirit are clues, not generic wall scripts.
            if(label is not (0x41ec or 0x41f7) || gx>=32 || gy>=32) continue;
            int reveal=gy*32+gx;
            int target=sx<32 && sy<32 && icon<32 ? sy*32+sx : reveal;
            available.Add((reveal,target));
        }
        warnings=available.ToArray();
        places=locations.Distinct().ToArray();
    }

    private static int Word(ReadOnlySpan<byte> b,int at)=>BinaryPrimitives.ReadUInt16LittleEndian(b[at..]);

    // These markers depend on exploration; the live map must refresh them even without wall changes.
    internal bool HasWarnings=>warnings.Length!=0 || barrier.HasValue;

    internal DungeonGeometry Decode(ReadOnlySpan<byte> walls,IReadOnlySet<int> visible)
    {
        if(walls.Length!=WallBytes) throw new InvalidDataException("Invalid Lands of Lore map.");
        var blocks=new byte[DungeonGeometry.BlockDataSize];
        var floor=new DungeonTileFeature[Cells];
        var perFace=new DungeonWallFeature[WallBytes];
        List<LandsOfLorePlace>? features=null;
        for(int tile=0;tile<Cells;tile++)
        {
            walls.Slice(tile*4,4).CopyTo(blocks.AsSpan(tile*12));
            bool spin=false;
            for(int side=0;side<4;side++)
            {
                int index=tile*4+side;
                int id=walls[index];
                spin|=spinTiles[id];
                perFace[index]=KnownWall(area,tile,side,id) ?? wallKinds[id];
                if(floor[tile]==DungeonTileFeature.None) floor[tile]=floorKinds[id];
            }
            if(spin)
                (features??=[]).Add(new(tile,tile,LandsOfLorePlaceKind.SpinSquare,"Drehplatte","Spin Square",23));

            // Native automap draws the far wall's WLL symbol on the visible
            // approach square, not on the square behind the wall. High bits
            // on the source's own faces suppress its floor, just as in-game.
            int start=tile*4;
            if(noAutomapFloor[walls[start]] || noAutomapFloor[walls[start+1]] ||
               noAutomapFloor[walls[start+2]] || noAutomapFloor[walls[start+3]]) continue;
            for(int side=0;side<4;side++)
            {
                int next=side switch
                {
                    0 when tile>=32 => tile-32,
                    1 when tile%32!=31 => tile+1,
                    2 when tile<992 => tile+32,
                    3 when tile%32!=0 => tile-1,
                    _ => -1
                };
                if(next>=0 && secretPassage[walls[next*4+(side^2)]])
                    (features??=[]).Add(new(tile,tile,LandsOfLorePlaceKind.SecretPassage,
                        "Geheimgang","Secret passage",22,side));
            }
        }
        // Place hints only when the game would reveal them, and never add tiles.
        foreach(var (from,target) in warnings)
        {
            if(!visible.Contains(from)) continue;
            int on=visible.Contains(target)?target:from;
            if(floor[on]==DungeonTileFeature.None) floor[on]=DungeonTileFeature.Hint;
        }
        if(barrier is { } field && visible.Contains(field.From))
        {
            bool raised=false;
            for(int face=0;face<4;face++)
                raised |= (field.FaceMask & (1<<face))!=0 && walls[field.Physical*4+face]==47;
            int on=visible.Contains(field.Target)?field.Target:field.From;
            if(raised && floor[on]==DungeonTileFeature.None) floor[on]=DungeonTileFeature.WallOfForce;
        }
        return new DungeonGeometry(blocks,flags,distinguishOpenDoors:true,floorFeatures:floor,explicitWallFaces:perFace)
        { LorePlaces=features==null?places:[..places,..features] };
    }

    // Only the exact CD wall/face is marked. All other scripted controls remain unknown
    // unless WLL classifies them. Scripts of these blocks explicitly test or use a lock.
    private static DungeonWallFeature? KnownWall(int level,int block,int face,int id) => (level,block,face,id) switch
    {
        (8,81,2,48) or (8,538,0,49) or (13,343,1,47) or (15,117,0,40)
            or (15,424,2,47) or (16,236,0,47) or (16,358,0,60) or (16,360,0,47) => DungeonWallFeature.Keyhole,
        (12,208,2,61) => DungeonWallFeature.Inscription,
        _=>null
    };
}
