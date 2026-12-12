
#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// Play the help that ships with the installed game; this project carries no game text or art.
internal static class RivaWalkthrough
{
    internal sealed record Chapter(string Id,string Art,string GroupDe,string GroupEn,string De,string En)
    {
        internal string Group(bool en)=>en?GroupEn:GroupDe;
        internal string Name(bool en)=>en?En:De;
    }
    internal sealed record Section(string Title,(int? Number,string Text)[] Paragraphs);
    internal static readonly Chapter[] Chapters=
    [
        new("RIVA01H","RI1","Stadt","City","Hafenstadt Riva","City of Riva"),
        new("BORON01","BO1","Boronsacker","Boron's Field","Der Friedhof","The cemetery"),
        new("BORON02","BO2","Boronsacker","Boron's Field","Die Gruft","The crypt"),
        new("ENVI02","EN2","Umland & Zwergenbinge","Outskirts & dwarven mine","Umland von Riva","Outskirts of Riva"),
        new("MINE01","MI1","Umland & Zwergenbinge","Outskirts & dwarven mine","Zwergenbinge: Ebene 1","Dwarven mine: level 1"),
        new("MINE02","MI2","Umland & Zwergenbinge","Outskirts & dwarven mine","Zwergenbinge: Ebene 2","Dwarven mine: level 2"),
        new("MINE03","MI3","Umland & Zwergenbinge","Outskirts & dwarven mine","Zwergenbinge: Ebene 3","Dwarven mine: level 3"),
        new("SEWER01","KA1","Kanalisation","Sewers","Erste Kanalanlage","First sewer complex"),
        new("SEWER02","KA2","Kanalisation","Sewers","Zweite Kanalanlage","Second sewer complex"),
        new("ENVI01","EN1","Sumpf & Magierturm","Swamp & wizard's tower","Der Sumpf","The swamp"),
        new("MAGT01","MA1","Sumpf & Magierturm","Swamp & wizard's tower","Garten des Magiers","The wizard's garden"),
        new("MAGT02","MA2","Sumpf & Magierturm","Swamp & wizard's tower","Magierturm: 1. Etage","Wizard's tower: first floor"),
        new("MAGT03","MA3","Sumpf & Magierturm","Swamp & wizard's tower","Magierturm: 2. Etage","Wizard's tower: second floor"),
        new("MAGT04","MA4","Sumpf & Magierturm","Swamp & wizard's tower","Magierturm: 3. Etage","Wizard's tower: third floor"),
        new("MAGT05","MA5","Sumpf & Magierturm","Swamp & wizard's tower","Magierturm: 4. Etage","Wizard's tower: fourth floor"),
        new("SHIP01","SC1","Windsbraut","Wind's Bride","Zweites Unterdeck","Second lower deck"),
        new("SHIP02","SC2","Windsbraut","Wind's Bride","Erstes Unterdeck","First lower deck"),
        new("SHIP03","SC3","Windsbraut","Wind's Bride","Oberdeck","Upper deck"),
        new("SEWER03","KA3","Kanalisation","Sewers","Dritte Kanalanlage","Third sewer complex"),
        new("FESTE01","FE1","Feste","Fortress","Die Stadtfeste","The city's fortress"),
        new("STAR01","DA1","Abendstern","Evening Star","Hafenbecken","The harbor basin"),
        new("STAR03","DA3","Abendstern","Evening Star","Geheimer Keller","The hidden cellar"),
        new("STAR02","DA2","Abendstern","Evening Star","Das versunkene Schiff","The shipwreck"),
        new("FINAL01","FI1","Finale","Finale","Der Bau der Königin","The queen's lair"),
        new("FINAL02","FI2","Finale","Finale","Die Gemächer der Königin","The queen's chambers"),
        new("FINAL03","FI3","Finale","Finale","Das Labyrinth der Königin","The queen's maze")
    ];

