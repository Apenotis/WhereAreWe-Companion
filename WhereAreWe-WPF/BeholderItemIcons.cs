#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static class BeholderItemIcons
{
    // Checked against the original GOG DOS files in both languages.
    private const string AtlasHash = "4C1816140754C59AD3B01CA0CD13E52CE5E2865E837BE1638FAB901110251B8D";
    private const string PaletteHash = "B6D91802A23F540607A0505667F713B01551AC7C4B5E2237694C8CBBBFC05A8E";
    private static readonly IReadOnlyDictionary<string, int> Slots = new Dictionary<string, int>
    {
        ["Silver key"] = 48, ["Dwarven key"] = 50, ["Ruby key"] = 24, ["Drow key"] = 53,
        ["Stone necklace"] = 66, ["Stone medallion"] = 60, ["Stone ring"] = 64, ["Stone orb"] = 63,
        ["Stone holy symbol"] = 65, ["Dwarven healing potion"] = 42, ["Wand of Slivias"] = 54,
        ["Red gem"] = 46, ["Blue gem"] = 47, ["Ring of Feather Fall"] = 80
    };

    internal static IReadOnlyDictionary<string, BitmapSource> Read(string path)
    {
        var images = new Dictionary<string, BitmapSource>();
        try
        {
            if (ReadAtlas(path) is not { } assets) return images;
            var (pixels, palette) = assets;
            foreach (var (key, slot) in Slots)
                if (DarkMoonItemIcons.DecodeTile(pixels, palette, slot) is { } icon) images.Add(key, icon);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException)
        { /* Optional local resources: leave the bilingual text available. */ }
        return images;
    }

    internal static (byte[] Pixels, byte[] Palette)? ReadAtlas(string path)
    {
        if (ReadLocalResource(path, "ITEMICN.CPS", 8655) is not { } atlas ||
            ReadLocalResource(path, "BRICK.PAL", 768) is not { } palette ||
            !Matches(atlas, 8655, AtlasHash) || !Matches(palette, 768, PaletteHash))
            return null;
        return (LandsOfLoreSave.Expand(atlas.AsSpan(10), 64000), palette);
    }

    internal static byte[]? ReadLocalResource(string selectedPath, string name, int length)
    {
        if (Path.GetDirectoryName(selectedPath) is not { Length: > 0 } directory) return null;
        string selected = Path.GetFileName(selectedPath).ToUpperInvariant();
        try
        {
            return selected switch
            {
                "ITEMICN.CPS" or "ITEM.DAT" => ReadBounded(Path.Combine(directory, name), length),
                "EOBDATA6.PAK" => ReadPakMember(name == "BRICK.PAL" ? Path.Combine(directory, "EOBDATA3.PAK") : selectedPath, name, length),
                _ => null
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        { return null; }
    }

    internal static bool Matches(byte[]? data, int length, string hash) =>
        data?.Length == length && Convert.ToHexString(SHA256.HashData(data)) == hash;

    private static byte[]? ReadBounded(string path, int max)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is < 1 || stream.Length > max) return null;
        var buffer = new byte[(int)stream.Length];
        stream.ReadExactly(buffer);
        return buffer;
    }

    private static byte[]? ReadPakMember(string path, string name, int length)
    {
        if (ReadBounded(path, 4_000_000) is not { Length: >= 8 } pak) return null;
        int data = BinaryPrimitives.ReadInt32LittleEndian(pak);
        if (data < 9 || data > pak.Length) return null;
        int directoryEnd = data;
        for (int cursor = 4; cursor < directoryEnd && pak[cursor] != 0;)
        {
            int end = Array.IndexOf(pak, (byte)0, cursor, directoryEnd - cursor);
            if (end < 0 || end > directoryEnd - 5) return null;
            int next = BinaryPrimitives.ReadInt32LittleEndian(pak.AsSpan(end + 1));
            if (next == 0) next = pak.Length;
            if (next < data || next > pak.Length) return null;
            if (Encoding.ASCII.GetString(pak, cursor, end - cursor).Equals(name, StringComparison.OrdinalIgnoreCase))
                return next - data == length ? pak.AsSpan(data, length).ToArray() : null;
            data = next;
            cursor = end + 5;
        }
        return null;
    }
}
