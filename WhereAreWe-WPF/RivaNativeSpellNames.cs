#nullable enable
using System.IO;
using System.Text;

namespace WhereAreWe.Wpf;

internal static class RivaNativeSpellNames
{
    internal static string[] Load(string? archive,bool english)
    {
        if(archive==null)return [];
        try
        {
            return RivaCityArtwork.ReadEntry(archive,"GLOBAL.LXT",64_000) is {} data ? Read(data,english) : [];
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){return [];}
    }

    internal static string[] Read(byte[] data,bool english)
    {
        if(!data.AsSpan().StartsWith("LXT \u0002\0\u0001\0"u8))return [];
        // LXT UI strings use the DOS OEM alphabet. The spell block is preceded
        // and followed by a blank entry, with invariant names at known slots.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var parts=Encoding.GetEncoding(850).GetString(data).Split('\0');
        string first=english?"Domination":"Beherrschung";
        int start=-1;
        for(int i=1;i+85<parts.Length;i++)
            if(parts[i-1].Length==0 && parts[i]==first && parts[i+1]=="Destructibo" && parts[i+2]=="Gardianum")
            {
                if(start>=0)return [];
                start=i;
            }
        if(start<0 || parts[start+27]!="Foramen" || parts[start+83]!="Silentium" ||
           parts[start+84]!=(english?"Calm Storm":"Sturmgebrüll") || parts[start+85].Length!=0)return [];
        var names=parts.AsSpan(start,85).ToArray();
        return names.Distinct(StringComparer.Ordinal).Count()==85 &&
            names.All(name=>name.Length is >=2 and <=32 && !name.Any(char.IsControl))?names:[];
    }
}
