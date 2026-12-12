#nullable enable
using System.Buffers.Binary;
using System.IO;

namespace WhereAreWe.Wpf;

// The original Blade of Destiny rebuilds its scratch character files when
// loading but does not touch the loaded GAM. Saving also writes GAMES.NAM.
// Only bind a unique local GAM with the exact native party and copied characters.
internal sealed class SchicksalsklingeSaveObserver
{
    private sealed record Stamp(long Size,long Written);
    private sealed record Candidate(string File,Stamp Stamp,byte[] Bytes);
    private readonly string root,temp,names;
    private readonly long birth;
    private Stamp? namesStamp;
    private long observedBurst,started,lastPoll;
    internal SchicksalsklingeSaveObserver(string install,DateTime processStart)
    {
        root=Path.GetFullPath(install);temp=Path.Combine(root,"TEMP");names=Path.Combine(root,"GAMES.NAM");
        birth=processStart.ToUniversalTime().Ticks;
        namesStamp=Stat(names,45,45);
    }
    private static Stamp? Stat(string file,int minimum,int maximum)
    {
        try
        {
            var info=new FileInfo(file);
            return info.Exists && info.Length>=minimum && info.Length<=maximum &&
                (info.Attributes & FileAttributes.ReparsePoint)==0 ? new(info.Length,info.LastWriteTimeUtc.Ticks):null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    private static byte[]? Read(string file,Stamp before)
    {
        try
        {
            using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(stream.Length!=before.Size)return null;
            byte[] data=new byte[(int)before.Size];stream.ReadExactly(data);
            return Stat(file,data.Length,data.Length)==before?data:null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    internal RivaSaveObserver.Receipt? Poll(SchicksalsklingeDosLive.Snapshot frame,long now)
    {
        if(now-lastPoll<150)return null;
        lastPoll=now;
        try
        {
            var characters=Directory.EnumerateFiles(temp,"*.CHR").Take(65).Select(f=>(File:f,Stamp:Stat(f,1754,1754)))
                .Where(e=>e.Stamp!=null).OrderByDescending(e=>e.Stamp!.Written).ToArray();
            if(characters.Length>64 || characters.FirstOrDefault().Stamp is not {} newest ||
                newest.Written<birth || newest.Written<=observedBurst)return null;
            // Do not mistake a single skill/equipment change for a save operation.
            const long grouping=TimeSpan.TicksPerSecond/3;
            var cohort=characters.Where(c=>newest.Written-c.Stamp!.Written<=grouping).ToArray();
            if(cohort.Length<2){observedBurst=newest.Written;return null;}
            if(started==0)started=now;
            if(now-started>6000)return Finish(newest.Written,RivaSaveObserver.Action.Unverified);
            if(DateTime.UtcNow.Ticks-newest.Written<TimeSpan.TicksPerSecond/2)return null;
            var list=Stat(names,45,45);
            if(list==null || Read(names,list) is not {} slotNames)return null;
            // A save writes the slot ledger after closing its GAM; a load does not.
            bool saving=list!=namesStamp && Math.Abs(list.Written-newest.Written)<=TimeSpan.TicksPerSecond/2;
            if(list.Written<birth) saving=false;
            if(!saving)
            {
                // In-game loads also extract the built-in NPC records in a
                // single burst. An ordinary party edit does not do that.
                int restored=Directory.EnumerateFiles(temp,"*.NPC").Take(32)
                    .Count(path=>Stat(path,1754,1754) is {} npc &&
                        Math.Abs(npc.Written-newest.Written)<=TimeSpan.TicksPerSecond/2);
                if(restored<2){observedBurst=newest.Written;started=0;return null;}
            }
            var slots=Directory.EnumerateFiles(root,"*.GAM").Take(65).ToArray();
            if(slots.Length>64)return Finish(newest.Written,RivaSaveObserver.Action.Unverified);
            var active=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<5;i++)
            {
                string name=System.Text.Encoding.Latin1.GetString(slotNames,i*9,8).Split('\0')[0].TrimEnd()
                    .Replace(' ','_').PadRight(8,'_');
                // The DOS game uses exactly its registered slot names.
                if(name.Any(char.IsSurrogate) || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)continue;
                active.Add(name+".GAM");
            }
            var blobs=new List<byte[]>(cohort.Length);
            foreach(var item in cohort)
            {
                if(Read(item.File,item.Stamp!) is not {} data)return null;
                // The original also copies inactive character templates after a load.
                if(data[0x8a] is >=1 and <=7 && !blobs.Any(x=>x.AsSpan().SequenceEqual(data)))blobs.Add(data);
            }
            var candidates=new List<Candidate>();
            foreach(string path in slots.Where(path=>active.Contains(Path.GetFileName(path))))
            {
                var stamp=Stat(path,8192,2_000_000);
                if(stamp==null)continue;
                if(Read(path,stamp) is not {} bytes)return null;
                if(!MatchesNative(bytes,frame,blobs))continue;
                candidates.Add(new(path,stamp,bytes));
            }
            if(candidates.Count!=1 || candidates[0] is not {} chosen)
                return Finish(newest.Written,RivaSaveObserver.Action.Unverified);
            if(saving && Math.Abs(chosen.Stamp.Written-list.Written)>TimeSpan.TicksPerSecond/2)
                return Finish(newest.Written,RivaSaveObserver.Action.Unverified);
            return Finish(newest.Written,saving?RivaSaveObserver.Action.Saved:RivaSaveObserver.Action.Loaded,
                RivaSaveObserver.Key(root,chosen.File,chosen.Bytes));
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
        {return null;}
    }
    private RivaSaveObserver.Receipt Finish(long burst,RivaSaveObserver.Action kind,string? key=null)
    {
        observedBurst=burst;started=0;namesStamp=Stat(names,45,45);
        return new(kind,key);
    }
    internal static bool MatchesNative(ReadOnlySpan<byte> buffer,SchicksalsklingeDosLive.Snapshot frame,IReadOnlyList<byte[]> characters)
    {
        if(buffer.Length<8192 || !buffer.StartsWith("DSA VERSION\0"u8) || buffer[14]!=3 ||
            characters.Count<2)return false;
        int offset=BinaryPrimitives.ReadInt32LittleEndian(buffer[16..]);
        if(offset<7000 || offset>=buffer.Length-1753 || (buffer.Length-offset)%1754!=0)return false;
        var state=buffer[20..];
        bool dungeon=state[0x3a]!=0;
        int area=dungeon?1000+16*state[0x3a]+state[0x41]:state[0x33];
        if(area!=frame.Area || dungeon!=frame.Dungeon || state[9]!=(int)frame.Facing ||
            BinaryPrimitives.ReadUInt16LittleEndian(state[16..])!=frame.X ||
            BinaryPrimitives.ReadUInt16LittleEndian(state[18..])!=frame.Y)return false;
        foreach(byte[] hero in characters)
        {
            bool found=false;
            for(int pos=offset;pos+1754<=buffer.Length;pos+=1754)
                if(buffer.Slice(pos,1754).SequenceEqual(hero)){found=true;break;}
            if(!found)return false;
        }
        return true;
    }
}
