#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.Wpf;

internal sealed class RivaDosLive : IDisposable
{
    internal const string Profile="ShadowsOverRiva", Title="Das Schwarze Auge: Schatten über Riva";
    internal const int City=1, GridSize=424, Stride=106, PackedLength=GridSize*Stride;
    internal sealed record Area(int Id,int PixelWidth,int PixelHeight,int OriginX,int OriginY,string Asset,string German,string English)
    {
        internal int Width=>(PixelWidth+2)/3;
        internal int Height=>(PixelHeight+2)/3;
        internal int PackedStride=>(Width+3)/4;
        internal int Level=>Id+1;
    }
    // German DOS 1.12 automap chapter order. Area 12 has no native artwork.
    // The live header must match the area ID, asset ID, dimensions and world origin.
    private static readonly Area?[] Areas=
    [
        new(0,1272,1272,-1700,-2195,"RI_MAP.AIF","Hafenstadt Riva","City of Riva"),
        new(1,720,720,-485,-375,"KA1_MAP.AIF","Erste Kanalanlage von Riva","First sewers of Riva"),
        new(2,260,450,-800,-1485,"KA2_MAP.AIF","Zweite Kanalanlage von Riva","Second sewers of Riva"),
        new(3,310,280,-2235,-945,"KA3_MAP.AIF","Dritte Kanalanlage von Riva","Third sewers of Riva"),
        new(4,600,600,-25,-2660,"NA1_MAP.AIF","Sumpf vor Riva","Swamp outside Riva"),
        new(5,860,1260,-550,-3800,"NA2_MAP.AIF","Umland von Riva","Outskirts of Riva"),
        new(6,626,626,-1825,-1610,"FE_MAP.AIF","Feste zu Riva","Fortress of Riva"),
        new(7,621,381,-1540,-2500,"AB1_MAP.AIF","Hafenbecken","Harbor basin"),
        new(8,120,240,-305,-705,"AB2_MAP.AIF","Wrack der Abendstern","Wreck of the Even Star"),
        new(9,125,184,-185,-365,"AB3_MAP.AIF","Keller im Hafenbecken","Cellar beneath the harbor"),
        new(10,300,360,-900,-1700,"FI1_MAP.AIF","Bau der Königin","The queen's lair"),
        new(11,600,580,-800,-2100,"FI2_MAP.AIF","Gemächer der Königin","The queen's chambers"),
        null,
        new(13,271,283,-650,-715,"BO1_MAP.AIF","Boronsacker","Boron's Field"),
        new(14,296,296,-930,-680,"BO2_MAP.AIF","Gruft unter dem Boronsacker","Crypt beneath Boron's Field"),
        new(15,462,462,-50,-2245,"ZW1_MAP.AIF","Zwergenbinge: Ebene 1","Dwarven mine: level 1"),
        new(16,320,330,-680,-945,"ZW2_MAP.AIF","Zwergenbinge: Ebene 2","Dwarven mine: level 2"),
        new(17,260,251,-745,-1635,"ZW3_MAP.AIF","Zwergenbinge: Ebene 3","Dwarven mine: level 3"),
        new(18,280,220,-110,-1000,"MA1_MAP.AIF","Garten des Magiers","The wizard's garden"),
        new(19,365,365,-555,-1320,"MA2_MAP.AIF","Magierturm: 1. Etage","Wizard's tower: first floor"),
        new(20,335,335,-380,-1165,"MA3_MAP.AIF","Magierturm: 2. Etage","Wizard's tower: second floor"),
        new(21,470,510,-750,-1805,"MA4_MAP.AIF","Magierturm: 3. Etage","Wizard's tower: third floor"),
        new(22,610,500,-1160,-2000,"MA5_MAP.AIF","Magierturm: 4. Etage","Wizard's tower: fourth floor"),
        new(23,341,194,-900,-495,"SC1_MAP.AIF","Windsbraut: zweites Unterdeck","Wind's Bride: second lower deck"),
        new(24,341,194,-1020,-470,"SC2_MAP.AIF","Windsbraut: erstes Unterdeck","Wind's Bride: first lower deck"),
        new(25,194,194,-155,-480,"SC3_MAP.AIF","Windsbraut: Oberdeck","Wind's Bride: upper deck"),
        new(26,105,105,-330,-140,"MH_MAP.AIF","Markthalle","Market hall"),
        new(27,600,545,-1350,-1470,"FIX_MAP.AIF","Labyrinth der Königin","The queen's maze")
    ];

