#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace WhereAreWe.Wpf;

internal static class StarTrailNativeSpellNames
{
    internal static string[] Load(string? folder,bool english)
    {
        if(folder==null)return [];
        Span<byte> countBytes=stackalloc byte[2];
        foreach(string root in new[]{folder,Path.Combine(folder,"DSA2")})
        {
            string path=Path.Combine(root,"DATA","STAR.DAT");
            if(!File.Exists(path))continue;
            try
            {
                using var input=File.OpenRead(path);
                input.ReadExactly(countBytes);
                int count=BinaryPrimitives.ReadUInt16LittleEndian(countBytes);
                const int width=20;
                if(count is <23 or >8192 || 2L+count*width>input.Length)continue;
                // Entries contain a volume ID, a fourteen-byte filename and
                // an offset relative to the end of the directory.
                long baseOffset=2L+count*width;
                var directory=new byte[count*width];
                input.ReadExactly(directory);
                int match=-1;
                for(int i=0;i+1<count;i++)
                    if(directory.AsSpan(i*width+2,14).SequenceEqual("GLOBLTXT.LTX\0\0"u8))
                    {
                        if(match!=-1)return [];
                        match=i;
                    }
                if(match<0)continue;
                var row=directory.AsSpan(match*width);
                int start=BinaryPrimitives.ReadInt32LittleEndian(row[16..]);
                int end=BinaryPrimitives.ReadInt32LittleEndian(row[(width+16)..]);
                if(start<0 || end<=start || end-start>65536 || baseOffset+end>input.Length ||
                    !row[..2].SequenceEqual(row.Slice(width,2)))continue;
                var data=new byte[end-start];
                input.Position=baseOffset+start;
                input.ReadExactly(data);
                var names=Read(data,english);
                if(names.Length!=0)return names;
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){}
        }
        return [];
    }

    internal static string[] Read(byte[] data,bool english)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var parts=Encoding.GetEncoding(850).GetString(data).Split('\0');
        string first=english?"Domination":"Beherrschung";
        int start=-1;
        for(int i=1;i+86<parts.Length;i++)
            if(parts[i-1]=="Intuition" && parts[i]==first && parts[i+1]==(english?"Destruction":"Destructibo")
                && parts[i+2]==(english?"Guardian":"Gardianum"))
            {
                if(start>=0)return [];
                start=i;
            }
        if(start<0 || parts[start+27]!="Foramen" || parts[start+81]!=(english?"Fiat Lux":"Flim Flam") ||
            parts[start+83]!="Silentium" || parts[start+84]!=(english?"Calm Storm":"Sturmgebrüll") ||
            parts[start+85]!=(english?"Dispell":"Antimagie") || parts[start+86]!=first)return [];
        var names=parts.AsSpan(start,85).ToArray();
        if(names.Distinct(StringComparer.Ordinal).Count()!=85 ||
            names.Any(name=>name.Length is <2 or >32 || name.Any(char.IsControl)))return [];
        // Five common cards are featured before the original menu order.
        int[] featured=[81,27,32,34,42];
        return featured.Concat(Enumerable.Range(0,names.Length).Except(featured)).Select(i=>names[i]).ToArray();
    }
}
