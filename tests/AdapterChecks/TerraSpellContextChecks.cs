#nullable enable
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class TerraSpellContextChecks
{
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint pid);

    internal static void Live(int pid, bool englishGame = false, bool englishCombat = false, bool germanCombat = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-context-" + Guid.NewGuid(), "prefs.json"));
            try
            {
                ui.Show();
                TerraSpellHelpWindow? Help() => ui.OwnedWindows.OfType<TerraSpellHelpWindow>().SingleOrDefault(w => w.IsVisible);
                void Wait(Func<bool> done, string label)
                {
                    var frame = new DispatcherFrame();
                    var watch = Stopwatch.StartNew();
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (_, _) => { if (done() || watch.Elapsed.TotalSeconds > 120) frame.Continue = false; };
                    timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
                    if (!done()) throw new InvalidOperationException(label);
                    Console.WriteLine("PASS " + label);
                }
                void Spell(string name, string spell, int cost, int gems, int available)
                {
                    Wait(() => Help()?.Selection is { } s && s.Character == name && s.Spell.Id == spell &&
                        s.Cost == cost && s.Gems == gems && s.Available == available, $"{name}: {spell} {cost}/{gems}, {available} SP");
                    GetWindowThreadProcessId(GetForegroundWindow(), out var foreground);
                    if (foreground != pid || Help()!.ShowActivated || Help()!.Selection!.Spell.EffectDe.Length < 8)
                        throw new InvalidOperationException("The selected spell must show details without taking game focus.");
                }
                if (germanCombat)
                {
                    Console.WriteLine("READY: DE combat, Sir Canegm Zaubern > Neu, row 4 marked.");
                    Spell("Sir Canegm", "FlyingFist", 2, 0, 25);
                    Wait(() => ((MapCanvas)ui.FindName("Overview")).Map?.Level == Mm3DosMap.Overworld,
                        "German combat caster is on the live overworld");
                    Console.WriteLine("READY: mark row 1 (Licht); then Escape twice without casting.");
                    Spell("Sir Canegm", "Light", 1, 0, 25);
                    Wait(() => Help() == null, "cancelling the German combat spell selection clears help");
                    return;
                }
                if (englishCombat)
                {
                    Console.WriteLine("READY: EN combat, Kastore Cast > New, row 4 marked.");
                    Spell("Kastore", "ElementalArrow", 2, 0, 9);
                    Wait(() => ((MapCanvas)ui.FindName("Overview")).Map?.Level == Mm3DosMap.Overworld,
                        "the active combat caster is on the live overworld");
                    Console.WriteLine("READY: mark row 1 (Light); then Escape twice without casting.");
                    Spell("Kastore", "Light", 1, 0, 9);
                    Wait(() => Help() == null, "cancelling combat spell selection leaves no stale help");
                    return;
                }
                if (englishGame)
                {
                    Console.WriteLine("READY: EN stock game, Kastore Cast > New, row 4 marked.");
                    Spell("Kastore", "ElementalArrow", 2, 0, 9);
                    Console.WriteLine("READY: mark row 3, then wait for the comparison.");
                    Spell("Kastore", "DetectMagic", 1, 0, 9);
                    Console.WriteLine("READY: Escape once; Light must remain ready, then switch to F5.");
                    Spell("Kastore", "Light", 1, 0, 9);
                    Spell("Resurectra", "FirstAid", 1, 0, 8);
                    Console.WriteLine("READY: return to the map and reload EN slot 1; then reopen Cast and F5.");
                    Wait(() => Help() == null, "closing the English cast menu clears the spell");
                    Spell("Resurectra", "Light", 1, 0, 8);
                    return;
                }
                Console.WriteLine("READY: start with Resurectra in Zaubern > Neu, with the third row selected (First Aid).");
                Spell("Resurectra", "FirstAid", 1, 0, 100);
                Console.WriteLine("READY: in the same list, mark row 7 (Sparks), don't confirm.");
                Spell("Resurectra", "Sparks", 10, 1, 100);
                Console.WriteLine("READY: confirm the selection, switch caster with F6.");
                Spell("Kastore", "EnergyBlast", 10, 1, 90);
                Console.WriteLine("READY: open Neu and mark row 4 in Kastore's list.");
                Spell("Kastore", "ElementalArrow", 2, 0, 90);
                Console.WriteLine("READY: Escape twice; native help must disappear.");
                Wait(() => Help() == null, "closing the native menu clears contextual help");
                Console.WriteLine("READY: enter the pit in front of the party and confirm (Up, J).");
                Wait(() => ((MapCanvas)ui.FindName("Overview")).Map?.Level == 6 && Help() == null,
                    "entering Fountain Head Cavern keeps the closed help out of view");
                Console.WriteLine("READY: Tab, load slot 5. Stop at the normal map.");
                Wait(() => ((MapCanvas)ui.FindName("Overview")).Map?.Level == 1 && Help() == null,
                    "native save reload to Fountain Head leaves no old spell");
                Console.WriteLine("READY: open Zaubern once more and F5 (original ready spell First Aid).");
                Spell("Resurectra", "FirstAid", 1, 0, 100);
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Terra native contextual spell help failed.", error);
    }
}
