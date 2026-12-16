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

internal sealed class SchicksalsklingeDosLive : IDisposable
{
    internal const string Profile="Schicksalsklinge";
    internal const string Title="Das Schwarze Auge: Die Schicksalsklinge";
    private static readonly Regex Caption=new(@"\bProgram:\s+(?:SCHICKM|BLADEM)(?:\.EXE)?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private static ReadOnlySpan<byte> Runtime=>"Borland C++ - Copyright 1991 Borland Intl."u8;
    private static ReadOnlySpan<byte> Archive=>"SCHICK.DAT\0"u8;
    private static ReadOnlySpan<byte> EnglishArchive=>"BLADE.DAT\0"u8;
    private static ReadOnlySpan<byte> Edition=>"DSA VERSION\0"u8;
    private static ReadOnlySpan<byte> BitmapMasks=>[128,64,32,16,8,4,2,1];
    internal const int Base=0x2ca6, Body=0xe482-Base;
    private readonly SafeProcessHandle handle;
    private readonly Lazy<IReadOnlyDictionary<int,HashSet<int>>> doorTables;
    private readonly IntPtr window;
    internal IntPtr OverlayWindow => window;
    internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);
    [DllImport("kernel32.dll")]
    private static extern uint GetProcessId(SafeProcessHandle process);
    private readonly long segment;
    private readonly bool english;
    internal string? InstallFolder { get; }
    private string[]? spellMenuNames;
    internal string[] SpellMenuNames=>spellMenuNames??=BladeNativeSpellNames.Load(InstallFolder,english);
    private SchicksalsklingeSaveObserver? checkpoints;
    internal bool TracksCheckpoints=>checkpoints!=null;
    internal RivaSaveObserver.Receipt? ObserveCheckpoint(Snapshot frame)=>checkpoints?.Poll(frame,Environment.TickCount64);
    internal bool IsOpen=>!handle.IsClosed && IsGame(window);
    private readonly byte[] body, check=new byte[0x35];
    private readonly byte[] marker;

    internal sealed record Snapshot(int Area,int Width,int X,int Y,DungeonFacing Facing,bool Dungeon,byte[] Tiles,byte[] Visited,byte[] Locations)
    {
        internal int Block=>Y*Width+X;
        internal IReadOnlySet<int>? LockTiles { get; init; }
        internal int FeatureFlags { get; init; }
        internal string MapName(bool english)=>BladeAreaNames.Name(Area,Dungeon,english);
    }

    private SchicksalsklingeDosLive(SafeProcessHandle handle,IntPtr window,long segment,string? installFolder,bool english)
    {
        (this.handle,this.window,this.segment,InstallFolder)=(handle,window,segment,installFolder);
        this.english=english;
        body=new byte[english?EnglishBody:Body];
        marker=new byte[english?EnglishArchive.Length:Archive.Length];
        doorTables=new(()=>SchicksalsklingeSymbols.ReadLockTables(installFolder));
    }

    internal static SchicksalsklingeDosLive? Connect()
    {
        if(!Environment.Is64BitProcess) return null;
        var processes=Process.GetProcessesByName("dosbox");
        SchicksalsklingeDosLive? result=null;
        try
        {
            foreach(var p in processes)
            {
                SafeProcessHandle? h=null;
                try
                {
                    var window=p.MainWindowHandle;
                    if(!IsGame(window)) continue;
                    h=OpenProcess(0x410,false,p.Id);
                    if(h.IsInvalid) continue;
                    bool english=IsEnglish(window);
                    long ds=FindGameSegment(h,english);
                    if(ds<=0) continue;
                    if(result!=null) { result.Dispose(); return null; }
                    result=new SchicksalsklingeDosLive(h,window,ds,Path.GetDirectoryName(p.MainModule?.FileName),english);
                    if(result.InstallFolder is {} root)
                    {
                        string executable=english?"BLADEM.EXE":"SCHICKM.EXE";
                        var mount=new[]{root,Path.Combine(root,"DSA1")}
                            .FirstOrDefault(d=>File.Exists(Path.Combine(d,executable)) &&
                                Directory.Exists(Path.Combine(d,"TEMP")) && File.Exists(Path.Combine(d,"GAMES.NAM")));
                        if(mount!=null)result.checkpoints=new SchicksalsklingeSaveObserver(mount,p.StartTime);
                    }
                    h=null;
                }
                catch(Exception e) when(e is InvalidOperationException or Win32Exception) { }
                finally { h?.Dispose(); }
            }
        }
        finally { foreach(var p in processes) p.Dispose(); }
        return result;
    }

    private static bool IsGame(IntPtr hwnd)
    {
        var title=new StringBuilder(240);
        return hwnd!=IntPtr.Zero && GetWindowText(hwnd,title,title.Capacity)>0 && Caption.IsMatch(title.ToString());
    }

