#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace WhereAreWe.Wpf;

// Stock Star Trail touches the selected .GAM and writes the automap scratch
// during both save and load. A changed complete payload is a save; an
// unchanged payload loaded with the same native party pose is a restore.
internal sealed class SternenschweifSaveObserver
{
    private sealed record Slot(long Size,long Stamp,string Digest);
    private readonly string saves,watch;
    private readonly Dictionary<string,Slot> previous=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,(Slot Before,Slot After)> candidates=new(StringComparer.OrdinalIgnoreCase);
    private long watchStamp,lastPoll,until;
    private const long PairWindow=TimeSpan.TicksPerSecond/2;
    internal SternenschweifSaveObserver(string install)
    {
        saves=Path.Combine(install,"GAMES");watch=Path.Combine(install,"TEMP","AMAPWTCH.DAT");
        Capture(out _);
        candidates.Clear();
        watchStamp=Stamp(watch)?.Written??0;
    }
    private static (long Size,long Written)? Stamp(string file)
    {
        try
        {
            var info=new FileInfo(file);
            return info.Exists && info.Length is >=1024 and <=2_000_000 &&
                (info.Attributes & FileAttributes.ReparsePoint)==0 ? (info.Length,info.LastWriteTimeUtc.Ticks):null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    private static byte[]? Read(string path,(long Size,long Written) stamp)
    {
        try
        {
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(stream.Length!=stamp.Size)return null;
            byte[] result=new byte[(int)stamp.Size];stream.ReadExactly(result);
            return Stamp(path)==stamp?result:null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    private bool Capture(out bool changes)
    {
        changes=false;
        try
        {
            var slots=Directory.EnumerateFiles(saves,"*.GAM").OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).Take(65).ToArray();
            if(slots.Length>64)return false;
            foreach(string file in slots)
            {
                if(Stamp(file) is not {} stamp)continue;
                bool had=previous.TryGetValue(file,out var old);
                if(had && old!.Size==stamp.Size && old.Stamp==stamp.Written)continue;
                if(Read(file,stamp) is not {} data)continue;
                var entry=new Slot(stamp.Size,stamp.Written,Convert.ToHexString(SHA256.HashData(data)));
                previous[file]=entry;
                if(!candidates.TryGetValue(file,out var earlier))
                    candidates[file]=(old??new(0,0,""),entry);
                else candidates[file]=(earlier.Before,entry);
                changes=true;
            }
            var disk=slots.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach(string name in previous.Keys.Where(k=>!disk.Contains(k)).ToArray())
            {previous.Remove(name);candidates.Remove(name);}
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return false;}
    }
    internal RivaSaveObserver.Receipt? Poll(SternenschweifDosLive.Snapshot frame,long now)
    {
        if(now-lastPoll<120)return null;
        lastPoll=now;
        if(!Capture(out bool changed))return null;
        var scratch=Stamp(watch);
        if(changed)until=now+5500;
        if(candidates.Count==0)return null;
        if(now>until)
        {
            bool possibleLoad=scratch is {} eventStamp && eventStamp.Written!=watchStamp && candidates.Values.Any(e=>Math.Abs(e.After.Stamp-eventStamp.Written)<=PairWindow);
            candidates.Clear();
            return possibleLoad?new(RivaSaveObserver.Action.Unverified,null):null;
        }
        if(scratch is not {Size:110592} stamp || changed || stamp.Written==watchStamp ||
            DateTime.UtcNow.Ticks-stamp.Written<PairWindow)return null;
        var recent=candidates.Where(e=>Math.Abs(e.Value.After.Stamp-stamp.Written)<=PairWindow).ToArray();
        if(recent.Length!=1)
        {
            if(recent.Length==0)return null;
            candidates.Clear();watchStamp=stamp.Written;return new(RivaSaveObserver.Action.Unverified,null);
        }
        var (path,(before,after))=recent[0];
        if(Read(path,(after.Size,after.Stamp)) is not {} slot || Read(watch,stamp) is not {} automap ||
            slot.AsSpan().IndexOf(automap)<0 || !MatchesNative(slot,frame))return null;
        candidates.Clear();watchStamp=stamp.Written;
        if(previous.Values.Count(s=>s.Digest==after.Digest)!=1)
            return new(RivaSaveObserver.Action.Unverified,null);
        bool loaded=before.Digest==after.Digest;
        if(loaded)
        {
            // Saving identical bytes is not necessarily a load. An actual
            // reload re-extracts the character file alongside the automap.
            string partyScratch=Path.Combine(Path.GetDirectoryName(watch)!,"CHARS2.DAT");
            if(Stamp(partyScratch) is not {} party || Math.Abs(party.Written-after.Stamp)>PairWindow ||
                Read(partyScratch,party) is not {} characters || slot.AsSpan().IndexOf(characters)<0)
                return new(RivaSaveObserver.Action.Unverified,null);
        }
        return new(loaded?RivaSaveObserver.Action.Loaded:RivaSaveObserver.Action.Saved,
            RivaSaveObserver.Key(saves,path,slot));
    }
    internal static bool MatchesNative(ReadOnlySpan<byte> b,SternenschweifDosLive.Snapshot frame)
    {
        if(b.Length<16 || !b.StartsWith("DSA VERSION\0"u8) || b[13]!=2 || frame.Facing==null)return false;
        const int record=79;
        int matched=0;
        for(int p=16;p+6*record<=b.Length;)
        {
            int hit=b[p..].IndexOf("PART"u8);
            if(hit<0)break;
            int start=p+hit;p=start+4;
            if(start+6*record>b.Length)break;
            int seen=0,i;
            for(i=0;i<6;i++)
            {
                var chunk=b.Slice(start+i*record,record);
                if(!chunk.StartsWith("PARTI\0"u8))break;
                var part=chunk[6..];
                var facing=part[28] switch
                {
                    0=>WhereAreWe.EyeOfTheBeholder.DungeonFacing.South,1=>WhereAreWe.EyeOfTheBeholder.DungeonFacing.West,
                    2=>WhereAreWe.EyeOfTheBeholder.DungeonFacing.North,3 or 255=>WhereAreWe.EyeOfTheBeholder.DungeonFacing.East,
                    _=>(WhereAreWe.EyeOfTheBeholder.DungeonFacing?)null
                };
                if(part[46] is >=1 and <=7 &&
                    SternenschweifDosLive.AreaFor(part[32],part[34])?.Id==frame.Area.Id &&
                    BinaryPrimitives.ReadUInt16LittleEndian(part[38..])==frame.X &&
                    BinaryPrimitives.ReadUInt16LittleEndian(part[42..])==frame.Y && facing==frame.Facing)seen++;
            }
            if(i==6){matched+=seen;p=start+6*record;}
        }
        return matched==1;
    }
}
