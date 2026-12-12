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
    private const string ProvenBeholderGermanBuild = "CE73707F8E591EB6299A2352595FAE030166465BF8B47ABFCCAA07290045E3E4";
    private const string ProvenBeholderEnglishBuild = "7E0DE319FA42D8A8D64EE6CE2096D955425BFD8E7C0C3A13B2210C96E8C99F57";
    internal sealed record Reload(string Identity, DungeonPosition Position, long Generation);
    private readonly string overlay;
    private readonly string root;
    private readonly bool darkMoon;
    private readonly FileSystemWatcher watch;
    private readonly object sync = new();
    private long? deleted, recreated, saved;
    private long generation;
    private bool closed;
    private Task<Reload?>? scan;

    internal static EobDosReloadObserver? TryStart(string overlay, DosEobLayout layout)
    {
        int size;
        string name = "START.EXE";
        string hash;
        if (ReferenceEquals(layout, DosEobLayout.DarkMoonGerman))
            (size, hash) = (336208, ProvenGermanBuild);
        else if (ReferenceEquals(layout, DosEobLayout.DarkMoonGogEnglish))
            (size, hash) = (333328, ProvenEnglishBuild);
        else if (ReferenceEquals(layout, DosEobLayout.German))
            (name, size, hash) = ("EOB.EXE", 260816, ProvenBeholderGermanBuild);
        else if (ReferenceEquals(layout, DosEobLayout.English))
            (name, size, hash) = ("EOB.EXE", 264480, ProvenBeholderEnglishBuild);
        else
            return null;
        try
        {
            string root = Directory.GetParent(overlay)!.FullName;
            using var executable = File.OpenRead(Path.Combine(root, name));
            if (executable.Length != size || Convert.ToHexString(SHA256.HashData(executable)) != hash)
                return null;
            return new(overlay, root, darkMoon: layout.DarkMoon);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    internal EobDosReloadObserver(string overlay, string root, bool watchFiles = true, bool darkMoon = true)
    {
        this.overlay = overlay;
        this.root = root;
        this.darkMoon = darkMoon;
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
            else if (name != null && (darkMoon ? Regex.IsMatch(name, @"^EOBDATA[0-5]\.SAV$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                         : string.Equals(name, "EOBDATA.SAV", StringComparison.OrdinalIgnoreCase)))
            {
                saved = now;
                deleted = recreated = null;
                generation++;
            }
        }
    }

    // Consume an event exactly once, only after it has settled without a slot
    // write. Keep ordinary level movements and missed frames out of the decision.
    internal long? TakeEvent(long now, bool mayResolve)
    {
        lock (sync)
        {
            if (!mayResolve)
            {
                deleted = recreated = null;
                generation++;
                return null;
            }
            if (closed || recreated is not long signal || now < signal + 400)
                return null;
            recreated = null;
            return now - signal <= 1600 && (saved is not long write || signal - write > 400)
                ? generation : null;
        }
    }

    // Keep the last confirmed frame during the brief validation window.
    internal bool IsCheckingReload(long now)
    {
        lock (sync)
            return !closed && (scan is { IsCompleted: false } ||
                recreated is long signal && now - signal <= 1600 &&
                (saved is not long write || signal - write > 400));
    }

    internal Reload? Poll(DungeonPosition next, bool mayResolve)
    {
        if (scan is { IsCompleted: false }) return null;
        Reload? result = scan is { IsCompletedSuccessfully: true } ? scan.Result : null;
        scan = null;
        if (TakeEvent(Environment.TickCount64, mayResolve) is long ticket)
            scan = Task.Run(() => Resolve(next, ticket));
        lock (sync)
            return result is { } hit && !closed && mayResolve && hit.Generation == generation &&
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
            int cacheSize = darkMoon ? 36210 : 24480;
            int saveSize = darkMoon ? 46891 : 33101;
            var cache = ReadStable(temporary, cacheSize);
            if (cache == null) return null;
            var slots = new List<EobDosLoadMatch.Slot>();
            for (int i = 0; i < (darkMoon ? 6 : 1); i++)
            {
                string name = darkMoon ? FormattableString.Invariant($"EOBDATA{i}.SAV") : "EOBDATA.SAV";
                string path = Path.Combine(overlay, name);
                if (!File.Exists(path)) path = Path.Combine(root, name);
                if (!File.Exists(path)) continue;
                if (ReadStable(path, saveSize) is not { } bytes) return null;
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()));
                hash.AppendData(SHA256.HashData(bytes));
                slots.Add(new(Convert.ToHexString(hash.GetHashAndReset()), bytes));
            }
            var match = EobDosLoadMatch.Compare(cache, slots, position, darkMoon);
            if (match is not { Status: EobDosLoadMatch.Status.Unique, Identity: { } identity } ||
                ReadStable(temporary, cacheSize) is not { } confirmation || !cache.AsSpan().SequenceEqual(confirmation))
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

