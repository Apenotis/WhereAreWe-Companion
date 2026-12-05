#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// Reads the art from the local game. No original assets are distributed with the Mapper.
internal sealed class RivaCityArtwork
{
    internal const int Pixels = RivaDosLive.GridSize * 3;
    private readonly byte[] colors;
    private readonly BitmapPalette? palette;
    private readonly byte transparent;
    private readonly uint[]? argb;
    private readonly int width,height;
    private RivaCityArtwork(byte[] colors, Color[] originalPalette,int width,int height)
    {
        (this.colors,this.width,this.height)=(colors,width,height);
        var used=new bool[256];
        foreach(byte color in colors)used[color]=true;
        int available=Array.LastIndexOf(used,false);
        if(available>=0)
        {
            transparent=(byte)available;
            originalPalette[available]=Colors.Transparent;
            palette=new BitmapPalette(originalPalette);
        }
        else
        {
            // Some maps use every index, including 255. Keep their visible colors opaque.
            var packed=originalPalette.Select(c=>0xff000000u|((uint)c.R<<16)|((uint)c.G<<8)|c.B).ToArray();
            argb=Array.ConvertAll(colors,index=>packed[index]);
        }
    }

    internal static RivaCityArtwork? Find(string? emulator, bool englishEdition, out string? archive)
    {
        archive=null;
        if (string.IsNullOrEmpty(emulator)) return null;
        try
        {
            var dir = new FileInfo(emulator).Directory;
            string nested = Path.Combine("DSA3", "DATA");
            string[] subdirectories = englishEdition ? ["DATA", nested] : [nested, "DATA"];
            for (int i = 0; i < 3 && dir != null; i++, dir = dir.Parent)
                foreach (string sub in subdirectories)
                {
                    string path = Path.Combine(dir.FullName, sub, "RIVA.ALF");
                    if (File.Exists(path) && ReadEntry(path,"RI_MAP.AIF",2_500_000) is { Length: >= 810 } data
                        && Decode(data,Pixels,Pixels) is { } art)
                    {
                        archive=path;
                        return art;
                    }
                }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { }
        return null;
    }

    internal static byte[]? ReadEntry(string path, string name, int maximumLength)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Span<byte> header = stackalloc byte[16];
        file.ReadExactly(header);
        if (!header[..8].SequenceEqual(new byte[] { 65, 76, 70, 32, 0, 0, 1, 0 })) return null;
        long index = BinaryPrimitives.ReadUInt32LittleEndian(header[10..]);
        int count = BinaryPrimitives.ReadUInt16LittleEndian(header[8..]);
        if (index < 48 || count > 8192 || index + count * 28L > file.Length) return null;
        file.Position = index;
        Span<byte> entry = stackalloc byte[28];
        var key=System.Text.Encoding.ASCII.GetBytes(name+"\0");
        for (int i = 0; i < count; i++)
        {
            file.ReadExactly(entry);
            if (!entry.StartsWith(key)) continue;
            int length = BinaryPrimitives.ReadInt32LittleEndian(entry[14..]);
            long offset = 48L + BinaryPrimitives.ReadUInt32LittleEndian(entry[24..]);
            if (length <= 0 || length > maximumLength || offset + length > index) return null;
            byte[] data = new byte[length];
            file.Position = offset;
            file.ReadExactly(data);
            return data;
        }
        return null;
    }

    internal static RivaCityArtwork? LoadArea(string? archive,RivaDosLive.Area area)
    {
        if(archive==null)return null;
        try
        {
            return ReadEntry(archive,area.Asset,2_500_000) is {Length:>=810} data
                ? Decode(data,area.PixelWidth,area.PixelHeight) : null;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException)
        {return null;}
    }

    private static RivaCityArtwork? Decode(byte[] data,int width,int height)
    {
        var header = data.AsSpan();
        if (!header[..6].SequenceEqual(new byte[] { 65, 73, 70, 1, 3, 0 }) ||
            BinaryPrimitives.ReadUInt16LittleEndian(header[6..]) != width ||
            BinaryPrimitives.ReadUInt16LittleEndian(header[8..]) != height ||
            BinaryPrimitives.ReadUInt16LittleEndian(header[10..]) != 256) return null;
        int end = data.Length - 768;
        if ((data[end - 4] << 16 | data[end - 3] << 8 | data[end - 2]) != width * height ||
            data[end - 1] > 31) return null;
        for (int i = 34; i < 38; i++)
            if (data[i] is < 7 or > 15) return null;

        var output = new byte[width * height];
        int bitIndex = 0, bits = 0, cursor = end - 5;
        int Take(int n)
        {
            int value = 0;
            while (n-- > 0)
            {
                if (bitIndex == 0)
                {
                    if (cursor < 38) throw new InvalidDataException("Short Riva map bitstream.");
                    bits = data[cursor--];
                    bitIndex = 8;
                }
                value = (value << 1) | (bits & 1);
                bits >>= 1;
                bitIndex--;
            }
            return value;
        }

        Take(data[end - 1]);
        int remaining = output.Length;
        while (remaining > 0)
        {
            if (Take(1) == 0)
            {
                int count = 1, add;
                do { add = Take(2); count += add; } while (add == 3 && count <= remaining);
                if (count > remaining) return null;
                while (count-- > 0) output[--remaining] = (byte)Take(8);
                if (remaining == 0) break;
            }
            int kind = Take(2);
            int length = kind + 2;
            int distance = Take(kind == 3 && Take(1) == 0 ? 7 : data[34 + kind]) + 1;
            if (kind == 3)
            {
                int add;
                do { add = Take(3); length += add; } while (add == 7 && length <= remaining);
            }
            if (length > remaining || distance > output.Length - remaining) return null;
            while (length-- > 0)
            {
                --remaining;
                output[remaining] = output[remaining + distance];
            }
        }

        var colors = new Color[256];
        static byte Expand(int v) => (byte)((v & 63) * 255 / 63);
        for (int i = 0; i < 256; i++)
            colors[i] = Color.FromRgb(Expand(data[end + i * 3]),
                Expand(data[end + i * 3 + 1]), Expand(data[end + i * 3 + 2]));
        return new(output, colors,width,height);
    }

    internal BitmapSource MaskedImage(byte[] fog)
    {
        BitmapSource image;
        if(argb is {} fullColor)
        {
            var visible=new uint[width*height];
            ApplyFog(fog,fullColor,visible);
            image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,visible,width*4);
        }
        else
        {
            var visible=new byte[width*height];
            if(transparent!=0)Array.Fill(visible,transparent);
            ApplyFog(fog,colors,visible);
            image=BitmapSource.Create(width,height,96,96,PixelFormats.Indexed8,palette,visible,width);
        }
        image.Freeze();
        return image;
    }

    private void ApplyFog<T>(byte[] fog,T[] source,T[] visible)
    {
        for (int i = 0; i < fog.Length; i++)
        {
            byte mask = fog[i];
            if (mask == 0) continue;
            int x=i%RivaDosLive.Stride*12,y=i/RivaDosLive.Stride*3;
            if(x>=width||y>=height)continue;
            int start=y*width+x;
            for (int cell = 0; cell < 4; cell++)
                if ((mask & (3 << (2 * cell))) != 0)
                    for (int row = 0; row < 3 && y+row<height; row++)
                    {
                        int count=Math.Min(3,width-x-cell*3);
                        if(count<=0)break;
                        int from=start+cell*3+row*width;
                        source.AsSpan(from,count).CopyTo(visible.AsSpan(from,count));
                    }
        }
    }
}

