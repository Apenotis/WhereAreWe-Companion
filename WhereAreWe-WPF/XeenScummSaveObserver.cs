#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.Wpf;

// ScummVM restores its native play clock on load. A clock discontinuity and a
// unique match against the original save header and party pose are required.
// Merely revisiting an identical tile never restores notes.
internal sealed class XeenScummSaveObserver(string folder, string target, int side, DateTime processStart)
{
    internal readonly record struct Pose(byte Count, byte Map, byte X, byte Y, byte Direction);
    internal sealed record Snapshot(uint Frames, Pose Party, string Hash);
    private sealed record FileState(long Bytes, long Ticks, Snapshot? Save);
    private readonly Dictionary<string,FileState> slots = new(StringComparer.OrdinalIgnoreCase);
    private uint? lastFrames;
    private long lastTime, nextScan, pendingLoad;
    private bool initialized;

    internal XeenSaveObserver.Receipt? Poll(Pose pose, uint frames, long now)
    {
        if (lastFrames is uint previous)
        {
            long delta = (long)frames - previous;
            if (delta < -2 || delta > (now-lastTime)/50 + 10) pendingLoad = now + 1300;
        }
        else if (frames < 30) pendingLoad = now+650;
        lastFrames = frames;
        lastTime = now;
        if (now < nextScan) return null;
        nextScan = now + 165;
        var changed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var files = new DirectoryInfo(folder).EnumerateFiles(target + ".???")
                .Where(f => f.Extension.Length == 4 && f.Extension != ".000" && f.Extension[1..].All(char.IsAsciiDigit))
                .Take(1001).ToArray();
            if (files.Length > 1000) return null;
            var present = new HashSet<string>(files.Select(f=>f.FullName),StringComparer.OrdinalIgnoreCase);
            foreach (string gone in slots.Keys.Where(key=>!present.Contains(key)).ToArray()) slots.Remove(gone);
            foreach (var f in files)
            {
                if (f.Length is < 64 or > 2_000_000) continue;
                long written = f.LastWriteTimeUtc.Ticks;
                if (slots.TryGetValue(f.FullName,out var existing) && existing.Bytes == f.Length &&
                    existing.Ticks == written && existing.Save != null) continue;
                var content = File.ReadAllBytes(f.FullName);
                f.Refresh();
                if (!f.Exists || f.Length != content.Length || f.LastWriteTimeUtc.Ticks != written) continue;
                var save = Parse(content,side);
                if (save == null) { slots.Remove(f.FullName); continue; }
                slots[f.FullName] = new(content.Length,written,save);
                if (initialized && written >= processStart.Ticks) changed.Add(f.FullName);
            }
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
        initialized = true;
        var matches = slots.Where(pair => pair.Value.Save is { } save && pose == save.Party &&
            frames >= save.Frames && frames - save.Frames <= 24).ToArray();
        if (matches.Length > 1 && (changed.Count > 0 || pendingLoad > now))
        {
            pendingLoad=0;
            return new(XeenSaveObserver.Action.Ambiguous,null);
        }
        if (matches.Length != 1)
        {
            if (pendingLoad > now) { pendingLoad=0; return new(XeenSaveObserver.Action.Ambiguous,null); }
            return null;
        }
        var pair = matches[0];
        string key = $"SCUMM-XEEN|{pair.Key.ToUpperInvariant()}|{pair.Value.Save!.Hash}";
        if (changed.Contains(pair.Key)) { pendingLoad=0; return new(XeenSaveObserver.Action.Saved,key); }
        if (pendingLoad > now) { pendingLoad=0; return new(XeenSaveObserver.Action.Loaded,key); }
        return null;
    }

    internal static Snapshot? Parse(byte[] bytes,int side)
    {
        try
        {
            byte[] data = bytes;
            if (bytes.AsSpan().StartsWith(new byte[]{0x1f,0x8b}))
            {
                using var gzip=new GZipStream(new MemoryStream(bytes),CompressionMode.Decompress);
                using var buffer=new MemoryStream();
                byte[] chunk=new byte[16384];
                for(int n;(n=gzip.Read(chunk))!=0;)
                {
                    if(buffer.Length+n>2_000_000) return null;
                    buffer.Write(chunk,0,n);
                }
                data=buffer.ToArray();
            }
            var s=data.AsSpan();
            if (s.Length < 40 || !s.StartsWith("XEEN\0"u8) || s[7] != 2 || side is < 0 or > 1) return null;
            int header = s.Slice(8,Math.Min(256,s.Length-8)).IndexOf((byte)0) + 9;
            if (header < 9 || header > s.Length-8 || !s[header..].StartsWith("THMB"u8)) return null;
            int thumbnail = BinaryPrimitives.ReadInt32BigEndian(s[(header+4)..]);
            if (thumbnail < 9 || thumbnail > s.Length-header-22) return null;
            int meta=header+thumbnail;
            uint frames=BinaryPrimitives.ReadUInt32LittleEndian(s[(meta+10)..]);
            int p=meta+14;
            Pose? pose=null;
            for(int i=0;i<2;i++)
            {
                if(p>s.Length-4) return null;
                int size=BinaryPrimitives.ReadInt32LittleEndian(s[p..]);p+=4;
                if(size<0 || size>s.Length-p || (i!=side && size!=0)) return null;
                if(i==side)
                {
                    var archive=s.Slice(p,size);
                    if (!XeenSaveObserver.TryFindParty(archive,out int off)) return null;
                    var body=archive[off..];
                    if(body[1] is < 1 or > 6 || body[10]>3 || body[11]>=32 || body[12]>=32 || body[13]==0) return null;
                    pose=new(body[1],body[13],body[11],body[12],body[10]);
                }
                p+=size;
            }
            return p+1==s.Length && s[p]==side && pose is { } party
                ? new(frames,party,Convert.ToHexString(SHA256.HashData(data))) : null;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException) { return null; }
    }

