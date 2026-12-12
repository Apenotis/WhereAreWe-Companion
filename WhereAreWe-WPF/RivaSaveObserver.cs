#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WhereAreWe.Wpf;

// Stock Riva rewrites GAMES/LASTGAME during startup and saving. Compare the
// complete file to exactly one named slot and independently check the live
// active party. An unchanged path, a similar pose, or a duplicate slot is not proof.
internal sealed class RivaSaveObserver : IDisposable
{
    internal enum Action { Saved, Loaded, Unverified }
    internal sealed record Receipt(Action Kind,string? Key);
    private sealed record Stamp(long Length,long Written);
    private readonly string root;
    private readonly long birth;
    private readonly bool english;
    private readonly FileSystemWatcher? watch;
    private int generation,observedGeneration;

    internal RivaSaveObserver(string folder,DateTime processStart,bool english,bool watchWrites=true)
    {
        root=Path.GetFullPath(folder);birth=processStart.ToUniversalTime().Ticks;this.english=english;
        if(!watchWrites)return;
        try
        {
            watch=new FileSystemWatcher(root,"LASTGAME")
            { NotifyFilter=NotifyFilters.Size|NotifyFilters.LastWrite|NotifyFilters.FileName|NotifyFilters.CreationTime };
            watch.Changed+=Signal;watch.Created+=Signal;watch.Deleted+=Signal;watch.Renamed+=Signal;
            watch.EnableRaisingEvents=true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
        {watch?.Dispose();watch=null;}
    }
    private void Signal(object sender,FileSystemEventArgs args)=>Interlocked.Increment(ref generation);
    public void Dispose()=>watch?.Dispose();
    private readonly HashSet<string> changed=new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string,Stamp> prior=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,long> recent=new(StringComparer.OrdinalIgnoreCase);
    private Stamp? last,extract;
    private bool workingChanged,extracted;
    private bool initialized,pending;
    private long started,quiet,next,scratchObserved=long.MinValue;
    private static Stamp? Stat(string file,int minimum=1024)
    {
        try
        {
            var info=new FileInfo(file);
            return info.Exists && info.Length>=minimum && info.Length<=2_000_000 &&
                (info.Attributes & FileAttributes.ReparsePoint)==0
                ? new(info.Length,info.LastWriteTimeUtc.Ticks):null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    private static byte[]? Read(string file,Stamp before,int minimum=1024)
    {
        try
        {
            using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(stream.Length!=before.Length)return null;
            byte[] data=new byte[(int)before.Length];
            stream.ReadExactly(data);
            return Stat(file,minimum)==before?data:null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }

    internal Receipt? Poll(RivaDosLive.Snapshot frame,long now)
    {
        if(now<next)return null;
        next=now+120;
        string working=Path.Combine(root,"LASTGAME");
        Stamp? stamp=Stat(working);
        Dictionary<string,Stamp> slots=new(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach(var file in Directory.EnumerateFiles(root,"*.GAM").Take(257))
            {
                if(slots.Count==256)return Complete(Action.Unverified);
                if(Stat(file) is {} slot)slots.Add(file,slot);
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
        {return pending?Complete(Action.Unverified):null;}
        foreach(string old in recent.Where(p=>now-p.Value>650).Select(p=>p.Key).ToArray())recent.Remove(old);
        if(initialized)
            foreach(var (file,value) in slots)
                if(!prior.TryGetValue(file,out var old) || old!=value)
                {
                    recent[file]=now;
                    if(pending){changed.Add(file);quiet=now;}
                }
        string extractedFile=Path.Combine(Directory.GetParent(root)!.FullName,"TEMP","LOC_IPOS.DAT");
        Stamp? extractedStamp=Stat(extractedFile,32);
        int generationNow=Volatile.Read(ref generation);
        bool written=generationNow!=observedGeneration;
        observedGeneration=generationNow;
        bool newWorking=(!initialized || stamp!=last || written) && stamp is {} fresh && fresh.Written>=birth;
        if(initialized && extractedStamp!=extract)
            scratchObserved=now;
        bool newExtract=!extracted && scratchObserved!=long.MinValue && now-scratchObserved<=900 &&
            extractedStamp is {Length:54} epoch && epoch.Written>=birth &&
            recent.Keys.Any(file=>slots.TryGetValue(file,out var slot) &&
                Math.Abs(slot.Written-epoch.Written)<=TimeSpan.TicksPerSecond/2);
        if(newWorking || newExtract)
        {
            if(!pending){changed.Clear();started=now;}
            pending=true;workingChanged|=newWorking;extracted|=newExtract;
            changed.UnionWith(recent.Keys);
            quiet=now;
        }
        extract=extractedStamp;last=stamp;
        if(pending && prior.Keys.Any(file=>!slots.ContainsKey(file)))quiet=now;
        prior=slots;
        initialized=true;
        if(!pending)return null;
        if(now-started>7000)return Complete(Action.Unverified);
        if(now-quiet<360)return null;

        var bytes=workingChanged && stamp is {} work ? Read(working,work):null;
        bool workMatches=bytes!=null && MatchesNative(bytes,frame,english);
        // An in-game load does not consistently replace LASTGAME. It touches
        // the selected native slot and rebuilds the location scratch file.
        // Require both writes and match the extracted payload and active pose.
        string? extractedSlot=null;
        if(extracted && extractedStamp is {Length:54} scratch && Read(extractedFile,scratch,32) is {} loc)
        {
            var candidates=changed.Where(f=>slots.TryGetValue(f,out var candidate) &&
                Math.Abs(candidate.Written-scratch.Written)<=TimeSpan.TicksPerSecond/2).ToArray();
            if(candidates.Length>1)return Complete(Action.Unverified);
            if(candidates is [var candidate] && Read(candidate,slots[candidate]) is {} loaded &&
                loaded.AsSpan().IndexOf(loc)>=0 && MatchesNative(loaded,frame,english))
            {
                if(!workMatches || stamp is null || !loaded.AsSpan().SequenceEqual(bytes) ||
                    Math.Abs(stamp.Written-slots[candidate].Written)>TimeSpan.TicksPerSecond/2)
                {
                    bytes=loaded;extractedSlot=candidate;
                }
            }
        }
        if(bytes==null || (!workMatches && extractedSlot==null))return null;
        string? selected=null;
        foreach(var (file,value) in slots)
        {
            if(value.Length!=bytes.Length)continue;
            var saved=Read(file,value);
            if(saved==null)return null;
            if(!saved.AsSpan().SequenceEqual(bytes))continue;
            if(selected!=null)return Complete(Action.Unverified);
            selected=file;
        }
        if(selected==null || extractedSlot!=null && !StringComparer.OrdinalIgnoreCase.Equals(selected,extractedSlot))return null;
        var slotStamp=slots[selected];
        // Once attached, a native write updates both files within the same
        // short interval. A cold attach observes a restore, never a save.
        bool savedHere=extractedSlot==null && stamp is {} staged && changed.Contains(selected) &&
            Math.Abs(slotStamp.Written-staged.Written)<=TimeSpan.TicksPerSecond/2;
        return Complete(savedHere?Action.Saved:Action.Loaded,Key(root,selected,bytes));
    }

    internal static string Key(string folder,string file,ReadOnlySpan<byte> nativeSave)
    {
        string source=Path.GetFullPath(folder).ToUpperInvariant()+"|"+Path.GetFileName(file).ToUpperInvariant()+"|"+
            Convert.ToHexString(SHA256.HashData(nativeSave));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }
    private Receipt Complete(Action action,string? key=null)
    {
        changed.Clear();recent.Clear();scratchObserved=long.MinValue;pending=workingChanged=extracted=false;
        return new(action,key);
    }

    internal static bool MatchesNative(ReadOnlySpan<byte> b,RivaDosLive.Snapshot frame,bool english)
    {
        if(b.Length<16 || !b.StartsWith("DSA VERSION\0"u8) || b[13]!=3 || b[14]!=(english?2:1) ||
            RivaDosLive.MapArea(frame.AreaId) is not {} area)return false;
        const int payload=97, record=payload+6;
        int found=0;
        for(int offset=16;offset+record*6<=b.Length;)
        {
            int hit=b[offset..].IndexOf("PART"u8);
            if(hit<0)break;
            int start=offset+hit;offset=start+4;
            if(start+6*record>b.Length)break;
            int count=0,lastPart;
            for(lastPart=0;lastPart<6;lastPart++)
            {
                var part=b.Slice(start+lastPart*record,record);
                if(!part.StartsWith("PART\x61\0"u8))break;
                var g=part[6..];
                if(g[0x1c] is 0 or >7 || BinaryPrimitives.ReadUInt16LittleEndian(g[0x25..])!=frame.AreaId ||
                    BinaryPrimitives.ReadUInt16LittleEndian(g[0x27..])!=frame.Angle)continue;
                double x=RivaDosLive.Project(BinaryPrimitives.ReadInt32LittleEndian(g[0x2d..]),area.OriginX);
                double y=RivaDosLive.Project(BinaryPrimitives.ReadInt32LittleEndian(g[0x35..]),area.OriginY);
                if(Math.Abs(x-frame.X)<.08 && Math.Abs(y-frame.Y)<.08)count++;
            }
            if(lastPart!=6)continue;
            offset=start+6*record;
            found+=count;
        }
        return found==1;
    }
}