    private static bool IsEnglish(IntPtr hwnd)
    {
        var title=new StringBuilder(240);
        return GetWindowText(hwnd,title,title.Capacity)>0 && title.ToString().Contains("BLADEM",StringComparison.OrdinalIgnoreCase);
    }

    // Only search the bounded conventional DOS guest area of matching emulator windows.
    private static long FindGameSegment(SafeProcessHandle handle,bool english)
    {
        var archive=english?EnglishArchive:Archive;
        int anchor=english?0x49c7:0x48ca, edition=english?0x4506:0x46e0, mask=english?0x7e64:0x7d4a;
        long cursor=0, found=0;
        int budget=32*1024*1024;
        var infoSize=(UIntPtr)Marshal.SizeOf<MemoryRegion>();
        while(budget>0 && VirtualQueryEx(handle,new IntPtr(cursor),out var r,infoSize)!=UIntPtr.Zero)
        {
            long address=r.BaseAddress.ToInt64(),length=(long)r.RegionSize.ToUInt64();
            if(address+length<=cursor) break;
            cursor=address+length;
            if(r.State!=0x1000 || r.Type!=0x20000 || r.Protect is not (4 or 8) || length is <0x30000 or >0x4000000) continue;
            var bytes=new byte[(int)Math.Min(Math.Min(length,0x200000),budget)];
            budget-=bytes.Length;
            if(!Read(handle,address,bytes)) continue;
            for(int start=0; start<bytes.Length;)
            {
                int hit=bytes.AsSpan(start).IndexOf(archive);
                if(hit<0) break;
                int ds=start+hit-anchor;
                start+=hit+1;
                if(ds<0 || ds+0xe482>bytes.Length ||
                   !bytes.AsSpan(ds+4).StartsWith(Runtime) ||
                   !bytes.AsSpan(ds+edition).StartsWith(Edition) ||
                   !bytes.AsSpan(ds+mask).StartsWith(BitmapMasks)) continue;
                if(found!=0) return 0;
                found=address+ds;
            }
        }
        return found;
    }

    internal bool TryRead(out Snapshot? snapshot)
    {
        snapshot=null;
        if(english)return TryReadEnglish(out snapshot);
        if(handle.IsClosed || !IsGame(window) || !Read(handle,segment+0x48ca,marker) || !marker.AsSpan().SequenceEqual(Archive)
            || !Read(handle,segment+Base,body) || !Read(handle,segment+0x2d3d,check)
            || !body.AsSpan(0x2d3d-Base,check.Length).SequenceEqual(check)
            || !Decode(body,out snapshot) || snapshot is null) return false;
        if(snapshot.Dungeon)
            snapshot=snapshot with {LockTiles=doorTables.Value.GetValueOrDefault(snapshot.Area)};
        return true;
    }


    private bool TryReadEnglish(out Snapshot? snapshot)
    {
        snapshot=null;
        const int start=0x2ace, pose=0x2b65;
        if(handle.IsClosed || !IsGame(window) || !IsEnglish(window) ||
            !Read(handle,segment+0x49c7,marker) || !marker.AsSpan().SequenceEqual(EnglishArchive) ||
            !Read(handle,segment+start,body) || !Read(handle,segment+pose,check) ||
            !body.AsSpan(pose-start,check.Length).SequenceEqual(check))return false;
        if(!DecodeEnglish(body,out snapshot) || snapshot is null)return false;
        if(snapshot.Dungeon)snapshot=snapshot with {LockTiles=doorTables.Value.GetValueOrDefault(snapshot.Area)};
        return true;
    }

