#nullable enable
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private DosBoxDisplaySession loreConfigSession;
    private IntPtr consideredLoreFrame;
    private string? loreOverlayConfigPath;
    private bool loreOverlayConfigured;
    private bool loreOverlayConfigConflict;
    private int loreOverlayRestartProcessId;
    private string? loreOverlayRestartPath;

    private void ObserveLoreOverlayConfig(DosBoxDisplaySession session)
    {
        bool changed = !SameLoreSession(session, loreConfigSession);
        loreConfigSession = session;
        if (changed)
        {
            loreOverlayConfigPath = LoreGogOverlayConfig.ForDetectedSession(session);
            if (session.ProcessId > 0 && (session.ProcessId != loreOverlayRestartProcessId ||
                (loreOverlayConfigPath != null && loreOverlayConfigPath != loreOverlayRestartPath)))
            {
                loreOverlayRestartProcessId = 0;
                loreOverlayRestartPath = null;
            }
            RefreshLoreOverlayConfigState();
            consideredLoreFrame = IntPtr.Zero;
        }
        if (!loreOverlayConfigured || LoreOverlayRestartPending || session.Mode != DosBoxDisplayMode.Windowed ||
            session.Window == IntPtr.Zero) return;
        // DOSBox may restore its frame when switching from the title into a saved game.
        if (session.Window == consideredLoreFrame && IsOverlayWindowFullscreen(session.Window)) return;
        // Only the opted-in, already large OpenGL window is framed, never a small
        // software-rendered surface or exclusive fullscreen. No activation.
        if (TryReadLoreMonitor(session.Window, out var monitor) && GetClientRect(session.Window, out var clip))
        {
            int w=clip.Right-clip.Left,h=clip.Bottom-clip.Top;
            int mw=monitor.Bounds.Right-monitor.Bounds.Left,mh=monitor.Bounds.Bottom-monitor.Bounds.Top;
            if (w < 640 || h < 400 || w > mw || h > mh || (w < mw*.8 && h < mh*.8)) return;
            if (SetLoreFrame(session, monitor.Bounds, w, h)) consideredLoreFrame=session.Window;
        }
    }

    private void RefreshLoreOverlayConfigState()
    {
        loreOverlayConfigured = loreOverlayConfigConflict = false;
        if (loreOverlayConfigPath is { } path)
        {
            try
            {
                loreOverlayConfigured = LoreGogOverlayConfig.IsManaged(path);
                loreOverlayConfigConflict = !loreOverlayConfigured && !LoreGogOverlayConfig.CanApply(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { loreOverlayConfigConflict = true; }
        }
        UpdateLoreOverlayConfigButton();
    }

    internal static bool SameLoreSession(DosBoxDisplaySession left, DosBoxDisplaySession right) =>
        left.ProcessId == right.ProcessId && left.Window == right.Window;

    private bool LoreOverlayRestartPending =>
        loreOverlayRestartProcessId > 0 && loreConfigSession.ProcessId == loreOverlayRestartProcessId &&
        loreOverlayConfigPath == loreOverlayRestartPath;

    private void UpdateLoreOverlayConfigButton()
    {
        if (loreOverlayConfigPath == null && additionalDosBoxOverlay is {} extra)
        {
            UpdateAdditionalDosBoxConfigButton(extra);
            return;
        }
        LoreOverlayConfigPanel.Visibility = loreOverlayConfigPath == null ? Visibility.Collapsed : Visibility.Visible;
        LoreOverlayConfigHeading.Text = Ui("Lands of Lore (GOG · DOSBox)", "Lands of Lore (GOG · DOSBox)");
        LoreOverlayConfigHint.Text = loreOverlayConfigConflict
            ? Ui("Die Anzeige-Konfiguration kann nicht sicher geändert werden. Eine vorhandene Sicherung bleibt erhalten.",
                 "The display configuration cannot be changed safely. Any existing backup is kept.")
            : LoreOverlayRestartPending
                ? Ui("Änderung gespeichert. Speichere und beende das Spiel, dann starte es über denselben GOG-Link neu.",
                     "Change saved. Save and exit the game, then restart it using the same GOG shortcut.")
                : loreOverlayConfigured
                    ? Ui("Für das Overlay eingerichtet: großes, randloses Spielfenster. Du kannst die vorherige Anzeige hier wiederherstellen.",
                         "Set up for the overlay: a large, borderless game window. You can restore the previous display settings here.")
                    : Ui("Exklusives Vollbild kann das Overlay verdecken. Der Companion kann dieses Spiel auf ein großes, randloses Fenster umstellen. Die alte Einstellung wird gesichert. Danach das Spiel einmal neu starten.",
                         "Exclusive fullscreen can hide the overlay. Companion can switch this game to a large, borderless window. The previous settings are backed up. Restart the game once after setup.");
        LoreOverlayConfigButton.IsEnabled = !loreOverlayConfigConflict;
        LoreOverlayConfigButton.Content = loreOverlayConfigured
            ? Ui("GOG-Anzeige wiederherstellen", "Restore GOG display settings")
            : Ui("DOSBox für Overlay einrichten", "Set up DOSBox for overlay");
        LoreOverlayConfigButton.ToolTip = loreOverlayConfigConflict
            ? Ui("Die Konfiguration wird nicht überschrieben.",
                 "The configuration will not be overwritten.")
            : Ui("Wirkt erst nach erneutem Start über GOG. Spielstände werden nicht verändert.",
                 "Takes effect the next time you start via GOG. Does not change saves.");
    }

    private void ConfigureLoreOverlay(object sender, RoutedEventArgs e)
    {
        if (loreOverlayConfigPath == null)
        {
            ConfigureAdditionalDosBoxOverlay();
            return;
        }
        var session = DosBoxDisplaySession.FindLandsOfLore();
        var path = LoreGogOverlayConfig.ForDetectedSession(session);
        if (path == null || path != loreOverlayConfigPath || !SameLoreSession(session, loreConfigSession)) return;
        RefreshLoreOverlayConfigState();
        if (loreOverlayConfigConflict) return;
        bool restore = loreOverlayConfigured;
        LoreOverlayMonitor monitor = default;
        if (!restore && !TryReadLoreMonitor(session.Window, out monitor)) return;
        var info = restore
            ? Ui("Ursprüngliche DOSBox-Anzeige wiederherstellen? Die Änderung greift beim nächsten normalen GOG-Start.",
                "Restore the original DOSBox display? This takes effect at the next normal GOG launch.")
            : Ui("Die DOSBox-Konfiguration von Lands of Lore wird gesichert und für ein großes Spielfenster angepasst. Speichere und beende das Spiel danach und starte es wie gewohnt über GOG.",
                "The Lands of Lore DOSBox configuration will be backed up and adjusted for a large game window. Then save and exit the game and start it again through GOG as usual.");
        if (MessageBox.Show(this, info, "Lands of Lore", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        try
        {
            // Check the same, unique game is still running after confirmation.
            var current = DosBoxDisplaySession.FindLandsOfLore();
            if (!SameLoreSession(current, session) || LoreGogOverlayConfig.ForDetectedSession(current) != path)
            {
                MessageBox.Show(this, Ui("Die erkannte Spielsitzung hat sich geändert. Es wurde nichts gespeichert.",
                    "The detected game session has changed. Nothing was saved."), "Lands of Lore");
                return;
            }
            if (restore) LoreGogOverlayConfig.Restore(path);
            else
            {
                LoreGogOverlayConfig.Apply(path, monitor.Bounds.Right-monitor.Bounds.Left, monitor.Bounds.Bottom-monitor.Bounds.Top);
                consideredLoreFrame = session.Window; // Only the next session should adopt the new setup.
            }
            loreOverlayRestartProcessId = session.ProcessId;
            loreOverlayRestartPath = path;
            RefreshLoreOverlayConfigState();
            WriteOverlayTrace(restore ? "GOG_CONFIG_RESTORED" : "GOG_CONFIG_APPLIED");
            MessageBox.Show(this, Ui("Gespeichert. Wirkt beim nächsten Start über deinen normalen GOG-Link.",
                "Saved. Takes effect the next time you start using your normal GOG shortcut."), "Lands of Lore");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
        {
            MessageBox.Show(this, Ui("Die Konfiguration konnte nicht sicher geändert werden. Vorhandene Sicherungen bleiben erhalten.",
                "The configuration could not be safely changed. Existing backups are kept."), "Lands of Lore");
        }
        finally { RefreshLoreOverlayConfigState(); }
    }

    private static bool SetLoreFrame(DosBoxDisplaySession session, OverlayClientRect monitor, int w, int h)
    {
        IntPtr hwnd=session.Window;
        if (IsIconic(hwnd) || GetWindowThreadProcessId(hwnd,out uint owner)==0 || owner!=(uint)session.ProcessId) return false;
        const int styleIndex=-16, frameMask=0xCF0000;
        const uint noActivateNoZOrderFrameChanged=0x0034;
        int previous=GetLoreWindowStyle(hwnd,styleIndex);
        int borderless = (previous&~frameMask)|int.MinValue;
        bool changedStyle = previous != borderless;
        if (previous == 0 || (changedStyle && SetLoreWindowStyle(hwnd,styleIndex,borderless)==0)) return false;
        if (SetWindowPos(hwnd,IntPtr.Zero,monitor.Left+(monitor.Right-monitor.Left-w)/2,
             monitor.Top+(monitor.Bottom-monitor.Top-h)/2,w,h,noActivateNoZOrderFrameChanged)) return true;
        if (changedStyle) _=SetLoreWindowStyle(hwnd,styleIndex,previous);
        _=SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,noActivateNoZOrderFrameChanged|3);
        return false;
    }

    [StructLayout(LayoutKind.Sequential)] private struct LoreOverlayMonitor
    { public uint Size; public OverlayClientRect Bounds, Work; public uint Flags; }
    private static bool TryReadLoreMonitor(IntPtr wnd, out LoreOverlayMonitor info)
    {
        info=new() { Size=(uint)Marshal.SizeOf<LoreOverlayMonitor>() };
        var monitor=MonitorForLoreWindow(wnd,2);
        return monitor!=IntPtr.Zero && ReadLoreOverlayMonitor(monitor,ref info);
    }
    [DllImport("user32.dll",EntryPoint="MonitorFromWindow")] private static extern IntPtr MonitorForLoreWindow(IntPtr wnd,uint flags);
    [DllImport("user32.dll",EntryPoint="GetMonitorInfoW")] private static extern bool ReadLoreOverlayMonitor(IntPtr monitor,ref LoreOverlayMonitor info);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] private static extern int GetLoreWindowStyle(IntPtr wnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] private static extern int SetLoreWindowStyle(IntPtr wnd,int index,int style);
}
