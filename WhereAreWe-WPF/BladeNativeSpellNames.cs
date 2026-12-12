#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace WhereAreWe.Wpf;

internal static class BladeNativeSpellNames
{
    internal static string[] Load(string? folder,bool english)
    {
        if(folder==null)return [];
        string archive=english?"BLADE.DAT":"SCHICK.DAT";
        Span<byte> header=stackalloc byte[64];
        foreach(string root in new[]{folder,Path.Combine(folder,"DSA1")})
        {
            string path=Path.Combine(root,archive);
            if(!File.Exists(path))continue;
            try
            {
                using var input=File.OpenRead(path);
                if(input.Length<header.Length)continue;
                input.ReadExactly(header);
                int start=BinaryPrimitives.ReadInt32LittleEndian(header[56..]);
                int end=BinaryPrimitives.ReadInt32LittleEndian(header[60..]);
                // Stock Classic DAT index 14 contains the game text table.
                if(BinaryPrimitives.ReadInt32LittleEndian(header)!=1232 || start<1232 ||
                   end<=start || end>input.Length || end-start>65536)continue;
                byte[] entry=new byte[end-start];
                input.Position=start;
                input.ReadExactly(entry);
                var names=Read(entry,english);
                if(names.Length!=0)return names;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) {}
        }
        return [];
    }

    internal static string[] Read(ReadOnlySpan<byte> entry,bool english)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var parts=Encoding.GetEncoding(850).GetString(entry).Split('\0');
        int start=-1;
        string first=english?"DOMINATION":"BEHERRSCHUNG";
        string second=english?"DESTRUCTION":"DESTRUCTIBO";
        for(int i=1;i+86<parts.Length;i++)
            if(parts[i-1]=="INTUITION" && parts[i]==first && parts[i+1]==second && parts[i+2]=="GARDIANUM")
            {
                if(start>=0)return [];
                start=i;
            }
        if(start<0 || parts[start+27]!="FORAMEN" || parts[start+83]!="SILENTIUM" ||
           parts[start+84]!=(english?"CALM THE STORM":"STURMGEBRÜLL") ||
           parts[start+85]!=(english?"DISPELL":"ANTIMAGIE") || parts[start+86]!=first)return [];
        var native=parts.AsSpan(start,85).ToArray();
        if(native.Distinct(StringComparer.Ordinal).Count()!=85 ||
           native.Any(name=>name.Length is <2 or >32 || name.Any(char.IsControl)))return [];

        // The help highlights common spells first, then follows the native order.
        int[] featured=[81,27,32,34,42];
        return featured.Concat(Enumerable.Range(0,native.Length).Except(featured))
            .Select(i=>native[i]).ToArray();
    }
}
