using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using WhereAreWe.Wpf;

if (args is ["--live-release-check"])
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
    var history = await MapperUpdates.HistoryAsync(timeout.Token);
    if (history.Count == 0) throw new Exception("No public release history at the new repository.");
    var current = await MapperUpdates.CheckAsync(timeout.Token);
    Console.WriteLine($"PASS live release history ({history.Count} entries) and update query ({current?.Version.ToString() ?? "no approved update"}).");
    return;
}

if (args.Length is < 1 or > 2) throw new ArgumentException("Pass a Windows x64 ZIP and optionally its version tag (default: v0.3.3).");
var zip = args[0];
var digest = "sha256:" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip))).ToLowerInvariant();
long size = new FileInfo(zip).Length;
string tag = args.Length == 2 ? args[1] : "v0.3.3";
if (!tag.StartsWith('v') || !MapperUpdates.TryVersion(tag, out var version) || version <= new Version(0, 0, 0))
    throw new ArgumentException("Expected a nonzero release tag in vMajor.Minor.Build format.");
string prefix = "https://github.com/Apenotis/WhereAreWe-Companion/releases/download/" + tag + "/";
string pkg = $"WhereAreWe-Mapper-{tag}-Windows-x64.zip";
string marker = "mapper-update-approved.json";
object Asset(string name, string url) => new { name, browser_download_url = url, state = "uploaded", digest, size };
JsonElement Release(bool prerelease = false, bool approved = true, bool draft = false, bool wrongHost = false, bool oldRepo = false)
{
    var assetPrefix = oldRepo ? prefix.Replace("WhereAreWe-Companion/", "WhereAreWe-Mapper/", StringComparison.Ordinal) : prefix;
    var assets = new List<object> { Asset(pkg, (wrongHost ? "https://example.org/" : assetPrefix) + pkg) };
    if (approved) assets.Add(Asset(marker, assetPrefix + marker));
    return JsonSerializer.SerializeToElement(new { tag_name = tag, prerelease, draft, assets, body = "### Deutsch\n- Neu\n### English\n- New" });
}
void Need(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
var installed = new Version(0, 0, 0);
Need(MapperUpdates.ParseRelease(Release(), installed) is { }, "Approved update missing");
var offer = MapperUpdates.ParseRelease(Release(), installed)!.Value.Offer;
Need(MapperUpdates.LocalizedNotes(offer.Notes, true) == "• New", "Wrong English changelog");
Need(MapperUpdates.LocalizedNotes(offer.Notes, false) == "• Neu", "Wrong German changelog");
Need(MapperUpdates.ParseRelease(Release(approved: false), installed) == null, "Advertised a release without approval");
Need(MapperUpdates.ParseRelease(Release(prerelease: true), installed) == null, "Advertised a prerelease");
Need(MapperUpdates.ParseRelease(Release(draft: true), installed) == null, "Advertised a draft");
Need(MapperUpdates.ParseRelease(Release(wrongHost: true), installed) == null, "Accepted foreign package host");
Need(MapperUpdates.ParseRelease(Release(oldRepo: true), installed) == null, "Accepted a noncanonical repository URL");
Need(MapperUpdates.ParseRelease(Release(), version) == null, "Same-version update offered");
Need(MapperUpdates.ParseRelease(Release(), new Version(version.Major, version.Minor, checked(version.Build + 1))) == null, "Downgrade offered");
Need(MapperUpdates.ApprovalMatches(JsonSerializer.SerializeToElement(new { version = tag, digest, checklistPassed = true }), offer),
    "Matching approval was rejected");
Need(!MapperUpdates.ApprovalMatches(JsonSerializer.SerializeToElement(new { version = tag, digest = digest + "1", checklistPassed = true }), offer),
    "Approval for different bytes accepted");
Need(!MapperUpdates.ApprovalMatches(JsonSerializer.SerializeToElement(new { version = tag, digest, checklistPassed = false }), offer),
    "Unapproved bytes accepted");
var now = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);
Need(MapperUpdates.ShouldRemind(offer.Version, null, null, now), "First update reminder suppressed");
Need(!MapperUpdates.ShouldRemind(offer.Version, version.ToString(3), now.AddDays(-4), now), "Reminder too soon");
Need(MapperUpdates.ShouldRemind(offer.Version, version.ToString(3), now.AddDays(-5), now), "Five day reminder missing");
Need(MapperUpdates.ShouldRemind(offer.Version, installed.ToString(3), now, now), "New version reminder suppressed");
string home = Path.Combine(Path.GetTempPath(), "MapperUpdateChecks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(home);
try
{
    var testProfile = Path.Combine(home, "settings.json");
    File.WriteAllText(testProfile, "do not replace");
    var stage = Path.Combine(home, "stage");
    var target = Path.Combine(home, version.ToString(3));
    void MustReject(Action execute, string scenario)
    {
        try { execute(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or OperationCanceledException) { return; }
        throw new Exception("Unexpected installation: " + scenario);
    }
    MustReject(() => MapperUpdates.VerifyAndInstall(zip, stage, home, offer with { Digest = "sha256:" + new string('0',64) }, default), "wrong digest");
    var badZip = Path.Combine(home, "unsafe.zip");
    using (var z = ZipFile.Open(badZip, ZipArchiveMode.Create)) z.CreateEntry("../escape.txt");
    var badOffer = offer with { Digest = "sha256:" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(badZip))),
        Size = new FileInfo(badZip).Length };
    MustReject(() => MapperUpdates.VerifyAndInstall(badZip, stage, home, badOffer, default), "unsafe path");
    MustReject(() => MapperUpdates.VerifyAndInstall(zip, stage, home, offer, new CancellationToken(true)), "cancelled");
    // An approved digest can still belong to an incomplete package.
    var incomplete = Path.Combine(home, "incomplete.zip");
    using (var source = ZipFile.OpenRead(zip))
    using (var z = ZipFile.Open(incomplete, ZipArchiveMode.Create))
        foreach (var entry in source.Entries.Where(e => e.FullName != "WhereAreWe.Wpf.runtimeconfig.json"))
        {
            var dest = z.CreateEntry(entry.FullName);
            using var input = entry.Open();
            using var output = dest.Open();
            input.CopyTo(output);
        }
    var incompleteOffer = offer with
    {
        Digest = "sha256:" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(incomplete))),
        Size = new FileInfo(incomplete).Length
    };
    MustReject(() => MapperUpdates.VerifyAndInstall(incomplete, Path.Combine(home, "incomplete-stage"),
        home, incompleteOffer, default), "incomplete package with matching digest");

    // Test a destination that cannot be created without permissions changes or user files.
    var blockedRoot = Path.Combine(home, "blocked-install-root");
    File.WriteAllText(blockedRoot, "existing file; do not overwrite");
    MustReject(() => MapperUpdates.VerifyAndInstall(zip, Path.Combine(home, "blocked-stage"),
        blockedRoot, offer, default), "install directory is blocked by a file");
    Need(File.ReadAllText(blockedRoot) == "existing file; do not overwrite" &&
        File.ReadAllText(testProfile) == "do not replace", "Failed install altered the destination or profile.");
    Need(!Directory.Exists(target), "A failed install registered a version");
    var exe = MapperUpdates.VerifyAndInstall(zip, stage, home, offer, default);
    Need(File.Exists(exe) && Path.GetDirectoryName(exe) == target, "Validated ZIP did not install side by side");
    MustReject(() => MapperUpdates.VerifyAndInstall(zip, stage, home, offer, default), "overwrite existing");
    Need(File.ReadAllText(testProfile) == "do not replace", "Profile was changed");
    Console.WriteLine("PASS release eligibility, exact manifest, SHA-256, path validation, cancellation, incomplete package, blocked destination, and side-by-side installation.");
}
finally { Directory.Delete(home, recursive: true); }