    internal const int EnglishBody=0xe376-0x2ace;
    internal static bool DecodeEnglish(ReadOnlySpan<byte> data,out Snapshot? snapshot)
    {
        snapshot=null;
        const int start=0x2ace;
        if(data.Length!=EnglishBody)return false;
        int prep=EnglishShort(data,0x2af3), group=data[0x2b5d-start], heroes=data[0x2b64-start];
        int town=data[0x2b8f-start], dungeon=data[0x2b96-start], floor=data[0x2b9d-start], width=data[0xbc88-start];
        int x=EnglishShort(data,0x2b6c), y=EnglishShort(data,0x2b6e), facing=data[0x2b65-start];
        bool inDungeon=dungeon!=0;
        if(EnglishShort(data,0xbc19)!=0 || EnglishShort(data,0xc2b5)!=0 || heroes is <1 or >7 || group>5 ||
           data[0x2b5e-start+group] is <1 or >7 || width is not (16 or 32) || facing>3 || x<0 || x>=width || y is <0 or >15 ||
           (inDungeon ? prep!=0 || data[0]!=dungeon || width!=16 || dungeon>24 || floor>15 :
                        prep!=1 || town is <1 or >52 || data[1]!=town || data[0x343c-start]!=0))return false;
        var tiles=data.Slice(0xbc89-start,width*16);
        bool hasVariation=false;
        for(int i=1;i<tiles.Length;i++)hasVariation|=tiles[i]!=tiles[0];
        if(!hasVariation)return false;
        var places=inDungeon?ReadOnlySpan<byte>.Empty:data.Slice(0xbf19-start,900);
        int n=0;
        while(n+6<=places.Length && BinaryPrimitives.ReadUInt16LittleEndian(places[n..])!=0xffff)n+=6;
        int flags=0;
        if(dungeon==14)
        {
            for(int i=0;i<5;i++)flags|=Math.Min((int)data[0x3de0-start+i],2)<<(2*i);
            if(data[0x3427-start]!=0)flags|=1<<10;
            if(data[0x3de5-start]==2)flags|=1<<11;
        }
        else if(dungeon==3)
            flags=(data[0x3ac6-start]&1)|((data[0x3ac5-start]&1)<<1);
        snapshot=new Snapshot(inDungeon?1000+dungeon*16+floor:town,width,x,y,(DungeonFacing)facing,inDungeon,
            tiles.ToArray(),data.Slice(0xe336-start,64).ToArray(),places[..n].ToArray()){FeatureFlags=flags};
        return true;
    }

    private static short EnglishShort(ReadOnlySpan<byte> data,int offset)=>BinaryPrimitives.ReadInt16LittleEndian(data[(offset-0x2ace)..]);

    internal static bool Decode(ReadOnlySpan<byte> data,out Snapshot? snapshot)
    {
        snapshot=null;
        if(data.Length!=Body) return false;
        int prep=Signed(data,0x2ccb), heroCount=data[0x2d3c-Base], group=data[0x2d35-Base];
        int town=data[0x2d67-Base], dungeon=data[0x2d6e-Base], floor=data[0x2d75-Base], width=data[0xbd94-Base];
        int x=Signed(data,0x2d44), y=Signed(data,0x2d46), facing=data[0x2d3d-Base];
        bool inDungeon=dungeon!=0;
        if(Signed(data,0xbd25)!=0 || Signed(data,0xc3c1)!=0 || heroCount is <1 or >7 || group>5
           || data[0x2d36-Base+group] is <1 or >7
           || width is not (16 or 32) || facing>3 || x<0 || x>=width || y is <0 or >15
           || (inDungeon ? prep!=0 || data[0x2ca6-Base]!=dungeon || width!=16 || dungeon>24 || floor>15 : prep!=1 || town is <1 or >52
                 || data[0x2ca7-Base]!=town || data[0x3614-Base]!=0))
            return false;
        var tiles=data.Slice(0xbd95-Base,width*16);
        bool hasVariation=false;
        for(int i=1;i<tiles.Length;i++) hasVariation |= tiles[i]!=tiles[0];
        if(!hasVariation) return false;
        int length=Signed(data,0x5eb8);
        var locations=!inDungeon && length>0 ? data.Slice(0xc025-Base,Math.Min(900,length)).ToArray() : [];
        int flags=0;
        if(dungeon==14)
        {
            for(int i=0;i<5;i++) flags|=Math.Min((int)data[0x3fb8-Base+i],2)<<(2*i);
            if(data[0x35ff-Base]!=0)flags|=1<<10; // The party has seen the barricade warning.
            if(data[0x3fbd-Base]==2)flags|=1<<11; // The gas trap has visibly fired.
        }
        else if(dungeon==3)
            flags=(data[0x3c9e-Base]&1)|((data[0x3c9d-Base]&1)<<1);
        snapshot=new Snapshot(inDungeon ? 1000+dungeon*16+floor : town,width,x,y,(DungeonFacing)facing,inDungeon,
            tiles.ToArray(),data.Slice(0xe442-Base,64).ToArray(),locations){FeatureFlags=flags};
        return true;
    }

    private static short Signed(ReadOnlySpan<byte> d,int offset)=>BinaryPrimitives.ReadInt16LittleEndian(d[(offset-Base)..]);
    private static bool Read(SafeProcessHandle h,long a,byte[] b)=>ReadProcessMemory(h,new IntPtr(a),b,(UIntPtr)b.Length,out var n)
        && n.ToUInt64()==(ulong)b.Length;
    public void Dispose()=>handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion
    {
        internal IntPtr BaseAddress, AllocationBase;
        internal uint AllocationProtect;
        internal UIntPtr RegionSize;
        internal uint State, Protect, Type;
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
