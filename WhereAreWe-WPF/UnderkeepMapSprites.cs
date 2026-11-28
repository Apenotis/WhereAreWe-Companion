#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static class UnderkeepMapSprites
{
    private static readonly Lazy<Dictionary<string, BitmapSource>> Sprites = new(Load);

    internal static BitmapSource? Get(string name) => Sprites.Value.GetValueOrDefault(name);

    private static Dictionary<string, BitmapSource> Load()
    {
        var result = new Dictionary<string, BitmapSource>(StringComparer.Ordinal);
        try
        {
            if (UnderkeepSave.FindLevelAssets() is not { } folder)
                return result;
            using var stream = File.OpenRead(Path.Combine(folder, "_sprite.db"));
            using var reader = new BinaryReader(stream);
            if (stream.Length is < 20 or > 8_000_000 || reader.ReadUInt32() != 0x666544FF || reader.ReadByte() != 1)
                return result;
            int stringOffset = reader.ReadInt32();
            if (stringOffset < 16 || stringOffset > stream.Length - 4)
                return result;

            stream.Position = stringOffset;
            var strings = new string[Count(reader)];
            for (int index = 0; index < strings.Length; index++)
                strings[index] = reader.ReadString();
            stream.Position = 16;
            if (ReadValue(reader, strings, 0) is not object[] entries || stream.Position != stringOffset)
                return result;

            var atlases = new Dictionary<string, BitmapSource>(StringComparer.Ordinal);
            foreach (var entry in entries.OfType<Dictionary<string, object>>())
            {
                if (entry.GetValueOrDefault("name") is not string name || !name.StartsWith("etile_", StringComparison.Ordinal)
                    || entry.GetValueOrDefault("metadata") is not Dictionary<string, object> metadata
                    || metadata.GetValueOrDefault("texture") is not string texture
                    || texture.Length == 0 || !texture.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_')
                    || metadata.GetValueOrDefault("rect") is not object[] { Length: 4 } rectangle
                    || rectangle is not [float x, float y, float w, float h]
                    || !Pixel(x) || !Pixel(y) || !Pixel(w) || !Pixel(h) || w == 0 || h == 0)
                    continue;

                if (!atlases.TryGetValue(texture, out var atlas))
                {
                    using var png = File.OpenRead(Path.Combine(folder, texture + ".texture.png"));
                    atlas = BitmapFrame.Create(png, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    atlases.Add(texture, atlas);
                }
                if (x + w > atlas.PixelWidth || y + h > atlas.PixelHeight)
                    continue;
                var sprite = new CroppedBitmap(atlas, new Int32Rect((int)x, (int)y, (int)w, (int)h));
                sprite.Freeze();
                result[name] = sprite;
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or FormatException
            or NotSupportedException or ArgumentException)
        {
            // The map remains readable with its own symbols if the installation or atlas differs.
        }
        return result;
    }

    private static bool Pixel(float number) => number is >= 0 and <= 16384 && number == MathF.Truncate(number);

    private static int Count(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        return count is >= 0 and <= 100_000 ? count : throw new InvalidDataException("Ungültiger Sprite-Index.");
    }

    private static object ReadValue(BinaryReader reader, string[] strings, int depth)
    {
        if (depth > 12)
            throw new InvalidDataException("Der Sprite-Index ist zu tief verschachtelt.");
        return reader.ReadByte() switch
        {
            1 or 2 => reader.ReadByte(),
            4 => reader.ReadSingle(),
            5 => ReadString(reader.ReadByte(), strings),
            6 => ReadString(reader.Read7BitEncodedInt(), strings),
            7 => ReadArray(reader, strings, depth),
            8 => ReadRecord(reader, strings, depth),
            _ => throw new InvalidDataException("Unbekannter Eintrag im Sprite-Index.")
        };
    }

    private static string ReadString(int index, string[] strings) =>
        (uint)index < (uint)strings.Length ? strings[index] : throw new InvalidDataException("Ungültiger Sprite-Name.");

    private static object[] ReadArray(BinaryReader reader, string[] strings, int depth)
    {
        var items = new object[Count(reader)];
        for (int index = 0; index < items.Length; index++)
            items[index] = ReadValue(reader, strings, depth + 1);
        return items;
    }

    private static Dictionary<string, object> ReadRecord(BinaryReader reader, string[] strings, int depth)
    {
        int count = Count(reader);
        var record = new Dictionary<string, object>(StringComparer.Ordinal);
        for (int index = 0; index < count; index++)
        {
            if (ReadValue(reader, strings, depth + 1) is not string key)
                throw new InvalidDataException("Ungültiges Feld im Sprite-Index.");
            record[key] = ReadValue(reader, strings, depth + 1);
        }
        return record;
    }
}
