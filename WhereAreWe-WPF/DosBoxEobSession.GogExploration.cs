#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.EyeOfTheBeholder;

internal sealed partial class DosBoxEobSession
{
    private AesopGogTracker? gogTracker;

    internal bool HasGogCheckpoints => gogTracker != null;
    internal Dictionary<int, int[]>? PollGogExploration(DungeonPosition next, out string? savedNotes, out string? restoredNotes)
    {
        savedNotes = restoredNotes = null;
        return gogTracker?.Poll(next, out savedNotes, out restoredNotes);
    }

    private void TryInitializeAesopGogTracker(Process candidate)
    {
        try
        {
            string? emulator = candidate.MainModule?.FileName;
            if (emulator == null || !Path.GetFileName(emulator).Equals("DOSBox.exe", StringComparison.OrdinalIgnoreCase))
                return;
            DirectoryInfo? game = Directory.GetParent(emulator)?.Parent;
            if (game == null || !File.Exists(Path.Combine(game.FullName, "EYE.RES")) ||
                !File.Exists(Path.Combine(game.FullName, "DOS4GW.EXE")))
                return;
            string folder = Path.Combine(game.FullName, "SAVEGAME");
            if (!Directory.Exists(folder))
                return;
            gogTracker = new AesopGogTracker(process, folder, FindGogSaveOverlay(game.FullName));
        }
        catch (Win32Exception) { }
        catch (InvalidOperationException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal static string? FindGogSaveOverlay(string game)
    {
        string config=Path.Combine(game, "dosbox_eob3_single.conf");
        string overlay=Path.Combine(game, "cloud_saves");
        if (!File.Exists(config) || !Directory.Exists(overlay))
            return null;
        try
        {
            // The original GOG launcher maps cloud_saves over the install root.
            // Do not infer this layout from the save folder or a recent write alone.
            foreach (string line in File.ReadLines(config))
                if (System.Text.RegularExpressions.Regex.IsMatch(line,
                        @"^\s*mount\s+c\s+""\.\.\\cloud_saves""\s+-t\s+overlay\s*$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant))
                    return Path.Combine(overlay, "SAVEGAME");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return null;
    }

    private sealed class AesopGogTracker(SafeProcessHandle process, string folder, string? overlay)
    {
        private readonly AesopGogWriteJournal journal = new();
        private readonly AesopGogCheckpoints checkpoints = new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WhereAreWe.Wpf", "Eob3GogCheckpoints"), folder);
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Dictionary<int, HashSet<int>> visits = new();
        private Task<Dictionary<int, int[]>?>? pending;
        private long nextRead = 0;

        internal Dictionary<int, int[]>? Poll(DungeonPosition next, out string? savedNotes, out string? restoredNotes)
        {
            savedNotes = restoredNotes = null;
            Dictionary<int, int[]>? restored = null;
            if (pending is { IsCompleted: true })
            {
                if (pending.IsCompletedSuccessfully)
                    restored = pending.Result;
                pending = null;
                restoredNotes = restoreNoteKey;
                restoreNoteKey = null;
                if (saveRequest is { } save)
                {
                    saveRequest = null;
                    savedNotes = checkpoints.NoteIdentity(save.Slot, save.Version);
                    var snapshot = visits.ToDictionary(row => row.Key, row => row.Value.Order().ToArray());
                    pending = Task.Run<Dictionary<int, int[]>?>(() =>
                    {
                        // A second overwrite during the pending work must not
                        // associate the snapshot with the new game data.
                        if (AesopGogCheckpoints.ReadSlotVersion(folder, save.Slot, overlay) == save.Version)
                            checkpoints.Store(save.Slot, save.Version, snapshot);
                        return (Dictionary<int, int[]>?)null;
                    });
                }
            }
            if (restored != null)
            {
                visits.Clear();
                foreach (var (level, tiles) in restored)
                    visits[level] = new HashSet<int>(tiles);
            }
            if (!visits.TryGetValue(next.Level, out var seen))
                visits[next.Level] = seen = new HashSet<int>();
            seen.Add(next.Block);

            long now = clock.ElapsedMilliseconds;
            if (pending == null && now >= nextRead)
            {
                nextRead = now + 250;
                // Snapshot on the dispatcher only when the worker identifies a
                // complete save; the worker never accesses MainWindow/maps.
                pending = Task.Run(() => SampleWrites(next.Level, now));
            }

            return restored;
        }

        private Dictionary<int, int[]>? SampleWrites(int level, long milliseconds)
        {
            if (process.IsClosed)
                return null;
            var burst = journal.Observe(AesopGogWriteJournal.Snapshot(overlay ?? folder, missingIsEmpty: overlay != null), milliseconds);
            if (burst == null)
                return null;
            try
            {
                if (AesopGogSlotSignal.IsSave(burst.TemporaryLevels, burst.WrittenSlots, burst.NumberedLevels,
                    burst.Slot, burst.Items, burst.Directory))
                {
                    if (AesopGogCheckpoints.ReadSlotVersion(folder, burst.Slot, overlay) is { } version)
                    {
                        // Only the UI thread updates visits. Copy requests can
                        // be consumed once the file handle is no longer busy.
                        saveRequest = (burst.Slot, version);
                    }
                    return null;
                }
                if (burst.Directory || !AesopGogSlotSignal.IsRestore(burst.TemporaryLevels, burst.WrittenSlots, level) ||
                    ReadUniqueSlot(process) is not int slot ||
                    AesopGogCheckpoints.ReadSlotVersion(folder, slot, overlay) is not { } loadedVersion)
                    return null;
                restoreNoteKey = checkpoints.NoteIdentity(slot, loadedVersion);
                return checkpoints.Read(slot, loadedVersion) ?? new();
            }
            catch (ObjectDisposedException) { return null; }
        }

        private (int Slot, string Version)? saveRequest;
        private string? restoreNoteKey;

        private static int? ReadUniqueSlot(SafeProcessHandle handle)
        {
            int? slot = null;
            var size = new UIntPtr((uint)System.Runtime.InteropServices.Marshal.SizeOf<MemoryRegion>());
            for (long cursor = 0; VirtualQueryEx(handle, new IntPtr(cursor), out var region, size) != UIntPtr.Zero;)
            {
                long start = region.BaseAddress.ToInt64(), length = (long)region.RegionSize.ToUInt64();
                if (start + length <= cursor)
                    break;
                cursor = start + length;
                if (region.State != 0x1000 || region.Type != 0x20000 || region.Protect != 4 ||
                    length is < 4096 or > MaxGuestRegionSize)
                    continue;
                var bytes = new byte[(int)length];
                if (!Read(handle, start, bytes))
                    continue;
                int index = AesopGogSlotSignal.FindSlotPair(bytes, out int match);
                if (index == -2 || (index >= 0 && slot.HasValue))
                    return null;
                if (index >= 0)
                    slot = match;
            }
            return slot;
        }
    }
}
