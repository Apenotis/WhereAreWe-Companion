
#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Windows;

namespace WhereAreWe.Wpf;

internal sealed class RivaCryptSymbols
{
    internal sealed record Door(int Id,int X,int Y,(int X,int Y,int Closed,int Open)[] Cells);
    internal Door[] Doors {get;}
    internal Point? Exit {get;}
    private RivaCryptSymbols(Door[] doors,Point? exit)=>(Doors,Exit)=(doors,exit);

    internal static RivaCryptSymbols Load(string? archive)
    {
        if(archive==null)return new([],null);
        try
        {
            var positions=RivaCityArtwork.ReadEntry(archive,"BO2_PPOS.LST",2048);
            var masks=RivaCityArtwork.ReadEntry(archive,"BO2_MASK.APA",4096);
            var model=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(archive))!,"CTEMP","BORON02.3DM");
            return new(positions!=null && masks!=null ? ReadDoors(positions,masks) : [],
                File.Exists(model) && new FileInfo(model).Length is >=64 and <=1_000_000
                    ? ReadExit(File.ReadAllBytes(model)) : null);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return new([],null);}
    }

    private static int Word(byte[] b,int at)=>BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));
    private static int Dword(byte[] b,int at)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
    internal static Door[] ReadDoors(byte[] positions,byte[] masks)
    {
        if(positions.Length!=80 || !positions.AsSpan(0,8).SequenceEqual("APAP\u0001\0\u0001\0"u8) || Word(positions,8)!=10 ||
            masks.Length<14 || !masks.AsSpan(0,8).SequenceEqual("APA \0\0\u0001\0"u8) ||
            Word(masks,8)!=6 || Word(masks,10)!=6 || masks.Length!=14+Word(masks,12)*12)return [];
        var doors=new List<Door>();
        // Only IDs 8001–8007 are ordinary Door objects in the crypt scripts.
        for(int id=1;id<=7;id++)
        {
            int at=10+7*(id-1), index=Word(positions,at), px=Word(positions,at+3), py=Word(positions,at+5);
            if(positions[at+2]!=2 || index+1>=Word(masks,12) || px%3!=0 || py%3!=0 || px/3+6>99 || py/3+6>99)
                continue;
            var cells=new List<(int,int,int,int)>();
            for(int y=0;y<6;y++)
                for(int x=0;x<6;x++)
                {
                    int offset=14+12*index+2*y+x/4, shift=2*(x%4);
                    int closed=(masks[offset]>>shift)&3,open=(masks[offset+12]>>shift)&3;
                    if(closed==3&&open==1)cells.Add((px/3+x,py/3+y,closed,open));
                }
            if(cells.Count>0)doors.Add(new(id,px/3,py/3,cells.ToArray()));
        }
        return doors.ToArray();
    }
    private static Point? ReadExit(byte[] model)
    {
        int count=Dword(model,8), strings=Dword(model,32), start=Dword(model,36), end=Dword(model,40);
        if(Dword(model,0)!=0x24680a || Dword(model,4)!=model.Length || strings<64 || start<=strings ||
            count is <1 or >4000 || start+124L*count!=end || end>model.Length)return null;
        Point? answer=null;
        for(int i=start;i<end;i+=124)
        {
            int p=Dword(model,i);
            if(p<=0 || p>start-strings)continue;
            int n=strings+p-1;
            // 0101 is the confirmed return-to-cemetery trigger. 0702 is an unrelated event.
            if(!model.AsSpan(n,start-n).StartsWith("01O0101_01\0"u8))continue;
            if(answer!=null)return null;
            var area=RivaDosLive.MapArea(14)!;
            var projection=new Point(RivaDosLive.Project(Dword(model,i+16),area.OriginX),
                RivaDosLive.Project(Dword(model,i+24),area.OriginY));
            if(projection.X>=0 && projection.X<area.Width && projection.Y>=0 && projection.Y<area.Height)
                answer=projection;
        }
        return answer;
    }

    internal RivaCityLandmarks.Place[] Visible(RivaDosLive.Snapshot frame,bool english)
    {
        if(frame.AreaId!=14)return [];
        var symbols=new List<RivaCityLandmarks.Place>();
        foreach(var door in Doors)
        {
            // Require the game itself to have revealed the doorway, not just the mapper's bonus radius.
            if(!door.Cells.Any(c=>RivaDosLive.Cell(frame.Fog,c.X,c.Y)!=0))continue;
            bool closed=door.Cells.All(c=>RivaDosLive.Cell(frame.Terrain,c.X,c.Y)==c.Closed);
            bool open=door.Cells.All(c=>RivaDosLive.Cell(frame.Terrain,c.X,c.Y)==c.Open);
            if(!open&&!closed)continue;
            var point=new Point(door.Cells.Average(c=>c.X)+.5,door.Cells.Average(c=>c.Y)+.5);
            symbols.Add(new(door.Id,open?(english?"Open door":"Offene Tür"):(english?"Closed door":"Geschlossene Tür"),
                open?"door-open":"door-shut",point,new Rect(point,new Size(0,0))));
        }
        if(Exit is { } exit && RivaDosLive.Cell(frame.Fog,(int)exit.X,(int)exit.Y)!=0)
            symbols.Add(new(101,english?"Exit to Boron's Field":"Aufgang zum Boronsacker","stairs",exit,new Rect(exit,new Size(0,0))));
        return symbols.ToArray();
    }
}