    internal static bool SupportsCompanionDungeonMap(int id) =>
        id is >=1 and <=3 or 6 or >=8 and <=11 or >=14 and <=17 or >=19 and <=24 or 27;

    internal static Area? MapArea(int id)=>id>=0&&id<Areas.Length?Areas[id]:null;
    private readonly record struct Layout(int Anchor,int PartyAnchor,int Groups,int ActiveGroup,int AutoMap,bool English);
    // Verified Steam DOS executables. The packed automap and party formats agree; the globals do not.
    private static readonly Layout[] Layouts =
    [
        new(0x1a01ec,0x1a6344,0x1bfdbc,0x1c0004,0x1c2a84,false),
        new(0x1991ec,0x19f1b8,0x1b8674,0x1b88bc,0x1bb33c,true)
    ];
    private const int GroupSize=0x61, HeaderSize=0x2cc8+0x33;
    private readonly Layout layout;
    internal bool IsEnglishEdition=>layout.English;
    private static ReadOnlySpan<byte> MapSignature=>@"p:\riva\source\cpp\amap.cpp"u8;
    private static ReadOnlySpan<byte> PartySignature=>@"p:\riva\source\cpp\party4.cpp"u8;
    private static readonly Regex Caption=new(@"\bProgram:\s+RIVA(?:\.EXE)?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private readonly SafeProcessHandle handle;
    private readonly IntPtr window;
    internal IntPtr OverlayWindow => window;
    internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);
    [DllImport("kernel32.dll")]
    private static extern uint GetProcessId(SafeProcessHandle process);
    private readonly long program, region, regionLength;
    private readonly byte[] state=new byte[HeaderSize], verify=new byte[HeaderSize];
    private readonly byte[] grids=new byte[10], fog=new byte[PackedLength], terrain=new byte[PackedLength];
    private Snapshot? prior;
    private byte[] packedGrid=[];
    private readonly Dictionary<int,RivaCityArtwork?> extraArtwork=new();
    internal RivaCityArtwork? ArtworkFor(int id)
    {
        if(id==0)return Artwork;
        if(!extraArtwork.TryGetValue(id,out var art))
        {
            var area=MapArea(id);
            extraArtwork[id]=art=area==null ? null : RivaCityArtwork.LoadArea(assetArchive,area);
        }
        return art;
    }
    internal RivaCityArtwork? Artwork { get; private set; }
    private string? assetArchive;
    private string[]? spellMenuNames;
    internal string[] SpellMenuNames => spellMenuNames ??= RivaNativeSpellNames.Load(assetArchive,IsEnglishEdition);
    private RivaSaveObserver? checkpoints;
    internal bool TracksCheckpoints=>checkpoints!=null;
    internal RivaSaveObserver.Receipt? ObserveCheckpoint(Snapshot frame)=>checkpoints?.Poll(frame,Environment.TickCount64);
    internal string? HintArchive=>RivaWalkthrough.FindCompleteArchive(assetArchive);
    private RivaCityLandmarks.Place[]? landmarks;
    private RivaCryptSymbols? cryptSymbols;
    private RivaSecondSewerGates? gates;
    internal RivaSecondSewerGates SecondSewerGates=>gates??=RivaSecondSewerGates.Load(assetArchive);
    internal RivaCryptSymbols CryptSymbols => cryptSymbols ??= RivaCryptSymbols.Load(assetArchive);
    // DOSBox creates the city model when the party first goes outside.
    // Do not permanently cache a missing model if the session started underground.
    internal RivaCityLandmarks.Place[] Landmarks =>
        landmarks is {Length:>0} ? landmarks : landmarks=RivaCityLandmarks.Load(assetArchive);

    internal sealed record Snapshot(double X,double Y,ushort Angle,byte[] Fog,byte[] Terrain,int AreaId=0)
    {
        internal int Block=>(int)Y*GridSize+(int)X;
        internal int Level=>AreaId+1;
        internal bool SameTerrain(Snapshot other)=>AreaId==other.AreaId&&ReferenceEquals(Fog,other.Fog)&&ReferenceEquals(Terrain,other.Terrain);
    }
    private readonly record struct Head(uint Program,uint Fog,uint Terrain,double X,double Y,ushort Angle,Area Area);

    private RivaDosLive(SafeProcessHandle handle,IntPtr window,long program,long region,long length,Layout layout)=>
        (this.handle,this.window,this.program,this.region,regionLength,this.layout)=(handle,window,program,region,length,layout);