    internal static Chapter ChapterForArea(int area)=>Chapters.First(c=>c.Id==(area switch
    {
        1=>"SEWER01",2=>"SEWER02",3=>"SEWER03",4=>"ENVI01",5=>"ENVI02",6=>"FESTE01",
        7=>"STAR01",8=>"STAR02",9=>"STAR03",10=>"FINAL01",11=>"FINAL02",13=>"BORON01",
        14=>"BORON02",15=>"MINE01",16=>"MINE02",17=>"MINE03",18=>"MAGT01",19=>"MAGT02",
        20=>"MAGT03",21=>"MAGT04",22=>"MAGT05",23=>"SHIP01",24=>"SHIP02",25=>"SHIP03",
        27=>"FINAL03",_=>"RIVA01H"
    }));

    // The English CD has a same-named stub with no walkthrough chapters.
    // Prefer a complete book beside the active artwork, then the existing German Steam sibling.
    internal static string? FindCompleteArchive(string? artwork)
    {
        if (artwork==null || Path.GetDirectoryName(artwork) is not {} data) return null;
        var root=Directory.GetParent(data);
        var candidates=new List<string> { Path.Combine(data,"RIVAHINT.ALF") };
        if (root!=null)
        {
            candidates.Add(Path.Combine(root.FullName,"DSA3","DATA","RIVAHINT.ALF"));
            if (root.Name.Equals("DSA3",StringComparison.OrdinalIgnoreCase) && root.Parent is {} parent)
                candidates.Add(Path.Combine(parent.FullName,"DATA","RIVAHINT.ALF"));
        }
        var local=candidates.FirstOrDefault(HasCompleteGuide);
        if(local!=null)return local;
        // A separate English DOS install can use the owner's installed German
        // Steam book. Do not select the same-named English stub.
        try
        {
            string steam=UnderkeepSave.SteamRoot();
            var libraries=new List<string>{steam};
            string manifest=Path.Combine(steam,"steamapps","libraryfolders.vdf");
            if(File.Exists(manifest) && new FileInfo(manifest).Length<1_000_000)
                foreach(Match m in Regex.Matches(File.ReadAllText(manifest),@"""path""\s+""([^""]+)"""))
                    libraries.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
            foreach(string library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string guide=Path.Combine(library,"steamapps","common","Realms of Arkania 3 SoR Classic","DSA3","DATA","RIVAHINT.ALF");
                if(HasCompleteGuide(guide))return guide;
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) {}
        return null;
    }

    internal static bool HasCompleteGuide(string path)
        => File.Exists(path) && Read(path,"RIVA01H.HTT",100_000) is {Length:>0}
           && Read(path,"FINAL03.HTT",100_000) is {Length:>0};

    internal static Section[] ReadChapter(string archive,Chapter chapter)
        => Read(archive,chapter.Id+".HTT",100_000) is {} data ? Parse(data,chapter.Id!="RIVA01H") : [];

    internal static BitmapSource? ReadMap(string archive,Chapter chapter)
        => Read(archive,"S_"+chapter.Art+".PCX",1_000_000) is {} data ? DecodeMap(data) : null;

    private static byte[]? Read(string archive,string name,int limit)
    {
        try {return RivaCityArtwork.ReadEntry(archive,name,limit);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return null;}
    }

    private static readonly Regex Whitespace=new(@"\s+",RegexOptions.CultureInvariant);
    private static string Clean(string text)=>Whitespace.Replace(text," ").Trim().Replace(">", "\"");

    internal static Section[] Parse(byte[] data,bool numberMap)
    {
        // HTT is the game's tokenized help markup. Decode inert text only.
        string[] tokens=Encoding.Latin1.GetString(data).Split('\0');
        int first=Array.FindIndex(tokens,t=>t.StartsWith("\u0004\r",StringComparison.Ordinal) ||
            t.StartsWith("\u0006\r",StringComparison.Ordinal));
        if(first<0)return [];
        var result=new List<Section>();
        var paragraphs=new List<(int?,string)>();
        var line=new StringBuilder();
        string heading="";
        int mapNumber=0;
        int? currentNumber=null;
        void Flush()
        {
            string body=Clean(line.ToString());
            if(body.Length>0)paragraphs.Add((currentNumber,body));
            line.Clear();currentNumber=null;
        }
        void AddSection()
        {
            Flush();
            if(paragraphs.Count>0)result.Add(new(heading,paragraphs.ToArray()));
            paragraphs.Clear();
        }
        for(int i=first;i<tokens.Length;i++)
        {
            var t=tokens[i];
            if(t.Length==0)continue;
            // The same layout byte can occur inside an item. Only the bottom ruler ends a chapter.
            if(t.Equals("/\u0003ruler.pcx",StringComparison.OrdinalIgnoreCase))break;
            if(t[0]=='\u0005')continue;
            if(t.StartsWith("-\u0001",StringComparison.Ordinal))
            {
                AddSection();
                heading=Clean(t[2..]);
                if(i+1<tokens.Length && tokens[i+1].StartsWith('\u00ff'))i++;
                continue;
            }
            if(t=="-" && i+2<tokens.Length && tokens[i+2].StartsWith('\u00ff'))
            {
                line.Append(tokens[i+2].AsSpan(1));
                i+=2;
                continue;
            }
            if(t[0]=='\u0006')
            {
                Flush();
                if(numberMap)currentNumber=++mapNumber;
                line.Append(t.AsSpan(1));
                continue;
            }
            if(t.StartsWith('I'))
            {
                // In the native object/reward sublists the I/J tokens enclose one entry.
                if(i+1<tokens.Length && tokens[i+1].StartsWith('J'))
                {
                    if(t.Length>1)line.Append(" • ").Append(t.AsSpan(1));
                    i++;continue;
                }
            }
            if(t[0]=='\u0004'){Flush();line.Append(t.AsSpan(1));continue;}
            if(t[0]=='\u0007'){Flush();continue;}
            if(t.StartsWith('.') && (t.Length==1 || t[1]=='\r'))
            {
                line.Append(t.AsSpan(1));continue;
            }
            if(t is "F" or "J" || (t.Length>=2 && t[1]=='\u00ff') ||
                (t[0]=='L' && t.Length>1 && t[1]=='\r') || t[0]<32 && t[0] is not ('\r' or '\n'))
                continue;
            line.Append(t);
        }
        AddSection();
        return result.ToArray();
    }

    internal static BitmapSource? DecodeMap(byte[] d)
    {
        if(d.Length<900 || d[0]!=10 || d[2]!=1 || d[3]!=8 || d[65]!=1 || d[^769]!=12)return null;
        int U16(int n)=>BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(n,2));
        int width=U16(8)-U16(4)+1,height=U16(10)-U16(6)+1,stride=U16(66);
        if(width is <1 or >1200 || height is <1 or >1200 || stride<width || stride>1204)return null;
        byte[] pixels=new byte[stride*height];
        int pos=128,end=d.Length-769,outAt=0;
        while(pos<end && outAt<pixels.Length)
        {
            byte v=d[pos++];int n=1;
            if(v>=192)
            {
                n=v&63;
                if(n==0||pos>=end)return null;
                v=d[pos++];
            }
            if(n>pixels.Length-outAt)return null;
            pixels.AsSpan(outAt,n).Fill(v);outAt+=n;
        }
        if(outAt!=pixels.Length)return null;
        var colors=new Color[256];
        for(int i=0;i<256;i++)
        {
            int p=end+1+i*3;
            colors[i]=Color.FromRgb(d[p],d[p+1],d[p+2]);
        }
        var image=BitmapSource.Create(width,height,96,96,PixelFormats.Indexed8,new BitmapPalette(colors),pixels,stride);
        image.Freeze();return image;
    }
}

