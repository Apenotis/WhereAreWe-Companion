#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace WhereAreWe.Wpf;

internal static class LoreGogOverlayConfig
{
    internal const string ConfigName = "dosboxLOL1.conf";
    private const string StartupName = "dosboxLOL1_single.conf";
    internal const string BackupSuffix = ".wherearewe-overlay.bak";
    private const string Marker = "# WhereAreWe overlay: ";

    internal static string? ForDetectedSession(DosBoxDisplaySession session)
    {
        if (session.ProcessId <= 0 || !LandsOfLoreDosBoxLive.HasCaption(session.Window)) return null;
        try
        {
            using var p = Process.GetProcessById(session.ProcessId);
            if (p.MainWindowHandle != session.Window || !string.Equals(p.ProcessName, "dosbox", StringComparison.OrdinalIgnoreCase) ||
                p.MainModule?.FileName is not string executable ||
                !LandsOfLoreScummVmLive.TryReadProcessArguments(p.SafeHandle, out var arguments) ||
                !MatchesGogArguments(arguments)) return null;
            var bin = Path.GetDirectoryName(executable);
            if (!string.Equals(Path.GetFileName(bin), "DOSBOX", StringComparison.OrdinalIgnoreCase) ||
                Path.GetDirectoryName(bin) is not string root) return null;
            var config = Path.Combine(root, ConfigName);
            var startup = Path.Combine(root, StartupName);
            if (!RegularFile(config) || !RegularFile(startup) ||
                !RegularFile(Path.Combine(root, "goggame-1207662513.info")) ||
                !RegularFile(Path.Combine(root, "LOLCD.EXE"))) return null;
            // Do not assume precedence if a customized second config also sets SDL options.
            return Regex.IsMatch(Read(startup), @"(?im)^\s*\[sdl\]") ? null : config;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or
            InvalidOperationException or Win32Exception) { return null; }
    }

    // The executable alone does not identify which configuration a custom
    // launcher actually used. Do not edit the installed GOG recipe in that case.
    internal static bool MatchesGogArguments(IReadOnlyList<string> args) =>
        args.Count == 8 &&
        EqualsArg(args, 1, "-conf") && EqualsArg(args, 2, @"..\"+ConfigName) &&
        EqualsArg(args, 3, "-conf") && EqualsArg(args, 4, @"..\"+StartupName) &&
        EqualsArg(args, 5, "-noconsole") && EqualsArg(args, 6, "-c") && EqualsArg(args, 7, "exit");

    private static bool EqualsArg(IReadOnlyList<string> args, int index, string expected) =>
        args[index].Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static bool RegularFile(string path) => File.Exists(path) &&
        (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
    private static string Read(string path)
    {
        if (!RegularFile(path) || new FileInfo(path).Length is <=0 or >262144) throw new IOException("Unexpected configuration.");
        var bytes = File.ReadAllBytes(path);
        if (bytes.Contains((byte)0)) throw new IOException("Unsupported configuration format.");
        // Preserve the original bytes, comments, newline style and game settings.
        return Encoding.Latin1.GetString(bytes);
    }

    internal static string? Render(string original, int width, int height)
    {
        if (width is <640 or >8192 || height is <400 or >8192 || original.Contains(Marker, StringComparison.Ordinal))
            return null;
        var sections = Regex.Matches(original, @"(?im)^[ \t]*\[[^\r\n\]]+\][^\r\n]*");
        int idx = -1;
        for (int i=0; i<sections.Count; i++)
            if (Regex.IsMatch(sections[i].Value, @"(?i)^\s*\[sdl\]\s*(?:[#;].*)?$"))
            {
                if (idx >= 0) return null;
                idx = i;
            }
        if (idx < 0) return null;
        int start = sections[idx].Index+sections[idx].Length;
        int end = idx+1 < sections.Count ? sections[idx+1].Index : original.Length;
        var body = original[start..end];
        var size = FormattableString.Invariant($"{width}x{height}");
        foreach (var (key, value) in new[] {("fullscreen","false"), ("windowresolution",size), ("output","openglnb"), ("autolock","false")})
        {
            var line = new Regex(@"(?im)^([ \t]*"+key+@"[ \t]*=[ \t]*)[^#;\r\n]+?([ \t]*(?:[#;][^\r\n]*)?)(?=\r?$)");
            if (line.Matches(body).Count != 1) return null;
            body = line.Replace(body, m => m.Groups[1].Value+value+m.Groups[2].Value);
        }
        var eol = original.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        return original[..start]+eol+Marker+size+body+original[end..];
    }

    internal static bool CanApply(string path) =>
        !File.Exists(path+BackupSuffix) && Render(Read(path), 1920, 1080) != null;

    internal static bool IsManaged(string path)
    {
        if (!RegularFile(path+BackupSuffix)) return false;
        var active = Read(path);
        var m = Regex.Match(active, @"(?m)^"+Regex.Escape(Marker)+@"(\d{3,4})x(\d{3,4})\r?$");
        return m.Success && int.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, out int x) &&
            int.TryParse(m.Groups[2].Value, CultureInfo.InvariantCulture, out int y) &&
            Render(Read(path+BackupSuffix), x, y) == active;
    }

    internal static void Apply(string path, int width, int height)
    {
        var original=Read(path);
        var updated=Render(original,width,height) ?? throw new IOException("Unsupported DOSBox configuration.");
        var backup=path+BackupSuffix;
        if (File.Exists(backup)) throw new IOException("A backup already exists.");
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using (var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                stream.Write(Encoding.Latin1.GetBytes(updated));
            if (Read(path)!=original || File.Exists(backup)) throw new IOException("Configuration changed.");
            File.Replace(temp,path,backup);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    internal static void Restore(string path)
    {
        if (!IsManaged(path)) throw new IOException("Configuration has changes outside Companion.");
        File.Replace(path+BackupSuffix,path,null);
    }
}