    internal bool IsOpen=>!handle.IsClosed && IsGame(window);
    private static bool IsGame(IntPtr hwnd)
    {
        var title=new StringBuilder(240);
        return hwnd!=IntPtr.Zero&&GetWindowText(hwnd,title,title.Capacity)>0&&Caption.IsMatch(title.ToString());
    }

    internal static RivaDosLive? Connect()
    {
        if(!Environment.Is64BitProcess || !OperatingSystem.IsWindows())return null;
        var processes=Process.GetProcessesByName("dosbox");
        RivaDosLive? result=null;
        try
        {
            foreach(var p in processes)
            {
                SafeProcessHandle? h=null;
                try
                {
                    if(!IsGame(p.MainWindowHandle))continue;
                    h=OpenProcess(0x410,false,p.Id);
                    if(h.IsInvalid || !FindProgram(h,out var baseAddress,out var region,out var bytes,out var layout))continue;
                    if(result!=null){result.Dispose();return null;}
                    result=new(h,p.MainWindowHandle,baseAddress,region,bytes,layout);h=null;
                    try
                    {
                        result.Artwork=RivaCityArtwork.Find(p.MainModule?.FileName,layout.English,out result.assetArchive);
                        if(result.assetArchive!=null && Directory.GetParent(result.assetArchive)?.Parent is {} install)
                        {
                            string saves=Path.Combine(install.FullName,"GAMES");
                            if(Directory.Exists(saves) && (new DirectoryInfo(saves).Attributes & FileAttributes.ReparsePoint)==0)
                                result.checkpoints=new RivaSaveObserver(saves,p.StartTime,layout.English);
                        }
                    }
                    catch (Win32Exception) { }
                }
                catch(Exception e) when(e is Win32Exception or InvalidOperationException) {}
                finally{h?.Dispose();}
            }
        }
        finally{foreach(var p in processes)p.Dispose();}
        return result;
    }

    private static bool FindProgram(SafeProcessHandle h,out long found,out long region,out long bytes,out Layout layout)
    {
        long cursor=0;
        found=region=bytes=0;layout=default;
        int budget=48*1024*1024;
        var infoSize=(UIntPtr)Marshal.SizeOf<MemoryRegion>();
        while(budget>0&&VirtualQueryEx(h,new(cursor),out var r,infoSize)!=UIntPtr.Zero)
        {
            long start=r.BaseAddress.ToInt64(),length=(long)r.RegionSize.ToUInt64();
            if(start+length<=cursor)break;
            cursor=start+length;
            if(r.State!=0x1000||r.Type!=0x20000||r.Protect is not (4 or 8)||length is <0x200000 or >0x4000000)continue;
            int n=(int)Math.Min(Math.Min(length,0x800000),budget);
            budget-=n;
            var data=new byte[n];
            if(!Read(h,start,data))continue;
            for(int i=0;i<n;)
            {
                int hit=data.AsSpan(i).IndexOf(MapSignature);
                if(hit<0)break;
                int absolute=i+hit;
                i=absolute+1;
                foreach(var candidate in Layouts)
                {
                    int b=absolute-candidate.Anchor;
                    if(b<0||b+candidate.AutoMap+0x33>n||
                       !data.AsSpan(b+candidate.PartyAnchor).StartsWith(PartySignature))continue;
                    if(found!=0)return false;
                    found=start+b;region=start;bytes=length;layout=candidate;
                }
            }
        }
        return found!=0;
    }

    internal bool TryRead(out Snapshot? snapshot)
    {
        snapshot=null;
        if(!IsOpen||!Read(handle,program+layout.Groups,state)||!DecodeHeader(state,out var first)||
           !ReadGrid(first,first.Fog,fog)||!ReadGrid(first,first.Terrain,terrain)||
           !Read(handle,program+layout.Groups,verify)||!DecodeHeader(verify,out var last)||
           (first.Program,first.Fog,first.Terrain,first.Area)!=(last.Program,last.Fog,last.Terrain,last.Area))
            return false;
        int x=(int)last.X,y=(int)last.Y;
        if(Cell(fog,x,y)==0 || Cell(terrain,x,y)==0)return false;
        var seen=prior!=null && fog.AsSpan().SequenceEqual(prior.Fog)?prior.Fog:fog.ToArray();
        var ground=prior!=null && terrain.AsSpan().SequenceEqual(prior.Terrain)?prior.Terrain:terrain.ToArray();
        snapshot=prior=new(last.X,last.Y,last.Angle,seen,ground,last.Area.Id);
        return true;
    }

