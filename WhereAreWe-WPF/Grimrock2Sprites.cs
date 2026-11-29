#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static class Grimrock2Sprites
{
    private static readonly Lazy<Dictionary<(int Row, int Column), BitmapSource>> Sprites = new(Load);

    internal static bool Draw(DrawingContext context, int row, int column, Point center, double size)
    {
        if (!Sprites.Value.TryGetValue((row, column), out var sprite))
            return false;
        double scale = size / Math.Max(sprite.PixelWidth, sprite.PixelHeight);
        double width = sprite.PixelWidth * scale, height = sprite.PixelHeight * scale;
        context.DrawImage(sprite, new Rect(center - new Vector(width / 2, height / 2), new Size(width, height)));
        return true;
    }

    private static BitmapSource Trim(BitmapSource sprite)
    {
        int stride = sprite.PixelWidth * 4;
        var pixels = new byte[stride * sprite.PixelHeight];
        sprite.CopyPixels(pixels, stride, 0);
        int left = sprite.PixelWidth, top = sprite.PixelHeight, right = -1, bottom = -1;
        for (int y = 0; y < sprite.PixelHeight; y++)
            for (int x = 0; x < sprite.PixelWidth; x++)
                if (pixels[y * stride + x * 4 + 3] >= 48)
                {
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
        if (right < left || bottom < top)
            return sprite;
        var cropped = new CroppedBitmap(sprite, new Int32Rect(left, top, right - left + 1, bottom - top + 1));
        cropped.Freeze();
        return cropped;
    }

    private static Dictionary<(int, int), BitmapSource> Load()
    {
        var sprites = new Dictionary<(int, int), BitmapSource>();
        try
        {
            string root = UnderkeepSave.SteamRoot();
            var libraries = new List<string> { root };
            string manifest = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(manifest))
                foreach (Match match in Regex.Matches(File.ReadAllText(manifest), @"""path""\s+""([^""]+)"""))
                    libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            var archivePath = libraries.Select(library => Path.Combine(library, "steamapps", "common",
                "Legend of Grimrock 2", "grimrock2.dat")).FirstOrDefault(File.Exists);
            if (archivePath == null)
                return sprites;
            using var file = File.OpenRead(archivePath);
            using var reader = new BinaryReader(file);
            if (reader.ReadUInt32() != 0x32415247) // GRA2
                return sprites;
            int count = reader.ReadInt32();
            if (count is < 1 or > 20000 || file.Length < 8 + count * 20)
                return sprites;
            const uint tilesAtlas = 0x35AE2000; // FNV-1a of assets/textures/gui/automap/tiles.dds.
            for (int i = 0; i < count; i++)
            {
                uint hash = reader.ReadUInt32();
                long offset = reader.ReadInt64();
                long length = reader.ReadInt64();
                if (hash != tilesAtlas)
                    continue;
                const int width = 512, height = 2048, stride = width * 4, headerSize = 128;
                if (offset < 8 + count * 20 || length < headerSize + stride * height || offset > file.Length - length)
                    break;
                file.Position = offset;
                var header = reader.ReadBytes(headerSize);
                uint Field(int index) => BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(index));
                if (header.Length != headerSize || Field(0) != 0x20534444 || Field(4) != 124
                    || Field(12) != height || Field(16) != width || Field(84) != 0 || Field(88) != 32
                    || Field(92) != 0x00ff0000 || Field(96) != 0x0000ff00 || Field(100) != 0x000000ff
                    || Field(104) != 0xff000000)
                    break;
                var pixels = reader.ReadBytes(stride * height);
                if (pixels.Length != stride * height)
                    break;
                var atlas = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
                atlas.Freeze();
                foreach (int row in new[] { 10, 12, 13, 14, 15 })
                    for (int column = 0; column < 8; column++)
                    {
                        var sprite = new CroppedBitmap(atlas, new Int32Rect(column * 60, row * 60, 60, 60));
                        sprite.Freeze();
                        sprites[(row, column)] = Trim(sprite);
                    }
                break;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or System.Security.SecurityException) { }
        return sprites;
    }
}
