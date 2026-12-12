#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class TerraGuideChecks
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
                    int calls = 0, clears = 0;
                    var window = new TerraGuideWindow(english, 1, hint =>
                    {
                        if (hint.Block != 172 || hint.Area != 1) throw new InvalidOperationException("Wrong town hint.");
                        return ++calls > 1;
                    }, () => clears++);
                    var tabs = (TabControl)window.Content;
                    var hints = PanelAt(tabs, 1);
                    var route = PanelAt(tabs, 2);
                    Need(tabs.Items.Count == 6 && hints.Children.Count == 2, "Town tabs and hints.");
                    Need(route.Children.OfType<Expander>().Count() == 7 &&
                        !route.Children.OfType<Expander>().Any(e => e.IsExpanded), "Route hidden by default.");
                    var cave = (Expander)hints.Children[1];
                    Need(!cave.IsExpanded, "Hint topic hidden by default.");
                    cave.IsExpanded = true;
                    var controls = (StackPanel)cave.Content;
                    Need(controls.Children.Count == 1, "No detail or solution was revealed.");
                    Press(controls.Children.OfType<Button>().Single());
                    Need(controls.Children.Count == 3 && calls == 0, "No marker after the second stage.");
                    Press(controls.Children.OfType<Button>().Last());
                    var pin = controls.Children.OfType<Button>().Last();
                    Press(pin);
                    Need(calls == 1 && ((TextBlock)controls.Children[^1]).Text.Contains(english ? "Only" : "Nur"),
                        "Unexplored target displays a refusal.");
                    Press(pin);
                    Need(calls == 2 && ((TextBlock)controls.Children[^1]).Text.Contains(english ? "Marked" : "markiert"),
                        "Explored target displays success.");
                    window.SetArea(6);
                    Need(hints.Children.Count == 1 && hints.Children[0] is Expander && clears == 2,
                        "Area change resets hints and marker.");
                    window.SetArea(11);
                    var referenceHint = (StackPanel)hints.Children.OfType<Expander>().Single().Content;
                    Press(referenceHint.Children.OfType<Button>().Single());
                    Press(referenceHint.Children.OfType<Button>().Last());
                    Need(referenceHint.Children.OfType<Button>().Count() == 2 && calls == 2 && clears == 3,
                        "A reference-only hint never creates a live marker.");
                    window.SetArea(2);
                    Need(hints.Children.Count == 1 && hints.Children[0] is TextBlock && clears == 4,
                        "An unmapped area has no actionable hint.");
                    foreach (int area in new[] { 21, 32, 33, 40 })
                    {
                        window.SetArea(area);
                        var late = hints.Children.OfType<Expander>().Single();
                        Need(!late.IsExpanded, "Late-quest hint stays collapsed.");
                        var panel = (StackPanel)late.Content;
                        Need(panel.Children.Count == 1, "Late-quest answer not yet revealed.");
                        Press(panel.Children.OfType<Button>().Single());
                        Need(!panel.Children.OfType<TextBlock>().Any(x => x.Text.Contains(english ? "100,000" : "100.000")),
                            "Specific Blackwind tribute only appears after the final reveal.");
                        Press(panel.Children.OfType<Button>().Last());
                        string solution = panel.Children.OfType<TextBlock>().Last().Text;
                        string expected = area switch
                        {
                            21 => english ? "WEEDS" : "BÖSE",
                            32 => english ? "sand-down" : "Sand nach unten",
                            33 => english ? "100,000" : "100.000",
                            _ => english ? "all six Hologram" : "alle sechs Hologramm"
                        };
                        if (area == 40) Need(solution.Contains("645231"), "Verified code is disclosed only by the final hint.");
                        Need(solution.Contains(expected) && panel.Children.OfType<Button>().Count() == 2,
                            "Bilingual quest solution stays reference-only without an unverified map pin.");
                        if (area == 21) Need(solution.Contains("WEEDS") && solution.Contains("BÖSE"),
                            "Both native answers available independent of Companion language.");
                    }
                    ReferenceChecks(tabs, english);
                    window.Close();
                }
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Terra guide checks failed.", error);
        Console.WriteLine("PASS Terra German and English guide, reference-only spoilers, 77 spell entries and searchable spoiler-protected items.");
    }

    private static void ReferenceChecks(TabControl tabs, bool english)
    {
        Need(TerraReference.Spells.Length == 77 && TerraReference.Spells.Select(s => s.Id).Distinct().Count() == 77 &&
            TerraReference.Spells.All(s => s.Lessons.All(l => l.Points > 0 && l.GuildLevel > 0)), "Full distinct spell index.");
        var spells = PanelAt(tabs, 3);
        var spellSearch = spells.Children.OfType<TextBox>().Single();
        var spellResults = spells.Children.OfType<StackPanel>().Single();
        Need(spellResults.Children.Count == 77, "All 77 spells are listed.");
        spellSearch.Text = "Fliegende Faust";
        var fist = spellResults.Children.OfType<Expander>().Single();
        Need(((TextBlock)fist.Content).Text.Contains(english ? "2 SP" : "2 ZP"), "German search finds actual cost in either UI.");
        spellSearch.Text = "Lloyd's Beacon";
        Need(spellResults.Children.OfType<Expander>().Count() == 1, "English search accepts straight apostrophes.");
        var items = PanelAt(tabs, 4);
        var itemSearch = items.Children.OfType<TextBox>().Single();
        var itemSpoilers = items.Children.OfType<CheckBox>().Single();
        var itemResults = items.Children.OfType<StackPanel>().Single();
        Need(itemResults.Children.Count == 16 && itemSpoilers.IsChecked == false, "Quest items hidden initially.");
        itemSearch.Text = "Blue Priority Pass Card";
        Need(itemResults.Children.OfType<Expander>().Count() == 0, "Search cannot leak quest entries.");
        itemSpoilers.IsChecked = true;
        Need(itemResults.Children.OfType<Expander>().Count() == 1, "Opt-in reveals the matching quest item.");
        itemSpoilers.IsChecked = false;
        Need(itemResults.Children.OfType<Expander>().Count() == 0, "Opt-out hides the entry again.");
    }

    private static StackPanel PanelAt(TabControl tabs, int index) =>
        (StackPanel)((ScrollViewer)((TabItem)tabs.Items[index]).Content).Content;
    private static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    internal static void ShowLive(string settings)
    {
        var thread = new Thread(() =>
        {
            var window = new MainWindow(settings);
            window.Closed += (_, _) => Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
            window.Show();
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }
}
