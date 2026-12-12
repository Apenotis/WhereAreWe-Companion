#nullable enable
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace WhereAreWe.Wpf;

internal static class MapperUpdates
{
    private const string Repo = "/Apenotis/WhereAreWe-Companion";
    private const string Approval = "mapper-update-approved.json";
    private const string Executable = "WhereAreWe.Wpf.exe";
    private const string AssemblyFile = "WhereAreWe.Wpf.dll";
    private const string PortableFolder = "Programm";
    private const string PortableLauncher = "WhereAreWe Companion.exe";
    private const long PackageLimit = 150_000_000;
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    static MapperUpdates() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("WhereAreWe-Mapper/" + CurrentVersion.ToString(3));

    internal sealed record Offer(Version Version, Uri Release, Uri Package, string Digest, long Size, string Notes = "");
    internal sealed record ReleaseNote(string Tag, string Notes);
    internal static Version CurrentVersion => VersionOf(typeof(MapperUpdates).Assembly.GetName().Version!);
    internal static string InstallRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WhereAreWe.Wpf", "Versions");
    internal static bool ShouldRemind(Version offered, string? lastVersion, DateTimeOffset? lastShown, DateTimeOffset now) =>
        lastVersion != offered.ToString(3) || lastShown == null || now - lastShown.Value >= TimeSpan.FromDays(5);

    private static Version VersionOf(Version value) => new(value.Major, value.Minor, Math.Max(0, value.Build));

