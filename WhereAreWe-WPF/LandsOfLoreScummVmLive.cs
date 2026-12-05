#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed record LandsOfLoreLiveFrame(int Area, int Party, DungeonFacing Facing, byte[] Walls, byte[] Flags, uint? PlaySeconds = null);

internal sealed class LandsOfLoreScummVmLive : IDisposable
{
    // One verified Windows x64 release. Never apply these RVAs to an unrecognized image.
    private const string VerifiedSha256 = "9ACC778864AC4964F2366A7B501DF3DED8D8C340A786DAF0FE40116FE3C688B6";
    private const long EngineSlot = 0x76a9db8, Vtable = 0x6a153c0;
    private readonly SafeProcessHandle handle;
    private readonly long image;
    private readonly IntPtr window;
    private const int TableField = 0x2f0, PartyFields = 0x420, Coordinates = 0x43d8;
    // Kyra's accumulated game time is restored from the save header only on loading
    // (or a new run). Pause and ordinary movement never reduce this counter.
    private const int PlaySecondsField = 0x278;
    private readonly byte[] playSeconds = new byte[4], playSecondsAgain = new byte[4];
    private readonly byte[] pointer = new byte[8], vtable = new byte[8], tableField = new byte[8],
        state = new byte[6], stateAgain = new byte[6], coordinates = new byte[4], tiles = new byte[12*1024];

    private readonly byte[] invItemPtr=new byte[8],invActorPtr=new byte[8],invCarried=new byte[98],invCarriedAgain=new byte[98],
        invActors=new byte[4*144],invObjects=new byte[400*18];

    private LandsOfLoreScummVmLive(SafeProcessHandle handle, long image, IntPtr window)
        => (this.handle,this.image,this.window) = (handle,image,window);

    private static readonly ConcurrentDictionary<(string Path,long Size,DateTime Modified),bool> VerifiedImages=new();

    private static bool IsVerifiedExecutable(string path)
    {
        var info=new FileInfo(path);
        return VerifiedImages.GetOrAdd((path,info.Length,info.LastWriteTimeUtc), key =>
        {
            using var f=File.OpenRead(key.Path);
            return Convert.ToHexString(SHA256.HashData(f)).Equals(VerifiedSha256,StringComparison.Ordinal);
        });
    }

    internal static LandsOfLoreScummVmLive? Connect()=>Connect(null);