    internal static XeenScummSaveObserver? Locate(SafeProcessHandle process,XeenSession.Edition edition,DateTime started)
    {
        if (edition==XeenSession.Edition.World) return null;
        string target=edition==XeenSession.Edition.Clouds ? "cloudsofxeen" : "darksideofxeen";
        string[] args=CommandLine(process);
        string? Flag(string name)
        {
            string prefix=name+"=";
            for(int i=1;i<args.Length;i++)
            {
                if(args[i].StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) return args[i][prefix.Length..];
                if(args[i].Equals(name,StringComparison.OrdinalIgnoreCase) && i+1<args.Length) return args[i+1];
            }
            return null;
        }
        string? explicitFolder=Flag("--savepath");
        if (explicitFolder!=null)
            return args.Contains("mm:"+target,StringComparer.OrdinalIgnoreCase) && Path.IsPathFullyQualified(explicitFolder) &&
                Directory.Exists(explicitFolder) ? new(explicitFolder,target,edition==XeenSession.Edition.Clouds?0:1,started) : null;
        if(args.Length==0 || Flag("--config")!=null || Flag("-c")!=null) return null;
        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ScummVM");
        if (!File.Exists(Path.Combine(root,"scummvm.ini"))) return null;
        try
        {
            string section="";
            var tags=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var folders=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string raw in File.ReadLines(Path.Combine(root,"scummvm.ini")))
            {
                string line=raw.Trim();
                if(line.StartsWith('[') && line.EndsWith(']')) { section=line[1..^1];continue; }
                int split=line.IndexOf('=');
                if(split<=0) continue;
                string key=line[..split].Trim(),value=line[(split+1)..].Trim();
                if(key.Equals("gameid",StringComparison.OrdinalIgnoreCase))tags[section]=value;
                if(key.Equals("savepath",StringComparison.OrdinalIgnoreCase))folders[section]=value;
            }
            var candidates=tags.Where(t=>t.Value.Equals(target,StringComparison.OrdinalIgnoreCase)).Select(t=>t.Key).ToArray();
            if(candidates.Length!=1 || candidates[0].Length==0 ||
                candidates[0].Any(c=>!(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return null;
            string folder=folders.GetValueOrDefault(candidates[0]) ?? folders.GetValueOrDefault("scummvm") ?? Path.Combine(root,"Saved games");
            return Path.IsPathFullyQualified(folder) && Directory.Exists(folder) ?
                new(folder,candidates[0],edition==XeenSession.Edition.Clouds?0:1,started) : null;
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    private static string[] CommandLine(SafeProcessHandle process)
    {
        NtQueryInformationProcess(process,60,IntPtr.Zero,0,out int size);
        if (size is < 16 or > 65536) return [];
        var ptr=Marshal.AllocHGlobal(size);
        try
        {
            if(NtQueryInformationProcess(process,60,ptr,size,out _)!=0) return [];
            var text=Marshal.PtrToStringUni(Marshal.ReadIntPtr(ptr,8),Marshal.ReadInt16(ptr)/2);
            if(string.IsNullOrEmpty(text))return [];
            var list=CommandLineToArgvW(text,out int count);
            if(list==IntPtr.Zero)return [];
            try
            {
                var output=new string[count];
                for(int i=0;i<count;i++)output[i]=Marshal.PtrToStringUni(Marshal.ReadIntPtr(list,i*IntPtr.Size)) ?? "";
                return output;
            }
            finally { LocalFree(list); }
        }
        finally { Marshal.FreeHGlobal(ptr); }
    }
    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(SafeProcessHandle process,int code,IntPtr buffer,int size,out int returned);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    private static extern IntPtr CommandLineToArgvW(string commandLine,out int count);
    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr pointer);
}
