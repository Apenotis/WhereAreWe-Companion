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

internal sealed record LandsOfLoreArchivedArea(int Area, byte[] WallChanges, int[] Visited);

internal sealed partial class LandsOfLoreScummVmLive : IDisposable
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

    internal bool HasGameWindow => !handle.IsClosed && IsGame(window);
    internal IntPtr OverlayWindow => HasGameWindow && GetWindowThreadProcessId(window, out uint pid) != 0 &&
        pid == GetProcessId(handle) ? window : IntPtr.Zero;

    [DllImport("kernel32.dll")] private static extern uint GetProcessId(SafeProcessHandle process);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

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


    // KyraRpgEngine's 29 temporary map entries hold XOR wall changes and
    // native automap flags for other areas in this exact running playthrough.
    // These offsets are used only after the verified executable hash.
    private const int TempMapMask = 0x498, TempMapTable = 0x2f98, AreaCount = 29;
    internal bool TryReadArchivedAreas(int currentArea, out LandsOfLoreArchivedArea[] areas)
    {
        areas=[];
        if (!HasGameWindow || !Read(image+EngineSlot,pointer)) return false;
        long engine=BinaryPrimitives.ReadInt64LittleEndian(pointer);
        byte[] current=new byte[1], mask=new byte[4], catalog=new byte[AreaCount*8];
        if (!ValidPointer(engine) || !Read(engine,vtable) || BinaryPrimitives.ReadInt64LittleEndian(vtable)!=image+Vtable ||
            !Read(engine+PartyFields,current) || current[0]!=currentArea ||
            !Read(engine+TempMapMask,mask) || !Read(engine+TempMapTable,catalog))
            return false;
        uint present=BinaryPrimitives.ReadUInt32LittleEndian(mask);
        if ((present>>AreaCount)!=0) return false;
        var found=new List<LandsOfLoreArchivedArea>();
        var headers=new byte[16];
        var flags=new byte[2048];
        for(int i=0;i<AreaCount;i++)
        {
            long record=BinaryPrimitives.ReadInt64LittleEndian(catalog.AsSpan(i*8));
            if ((present&(1u<<i))==0)
            {
                if(record!=0) return false;
                continue;
            }
            if (!ValidPointer(record)) return false;
            if (i+1==currentArea) continue; // the current map is newer than its temporary copy
            if (!Read(record,headers)) return false;
            long wallAddress=BinaryPrimitives.ReadInt64LittleEndian(headers);
            long flagAddress=BinaryPrimitives.ReadInt64LittleEndian(headers.AsSpan(8));
            var changes=new byte[4096];
            if (!ValidPointer(wallAddress) || !ValidPointer(flagAddress) || !Read(wallAddress,changes) ||
                !Read(flagAddress,flags)) return false;
            int[] visited=Enumerable.Range(0,1024).Where(tile=>(flags[tile*2]&7)==7).ToArray();
            if (visited.Length>0) found.Add(new(i+1,changes,visited));
        }
        byte[] again=new byte[catalog.Length];
        if (!Read(engine+TempMapTable,again) || !catalog.AsSpan().SequenceEqual(again)) return false;
        var latestMask=new byte[4];
        if (!Read(engine+TempMapMask,latestMask) || !mask.AsSpan().SequenceEqual(latestMask) ||
            !Read(engine+PartyFields,current) || current[0]!=currentArea ||
            !Read(image+EngineSlot,pointer) || BinaryPrimitives.ReadInt64LittleEndian(pointer)!=engine) return false;
        areas=found.ToArray();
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

    // LoLEngine::_availableSpells[8] for the verified ScummVM executable.
    // The following fields are the selected slot and spell-properties pointer;
    // its pointed-to record names and mana values independently verified this offset.
    private const int SpellbookField = 0x4660;
    // Same packed bytes as the serializer, matched to a live save on VerifiedSha256.
    private const int GameFlagsField = 0x1bc;
    private readonly byte[] questFlags=new byte[LandsOfLoreHelpProgress.BytesNeeded],questFlagsAgain=new byte[LandsOfLoreHelpProgress.BytesNeeded];

    internal LoreHelpProgress ReadHelpProgress(LandsOfLoreLiveFrame? frame=null)
    {
        if(!HasGameWindow || !Read(image+EngineSlot,pointer)) return LoreHelpProgress.None;
        long engine=BinaryPrimitives.ReadInt64LittleEndian(pointer);
        if(!ValidPointer(engine) || !Read(engine,vtable) || BinaryPrimitives.ReadInt64LittleEndian(vtable)!=image+Vtable ||
           !Read(engine+PartyFields,state) || state[0] is <1 or >29 || Word(state,2)>=1024 ||
           !Read(engine+GameFlagsField,questFlags) || !Read(engine+GameFlagsField,questFlagsAgain) ||
           !questFlags.AsSpan().SequenceEqual(questFlagsAgain) || !Read(engine+PartyFields,stateAgain) ||
           !state.AsSpan().SequenceEqual(stateAgain) || !Read(image+EngineSlot,pointer) ||
           BinaryPrimitives.ReadInt64LittleEndian(pointer)!=engine) return LoreHelpProgress.None;
        var geometry=frame!=null && state[0]==frame.Area && Word(state,2)==frame.Party
            ? LandsOfLoreHelpProgress.Geometry(frame.Area,frame.Walls,frame.Flags,frame.Party) : LoreHelpProgress.None;
        return LandsOfLoreHelpProgress.Decode(questFlags,geometry);
    }

    internal bool TryReadSpellbook(out int[] spellIds)
    {
        spellIds=[];
        if (!HasGameWindow || !Read(image+EngineSlot,pointer)) return false;
        long engine=BinaryPrimitives.ReadInt64LittleEndian(pointer);
        byte[] book=new byte[8], bookAgain=new byte[8];
        if (!ValidPointer(engine) || !Read(engine,vtable) || BinaryPrimitives.ReadInt64LittleEndian(vtable)!=image+Vtable ||
            !Read(engine+PartyFields,state) || state[0] is <1 or >29 || Word(state,2)>=1024 || Word(state,4)>3 ||
            !Read(engine+SpellbookField,book) || !Read(engine+SpellbookField,bookAgain) ||
            !book.AsSpan().SequenceEqual(bookAgain) || !Read(engine+PartyFields,stateAgain) ||
            !state.AsSpan().SequenceEqual(stateAgain) || !Read(image+EngineSlot,pointer) ||
            BinaryPrimitives.ReadInt64LittleEndian(pointer)!=engine || book[0]!=0 || book[7]!=255)
            return false;
        var available=new List<int>(7);
        int seen=0;
        bool atEnd=false;
        for (int i=0;i<7;i++)
        {
            int spell=book[i];
            if (spell==255) { atEnd=true; continue; }
            if (atEnd || spell>6 || (seen & (1<<spell))!=0) return false;
            seen|=1<<spell;
            available.Add(spell);
        }
        spellIds=available.ToArray();
        return true;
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
