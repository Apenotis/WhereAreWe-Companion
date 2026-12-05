#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WhereAreWe.EyeOfTheBeholder;

// Observe only saves written into the bundled GOG DOSBox overlay. This is
// the save half of the feature, never a proof that a game was loaded.
internal sealed class EobDosSaveObserver(string overlay, bool darkMoon)
{
    internal sealed record Save(string Identity, DungeonPosition Position);
    private sealed record Stamp(long Length, long WriteTicks, long CreationTicks);
    private readonly Dictionary<string, Stamp?> baseline = new(StringComparer.OrdinalIgnoreCase);
    private bool ready;
    private (string Path, Stamp Stamp)? settling;

    internal static string? GOGOverlay(Process emulator, bool darkMoon)
    {
        try
        {
            string? executable = emulator.MainModule?.FileName;
            if (executable == null || !Path.GetFileName(executable).Equals("DOSBox.exe", StringComparison.OrdinalIgnoreCase))
                return null;
            string? root = Directory.GetParent(executable)?.Parent?.FullName;
            if (root == null || !File.Exists(Path.Combine(root, "START.EXE")))
                return null;
            string config = Path.Combine(root, darkMoon ? "dosbox_eob2_single.conf" : "dosbox_eob1_single.conf");
            string folder = Path.Combine(root, "cloud_saves");
            if (!Directory.Exists(folder) || !File.Exists(config))
                return null;
            return File.ReadLines(config).Any(line => Regex.IsMatch(line,
                @"^\s*mount\s+c\s+""\.\.\\cloud_saves""\s+-t\s+overlay\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                ? folder : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (Win32Exception) { return null; }
    }

    internal static bool SamePosition(DungeonPosition? a, DungeonPosition b) =>
        a != null && a.Level == b.Level && a.Block == b.Block && a.Facing == b.Facing;

    private static Stamp? ReadStamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? new(info.Length, info.LastWriteTimeUtc.Ticks, info.CreationTimeUtc.Ticks) : null;
    }

    internal Save? ReadNewSave(DungeonPosition sampledPosition)
    {
        // Only a single effective slot should be written by one in-game save.
        // On startup, missing files and existing files both become baseline.
        var changes = new List<(string Path, Stamp Stamp)>();
        bool unsettled = false;
        int expectedLength = darkMoon ? 46891 : 33101;
        try
        {
            if (!Directory.Exists(overlay))
                return null;
            for (int slot = 0; slot < (darkMoon ? 6 : 1); slot++)
            {
                string path = Path.Combine(overlay, darkMoon ? FormattableString.Invariant($"EOBDATA{slot}.SAV") : "EOBDATA.SAV");
                Stamp? current = ReadStamp(path);
                if (!ready || current == null)
                    baseline[path] = current;
                else if (current != baseline.GetValueOrDefault(path))
                {
                    if (current.Length == expectedLength)
                        changes.Add((path, current));
                    else
                        unsettled = true;
                }
            }
            ready = true;
            if (unsettled || changes.Count != 1)
            {
                settling = null;
                foreach (var (path, stamp) in changes)
                    baseline[path] = stamp;
                return null;
            }
            var (candidate, version) = changes[0];
            // Require the complete file to settle across two polls. Allow the
            // game to save or replace it at any moment; confirm the stamp again
            // after reading rather than locking the game out of its own save.
            if (settling != (candidate, version))
            {
                settling = (candidate, version);
                return null;
            }
            byte[] data = new byte[expectedLength];
            using (var stream = new FileStream(candidate, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length != data.Length)
                    return null;
                stream.ReadExactly(data);
            }
            if (ReadStamp(candidate) != version)
                return null;
            settling = null;
            baseline[candidate] = version;
            int fields = darkMoon ? 2090 : 1458;
            int blockFields = fields + (darkMoon ? 4 : 2);
            if (!DungeonPosition.TryDecode(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(fields)),
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(blockFields)),
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(blockFields + 2)), out var saved,
                darkMoon ? ScummVmLivePosition.DarkMoonLevelCount : DungeonPosition.LevelCount) || !SamePosition(saved, sampledPosition))
                return null;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFullPath(candidate).ToUpperInvariant()));
            hash.AppendData(SHA256.HashData(data));
            return new(Convert.ToHexString(hash.GetHashAndReset()), saved);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}

internal sealed partial class DosBoxEobSession
{
    private EobDosSaveObserver? classicSaveObserver;
    private Task<EobDosSaveObserver.Save?>? classicSaveRead;
    private long nextClassicSaveRead;

    internal bool HasClassicSaveObserver => classicSaveObserver != null;
    internal EobDosSaveObserver.Save? PollClassicSave(DungeonPosition position)
    {
        if (classicSaveObserver is not { } observer)
            return null;
        if (classicSaveRead is { IsCompleted: false })
            return null;
        var found = classicSaveRead is { IsCompletedSuccessfully: true } ? classicSaveRead.Result : null;
        classicSaveRead = null;

        long now = Environment.TickCount64;
        if (now >= nextClassicSaveRead)
        {
            nextClassicSaveRead = now + 250;
            classicSaveRead = Task.Run(() => observer.ReadNewSave(position));
        }
        return found;
    }
}

