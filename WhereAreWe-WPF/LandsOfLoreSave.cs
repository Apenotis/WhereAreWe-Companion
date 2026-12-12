#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// Layout notes: ScummVM's LoL saved-game and resource readers. Independently
// implemented bounded readers, no game assets or source copied into the Mapper.
internal static class LandsOfLoreSave
{
    internal const string Profile = "LandsOfLore";
    internal static string NoteDigest(ReadOnlySpan<byte> nativeSave) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(nativeSave));
    private const int Levels = 29;
    private const int MaxSave = 1024 * 1024;
    private const int BlockBytes = 4096;
    private const int SurfaceBytes = 5120;
    internal sealed record Snapshot(int Area, int Party, DungeonFacing Facing, Dictionary<int, LevelMap> Maps, bool ScummVm)
    {
        internal int[] Inventory { get; init; }=[];
        internal int[]? KnownSpells { get; init; }
        internal LoreHelpProgress HelpProgress { get; init; }
        internal string? NotesCheckpoint { get; init; }
    }

    private static int Offset16(ReadOnlySpan<byte> d, int at, bool little) =>
        little ? BinaryPrimitives.ReadUInt16LittleEndian(d[at..]) : BinaryPrimitives.ReadUInt16BigEndian(d[at..]);
    private static uint Read32(ReadOnlySpan<byte> d, int at, bool little) =>
        little ? BinaryPrimitives.ReadUInt32LittleEndian(d[at..]) : BinaryPrimitives.ReadUInt32BigEndian(d[at..]);
    private static int CheckedOffset(uint value, int bound) =>
        value <= bound ? (int)value : throw Invalid();
    private static InvalidDataException Invalid() => new("Nicht unterstützte, unvollständige oder beschädigte Lands-of-Lore-Datei.");

    internal static Snapshot Load(string path, string dataFolder)
    {
        if (!HasData(dataFolder))
            throw new InvalidDataException("Im ausgewählten Ordner fehlt L01.PAK (oft im Unterordner DATA).");
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length is < 64 or > MaxSave)
            throw Invalid();
        int a = file.ReadByte(), b = file.ReadByte();
        file.Position = 0;
        using var inflated = a == 0x1f && b == 0x8b ? new GZipStream(file, CompressionMode.Decompress, true) : null;
        Stream input = (Stream?)inflated ?? file;
        byte[] raw = new byte[MaxSave + 1];
        int n = input.ReadAtLeast(raw, raw.Length, false);
        if (n < 64 || n > MaxSave)
            throw Invalid();
        return Parse(raw.AsSpan(0, n), dataFolder) with { NotesCheckpoint = NoteDigest(raw.AsSpan(0,n)) };
    }

    internal static bool HasData(string? path) => path != null &&
        (File.Exists(Path.Combine(path, "L01.PAK")) || File.Exists(Path.Combine(path, "DATA", "L01.PAK")));

    internal static Snapshot Parse(ReadOnlySpan<byte> d, string dataFolder, Dictionary<int, int[]>? dosVisits = null)
    {
        bool native = !d.StartsWith("WWSV"u8);
        int core = -1;
        if (native)
        {
            foreach (int i in new int[] {30, 60, 80})
                if (d.Length >= i + 16 && d[i..].StartsWith("CD04"u8) && d[(i+6)..].StartsWith(" CD1"u8))
                {
                    if (core >= 0) throw Invalid();
                    core = i + 16 + 4*130;
                }
        }
        else
        {
            // Game ID 4 and formats 24/25 are corroborated by the installed ScummVM saves.
            if (d.Length < 64 || d[4] != 4 || Read32(d, 5, false) is not (24 or 25))
                throw Invalid();
            int len = d[9..Math.Min(d.Length, 1034)].IndexOf((byte)0);
            if (len < 0) throw Invalid();
            int thumb = 9+len+1+4;
            if (thumb+9 > d.Length || (!d[thumb..].StartsWith("THMB"u8) && !d[thumb..].StartsWith("BMHT"u8)))
                throw Invalid();
            int thumbSize = CheckedOffset(Read32(d, thumb+4, false), d.Length-thumb);
            if (thumbSize < 9) throw Invalid();
            core = thumb + thumbSize + 32 + 4*126;
        }
        if (core < 0 || core+600 > d.Length)
            throw Invalid();
        int area = d[core+(native ? 21 : 18)], party = Offset16(d,core,native);
        int dir = Offset16(d,core+(native ? 15 : 13),native);
        if (area is < 1 or > Levels || party >= 1024 || dir > 3)
            throw Invalid();
        int maskAt;
        if (native) maskAt = core+553;
        else
        {
            int flagCount = CheckedOffset(Read32(d,core+121,false),256);
            maskAt = core+125+flagCount+76;
        }
        int records = maskAt + 4 + (native ? 6 : 0) + 400*16;
        if (records > d.Length)
            throw Invalid();
        uint present = Read32(d,maskAt,native);
        if ((present >> Levels) != 0 || (present & (1u << (area-1))) == 0)
            throw Invalid();

        LoreHelpProgress geometryEvidence = LoreHelpProgress.None;
        var maps = new Dictionary<int, LevelMap>();
        var titles = ReadMapTitles(dataFolder);
        var placeNames = ReadPlaceNames(dataFolder);
        for (int level=1; level<=Levels; level++)
        {
            bool exists = (present & (1u << (level-1))) != 0;
            if (!exists && !native) continue;
            int recordSize = native ? 2500 : 6517;
            if (records > d.Length-recordSize)
            {
                if (!exists && native) continue;
                throw Invalid();
            }
            if (exists)
            {
                ReadOnlySpan<byte> surface;
                if (native)
                {
                    int compressed = Offset16(d,records+4,true);
                    if (compressed is < 1 or > 2494) throw Invalid();
                    surface = Expand(d.Slice(records+6,compressed), SurfaceBytes);
                }
                else surface = d.Slice(records,SurfaceBytes);

                if (level == area)
                    geometryEvidence = LandsOfLoreHelpProgress.Geometry(level,surface[..BlockBytes],surface[BlockBytes..],party);
                var map = CreateMap(level, titles.GetValueOrDefault(level));
                map.PreviewParty = level == area ? party : -1;
                map.PreviewFacing = (DungeonFacing)dir;
                for (int tile=0; tile<1024; tile++)
                    if ((surface[BlockBytes+tile] & 7) == 7 || (level == area && tile == party))
                        map.Tiles.Add(tile);
                // Native flags are authoritative after the original automap becomes available.
                // Before then, only Mapper visits captured when this exact slot was saved are eligible.
                bool hasNativeFlags = false;
                foreach (int tile in map.Tiles) hasNativeFlags |= (surface[BlockBytes+tile] & 7) == 7;
                if (native && !hasNativeFlags && dosVisits?.GetValueOrDefault(level) is { } visits)
                    foreach (int tile in visits)
                        if ((uint)tile < 1024) map.Tiles.Add(tile);
                if (map.Tiles.Count != 0)
                {
                    map.Geometry=DecodeGeometry(dataFolder,level,surface[..BlockBytes],map.Tiles,placeNames);
                    maps.Add(level,map);
                }
            }
            records += recordSize;
        }
        return new Snapshot(area,party,(DungeonFacing)dir,maps,!native)
        {
            Inventory=ReadInventory(d,core,maskAt + 4 + (native ? 6 : 0),native),
            KnownSpells=DecodeSpellbook(d.Slice(maskAt-7,7)),
            HelpProgress=LandsOfLoreHelpProgress.Decode(d.Slice(core+(native?124:125), native ? LandsOfLoreHelpProgress.BytesNeeded : Math.Min(LandsOfLoreHelpProgress.BytesNeeded,maskAt-core-201)),geometryEvidence)
        };
    }

    // Native and supported ScummVM save formats place the seven book slots
    // immediately before the level mask. An unknown layout is not a blank book.
    internal static int[]? DecodeSpellbook(ReadOnlySpan<byte> slots)
    {
        if (slots.Length!=7) return null;
        var ids=new List<int>(7);
        bool empty=false;
        foreach(byte slot in slots)
        {
            if(slot==0xff) { empty=true; continue; }
            if(empty || slot>6 || ids.Contains(slot)) return null;
            ids.Add(slot);
        }
        return ids.Count>0 && ids[0]==0 ? ids.ToArray() : null;
    }

    internal static LevelMap CreateMap(int level, (string? German, string? English) title) =>
        new LevelMap
        {
            Level = level, CustomWidth = 32, CustomHeight = 32,
            Title = title.English ?? $"Area {level}", GermanTitle = title.German ?? $"Gebiet {level}"
        }.WithPersonalNotes(Profile, "Lands of Lore");

    internal static Dictionary<int, (string? German, string? English)> ReadMapTitles(string root)
    {
        var titles = new Dictionary<int, (string? German, string? English)>();
        string nested = Path.Combine(root, "DATA", "STARTUP.PAK");
        string path = File.Exists(nested) ? nested : Path.Combine(root, "STARTUP.PAK");
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length is < 128 or > 4_000_000)
                return titles;
            var archive = new byte[(int)stream.Length];
            stream.ReadExactly(archive);
            ReadTitles("LANDS.GER", german: true);
            ReadTitles("LANDS.ENG", german: false);

            void ReadTitles(string language, bool german)
            {
                try
                {
                    var table = PakEntry(archive, language);
                    // The DOS automap uses global text IDs starting at 0x4211 for map 1.
                    for (int level = 1; level <= Levels; level++)
                    {
                        var title = LandsOfLoreItems.ReadGameString(table, 0x210 + level);
                        if (title == null)
                            continue;
                        var current = titles.GetValueOrDefault(level);
                        titles[level] = german ? (title, current.English) : (current.German, title);
                    }
                }
                catch (InvalidDataException) { } // Optional localization must not prevent mapping.
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return titles;
    }

    private static int[] ReadInventory(ReadOnlySpan<byte> d,int core,int objects,bool native)
    {
        int stride=native?130:126, equip=native?80:76, inventory=core+(native?22:19);
        var indexes=new HashSet<int>();
        for(int i=0;i<48;i++) indexes.Add(Offset16(d,inventory+2*i,native));
        indexes.Add(Offset16(d,inventory+98,native)); // hand; current inventory scroll is at +96
        for(int actor=0;actor<4;actor++)
        {
            int p=core-(4-actor)*stride;
            if((Offset16(d,p,native)&1)!=0)
                for(int slot=0;slot<11;slot++)indexes.Add(Offset16(d,p+equip+slot*2,native));
        }
        var result=new HashSet<int>();
        foreach(int j in indexes)
        {
            if(j is <=0 or >=400)continue;
            int at=objects+j*16;
            int id=Offset16(d,at+12,native);
            if(id is >=16 and <1024 && (Offset16(d,at+14,native)&0x8000)==0)result.Add(id);
        }
        return result.OrderBy(i=>i).ToArray();
    }

    internal static DungeonGeometry DecodeGeometry(string root,int level,ReadOnlySpan<byte> change,IReadOnlySet<int> visible,
        IReadOnlyDictionary<int,(string? German,string? English)>? placeNames=null)
    {
        var archive=ReadLevelArchive(root,level);
        var cmz=PakEntry(archive,$"LEVEL{level}.CMZ");
        if(cmz.Length<10) throw Invalid();
        int decodedSize = CheckedOffset(Read32(cmz,4,true),65536), payload=10+Offset16(cmz,8,true);
        if (payload > cmz.Length || decodedSize < 4102)
            throw Invalid();
        byte[] bitmap = cmz[2] switch
        {
            0 when cmz.Length-payload >= decodedSize => cmz.Slice(payload,decodedSize).ToArray(),
            4 => Expand(cmz[payload..],decodedSize),
            _ => throw Invalid()
        };
        int stride=Offset16(bitmap,4,true);
        if (stride < 4 || 6+1024*stride > bitmap.Length)
            throw Invalid();
        var walls = new byte[BlockBytes];
        for (int tile=0;tile<1024;tile++)
            for (int edge=0;edge<4;edge++)
                walls[tile*4+edge]=(byte)(bitmap[6+tile*stride+edge]^change[tile*4+edge]);
        return ParseFeatures(archive,level,placeNames??ReadPlaceNames(root)).Decode(walls,visible);
    }

    private static byte[] ReadLevelArchive(string root,int level)
    {
        if(level is <1 or >Levels) throw Invalid();
        string pak=$"L{level:00}.PAK";
        string nested=Path.Combine(root,"DATA",pak);
        string file=File.Exists(nested)? nested : Path.Combine(root,pak);
        if(!File.Exists(file) || new FileInfo(file).Length is <16 or >16_000_000)
            throw new InvalidDataException($"{pak} fehlt im ausgewählten Lands-of-Lore-Datenordner.");
        return File.ReadAllBytes(file);
    }

    internal static LandsOfLoreFeatures LoadFeatures(string root,int level) =>
        ParseFeatures(ReadLevelArchive(root,level),level,ReadPlaceNames(root));

    private static Dictionary<int,(string? German,string? English)> ReadPlaceNames(string root)
    {
        var names=new Dictionary<int,(string? German,string? English)>();
        string nested=Path.Combine(root,"DATA","STARTUP.PAK");
        string path=File.Exists(nested)?nested:Path.Combine(root,"STARTUP.PAK");
        try
        {
            using var stream=File.OpenRead(path);
            if (stream.Length is <128 or >4_000_000) return names;
            var bytes=new byte[(int)stream.Length];
            stream.ReadExactly(bytes);
            ReadLanguage("LANDS.GER",true);
            ReadLanguage("LANDS.ENG",false);
            void ReadLanguage(string language,bool german)
            {
                try
                {
                    var table=PakEntry(bytes,language);
                    foreach(int id in LandsOfLorePlace.KnownNameIds)
                    {
                        if(LandsOfLoreItems.ReadGameString(table,id&0x3fff) is not { } raw) continue;
                        var culture=System.Globalization.CultureInfo.GetCultureInfo(german?"de-DE":"en-US");
                        var name=culture.TextInfo.ToTitleCase(raw.ToLower(culture));
                        var pair=names.GetValueOrDefault(id);
                        names[id]=german?(name,pair.English):(pair.German,name);
                    }
                }
                catch(InvalidDataException) { }
            }
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        return names;
    }

    private static LandsOfLoreFeatures ParseFeatures(ReadOnlySpan<byte> archive,int level,
        IReadOnlyDictionary<int,(string? German,string? English)> placeNames)
    {
        var wll=PakEntry(archive,$"LEVEL{level}.WLL");
        ReadOnlySpan<byte> legend=default;
        try { legend=PakEntry(archive,$"LEVEL{level}.XXX"); }
        catch(InvalidDataException) { } // Optional landmarks do not block wall and floor decoding.
        return new LandsOfLoreFeatures(level,wll,legend,placeNames);
    }

    internal static ReadOnlySpan<byte> PakEntry(ReadOnlySpan<byte> archive,string wanted)
    {
        int begin=CheckedOffset(Read32(archive,0,true),archive.Length), limit=begin, cursor=4;
        while (cursor<limit)
        {
            ReadOnlySpan<byte> names=archive[cursor..limit];
            int len=names.IndexOf((byte)0);
            if(len<=0 || len>255 || cursor+len+5>limit) break;
            string name=Encoding.ASCII.GetString(names[..len]);
            cursor+=len+1;
            uint following=Read32(archive,cursor,true);
            cursor+=4;
            int end=following==0 || cursor==limit ? archive.Length : CheckedOffset(following,archive.Length);
            if (end < begin) throw Invalid();
            if (name.Equals(wanted,StringComparison.OrdinalIgnoreCase))
                return archive[begin..end];
            if (end==archive.Length) break;
            begin=end;
        }
        throw new InvalidDataException($"{wanted} fehlt in den Lands-of-Lore-Spieldaten.");
    }

    // Decode the four frame encodings with strict source and destination bounds.
    internal static byte[] Expand(ReadOnlySpan<byte> input,int expected)
    {
        var result=new byte[expected];
        int src=0,dst=0;
        while (dst<expected && src<input.Length)
        {
            int code=input[src++], len, from;
            if (code==128) break;
            if (code is >=129 and <=191)
            {
                len=code-128;
                if (len>input.Length-src || len>expected-dst) throw Invalid();
                input.Slice(src,len).CopyTo(result.AsSpan(dst));
                src+=len; dst+=len;
                continue;
            }
            if (code==254)
            {
                if (input.Length-src<3) throw Invalid();
                len=Offset16(input,src,true);
                if (len<=0 || len>expected-dst) throw Invalid();
                Array.Fill(result,input[src+2],dst,len);
                src+=3; dst+=len;
                continue;
            }
            if (code<128)
            {
                if (src>=input.Length) throw Invalid();
                len=(code>>4)+3;
                from=dst-(((code&15)<<8)|input[src++]);
            }
            else
            {
                int need=code==255 ? 4 : 2;
                if (input.Length-src<need) throw Invalid();
                len=code==255 ? Offset16(input,src,true) : (code&63)+3;
                src+=need-2;
                from=Offset16(input,src,true);
                src+=2;
            }
            if (from<0 || from>=dst || len<=0 || len>expected-dst)
                throw Invalid();
            for(int i=0;i<len;i++)
                result[dst++]=result[from++];
        }
        if(dst!=expected) throw Invalid();
        return result;
    }
}


