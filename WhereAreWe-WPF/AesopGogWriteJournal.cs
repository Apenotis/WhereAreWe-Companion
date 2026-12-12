#nullable enable
using System.IO;

namespace WhereAreWe.EyeOfTheBeholder;

// Poll only the identified installation's save directory. A baseline read and
// transient empty/deleted files never complete an operation by themselves.
internal sealed class AesopGogWriteJournal
{
    internal sealed record Burst(int TemporaryLevels, int WrittenSlots, int NumberedLevels,
        int Slot, bool Items, bool Directory);
    internal readonly record struct FileStamp(long WriteTicks, long Length);

    private Dictionary<string, FileStamp>? last;
    private readonly Dictionary<string, FileStamp> changed = new(StringComparer.OrdinalIgnoreCase);
    private long started, updated;

    internal static Dictionary<string, FileStamp>? Snapshot(string directory, bool missingIsEmpty = false)
    {
        try
        {
            var result = new Dictionary<string, FileStamp>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in new DirectoryInfo(directory).EnumerateFiles())
                if (TryClassify(file.Name, out _, out _) && file.Exists)
                    result[file.Name] = new FileStamp(file.LastWriteTimeUtc.Ticks, file.Length);
            return result;
        }
        catch (DirectoryNotFoundException) when (missingIsEmpty) { return new(StringComparer.OrdinalIgnoreCase); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    // A cold attach happens after the native restore already wrote its TMP files.
    // Consider only a complete fresh burst from this DOSBox process, not files
    // left by a previous process or a numbered slot written by a save.
    internal static bool IsFreshStartupRestore(Dictionary<string, FileStamp>? current, int level,
        long processStartTicks, long nowTicks)
    {
        if (current == null || level is < 1 or > AesopGogSlotSignal.LevelCount)
            return false;
        long cutoff = Math.Max(processStartTicks, nowTicks - TimeSpan.FromSeconds(8).Ticks);
        long first = long.MaxValue, last = 0, lastSavedWrite = 0;
        int temporary = 0;
        foreach (var (name, stamp) in current)
        {
            if (stamp.WriteTicks < cutoff || stamp.WriteTicks > nowTicks ||
                !TryClassify(name, out int fileLevel, out int fileSlot))
                continue;
            if (fileSlot != 0)
            {
                lastSavedWrite = Math.Max(lastSavedWrite, stamp.WriteTicks);
                continue;
            }
            if (stamp.Length <= 0)
                return false;
            temporary |= 1 << (fileLevel - 1);
            first = Math.Min(first, stamp.WriteTicks);
            last = Math.Max(last, stamp.WriteTicks);
        }
        return AesopGogSlotSignal.IsRestore(temporary, 0, level) &&
            last - first < TimeSpan.FromSeconds(2).Ticks && lastSavedWrite < first;
    }

    internal Burst? Observe(Dictionary<string, FileStamp>? current, long milliseconds)
    {
        if (current == null || last == null)
        {
            last = current;
            Reset();
            return null;
        }
        bool newActivity = false;
        foreach (var name in last.Keys)
        {
            if (current.ContainsKey(name))
                continue;
            changed[name] = new FileStamp(0, -1);
            newActivity = true;
        }
        foreach (var entry in current)
        {
            if (last.TryGetValue(entry.Key, out var before) && entry.Value == before)
                continue;
            changed[entry.Key] = entry.Value;
            newActivity = true;
        }
        last = current;
        if (changed.Count == 0)
            return null;
        if (newActivity)
        {
            if (started == 0)
                started = milliseconds;
            updated = milliseconds;
        }
        if (milliseconds - started >= 4000)
        {
            Reset();
            return null;
        }
        if (milliseconds - updated < 500)
            return null;
        int temporary = 0, slots = 0, levels = 0, slot = 0;
        bool items = false, directory = false;
        foreach (var entry in changed)
        {
            // A partial/removed game file, even belonging to another slot, is
            // deliberately ambiguous and prevents automatic restoration.
            if (entry.Value.Length <= 0 ||
                !TryClassify(entry.Key, out int fileLevel, out int fileSlot))
            {
                Reset();
                return null;
            }
            if (fileSlot == 0)
                temporary |= 1 << (fileLevel - 1);
            else if (fileSlot == -1)
                directory = true;
            else
            {
                slot = fileSlot;
                slots |= 1 << (slot - 1);
                if (fileLevel == 0) items = true;
                else levels |= 1 << (fileLevel - 1);
            }
        }
        Reset();
        return new Burst(temporary, slots, levels, slot, items, directory);
    }

    private void Reset()
    {
        changed.Clear();
        started = updated = 0;
    }

    private static bool TryClassify(string name, out int level, out int slot)
    {
        level = slot = 0;
        var span = name.AsSpan();
        if (span.Equals("SAVEGAME.DIR", StringComparison.OrdinalIgnoreCase))
        {
            slot = -1;
            return true;
        }
        if (span.Length == 9 && span.StartsWith("LVL", StringComparison.OrdinalIgnoreCase) &&
            span[5..].Equals(".TMP", StringComparison.OrdinalIgnoreCase))
            return TryNumber(span[3..5], out level) && level is >= 1 and <= 14;
        if (span.Length != 12 || !span[8..].Equals(".BIN", StringComparison.OrdinalIgnoreCase) ||
            span[5] != '_' || !TryNumber(span[6..8], out slot) || slot is < 1 or > 12)
            return false;
        return span.StartsWith("ITEMS_", StringComparison.OrdinalIgnoreCase) ||
            (span.StartsWith("LVL", StringComparison.OrdinalIgnoreCase) &&
             TryNumber(span[3..5], out level) && level is >= 1 and <= 14);
    }

    private static bool TryNumber(ReadOnlySpan<char> digits, out int number)
    {
        int tens = digits[0] - '0', ones = digits[1] - '0';
        number = tens * 10 + ones;
        return tens is >= 0 and <= 9 && ones is >= 0 and <= 9;
    }
}
