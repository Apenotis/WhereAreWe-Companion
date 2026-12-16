using System.IO;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.DosBoxDisplaySession;

internal static class DosBoxDisplayChecks
{
    internal static void Run()
    {
        var monitor = new NativeRect(0, 0, 3840, 2160);
        var secondary = new NativeRect(-1920, -180, 0, 900);
        Need(Classify(0x80000000, monitor, monitor) == DosBoxDisplayMode.Fullscreen);
        Need(Classify(0x00C00000, monitor, monitor) == DosBoxDisplayMode.Windowed);
        Need(Classify(0x00C00000, new(418, 418, 1058, 818), monitor) == DosBoxDisplayMode.Windowed);
        Need(Classify(0x80000000, new(500, 300, 1140, 700), monitor) == DosBoxDisplayMode.Windowed);
        Need(Classify(0x80000000, secondary, secondary) == DosBoxDisplayMode.Fullscreen);
        Need(Classify(0x80000000, new(-1919, -179, 0, 899), secondary) == DosBoxDisplayMode.Fullscreen);
        Need(Classify(0x80000000, new(-1920, -180, 0, 860), secondary) == DosBoxDisplayMode.Windowed);
        Need(Classify(0, new(0, 0, 0, 0), monitor) == DosBoxDisplayMode.Unknown);
        Need(Classify(0, secondary, monitor) == DosBoxDisplayMode.Unknown);
        CheckGogConfig();
        string[] gog = ["dosbox.exe", "-conf", @"..\dosboxLOL1.conf", "-conf",
            @"..\dosboxLOL1_single.conf", "-noconsole", "-c", "exit"];
        Need(LoreGogOverlayConfig.MatchesGogArguments(gog));
        Need(!LoreGogOverlayConfig.MatchesGogArguments([..gog,"-conf","extra.conf"]));
        gog[2] = "custom.conf";
        Need(!LoreGogOverlayConfig.MatchesGogArguments(gog));
        Console.WriteLine("PASS DOSBox display geometry, 1080p/4K config, backup, undo and external-edit protection");
    }

    private static void CheckGogConfig()
    {
        const string original="# Test ä\r\n[sdl]\r\nfullscreen=true\r\nwindowresolution=original\r\noutput=overlay\r\nautolock=true\r\n[autoexec]\r\nLOLCD.EXE\r\n";
        string path=Path.Combine(Path.GetTempPath(), $"wherearewe-config-{Guid.NewGuid():N}.conf");
        var encoding=System.Text.Encoding.Latin1;
        try
        {
            foreach (var (w,h) in new[]{(1920,1080),(3840,2160)})
            {
                File.WriteAllText(path,original,encoding);
                LoreGogOverlayConfig.Apply(path,w,h);
                var edited=File.ReadAllText(path,encoding);
                Need(edited.Contains($"windowresolution={w}x{h}\r\n") &&
                    edited.Contains("fullscreen=false\r\n") && edited.Contains("output=openglnb\r\n") &&
                    edited.EndsWith("[autoexec]\r\nLOLCD.EXE\r\n") && edited.StartsWith("# Test ä\r\n"));
                Need(LoreGogOverlayConfig.IsManaged(path));
                Need(File.ReadAllText(path+LoreGogOverlayConfig.BackupSuffix,encoding)==original);
                File.AppendAllText(path,"# user change\r\n",encoding);
                Need(!LoreGogOverlayConfig.IsManaged(path));
                try { LoreGogOverlayConfig.Restore(path); throw new InvalidOperationException("External edits must not be overwritten."); }
                catch (IOException) { }
                Need(File.ReadAllText(path,encoding).EndsWith("# user change\r\n"));
                File.WriteAllText(path,edited,encoding);
                LoreGogOverlayConfig.Restore(path);
                Need(File.ReadAllText(path,encoding)==original);
                Need(!File.Exists(path+LoreGogOverlayConfig.BackupSuffix));
            }
            Need(LoreGogOverlayConfig.Render(original.Replace("fullscreen=true","fullscreen=true\nfullscreen=false"),1920,1080)==null);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path+LoreGogOverlayConfig.BackupSuffix);
        }
    }

    // Accept only copied QA files below the system temporary directory.
    internal static void VerifyConfigFixture(string operation, string fixture, int width, int height)
    {
        string directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fixture));
        string temp = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        if (!directory.StartsWith(temp + Path.DirectorySeparatorChar + "wa-dosbox-matrix-", StringComparison.OrdinalIgnoreCase))
            throw new IOException("The matrix only accepts temporary test copies.");
        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Redirected fixtures are not allowed.");
        var path = Directory.GetFiles(directory, "dosbox*.conf").Single(p =>
            !p.EndsWith("_single.conf", StringComparison.OrdinalIgnoreCase) &&
            !p.EndsWith("_settings.conf", StringComparison.OrdinalIgnoreCase));
        if (operation == "apply")
        {
            Need(LoreGogOverlayConfig.CanApply(path));
            var original = File.ReadAllBytes(path);
            LoreGogOverlayConfig.Apply(path, width, height);
            Need(LoreGogOverlayConfig.IsManaged(path));
            Need(File.ReadAllBytes(path + LoreGogOverlayConfig.BackupSuffix).SequenceEqual(original));
            Need(!LoreGogOverlayConfig.CanApply(path));
        }
        else if (operation == "restore")
        {
            var original = File.ReadAllBytes(path + LoreGogOverlayConfig.BackupSuffix);
            LoreGogOverlayConfig.Restore(path);
            Need(File.ReadAllBytes(path).SequenceEqual(original));
            Need(!File.Exists(path + LoreGogOverlayConfig.BackupSuffix));
        }
        else throw new ArgumentOutOfRangeException(nameof(operation));
    }

    internal static void Observe()
    {
        var state = FindLandsOfLore();
        Console.WriteLine($"{state.Mode} PID={state.ProcessId} HWND={state.Window}");
    }

    private static void Need(bool condition)
    {
        if (!condition) throw new InvalidOperationException("DOSBox display was misclassified.");
    }
}
