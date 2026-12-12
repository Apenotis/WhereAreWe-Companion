#nullable enable
using System.IO;
using WhereAreWe.EyeOfTheBeholder;

internal static class AesopGogExactCheckpointChecks
{
    internal static void Run()
    {
        string sandbox = Path.Combine(Path.GetTempPath(), "wa-eob3-exact-" + Guid.NewGuid().ToString("N"));
        try
        {
            string saves = Path.Combine(sandbox, "SAVEGAME");
            string overlay = Path.Combine(sandbox, "overlay", "SAVEGAME");
            string cache = Path.Combine(sandbox, "cache");
            Directory.CreateDirectory(saves);
            Directory.CreateDirectory(overlay);
            for (int i = 0; i <= 14; i++)
                File.WriteAllBytes(Path.Combine(saves, i == 0 ? "ITEMS_02.BIN" : $"LVL{i:00}_02.BIN"), [2, (byte)i]);
            string versionA = Version(saves, overlay);
            var visits = new Dictionary<int, int[]> { [3] = [775], [4] = [526, 527] };
            var checkpoints = new AesopGogCheckpoints(cache, saves);
            Need(checkpoints.TryStoreExact(2, versionA, visits, overlay) == checkpoints.NoteIdentity(2, versionA),
                "A successful checkpoint authorizes its own note binding.");
            Need(checkpoints.Read(2, versionA) is { } stored && stored[4].SequenceEqual(new[] { 526, 527 }),
                "The map used to authorize the note was written.");
            Need(checkpoints.TryStoreExact(2, versionA,
                new Dictionary<int, int[]> { [3] = [1024] }, overlay) == null,
                "Invalid visits cannot authorize notes.");
            Need(checkpoints.Read(2, versionA) is { } preserved && preserved[3].SequenceEqual(new[] { 775 }),
                "Invalid visits leave the valid checkpoint intact.");

            string blocked = Path.Combine(sandbox, "blocked");
            File.WriteAllText(blocked, "not a directory");
            Need(new AesopGogCheckpoints(blocked, saves).TryStoreExact(2, versionA, visits, overlay) == null,
                "A failed mapper cache write must not authorize notes.");

            string change = Path.Combine(overlay, "LVL03_02.BIN");
            File.WriteAllBytes(change, [2, 91]);
            string versionB = Version(saves, overlay);
            Need(versionB != versionA && checkpoints.TryStoreExact(2, versionA, visits, overlay) == null,
                "A later overwrite in the GOG overlay blocks the stale note binding.");
            Need(checkpoints.Read(2, versionB) == null, "Later save cannot borrow the old map.");
            Need(checkpoints.TryStoreExact(2, versionB, visits, overlay) == checkpoints.NoteIdentity(2, versionB),
                "The new exact version can authorize its separate binding.");
            Need(checkpoints.Read(2, versionA) == null, "Slot overwrite cannot reuse the old cache entry.");

            File.WriteAllBytes(change, []);
            Need(checkpoints.TryStoreExact(2, versionB, visits, overlay) == null,
                "An incomplete overlay does not fall back to the base installation.");
            Need(File.ReadAllBytes(Path.Combine(saves, "LVL03_02.BIN")).SequenceEqual(new byte[] { 2, 3 }),
                "Original installation data is never modified.");
        }
        finally
        {
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, recursive: true);
        }
    }

    private static string Version(string saves, string overlay) =>
        AesopGogCheckpoints.ReadSlotVersion(saves, 2, overlay) ??
        throw new InvalidOperationException("The generated complete slot has no version.");

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
