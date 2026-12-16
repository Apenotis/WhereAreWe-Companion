#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed class SternenschweifDosLive : IDisposable
{
    internal const string Profile="Sternenschweif";
    internal const string Title="Das Schwarze Auge: Sternenschweif";
    internal const int Width=23, Height=25, Kvirasim=1, BingeForge=1016;
    internal sealed record Area(int Id,int Width,int Height,string German,string English);
    internal static readonly Area Town=new(Kvirasim,Width,Height,"Kvirasim","Kvirasim");
    internal static readonly Area Forge=new(BingeForge,20,20,"Finsterkoppbinge: Ingerimms Schmiede","Dwarven Pit: Ingerimm's Forge");
    // Native town/dungeon IDs from the game's view tables. FINSTER art is used by
    // both the town and the first mine section; notes must keep separate keys.
    internal static readonly Area[] Towns =
    [
        Town,
        new(2,21,32,"Gashok","Gashok"),
        new(3,32,32,"Finsterkoppen","Finsterkoppen"),
        new(4,34,50,"Lowangen","Lowangen"),
        new(5,42,41,"Tiefhusen","Tiefhusen"),
        new(6,30,25,"Tjolmar","Tjolmar")
    ];
    internal static readonly Area[] Dungeons =
    [
        new(1001,32,22,"Finale: Abschnitt 1","Finale: section 1"),
        new(1002,32,32,"Finale: Abschnitt 2","Finale: section 2"),
        new(1003,32,32,"Finale: Abschnitt 3","Finale: section 3"),
        new(1004,48,40,"Wildnis","Wilderness"),
        new(1005,40,37,"Phex-Tempel","Temple of Phex"),
        new(1006,32,32,"Orkfestung: Ebene 1","Orc fortress: level 1"),
        new(1007,32,48,"Orkfestung: Ebene 2","Orc fortress: level 2"),
        new(1008,33,32,"Orkfestung: Ebene 3","Orc fortress: level 3"),
        new(1009,32,32,"Finsterkoppbinge: Eingang","Dwarven Pit: entrance"),
        new(1010,20,20,"Finsterkoppbinge: Abschnitt 2","Dwarven Pit: section 2"),
        new(1011,20,20,"Finsterkoppbinge: Abschnitt 3","Dwarven Pit: section 3"),
        new(1012,20,20,"Finsterkoppbinge: Abschnitt 4","Dwarven Pit: section 4"),
        new(1013,12,20,"Finsterkoppbinge: Abschnitt 5","Dwarven Pit: section 5"),
        new(1014,9,20,"Finsterkoppbinge: Abschnitt 6A","Dwarven Pit: section 6A"),
        new(1015,9,20,"Finsterkoppbinge: Abschnitt 6B","Dwarven Pit: section 6B"),
        Forge
    ];
    internal static Area? AreaFor(int town,int dungeon)
        => town>=1 && town<=Towns.Length && dungeon==0 ? Towns[town-1]
            : town==0 && dungeon>=1 && dungeon<=Dungeons.Length ? Dungeons[dungeon-1] : null;
    private readonly record struct Header(Area Area,int GuestDs,int MapPtr,int FogPtr,int X,int Y,int Facing);

    private const int Base=0xb656, End=0xc4c9, PartyStart=0xc30f, PartySize=73;
    private const int MapPointer=0xb65e, FogPointer=0xbfa5, PartyPointer=0xc4c5;
    private static readonly Regex GermanCaption=new(@"\bProgram:\s+SCHWEIF(?:\.EXE)?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private static readonly Regex EnglishCaption=new(@"\bProgram:\s+STAR(?:\.EXE)?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private readonly record struct Edition(int VersionOffset,int ArchiveOffset,int StateShift,bool English)
    {
        internal ReadOnlySpan<byte> Version=>English?"C2.00\n\0"u8:"C1.02\n\0"u8;
        internal Regex Caption=>English?EnglishCaption:GermanCaption;
    }
    private static readonly Edition GermanEdition=new(0x3abd,0x39fa,0,false);
    private static readonly Edition EnglishEdition=new(0x21a7,0x20f0,-0x6e0,true);
    private static ReadOnlySpan<byte> Runtime=>"Borland C++ - Copyright 1991 Borland Intl."u8;
    private static ReadOnlySpan<byte> Archive=>"STAR.DAT\0"u8;
    private readonly Edition edition;
    internal string? InstallFolder {get; private set;}
    private string[]? spellMenuNames;
    private string? forgeScratch;
    private DateTime startedUtc,forgeScratchStamp;
    private byte[]? forgeDoorData;
    internal string[] SpellMenuNames=>spellMenuNames??=StarTrailNativeSpellNames.Load(InstallFolder,edition.English);
    private SternenschweifSaveObserver? checkpoints;
    internal bool TracksCheckpoints=>checkpoints!=null;
    internal RivaSaveObserver.Receipt? ObserveCheckpoint(Snapshot frame)=>checkpoints?.Poll(frame,Environment.TickCount64);
    private readonly SafeProcessHandle handle;
    private readonly IntPtr window;
    internal IntPtr OverlayWindow => window;
    internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);
    [DllImport("kernel32.dll")]
    private static extern uint GetProcessId(SafeProcessHandle process);
    private readonly long ds;
    private readonly byte[] state=new byte[End-Base], check=new byte[End-Base];
    private readonly byte[] code=new byte[7];
    private byte[] map=[], fog=[];

    internal sealed record Snapshot(int X,int Y,DungeonFacing? Facing,byte[] Map,byte[] Seen,Area? NativeArea=null)
    {
        internal Area Area=>NativeArea??Town;
        internal int Block=>Y*Area.Width+X;
        internal bool SameMap(Snapshot other)=>Area==other.Area&&Map.AsSpan().SequenceEqual(other.Map)&&Seen.AsSpan().SequenceEqual(other.Seen);
    }

    private SternenschweifDosLive(SafeProcessHandle handle,IntPtr window,long ds,Edition edition)=>
        (this.handle,this.window,this.ds,this.edition)=(handle,window,ds,edition);

    internal bool IsOpen=>!handle.IsClosed && IsGame(window,edition);
    private static bool IsGame(IntPtr hwnd,Edition edition)
    {
        var title=new StringBuilder(240);
        return hwnd!=IntPtr.Zero && GetWindowText(hwnd,title,title.Capacity)>0 && edition.Caption.IsMatch(title.ToString());
    }

    internal static SternenschweifDosLive? Connect()
    {
        if(!Environment.Is64BitProcess)return null;
        var processes=Process.GetProcessesByName("dosbox");
        SternenschweifDosLive? result=null;
        try
        {
            foreach(var p in processes)
            {
                SafeProcessHandle? h=null;
                try
                {
                    var edition=IsGame(p.MainWindowHandle,GermanEdition)?GermanEdition:EnglishEdition;
                    if(!IsGame(p.MainWindowHandle,edition))continue;
                    h=OpenProcess(0x410,false,p.Id);
                    if(h.IsInvalid)continue;
                    long ds=FindSegment(h,edition);
                    if(ds==0)continue;
                    if(result!=null){result.Dispose();return null;}
                    result=new(h,p.MainWindowHandle,ds,edition);h=null;
                    try
                    {
                        result.InstallFolder=Path.GetDirectoryName(p.MainModule?.FileName);
                        if(result.InstallFolder is {} root)
                        {
                            string executable=edition.English?"STAR.EXE":"SCHWEIF.EXE";
                            var mount=new[]{root,Path.Combine(root,"DSA2")}
                                .FirstOrDefault(d=>File.Exists(Path.Combine(d,executable)) &&
                                    Directory.Exists(Path.Combine(d,"GAMES")) && Directory.Exists(Path.Combine(d,"TEMP")));
                            if(mount!=null)
                            {
                                result.checkpoints=new SternenschweifSaveObserver(mount);
                                result.forgeScratch=Path.Combine(mount,"TEMP","BINGE7.MAD");
                                result.startedUtc=p.StartTime.ToUniversalTime();
                            }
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

    private static long FindSegment(SafeProcessHandle handle,Edition edition)
    {
        long cursor=0,found=0;
        int budget=32*1024*1024;
        var size=(UIntPtr)Marshal.SizeOf<MemoryRegion>();
        while(budget>0 && VirtualQueryEx(handle,new(cursor),out var r,size)!=UIntPtr.Zero)
        {
            long address=r.BaseAddress.ToInt64(),length=(long)r.RegionSize.ToUInt64();
            if(address+length<=cursor)break;
            cursor=address+length;
            if(r.State!=0x1000||r.Type!=0x20000||r.Protect is not (4 or 8)||length is <0x30000 or >0x4000000)continue;
            var bytes=new byte[(int)Math.Min(Math.Min(length,0x200000),budget)];
            budget-=bytes.Length;
            if(!Read(handle,address,bytes))continue;
            for(int start=0;start<bytes.Length;)
            {
                int hit=bytes.AsSpan(start).IndexOf(edition.Version);
                if(hit<0)break;
                int data=start+hit-edition.VersionOffset;
                start+=hit+1;
                if(data<0||data+End+edition.StateShift>bytes.Length||!bytes.AsSpan(data+4).StartsWith(Runtime)
                   ||!bytes.AsSpan(data+edition.ArchiveOffset).StartsWith(Archive))continue;
                if(found!=0)return 0;
                found=address+data;
            }
        }
        return found;
    }

    internal bool TryRead(out Snapshot? snapshot)
    {
        snapshot=null;
        if(!IsOpen || !Read(handle,ds+edition.VersionOffset,code) || !code.AsSpan().SequenceEqual(edition.Version)
           || !Read(handle,ds+Base+edition.StateShift,state) || !TryHeader(state,out var header,edition.StateShift))return false;
        int w=header.Area.Width,h=header.Area.Height;
        if(map.Length!=w*h*2)map=new byte[w*h*2];
        if(fog.Length!=64*h)fog=new byte[64*h];
        long guest=ds-header.GuestDs;
        if(guest<=0 || !Read(handle,guest+header.MapPtr,map) || !Read(handle,guest+header.FogPtr,fog)
           || !Read(handle,ds+Base+edition.StateShift,check) || !TryHeader(check,out var after,edition.StateShift) || header!=after)return false;
        if(header.Area==Forge && CurrentForgeScratch() is { } forge)
            SternenschweifForgeSymbols.MergeNativeDoorState(map,forge);
        return Decode(state,map,fog,out snapshot,edition.StateShift);
    }

    private byte[]? CurrentForgeScratch()
    {
        if(forgeScratch==null)return null;
        try
        {
            var file=new FileInfo(forgeScratch);
            if(!file.Exists || file.Length!=804 || file.LastWriteTimeUtc<startedUtc ||
                (file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            DateTime stamp=file.LastWriteTimeUtc;
            if(forgeDoorData!=null && forgeScratchStamp==stamp)return forgeDoorData;
            using var input=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(input.Length!=804)return null;
            var bytes=new byte[804];
            input.ReadExactly(bytes);
            file.Refresh();
            if(!file.Exists || file.Length!=804 || file.LastWriteTimeUtc!=stamp)return null;
            forgeScratchStamp=stamp;
            return forgeDoorData=bytes;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }

    private static bool TryHeader(byte[] state,out Header header,int stateShift=0)
    {
        header=default;
        if(state.Length!=End-Base)return false;
        int Word(int address)=>BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(address-Base));
        int Byte(int address)=>state[address-Base];
        int party=Word(PartyPointer)-stateShift;
        if(party<PartyStart || (party-PartyStart)%PartySize!=0 || (party-PartyStart)/PartySize>=6)
            return false;
        // The DOS far pointer to the active party points back into this same data segment.
        int guestDs=Word(PartyPointer+2)<<4;
        if(guestDs is <0x20000 or >0x80000 || Word(party+2)==0)return false;
        // The paired old-town/old-dungeon bytes are history, not part of the current identity.
        Area? area=AreaFor(Byte(party+32),Byte(party+34));
        if(area==null || Word(Base)!=area.Width || Word(Base+2)!=area.Height)return false;
        int x=Word(party+38), y=Word(party+42);
        if(x>=area.Width||y>=area.Height)return false;
        int mapPtr=(Word(MapPointer+2)<<4)+Word(MapPointer);
        int fogPtr=(Word(FogPointer+2)<<4)+Word(FogPointer);
        if(mapPtr<=guestDs+End+stateShift || mapPtr+area.Width*area.Height*2>0xa0000
           || fogPtr<=guestDs+End+stateShift || fogPtr+64*area.Height>0xa0000)return false;
        header=new(area,guestDs,mapPtr,fogPtr,x,y,Byte(party+28));
        return true;
    }

    internal static int HeaderLength=>End-Base;
    internal static bool Decode(byte[] state,byte[] map,byte[] fog,out Snapshot? snapshot,int stateShift=0)
    {
        snapshot=null;
        if(!TryHeader(state,out var header,stateShift))return false;
        var (area,_,_,_,x,y,facing)=header;
        int w=area.Width,h=area.Height;
        if(map.Length!=w*h*2||fog.Length!=64*h)return false;
        if((fog[y*64+x]&1)==0 || map[(y*w+x)*2]==0)return false;
        var seen=new byte[w*h];
        for(int row=0;row<h;row++)
        for(int col=0;col<w;col++)
            seen[row*w+col]=(byte)(fog[row*64+col]&1);
        // SCHWEIF stores quarter-turns from south; 0xff is signed -1 (east),
        // equivalent to 3 after wrapping. Verified against the in-game compass.
        DungeonFacing? compass=facing switch
        {
            0 => DungeonFacing.South,
            1 => DungeonFacing.West,
            2 => DungeonFacing.North,
            3 or 255 => DungeonFacing.East,
            _ => null
        };
        snapshot=new(x,y,compass,map.ToArray(),seen,area);
        return true;
    }

    private static bool Read(SafeProcessHandle h,long a,byte[] b)=>ReadProcessMemory(h,new(a),b,(UIntPtr)b.Length,out var n)
        && n.ToUInt64()==(ulong)b.Length;
    public void Dispose()=>handle.Dispose();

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
