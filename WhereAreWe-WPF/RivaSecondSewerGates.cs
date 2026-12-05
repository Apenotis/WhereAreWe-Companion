#nullable enable
using System.IO;
using System.Windows;
using System.Buffers.Binary;

namespace WhereAreWe.Wpf;

internal sealed class RivaSecondSewerGates
{
    internal sealed record Gate(int Id,(int X,int Y)[] Cells);
    private static readonly Gate FeylamiaPortcullis=new(8011,[(94,48),(95,48)]);
    internal Gate[] Gates { get; }
    private RivaSecondSewerGates(Gate[] gates)=>Gates=gates;
    internal static RivaSecondSewerGates Load(string? archive)
    {
        if(archive==null)return new([]);
        try
        {
            var p=RivaCityArtwork.ReadEntry(archive,"KA2_PPOS.LST",2048);
            var m=RivaCityArtwork.ReadEntry(archive,"KA2_MASK.APA",4096);
            return new(p==null||m==null?[]:Decode(p,m));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return new([]);}
    }
    private static Gate[] Decode(byte[] p,byte[] m)
    {
        static int U(byte[] b,int at)=>BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));
        if(p.Length!=59||U(p,8)!=7||m.Length!=182||U(m,8)!=6||U(m,10)!=6||U(m,12)!=14||
            !p.AsSpan(0,8).SequenceEqual("APAP\u0001\0\u0001\0"u8)||!m.AsSpan(0,8).SequenceEqual("APA \0\0\u0001\0"u8))return [];
        // Moving SEWER02 obstacles matched to original mask positions.
        // Patches 6 and 7 form one passage and are deliberately excluded.
        (int X,int Y)[] expected=[(51,1),(42,22),(52,62),(39,74),(39,80)];
        var gates=new List<Gate>();
        for(int i=0;i<expected.Length;i++)
        {
            int at=10+7*i;
            var (gx,gy)=expected[i];
            if(p[at+2]!=2||U(p,at)!=2*i||U(p,at+3)!=3*gx||U(p,at+5)!=3*gy)return [];
            var cells=new List<(int,int)>();
            for(int y=0;y<6;y++)for(int x=0;x<6;x++)
            {
                int pos=14+24*i+2*y+x/4, shift=2*(x%4);
                if(((m[pos]>>shift)&3)==3 && ((m[pos+12]>>shift)&3)==1)cells.Add((gx+x,gy+y));
            }
            if(cells.Count==0)return [];
            gates.Add(new(8001+i,cells.ToArray()));
        }
        return gates.ToArray();
    }
    internal RivaCityLandmarks.Place[] Visible(RivaDosLive.Snapshot frame,bool english)
    {
        Gate[] candidates=frame.AreaId switch
        {
            2 => Gates,
            // In the German Steam original, both these cells changed 3 -> 1
            // when a hero held the lever at 0103, and 1 -> 3 on reloading.
            3 => [FeylamiaPortcullis],
            _ => []
        };
        var places=new List<RivaCityLandmarks.Place>();
        foreach(var gate in candidates)
        {
            if(!gate.Cells.Any(c=>RivaDosLive.Cell(frame.Fog,c.X,c.Y)!=0))continue;
            bool open=gate.Cells.All(c=>RivaDosLive.Cell(frame.Terrain,c.X,c.Y)==1);
            bool closed=gate.Cells.All(c=>RivaDosLive.Cell(frame.Terrain,c.X,c.Y)==3);
            if(!open&&!closed)continue;
            var point=new Point(gate.Cells.Average(c=>c.X)+.5,gate.Cells.Average(c=>c.Y)+.5);
            // A closed secret wall is not yet a discovered object. Do not
            // expose either secret wall or an unclassified obstruction.
            if(closed && gate.Id is not (8001 or 8011))continue;
            (string title,string kind)=gate.Id switch
            {
                8001 when closed => (english?"Collapsed passage":"Eingestürzter Gang","rubble"),
                8001 => (english?"Cleared passage":"Freigeräumter Gang","passage-open"),
                8004 or 8005 => (english?"Open secret passage":"Offener Geheimgang","passage-open"),
                8011 when closed => (english?"Closed portcullis":"Fallgitter geschlossen","gate-shut"),
                8011 => (english?"Open portcullis":"Fallgitter offen","gate-open"),
                _ => (english?"Open passage":"Offener Durchgang","passage-open")
            };
            places.Add(new(gate.Id,title,kind,point,new Rect(point,new Size(0,0))));
        }
        return places.ToArray();
    }
}

