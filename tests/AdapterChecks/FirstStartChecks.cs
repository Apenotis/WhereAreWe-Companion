#nullable enable
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class FirstStartChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var folder = Path.Combine(Path.GetTempPath(), "MapperFirstStart-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, "new.json");
                Examine(path,
                [
                    ("FirstStartLanguage", "FirstStartGerman"),
                    ("FirstStartThemes", "WorkshopWholeTheme_13"),
                    ("FirstStartThemes", "WorkshopWholeThemeApply"),
                    ("FirstStartTour", "FirstStartDemo")
                ], window =>
                {
                    Require(!window.EnglishUiForTests() && ((MapCanvas)window.FindName("Overview")).Theme == DungeonSprites.ChiseledBronze,
                        "German language and the selected theme apply to the real window.");
                    Require((string)((Button)window.FindName("DemoButton")).Content == "Zur Live-Karte",
                        "The example map is open after the tour.");
                });
                using (var saved = JsonDocument.Parse(File.ReadAllText(path)))
                {
                    Require(saved.RootElement.GetProperty("WelcomeCompleted").GetBoolean() &&
                        !saved.RootElement.GetProperty("EnglishUi").GetBoolean() &&
                        saved.RootElement.GetProperty("Theme").GetInt32() == 13,
                        "The completed first-run profile keeps language and theme.");
                }
                Examine(path, [], window => Require(!window.EnglishUiForTests(),
                    "A restart keeps the preferences without reopening the introduction."));

                var legacy = Path.Combine(folder, "existing.json");
                File.WriteAllText(legacy, """{"EnglishUi":true,"Theme":12}""");
                Examine(legacy, [], window => Require(window.EnglishUiForTests() &&
                    ((MapCanvas)window.FindName("Overview")).Theme == 12, "An existing profile is left alone."));

                var skipped = Path.Combine(folder, "skip.json");
                Examine(skipped, [("FirstStartLanguage", "FirstStartSkip")], _ => { });
                Examine(skipped, [], _ => { });

                var noTheme = Path.Combine(folder, "no-theme.json");
                Examine(noTheme,
                [
                    ("FirstStartLanguage", "FirstStartEnglish"),
                    ("FirstStartThemes", "WorkshopMapSettingsClose"),
                    ("FirstStartTour", "FirstStartFinish")
                ], window => Require(window.EnglishUiForTests() &&
                    ((MapCanvas)window.FindName("Overview")).Theme == 0, "Skipping theme keeps the default."));
                foreach (var file in new[] { path, legacy, skipped, noTheme }) File.Delete(file);
                // No recursive deletion; leave any generated profile files in the temp folder.
            }
            catch (Exception ex) { error = ex; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(30))) throw new TimeoutException("First-run wizard did not finish.");
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        Console.WriteLine("PASS first start: German / English, real theme gallery, example map, skip and existing-profile protection.");
    }

    private static void Examine(string path, (string Dialog, string Button)[] actions, Action<MainWindow> verify)
    {
        var main = new MainWindow(path, isolatedProfile: true, enableFirstStart: true)
        {
            Opacity = 0, ShowActivated = false, ShowInTaskbar = false
        };
        var frame = new DispatcherFrame();
        int step = 0, idle = 0;
        Exception? failure = null;
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
        timer.Tick += (_, _) =>
        {
            try
            {
                var dialog = main.OwnedWindows.Cast<Window>().SingleOrDefault(w => w.IsVisible);
                if (dialog == null)
                {
                    if (step == actions.Length && ++idle >= 5) frame.Continue = false;
                    if (++idle >= 40) throw new InvalidOperationException($"Expected wizard action {step} never appeared.");
                    return;
                }
                idle = 0;
                dialog.Opacity = 0;
                if (step >= actions.Length) throw new InvalidOperationException("The wizard unexpectedly opened.");
                var next = actions[step++];
                Require(AutomationProperties.GetAutomationId(dialog) == next.Dialog, $"Expected {next.Dialog}.");
                var button = Walk(dialog).OfType<Button>().Single(b => AutomationProperties.GetAutomationId(b) == next.Button);
                Require(button.IsEnabled, $"Expected enabled control {next.Button}.");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            catch (Exception ex)
            {
                failure = ex;
                frame.Continue = false;
                timer.Stop();
                foreach (var dialog in main.OwnedWindows.Cast<Window>().ToArray()) dialog.Close();
            }
        };
        try
        {
            main.Show();
            timer.Start();
            Dispatcher.PushFrame(frame);
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
            verify(main);
        }
        finally { timer.Stop(); main.Close(); }
    }

    private static bool EnglishUiForTests(this MainWindow main) =>
        ((ComboBox)main.FindName("UiLanguagePicker")).SelectedIndex == 1;

    private static IEnumerable<DependencyObject> Walk(DependencyObject root)
    {
        yield return root;
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            foreach (var descendant in Walk(child)) yield return descendant;
    }

    private static void Require(bool expected, string message)
    {
        if (!expected) throw new InvalidOperationException(message);
    }
}
