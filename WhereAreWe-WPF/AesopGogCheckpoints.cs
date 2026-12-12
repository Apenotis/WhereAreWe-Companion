#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WhereAreWe.EyeOfTheBeholder;

// Mapper-owned checkpoint files. Game data is used read-only. Distinguish both
// separate installations and overwritten saves in the same numbered slot.
internal sealed class AesopGogCheckpoints(string root, string saveFolder)
{
    private readonly string path = Path.Combine(root, Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(saveFolder)).ToUpperInvariant()))));
    internal string NoteIdentity(int slot, string version) => $"MythDrannor:gog:{Path.GetFileName(path)}:{slot}:{version}";
    private const int MaxCheckpointBytes = 128 * 1024;
    private const int MaxGameFileBytes = 4 * 1024 * 1024;

    internal static bool SavedPositionMatches(string saveFolder, int slot, string? overlay, int level, int block, int facing)
    {
        if (slot is < 1 or > 12)
            return false;
        const int PositionOffset = 252;
        string name = FormattableString.Invariant($"ITEMS_{slot:00}.BIN");
        string path = overlay == null ? "" : Path.Combine(overlay, name);
        if (!File.Exists(path)) path = Path.Combine(saveFolder, name);
        try
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (input.Length < PositionOffset + 4 || input.Length > MaxGameFileBytes)
                return false;
            input.Position = PositionOffset;
            Span<byte> bytes = stackalloc byte[4];
            input.ReadExactly(bytes);
            return bytes[0] == block % 32 && bytes[1] == block / 32 &&
                bytes[2] == facing && bytes[3] == level;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    internal static string? ReadSlotVersion(string saveFolder, int slot, string? overlay = null)
    {
        if (slot is < 1 or > 12)
            return null;
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            Span<byte> stamp = stackalloc byte[16];
            var files = new List<(FileInfo Info, FileInfo? MissingOverlay, long Ticks, long Length)>(15);
            for (int i = 0; i <= 14; i++)
            {
                string name = (i == 0 ? "ITEMS" : FormattableString.Invariant($"LVL{i:00}")) +
                    FormattableString.Invariant($"_{slot:00}.BIN");
                var overlaid = overlay == null ? null : new FileInfo(Path.Combine(overlay, name));
                bool fromOverlay = overlaid?.Exists == true;
                var info = fromOverlay ? overlaid! : new FileInfo(Path.Combine(saveFolder, name));
                if (!info.Exists || info.Length is <= 0 or > MaxGameFileBytes)
                    return null;
                long length = info.Length;
                long ticks = info.LastWriteTimeUtc.Ticks;
                files.Add((info, fromOverlay ? null : overlaid, ticks, length));
                BinaryPrimitives.WriteInt64LittleEndian(stamp[..8], length);
                BinaryPrimitives.WriteInt64LittleEndian(stamp[8..], ticks);
                hash.AppendData(stamp);
                using var input = new FileStream(info.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (input.Length != length)
                    return null;
                hash.AppendData(SHA256.HashData(input));
            }
            foreach (var (info, missingOverlay, ticks, length) in files)
            {
                info.Refresh();
                missingOverlay?.Refresh();
                if (missingOverlay?.Exists == true)
                    return null;
                if (!info.Exists || info.Length != length || info.LastWriteTimeUtc.Ticks != ticks)
                    return null;
            }
            return Convert.ToHexString(hash.GetHashAndReset());
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    // A settled file burst can still become stale while the mapper writes its
    // own cache. Never authorize a note binding for that obsolete save.
    internal string? TryStoreExact(int slot, string version, IReadOnlyDictionary<int, int[]> visits, string? overlay = null)
    {
        if (!ValidVersion(version) || ReadSlotVersion(saveFolder, slot, overlay) != version || !Store(slot, version, visits) ||
            ReadSlotVersion(saveFolder, slot, overlay) != version)
            return null;
        return NoteIdentity(slot, version);
    }

    internal bool Store(int slot, string version, IReadOnlyDictionary<int, int[]> visits)
    {
        if (CheckpointPath(slot) is not { } target || !ValidVersion(version) || !ValidVisits(visits))
            return false;
        string? temporary = null;
        try
        {
            Directory.CreateDirectory(path);
            temporary = Path.Combine(path, Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(
                new Entry(version, visits.ToDictionary(row => row.Key, row => row.Value))));
            File.Move(temporary, target, true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        finally
        {
            if (temporary != null)
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    internal Dictionary<int, int[]>? Read(int slot, string version)
    {
        if (CheckpointPath(slot) is not { } target || !ValidVersion(version))
            return null;
        try
        {
            using var input = File.OpenRead(target);
            if (input.Length is <= 0 or > MaxCheckpointBytes)
                return null;
            var entry = JsonSerializer.Deserialize<Entry>(input);
            return entry?.Version == version && entry.Visits is { } visits && ValidVisits(visits) ? visits : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
    }

    private string? CheckpointPath(int slot) => slot is >= 1 and <= 12
        ? Path.Combine(path, FormattableString.Invariant($"slot-{slot:00}.json")) : null;

    private static bool ValidVersion(string version) =>
        version is { Length: 64 } && version.All(Uri.IsHexDigit);

    private static bool ValidVisits(IReadOnlyDictionary<int, int[]> visits) =>
        visits.Count <= 14 && visits.All(row => row.Key is >= 1 and <= 14 &&
            row.Value is { Length: <= 1024 } tiles && tiles.All(tile => tile is >= 0 and < 1024));

    private sealed record Entry(string Version, Dictionary<int, int[]> Visits);
}
