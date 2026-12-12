#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class TerraPartyChecks
{
    internal static void Live(int pid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var window = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-party-check-"+Guid.NewGuid(), "prefs.json"));
            try
            {
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var canvas = (MapCanvas)window.FindName("Overview");
                window.Show();
                Wait(() => session.GetValue(window) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    canvas.Map is { Level: 1, Geometry: not null }, "exact Terra town session");
                var map = canvas.Map!;
                Need(map.Tiles.Contains(Mm3DosMap.FountainPit) &&
                    map.Floor(Mm3DosMap.FountainPit) == DungeonTileFeature.Pit, "the native city pit has its marker");
                ((Button)window.FindName("GameOptionsButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ((Button)window.FindName("BookOneGuideButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var guide = window.OwnedWindows.OfType<TerraGuideWindow>().Single();
                var tabs = (TabControl)guide.Content;
                tabs.SelectedIndex = 5;
                var panel = (TerraPartySpellPanel)((ScrollViewer)((TabItem)tabs.Items[5]).Content).Content;
                var characters = panel.Children.OfType<ComboBox>().Single();
                Wait(() => characters.Items.Count == 6, "six characters in the isolated Level-10 party");
                var rows = panel.Children.OfType<StackPanel>().Last();
                string[] Texts() => rows.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
                characters.SelectedIndex = 5;
                Need(Texts().Length == 17 && Texts().Contains("Current spell points: 90") &&
                    Texts().Contains("Energy Blast · 10 SP + 1 gem(s)") && !Texts().Any(x => x.Contains("First Aid")),
                    "Kastore matches the native eight spells, current spell points and scaled spell cost");
                characters.SelectedIndex = 4;
                Need(Texts().Length == 21 && Texts().Contains("Current spell points: 100") &&
                    Texts().Contains("First Aid · 1 SP") && !Texts().Any(x => x.Contains("Energy Blast")),
                    "Resurectra matches the native ten spells and does not inherit Kastore's list");
                characters.SelectedIndex = 1;
                Need(Texts().SequenceEqual(new[] { "This class does not cast spells." }), "non-caster shows no spell rows");
                guide.SetPartySpells([]);
                Need(characters.Items.Count == 0 && Texts().Single().Contains("No reliable party data"),
                    "missing evidence clears the live list");
                Console.WriteLine("PASS Terra live: explored city pit marker; exact native caster lists and points; no caster carryover; fail closed.");
                Console.WriteLine("READY: leave the native spell dialog, then enter the pit in front of the party.");
                Wait(() => session.GetValue(window) is DosBoxEobSession caveSession &&
                    caveSession.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    canvas.Map is { Level: 6, Geometry: not null } cave &&
                    cave.Tiles.Contains(Mm3DosMap.FountainReturnLadder), "exact native cavern and explored ladder", 90);
                var underground = canvas.Map!;
                Need(underground.Floor(Mm3DosMap.FountainReturnLadder) == DungeonTileFeature.StairsUp &&
                    !MapCanvas.TerraGateLegendStates(underground).Any(), "ladder is shown without a stale city gate");
                Need(underground.Tiles.Contains(Mm3DosMap.FountainReturnLadder), "the ladder cannot be drawn through unexplored fog");
                Console.WriteLine("PASS native pit descent with Companion open: explored cavern ladder, no stale city gate.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Terra party checks failed.", error);
    }

    private static void Wait(Func<bool> ready, string fail, int seconds = 12)
    {
        if (ready()) return;
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        var clock = Stopwatch.StartNew();
        timer.Tick += (_, _) => { if (ready() || clock.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
        timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
        Need(ready(), fail);
    }

    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
