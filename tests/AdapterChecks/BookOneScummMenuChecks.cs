#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BookOneScummMenuChecks
{
    internal static void Live(string folder, int expectedPid, bool manual = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? main = null;
            try
            {
                var entries = new[] {
                    (Slot: 2, Area: 1, Block: 392, Count: 1, Note: "Slot A"),
                    (Slot: 1, Area: 6, Block: 494, Count: 1, Note: "Cave slot"),
                    (Slot: 3, Area: 1, Block: 360, Count: 2, Note: "Slot B"),
                    (Slot: 3, Area: 1, Block: 360, Count: 2, Note: "Slot B")
                };
                string path(int slot) => Path.Combine(folder, $"mm1qa.{slot:000}");
                main = new MainWindow(Path.Combine(folder, Guid.NewGuid() + ".json"));
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var settings = type.GetField("settings", flags)!.GetValue(main);
                var notes = (Dictionary<string, MainWindow.Exploration>)settings!.GetType().GetProperty("EobSaveNotes")!.GetValue(settings)!;
                foreach (var e in entries.Take(3))
                {
                    var save = BookOneScummCheckpoint.Read(path(e.Slot)) ?? throw new InvalidDataException("Expected a native test slot.");
                    notes[save.Key] = new() { Notes = new() { [$"{e.Area}:{(e.Area == 1 ? 392 : e.Block)}"] = e.Note } };
                }
                var session = type.GetField("session", flags)!;
                var position = type.GetField("position", flags)!;
                var draft = type.GetProperty("BookOneDraft", flags)!;
                var canvas = (MapCanvas)main.FindName("Overview");
                var watch = Stopwatch.StartNew();
                var frame = new DispatcherFrame();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
                int step = -1;
                bool success = false;
                string last = "";
                BookOneScummVmSession? initial = null;
                string? manualKey = null;
                void SetDraft(LevelMap map, int tile, string marker)
                {
                    map.Notes[tile] = marker;
                    ((MainWindow.Exploration)draft.GetValue(main)!).Notes[$"{map.Level}:{tile}"] = marker;
                }
                timer.Tick += (_, _) =>
                {
                    if (watch.Elapsed.TotalSeconds > 340) { frame.Continue = false; return; }
                    if (session.GetValue(main) is not BookOneScummVmSession live ||
                        !live.ProcessKey.StartsWith($"scumm-mm1:{expectedPid}:", StringComparison.Ordinal) ||
                        position.GetValue(main) is not DungeonPosition at || canvas.Map is not { } map) return;
                    last = $"{at.Level}/{at.Block}: {map.Tiles.Count} ({string.Join(", ", map.Notes.Values)})";
                    if (initial != null && !ReferenceEquals(initial, live)) { frame.Continue = false; return; }
                    if (step < 0 && at.Level == 1 && at.Block == 360)
                    {
                        initial = live;
                        if (manual)
                        {
                            if (File.Exists(path(5))) throw new InvalidOperationException("The isolated test slot 5 must be free.");
                            SetDraft(map, 392, "manual save one");
                            step = 10;
                            Console.WriteLine("READY MM1: save manually in slot 5.");
                            return;
                        }
                        SetDraft(map, 392, "unsaved draft");
                        step = 0;
                        Console.WriteLine("READY MM1: load slots 2, 1, 3, then reload 3.");
                        return;
                    }
                    if (manual)
                    {
                        if (step == 10 && BookOneScummCheckpoint.Read(path(5)) is { } first &&
                            notes.GetValueOrDefault(first.Key)?.Notes.GetValueOrDefault("1:392") == "manual save one")
                        {
                            manualKey = first.Key;
                            step = 11;
                            SetDraft(map, 392, "manual save two");
                            Console.WriteLine("PASS MM1 first manual save; overwrite slot 5.");
                        }
                        else if (step == 11 && BookOneScummCheckpoint.Read(path(5)) is { } second && second.Key != manualKey &&
                            notes.GetValueOrDefault(second.Key)?.Notes.GetValueOrDefault("1:392") == "manual save two")
                        {
                            if (notes.GetValueOrDefault(manualKey!)?.Notes.GetValueOrDefault("1:392") != "manual save one")
                                throw new InvalidOperationException("Overwriting a slot changes its previous note set.");
                            step = 12;
                            SetDraft(map, 392, "unsaved manual edit");
                            Console.WriteLine("PASS MM1 manual overwrite stored a separate exact note; reload slot 5.");
                        }
                        else if (step == 12 && map.Notes.GetValueOrDefault(392) == "manual save two")
                        {
                            success = true;
                            frame.Continue = false;
                            Console.WriteLine("PASS MM1 native manual save, overwrite, and exact note reload in one running session.");
                        }
                        return;
                    }
                    if (step >= 0 && step < entries.Length)
                    {
                        var e = entries[step];
                        int marker = e.Area == 1 ? 392 : e.Block;
                        if (at.Level != e.Area || at.Block != e.Block || map.Tiles.Count != e.Count ||
                            map.Notes.GetValueOrDefault(marker) != e.Note) return;
                        var library = main.EobLibraryEntries().Where(row => !row.Archived).Select(row => row.Level).Order().ToArray();
                        if (!library.SequenceEqual(e.Area == 6 ? new[] { 1, 6 } : new[] { 1 })) return;
                        Console.WriteLine($"PASS MM1 live menu slot {e.Slot}: position {at.Level}/{at.Block}, {e.Count} tiles, exact note, real library.");
                        ++step;
                        if (step == 3) SetDraft(map, 392, "same-slot unsaved draft");
                        if (step == 4)
                        {
                            SetDraft(map, 392, "native autosave note");
                            Console.WriteLine("READY MM1: waiting for native .000 and its stored note.");
                        }
                        return;
                    }
                    if (step == 4 && BookOneScummCheckpoint.Read(path(0)) is { } auto &&
                        notes.GetValueOrDefault(auto.Key)?.Notes.GetValueOrDefault("1:392") == "native autosave note")
                    {
                        // ScummVM can autosave immediately before reading slot 0.
                        // Use the identical read-only test revision in a free slot.
                        if (File.Exists(path(4))) throw new InvalidOperationException("The isolated test slot 4 must be free.");
                        File.Copy(path(0), path(4));
                        if (BookOneScummCheckpoint.Read(path(4))?.Key != auto.Key)
                        {
                            File.Delete(path(4));
                            return;
                        }
                        step = 5;
                        SetDraft(map, 392, "post-autosave unsaved edit");
                        Console.WriteLine("PASS MM1 native autosave note stored; load its verified copy in slot 4.");
                    }
                    else if (step == 5 && map.Notes.GetValueOrDefault(392) == "native autosave note")
                    {
                        success = true;
                        frame.Continue = false;
                        Console.WriteLine("PASS MM1 native autosave reload restores note without restarting Mapper or emulator.");
                    }
                };
                main.Show();
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (!success) throw new InvalidOperationException($"MM1 live menu test stopped at step {step}: {last}");
            }
            catch (Exception ex) { error = ex; }
            finally { main?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }
}
