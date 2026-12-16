#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private Process? overlayTarget;
    private string? overlayGameRoot;
    private DateTime overlayNextConnect;
    private bool overlayFitted;
    private OverlayRect? overlayBounds;
    private string? overlayTrace;

    internal bool StartDosboxOverlay(int pid)
    {
        if (pid <= 0) return false;
        Process? process = null;
        try
        {
            process = Process.GetProcessById(pid);
            if (!string.Equals(process.ProcessName, "dosbox", StringComparison.OrdinalIgnoreCase) ||
                process.SessionId != Process.GetCurrentProcess().SessionId ||
                process.MainModule?.FileName is not string executable)
                return false;
            string? parent = Path.GetDirectoryName(Path.GetDirectoryName(executable));
            if (!LandsOfLoreSave.HasData(parent)) return false;
            overlayGameRoot = parent;
            overlayTarget = process;
            process = null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        { return false; }
        finally { process?.Dispose(); }

        overlayTrace = Environment.GetCommandLineArgs().Contains("--overlay-trace", StringComparer.Ordinal)
            ? Path.Combine(Path.GetDirectoryName(preferencesPath)!, "overlay.log") : null;
        Closed += (_, _) => overlayTarget?.Dispose();
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.None;
        MinHeight = 200;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Overview.UseOverlayStartScale = true;
        // Creating the HWND also registers the hotkey. Start the existing polling timer
        // without briefly showing a window or taking focus from the game.
        new WindowInteropHelper(this).EnsureHandle();
        RegisterMapHotkey();
        if (!hotkeyRegistered)
        {
            WriteOverlayTrace("HOTKEY_UNAVAILABLE");
            return false;
        }
        Refresh();
        timer.Start();
        WriteOverlayTrace("READY");
        return true;
    }

    private void PollDosboxOverlay()
    {
        if (overlayTarget == null) return;
        try
        {
            if (overlayTarget.HasExited)
            {
                WriteOverlayTrace("TARGET_EXITED");
                Close();
                return;
            }
        }
        catch (InvalidOperationException) { Close(); return; }

        IntPtr game = OverlayGameWindow();
        if (IsVisible)
        {
            var active = GetForegroundWindow();
            _ = GetWindowThreadProcessId(active, out uint activePid);
            if (game == IntPtr.Zero || IsIconic(game) ||
                (active != game && activePid != (uint)Environment.ProcessId) ||
                !PositionDosboxOverlay(game))
                HideDosboxOverlay(game, returnFocus: false);
        }
        if (loreLiveMode)
        {
            if (!IsGrimrockViewBusy) PollLandsOfLore();
            return;
        }
        if (game == IntPtr.Zero || DateTime.UtcNow < overlayNextConnect) return;
        overlayNextConnect = DateTime.UtcNow.AddSeconds(1);
        // Bind to the launcher-selected DOSBox instance, never to another running game.
        LandsOfLoreDosBoxLive? found = null;
        try
        {
            string root = overlayGameRoot!;
            found = LandsOfLoreDosBoxLive.Connect(root, overlayTarget.Id);
            if (found != null && found.TryRead(out var first) && first is not null)
            {
                var features = LandsOfLoreSave.LoadFeatures(root, first.Area);
                StartLandsOfLoreLive(new LoreCandidate(root, first, features, null, found));
                found = null;
                WriteOverlayTrace("LIVE");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException or Win32Exception or InvalidOperationException)
        { /* Wait for the next eligible frame. */ }
        finally { found?.Dispose(); }
    }

    private IntPtr OverlayGameWindow()
    {
        try
        {
            if (overlayTarget == null || overlayTarget.HasExited) return IntPtr.Zero;
            overlayTarget.Refresh();
            IntPtr hwnd = overlayTarget.MainWindowHandle;
            _ = GetWindowThreadProcessId(hwnd, out uint pid);
            return pid == (uint)overlayTarget.Id && LandsOfLoreDosBoxLive.HasCaption(hwnd) ? hwnd : IntPtr.Zero;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { return IntPtr.Zero; }
    }

    private void ToggleDosboxOverlay()
    {
        IntPtr game = OverlayGameWindow();
        IntPtr active = GetForegroundWindow();
        if (IsVisible)
        {
            // Do not hide a modal Companion dialog or take focus from an unrelated app.
            if (active == windowSource?.Handle || active == game)
                HideDosboxOverlay(game, returnFocus: true);
            return;
        }
        if (!loreLiveMode || game == IntPtr.Zero || active != game || IsIconic(game) ||
            !PositionDosboxOverlay(game))
            return;

        ShowOverlayControls();
        Show();
        // WPF can reapply its saved DIP size during the first Show or a DPI transition.
        // Match the native client bounds again after layout, and verify on subsequent ticks.
        if (!PositionDosboxOverlay(game))
        {
            HideDosboxOverlay(game, returnFocus: true);
            return;
        }
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (!IsVisible || !PositionDosboxOverlay(game)) return;
            _ = GetWindowRect(windowSource!.Handle, out var actual);
            WriteOverlayTrace($"OPEN area={loreLast?.Area} tile={loreLast?.Party} hwnd={windowSource.Handle} expected={overlayBounds} actual={actual.Left},{actual.Top},{actual.Right-actual.Left},{actual.Bottom-actual.Top}");
        }));
        // Direct consequence of a registered user shortcut; never activate on the polling timer.
        _ = SetForegroundWindow(windowSource!.Handle);
        _ = Activate();
        if (GetForegroundWindow() != windowSource.Handle)
        {
            HideDosboxOverlay(game, returnFocus: false);
            return;
        }
        if (!overlayFitted)
        {
            overlayFitted = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (IsVisible) Overview.Fit(); }));
        }
    }

    private void ShowOverlayControls()
    {
        OverlayControlHint.Visibility = settings.OverlayControlsSeen ? Visibility.Collapsed : Visibility.Visible;
        string shortcut = (overlayTarget != null ? OverlayShortcut.Default : CurrentOverlayShortcut).Label(settings.EnglishUi);
        OverlayHintText.Text = Ui($"Mausrad: zoomen   ·   Rechtsklick aufs Kartenfeld: Notiz   ·   {shortcut}: zurück zum Spiel",
                                 $"Mouse wheel: zoom   ·   Right-click an explored tile: note   ·   {shortcut}: back to the game");
        OverlayHintDone.Content = Ui("Verstanden", "Got it");
    }

    private void DismissOverlayControls(object sender, RoutedEventArgs e)
    {
        settings.OverlayControlsSeen = true;
        OverlayControlHint.Visibility = Visibility.Collapsed;
        Persist();
    }

    private void HideDosboxOverlay(IntPtr game, bool returnFocus)
    {
        if (returnFocus && game != IntPtr.Zero && !IsIconic(game))
            _ = SetForegroundWindow(game);
        Hide();
        if (returnFocus && game != IntPtr.Zero)
        {
            // Windows restores the previous foreground window on Hide; retry only
            // if the Companion, not an unrelated program, still holds focus.
            var foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == windowSource?.Handle)
                _ = SetForegroundWindow(game);
            WriteOverlayTrace(GetForegroundWindow() == game ? "CLOSE_FOCUS_GAME" : "CLOSE_FOCUS_OTHER");
        }
        else WriteOverlayTrace("CLOSE_INACTIVE");
    }

    private bool PositionDosboxOverlay(IntPtr game)
    {
        return windowSource != null && TryReadOverlayBounds(game, out var bounds) &&
            (MatchesOverlayBounds(bounds) || ApplyOverlayBounds(bounds));
    }

    private static bool TryReadOverlayBounds(IntPtr game, out OverlayRect bounds)
    {
        bounds = default;
        if (!GetClientRect(game, out var area)) return false;
        var origin = new OverlayPoint();
        if (!ClientToScreen(game, ref origin)) return false;
        return TryFitOverlay(origin.X, origin.Y, area.Right - area.Left, area.Bottom - area.Top,
            GetDpiForWindow(game), out bounds);
    }

    private bool MatchesOverlayBounds(OverlayRect b) =>
        overlayBounds == b && GetWindowRect(windowSource!.Handle, out var actual) &&
        actual.Left == b.Left && actual.Top == b.Top &&
        actual.Right - actual.Left == b.Width && actual.Bottom - actual.Top == b.Height;

    private bool ApplyOverlayBounds(OverlayRect b)
    {
        if (!SetWindowPos(windowSource!.Handle, IntPtr.Zero, b.Left, b.Top, b.Width, b.Height, 0x0014))
            return false; // SWP_NOZORDER | SWP_NOACTIVATE
        overlayBounds = b;
        return true;
    }

    internal static bool TryFitOverlay(int x, int y, int width, int height, uint dpi, out OverlayRect bounds)
    {
        dpi = dpi == 0 ? 96u : dpi;
        int Scale(int dip) => (int)Math.Round(dip * (double)dpi / 96d);
        bounds = default;
        // Stock GOG DOSBox opens Lands of Lore at 640 x 400, a 320 x 200 game doubled.
        if (width < Scale(320) || height < Scale(200)) return false;
        bounds = new(x, y, width, height);
        return true;
    }

    internal readonly record struct OverlayRect(int Left, int Top, int Width, int Height);
    [StructLayout(LayoutKind.Sequential)] private struct OverlayPoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] internal struct OverlayClientRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out OverlayClientRect rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out OverlayClientRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref OverlayPoint point);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    private void WriteOverlayTrace(string value)
    {
        if (overlayTrace == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(overlayTrace)!);
            File.AppendAllText(overlayTrace, value + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
