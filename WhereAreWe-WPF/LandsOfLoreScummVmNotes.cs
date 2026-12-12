#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.Wpf;

internal sealed partial class LandsOfLoreScummVmLive
{
    // Common::String fields from the same verified ScummVM 2026.4.0 layout.
    private const int TargetName = 0x38, LastSlotName = 0x248, StringFieldBytes = 16;
    private readonly Dictionary<string,SaveStamp> noteSaveBaseline=new(StringComparer.OrdinalIgnoreCase);
    private string? noteSaveFolder,noteSaveTarget;
    private bool notePathInitialized;
    private int? noteExplicitStartupSlot;
    private readonly record struct SaveStamp(long Length,DateTime Modified,DateTime Created);

    // This field is also touched by non-load operations. Call only when the
    // Mapper has independently observed a backward native play clock.
    internal bool TryReadNoteCheckpoint(LandsOfLoreLiveFrame frame,string root,out string? digest)
    {
        digest=null;
        if(!TryGetNoteSavePath(root,out var path) || !TryReadNoteFile(path!,frame,root,true,out digest))
            return false;
        // An external writer or another menu action cannot retarget our read.
        if(!TryGetNoteSavePath(root,out var after) || !string.Equals(path,after,StringComparison.OrdinalIgnoreCase))
        {
            digest=null;
            return false;
        }
        return true;
    }

    // The launcher can supply an exact slot. This proof applies only during
    // startup, not whenever the Mapper reconnects to an already-running game.
    internal bool TryReadStartupNoteCheckpoint(LandsOfLoreLiveFrame frame,string root,out string? digest)
    {
        digest=null;
        if(!TryGetNoteSavePath(root,out var path) || noteExplicitStartupSlot is not int slot ||
           !string.Equals(Path.GetExtension(path),FormattableString.Invariant($".{slot:000}"),StringComparison.Ordinal) ||
           !GetProcessTimes(handle,out long created,out _,out _,out _) ||
           DateTime.UtcNow.ToFileTimeUtc()-created is <0 or >100000000 ||
           !TryReadNoteFile(path!,frame,root,false,out digest))
            return false;
        if(!TryGetNoteSavePath(root,out var after) || !string.Equals(path,after,StringComparison.OrdinalIgnoreCase))
        {
            digest=null;
            return false;
        }
        return true;
    }

    // Poll while attached. A file already present when we attach is not a
    // new save, even if the last-slot field happens to name it.
    internal bool TryReadWrittenNoteCheckpoint(LandsOfLoreLiveFrame frame,string root,out string? digest)
    {
        digest=null;
        if(!TryGetNoteSavePath(root,out var path) || !TryStamp(path!,out var stamp) ||
            DateTime.UtcNow-stamp.Modified>TimeSpan.FromSeconds(4) ||
            noteSaveBaseline.TryGetValue(path!,out var before) && before==stamp)
            return false;
        if(!TryReadNoteFile(path!,frame,root,false,out digest))
            return false;
        if(!TryGetNoteSavePath(root,out var after) || !string.Equals(path,after,StringComparison.OrdinalIgnoreCase))
        {
            digest=null;
            return false;
        }
        noteSaveBaseline[path!]=stamp;
        return true;
    }

