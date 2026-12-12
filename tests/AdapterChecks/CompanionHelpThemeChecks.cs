#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WhereAreWe.Wpf;

internal static class CompanionHelpThemeChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreach (bool english in new[] { false, true })
                {
                    CompanionHelpWindow[] windows =
                    [
                        new MapHelpWindow(english),
                        new TerraGuideWindow(english, 1, _ => false),
                        new GatesGuideWindow(english, 1, null, _ => false),
                        new BookOneGuideWindow(english, 1),
                        new LandsOfLoreHelpWindow(english, () => null),
                        new LandsOfLoreItemHelp([], null, english),
                        new BeholderReferenceWindow(BeholderReferenceWindow.Page.Walkthrough, english, 1),
                        new BeholderItemCatalogWindow(english),
                        new DarkMoonClueBookWindow(english, 1),
                        new DarkMoonHintsWindow(english, 1),
                        new DarkMoonItemGuideWindow(english),
                        new EobSpellLibraryWindow(1, "Eye of the Beholder", english),
                        new EobSpellLibraryWindow(3, "Eye of the Beholder III", english),
                        new SchicksalsklingeSpellHelp(english),
                        new SchicksalsklingeSpellHelp(english, starTrail: true),
                        new SchicksalsklingeSpellHelp(english, riva: true),
                        new SternenschweifGuideWindow(english, 0),
                        new SternenschweifGuideWindow(english, 0, blade: true),
                        new RivaWalkthroughWindow(null, english, 0)
                    ];
                    foreach (var window in windows)
                    {
                        Need(ReferenceEquals(window.Background, ReferenceMapAssets.MapperShell), "Background", window);
                        Need(window.Foreground is SolidColorBrush fg && fg.Color == Color.FromRgb(229, 237, 241),
                            "Foreground", window);
                        Need(window.TryFindResource(typeof(Button)) is Style &&
                            window.TryFindResource(typeof(TabControl)) is Style &&
                            window.TryFindResource(typeof(TextBox)) is Style, "Shared control styles", window);
                        if (window.Content is TabControl tabs)
                        {
                            tabs.Style = (Style)window.FindResource(typeof(TabControl));
                            tabs.ApplyTemplate();
                            var host = tabs.Template.FindName("PART_SelectedContentHost", tabs) as ContentPresenter;
                            Need(host != null && VisualTreeHelper.GetParent(host) is Border panel &&
                                panel.Background is SolidColorBrush background &&
                                background.Color == Color.FromRgb(27, 42, 50), "Dark tab content surface", window);
                        }
                        window.Close();
                    }
                }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Companion help theme checks failed.", error);
        Console.WriteLine("PASS companion help theme: 19 views in German and English, including dark tab surfaces.");
    }

    private static void Need(bool condition, string requirement, Window window)
    {
        if (!condition) throw new InvalidOperationException($"{window.GetType().Name}: {requirement}.");
    }
}
