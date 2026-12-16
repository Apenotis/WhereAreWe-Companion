using System;
using System.IO;
using System.Diagnostics;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class App : Application
{
    public App() => ShutdownMode = ShutdownMode.OnMainWindowClose;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        int profile = Array.IndexOf(e.Args, "--profile-directory");
        if (profile >= 0)
        {
            // Isolated QA/portable profile: never mutate the default profile
            // or promote / restart into an installed update from here.
            if (profile + 1 >= e.Args.Length || !Path.IsPathFullyQualified(e.Args[profile + 1]))
            {
                Shutdown(2);
                return;
            }
            MainWindow = new MainWindow(Path.Combine(e.Args[profile + 1], "settings.json"), isolatedProfile: true,
                thorwalDebug: Array.IndexOf(e.Args, "--debug-thorwal") >= 0,
                enableFirstStart: Array.IndexOf(e.Args, "--skip-welcome") < 0);
            int overlay = Array.IndexOf(e.Args, "--dosbox-overlay");
            if (overlay >= 0)
            {
                if (overlay + 1 >= e.Args.Length || !int.TryParse(e.Args[overlay + 1], out int dosPid) ||
                    MainWindow is not MainWindow companion || !companion.StartDosboxOverlay(dosPid))
                {
                    Shutdown(3);
                    return;
                }
            }
            else
                MainWindow.Show();
            return;
        }

        if (CompanionBuild.IsLocalTest)
        {
            // A direct launch of a test executable must never use the public profile or updater.
            string testSettings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WhereAreWe.Wpf.Test", "settings.json");
            MainWindow = new MainWindow(testSettings, isolatedProfile: true, enableFirstStart: true);
            MainWindow.Show();
            return;
        }

        int wait = Array.IndexOf(e.Args, "--wait-for-mapper");
        if (wait >= 0 && wait + 1 < e.Args.Length && int.TryParse(e.Args[wait + 1], out int oldPid) &&
            oldPid > 0 && oldPid != Environment.ProcessId)
        {
            try
            {
                using var old = Process.GetProcessById(oldPid);
                if (old.ProcessName == "WhereAreWe.Wpf" && !old.WaitForExit(8000))
                {
                    Shutdown();
                    return;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }
        if (Array.IndexOf(e.Args, "--skip-installed-update") < 0 && MapperUpdates.FindInstalledUpdate() is { } update)
        {
            try
            {
                MapperUpdates.Launch(update);
                Shutdown();
                return;
            }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // A failed launch must never prevent the original portable app opening.
            }
        }
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        MapperUpdates.ConfirmSuccessfulStartup();
    }
}
