
#nullable enable
using System.Buffers.Binary;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.RivaDosLive;

internal static class RivaSewerChecks
{
    internal static void Run(string archive)
    {
        static void Check(bool f,string why){if(!f)throw new InvalidOperationException(why);}
        var gameRoot=System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(archive))!;
        var exe=System.IO.File.ReadAllBytes(System.IO.Path.Combine(gameRoot,"RIVA.EXE"));
        // Find the documented pair of starting origins in either original executable.
        var firstOrigin=MapArea(0)!;
        var nextOrigin=MapArea(1)!;
        Span<byte> start=stackalloc byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(start,firstOrigin.OriginX);
        BinaryPrimitives.WriteInt32LittleEndian(start[4..],firstOrigin.OriginY);
        BinaryPrimitives.WriteInt32LittleEndian(start[8..],nextOrigin.OriginX);
        BinaryPrimitives.WriteInt32LittleEndian(start[12..],nextOrigin.OriginY);
        int startIndex=exe.AsSpan().IndexOf(start);
        Check(startIndex>=0 && startIndex<=exe.Length-28*8,"Missing native origin table");
        Check(exe.AsSpan(startIndex+1).IndexOf(start)<0,"Ambiguous native origin table");
        ReadOnlySpan<byte> table=exe.AsSpan(startIndex,28*8);
        foreach(var id in Enumerable.Range(0,28).Where(id=>id!=12))
        {
            var a=MapArea(id)??throw new InvalidOperationException($"Missing area {id}");
            var originX=BinaryPrimitives.ReadInt32LittleEndian(table[(id*8)..]);
            var originY=BinaryPrimitives.ReadInt32LittleEndian(table[(id*8+4)..]);
            Check(MatchesAreaHeader(a,0x310009+8u*(uint)id,a.PixelWidth,a.PixelHeight,a.Width,a.Height,originX,originY),"Original origin/header mismatch");
            Check(!MatchesAreaHeader(a,0x310009+8u*(uint)id+8,a.PixelWidth,a.PixelHeight,a.Width,a.Height,originX,originY),"Wrong asset accepted");
            AreaChecks(archive,a);
        }
        var gates=RivaSecondSewerGates.Load(archive);
        Check(gates.Gates.Length==5,"KA2 gate count");
        foreach(var gate in gates.Gates)
        {
            byte[] fog=new byte[PackedLength], mask=new byte[PackedLength];
            var first=gate.Cells[0];
            var snap=new Snapshot(first.X,first.Y,0,fog,mask,2);
            foreach(var c in gate.Cells)mask[c.Y*Stride+c.X/4]|=(byte)(3<<((c.X&3)*2));
            Check(gates.Visible(snap,true).Length==0,"A hidden gate leaked");
            fog[first.Y*Stride+first.X/4]=(byte)(1<<((first.X&3)*2));
            var closed=gates.Visible(snap,false);
            Check(gate.Id==8001
                ? closed is [{ Id:8001, Kind:"rubble", Name:"Eingestürzter Gang" }]
                : closed.Length==0,"Closed passage label is wrong or spoilers leaked");
            Array.Clear(mask);
            foreach(var c in gate.Cells)mask[c.Y*Stride+c.X/4]|=(byte)(1<<((c.X&3)*2));
            var cleared=gates.Visible(snap,false);
            Check(cleared is [{ Kind:"passage-open" }] && cleared[0].Id==gate.Id &&
                cleared[0].Name==(gate.Id==8001?"Freigeräumter Gang":gate.Id is 8004 or 8005?"Offener Geheimgang":"Offener Durchgang"),"Open passage label is wrong");
            Check(gates.Visible(snap with {AreaId=1},true).Length==0,"Wrong area gate");
            mask[first.Y*Stride+first.X/4]&=(byte)~(3<<((first.X&3)*2));
            Check(gates.Visible(snap,true).Length==0,"Unknown gate state drawn");
        }
        Console.WriteLine("PASS 5 KA2 original passage masks; rubble, secret passage, fog, mixed and wrong area.");
        var ka3Fog = new byte[PackedLength];
        var ka3Terrain = new byte[PackedLength];
        var cage = new Snapshot(94.5,47.5,0,ka3Fog,ka3Terrain,3);
        const int row = 48*Stride+94/4;
        const int cells = 0xf0;
        ka3Terrain[row] = cells;
        Check(gates.Visible(cage,false).Length==0,"Unexplored fall gate leaked");
        ka3Fog[row] = 0x10;
        Check(gates.Visible(cage,false) is [{Id:8011, Kind:"gate-shut", Name:"Fallgitter geschlossen"}],"Closed fall gate not shown");
        ka3Terrain[row] = 0x50;
        var opened = gates.Visible(cage,true);
        Check(opened is [{Id:8011, Kind:"gate-open", Name:"Open portcullis"}] && opened[0].Center==new Point(95,48.5),"Open fall gate not shown in correct place");
        ka3Terrain[row] = 0xd0;
        Check(gates.Visible(cage,false).Length==0,"Inconsistent fall gate state drawn");
        ka3Terrain[row] = cells;
        Check(gates.Visible(cage,false) is [{Kind:"gate-shut"}],"Closed fall gate state did not return");
        Check(gates.Visible(cage with {AreaId=1},false).Length==0,"Fall gate leaked into wrong map");
        Console.WriteLine("PASS KA3 gate 8011 open/closed, native fog, mixed state, and localization.");
        Check(MapArea(12)==null && MapArea(28)==null,"Unverified area must not be enabled");
        Console.WriteLine("PASS 27 native area assets, terrain dimensions, masked rendering, and separate level keys.");
    }

    internal static void LiveSamples(string archive,string closedPath,string openedPath)
    {
        var gates=RivaSecondSewerGates.Load(archive);
        var fog=new byte[PackedLength];
        fog[48*Stride+94/4]=0x50; // Isolate visibility: the real lever is around the corner.
        var closed=System.IO.File.ReadAllBytes(closedPath);
        var opened=System.IO.File.ReadAllBytes(openedPath);
        if(closed.Length!=PackedLength || opened.Length!=PackedLength ||
           gates.Visible(new Snapshot(89,31,0,fog,closed,3),false) is not [{Kind:"gate-shut",Id:8011}] ||
           gates.Visible(new Snapshot(89,31,0,fog,opened,3),false) is not [{Kind:"gate-open",Id:8011}])
            throw new InvalidOperationException("The actual DOSBox gate states do not match the two symbols.");
        Console.WriteLine("PASS captured DOSBox terrain before/after lever (explicit visibility fixture).");
    }

    private static void AreaChecks(string archive,Area area)
    {
        void Check(bool f,string why){if(!f)throw new InvalidOperationException($"{area.Id} / {area.Asset}: {why}");}
        var name=area.Asset.Replace("_MAP.AIF","_MASK.MST",StringComparison.Ordinal);
        var native=RivaCityArtwork.ReadEntry(archive,name,50_000)!;
        var art=RivaCityArtwork.LoadArea(archive,area)!;
        Check(art!=null,"First sewer art did not decode");
        Check(native.AsSpan(0,8).SequenceEqual("MST \0\0\u0001\0"u8) &&
            BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(8))==area.Width &&
            BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(10))==area.Height &&
            native.Length==16+area.Height*area.PackedStride,"Wrong original sewer terrain dimensions");
        byte[] terrain=new byte[PackedLength], fog=new byte[PackedLength];
        for(int y=0;y<area.Height;y++)
            native.AsSpan(16+y*area.PackedStride,area.PackedStride).CopyTo(terrain.AsSpan(y*Stride));
        int x=-1, yy=-1;
        for(int y=1;y<area.Height-1 && x<0;y++)
            for(int col=1;col<area.Width-1;col++)
                if((Cell(terrain,col,y) is 1 or 2) && (Cell(terrain,col+1,y) is 1 or 2)){x=col;yy=y;break;}
        Check(x>=0,"No native floor tile found");
        fog[yy*Stride+x/4]=(byte)(1<<((x&3)*2));
        var original=art!.MaskedImage(fog);
        var bmp=new FormatConvertedBitmap(original,PixelFormats.Bgra32,null,0);
        byte[] bytes=new byte[24];
        bmp.CopyPixels(new Int32Rect(x*3,yy*3,6,1),bytes,24,0);
        Check(bmp.PixelWidth==area.PixelWidth && bmp.PixelHeight==area.PixelHeight && bytes[3]==255&&bytes[11]==255&&bytes[15]==0&&bytes[23]==0,
            "Sewer art overlay leaked the next tile");
        var snap=new Snapshot(x+.5,yy+.5,32768,fog,terrain,area.Id);
        var map=new LevelMap{Level=area.Level,CustomWidth=GridSize,CustomHeight=GridSize}.WithPersonalNotes(Profile,Title);
        MainWindow.BuildRivaMap(map,snap);
        Check(map.Tiles.SetEquals([snap.Block]) && map.Level==area.Level,"Level or observed tile lost when rendering");
        Console.WriteLine($"PASS {area.Id} {area.Asset}: {area.PixelWidth}×{area.PixelHeight}");
    }
}