    private bool TryGetNoteSavePath(string root,out string? path)
    {
        path=null;
        byte[] targetBuf=new byte[StringFieldBytes], nameBuf=new byte[StringFieldBytes], bytes=new byte[65];
        if(!HasGameWindow || !Read(image+EngineSlot,pointer))return false;
        long engine=BinaryPrimitives.ReadInt64LittleEndian(pointer);
        if(!ValidPointer(engine) || !Read(engine,vtable) || BinaryPrimitives.ReadInt64LittleEndian(vtable)!=image+Vtable ||
           !TryString(engine+TargetName,targetBuf,bytes,out string target))return false;
        if(!notePathInitialized || !string.Equals(target,noteSaveTarget,StringComparison.Ordinal))
        {
            notePathInitialized=true;
            noteSaveTarget=target;
            noteSaveFolder=ResolveNoteFolder(root,target);
            noteSaveBaseline.Clear();
            if(noteSaveFolder!=null)
            {
                try
                {
                    foreach(string file in Directory.EnumerateFiles(noteSaveFolder,target+".???"))
                        if(IsTargetSlot(Path.GetFileName(file),target) && TryStamp(file,out var stamp))
                            noteSaveBaseline.TryAdd(file,stamp);
                }
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    noteSaveFolder=null;
                    noteSaveBaseline.Clear();
                }
            }
        }
        if(noteSaveFolder==null || !TryString(engine+LastSlotName,nameBuf,bytes,out string name) ||
           !IsTargetSlot(name,target) || !Read(image+EngineSlot,pointer) ||
           BinaryPrimitives.ReadInt64LittleEndian(pointer)!=engine) return false;
        path=Path.Combine(noteSaveFolder,name);
        return true;
    }

    private bool TryString(long address,byte[] field,byte[] bytes,out string value)
    {
        value="";
        if(!Read(address,field))return false;
        int n=BinaryPrimitives.ReadInt32LittleEndian(field);
        long addressOfText=BinaryPrimitives.ReadInt64LittleEndian(field.AsSpan(8));
        if(n is <1 or >64 || !ValidPointer(addressOfText) || !Read(addressOfText,bytes) || bytes[n]!=0)
            return false;
        for(int i=0;i<n;i++) if(!ValidNameChar((char)bytes[i]))return false;
        value=Encoding.ASCII.GetString(bytes,0,n);
        return value[0]!='.' && !value.Contains("..",StringComparison.Ordinal);
    }

    private static bool ValidNameChar(char c)=>char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.';
    private static bool IsTargetSlot(string name,string target)=>name.Length==target.Length+4 &&
        name.StartsWith(target+".",StringComparison.OrdinalIgnoreCase) &&
        char.IsAsciiDigit(name[^1]) && char.IsAsciiDigit(name[^2]) && char.IsAsciiDigit(name[^3]);

    private string? ResolveNoteFolder(string root,string target)
    {
        if(!TryReadProcessArguments(out var args))return null;
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ScummVM");
        string config=Path.Combine(folder,"scummvm.ini");
        string? explicitSave=null;
        noteExplicitStartupSlot=null;
        try
        {
            for(int i=1;i<args.Length;i++)
            {
                string a=args[i];
                if(a.StartsWith("--save-slot=",StringComparison.Ordinal))
                {
                    if(!int.TryParse(a.AsSpan(12),out int slot) || slot is <0 or >999)return null;
                    noteExplicitStartupSlot=slot;
                }
                else if(a=="-c" || a=="--config" || a=="--savepath")
                {
                    if(++i>=args.Length)return null;
                    if(a=="--savepath")explicitSave=args[i];else config=args[i];
                }
                else if(a.StartsWith("--config=",StringComparison.Ordinal))config=a[9..];
                else if(a.StartsWith("--savepath=",StringComparison.Ordinal))explicitSave=a[11..];
                else if(a is "-p" or "--path" || a.StartsWith("--path=",StringComparison.Ordinal) ||
                        a.StartsWith("-p",StringComparison.Ordinal) || a.StartsWith("-c",StringComparison.Ordinal))
                    return null;
            }
            if(!Path.IsPathFullyQualified(config) || !File.Exists(config) || new FileInfo(config).Length>262144) return null;
            var lines=File.ReadAllLines(config);
            string? found=MainWindow.ResolveLoreScummProfile(lines,target,null);
            if(found==null || !string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)),found,StringComparison.OrdinalIgnoreCase))return null;
            string section="";
            string? global=null,profile=null;
            foreach(string line in lines)
            {
                string t=line.Trim();
                if(t.StartsWith('[') && t.EndsWith(']'))section=t[1..^1];
                else
                {
                    int split=t.IndexOf('=');
                    if(split<0 || !t[..split].Trim().Equals("savepath",StringComparison.OrdinalIgnoreCase))continue;
                    if(section.Equals(target,StringComparison.OrdinalIgnoreCase))profile=t[(split+1)..].Trim();
                    if(section.Equals("scummvm",StringComparison.OrdinalIgnoreCase))global=t[(split+1)..].Trim();
                }
            }
            string? env=Environment.GetEnvironmentVariable("SCUMMVM_SAVE_PATH");
            if(!string.IsNullOrEmpty(env) && explicitSave==null)return null;
            string path=explicitSave??profile??global??Path.Combine(folder,"Saved games");
            return Path.IsPathFullyQualified(path)? Path.GetFullPath(path):null;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
        { return null; }
    }

    private bool TryReadProcessArguments(out string[] args) => TryReadProcessArguments(handle, out args);

    internal static bool TryReadProcessArguments(SafeProcessHandle handle, out string[] args)
    {
        args=[];
        _=NtQueryInformationProcess(handle,60,IntPtr.Zero,0,out uint size);
        if(size is <16 or >131072)return false;
        IntPtr mem=Marshal.AllocHGlobal((int)size);
        try
        {
            if(NtQueryInformationProcess(handle,60,mem,size,out _)!=0)return false;
            int length=(ushort)Marshal.ReadInt16(mem);
            long start=mem.ToInt64(),str=Marshal.ReadIntPtr(mem,8).ToInt64();
            if(length<2 || (length&1)!=0 || str<start || str>start+size-length)return false;
            string? command=Marshal.PtrToStringUni(new IntPtr(str),length/2);
            if(string.IsNullOrWhiteSpace(command))return false;
            IntPtr argv=CommandLineToArgvW(command,out int argc);
            if(argv==IntPtr.Zero)return false;
            try
            {
                if(argc is <1 or >128)return false;
                var all=new string[argc];
                for(int i=0;i<argc;i++)
                    all[i]=Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv,i*IntPtr.Size))??"";
                args=all;
                return true;
            }
            finally { _=LocalFree(argv); }
        }
        finally { Marshal.FreeHGlobal(mem); }
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(SafeProcessHandle process,int kind,IntPtr data,uint size,out uint returned);

    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    private static extern IntPtr CommandLineToArgvW(string command,out int argc);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr pointer);

    [DllImport("kernel32.dll")]
    private static extern bool GetProcessTimes(SafeProcessHandle process,out long creation,out long exit,out long kernel,out long user);

    private static bool TryStamp(string path,out SaveStamp stamp)
    {
        stamp=default;
        try
        {
            var info=new FileInfo(path);
            if(!info.Exists || info.Length is <64 or >1048576)return false;
            stamp=new(info.Length,info.LastWriteTimeUtc,info.CreationTimeUtc);
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){return false;}
    }

    private bool TryReadNoteFile(string path,LandsOfLoreLiveFrame frame,string root,bool exactTime,out string? digest)
    {
        digest=null;
        try
        {
            if(!TryStamp(path,out var stamp) || frame.PlaySeconds is not uint elapsed)return false;
            byte[] raw=new byte[1048577];
            int n;
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(file.Length!=stamp.Length)return false;
                bool gzip=file.ReadByte()==0x1f && file.ReadByte()==0x8b;
                file.Position=0;
                using var inflated=gzip ? new GZipStream(file,CompressionMode.Decompress,true):null;
                n=((Stream?)inflated??file).ReadAtLeast(raw,raw.Length,false);
            }
            if(n is <64 or >1048576 || !TryStamp(path,out var after) || after!=stamp)return false;
            var save=raw.AsSpan(0,n);
            if(!TryReadNoteSaveSurface(save,frame,elapsed,exactTime,out int surface))return false;
            // Restore the original wall array from CMZ XOR data, rather than
            // assuming equal poses or timestamps prove the same state.
            if(!TryMatchNoteWalls(root,frame,save.Slice(surface,4096),out bool cosmeticFrames))return false;
            for(int i=0;i<1024;i++)
                if((save[surface+4096+i]&7)!=(frame.Flags[i]&7)) return false;
            // A stable second frame disallows binding during a torn load.
            if(!TryRead(out var current) || current==null || current.Area!=frame.Area ||
               current.Party!=frame.Party || current.Facing!=frame.Facing ||
               current.PlaySeconds is not uint observed || observed<elapsed || observed-elapsed>1 ||
               !NoteWallSurfacesMatch(current.Walls,frame.Walls,cosmeticFrames) || !current.Flags.AsSpan().SequenceEqual(frame.Flags))
                return false;
            digest=Convert.ToHexString(SHA256.HashData(save));
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        { return false; }
    }

    private static bool TryReadNoteSaveSurface(ReadOnlySpan<byte> save,LandsOfLoreLiveFrame frame,uint elapsed,bool exactTime,out int surface)
    {
        surface=0;
        if(!save.StartsWith("WWSV"u8)||save[4]!=4||BinaryPrimitives.ReadUInt32BigEndian(save[5..]) is not (24 or 25))
            return false;
        int desc=save[9..Math.Min(save.Length,1034)].IndexOf((byte)0);
        if(desc<0)return false;
        int thumb=9+desc+1+4;
        if(thumb+9>save.Length || (!save[thumb..].StartsWith("THMB"u8) && !save[thumb..].StartsWith("BMHT"u8)))return false;
        uint thumbSize=BinaryPrimitives.ReadUInt32BigEndian(save[(thumb+4)..]);
        if(thumbSize<9 || thumbSize>save.Length-thumb-32)return false;
        int time=thumb+(int)thumbSize+28;
        uint saved=BinaryPrimitives.ReadUInt32BigEndian(save[time..]);
        if(exactTime?saved!=elapsed: saved>elapsed || elapsed-saved>2)return false;
        int core=time+4+4*126;
        if(core+201>save.Length || save[core+18]!=frame.Area ||
           BinaryPrimitives.ReadUInt16BigEndian(save[core..])!=frame.Party ||
           BinaryPrimitives.ReadUInt16BigEndian(save[(core+13)..])!=(int)frame.Facing)return false;
        uint flagCount=BinaryPrimitives.ReadUInt32BigEndian(save[(core+121)..]);
        if(flagCount>256)return false;
        int maskAt=core+201+(int)flagCount;
        if(maskAt+4>save.Length)return false;
        uint present=BinaryPrimitives.ReadUInt32BigEndian(save[maskAt..]);
        uint active=1u<<(frame.Area-1);
        if((present>>29)!=0 || (present&active)==0)return false;
        int before=System.Numerics.BitOperations.PopCount(present&(active-1));
        surface=maskAt+4+400*16+6517*before;
        return surface<=save.Length-5120;
    }

    private static bool TryMatchNoteWalls(string root,LandsOfLoreLiveFrame frame,ReadOnlySpan<byte> xor,out bool cosmeticFrames)
    {
        cosmeticFrames=false;
        string pak=$"L{frame.Area:00}.PAK";
        string nested=Path.Combine(root,"DATA",pak);
        string file=File.Exists(nested)? nested:Path.Combine(root,pak);
        if(new FileInfo(file).Length is <16 or >16000000)return false;
        byte[] archive=File.ReadAllBytes(file);
        var cmz=LandsOfLoreSave.PakEntry(archive,$"LEVEL{frame.Area}.CMZ");
        if(frame.Area==27)
            cosmeticFrames=HasVerifiedCimmeriaWallFrames(LandsOfLoreSave.PakEntry(archive,"LEVEL27.WLL"));
        if(cmz.Length<10)return false;
        uint size=BinaryPrimitives.ReadUInt32LittleEndian(cmz[4..]);
        int payload=10+BinaryPrimitives.ReadUInt16LittleEndian(cmz[8..]);
        if(payload>cmz.Length || size is <4102 or >65536)return false;
        ReadOnlySpan<byte> bitmap=cmz[2] switch
        {
            0 when cmz.Length-payload>=size=>cmz.Slice(payload,(int)size),
            4=>LandsOfLoreSave.Expand(cmz[payload..],(int)size),
            _=>[]
        };
        if(bitmap.Length<6)return false;
        int stride=BinaryPrimitives.ReadUInt16LittleEndian(bitmap[4..]);
        if(stride<4 || 6+1024*stride>bitmap.Length)return false;
        for(int i=0;i<1024;i++)
            for(int edge=0;edge<4;edge++)
                if(!NoteWallMatches(bitmap[6+i*stride+edge]^xor[i*4+edge],frame.Walls[i*4+edge],cosmeticFrames))
                    return false;
        return true;
    }

    // These are three visual frames of the same Castle Cimmeria wall.
    // The verified CD resource gives them identical collision/map/script
    // metadata and only different art indices. Other wall IDs stay exact.
    private static bool HasVerifiedCimmeriaWallFrames(ReadOnlySpan<byte> wll)
    {
        int found=0;
        for(int p=2;p<=wll.Length-12;p+=12)
        {
            var row=wll.Slice(p,12);
            int id=BinaryPrimitives.ReadUInt16LittleEndian(row);
            if(id is <76 or >78)continue;
            if(BinaryPrimitives.ReadUInt16LittleEndian(row[2..])!=1 ||
               BinaryPrimitives.ReadUInt16LittleEndian(row[4..])!=id-15 ||
               !row[6..].SequenceEqual(new byte[]{1,0,7,0,255,255}))return false;
            found|=1<<(id-76);
        }
        return found==7;
    }

    internal static bool NoteWallMatches(int expected,int actual,bool cosmeticFrames) =>
        expected==actual || cosmeticFrames && expected is >=76 and <=78 && actual is >=76 and <=78;

    private static bool NoteWallSurfacesMatch(ReadOnlySpan<byte> a,ReadOnlySpan<byte> b,bool cosmeticFrames)
    {
        if(a.Length!=b.Length)return false;
        if(!cosmeticFrames)return a.SequenceEqual(b);
        for(int i=0;i<a.Length;i++)
            if(!NoteWallMatches(a[i],b[i],cosmeticFrames))return false;
        return true;
    }
}
