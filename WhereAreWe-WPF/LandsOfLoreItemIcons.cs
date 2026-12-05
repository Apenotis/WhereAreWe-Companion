
#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// PC VGA thumbnail decoder. Reads game-owned resources; no sprites are shipped with the Mapper.
internal static class LandsOfLoreItemIcons
{
    private static ushort U16(ReadOnlySpan<byte> b,int i)=>BinaryPrimitives.ReadUInt16LittleEndian(b[i..]);
    private static uint U32(ReadOnlySpan<byte> b,int i)=>BinaryPrimitives.ReadUInt32LittleEndian(b[i..]);
    private static InvalidDataException Bad()=>new("Invalid Lands of Lore inventory graphics.");

    private static byte[] ReadPak(string dir,string name)
    {
        var path=Path.Combine(dir,name);
        if(new FileInfo(path).Length is <64 or >16_000_000)throw Bad();
        return File.ReadAllBytes(path);
    }

    internal static IReadOnlyDictionary<int,BitmapSource> Load(string root)
    {
        var icons=new Dictionary<int,BitmapSource>();
        var dir=File.Exists(Path.Combine(root,"STARTUP.PAK"))?root:Path.Combine(root,"DATA");
        try
        {
            var archive=ReadPak(dir,"STARTUP.PAK");
            var general=ReadPak(dir,"GENERAL.PAK");
            var shapeAsset=LandsOfLoreSave.PakEntry(archive,"ITEMICN.SHP");
            var paletteAsset=LandsOfLoreSave.PakEntry(general,"PLAYFLD.CPS");
            if(paletteAsset.Length<778||U16(paletteAsset,8)!=768)throw Bad();
            var palette=paletteAsset.Slice(10,768);
            if(shapeAsset.Length<10||U16(shapeAsset,8)!=0||U32(shapeAsset,4) is <4 or >65536)throw Bad();
            int size=(int)U32(shapeAsset,4);
            var shapeBank=shapeAsset[2] switch
            {
                0 when shapeAsset.Length-10>=size=>shapeAsset.Slice(10,size).ToArray(),
                4=>LandsOfLoreSave.Expand(shapeAsset[10..],size),
                _=>throw Bad()
            };
            int count=U16(shapeBank,0);
            if(count is <1 or >512||2+count*4>shapeBank.Length)throw Bad();
            for(int index=0;index<count;index++)
            {
                uint offset=U32(shapeBank,2+index*4);
                if(offset<count*4 || offset>shapeBank.Length-12)continue;
                try
                {
                    if(Decode(shapeBank.AsSpan((int)offset+2),palette) is {} icon)icons.Add(index,icon);
                }
                catch(InvalidDataException) {/* Keep correctly decoded icons and the text. */}
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {/* Non-VGA editions or incomplete data still have a text guide. */}
        return icons;
    }

    private static BitmapSource? Decode(ReadOnlySpan<byte> shape,ReadOnlySpan<byte> palette)
    {
        int flags=U16(shape,0),h=shape[2],w=U16(shape,3),length=U16(shape,6),unpacked=U16(shape,8);
        if((flags&~7)!=0||w is <1 or >64||h is <1 or >64||
           length<10||length>shape.Length||unpacked<1||unpacked>2*w*h)throw Bad();
        int payload=10;
        int colors=(flags&4)==0?16:payload<length?shape[payload++]:0;
        ReadOnlySpan<byte> indices=default;
        if((flags&1)!=0)
        {
            if(colors==0||length-payload<colors)throw Bad();
            indices=shape.Slice(payload,colors);
            payload+=colors;
        }
        var encoded=shape[payload..length];
        var pixels=(flags&2)!=0 ? encoded.ToArray() : LandsOfLoreSave.Expand(encoded,unpacked);
        if(pixels.Length!=unpacked)throw Bad();
        byte[] bgra=new byte[w*h*4];
        int src=0,dst=0;
        bool visible=false;
        while(src<pixels.Length&&dst<w*h)
        {
            int value=pixels[src++];
            if(value==0)
            {
                if(src>=pixels.Length||pixels[src]==0)throw Bad();
                dst+=pixels[src++];
                if(dst>w*h)throw Bad();
                continue;
            }
            if(!indices.IsEmpty)
            {
                if(value>=indices.Length)throw Bad();
                value=indices[value];
            }
            int index=value*3, px=dst++*4;
            bgra[px]=Eight(palette[index+2]);
            bgra[px+1]=Eight(palette[index+1]);
            bgra[px+2]=Eight(palette[index]);
            bgra[px+3]=255;
            visible=true;
        }
        if(dst!=w*h||src!=pixels.Length)throw Bad();
        if(!visible)return null;
        var bitmap=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,bgra,w*4);
        bitmap.Freeze();
        return bitmap;
    }

    private static byte Eight(byte v)=>(byte)(((v&63)*255+31)/63);
}

