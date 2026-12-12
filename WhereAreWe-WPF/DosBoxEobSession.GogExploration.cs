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
    internal Dictionary<int, int[]>? PollGogExploration(DungeonPosition next, Func<Action<string>> captureNotes,
        out Action? archiveNotes, out string? restoredNotes)
    {
        archiveNotes = null;
        restoredNotes = null;
        return gogTracker?.Poll(next, captureNotes, out archiveNotes, out restoredNotes);
    }

    private void TryInitializeAesopGogTracker(Process candidate, string? checkpointRoot)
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
            gogTracker = new AesopGogTracker(process, folder, FindGogSaveOverlay(game.FullName), candidate.StartTime.ToUniversalTime().Ticks, checkpointRoot);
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

    private sealed class AesopGogTracker(SafeProcessHandle process, string folder, string? overlay, long processStartTicks, string? checkpointRoot)
    {
        private readonly AesopGogWriteJournal journal = new();
        private readonly AesopGogCheckpoints checkpoints = new(checkpointRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WhereAreWe.Wpf", "Eob3GogCheckpoints"), folder);
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Dictionary<int, HashSet<int>> visits = new();
        private readonly record struct Observation(Dictionary<int, int[]>? Restored = null,
            (int Slot, string Version)? Save = null, string? SavedNotes = null, string? RestoredNotes = null);
        private Task<Observation>? pending;
        private Action<string>? pendingNoteSnapshot;
        private long nextRead = 0;
        private bool firstObservation = true;

        internal Dictionary<int, int[]>? Poll(DungeonPosition next, Func<Action<string>> captureNotes,
            out Action? archiveNotes, out string? restoredNotes)
        {
            archiveNotes = null;
            restoredNotes = null;
            Dictionary<int, int[]>? restored = null;
            if (pending is { IsCompleted: true })
            {
                var completed = pending.IsCompletedSuccessfully ? pending.Result : default;
                pending = null;
                restored = completed.Restored;
                restoredNotes = completed.RestoredNotes;
                if (completed.SavedNotes is { } savedKey && pendingNoteSnapshot is { } commit)
                    archiveNotes = () => commit(savedKey);
                pendingNoteSnapshot = null;
                if (completed.Save is { } save)
                {
                    var snapshot = visits.ToDictionary(row => row.Key, row => row.Value.Order().ToArray());
                    pendingNoteSnapshot = captureNotes();
                    // Archive notes only after the checkpoint has actually
                    // been stored for the still-current version of the slot.
                    pending = Task.Run(() => new Observation(SavedNotes:
                        checkpoints.TryStoreExact(save.Slot, save.Version, snapshot, overlay)));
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
                pending = Task.Run(() => SampleWrites(next, now));
            }

            return restored;
        }

        private Observation SampleWrites(DungeonPosition position, long milliseconds)
        {
            if (process.IsClosed)
                return default;
            var current = AesopGogWriteJournal.Snapshot(overlay ?? folder, missingIsEmpty: overlay != null);
            var burst = journal.Observe(current, milliseconds);
            if (firstObservation)
            {
                firstObservation = false;
                try
                {
                    if (AesopGogWriteJournal.IsFreshStartupRestore(current, position.Level, processStartTicks, DateTime.UtcNow.Ticks)
                        && ReadUniqueSlot(process) is int startupSlot
                        && AesopGogCheckpoints.ReadSlotVersion(folder, startupSlot, overlay) is { } startupVersion
                        && AesopGogCheckpoints.SavedPositionMatches(folder, startupSlot, overlay, position.Level, position.Block, (int)position.Facing)
                        && checkpoints.Read(startupSlot, startupVersion) is { } saved
                        && AesopGogCheckpoints.ReadSlotVersion(folder, startupSlot, overlay) == startupVersion)
                        return new Observation(Restored: saved, RestoredNotes: checkpoints.NoteIdentity(startupSlot, startupVersion));
                }
                catch (ObjectDisposedException) { return default; }
            }
            if (burst == null)
                return default;
            try
            {
                if (AesopGogSlotSignal.IsSave(burst.TemporaryLevels, burst.WrittenSlots, burst.NumberedLevels,
                    burst.Slot, burst.Items, burst.Directory))
                {
                    // Only the UI thread updates visits.
                    return AesopGogCheckpoints.ReadSlotVersion(folder, burst.Slot, overlay) is { } version
                        ? new Observation(Save: (burst.Slot, version)) : default;
                }
                if (burst.Directory || !AesopGogSlotSignal.IsRestore(burst.TemporaryLevels, burst.WrittenSlots, position.Level) ||
                    ReadUniqueSlot(process) is not int slot ||
                    AesopGogCheckpoints.ReadSlotVersion(folder, slot, overlay) is not { } loadedVersion)
                    return default;
                var restored = checkpoints.Read(slot, loadedVersion);
                return new Observation(Restored: restored ?? new(),
                    RestoredNotes: restored != null ? checkpoints.NoteIdentity(slot, loadedVersion) : null);
            }
            catch (ObjectDisposedException) { return default; }
        }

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
