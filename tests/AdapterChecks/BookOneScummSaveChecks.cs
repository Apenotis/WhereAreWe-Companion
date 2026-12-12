#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

// Test-only reader for the v1 ScummVM MM1 core. It does not import maps into
// the Mapper or claim that a file is the active in-game slot.
internal static class BookOneScummSaveChecks
{
    private const int SeedMapCount = 55, NativeMapCount = 56, TilesPerMap = 256, CharacterBytes = 129, MaxSaveBytes = 1024 * 1024;
    private const int SpellAndTreasureBytes = 18 + 6 + 9;
    private sealed record Snapshot(ushort Map, byte Section, byte X, byte Y, byte Facing, byte[] Visits);

    internal static void CreateFixtures(string rosterPath)
    {
        var roster = File.ReadAllBytes(rosterPath);
        const int rosterRecord = CharacterBytes - 2;
        Require(roster.Length == 18 * rosterRecord + 18 &&
            roster.AsSpan(0, 13).SequenceEqual("CRAG THE HACK"u8), "Use the unmodified English DOS starter roster.");
        var scratch = Path.Combine(Path.GetTempPath(), "wa-mm1-scumm-seeds-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        const int members = 6;
        var core = new byte[4 + members * CharacterBytes + SpellAndTreasureBytes + 1 + SeedMapCount * TilesPerMap + 6];
        core[0] = 1; core[1] = 1; core[2] = 1; core[3] = members;
        for (int i = 0; i < members; ++i)
        {
            int offset = 4 + i * CharacterBytes;
            roster.AsSpan(i * rosterRecord, rosterRecord).CopyTo(core.AsSpan(offset));
            core[offset + rosterRecord] = 255;
            core[offset + rosterRecord + 1] = 255;
        }
        int visits = GetVisitStart(core);
        core[visits - 1] = SeedMapCount;
        core[visits + 3 * 16 + 8] = 1;
        int current = visits + SeedMapCount * TilesPerMap;
        void WritePosition(ushort map, byte x, byte y, byte facing, int slot)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(core.AsSpan(current), map);
            core[current + 2] = 1; core[current + 3] = x; core[current + 4] = y; core[current + 5] = facing;
            using var file = new FileStream(Path.Combine(scratch, $"mm1qa.{slot:000}"), FileMode.CreateNew);
            file.Write(core);
        }
        WritePosition(0x604, 8, 3, 0xc0, 90);
        core[visits + 4 * 16 + 8] = 1;
        core[visits + TilesPerMap * 5 + 14] = 3;
        WritePosition(0xa11, 14, 0, 0x03, 91);
        Verify(Path.Combine(scratch, "mm1qa.090"), Path.Combine(scratch, "mm1qa.091"));
        Console.WriteLine($"Synthetic startup fixtures only: {scratch}");
    }

    internal static void Verify(string first, string second)
    {
        var a = Decode(ReadCore(first));
        var b = Decode(ReadCore(second));
        Require((a.Map, a.Section, a.X, a.Y, a.Facing) == (0x604, 1, 8, 3, 0xc0),
            "First isolated fixture must start in Sorpigal, facing north.");
        Require((b.Map, b.Section, b.X, b.Y, b.Facing) == (0xa11, 1, 14, 0, 0x03),
            "Second isolated fixture must start in the cavern, facing west.");
        Require(a.Visits[3 * 16 + 8] == 1 && a.Visits[TilesPerMap * 5 + 14] == 0 &&
            b.Visits[4 * 16 + 8] == 1 && b.Visits[TilesPerMap * 5 + 14] == 3,
            "Only the second file is allowed to contain the extra tile and the cavern exit.");
        var raw = ReadCore(second);
        Reject(raw[..^1]);
        var invalid = raw.ToArray();
        invalid[0] = 2;
        Reject(invalid);
        invalid = raw.ToArray();
        invalid[3] = 0;
        Reject(invalid);
        invalid = raw.ToArray();
        invalid[GetVisitStart(invalid) + SeedMapCount * TilesPerMap + 3] = 16;
        Reject(invalid);
        invalid = raw.ToArray();
        invalid[GetVisitStart(invalid)] = 255;
        Reject(invalid);
        Console.WriteLine("PASS ScummVM MM1 v1 QA cores: separate maps, facing and visit masks; invalid cores rejected. Native save and live binding not tested.");
    }

