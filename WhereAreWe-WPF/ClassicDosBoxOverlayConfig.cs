#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.Wpf;

// Match installed original launch recipes, not just a generic DOSBox caption.
internal static class ClassicDosBoxOverlayConfig
{
    internal sealed record Match(string Title, string Path, DosBoxDisplaySession Session, long Started);
    internal sealed record Recipe(string Title, string Config, string? Startup, string Marker,
        string Guest, string? SteamEntry = null);
    internal static readonly Recipe[] Recipes =
    [
        new("Eye of the Beholder I", "dosbox_eob1.conf", "dosbox_eob1_single.conf", "goggame-1432575012.info", "START|EOB"),
        new("Eye of the Beholder II", "dosbox_eob2.conf", "dosbox_eob2_single.conf", "goggame-1432576039.info", "START|EOB2"),
        new("Eye of the Beholder III", "dosbox_eob3.conf", "dosbox_eob3_single.conf", "goggame-1432576327.info", "DOS4GW|AESOP"),
        new("Might and Magic I", "dosboxMM1.conf", "dosboxMM1_single.conf", "goggame-1207661203.info", "MM"),
        new("Might and Magic II", "dosboxMM2.conf", "dosboxMM2_single.conf", "goggame-1207661213.info", "MM2"),
        new("Might and Magic III", "dosboxMM3.conf", "dosboxMM3_single.conf", "goggame-1207661223.info", "MM3"),
        new("World of Xeen", "dosboxMM4-5.conf", "dosboxMM4-5_single.conf", "goggame-1207661233.info", "XEEN"),
        new("Schicksalsklinge", "dosboxDSA1.conf", null, @"DSA1\schick.bat", "INTRO|SCHICKM|BLADEM", @"DSA1\schick.bat"),
        new("Sternenschweif", "dosboxDSA2.conf", null, @"dsa2\schweif.exe", "SCHWEIF|STAR|STARTRA", @"dsa2\schweif.exe"),
        new("Schatten über Riva", "dosboxdsa3.conf", null, @"dsa3\riva.exe", "RIVA", @"dsa3\riva.exe"),
        new("Shadows over Riva", "dosboxrealms3.conf", null, "realms3.inst", "RIVA")
    ];

