#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WhereAreWe.EyeOfTheBeholder;

// The verified GOG executables update a single block in place on an ordinary
// level change. Its loader recreates the full cache without writing a save.
internal sealed class EobDosReloadObserver : IDisposable
{
    private const string ProvenGermanBuild = "9CCB9CF3C2374DA7B76EBF924259CD5BD4888A0020747418CBD28A8BD071C5FB";
    private const string ProvenEnglishBuild = "6214257563D7D74EDCA4088843C8D25850C445995A5C686F80F5379E5640AF61";
    internal sealed record Reload(string Identity, DungeonPosition Position, long Generation);
    private readonly string overlay;
    private readonly string root;
    private readonly FileSystemWatcher watch;
    private readonly object sync = new();
    private long? deleted, recreated, saved;
    private long generation;
    private bool closed;
    private Task<Reload?>? scan;

    internal static EobDosReloadObserver? TryStart(string overlay, DosEobLayout layout)
    {
        int size;
        string hash;
        if (ReferenceEquals(layout, DosEobLayout.DarkMoonGerman))
            (size, hash) = (336208, ProvenGermanBuild);
        else if (ReferenceEquals(layout, DosEobLayout.DarkMoonGogEnglish))
            (size, hash) = (333328, ProvenEnglishBuild);
        else
            return null;
        try
        {
            string root = Directory.GetParent(overlay)!.FullName;
            using var executable = File.OpenRead(Path.Combine(root, "START.EXE"));
            if (executable.Length != size || Convert.ToHexString(SHA256.HashData(executable)) != hash)
                return null;
            return new(overlay, root);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    internal EobDosReloadObserver(string overlay, string root, bool watchFiles = true)
    {
        this.overlay = overlay;
        this.root = root;
        watch = new(overlay) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
        watch.Filters.Add("LEVELS.TMP");
        watch.Filters.Add("EOBDATA*.SAV");
        watch.Created += OnFile;
        watch.Deleted += OnFile;
        watch.Changed += OnFile;
        watch.Renamed += OnFile;
        watch.Error += (_, _) => { lock (sync) { deleted = recreated = null; generation++; } };
        watch.EnableRaisingEvents = watchFiles;
    }

    private void OnFile(object sender, FileSystemEventArgs e) =>
        Observe(e.Name, e.ChangeType, Environment.TickCount64);

    internal void Observe(string? name, WatcherChangeTypes kind, long now)
    {
        lock (sync)
        {
            if (closed) return;
            if (string.Equals(name, "LEVELS.TMP", StringComparison.OrdinalIgnoreCase))
            {
                if (kind == WatcherChangeTypes.Deleted)
                {
                    deleted = now;
                    recreated = null;
                    generation++;
                }
                else if (kind == WatcherChangeTypes.Created && deleted is long then && now >= then && now - then <= 300)
                {
                    recreated = now;
                    deleted = null;
                    generation++;
                }
                else if (kind == WatcherChangeTypes.Renamed)
                {
                    deleted = recreated = null;
                    generation++;
                }
            }
            else if (name != null && Regex.IsMatch(name, @"^EOBDATA[0-5]\.SAV$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                saved = now;
                deleted = recreated = null;
                generation++;
            }
        }
    }

    // Consume an event exactly once, only after it has settled without a slot
    // write. Keep ordinary level movements and missed frames out of the decision.
    internal long? TakeEvent(long now, bool sameLevel)
    {
        lock (sync)
        {
            if (!sameLevel)
            {
                deleted = recreated = null;
                generation++;
                return null;
            }
            if (closed || recreated is not long signal || now < signal + 400)
                return null;
            recreated = null;
            return sameLevel && now - signal <= 1600 && (saved is not long write || signal - write > 400)
                ? generation : null;
        }
    }

    internal Reload? Poll(DungeonPosition next, bool sameLevel)
    {
        if (scan is { IsCompleted: false }) return null;
        Reload? result = scan is { IsCompletedSuccessfully: true } ? scan.Result : null;
        scan = null;
        if (TakeEvent(Environment.TickCount64, sameLevel) is long ticket)
            scan = Task.Run(() => Resolve(next, ticket));
        lock (sync)
            return result is { } hit && !closed && sameLevel && hit.Generation == generation &&
                EobDosSaveObserver.SamePosition(next, hit.Position) ? hit : null;
    }

    private static byte[]? ReadStable(string path, int size)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length != size) return null;
        long stamp = info.LastWriteTimeUtc.Ticks;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length != size) return null;
        var bytes = new byte[size];
        stream.ReadExactly(bytes);
        info.Refresh();
        return info.Exists && info.Length == size && info.LastWriteTimeUtc.Ticks == stamp ? bytes : null;
    }

    internal Reload? Resolve(DungeonPosition position, long ticket)
    {
        try
        {
            string temporary = Path.Combine(overlay, "LEVELS.TMP");
            var cache = ReadStable(temporary, 36210);
            if (cache == null) return null;
            var slots = new List<EobDosLoadMatch.Slot>();
            for (int i = 0; i < 6; i++)
            {
                string name = FormattableString.Invariant($"EOBDATA{i}.SAV");
                string path = Path.Combine(overlay, name);
                if (!File.Exists(path)) path = Path.Combine(root, name);
                if (!File.Exists(path)) continue;
                if (ReadStable(path, 46891) is not { } bytes) return null;
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()));
                hash.AppendData(SHA256.HashData(bytes));
                slots.Add(new(Convert.ToHexString(hash.GetHashAndReset()), bytes));
            }
            var match = EobDosLoadMatch.Compare(cache, slots, position, darkMoon: true);
            if (match is not { Status: EobDosLoadMatch.Status.Unique, Identity: { } identity } ||
                ReadStable(temporary, 36210) is not { } confirmation || !cache.AsSpan().SequenceEqual(confirmation))
                return null;
            lock (sync)
                return !closed && ticket == generation ? new(identity, position, ticket) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public void Dispose()
    {
        lock (sync) closed = true;
        watch.Dispose();
    }
}