    internal static void VerifyNativePair(string first, string second)
    {
        var rawA = ReadCore(first);
        var rawB = ReadCore(second);
        var a = DecodeNative(rawA);
        var b = DecodeNative(rawB);
        Require((a.Map, a.Section, a.X, a.Y, a.Facing) == (0x604, 1, 8, 3, 0x30) &&
            (b.Map, b.Section, b.X, b.Y, b.Facing) == (0x604, 1, 8, 4, 0xc0),
            "Expected Sorpigal (8,3) east, then (8,4) north.");
        var expected = a.Visits.ToArray();
        int newTile = 4 * 16 + 8;
        Require(expected[3 * 16 + 8] == 1 && expected[newTile] == 0,
            "A must not contain the new tile.");
        expected[newTile] = 1;
        Require(b.Visits.AsSpan().SequenceEqual(expected), "B must add exactly one visited tile.");
        var malformed = rawB.ToArray();
        malformed[^1] ^= 0x80;
        RejectNative(malformed);
        RejectNative(rawB[..(GetVisitStart(rawB) + NativeMapCount * TilesPerMap + 6)]);
        malformed = rawB.ToArray();
        malformed[GetVisitStart(malformed) - 1] = SeedMapCount;
        RejectNative(malformed);
        Console.WriteLine("PASS MM1 native ScummVM 2026.4.0 autosave pair: 56 masks; Sorpigal (8,3) east -> (8,4) north, one new explored tile; malformed footer/count rejected.");
    }

    private static Snapshot DecodeNative(ReadOnlySpan<byte> bytes)
    {
        var result = Decode(bytes);
        Require(result.Visits.Length == NativeMapCount * TilesPerMap,
            "Expected the native 2026.4.0 count, not the synthetic fixture count.");
        int coreEnd = GetVisitStart(bytes) + result.Visits.Length + 6;
        int header = BinaryPrimitives.ReadInt32LittleEndian(bytes[^4..]);
        Require(header >= coreEnd && header <= bytes.Length - 11 &&
            bytes.Slice(header, 7).SequenceEqual("SVMCR\0\x04"u8),
            "Missing ScummVM extended save header v4 or invalid footer offset.");
        return result;
    }

    private static byte[] ReadCore(string path)
    {
        using var file = File.OpenRead(path);
        Require(file.Length is >= 4 and <= MaxSaveBytes, "Unexpected input file length.");
        int first = file.ReadByte(), second = file.ReadByte();
        file.Position = 0;
        if (first != 0x1f || second != 0x8b)
        {
            var raw = new byte[(int)file.Length];
            file.ReadExactly(raw);
            return raw;
        }

        using var inflater = new GZipStream(file, CompressionMode.Decompress);
        using var output = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = inflater.Read(chunk)) > 0)
        {
            Require(output.Length + read <= MaxSaveBytes, "Compressed save exceeds limit.");
            output.Write(chunk, 0, read);
        }
        return output.ToArray();
    }

    private static int GetVisitStart(ReadOnlySpan<byte> bytes) => 4 + bytes[3] * CharacterBytes + SpellAndTreasureBytes + 1;

    private static Snapshot Decode(ReadOnlySpan<byte> bytes)
    {
        Require(bytes.Length >= 4 && bytes[0] == 1 && bytes[1] is >= 1 and <= 5 && bytes[2] <= 1
            && bytes[3] is >= 1 and <= 6, "Unexpected MM1 core version, town, minimap or party size.");
        int visits = GetVisitStart(bytes);
        Require(bytes.Length >= visits && bytes[visits - 1] is SeedMapCount or NativeMapCount, "Missing or unexpected map count.");
        int position = visits + bytes[visits - 1] * TilesPerMap;
        Require(bytes.Length >= position + 6, "Missing saved position.");
        foreach (byte value in bytes[visits..position])
            Require(value <= 4, "Invalid native visit code.");
        Require(bytes[position + 3] < 16 && bytes[position + 4] < 16 &&
            bytes[position + 5] is 0xc0 or 0x30 or 0x0c or 0x03, "Invalid saved coordinates or facing.");
        return new(BinaryPrimitives.ReadUInt16LittleEndian(bytes[position..]), bytes[position + 2], bytes[position + 3],
            bytes[position + 4], bytes[position + 5], bytes[visits..position].ToArray());
    }

    private static void Reject(byte[] bytes)
    {
        try { Decode(bytes); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Corrupted QA core was accepted.");
    }

    private static void RejectNative(byte[] bytes)
    {
        try { DecodeNative(bytes); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Malformed native sample was accepted.");
    }

    private static void Require(bool good, string why)
    {
        if (!good) throw new InvalidDataException(why);
    }
}