    internal static LandsOfLoreScummVmLive? Connect(int? pid)
    {
        foreach (Process candidate in Process.GetProcessesByName("scummvm"))
        using (candidate)
        {
            try
            {
                if (pid.HasValue&&candidate.Id!=pid.Value)continue;
                if (!Environment.Is64BitProcess || !IsGame(candidate.MainWindowHandle) ||
                    candidate.MainModule is not { } m || m.ModuleMemorySize != 215367680)
                    continue;
                if (!IsVerifiedExecutable(m.FileName))
                    continue;
                var h = OpenProcess(0x410,false,candidate.Id);
                if (h.IsInvalid) { h.Dispose(); continue; }
                var connection = new LandsOfLoreScummVmLive(h,m.BaseAddress.ToInt64(),candidate.MainWindowHandle);
                if (connection.TryRead(out _)) return connection;
                connection.Dispose();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
            { }
        }
        return null;
    }

    internal string? GameLocale
    {
        get
        {
            var title = new StringBuilder(240);
            if(GetWindowText(window,title,title.Capacity)<=0)return null;
            string value=title.ToString();
            if(value.EndsWith("/German)",StringComparison.OrdinalIgnoreCase))return "de";
            if(value.EndsWith("/English)",StringComparison.OrdinalIgnoreCase))return "en";
            return null;
        }
    }

    private static bool IsGame(IntPtr window)
    {
        var title = new StringBuilder(240);
        return window != IntPtr.Zero && GetWindowText(window,title,title.Capacity) > 0 &&
            title.ToString().Contains("Lands of Lore: The Throne of Chaos",StringComparison.OrdinalIgnoreCase);
    }

    internal bool TryRead(out LandsOfLoreLiveFrame? frame)
    {
        frame = null;
        if (handle.IsClosed || !IsGame(window) || !Read(image+EngineSlot,pointer)) return false;
        long engine = BinaryPrimitives.ReadInt64LittleEndian(pointer);
        if (!ValidPointer(engine) || !Read(engine,vtable) || BinaryPrimitives.ReadInt64LittleEndian(vtable) != image+Vtable ||
            !Read(engine+PlaySecondsField,playSeconds) || !Read(engine+PartyFields,state) || !Read(engine+TableField,tableField) || !Read(engine+Coordinates,coordinates))
            return false;
        int area = state[0], block = Word(state,2), direction = Word(state,4);
        long table = BinaryPrimitives.ReadInt64LittleEndian(tableField);
        if (area is <1 or >29 || block >= 1024 || direction >= 4 || !ValidPointer(table) ||
            Word(coordinates,0) != (block%32)*256+128 || Word(coordinates,2) != (block/32)*256+128 ||
            !Read(table,tiles) || !Read(engine+PartyFields,stateAgain) || !state.AsSpan().SequenceEqual(stateAgain)
            || !Read(engine+PlaySecondsField,playSecondsAgain) || !playSeconds.AsSpan().SequenceEqual(playSecondsAgain))
            return false;
        var walls = new byte[4096];
        var flags = new byte[1024];
        bool hasWallVariation=false;
        for (int i=0;i<1024;i++)
        {
            tiles.AsSpan(i*12,4).CopyTo(walls.AsSpan(i*4));
            flags[i]=tiles[i*12+10];
            for (int edge=0;edge<4;edge++) hasWallVariation |= walls[i*4+edge]!=walls[0];
        }
        // Uninitialized map data is not a loaded party. Visited flags alone may be unset during an area transition.
        if (!hasWallVariation) return false;
        frame = new LandsOfLoreLiveFrame(area,block,(DungeonFacing)direction,walls,flags,BinaryPrimitives.ReadUInt32LittleEndian(playSeconds));
        return true;
    }


    internal bool TryReadInventory(out int[] inventory)
    {
        inventory=[];
        if(handle.IsClosed||!IsGame(window)||!Read(image+EngineSlot,pointer))return false;
        long engine=BinaryPrimitives.ReadInt64LittleEndian(pointer);
        if(!ValidPointer(engine)||!Read(engine,vtable)||BinaryPrimitives.ReadInt64LittleEndian(vtable)!=image+Vtable ||
           !Read(engine+PartyFields,state)||state[0] is <1 or >29||Word(state,2)>=1024||Word(state,4)>3||
           !Read(engine+0x42b0,invActorPtr)||!Read(engine+0x4490,invItemPtr))return false;
        long actor=BinaryPrimitives.ReadInt64LittleEndian(invActorPtr),items=BinaryPrimitives.ReadInt64LittleEndian(invItemPtr);
        return ValidPointer(actor)&&ValidPointer(items)&&Read(engine+0x44a0,invCarried)&&
            Read(actor,invActors)&&Read(items,invObjects)&&
            Read(engine+0x44a0,invCarriedAgain)&&invCarried.AsSpan().SequenceEqual(invCarriedAgain)&&
            Read(engine+PartyFields,stateAgain)&&state.AsSpan().SequenceEqual(stateAgain)&&
            Read(image+EngineSlot,invActorPtr)&&BinaryPrimitives.ReadInt64LittleEndian(invActorPtr)==engine&&
            LandsOfLoreInventory.Decode(invCarried,invActors,invObjects,true,out inventory);
    }

    private static int Word(byte[] b,int at) => BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));
    private static bool ValidPointer(long n) => n is >0x10000 and <0x800000000000 && (n&7)==0;
    private bool Read(long n,byte[] buffer) => ReadProcessMemory(handle,new IntPtr(n),buffer,(UIntPtr)buffer.Length,out var count)
        && count.ToUInt64() == (ulong)buffer.Length;
    public void Dispose() => handle.Dispose();

    [DllImport("kernel32.dll",SetLastError=true)]
    private static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int id);
    [DllImport("kernel32.dll",SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(SafeProcessHandle h,IntPtr address,[Out] byte[] value,UIntPtr size,out UIntPtr count);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd,StringBuilder title,int capacity);
}
