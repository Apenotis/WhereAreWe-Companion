#nullable enable
using System.IO;
using System.Security.Cryptography;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

// The stock game copies between MM3.CUR and the numbered slot. A menu,
// scope, or timestamp alone is never a checkpoint identity.
internal sealed class Mm3SaveObserver
{
    internal enum Action { Saved, Loaded, Ambiguous }
    internal sealed record Receipt(Action Kind, string? Key);
    private sealed record Stamp(long Size, long Written);
    private readonly string folder;
    private readonly long processStartUtc;
    private readonly Stamp?[] slots = new Stamp?[10];
    private readonly bool[] changedSlots = new bool[10];
    private Stamp? current;
    private bool initialized;
    private bool pending;
    private long started, quietSince;
    private long nextPoll;

    internal Mm3SaveObserver(string saveFolder, DateTime processStart)
    {
        folder = Path.GetFullPath(saveFolder);
        processStartUtc = processStart.ToUniversalTime().Ticks;
    }

    internal static string? GameSaveFolder(string? gameDirectory)
    {
        if (gameDirectory == null || !File.Exists(Path.Combine(gameDirectory, "MM3.EXE")))
            return null;
        string config = Path.Combine(gameDirectory, "dosboxMM3_single.conf");
        string overlay = Path.Combine(gameDirectory, "cloud_saves");
        try
        {
            if (File.Exists(config))
            {
                if (new FileInfo(config).Length > 65536) return null;
                if (File.ReadLines(config).Any(line => line.Trim().Equals(
                    "mount C \"..\\cloud_saves\" -t overlay", StringComparison.OrdinalIgnoreCase)))
                    return Directory.Exists(overlay) ? overlay : null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        return gameDirectory;
    }

    internal Receipt? Poll(ReadOnlySpan<byte> nativeParty, DungeonPosition position, long now, bool allowInitial)
    {
        if (now < nextPoll) return null;
        nextPoll = now + 140;
        string currentPath = Path.Combine(folder, "MM3.CUR");
        var stamp = Stat(currentPath);
        if (!initialized || stamp != current)
        {
            // A cold attach may restore only if this DOSBox already wrote MM3.CUR.
            pending = stamp is { } file && file.Written >= processStartUtc && (initialized || allowInitial);
            started = quietSince = now;
            Array.Clear(changedSlots);
        }
        current = stamp;
        for (int i = 0; i < slots.Length; i++)
        {
            var next = Stat(SlotPath(i));
            if (pending && initialized && next != slots[i])
            {
                changedSlots[i] = true;
                quietSince = now;
            }
            slots[i] = next;
        }
        initialized = true;
        if (!pending) return null;
        if (now - started > 6500) { pending = false; return null; }
        // While saving, MM3.CUR completes first and the slot is written in chunks.
        if (now - quietSince < 470 || stamp == null || !TryRead(currentPath, stamp, out var cur) ||
            !PartyMatches(cur, nativeParty) || !PositionMatches(nativeParty, position)) return null;

        var hash = SHA256.HashData(cur);
        int matched = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] is not { } slot || slot.Size != stamp.Size ||
                !TryRead(SlotPath(i), slot, out var save) ||
                !hash.AsSpan().SequenceEqual(SHA256.HashData(save))) continue;
            if (matched >= 0)
            {
                pending = false;
                return new(Action.Ambiguous, null);
            }
            matched = i;
        }
        if (matched < 0) return null;
        pending = false;
        string key = $"{folder.ToUpperInvariant()}|{matched:D2}|{Convert.ToHexString(hash)}";
        return new(changedSlots[matched] ? Action.Saved : Action.Loaded, key);
    }

    private string SlotPath(int slot) => Path.Combine(folder, $"SAVE{slot:D2}.MM3");

    private static Stamp? Stat(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists && file.Length is >= 190000 and <= 1000000
                ? new(file.Length, file.LastWriteTimeUtc.Ticks) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    internal const int SaveParty = 0x2b23;
    internal const int PartyEvidenceSize = 14;  // roster order, facing, X, Y, area
    internal static bool PartyMatches(ReadOnlySpan<byte> file, ReadOnlySpan<byte> nativeParty)
        => nativeParty.Length == PartyEvidenceSize && nativeParty[0] is >= 1 and <= 8 &&
           file.Length >= SaveParty + PartyEvidenceSize &&
           file.Slice(SaveParty, PartyEvidenceSize).SequenceEqual(nativeParty);

    internal static bool PositionMatches(ReadOnlySpan<byte> evidence, DungeonPosition position)
    {
        if (evidence.Length != PartyEvidenceSize) return false;
        int area = evidence[13];
        int x = evidence[11], y = evidence[12];
        int width = area is >= 11 and <= 23 ? 32 : 16;
        if (x >= width || y >= width || evidence[10] > 3) return false;
        int block = (width - 1 - y) * 32 + x;
        if (area is >= Mm3DosMap.FirstSurfaceSector and <= Mm3DosMap.LastSurfaceSector)
        {
            block = Mm3DosMap.ToWorldBlock(area, block);
            area = Mm3DosMap.Overworld;
        }
        int face = evidence[10] switch { 1 => 2, 2 => 1, var f => f };
        return position.Level == area && position.Block == block && (int)position.Facing == face;
    }
}
