#nullable enable
using System.IO;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;
namespace WhereAreWe.Wpf;

internal sealed class BookOneScummGameData
{
    internal string Executable { get; }
    internal string Target { get; }
    internal string? SaveFolder { get; }
    internal int? StartupSlot { get; }
    internal BookOnePublicSigns.Sign[] Signs { get; }
    private readonly byte[] maze;
    private readonly Dictionary<int, DungeonGeometry> previews = new();

    private BookOneScummGameData(string executable, byte[] maze, string target, string? saveFolder, int? startupSlot)
    {
        Executable = executable;
        this.maze = maze;
        Target = target;
        SaveFolder = saveFolder;
        StartupSlot = startupSlot;
        Signs = BookOnePublicSigns.Read(executable);
    }

    internal static BookOneScummGameData? Resolve(SafeProcessHandle handle, string target)
    {
        if (!LandsOfLoreScummVmLive.TryReadProcessArguments(handle, out string[] args)) return null;
        string baseFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScummVM");
        string config = Path.Combine(baseFolder, "scummvm.ini");
        string? explicitSave = null;
        int? slot = null;
        try
        {
            for (int i = 1; i < args.Length; i++)
            {
                string a = args[i];
                if (a is "-c" or "--config")
                {
                    if (++i >= args.Length) return null;
                    config = args[i];
                }
                else if (a.StartsWith("--config=", StringComparison.Ordinal)) config = a[9..];
                else if (a.StartsWith("-c", StringComparison.Ordinal)) config = a[2..];
                else if (a == "--savepath")
                {
                    if (++i >= args.Length) return null;
                    explicitSave = args[i];
                }
                else if (a.StartsWith("--savepath=", StringComparison.Ordinal)) explicitSave = a[11..];
                else if (a.StartsWith("--save-slot=", StringComparison.Ordinal) &&
                    int.TryParse(a.AsSpan(12), out int n) && n is >= 0 and <= 999)
                    slot = n;
                else if (a.StartsWith("-p", StringComparison.Ordinal) || a is "--path" || a.StartsWith("--path=", StringComparison.Ordinal))
                    return null;  // A path override is not the selected INI's game data.
            }
            if (!Path.IsPathFullyQualified(config) || !File.Exists(config) || new FileInfo(config).Length > 262144) return null;
            var section = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool active = false, matched = false, global = false;
            string? globalSave = null;
            foreach (string value in File.ReadLines(config))
            {
                string line = value.Trim();
                if (line.Length == 0 || line[0] is ';' or '#') continue;
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    active = line[1..^1].Equals(target, StringComparison.OrdinalIgnoreCase);
                    global = line[1..^1].Equals("scummvm", StringComparison.OrdinalIgnoreCase);
                    if (active && matched) return null;
                    matched |= active;
                }
                else if (line.IndexOf('=') is int split && split > 0)
                {
                    string key = line[..split].Trim(), val = line[(split + 1)..].Trim();
                    if (active && !section.TryAdd(key, val)) return null;
                    if (global && key.Equals("savepath", StringComparison.OrdinalIgnoreCase)) globalSave = val;
                }
            }
            if (section.GetValueOrDefault("gameid") is not ("mm1" or "mm1_enh") ||
                section.GetValueOrDefault("engineid") != "mm" ||
                section.GetValueOrDefault("path") is not { } path || !Path.IsPathFullyQualified(path)) return null;
            string executable = Path.Combine(path, "MM.EXE");
            if (BookOneDosItems.Read(executable).Length == 0) return null;
            var info = new FileInfo(Path.Combine(path, "MAZEDATA.DTA"));
            if (info.Length != BookOneDosMap.MapLimit * 512L) return null;
            byte[] maze = File.ReadAllBytes(info.FullName);
            string? saveFolder = explicitSave ?? section.GetValueOrDefault("savepath") ?? globalSave ?? Path.Combine(baseFolder, "Saved games");
            if (!Path.IsPathFullyQualified(saveFolder) ||
                explicitSave == null && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SCUMMVM_SAVE_PATH")))
                saveFolder = null;
            return maze.Length == BookOneDosMap.MapLimit * 512 ? new(executable, maze, target, saveFolder, slot) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    // Only the visited mask comes from the live engine for inactive maps.
    // Static geometry is a safe preview; it must not claim live door states.
    internal DungeonGeometry? Preview(int level)
    {
        if (previews.TryGetValue(level, out var saved)) return saved;
        if (level is < 1 or > BookOneDosMap.MapLimit) return null;
        var sample = new byte[BookOneDosMap.SnapshotSize];
        sample[0] = (byte)((level - 1) * 2);
        BookOneDosMap.Signature.CopyTo(sample, BookOneDosMap.Lead);
        sample[BookOneDosMap.Lead + 39] = 1;
        sample[BookOneDosMap.Lead + 164] = 0xc0;
        maze.AsSpan((level - 1) * 512, 512).CopyTo(sample.AsSpan(BookOneDosMap.Lead + 353));
        if (!BookOneDosMap.TryDecode(sample, out _, out var geometry, Signs)) return null;
        previews.Add(level, geometry);
        return geometry;
    }
}
