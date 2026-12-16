#nullable enable
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const int InGameOverlayHotkey = 2, InGameOverlayProbe = 3;
    private IntPtr armedGame;
    private IntPtr shownOverGame;
    private bool overlayShortcutRegistered;
    private bool overlayEditingShortcut;
    private bool overlayBindingUnavailable;
    private NormalOverlayWindow? formerOverlayWindow;
    private IntPtr foregroundMonitor;
    private ForegroundEvent? foregroundEvent;
    private DosBoxDisplayMode dosBoxDisplayMode;
    private long nextDosBoxDisplayPoll;

    private void PollDosBoxDisplay()
    {
        if (overlayTarget != null) return;
        PollAdditionalDosBoxOverlayConfig();
        if (Environment.TickCount64 < nextDosBoxDisplayPoll) return;
        nextDosBoxDisplayPoll = Environment.TickCount64 + 750;
        var session = DosBoxDisplaySession.FindLandsOfLore();
        ObserveLoreOverlayConfig(session);
        var mode = session.Mode;
        if (mode == dosBoxDisplayMode) return;
        dosBoxDisplayMode = mode;
        UpdateDosBoxDisplayStatus();
    }

    private void UpdateDosBoxDisplayStatus()
    {
        DosBoxDisplayStatus.Visibility = dosBoxDisplayMode == DosBoxDisplayMode.Unavailable
            ? Visibility.Collapsed : Visibility.Visible;
        DosBoxDisplayStatus.Text = dosBoxDisplayMode switch
        {
            DosBoxDisplayMode.Fullscreen => Ui("Lands of Lore (DOSBox): Vollbild erkannt.", "Lands of Lore (DOSBox): full-screen detected."),
            DosBoxDisplayMode.Windowed => Ui("Lands of Lore (DOSBox): Fenstermodus erkannt.", "Lands of Lore (DOSBox): windowed mode detected."),
            DosBoxDisplayMode.Minimized => Ui("Lands of Lore (DOSBox): minimiert.", "Lands of Lore (DOSBox): minimized."),
            DosBoxDisplayMode.Ambiguous => Ui("Mehrere Lands-of-Lore-Sitzungen in DOSBox erkannt.", "Multiple Lands of Lore DOSBox sessions detected."),
            DosBoxDisplayMode.Unknown => Ui("Lands of Lore (DOSBox): Anzeigemodus nicht erkannt.", "Lands of Lore (DOSBox): display mode not identified."),
            _ => ""
        };
    }

    private void StartOverlayForegroundMonitor()
    {
        if (overlayTarget != null || foregroundMonitor != IntPtr.Zero) return;
        foregroundEvent = (_, _, _, _, _, _, _) =>
        {
            if (!closed && (settings.InGameOverlayEnabled || armedGame != IntPtr.Zero || shownOverGame != IntPtr.Zero))
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
                    new Action(() => { if (!closed) PollInGameOverlay(); }));
        };
        // Out-of-context window notifications: no code or hooks inside the game.
        foregroundMonitor = SetWinEventHook(3, 3, IntPtr.Zero, foregroundEvent, 0, 0, 0);
    }

    private void StopOverlayForegroundMonitor()
    {
        if (foregroundMonitor != IntPtr.Zero) UnhookWinEvent(foregroundMonitor);
        foregroundMonitor = IntPtr.Zero;
        foregroundEvent = null;
    }

    private sealed record NormalOverlayWindow(Rect Bounds, WindowState State, WindowStyle Style,
        ResizeMode Resize, double MinHeight, bool Topmost, bool Taskbar, bool Activate, bool WasVisible);

    private OverlayShortcut CurrentOverlayShortcut =>
        OverlayShortcut.TryCreate(settings.OverlayKey, settings.OverlayModifiers, out var saved)
            ? saved : OverlayShortcut.Default;

    // Use only an already accepted live adapter and its verified window. The
    // hotkey never starts games, edits configs or scans for another live session.
    private IntPtr DetectedOverlayGame()
    {
        if (demo || IsSeparateLibraryPreview) return IntPtr.Zero;
        IntPtr candidate;
        if (loreLiveMode)
        {
            if (loreScummLive is { } scumm)
                candidate = scumm.OverlayWindow;
            else
            {
                candidate = loreDosLive?.OverlayWindow ?? IntPtr.Zero;
                if (candidate == IntPtr.Zero || candidate != loreConfigSession.Window ||
                    candidate != consideredLoreFrame || !loreOverlayConfigured || LoreOverlayRestartPending)
                    return IntPtr.Zero;
            }
        }
        else if (SchickLiveMode || StarLiveMode || RivaLiveMode)
            candidate = EligibleAdditionalDosBoxWindow();
        else if (underkeepAutomatic || grimrockAutomatic)
            candidate = DetectedNativeOverlayWindow();
        else if (live && position != null && imported == null)
            candidate = session switch
            {
                ScummVmLivePosition eob => VerifiedOverlayWindow(eob.OverlayWindow, eob.OverlayProcessId),
                BookOneScummVmSession mm1 => VerifiedOverlayWindow(mm1.OverlayWindow, mm1.OverlayProcessId),
                XeenSession xeen => VerifiedOverlayWindow(xeen.OverlayWindow, xeen.OverlayProcessId),
                DosBoxEobSession or DosBoxEobSession.XeenDosSession => EligibleAdditionalDosBoxWindow(),
                _ => IntPtr.Zero
            };
        else return IntPtr.Zero;
        return IsOverlayWindowFullscreen(candidate) ? candidate : IntPtr.Zero;
    }

    private IntPtr EligibleAdditionalDosBoxWindow()
    {
        var window = AdditionalDosBoxLiveWindow();
        return window != IntPtr.Zero && IsAdditionalDosBoxOverlayReady(window) ? window : IntPtr.Zero;
    }

    private IntPtr AdditionalDosBoxLiveWindow()
    {
        if (demo || loreLiveMode || IsSeparateLibraryPreview) return IntPtr.Zero;
        if (SchickLiveMode && schick is { } s)
            return VerifiedOverlayWindow(s.OverlayWindow, s.OverlayProcessId);
        if (StarLiveMode && star is { } t)
            return VerifiedOverlayWindow(t.OverlayWindow, t.OverlayProcessId);
        if (RivaLiveMode && riva is { } r)
            return VerifiedOverlayWindow(r.OverlayWindow, r.OverlayProcessId);
        // Nordland live adapters also populate imported; this exclusion is only for classic maps.
        if (!live || position == null || imported != null || underkeepAutomatic || grimrockAutomatic) return IntPtr.Zero;
        return session switch
        {
            DosBoxEobSession dos => VerifiedOverlayWindow(dos.OverlayWindow, dos.OverlayProcessId),
            DosBoxEobSession.XeenDosSession xeen => VerifiedOverlayWindow(xeen.OverlayWindow, xeen.OverlayProcessId),
            _ => IntPtr.Zero
        };
    }

    private static IntPtr VerifiedOverlayWindow(IntPtr window, uint process)
    {
        return window != IntPtr.Zero && process != 0 &&
            GetWindowThreadProcessId(window, out uint owner) != 0 && owner == process
            ? window : IntPtr.Zero;
    }

    private static bool IsOverlayWindowFullscreen(IntPtr window)
    {
        if (window == IntPtr.Zero || IsIconic(window) || !TryReadLoreMonitor(window, out var monitor) ||
            !TryReadOverlayBounds(window, out var client)) return false;
        int style = GetLoreWindowStyle(window, -16);
        return (style & 0xC00000) == 0 &&
            FitsOverlayFullscreen(new() { Left=client.Left,Top=client.Top,
                Right=client.Left+client.Width,Bottom=client.Top+client.Height }, monitor.Bounds);
    }

    internal static bool FitsOverlayFullscreen(OverlayClientRect game, OverlayClientRect monitor)
    {
        int mw = monitor.Right - monitor.Left, mh = monitor.Bottom - monitor.Top;
        int w = game.Right - game.Left, h = game.Bottom - game.Top;
        // Letterboxing is fine: at least one axis must be nearly fullscreen
        // and the whole rendered rectangle must stay on the same display.
        return mw > 0 && mh > 0 && w >= mw*.4 && h >= mh*.4 &&
            (w >= mw*.96 || h >= mh*.96) &&
            game.Left >= monitor.Left-2 && game.Top >= monitor.Top-2 &&
            game.Right <= monitor.Right+2 && game.Bottom <= monitor.Bottom+2;
    }

    private void PollInGameOverlay()
    {
        if (windowSource == null || windowSource.IsDisposed) return;
        IntPtr active = GetForegroundWindow();
        if (!settings.InGameOverlayEnabled && shownOverGame == IntPtr.Zero &&
            armedGame == IntPtr.Zero) return;

        IntPtr game = DetectedOverlayGame();
        if (shownOverGame != IntPtr.Zero)
        {
            _ = GetWindowThreadProcessId(active, out uint pid);
            var exitReason = game != shownOverGame ? $"target:{game}/{shownOverGame}"
                : IsIconic(game) ? "minimized"
                : active != game && pid != (uint)Environment.ProcessId ? $"focus:{active}/{pid}"
                : !PositionDosboxOverlay(game) ? "position" : null;
            if (exitReason != null)
            {
                if (overlayTrace != null)
                {
                    _ = TryReadOverlayBounds(shownOverGame, out var diagnosticBounds);
                    WriteOverlayTrace($"AUTO_INVALIDATE reason={exitReason} active={active} pid={pid} fullscreen={IsOverlayWindowFullscreen(shownOverGame)} live={live} position={position != null} adapter={session?.GetType().Name} verified={AdditionalDosBoxLiveWindow()} framed={additionalDosBoxFramed} managed={additionalDosBoxManaged} configWindow={additionalDosBoxOverlay?.Session.Window} restart={AdditionalDosBoxRestartPending} gameRect={diagnosticBounds}");
                }
                EndIntegratedOverlay(returnFocus: false);
            }
        }

        // Register on entering the game (or our overlay), not across the whole
        // desktop. In particular a single function key keeps its usual use elsewhere.
        var want = settings.InGameOverlayEnabled && !overlayEditingShortcut &&
            game != IntPtr.Zero && !IsIconic(game) && TryReadOverlayBounds(game, out _) &&
            (game == active || (shownOverGame == game && active == windowSource.Handle))
            ? game : IntPtr.Zero;
        if (want == armedGame) return;
        ReleaseIntegratedShortcut();
        armedGame = want;
        if (want == IntPtr.Zero) return;
        var shortcut = CurrentOverlayShortcut;
        overlayShortcutRegistered = RegisterHotKey(windowSource.Handle, InGameOverlayHotkey,
            shortcut.NativeModifiers, shortcut.VirtualKey);
        if (overlayTrace != null)
            WriteOverlayTrace($"AUTO_ARM game={game} key={shortcut.Label(false)} registered={overlayShortcutRegistered}");
        overlayBindingUnavailable = !overlayShortcutRegistered;
        UpdateOverlaySettingsText();
    }

    private void ReleaseIntegratedShortcut()
    {
        if (overlayShortcutRegistered && windowSource != null && !windowSource.IsDisposed)
            UnregisterHotKey(windowSource.Handle, InGameOverlayHotkey);
        overlayShortcutRegistered = false;
        armedGame = IntPtr.Zero;
    }

    private void ToggleIntegratedOverlay()
    {
        IntPtr active = GetForegroundWindow();
        if (overlayTrace != null)
            WriteOverlayTrace($"AUTO_HOTKEY active={active} target={DetectedOverlayGame()} shown={shownOverGame}");
        if (shownOverGame != IntPtr.Zero)
        {
            if (active == windowSource?.Handle || active == shownOverGame)
                EndIntegratedOverlay(returnFocus: true);
            return;
        }

        IntPtr game = DetectedOverlayGame();
        if (!settings.InGameOverlayEnabled || windowSource == null || game == IntPtr.Zero ||
            active != game || IsIconic(game) || !TryReadOverlayBounds(game, out _))
            return;

        if (ShowIntegratedOverlayWindow(game))
        {
            _ = SetForegroundWindow(windowSource.Handle);
            _ = Activate();
            if (GetForegroundWindow() == windowSource.Handle)
            {
                _ = TryReadOverlayBounds(game, out var expected);
                _ = GetWindowRect(windowSource.Handle, out var actual);
                WriteOverlayTrace($"AUTO_OPEN area={(loreLiveMode ? loreLast?.Area : position?.Level)} tile={(loreLiveMode ? loreLast?.Party : null)} expected={expected} actual={actual.Left},{actual.Top},{actual.Right-actual.Left},{actual.Bottom-actual.Top}");
                return;
            }
        }
        EndIntegratedOverlay(returnFocus: true);
    }

    private bool ShowIntegratedOverlayWindow(IntPtr game)
    {
        if (windowSource == null) return false;
        // Windows keeps a native minimized flag even when WPF WindowState is
        // changed on a hidden window. Clear it explicitly before sizing.
        var bounds = RestoreBounds;
        if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
            bounds = new Rect(Left, Top, ActualWidth, ActualHeight);
        var wasPinned = Topmost || settings.Topmost;
        Activated -= RestoreOverlayWindowPin;
        formerOverlayWindow = new(bounds, WindowState, WindowStyle, ResizeMode, MinHeight,
            wasPinned, ShowInTaskbar, ShowActivated, IsVisible);
        shownOverGame = game;
        // Move the existing live view, including its notes and selected theme.
        // No second Companion and no save/restore of game state.
        Hide();
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.None;
        MinHeight = 200;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        PinButton.IsEnabled = LayoutButton.IsEnabled = false;
        OverlayBackButton.Visibility = Visibility.Visible;
        ShowOverlayControls();
        Overview.UseOverlayStartScale = true;
        if (!overlayFitted)
        {
            overlayFitted = true;
            Overview.Fit();
        }

        IntPtr hwnd = windowSource.Handle;
        if (!IsIconic(hwnd) && !PositionDosboxOverlay(game)) return false;
        Show();
        if (IsIconic(hwnd))
        {
            const int ShowNormalWithoutActivating = 4;
            _ = ShowWindow(hwnd, ShowNormalWithoutActivating);
        }
        return !IsIconic(hwnd) && PositionDosboxOverlay(game);
    }

    private void EndIntegratedOverlay(bool returnFocus)
    {
        if (formerOverlayWindow is not { } previous) return;
        var game = shownOverGame;
        formerOverlayWindow = null;
        shownOverGame = IntPtr.Zero;
        overlayBounds = null;
        if (returnFocus && GetForegroundWindow() == windowSource?.Handle && IsWindow(game) && !IsIconic(game))
            _ = SetForegroundWindow(game);

        Hide();
        Overview.UseOverlayStartScale = false;
        OverlayBackButton.Visibility = OverlayControlHint.Visibility = Visibility.Collapsed;
        PinButton.IsEnabled = LayoutButton.IsEnabled = true;
        WindowStyle = previous.Style;
        ResizeMode = previous.Resize;
        MinHeight = previous.MinHeight;
        ShowInTaskbar = previous.Taskbar;
        ShowActivated = false;
        Topmost = previous.Topmost;
        Left = previous.Bounds.Left;
        Top = previous.Bounds.Top;
        Width = previous.Bounds.Width;
        Height = previous.Bounds.Height;
        WindowState = previous.State;
        if (previous.WasVisible)
        {
            Show();
            if (previous.State == WindowState.Minimized && windowSource != null)
            {
                const int ShowMinimizedWithoutActivating = 7;
                if (!IsIconic(windowSource.Handle))
                    _ = ShowWindow(windowSource.Handle, ShowMinimizedWithoutActivating);
            }
            // The restored map window must not cover the game again. Keep it
            // available in the taskbar and restore normal stacking when activated.
            if (previous.State != WindowState.Minimized &&
                returnFocus && GetForegroundWindow() == game && IsWindow(game) &&
                GetWindowRect(windowSource!.Handle, out var normal) && GetWindowRect(game, out var play) &&
                normal.Left < play.Right && normal.Right > play.Left &&
                normal.Top < play.Bottom && normal.Bottom > play.Top)
            {
                if (previous.Topmost)
                {
                    Topmost = false;
                    Activated += RestoreOverlayWindowPin;
                }
                _ = SetWindowPos(windowSource.Handle, game, 0, 0, 0, 0, 0x0213);
            }
        }
        ShowActivated = previous.Activate;
        if (returnFocus && IsWindow(game) && !IsIconic(game) &&
            (GetForegroundWindow() == IntPtr.Zero || GetForegroundWindow() == windowSource?.Handle))
            _ = SetForegroundWindow(game);
        WriteOverlayTrace(returnFocus && GetForegroundWindow() == game ? "AUTO_CLOSE_FOCUS_GAME" : "AUTO_CLOSE");
    }

    private void RestoreOverlayWindowPin(object? sender, EventArgs e)
    {
        Activated -= RestoreOverlayWindowPin;
        if (shownOverGame == IntPtr.Zero) Topmost = settings.Topmost;
    }

    private void CloseIntegratedOverlay(object sender, RoutedEventArgs e) => EndIntegratedOverlay(returnFocus: true);

    private void UpdateOverlaySettingsText()
    {
        OverlaySettingsHeading.Text = Ui("Spiel-Overlay", "In-game overlay");
        UpdateLoreOverlayConfigButton();
        UpdateDosBoxDisplayStatus();
        OverlayEnabledOption.Content = Ui("Bei erkanntem Spiel bereithalten", "Keep ready for detected games");
        OverlayEnabledOption.IsChecked = settings.InGameOverlayEnabled;
        var shortcutLabel = CurrentOverlayShortcut.Label(settings.EnglishUi);
        OverlayKeyButton.Content = overlayEditingShortcut
            ? Ui("Jetzt Taste drücken …", "Press a key now …")
            : Ui($"Taste ändern (aktuell: {shortcutLabel})", $"Change shortcut (current: {shortcutLabel})");
        OverlayKeyButton.ToolTip = Ui("Klicken, dann die neue Taste oder Tastenkombination drücken.",
            "Click, then press the new key or key combination.");
        OverlayKeyButton.IsEnabled = settings.InGameOverlayEnabled && overlayTarget == null;
        OverlayBackButton.Content = Ui("Zurück zum Spiel", "Back to the game");
        OverlaySettingsMessage.Text = overlayEditingShortcut
            ? Ui("Taste oder Kombination drücken. Esc bricht ab.", "Press a key or shortcut. Esc cancels.")
            : overlayBindingUnavailable
                ? Ui("Die Tastenkombination ist belegt. Wähle eine andere.", "The shortcut is in use. Choose another.")
                : CurrentOverlayShortcut.Key == Key.Tab && settings.InGameOverlayEnabled
                    ? Ui("Tab öffnet und schließt die Karte. Seine normale Funktion im Spiel ist solange nicht verfügbar.",
                         "Tab opens and closes the map. Its regular in-game action is unavailable while enabled.")
                    : Ui("Öffnet die Live-Karte über dem erkannten Spiel im randlosen Fenster-Vollbild.",
                         "Opens the live map over the detected game in borderless fullscreen.");
    }

    private void ToggleOverlayOption(object sender, RoutedEventArgs e)
    {
        bool enabled = OverlayEnabledOption.IsChecked == true;
        if (settings.InGameOverlayEnabled == enabled) return;
        settings.InGameOverlayEnabled = enabled;
        if (!enabled)
        {
            ReleaseIntegratedShortcut();
            EndIntegratedOverlay(returnFocus: true);
        }
        overlayBindingUnavailable = false;
        Persist();
        UpdateOverlaySettingsText();
    }

    private void BeginOverlayShortcutEdit(object sender, RoutedEventArgs e)
    {
        overlayEditingShortcut = true;
        ReleaseIntegratedShortcut();
        OverlayKeyButton.Focus();
        UpdateOverlaySettingsText();
    }

    private void EndOverlayShortcutEdit(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!overlayEditingShortcut) return;
        overlayEditingShortcut = false;
        UpdateOverlaySettingsText();
    }

    private void CaptureOverlayShortcut(object sender, KeyEventArgs e)
    {
        if (!overlayEditingShortcut) return;
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            overlayEditingShortcut = false;
            UpdateOverlaySettingsText();
            return;
        }
        if (e.IsRepeat || key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        if (!OverlayShortcut.TryCreate(key, Keyboard.Modifiers, out var shortcut))
        {
            OverlaySettingsMessage.Text = Ui("Nimm z. B. F8, Einfg oder Strg+Alt+O. Normale Spieltasten bleiben frei.",
                "Use e.g. F8, Insert or Ctrl+Alt+O. Ordinary game keys stay free.");
            return;
        }
        if (!TrySetOverlayShortcut(shortcut))
        {
            OverlaySettingsMessage.Text = Ui("Diese Tastenkombination ist belegt. Die bisherige bleibt gespeichert.",
                "This shortcut is in use. Your previous shortcut is unchanged.");
            return;
        }
        overlayEditingShortcut = false;
        UpdateOverlaySettingsText();
        if (shownOverGame != IntPtr.Zero) ShowOverlayControls();
        PollInGameOverlay();
    }

    private bool TrySetOverlayShortcut(OverlayShortcut shortcut)
    {
        if (windowSource == null || windowSource.IsDisposed ||
            !RegisterHotKey(windowSource.Handle, InGameOverlayProbe, shortcut.NativeModifiers, shortcut.VirtualKey))
            return false;
        UnregisterHotKey(windowSource.Handle, InGameOverlayProbe);
        var old = (settings.OverlayKey, settings.OverlayModifiers);
        (settings.OverlayKey, settings.OverlayModifiers) = (shortcut.Key, shortcut.Modifiers);
        if (!TryPersist())
        {
            (settings.OverlayKey, settings.OverlayModifiers) = old;
            return false;
        }
        overlayBindingUnavailable = false;
        return true;
    }

    private delegate void ForegroundEvent(IntPtr hook, uint type, IntPtr hwnd,
        int objectId, int childId, uint threadId, uint milliseconds);

    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint first, uint last,
        IntPtr module, ForegroundEvent callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
}