    private bool DecodeHeader(byte[] b,out Head head)
    {
        head=default;
        int m=layout.AutoMap-layout.Groups;
        uint p=U32(b,layout.ActiveGroup-layout.Groups);
        if(p<0x200000||p>=0x2000000||MapArea(b[m]) is not { } area||
           !MatchesAreaHeader(area,U32(b,m+1),U16(b,m+0x0d),U16(b,m+0x0f),
               U16(b,m+0x1f),U16(b,m+0x21),I32(b,m+0x23),I32(b,m+0x27)))return false;
        uint baseAddress=(p-(uint)layout.Groups)&~0xfffu;
        int offset=(int)(p-baseAddress-layout.Groups);
        if(offset<0||offset%GroupSize!=0||offset/GroupSize>=6||
           b[offset+0x1c] is 0 or >7||U16(b,offset+0x25)!=area.Id)return false;
        double x=Project(I32(b,offset+0x2d),I32(b,m+0x23));
        double y=Project(I32(b,offset+0x35),I32(b,m+0x27));
        if(x<0||x>=area.Width||y<0||y>=area.Height)return false;
        uint f=U32(b,m+0x2b),t=U32(b,m+0x2f);
        if(f==t)return false;
        head=new(baseAddress,f,t,x,y,U16(b,offset+0x27),area);
        return true;
    }

    internal static bool MatchesAreaHeader(Area area,uint asset,int pixelsWide,int pixelsHigh,int cols,int rows,int originX,int originY)
        =>asset==0x310009+8u*area.Id && pixelsWide==area.PixelWidth && pixelsHigh==area.PixelHeight &&
          cols==area.Width && rows==area.Height && originX==area.OriginX && originY==area.OriginY;

    private bool ReadGrid(Head head,uint grid,byte[] buffer)
    {
        long Address(uint ptr)=>program+(long)ptr-head.Program;
        bool InGuest(long addr,int n)=>addr>=program+layout.AutoMap+HeaderSize&&addr<=region+regionLength-n;
        long obj=Address(grid);
        var area=head.Area;
        if(!InGuest(obj,grids.Length)||!Read(handle,obj,grids)||
           U16(grids,0)!=area.Width||U16(grids,2)!=area.Height||U16(grids,4)!=area.PackedStride)return false;
        long data=Address(U32(grids,6));
        if(area.Id==0)return InGuest(data,buffer.Length)&&Read(handle,data,buffer);
        int length=area.Height*area.PackedStride;
        if(packedGrid.Length!=length)packedGrid=new byte[length];
        if(!InGuest(data,length)||!Read(handle,data,packedGrid))return false;
        Array.Clear(buffer);
        for(int y=0;y<area.Height;y++)
        {
            var dest=buffer.AsSpan(y*Stride,area.PackedStride);
            packedGrid.AsSpan(y*area.PackedStride,area.PackedStride).CopyTo(dest);
            if(area.Width%4!=0)dest[^1]&=(byte)((1<<((area.Width%4)*2))-1);
        }
        return true;
    }

    internal static double Project(int world,int origin)=>(world/65536.0-origin)/15.0;
    internal static int Cell(ReadOnlySpan<byte> data,int x,int y)=>(data[y*Stride+x/4]>>(2*(x&3)))&3;
    private static uint U32(byte[] b,int at)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at));
    private static int I32(byte[] b,int at)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
    private static ushort U16(byte[] b,int at)=>BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));

    private static bool Read(SafeProcessHandle h,long a,byte[] b)=>ReadProcessMemory(h,new(a),b,(UIntPtr)b.Length,out var n)
        && n.ToUInt64()==(ulong)b.Length;
    public void Dispose(){checkpoints?.Dispose();handle.Dispose();}

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion
    {
        internal IntPtr BaseAddress,AllocationBase;
        internal uint AllocationProtect;
        internal UIntPtr RegionSize;
        internal uint State,Protect,Type;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    private static extern SafeProcessHandle OpenProcess(uint rights,bool inherit,int id);
    [DllImport("kernel32.dll",SetLastError=true)]
    private static extern UIntPtr VirtualQueryEx(SafeProcessHandle h,IntPtr address,out MemoryRegion region,UIntPtr size);
    [DllImport("kernel32.dll",SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(SafeProcessHandle h,IntPtr address,[Out] byte[] value,UIntPtr size,out UIntPtr count);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd,StringBuilder title,int capacity);
}