    internal static bool TryVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (text == null) return false;
        if (text.StartsWith('v')) text = text[1..];
        if (!Version.TryParse(text, out var parsed) || parsed.Build < 0 || parsed.Revision >= 0 ||
            parsed.ToString(3) != text) return false;
        version = parsed;
        return true;
    }

    private static bool ValidDigest(string? text) => text is { Length: 71 } &&
        text.StartsWith("sha256:", StringComparison.Ordinal) && text.AsSpan(7).ToString().All(Uri.IsHexDigit);

    private static Uri ReleaseUri(string tag) => new($"https://github.com{Repo}/releases/tag/{tag}");
    private static Uri AssetUri(string tag, string name) => new($"https://github.com{Repo}/releases/download/{tag}/{name}");
    private static string? Text(JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    private static bool Flag(JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    internal static (Offer Offer, Uri Approval)? ParseRelease(JsonElement json, Version installed)
    {
        var tag = Text(json, "tag_name");
        if (Flag(json, "draft") || Flag(json, "prerelease") || !TryVersion(tag, out var next) ||
            next <= VersionOf(installed) || tag != "v" + next ||
            !json.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;
        var packageName = $"WhereAreWe-Mapper-{tag}-Windows-x64.zip";
        var package = AssetUri(tag, packageName);
        var approval = AssetUri(tag, Approval);
        string? digest = null;
        long size = 0;
        bool approved = false;
        foreach (var asset in assets.EnumerateArray())
        {
            if (Text(asset, "state") != "uploaded") continue;
            var url = Text(asset, "browser_download_url");
            if (url == approval.AbsoluteUri && Text(asset, "name") == Approval) approved = true;
            if (url != package.AbsoluteUri || Text(asset, "name") != packageName) continue;
            digest = Text(asset, "digest");
            if (asset.TryGetProperty("size", out var value)) value.TryGetInt64(out size);
        }
        var notes = Text(json, "body");
        return approved && !string.IsNullOrWhiteSpace(notes) && ValidDigest(digest) && size > 0 && size <= PackageLimit
            ? (new Offer(next, ReleaseUri(tag), package, digest!, size, notes!), approval) : null;
    }

    internal static bool ApprovalMatches(JsonElement json, Offer offer) =>
        Text(json, "version") == "v" + offer.Version &&
        string.Equals(Text(json, "digest"), offer.Digest, StringComparison.OrdinalIgnoreCase) &&
        Flag(json, "checklistPassed");

    internal static async Task<Offer?> CheckAsync(CancellationToken token)
    {
        using var release = await ReadJsonAsync(new Uri($"https://api.github.com/repos{Repo}/releases/latest"),
            256_000, token);
        if (ParseRelease(release.RootElement, CurrentVersion) is not { } pair) return null;
        using var approval = await ReadJsonAsync(pair.Approval, 16_000, token);
        return ApprovalMatches(approval.RootElement, pair.Offer) ? pair.Offer : null;
    }

    internal static async Task<IReadOnlyList<ReleaseNote>> HistoryAsync(CancellationToken token)
    {
        const int pageSize = 20;
        var history = new List<ReleaseNote>();
        for (int page = 1; page <= 20; page++)
        {
            using var releases = await ReadJsonAsync(new Uri($"https://api.github.com/repos{Repo}/releases?per_page={pageSize}&page={page}"),
                2_500_000, token);
            foreach (var release in releases.RootElement.EnumerateArray())
            {
                if (Flag(release, "draft") || Flag(release, "prerelease")) continue;
                if (Text(release, "tag_name") is { Length: > 0 } tag)
                    history.Add(new ReleaseNote(tag, Text(release, "body") ?? ""));
            }
            if (releases.RootElement.GetArrayLength() < pageSize) return history;
        }
        throw new InvalidDataException("Release history exceeds the display limit.");
    }

    // Render release text as text only: no HTML, images, or external navigation.
    internal static string LocalizedNotes(string notes, bool english)
    {
        var lines = notes.Replace("\r\n", "\n").Split('\n');
        int own = Array.FindIndex(lines, line => IsHeading(line, english ? "English" : "Deutsch"));
        if (own >= 0)
        {
            int end = Array.FindIndex(lines, own + 1, line => IsHeading(line, english ? "Deutsch" : "English"));
            lines = lines.Skip(own + 1).Take((end < 0 ? lines.Length : end) - own - 1).ToArray();
        }
        return string.Join(Environment.NewLine, lines.Select(line =>
            line.StartsWith("* ") || line.StartsWith("- ") ? "• " + line[2..]
            : line.StartsWith('#') ? line.TrimStart('#', ' ') : line)).Trim();
    }

    private static bool IsHeading(string line, string text) =>
        line.StartsWith('#') && line.TrimStart('#', ' ').Trim().Equals(text, StringComparison.OrdinalIgnoreCase);

    private static async Task<JsonDocument> ReadJsonAsync(Uri location, int limit, CancellationToken token)
    {
        using var response = await OpenAsync(location, token);
        using var stream = await response.Content.ReadAsStreamAsync(token);
        using var data = new MemoryStream();
        await CopyLimitedAsync(stream, data, limit, token);
        return JsonDocument.Parse(data.ToArray());
    }

    private static async Task<HttpResponseMessage> OpenAsync(Uri location, CancellationToken token)
    {
        for (int i = 0; i < 4; i++)
        {
            if (location.Scheme != "https" || !location.IsDefaultPort || location.UserInfo.Length != 0 ||
                location.Host is not ("api.github.com" or "github.com" or "release-assets.githubusercontent.com"))
                throw new InvalidDataException("Untrusted update host.");
            var response = await Http.GetAsync(location, HttpCompletionOption.ResponseHeadersRead, token);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } redirect)
            {
                response.Dispose();
                location = new Uri(location, redirect);
                continue;
            }
            if (response.IsSuccessStatusCode) return response;
            var status = response.StatusCode;
            response.Dispose();
            throw new HttpRequestException("GitHub update request failed.", null, status);
        }
        throw new HttpRequestException("Too many update redirects.");
    }

    private static async Task CopyLimitedAsync(Stream input, Stream output, long limit, CancellationToken token)
    {
        var buffer = new byte[65536];
        long written = 0;
        int n;
        while ((n = await input.ReadAsync(buffer, token)) != 0)
        {
            written += n;
            if (written > limit) throw new InvalidDataException("Update exceeded its size limit.");
            await output.WriteAsync(buffer.AsMemory(0, n), token);
        }
    }

    internal static async Task<string> InstallAsync(Offer offer, CancellationToken token)
    {
        // Recheck the approval on click: a withdrawn release must not be installed.
        var current = await CheckAsync(token);
        if (current != offer) throw new InvalidDataException("Update approval changed.");
        using var response = await OpenAsync(offer.Package, token);
        await using var source = await response.Content.ReadAsStreamAsync(token);
        Directory.CreateDirectory(InstallRoot);
        string staging = Path.Combine(InstallRoot, ".pending-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string archive = Path.Combine(staging, "package.zip");
        string contents = Path.Combine(staging, "files");
        try
        {
            await using (var file = new FileStream(archive, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, true))
            {
                await CopyLimitedAsync(source, file, offer.Size, token);
                if (file.Length != offer.Size) throw new InvalidDataException("Incomplete update.");
            }
            return await Task.Run(() => VerifyAndInstall(archive, contents, InstallRoot, offer, token), token);
        }
        finally
        {
            try { Directory.Delete(staging, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    internal static string VerifyAndInstall(string zip, string extracted, string root, Offer offer, CancellationToken token)
    {
        string target = Path.Combine(root, offer.Version.ToString(3));
        if (Directory.Exists(target)) throw new IOException("An update with this version already exists.");
        using var file = File.OpenRead(zip);
        if (file.Length != offer.Size || !string.Equals("sha256:" + Convert.ToHexString(SHA256.HashData(file)), offer.Digest,
            StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Update SHA-256 does not match.");
        file.Position = 0;
        using var archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count is 0 or > 2048 || archive.Entries.Sum(e => e.Length) > PackageLimit * 3)
            throw new InvalidDataException("Unexpected update archive.");
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            var name = entry.FullName;
            if (name.Contains(':') || name.Contains((char)92) || name.StartsWith('/') ||
                name.TrimEnd('/').Split('/').Any(part => part.Length == 0 || part.EndsWith('.') ||
                    part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) ||
                ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new InvalidDataException("Unsafe path in update archive.");
        }
        archive.ExtractToDirectory(extracted, overwriteFiles: false);
        var relativeExecutable = InstalledExecutable(extracted, offer.Version)
            ?? throw new InvalidDataException("Unexpected Mapper build.");
        token.ThrowIfCancellationRequested();
        Directory.Move(extracted, target);
        return Path.Combine(target, relativeExecutable);
    }

    // Existing update packages are flat. New user-facing packages keep only
    // the starter and Programm/ at their root. Always launch the WPF child
    // directly for updates and validate its own assembly version.
    private static string? InstalledExecutable(string directory,Version version)
    {
        if (File.Exists(Path.Combine(directory,PortableLauncher)) &&
            IsValidProgramDirectory(Path.Combine(directory,PortableFolder),version))
            return Path.Combine(PortableFolder,Executable);
        return IsValidProgramDirectory(directory,version) ? Executable : null;
    }

    private static bool IsValidProgramDirectory(string directory, Version version)
    {
        if (!File.Exists(Path.Combine(directory, Executable)) ||
            !File.Exists(Path.Combine(directory, "WhereAreWe.Wpf.deps.json")) ||
            !File.Exists(Path.Combine(directory, "WhereAreWe.Wpf.runtimeconfig.json")))
            return false;
        try
        {
            var name = AssemblyName.GetAssemblyName(Path.Combine(directory, AssemblyFile));
            return name.Name == "WhereAreWe.Wpf" && name.Version != null && VersionOf(name.Version) == version;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException) { return false; }
    }

    internal static string? FindInstalledUpdate()
    {
        try
        {
            if (!Directory.Exists(InstallRoot)) return null;
            return Directory.EnumerateDirectories(InstallRoot)
                .Select(p => (Path: p, Version: TryVersion(Path.GetFileName(p), out var value) ? value : null))
                .Where(e => e.Version != null && e.Version > CurrentVersion)
                .OrderByDescending(e => e.Version)
                .Where(e => File.Exists(Path.Combine(e.Path, ".started")))
                .Select(e => (e.Path, Executable: InstalledExecutable(e.Path,e.Version!)))
                .Where(e => e.Executable != null)
                .Select(e => Path.Combine(e.Path,e.Executable!)).FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    internal static void ConfirmSuccessfulStartup()
    {
        try
        {
            string target = Path.GetFullPath(Path.Combine(InstallRoot, CurrentVersion.ToString(3)));
            if (InstalledExecutable(target,CurrentVersion) is {} executable &&
                string.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
                    Path.GetDirectoryName(Path.Combine(target,executable)),StringComparison.OrdinalIgnoreCase))
                File.WriteAllText(Path.Combine(target, ".started"), CurrentVersion.ToString(3));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    internal static void Launch(string executable, bool waitForCurrent = false)
    {
        var start = new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)!, UseShellExecute = false };
        if (waitForCurrent)
        {
            start.ArgumentList.Add("--wait-for-mapper");
            start.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Mapper could not be started.");
    }
}
