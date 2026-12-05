
#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WhereAreWe.Wpf;

internal static class RivaGuideTranslation
{
    internal static string Key(string text)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    internal static string CacheFile(string archive)
    {
        using var input=File.OpenRead(archive);
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WhereAreWe.Wpf","GuideTranslations",Convert.ToHexString(SHA256.HashData(input))+".en.json");
    }

    internal static Dictionary<string,string> Load(string archive)
    {
        try
        {
            string file=CacheFile(archive);
            if(!File.Exists(file) || new FileInfo(file).Length>4_000_000)return [];
            using var input=File.OpenRead(file);
            return JsonSerializer.Deserialize<Dictionary<string,string>>(input) ?? [];
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){return [];}
    }

    internal static RivaWalkthrough.Section[] ToEnglish(RivaWalkthrough.Section[] source,
        Dictionary<string,string> translations,out bool complete)
    {
        bool missing=false;
        string Read(string text)
        {
            if(text.Length==0)return text;
            if(translations.TryGetValue(Key(text),out var value)&&!string.IsNullOrWhiteSpace(value))return value;
            missing=true;return text;
        }
        var result=source.Select(s=>new RivaWalkthrough.Section(Read(s.Title),
            s.Paragraphs.Select(p=>(p.Number,Read(p.Text))).ToArray())).ToArray();
        complete=!missing&&source.Length>0;
        return complete ? result : source; // never mix languages silently within a chapter
    }
}

