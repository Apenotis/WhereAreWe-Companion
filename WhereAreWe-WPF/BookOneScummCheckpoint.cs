#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace WhereAreWe.Wpf;

internal static class BookOneScummCheckpoint
{
    internal sealed record Snapshot(ushort Id, int Section, int X, int Y, int Facing, byte[] VisitMask, string Key)
    {
        internal bool Matches(int id, int section, int x, int y, int facing, ReadOnlySpan<byte> visits) =>
            Id == id && Section == section && X == x && Y == y && Facing == facing && visits.SequenceEqual(VisitMask);
    }

    private const int MaxBytes = 1024 * 1024;

    internal static Snapshot? Read(string file, DateTime? notAfter = null)
    {
        try
        {
            var info = new FileInfo(file);
            long length = info.Length;
            DateTime revision = info.LastWriteTimeUtc;
            if (length is < 4 or > MaxBytes || notAfter.HasValue && revision > notAfter.Value) return null;
            byte[] data;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length != length) return null;
                int a = stream.ReadByte(), b = stream.ReadByte();
                stream.Position = 0;
                if (a == 0x1f && b == 0x8b)
                {
                    using var unzip = new GZipStream(stream, CompressionMode.Decompress);
                    using var output = new MemoryStream();
                    var buffer = new byte[8192];
                    int read;
                    while ((read = unzip.Read(buffer)) != 0)
                    {
                        if (output.Length + read > MaxBytes) return null;
                        output.Write(buffer, 0, read);
                    }
                    data = output.ToArray();
                }
                else
                {
                    data = new byte[(int)length];
                    stream.ReadExactly(data);
                }
            }
            info.Refresh();
            if (info.Length != length || info.LastWriteTimeUtc != revision) return null;
            return Decode(data);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    private static Snapshot? Decode(ReadOnlySpan<byte> data)
    {
        const int nativeMaps = 56, tiles = 256;
        if (data.Length < 4 || data[0] != 1 || data[1] is < 1 or > 5 || data[2] > 1 || data[3] is < 1 or > 6)
            return null;
        int visits = 4 + data[3] * 129 + 18 + 6 + 9 + 1;
        int point = visits + nativeMaps * tiles;
        if (data.Length < point + 6 + 11 || data[visits - 1] != nativeMaps) return null;
        int header = BinaryPrimitives.ReadInt32LittleEndian(data[^4..]);
        if (header < point + 6 || header > data.Length - 11 ||
            !data.Slice(header, 7).SequenceEqual("SVMCR\0\x04"u8)) return null;
        if (data[point + 2] is < 1 or > 3 || data[point + 3] >= 16 || data[point + 4] >= 16 ||
            data[point + 5] is not (0xc0 or 0x30 or 0x0c or 3)) return null;
        var mask = data.Slice(visits, nativeMaps * tiles).ToArray();
        if (mask.AsSpan().ContainsAnyExceptInRange((byte)0, (byte)4)) return null;
        return new(BinaryPrimitives.ReadUInt16LittleEndian(data[point..]), data[point + 2], data[point + 3],
            data[point + 4], data[point + 5], mask, "BookOne:scumm:" + Convert.ToHexString(SHA256.HashData(data)));
    }
}
