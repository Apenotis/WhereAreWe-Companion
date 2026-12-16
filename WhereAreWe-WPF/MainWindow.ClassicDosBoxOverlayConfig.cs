#nullable enable
using System.ComponentModel;
using System.IO;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private ClassicDosBoxOverlayConfig.Match? additionalDosBoxOverlay;
    private ClassicDosBoxOverlayConfig.Match? additionalDosBoxRestart;
    private IntPtr additionalDosBoxFramed;
    private bool additionalDosBoxManaged, additionalDosBoxConflict;
    private long nextAdditionalDosBoxOverlayPoll;
    private (long Active,long Backup) additionalDosBoxConfigStamp;

    private void PollAdditionalDosBoxOverlayConfig()
    {
        if (Environment.TickCount64 < nextAdditionalDosBoxOverlayPoll) return;
        nextAdditionalDosBoxOverlayPoll=Environment.TickCount64+750;
        // An existing Lands of Lore profile takes priority, and changes still require explicit user input.
        var next=ClassicDosBoxOverlayConfig.Find();
        bool changed=!SameAdditionalDosBox(next,additionalDosBoxOverlay);
        additionalDosBoxOverlay=next;
        if (changed)
        {
            additionalDosBoxFramed=IntPtr.Zero;
            if (next != null && !SameAdditionalDosBox(next,additionalDosBoxRestart)) additionalDosBoxRestart=null;
        }
        var stamp=AdditionalDosBoxStamp(next?.Path);
        if (changed || stamp != additionalDosBoxConfigStamp)
        {
            RefreshAdditionalDosBoxState();
            UpdateLoreOverlayConfigButton();
        }
        if (next == null || !additionalDosBoxManaged || AdditionalDosBoxRestartPending ||
            next.Session.Mode != DosBoxDisplayMode.Windowed || next.Session.Window == IntPtr.Zero) return;
        var window=next.Session.Window;
        if (window==additionalDosBoxFramed && IsOverlayWindowFullscreen(window)) return;
        if (TryReadLoreMonitor(window,out var monitor) && GetClientRect(window,out var client))
        {
            int w=client.Right-client.Left,h=client.Bottom-client.Top;
            int mw=monitor.Bounds.Right-monitor.Bounds.Left,mh=monitor.Bounds.Bottom-monitor.Bounds.Top;
            if (w<640 || h<400 || w>mw || h>mh || (w<mw*.8 && h<mh*.8)) return;
            if (SetLoreFrame(next.Session,monitor.Bounds,w,h)) additionalDosBoxFramed=window;
        }
    }

    private static bool SameAdditionalDosBox(ClassicDosBoxOverlayConfig.Match? a,ClassicDosBoxOverlayConfig.Match? b) =>
        a==null ? b==null : b!=null && a.Session.ProcessId==b.Session.ProcessId &&
        a.Session.Window==b.Session.Window && a.Started==b.Started &&
        a.Path.Equals(b.Path,StringComparison.OrdinalIgnoreCase);

    private bool AdditionalDosBoxRestartPending => additionalDosBoxOverlay is {} session &&
        (SameAdditionalDosBox(session,additionalDosBoxRestart) ||
         additionalDosBoxManaged && session.Started < additionalDosBoxConfigStamp.Active);

    private bool IsAdditionalDosBoxOverlayReady(IntPtr window) =>
        window!=IntPtr.Zero && additionalDosBoxOverlay is {} current &&
        additionalDosBoxManaged && !AdditionalDosBoxRestartPending &&
        current.Session.Window==window && additionalDosBoxFramed==window &&
        GetWindowThreadProcessId(window,out uint pid)!=0 && pid==(uint)current.Session.ProcessId &&
        IsOverlayWindowFullscreen(window);

    private static (long Active,long Backup) AdditionalDosBoxStamp(string? path)
    {
        if (path==null) return default;
        try
        {
            return (File.GetLastWriteTimeUtc(path).Ticks, File.GetLastWriteTimeUtc(path+LoreGogOverlayConfig.BackupSuffix).Ticks);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return default; }
    }

    private void RefreshAdditionalDosBoxState()
    {
        additionalDosBoxManaged=additionalDosBoxConflict=false;
        var path=additionalDosBoxOverlay?.Path;
        additionalDosBoxConfigStamp=AdditionalDosBoxStamp(path);
        if (path==null) return;
        try
        {
            additionalDosBoxManaged=LoreGogOverlayConfig.IsManaged(path);
            additionalDosBoxConflict=!additionalDosBoxManaged && !LoreGogOverlayConfig.CanApply(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { additionalDosBoxConflict=true; }
    }

    private void UpdateAdditionalDosBoxConfigButton(ClassicDosBoxOverlayConfig.Match match)
    {
        LoreOverlayConfigPanel.Visibility=Visibility.Visible;
        LoreOverlayConfigHeading.Text=match.Title+" (DOSBox)";
        LoreOverlayConfigHint.Text=additionalDosBoxConflict
            ? Ui("Die Anzeige-Konfiguration kann nicht sicher geändert werden. Eine vorhandene Sicherung bleibt erhalten.",
                "The display configuration cannot be changed safely. Any existing backup is kept.")
            : AdditionalDosBoxRestartPending
                ? Ui("Änderung gespeichert. Beende das Spiel und starte es wie gewohnt neu.",
                    "Change saved. Exit the game and restart it the usual way.")
                : additionalDosBoxManaged
                    ? Ui("Für das Overlay eingerichtet: großes, randloses Spielfenster. Du kannst die vorige Anzeige wiederherstellen.",
                        "Set up for the overlay: large, borderless game window. You can restore the previous display settings.")
                    : Ui("Exklusives Vollbild kann das Overlay verdecken. Der Companion sichert die Anzeige-Konfiguration und stellt sie für ein großes Spielfenster um.",
                        "Exclusive fullscreen can hide the overlay. Companion can back up and adjust the display configuration for a large game window.");
        LoreOverlayConfigButton.IsEnabled=!additionalDosBoxConflict;
        LoreOverlayConfigButton.Content=additionalDosBoxManaged
            ? Ui("DOSBox-Anzeige wiederherstellen","Restore DOSBox display settings")
            : Ui("DOSBox für Overlay einrichten","Set up DOSBox for overlay");
        LoreOverlayConfigButton.ToolTip=Ui("Wirkt erst nach erneutem Start über deine normale Verknüpfung.",
            "Takes effect the next time you start through your usual shortcut.");
    }

    private void ConfigureAdditionalDosBoxOverlay()
    {
        var match=additionalDosBoxOverlay;
        if (match==null || !SameAdditionalDosBox(match,ClassicDosBoxOverlayConfig.Find())) return;
        RefreshAdditionalDosBoxState();
        if (additionalDosBoxConflict) return;
        bool restore=additionalDosBoxManaged;
        LoreOverlayMonitor monitor=default;
        if (!restore && !TryReadLoreMonitor(match.Session.Window,out monitor)) return;
        var message=restore
            ? Ui("Vorherige DOSBox-Anzeige wiederherstellen? Wirkt beim nächsten normalen Spielstart.",
                "Restore the previous DOSBox display settings? Takes effect at the next normal launch.")
            : Ui("DOSBox-Anzeige sichern und für das Overlay vorbereiten? Danach bitte das Spiel wie gewohnt neu starten.",
                "Back up the DOSBox display settings and prepare the overlay? Then restart the game the usual way.");
        if (MessageBox.Show(this,message,match.Title,MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)
            return;
        try
        {
            if (!SameAdditionalDosBox(match,ClassicDosBoxOverlayConfig.Find())) return;
            if (restore) LoreGogOverlayConfig.Restore(match.Path);
            else LoreGogOverlayConfig.Apply(match.Path,monitor.Bounds.Right-monitor.Bounds.Left,
                monitor.Bounds.Bottom-monitor.Bounds.Top);
            additionalDosBoxFramed=IntPtr.Zero;
            additionalDosBoxRestart=match;
            WriteOverlayTrace(restore ? "DOS_CONFIG_RESTORED "+match.Title : "DOS_CONFIG_APPLIED "+match.Title);
            MessageBox.Show(this,Ui("Gespeichert. Wirkt beim nächsten normalen Spielstart.",
                "Saved. Takes effect at the next normal launch."),match.Title);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
        {
            MessageBox.Show(this,Ui("Die Anzeige-Konfiguration konnte nicht sicher geändert werden.",
                "The display configuration could not be changed safely."),match.Title);
        }
        finally
        {
            RefreshAdditionalDosBoxState();
            UpdateLoreOverlayConfigButton();
        }
    }
}
