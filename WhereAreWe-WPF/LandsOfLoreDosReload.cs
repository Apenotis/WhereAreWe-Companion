#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WhereAreWe.Wpf;

// GOG CD DOS: loading materializes the saved level records as _LEVELn.TMP.
// Walking doesn't touch those files; a normal area transition writes the area
// being left, and saving also writes a _SAVEnnn.DAT. Never infer a load from
// a position jump or a timestamp alone.
internal sealed class LandsOfLoreDosReload : IDisposable
{
    private const string VerifiedBuild = "10A9BDCE8E234A917DA36BBDFE5434ADD3D9CE01F0EA9B132A95B2FD1EF03E23";
    private const int SaveSize = 82559, Core = 596, RecordStart = Core + 553 + 10 + 6400, RecordSize = 2500;
    private static readonly Regex LevelName = new(@"^_LEVEL([1-9]|[12][0-9])\.TMP$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex SlotName = new(@"^_SAVE[0-9]{3}\.DAT$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private readonly string root, checkpointFolder;
    private readonly FileSystemWatcher watch;
    private readonly object gate = new();
    private readonly HashSet<int> levels = new();
    private readonly HashSet<string> slots = new(StringComparer.OrdinalIgnoreCase);
    private long revision, stamp;
    private bool closed;
    private Ticket? pending;
    private Task<Result?>? running;
    private (string Digest, MainWindow.Exploration Notes)? savedNotes;

    internal string? LastRestoredDigest { get; private set; }

    internal (string Digest, MainWindow.Exploration Notes)? TakeSavedNotes()
    {
        lock (gate)
        {
            var receipt = savedNotes;
            savedNotes = null;
            return receipt;
        }
    }

    private sealed record Ticket(FrameKey Pose, Dictionary<int, int[]> Visits, MainWindow.Exploration? Notes);
    private sealed record Result(long Revision, FrameKey Pose, LandsOfLoreSave.Snapshot Map, string Digest);
    private sealed record Checkpoint(string Digest, Dictionary<int, int[]> Visits);
    internal readonly record struct FrameKey(int Area, int Party, int Facing)
    {
        internal FrameKey(LandsOfLoreLiveFrame frame) : this(frame.Area, frame.Party, (int)frame.Facing) { }
    }

    internal LandsOfLoreDosReload(string root, string preferences, bool enabled)
    {
        this.root = root;
        string folderKey = Digest(Encoding.UTF8.GetBytes(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant()));
        checkpointFolder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(preferences))!, "LoreDosCheckpoints", folderKey);
        watch = new(root) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName };
        watch.Filters.Add("_LEVEL*.TMP");
        watch.Filters.Add("_SAVE*.DAT");
        watch.Changed += (_, e) => Observe(e.Name, Environment.TickCount64);
        watch.Created += (_, e) => Observe(e.Name, Environment.TickCount64);
        watch.Deleted += (_, e) => Observe(e.Name, Environment.TickCount64);
        watch.Renamed += (_, e) => { Observe(e.OldName, Environment.TickCount64); Observe(e.Name, Environment.TickCount64); };
        watch.Error += (_, _) => { lock (gate) { levels.Clear(); slots.Clear(); pending = null; revision++; } };
        if (enabled)
        {
            try { watch.EnableRaisingEvents = true; }
            catch { watch.Dispose(); throw; }
        }
    }

    internal static LandsOfLoreDosReload? Start(string root, string preferences)
    {
        try
        {
            using var exe = File.OpenRead(Path.Combine(root, "MAIN.EXE"));
            return exe.Length == 356928 && Convert.ToHexString(SHA256.HashData(exe)) == VerifiedBuild
                ? new(root, preferences, true) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    internal void Observe(string? file, long now)
    {
        if (file is null) return;
        var level = LevelName.Match(file);
        bool slot = SlotName.IsMatch(file);
        if (!level.Success && !slot) return;
        lock (gate)
        {
            if (closed) return;
            if (now - stamp > 1200) { slots.Clear(); levels.Clear(); pending = null; }
            if (slot) slots.Add(file);
            else levels.Add(int.Parse(level.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
            stamp = now;
            revision++;
        }
    }

    internal LandsOfLoreSave.Snapshot? Poll(LandsOfLoreLiveFrame frame, Dictionary<int, LevelMap> maps, long? testClock = null, MainWindow.Exploration? notes = null)
    {
        var pose = new FrameKey(frame);
        long now = testClock ?? Environment.TickCount64;
        lock (gate)
        {
            LastRestoredDigest = null;
            Result? ready = null;
            if (running?.IsCompleted == true)
            {
                if (running.IsCompletedSuccessfully) ready = running.Result;
                running = null;
            }
            if (closed) return null;
            if (slots.Count != 0 && pending is null)
                pending = new(pose, maps.ToDictionary(x => x.Key, x => x.Value.Tiles.ToArray()), notes is null ? null :
                    new MainWindow.Exploration { Notes = new(notes.Notes), Categories = new(notes.Categories) });
            if (running == null && (slots.Count != 0 || levels.Count != 0) && now >= stamp + 450)
            {
                var files = slots.ToArray();
                var save = pending;
                var touched = levels.ToHashSet();
                long ticket = revision;
                bool fresh = now <= stamp + 2000;
                // With a real load the destination level must have been rewritten.
                // Keep waiting briefly if we only have the old frame.
                if (!fresh || files.Length > 0 || touched.Contains(pose.Area))
                {
                    slots.Clear(); levels.Clear(); pending = null;
                    if (fresh) running = Task.Run(() => files.Length > 0
                        ? Archive(files, save, ticket)
                        : Resolve(pose, touched, ticket));
                }
            }
            if (ready is null || ready.Revision != revision || ready.Pose != pose) return null;
            LastRestoredDigest = ready.Digest;
            return ready.Map;
        }
    }

    private Result? Archive(string[] files, Ticket? save, long ticket)
    {
        try
        {
            if (save == null || files.Length != 1 || ReadStable(Path.Combine(root, files[0]), SaveSize, SaveSize) is not { } raw ||
                !TryDescribe(raw, save.Pose, out _)) return null;
            var checkpoint = new Checkpoint(Digest(raw), save.Visits);
            Directory.CreateDirectory(checkpointFolder);
            string destination = Path.Combine(checkpointFolder, files[0].ToUpperInvariant()+".json");
            string temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(checkpoint));
                lock (gate)
                    if (!closed && revision == ticket)
                    {
                        File.Move(temp, destination, overwrite: true);
                        if (save.Notes is { } notes) savedNotes = (checkpoint.Digest, notes);
                    }
            }
            finally { File.Delete(temp); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return null;
    }

    private Result? Resolve(FrameKey pose, HashSet<int> touched, long ticket)
    {
        try
        {
            if (!touched.Contains(pose.Area)) return null;
            byte[]? winner = null;
            string? winnerName = null;
            bool slotAmbiguous = false;
            foreach (string file in Directory.EnumerateFiles(root, "_SAVE*.DAT"))
            {
                string name = Path.GetFileName(file);
                if (!SlotName.IsMatch(name)) continue;
                if (ReadStable(file, SaveSize, SaveSize) is not { } raw || !TryDescribe(raw, pose, out uint present))
                    continue;
                bool matches = true;
                for (int level = 1; level <= 29 && matches; level++)
                {
                    if ((present & (1u << (level - 1))) == 0) continue;
                    int record = RecordStart + (level - 1) * RecordSize;
                    int len = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(record));
                    matches = touched.Contains(level) && len is >= 6 and <= RecordSize - 4 &&
                        ReadStable(Path.Combine(root, FormattableString.Invariant($"_LEVEL{level}.TMP")), len, len) is { } data &&
                        raw.AsSpan(record + 4, len).SequenceEqual(data);
                }
                if (!matches) continue;
                if (winner != null)
                {
                    if (!winner.AsSpan().SequenceEqual(raw)) return null;
                    // Identical saves prove the same native map, but the file
                    // events cannot tell which slot's local visits to use.
                    slotAmbiguous = true;
                    continue;
                }
                winner = raw;
                winnerName = name;
            }
            if (winner == null) return null;
            string digest = Digest(winner);
            Dictionary<int, int[]>? visits = null;
            string path = Path.Combine(checkpointFolder, winnerName!.ToUpperInvariant()+".json");
            if (!slotAmbiguous && ReadStable(path, 1, 200_000) is { } bytes)
            {
                try
                {
                    var archive = JsonSerializer.Deserialize<Checkpoint>(bytes);
                    if (archive?.Digest == digest) visits = archive.Visits;
                }
                catch (JsonException) { }
            }
            return new(ticket, pose, LandsOfLoreSave.Parse(winner, root, visits), digest);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { return null; }
    }

    internal static bool TryDescribe(ReadOnlySpan<byte> raw, FrameKey pose, out uint mask)
    {
        mask = 0;
        if (raw.Length != SaveSize || !raw[60..].StartsWith("CD04"u8) || !raw[66..].StartsWith(" CD1"u8) ||
            pose.Area is < 1 or > 29 || raw[Core + 21] != pose.Area ||
            BinaryPrimitives.ReadUInt16LittleEndian(raw[Core..]) != pose.Party ||
            BinaryPrimitives.ReadUInt16LittleEndian(raw[(Core+15)..]) != pose.Facing) return false;
        mask = BinaryPrimitives.ReadUInt32LittleEndian(raw[(Core+553)..]);
        return (mask >> 29) == 0 && (mask & (1u << (pose.Area-1))) != 0;
    }

    private static byte[]? ReadStable(string path, int min, int max)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length < min || info.Length > max) return null;
        int length = (int)info.Length;
        var modified = info.LastWriteTimeUtc;
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length != length) return null;
        byte[] raw = new byte[length];
        file.ReadExactly(raw);
        info.Refresh();
        return info.Exists && info.Length == length && info.LastWriteTimeUtc == modified ? raw : null;
    }

    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    public void Dispose()
    {
        lock (gate) closed = true;
        watch.Dispose();
    }
}
