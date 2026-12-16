#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class OverlayStartChecks
{
    internal static void Run()
    {
        Exception? error=null;
        var thread=new Thread(() => { try { Check(); } catch(Exception e) { error=e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new InvalidOperationException("Overlay start check failed.", error);
        Console.WriteLine("PASS overlay opens with a modest tile at 560x420, 1024x768 and 1920x1080; ordinary fit unchanged; manual zoom both directions; first-use tips localized and remembered.");
    }

    private static void Check()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        Need(MainWindow.TryFitOverlay(20,40,640,400,96,out var gog) &&
            gog == new MainWindow.OverlayRect(20,40,640,400) &&
            MainWindow.TryFitOverlay(20,40,640,400,192,out _) &&
            !MainWindow.TryFitOverlay(20,40,140,30,96,out _),
            "Stock GOG client bounds must be accepted at normal and high DPI, unlike a minimized stub.");
        var mon = new MainWindow.OverlayClientRect { Left=0, Top=0, Right=3840, Bottom=2160 };
        Need(MainWindow.FitsOverlayFullscreen(new() { Left=192, Top=7, Right=3648, Bottom=2153 }, mon) &&
            !MainWindow.FitsOverlayFullscreen(new() { Left=128, Top=90, Right=768, Bottom=490 }, mon) &&
            !MainWindow.FitsOverlayFullscreen(new() { Left=494, Top=494, Right=3950, Bottom=2640 }, mon),
            "Only a monitor-sized, contained viewport should be eligible; reject small and clipped windows.");
        var otherMon = new MainWindow.OverlayClientRect { Left=-1920, Top=-180, Right=0, Bottom=900 };
        Need(MainWindow.FitsOverlayFullscreen(new() { Left=-1824, Top=-179, Right=-96, Bottom=899 }, otherMon),
            "A letterboxed Full HD monitor with negative coordinates must be eligible.");
        var map=new LevelMap { Level=1 };
        map.Tiles.Add(32*12+12);
        var canvas=new MapCanvas { Map=map, UseOverlayStartScale=true };
        double Render(int width, int height)
        {
            var viewport=new Size(width,height);
            canvas.Measure(viewport);
            canvas.Arrange(new Rect(viewport));
            canvas.InvalidateVisual();
            canvas.UpdateLayout();
            new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32).Render(canvas);
            return canvas.DisplayTileSize;
        }
        foreach(var (w,h) in new[]{ (560,420),(640,400),(1024,768),(1920,1080) })
        {
            canvas.Fit();
            double one=Render(w,h);
            Need(one>=32 && one<=64,"A first tile must not fill the viewport.");
            map.Tiles.Add(32*12+13);
            Need(Render(w,h)==one,"Discovering a neighboring tile must not shift the initial scale.");
            map.Tiles.Remove(32*12+13);
        }
        double baseline=Render(1024,768);
        var mouse=new Point(512,384);
        canvas.ZoomAt(mouse,1);
        Need(Render(1024,768)>baseline,"Manual zoom-in must exceed the startup scale.");
        canvas.ZoomAt(mouse,-2);
        Need(Render(1024,768)<baseline,"Manual zoom-out must go below the startup scale.");
        canvas.Fit();
        Need(Render(1024,768)==baseline,"Fit should return to the comfortable overlay default.");
        canvas.UseOverlayStartScale=false;
        Need(Render(1024,768)>300,"The ordinary Companion fit behavior must not change.");
        Need(MapCanvas.OverlayFitTileSize(800,600,32,20)==25,"Large maps must still fit rather than crop.");

        var path=Path.Combine(Path.GetTempPath(),"wa-overlay-start-"+Guid.NewGuid(),"settings.json");
        var window=new MainWindow(path);
        try
        {
            var panel=(Border)window.FindName("OverlayControlHint");
            var hint=(TextBlock)window.FindName("OverlayHintText");
            var done=(Button)window.FindName("OverlayHintDone");
            var language=(ComboBox)window.FindName("UiLanguagePicker");
            var show=typeof(MainWindow).GetMethod("ShowOverlayControls",hidden)!;
            Need(panel.Visibility==Visibility.Collapsed,"Normal windows must not show overlay onboarding.");
            language.SelectedIndex=0;
            show.Invoke(window,null);
            Need(panel.Visibility==Visibility.Visible && hint.Text.Contains("Mausrad") && hint.Text.Contains("Strg+Alt+O"),
                "German onboarding must show zoom and the return shortcut.");
            language.SelectedIndex=1;
            show.Invoke(window,null);
            Need(hint.Text.Contains("Mouse wheel") && hint.Text.Contains("Ctrl+Alt+O"),"The English help is missing.");
            done.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            show.Invoke(window,null);
            Need(panel.Visibility==Visibility.Collapsed && JsonDocument.Parse(File.ReadAllText(path)).RootElement
                .GetProperty("OverlayControlsSeen").GetBoolean(),"Dismissal must remain hidden and be persisted.");

            Need(OverlayShortcut.TryCreate(Key.F23, ModifierKeys.None, out var single) &&
                single.Label(false)=="F23" && single.NativeModifiers==0x4000, "One-key shortcuts must work.");
            Need(OverlayShortcut.TryCreate(Key.Tab, ModifierKeys.None, out var tab) &&
                tab.Label(false)=="Tab" && tab.VirtualKey==9 &&
                !OverlayShortcut.TryCreate(Key.Tab, ModifierKeys.Alt, out _) &&
                !OverlayShortcut.TryCreate(Key.Tab, ModifierKeys.Shift, out _),
                "Bare Tab is opt-in; system switching and reverse navigation must stay free.");
            Need(!OverlayShortcut.TryCreate(Key.W, ModifierKeys.None, out _) &&
                !OverlayShortcut.TryCreate(Key.F12, ModifierKeys.None, out _) &&
                !OverlayShortcut.TryCreate(Key.F4, ModifierKeys.Alt, out _) &&
                !OverlayShortcut.TryCreate(Key.M, ModifierKeys.Control|ModifierKeys.Alt, out _),
                "Reserved shortcuts and ordinary input must stay free.");
            Need(OverlayShortcut.TryCreate(Key.Insert, ModifierKeys.Control|ModifierKeys.Shift, out var reservedByFixture) &&
                reservedByFixture.Label(false)=="Strg+Umschalt+Einfg", "German keys are mislabeled.");
            new WindowInteropHelper(window).EnsureHandle();
            var set=typeof(MainWindow).GetMethod("TrySetOverlayShortcut",hidden)!;
            using (var other=new HwndSource(new HwndSourceParameters("Overlay binding conflict fixture")))
            {
                Need(RegisterHotKey(other.Handle,17,reservedByFixture.NativeModifiers,reservedByFixture.VirtualKey),
                    "Could not reserve the fixture shortcut.");
                try { Need(!(bool)set.Invoke(window,[reservedByFixture])!, "A conflicting shortcut must be refused."); }
                finally { UnregisterHotKey(other.Handle,17); }
            }
            Need((bool)set.Invoke(window,[single])!, "The custom single key must be saved.");
            var checkbox=(CheckBox)window.FindName("OverlayEnabledOption");
            Need(checkbox.IsChecked==true,"The overlay should be ready by default.");
            var edit=(Button)window.FindName("OverlayKeyButton");
            language.SelectedIndex=0;
            Need(edit.Content.ToString()!.Contains("Taste ändern") &&
                edit.ToolTip.ToString()!.StartsWith("Klicken"), "German settings must explain that clicking edits the shortcut.");
            language.SelectedIndex=1;
            Need(edit.Content.ToString()!.Contains("Change shortcut"), "English settings must offer the same action.");
            edit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Need(edit.Content.ToString()!.Contains("Press a key now") &&
                ((TextBlock)window.FindName("OverlaySettingsMessage")).Text.Contains("Esc cancels"),
                "Key capture must prompt the user and explain how to cancel.");
            checkbox.IsChecked=false;
            checkbox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        }
        finally { window.Close(); }
        CheckWindowTransitions(hidden);
        CheckDosBoxSetupPanel(hidden);
        CheckClassicDosBoxRecipes();
        var reopened=new MainWindow(path);
        try
        {
            typeof(MainWindow).GetMethod("ShowOverlayControls",hidden)!.Invoke(reopened,null);
            Need(((Border)reopened.FindName("OverlayControlHint")).Visibility==Visibility.Collapsed,
                "The introduction must stay hidden on the next launch.");
            Need(((CheckBox)reopened.FindName("OverlayEnabledOption")).IsChecked==false &&
                ((Button)reopened.FindName("OverlayKeyButton")).Content.ToString()!.Contains("F23") &&
                ((TextBlock)reopened.FindName("OverlayHintText")).Text.Contains("F23"),
                "The global toggle and custom shortcut must persist and appear in the hint.");
        }
        finally { reopened.Close(); }
    }

    private static void CheckClassicDosBoxRecipes()
    {
        var recipes=ClassicDosBoxOverlayConfig.Recipes;
        Need(recipes.Length==11,"All ten non-Lore DOS launch cases plus Riva English must have explicit recipes.");
        foreach (var recipe in recipes)
        {
            string[] args=recipe.Startup is string startup
                ? ["dosbox.exe","-conf",@"..\"+recipe.Config,"-conf",@"..\"+startup,"-noconsole","-c","exit"]
                : recipe.SteamEntry is string steam
                    ? ["dosbox.exe",steam,"-exit","-conf",recipe.Config]
                    : ["dosbox.exe","-conf",recipe.Config,"-noconsole","-c","exit"];
            Need(ClassicDosBoxOverlayConfig.Matches(recipe,args) &&
                !ClassicDosBoxOverlayConfig.Matches(recipe,[..args,"-fullscreen"]) &&
                recipes.Count(x=>ClassicDosBoxOverlayConfig.Matches(x,args))==1,
                "Only the installed original launch command may edit the display configuration.");
            var other=(string[])args.Clone();
            other[Array.IndexOf(other,"-conf")+1]="other.conf";
            Need(!ClassicDosBoxOverlayConfig.Matches(recipe,other),"An alternate -conf must not match.");
        }

        string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        foreach (string bin in new[]{"System32","SysWOW64"})
        {
            string executable=Path.Combine(windows,bin,"cmd.exe");
            if (!File.Exists(executable)) continue;
            var options=new System.Diagnostics.ProcessStartInfo(executable,"/d /q /k")
            {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetTempPath()
            };
            using var child=System.Diagnostics.Process.Start(options)!;
            try
            {
                Need(ClassicDosBoxOverlayConfig.TryReadWorkingDirectory(child.SafeHandle,out var cwd) &&
                    Path.TrimEndingDirectorySeparator(cwd).Equals(Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
                        StringComparison.OrdinalIgnoreCase),
                    "The relative configuration directory must come from the actual Windows process.");
            }
            finally
            {
                child.StandardInput.WriteLine("exit");
                if (!child.WaitForExit(3000)) child.Kill();
            }
        }
        Console.WriteLine("PASS 11 classic DOSBox recipes, alternate flags declined, actual x64/x86 working directories.");
    }


    private static void CheckDosBoxSetupPanel(BindingFlags hidden)
    {
        var path = Path.Combine(Path.GetTempPath(), "wa-config-panel-"+Guid.NewGuid(), "settings.json");
        var window = new MainWindow(path);
        try
        {
            var panel = (StackPanel)window.FindName("LoreOverlayConfigPanel");
            var hint = (TextBlock)window.FindName("LoreOverlayConfigHint");
            var button = (Button)window.FindName("LoreOverlayConfigButton");
            var language = (ComboBox)window.FindName("UiLanguagePicker");
            var update = typeof(MainWindow).GetMethod("UpdateLoreOverlayConfigButton", hidden)!;
            void Set(string name, object? value) => typeof(MainWindow).GetField(name, hidden)!.SetValue(window, value);
            Need(panel.Visibility == Visibility.Collapsed, "No configuration offer without a detected supported game.");
            Set("loreOverlayConfigPath", "test-only.conf");
            var session = new DosBoxDisplaySession(DosBoxDisplayMode.Windowed, 41, new IntPtr(81));
            Set("loreConfigSession", session);
            language.SelectedIndex = 0;
            update.Invoke(window, null);
            Need(panel.Visibility == Visibility.Visible && hint.Text.Contains("randloses") &&
                hint.Text.Contains("neu starten") && button.IsEnabled, "Offer must explain scope and restart.");
            Set("loreOverlayConfigured", true);
            Set("loreOverlayRestartProcessId", 41);
            Set("loreOverlayRestartPath", "test-only.conf");
            update.Invoke(window, null);
            Need(hint.Text.StartsWith("Änderung gespeichert") && button.Content.ToString()!.Contains("wiederherstellen"),
                "After confirmation show restart and still offer undo.");
            Set("loreConfigSession", session with { ProcessId = 42 });
            language.SelectedIndex = 1;
            Need(hint.Text.Contains("borderless") && button.Content.ToString()!.Contains("Restore"),
                "After restart show active setup and restore, also in English.");
            Set("loreOverlayConfigConflict", true);
            update.Invoke(window, null);
            Need(!button.IsEnabled && hint.Text.Contains("backup"), "Unsafe configuration must not be writable.");
            Set("loreOverlayConfigPath", null);
            update.Invoke(window, null);
            Need(panel.Visibility == Visibility.Collapsed, "Offer must disappear without an eligible session.");
            Need(!MainWindow.SameLoreSession(session, session with { ProcessId = 42 }) &&
                 !MainWindow.SameLoreSession(session, session with { Window = new IntPtr(82) }) &&
                 MainWindow.SameLoreSession(session, session with { Mode = DosBoxDisplayMode.Minimized }),
                "A change of PID or window during confirmation must invalidate the action.");
        }
        finally { window.Close(); }
    }

    private static void CheckWindowTransitions(BindingFlags hidden)
    {
        var path=Path.Combine(Path.GetTempPath(),"wa-overlay-minimize-"+Guid.NewGuid(),"settings.json");
        // Dedicated WPF fixture windows only; leave the active game and profile alone.
        var game=new Window { Width=980,Height=760,Left=-1600,Top=60,ShowActivated=false,
            ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize };
        var companion=new MainWindow(path) { ShowActivated=false, Width=660, Height=610, Left=-560, Top=65 };
        var open=typeof(MainWindow).GetMethod("ShowIntegratedOverlayWindow",hidden)!;
        var close=typeof(MainWindow).GetMethod("EndIntegratedOverlay",hidden)!;
        try
        {
            game.Show();
            companion.Show();
            IntPtr target=new WindowInteropHelper(game).Handle;
            IntPtr hwnd=new WindowInteropHelper(companion).Handle;
            companion.WindowState=WindowState.Minimized;
            Need(IsIconic(hwnd),"The fixture must really be minimized at the Windows level.");
            double normalMinHeight=companion.MinHeight;
            foreach (var (w,h) in new[]{ (980d,760d),(430d,265d) })
            {
                game.Width=w; game.Height=h; game.UpdateLayout();
                Need((bool)open.Invoke(companion,[target])!,"The minimized window must switch to an overlay.");
                Need(!IsIconic(hwnd) && companion.WindowState==WindowState.Normal && !companion.ShowInTaskbar,
                    "The visible overlay must no longer carry the native minimized state.");
                Need(GetWindowRect(hwnd,out var overlayRect) && GetWindowRect(target,out var targetRect) &&
                    overlayRect.Equals(targetRect),"The restored overlay must cover the game area, not show a minimized title bar.");
                close.Invoke(companion,[false]);
                Need(IsIconic(hwnd) && companion.WindowState==WindowState.Minimized && companion.ShowInTaskbar,
                    "Closing the overlay must restore the minimized Companion to the taskbar.");
                Need(companion.MinHeight==normalMinHeight,"Compact overlay must not change the normal window minimum.");
            }
        }
        finally { companion.Close(); game.Close(); }
    }

    [StructLayout(LayoutKind.Sequential)] private record struct NativeRect(int Left,int Top,int Right,int Bottom);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window,out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window,int id);

    private static void Need(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }
}
