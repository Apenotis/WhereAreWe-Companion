#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace WhereAreWe.Wpf;

// Stock DOS Xeen copies both working archives when loading/saving. Neither a
// changed tile nor a matching filename on its own identifies the loaded slot.
internal sealed class XeenSaveObserver
{
    internal enum Action { Saved, Loaded, Ambiguous }
    internal sealed record Receipt(Action Kind, string? Key);
    private sealed record Stamp(long Size, long Written);
    private sealed record Pair(Stamp Cloud, Stamp Dark);
    private readonly string folder, extension, working;
    private readonly long processStart;
    private readonly Pair?[] slots = new Pair?[10];
    private readonly bool[] changed = new bool[10];
    private Pair? current;
    private bool initialized, pending;
    private long started, quietSince, nextPoll;

    internal XeenSaveObserver(string saveFolder, bool cd, DateTime processStartUtc)
    {
        folder = Path.GetFullPath(saveFolder);
        extension = cd ? "WOX" : "SAV";
        working = cd ? "CUR" : "DUR";
        processStart = processStartUtc.ToUniversalTime().Ticks;
    }

    internal static string? Locate(string path, bool cd)
    {
        var bin = Path.GetDirectoryName(path);
        if (bin == null || !Path.GetFileName(bin).Equals("DOSBOX", StringComparison.OrdinalIgnoreCase)) return null;
        var root = Path.GetDirectoryName(bin);
        if (root == null) return null;
        string original = cd ? Path.Combine(root, "WORLD") : root;
        string overlay = cd ? Path.Combine(root, "cloud_saves", "WORLD") : Path.Combine(root, "cloud_saves");
        string ext = cd ? "CUR" : "DUR";
        bool HasPair(string dir) => File.Exists(Path.Combine(dir, $"XEEN.{ext}")) && File.Exists(Path.Combine(dir, $"DARK.{ext}"));
        // If both stores are populated we cannot identify the mounted save path.
        if (HasPair(original) && HasPair(overlay)) return null;
        if (HasPair(overlay)) return overlay;
        if (HasPair(original)) return original;
        return Directory.Exists(overlay) ? overlay : original;
    }

    internal Receipt? Poll(ReadOnlySpan<byte> nativeParty, int side, long now)
    {
        if (now < nextPoll) return null;
        nextPoll = now + 140;
        var stamp = StatPair("." + working);
        if (!initialized || stamp != current)
        {
            if (!pending) Array.Clear(changed);
            pending = stamp is { } pair && pair.Cloud.Written >= processStart && pair.Dark.Written >= processStart;
            started = quietSince = now;
        }
        current = stamp;
        for (int i = 0; i < slots.Length; i++)
        {
            var next = StatPair($"{i + 1:D2}.{extension}");
            if (initialized && next != slots[i] && next != null)
            {
                if (!pending)
                {
                    Array.Clear(changed);
                    pending = stamp is { } pair && pair.Cloud.Written >= processStart && pair.Dark.Written >= processStart;
                    started = now;
                }
                changed[i] = true;
                quietSince = now;
            }
            slots[i] = next;
        }
        initialized = true;
        if (!pending) return null;
        if (now - started > 6500) { pending = false; return null; }
        if (now - quietSince < 470 || stamp == null ||
            !ReadPair("." + working, stamp, out var cloud, out var dark) ||
            !(PartyMatches(side == 1 ? dark : cloud, nativeParty) || PartyMatches(side == 1 ? cloud : dark, nativeParty))) return null;

        var cloudHash = SHA256.HashData(cloud);
        var darkHash = SHA256.HashData(dark);
        int matched = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] is not { } slot || slot.Cloud.Size != stamp.Cloud.Size || slot.Dark.Size != stamp.Dark.Size ||
                !ReadPair($"{i + 1:D2}.{extension}", slot, out var savedCloud, out var savedDark) ||
                !cloudHash.AsSpan().SequenceEqual(SHA256.HashData(savedCloud)) ||
                !darkHash.AsSpan().SequenceEqual(SHA256.HashData(savedDark))) continue;
            if (matched >= 0)
            {
                pending = false;
                return new(Action.Ambiguous, null);
            }
            matched = i;
        }
        if (matched < 0) return null;
        pending = false;
        string key = $"{folder.ToUpperInvariant()}|{matched + 1:D2}|{Convert.ToHexString(cloudHash)}{Convert.ToHexString(darkHash)}";
        return new(changed[matched] ? Action.Saved : Action.Loaded, key);
    }

    private Pair? StatPair(string suffix) =>
        Stat(Path.Combine(folder, "XEEN" + suffix)) is { } cloud &&
        Stat(Path.Combine(folder, "DARK" + suffix)) is { } dark ? new(cloud,dark) : null;

    private bool ReadPair(string suffix, Pair pair, out byte[] cloud, out byte[] dark)
    {
        dark = [];
        return TryRead(Path.Combine(folder, "XEEN" + suffix), pair.Cloud, out cloud) &&
               TryRead(Path.Combine(folder, "DARK" + suffix), pair.Dark, out dark) &&
               StatPair(suffix) == pair;
    }

    private static Stamp? Stat(string path)
    {
        try
        {
            var f = new FileInfo(path);
            return f.Exists && f.Length is >= 250000 and <= 2000000 ? new(f.Length,f.LastWriteTimeUtc.Ticks) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    private static bool TryRead(string path, Stamp expected, out byte[] bytes)
    {
        bytes = [];
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length != expected.Size) return false;
            bytes = new byte[expected.Size];
            stream.ReadExactly(bytes);
            return Stat(path) == expected;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private static ushort NameId(string name)
    {
        ushort id = 0;
        foreach (char c in name) id = (ushort)((((uint)id >> 7) | ((uint)id << 9)) + c);
        return id;
    }

    internal static bool PartyMatches(ReadOnlySpan<byte> archive, ReadOnlySpan<byte> live)
    {
        if (live.Length != 14 || live[0] is < 1 or > 6) return false;
        return TryFindParty(archive,out int offset) && archive.Slice(offset,live.Length).SequenceEqual(live);
    }

    internal static bool TryFindParty(ReadOnlySpan<byte> archive, out int offset)
    {
        offset = -1;
        if (archive.Length < 2) return false;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(archive);
        if (count is < 1 or > 2000 || 2 + count * 8 > archive.Length) return false;
        Span<byte> row = stackalloc byte[8];
        ushort partyId = NameId("MAZE.PTY");
        for (int i=0; i<count; i++)
        {
            for (int n=0; n<8; n++)
            {
                int j = i*8+n;
                int value = archive[2+j];
                row[n] = (byte)(((value << 2) | (value >> 6)) + 0xAC + 0x67*j);
            }
            if (BinaryPrimitives.ReadUInt16LittleEndian(row) != partyId) continue;
            if (offset >= 0) return false;
            offset = row[2] | row[3] << 8 | row[4] << 16;
            int length = BinaryPrimitives.ReadUInt16LittleEndian(row[5..]);
            if (offset < 2+count*8 || length < 14 || offset > archive.Length-length) return false;
        }
        return offset >= 0;
    }
}
