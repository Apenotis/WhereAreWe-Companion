#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    internal Action<string> CaptureAesopGogNoteArchive()
    {
        // Freeze the notes on the same dispatcher tick as the map.
        var snapshot = CopyNoteSet(eobNotes);
        return key =>
        {
            settings.EobSaveNotes[key] = snapshot;
            Persist();
        };
    }

    private bool ApplyPendingAesopGogRestore(DosBoxEobSession dos, DungeonPosition next)
    {
        var visits = dos.PollGogExploration(next, CaptureAesopGogNoteArchive, out var archiveNotes, out var restoredNotes);
        archiveNotes?.Invoke();
        if (visits == null)
            return false;
        ApplyAesopGogRestorePayload(next, visits, restoredNotes);
        return true;
    }

    internal void ApplyAesopGogRestorePayload(DungeonPosition next, Dictionary<int, int[]> visits, string? restoredNotes)
    {
        if (restoredNotes != null)
            RestoreEobNotes(restoredNotes);
        else
            ReplaceEobNoteSet(null, keepDraft: true);
        ApplyAesopGogExploration(next, visits);
    }
}