    internal static Match? Find()
    {
        Match? match = null;
        var processes = Process.GetProcessesByName("dosbox");
        using var self = Process.GetCurrentProcess();
        int session = self.SessionId;
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    if (process.SessionId != session || FromProcess(process) is not {} candidate) continue;
                    if (match != null) return null; // Never edit when multiple play sessions match.
                    match = candidate;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or
                    InvalidOperationException or Win32Exception or NotSupportedException) { }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        return match;
    }

    private static Match? FromProcess(Process process)
    {
        var window = process.MainWindowHandle;
        var caption = process.MainWindowTitle;
        if (window == IntPtr.Zero || !caption.StartsWith("DOSBox",StringComparison.OrdinalIgnoreCase) ||
            !Regex.IsMatch(caption, @"\bProgram:\s+[a-z0-9]+(?:\.(?:exe|com))?\s*$", RegexOptions.IgnoreCase) ||
            process.MainModule?.FileName is not string executable ||
            Path.GetDirectoryName(executable) is not string bin ||
            !LandsOfLoreScummVmLive.TryReadProcessArguments(process.SafeHandle, out var arguments)) return null;

        var recipe = Recipes.FirstOrDefault(r => Matches(r, arguments) &&
            Regex.IsMatch(caption, @"\bProgram:\s+(?:" + r.Guest + @")(?:\.(?:exe|com))?\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        if (recipe == null || !TryReadWorkingDirectory(process.SafeHandle, out var cwd) ||
            !Path.TrimEndingDirectorySeparator(cwd).Equals(bin, StringComparison.OrdinalIgnoreCase)) return null;
        string? root = recipe.Startup == null ? bin : Path.GetDirectoryName(bin);
        if (root == null || (recipe.Startup != null && !Path.GetFileName(bin).Equals("DOSBOX",StringComparison.OrdinalIgnoreCase)) ||
            !RegularPath(Path.Combine(root,recipe.Marker),root)) return null;
        var config = Path.Combine(root,recipe.Config);
        if (!RegularPath(config,root)) return null;
        if (recipe.Startup is string secondary)
        {
            var startup = Path.Combine(root,secondary);
            if (!RegularPath(startup,root) || new FileInfo(startup).Length is <=0 or >262144 ||
                Regex.IsMatch(File.ReadAllText(startup,Encoding.Latin1), @"(?im)^\s*\[sdl\]"))
                return null;
        }
        return new(recipe.Title, config, new(DosBoxDisplaySession.ObserveMode(window), process.Id, window),
            process.StartTime.ToUniversalTime().Ticks);
    }

    internal static bool Matches(Recipe recipe,IReadOnlyList<string> args)
    {
        bool Eq(int i,string value) => args[i].Equals(value,StringComparison.OrdinalIgnoreCase);
        if (recipe.Startup is string startup)
            return args.Count==8 && Eq(1,"-conf") && Eq(2,@"..\"+recipe.Config) &&
                Eq(3,"-conf") && Eq(4,@"..\"+startup) && Eq(5,"-noconsole") && Eq(6,"-c") && Eq(7,"exit");
        if (recipe.SteamEntry is string entry)
            return args.Count==5 && Eq(1,entry) && Eq(2,"-exit") && Eq(3,"-conf") && Eq(4,recipe.Config);
        return args.Count==6 && Eq(1,"-conf") && Eq(2,recipe.Config) && Eq(3,"-noconsole") && Eq(4,"-c") && Eq(5,"exit");
    }

    private static bool RegularPath(string file,string root)
    {
        if (!File.Exists(file) || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) return false;
        // The entire installation path must be regular (including intermediate game directories).
        for (string? path=Path.GetDirectoryName(file); path!=null; path=Path.GetDirectoryName(path))
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
        return Path.GetFullPath(file).StartsWith(Path.TrimEndingDirectorySeparator(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
    }

    // Match actual working directory before following relative -conf arguments.
    // DOSBox Classic is frequently 32-bit even when the Companion is 64-bit.
    internal static bool TryReadWorkingDirectory(SafeProcessHandle process,out string directory)
    {
        directory="";
        if (!Environment.Is64BitProcess || NtQueryInformationProcess(process,26,out nint wowPeb,(uint)IntPtr.Size,out _) != 0)
            return false;
        bool wow = wowPeb != 0;
        nint peb = wowPeb;
        if (!wow)
        {
            if (NtQueryInformationProcess(process,0,out ProcessBasicInformation basic,
                (uint)Marshal.SizeOf<ProcessBasicInformation>(),out _) != 0) return false;
            peb = basic.Peb;
        }
        if (peb == 0) return false;
        var ptr=new byte[wow ? 4 : 8];
        if (!Read(process,peb+(wow ? 0x10 : 0x20),ptr)) return false;
        nint parameters = wow ? (nint)BitConverter.ToUInt32(ptr) : (nint)BitConverter.ToInt64(ptr);
        if (parameters == 0) return false;
        var current=new byte[wow ? 8 : 16];
        if (!Read(process,parameters+(wow ? 0x24 : 0x38),current)) return false;
        int length = BitConverter.ToUInt16(current);
        nint start = wow ? (nint)BitConverter.ToUInt32(current,4) : (nint)BitConverter.ToInt64(current,8);
        if (length==0 || length>32766 || length>BitConverter.ToUInt16(current,2) || (length&1)!=0 || start==0) return false;
        var bytes=new byte[length];
        if (!Read(process,start,bytes)) return false;
        var value=Encoding.Unicode.GetString(bytes);
        if (value.Contains('\0') || !Path.IsPathFullyQualified(value)) return false;
        directory=Path.GetFullPath(value);
        return true;
    }

    private static bool Read(SafeProcessHandle process,nint address,byte[] buffer) =>
        ReadProcessMemory(process,address,buffer,(nuint)buffer.Length,out nuint read) && read==(nuint)buffer.Length;
    [StructLayout(LayoutKind.Sequential)] private struct ProcessBasicInformation
    { public nint Reserved, Peb, Reserved2, Reserved3, ProcessId, ParentProcessId; }
    [DllImport("ntdll.dll")] private static extern int NtQueryInformationProcess(SafeProcessHandle process,int code,
        out nint basic,uint bytes,out uint returned);
    [DllImport("ntdll.dll")] private static extern int NtQueryInformationProcess(SafeProcessHandle process,int code,
        out ProcessBasicInformation basic,uint bytes,out uint returned);
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(SafeProcessHandle process,nint address,
        [Out] byte[] buffer,nuint length,out nuint read);
}
