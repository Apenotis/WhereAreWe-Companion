#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace WhereAreWe.Wpf;

internal static class RivaCityLandmarks
{
    internal sealed record Place(int Id, string Name, string Kind, Point Center, Rect Entrance);
    private static readonly Regex EntranceName = new(@"^[0-9]{2}N([0-9]{4})_[A-Z0-9]+$", RegexOptions.CultureInvariant);

    internal static Place[] Load(string? archive)
    {
        if (archive == null) return [];
        try
        {
            string model = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(archive))!, "CTEMP", "RIVA01.3DM");
            if (!File.Exists(model) || new FileInfo(model).Length is < 64 or > 1_000_000) return [];
            if (RivaCityArtwork.ReadEntry(archive, "LOC_TITL.DAT", 16_384) is not { } titles ||
                RivaCityArtwork.ReadEntry(archive, "LOCATIO2.LXT", 150_000) is not { } lxt) return [];
            return Decode(File.ReadAllBytes(model), titles, lxt);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }

    private static string? Kind(int id) => id switch
    {
        1 or 3 or 5 or 35 or 39 or 40 => "civic",
        98 or 99 => "gate",
        18 or 37 => "healer",
        6 or >= 22 and <= 26 => "temple",
        >= 10 and <= 12 => "tavern",
        >= 13 and <= 16 => "inn",
        19 or 20 => "smith",
        9 or 17 or 21 or >= 27 and <= 31 => "shop",
        _ => null
    };

    internal static Place[] Decode(byte[] model, byte[] titles, byte[] lxt)
    {
        if (model.Length < 64 || I32(model,0) != 0x24680a || I32(model,4) != model.Length ||
            titles.Length < 18 || !titles.AsSpan(0,5).SequenceEqual("TITLE"u8) ||
            !titles.AsSpan(12,4).SequenceEqual("LST\0"u8) || U16(titles,16) != titles.Length - 18 ||
            (titles.Length-18)%6 != 0 || lxt.Length < 26 || !lxt.AsSpan(0,8).SequenceEqual("LXT \u0002\0\u0001\0"u8))
            return [];

        int strings=I32(model,32), objects=I32(model,36), after=I32(model,40), count=I32(model,8);
        if (strings < 64 || objects <= strings || after > model.Length || count is < 1 or > 4000 ||
            objects+count*124L != after) return [];
        var windows = new List<(int Offset,int Length)> {(0,0)};
        for (int i=26; windows.Count<=U16(lxt,8) && i<lxt.Length;)
        {
            int end=Array.IndexOf(lxt,(byte)0,i);
            if(end<0)break;
            windows.Add((i,end-i));
            i=end+1;
        }
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding=Encoding.GetEncoding(850);
        var names=new Dictionary<int,string>();
        for(int i=18;i<titles.Length;i+=6)
        {
            int id=U16(titles,i), key=I32(titles,i+2), index=key&0xffff;
            if(Kind(id)==null || key>>16!=0x2201 || index<=0 || index>=windows.Count)continue;
            var (offset,length)=windows[index];
            if(length is < 2 or > 96)continue;
            names.TryAdd(id,encoding.GetString(lxt,offset,length).Replace('<','\u201e').Replace('>','\u201c'));
        }

        var places = new List<Place>();
        for(int i=objects;i<after;i+=124)
        {
            int pointer=I32(model,i);
            if(pointer<=0||pointer>objects-strings)continue;
            int start=strings+pointer-1, end=Array.IndexOf(model,(byte)0,start,Math.Min(40,objects-start));
            if(end<0)continue;
            var match=EntranceName.Match(Encoding.ASCII.GetString(model,start,end-start));
            if(!match.Success || !int.TryParse(match.Groups[1].Value,out int trigger) || trigger%10!=0
                || !names.TryGetValue(trigger/10,out var title))continue;
            Point center=Project(I32(model,i+16),I32(model,i+24));
            var area=new Rect(Project(I32(model,i+32),I32(model,i+40)),Project(I32(model,i+44),I32(model,i+52)));
            if (!InMap(area.TopLeft) || !InMap(area.BottomRight) || !area.Contains(center) ||
                area.Width>14 || area.Height>14)continue;
            places.Add(new(trigger/10,title,Kind(trigger/10)!,center,area));
        }
        // Ambiguous pairs are not named unless their triggers agree on a single entrance.
        return places.GroupBy(p=>p.Id).Where(g=>g.Count()==1).Select(g=>g.First()).OrderBy(p=>p.Id).ToArray();
    }

    internal static bool IsExplored(Place place, byte[] fog)
    {
        int left=(int)place.Entrance.Left, right=(int)place.Entrance.Right;
        int top=(int)place.Entrance.Top, bottom=(int)place.Entrance.Bottom;
        for(int y=top;y<=bottom;y++)
            for(int x=left;x<=right;x++)
                if(RivaDosLive.Cell(fog,x,y)!=0)return true;
        return false;
    }

    private static bool InMap(Point p)=>p.X>=0&&p.X<RivaDosLive.GridSize&&p.Y>=0&&p.Y<RivaDosLive.GridSize;
    private static Point Project(int x,int z)=>new(RivaDosLive.Project(x,-1700),RivaDosLive.Project(z,-2195));
    private static int I32(byte[] data,int at)=>BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at));
    private static ushort U16(byte[] data,int at)=>BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at));
}

