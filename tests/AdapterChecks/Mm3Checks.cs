#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class Mm3Checks
{
    internal static void Probe(int pid, int tx = -1, int ty = -1)
    {
        using var process = Process.GetProcessById(pid);
        using var session = DosBoxEobSession.TryConnectMm3(process) ?? throw new InvalidOperationException("No valid MM III session.");
        if (!session.TryReadMap(out var pos, out var map)) throw new InvalidOperationException("No active MM III map.");
        Console.WriteLine($"Terra area={pos.Level} block={pos.Block} facing={pos.Facing}; native visits={map.SurfaceVisited?.Count ?? Enumerable.Range(0, 1024).Count(map.WasVisited)}");
        if (tx == -3)
        {
            var group = session.ReadTerraPartySpells();
            Need(group.Length > 0, "Recognized Terra party is required.");
            foreach (var member in group)
                Console.WriteLine($"{member.Slot + 1} {member.Name}: {member.SpellPoints} SP; {string.Join(", ", member.Spells.Select(s => s.Spell.Id))}");
            return;
        }
        if (tx == -2)
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var snapshot = (byte[])typeof(DosBoxEobSession).GetField("mm3Snapshot", Hidden)!.GetValue(session)!;
            bool german = (bool)typeof(DosBoxEobSession).GetField("mm3German", Hidden)!.GetValue(session)!;
            int shift = german ? 10699 : 0;
            int size = pos.Level is >= 11 and <= 23 ? 32 : 16;
            int bx = pos.Block % 32, by = size - 1 - pos.Block / 32;
            for (int y = Math.Max(0, by - 2); y <= Math.Min(size - 1, by + 2); y++)
            for (int x = Math.Max(0, bx - 2); x <= Math.Min(size - 1, bx + 2); x++)
            {
                int section = size == 32 ? y / 16 * 2 + x / 16 : snapshot[27173 - shift];
                int at = 27195 - shift + section * 832 + ((y % 16) * 16 + x % 16) * 2;
                Console.WriteLine($"({x},{y}) SW={snapshot[at]:X2}, NE={snapshot[at + 1]:X2}");
            }
            return;
        }
        if (tx < 0) return;
        if (pos.Level != 1 || tx > 15 || ty is < 0 or > 15) throw new InvalidOperationException("Expected a Fountain Head coordinate.");
        int goal = (15 - ty) * 32 + tx;
        var q = new Queue<(int Block, int Dir, string Keys)>();
        var seen = new HashSet<(int, int)>();
        q.Enqueue((pos.Block, (int)pos.Facing, ""));
        while (q.TryDequeue(out var current))
        {
            var (block, dir, keys) = current;
            if (!seen.Add((block, dir))) continue;
            if (block == goal) { Console.WriteLine(keys.Trim()); return; }
            q.Enqueue((block, (dir + 3) & 3, keys + " Left"));
            q.Enqueue((block, (dir + 1) & 3, keys + " Right"));
            int x = block % 32, y = block / 32;
            var (dx, dy) = dir switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
            if (x + dx is < 0 or > 15 || y + dy is < 0 or > 15 ||
                map.EdgeAt(new System.Drawing.Point(x, y), (DungeonFacing)dir) != DungeonEdge.Open)
                continue;
            q.Enqueue((block + dy * 32 + dx, dir, keys + " Up"));
        }
        throw new InvalidOperationException("No open route; doors and event scripts are intentionally not guessed.");
    }

    internal static void Transition()
    {
        DungeonPosition Position(int level, int block)
        {
            if (!DungeonPosition.TryDecode(level, block, 2, out var result, Mm3DosMap.MapLimit,
                    XeenSession.SurfaceWidth * XeenSession.SurfaceHeight))
                throw new InvalidOperationException("Bad transition test data.");
            return result;
        }
        var guard = new Mm3TransitionGuard();
        var town = Position(1, 484);
        var ghost = Position(514, 1444);
        var arrival = Position(514, 585);
        if (!guard.Hold(town, ghost, 1000) || !guard.Hold(town, ghost, 2100) || !guard.Hold(town, arrival, 2200) ||
             !guard.Hold(town, arrival, 2450) || guard.Hold(town, arrival, 2700) ||
             guard.Hold(arrival, Position(514, 681), 2800))
            throw new InvalidOperationException("A mixed-area sample became an explored square or normal movement was delayed.");
        Console.WriteLine("PASS Terra holds mixed town/overworld samples without blocking movement on a settled map.");
    }

    internal static void Library(int? pid = null, int liveArea = 6)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-library-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var game = type.GetField("game", hidden)!;
                var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(ui)!;
                var draft = type.GetProperty("Mm3Draft", hidden)!;
                var archive = type.GetProperty("CurrentExploration", hidden)!;
                if (pid != null)
                {
                    ui.Show();
                    var pos = type.GetField("position", hidden)!;
                    var live = type.GetField("live", hidden)!;
                    var session = type.GetField("session", hidden)!;
                    bool Ready() => game.GetValue(ui)?.ToString() == "Mm3" && live.GetValue(ui) is true &&
                        pos.GetValue(ui) is DungeonPosition x && x.Level == liveArea && session.GetValue(ui) is DosBoxEobSession dos &&
                        dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true;
                    var f = new DispatcherFrame();
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    var elapsed = Stopwatch.StartNew();
                    t.Tick += (_,_) => { if (Ready() || elapsed.Elapsed.TotalSeconds > 12) f.Continue = false; };
                    t.Start(); Dispatcher.PushFrame(f); t.Stop();
                    Need(Ready(), "The exact GOG process must already be in the requested area.");
                    Need(maps[liveArea].Tiles.Count > 0 && ((MapCanvas)ui.FindName("Overview")).Map?.Level == liveArea,
                        "The Companion live panel must display explored tiles for the native area.");
                    CheckPicker(ui, [liveArea]);
                    Console.WriteLine($"PASS Terra live map and library: area {liveArea}, explored {maps[liveArea].Tiles.Count}, correct DOSBox PID.");
                    return;
                }
                type.GetMethod("SwitchGame", hidden)!.Invoke(ui, [Enum.Parse(game.FieldType, "Mm3")]);
                ui.BeginMm3Run("fixture-A");
                foreach (var (level, block) in new[] { (1, 322), (6, 65) })
                {
                    var map = maps[level] = new LevelMap { Level = level };
                    map.Tiles.Add(block);
                }
                ((MainWindow.Exploration)draft.GetValue(ui)!).Notes["6:65"] = "previous party";
                CheckPicker(ui, [1, 6]);
                ui.BeginMm3Run("fixture-B");
                Need(maps.Count == 0 && ((MainWindow.Exploration)draft.GetValue(ui)!).Notes.Count == 0,
                    "New emulator must not inherit maps or notes.");
                Need(((MainWindow.Exploration)archive.GetValue(ui)!).Notes.GetValueOrDefault("6:65") == "previous party",
                    "Earlier notes must stay in the archive.");
                maps[1] = new LevelMap { Level = 1 };
                maps[1].Tiles.Add(322);
                CheckPicker(ui, [1], expectArchive: true);
                Console.WriteLine("PASS Terra library defaults to the current run. Archive and reference maps open on separate opt-ins.");
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }

    internal static void LiveRewind(int pid)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-rewind-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var game = type.GetField("game", hidden)!;
                var live = type.GetField("live", hidden)!;
                var session = type.GetField("session", hidden)!;
                var pos = type.GetField("position", hidden)!;
                var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(ui)!;
                var draft = type.GetProperty("Mm3Draft", hidden)!;
                var history = type.GetProperty("CurrentExploration", hidden)!;
                var overview = (MapCanvas)ui.FindName("Overview");
                bool At(int level) => game.GetValue(ui)?.ToString() == "Mm3" && live.GetValue(ui) is true &&
                    pos.GetValue(ui) is DungeonPosition x && x.Level == level && session.GetValue(ui) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true;
                void WaitFor(Func<bool> ready, string fail)
                {
                    if (ready()) return;
                    var f = new DispatcherFrame();
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    var elapsed = Stopwatch.StartNew();
                    t.Tick += (_,_) => { if (ready() || elapsed.Elapsed.TotalSeconds > 120) f.Continue = false; };
                    t.Start(); Dispatcher.PushFrame(f); t.Stop();
                    Need(ready(), fail);
                }
                ui.Show();
                WaitFor(() => At(1) && maps[1].Tiles.Count > 10, "Expected the progressed town.");
                Console.WriteLine("READY progressed town. Enter the cavern normally.");
                WaitFor(() => At(6) && maps[6].Tiles.Count > 10, "Expected the cavern.");
                CheckPicker(ui, [1, 6]);
                ((MainWindow.Exploration)draft.GetValue(ui)!).Notes["6:65"] = "Cavern QA note";
                Console.WriteLine($"PASS cavern and town are separate live maps; {maps[6].Tiles.Count} cave squares. Return to town.");
                WaitFor(() => At(1) && maps[1].Tiles.Count > 10, "Expected to be back in town.");
                Console.WriteLine("READY returned to town. Load the early QA slot using the original menu.");
                WaitFor(() => At(1) && pos.GetValue(ui) is DungeonPosition { Block: 322 } && maps[1].Tiles.Count < 100 && !maps.ContainsKey(6), "Expected live cave to disappear after native rewind.");
                CheckPicker(ui, [1], expectArchive: true);
                var stored = (MainWindow.Exploration)history.GetValue(ui)!;
                Need(stored.Notes.GetValueOrDefault("6:65") == "Cavern QA note", "Only the archive should retain the later note.");
                var map = type.GetMethod("RestoreMap", hidden | BindingFlags.Static)!.Invoke(null, [stored, 6, stored.Maps[6]]);
                type.GetMethod("ShowLibraryPreview", hidden)!.Invoke(ui, [map]);
                Need(overview.Map?.Level == 6, "The historical cavern must remain accessible as a preview.");
                type.GetMethod("ReturnToCurrentMap", hidden)!.Invoke(ui, [ui.FindName("CurrentMapButton"), new RoutedEventArgs()]);
                Need(overview.Map?.Level == 1, "Back to current map must return to Fountain Head.");
                Console.WriteLine($"PASS native rewind in the exact DOSBox: {maps[1].Tiles.Count} live city squares, cavern and its note archive-only, back to live works.");
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }

    internal static void SaveObserverChecks()
    {
        string p = Path.Combine(Path.GetTempPath(), "terra-transaction-qa-" + Guid.NewGuid());
        Directory.CreateDirectory(p);
        var epoch = DateTime.UtcNow.AddMinutes(-2);
        var a = new byte[207507]; var b = new byte[207507]; var c = new byte[207507];
        var partyA = new byte[] { 6, 6, 0, 14, 18, 8, 11, 6, 255, 255, 2, 2, 5, 1 };
        var partyB = new byte[] { 6, 6, 0, 14, 18, 8, 11, 6, 255, 255, 1, 15, 29, 11 };
        var partyC = new byte[] { 6, 6, 0, 14, 18, 8, 11, 6, 255, 255, 0, 1, 13, 6 };
        partyA.CopyTo(a, Mm3SaveObserver.SaveParty);
        partyB.CopyTo(b, Mm3SaveObserver.SaveParty);
        partyC.CopyTo(c, Mm3SaveObserver.SaveParty);
        DungeonPosition Position(int level, int block, int face)
        {
            Need(DungeonPosition.TryDecode(level, block, face, out var pos, Mm3DosMap.MapLimit), "Invalid fixture pose.");
            return pos;
        }
        var aPos = Position(1, 322, 1); var bPos = Position(11, 79, 2); var cPos = Position(6, 65, 0);
        void Put(string name, byte[] bytes, int seconds)
        {
            string f = Path.Combine(p, name);
            File.WriteAllBytes(f, bytes);
            File.SetLastWriteTimeUtc(f, epoch.AddSeconds(seconds));
        }
        Put("SAVE01.MM3", b, 5); Put("SAVE02.MM3", c, 5); Put("SAVE03.MM3", c, 5);
        var observer = new Mm3SaveObserver(p, epoch);
        Need(observer.Poll(partyA, aPos, 1000, false) == null, "A new folder cannot invent a receipt.");
        Put("MM3.CUR", a, 15); Put("SAVE00.MM3", a, 16);
        Need(observer.Poll(partyA, aPos, 1200, false) == null, "Wait for a complete write.");
        Need(observer.Poll(partyA, aPos, 1700, false) is { Kind: Mm3SaveObserver.Action.Saved, Key: not null },
            "A new numbered file identical to CUR is a save.");
        Put("MM3.CUR", b, 22);
        Need(observer.Poll(partyB, aPos, 2000, false) == null &&
             observer.Poll(partyB, aPos, 2600, false) == null,
            "Do not match B while the mapper still sees A's geometry.");
        Need(observer.Poll(partyB, bPos, 2900, false) is { Kind: Mm3SaveObserver.Action.Loaded, Key: not null },
            "The existing exact slot becomes a load after the pose agrees.");
        Put("MM3.CUR", c, 34);
        Need(observer.Poll(partyC, cPos, 3100, false) == null &&
             observer.Poll(partyC, cPos, 3800, false) is { Kind: Mm3SaveObserver.Action.Ambiguous, Key: null },
            "Byte-identical duplicates are not assigned somebody else's note.");
        Console.WriteLine("PASS Terra transaction guard: stable file, independent native pose, duplicate fail-closed.");
    }

    internal static void ColdReload(int pid, string profile, int area, string note)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(profile);
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var draft = type.GetProperty("Mm3Draft", hidden)!;
                var at = type.GetField("position", hidden)!;
                var session = type.GetField("session", hidden)!;
                var overview = (MapCanvas)ui.FindName("Overview");
                bool Ready() => session.GetValue(ui) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true &&
                    at.GetValue(ui) is DungeonPosition { Level: var level } && level == area &&
                    ((MainWindow.Exploration)draft.GetValue(ui)!).Notes.Values.SequenceEqual(new[] { note }) &&
                    overview.Map is { Level: var shown } && shown == area &&
                    overview.Map.Notes.Values.SequenceEqual(new[] { note });
                ui.Show();
                var f = new DispatcherFrame();
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                var elapsed = Stopwatch.StartNew();
                t.Tick += (_,_) => { if (Ready() || elapsed.Elapsed.TotalSeconds > 65) f.Continue = false; };
                t.Start(); Dispatcher.PushFrame(f); t.Stop();
                Need(Ready(), "No confirmed restore of the exact slot after DOSBox and Mapper restart.");
                Console.WriteLine($"PASS cold restart: native area {area} only restored its confirmed checkpoint note.");
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }

    internal static void SaveCycle(int pid, int caveArea = 11)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-save-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var game = type.GetField("game", hidden)!;
                var live = type.GetField("live", hidden)!;
                var session = type.GetField("session", hidden)!;
                var pos = type.GetField("position", hidden)!;
                var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(ui)!;
                var draftProp = type.GetProperty("Mm3Draft", hidden)!;
                var prefs = (MainWindow.Preferences)type.GetField("settings", hidden)!.GetValue(ui)!;
                MainWindow.Exploration Draft() => (MainWindow.Exploration)draftProp.GetValue(ui)!;
                bool At(int level) => game.GetValue(ui)?.ToString() == "Mm3" && live.GetValue(ui) is true &&
                    pos.GetValue(ui) is DungeonPosition x && x.Level == level && session.GetValue(ui) is DosBoxEobSession dos &&
                    dos.Mm3ProcessKey?.StartsWith(pid + ":", StringComparison.Ordinal) == true;

                void WaitFor(Func<bool> ready, string fail)
                {
                    if (ready()) return;
                    var f = new DispatcherFrame();
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    var elapsed = Stopwatch.StartNew();
                    t.Tick += (_,_) => { if (ready() || elapsed.Elapsed.TotalSeconds > 120) f.Continue = false; };
                    t.Start(); Dispatcher.PushFrame(f); t.Stop();
                    Need(ready(), fail);
                }
                void SetDraft(int area, string note, string category)
                {
                    int block = ((DungeonPosition)pos.GetValue(ui)!).Block;
                    Draft().Notes[$"{area}:{block}"] = note;
                    Draft().Categories[$"{area}:{block}"] = category;
                    maps[area].Notes[block] = note;
                    maps[area].Categories[block] = category;
                }
                string? previousCheck = null;
                bool Restored(int area, string note, string category)
                {
                    if (!At(area) || pos.GetValue(ui) is not DungeonPosition p) return false;
                    string key = $"{area}:{p.Block}";
                    string check = $"area {area} block {p.Block}; maps {string.Join(",", maps.Keys)}; draft {Draft().Notes.GetValueOrDefault(key)} {Draft().Categories.GetValueOrDefault(key)}; visible {maps[area].Notes.GetValueOrDefault(p.Block)} {maps[area].Categories.GetValueOrDefault(p.Block)}";
                    if (check != previousCheck) { Console.WriteLine(check); previousCheck = check; }
                    return Draft().Notes.Count == 1 && Draft().Notes.GetValueOrDefault(key) == note &&
                        Draft().Categories.GetValueOrDefault(key) == category &&
                        maps[area].Notes.GetValueOrDefault(p.Block) == note &&
                        maps[area].Categories.GetValueOrDefault(p.Block) == category;
                }

                ui.Show();
                WaitFor(() => At(1), "Expected A in town.");
                // Let the first native receipt settle before entering test notes.
                var initial = new DispatcherFrame();
                var delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                delay.Tick += (_,_) => initial.Continue = false;
                delay.Start(); Dispatcher.PushFrame(initial); delay.Stop();
                Need(maps.Keys.SequenceEqual(new[] { 1 }), "A begins with only the native town.");
                SetDraft(1, "Terra checkpoint A", "? Unklar");
                Console.WriteLine("READY A: save the current city slot with Tab + S.");
                WaitFor(() => prefs.Mm3Checkpoints.Values.Any(e => e.Notes.Values.Contains("Terra checkpoint A")),
                    "The first native save did not create an exact checkpoint.");
                var a = prefs.Mm3Checkpoints.Single(e => e.Value.Notes.Values.Contains("Terra checkpoint A"));
                Console.WriteLine($"PASS saved A, slot {a.Key.Split('|')[1]}; now load the distinct B slot.");
                  WaitFor(() => At(caveArea) && Draft().Notes.Count == 0 && !maps.ContainsKey(1), "The unsaved B slot should not inherit the city note.");
                  SetDraft(caveArea, "Terra checkpoint B", "! Wichtig");
                  Console.WriteLine("READY B: save the current cavern slot with Tab + S.");
                WaitFor(() => prefs.Mm3Checkpoints.Values.Any(e => e.Notes.Values.Contains("Terra checkpoint B")),
                    "The second native save did not create an exact checkpoint.");
                var b = prefs.Mm3Checkpoints.Single(e => e.Value.Notes.Values.Contains("Terra checkpoint B"));
                Need(a.Key.Split('|')[1] != b.Key.Split('|')[1], "Different slots were required.");
                Console.WriteLine($"PASS saved B, slot {b.Key.Split('|')[1]}; reload A.");
                  WaitFor(() => Restored(1, "Terra checkpoint A", "? Unklar") && !maps.ContainsKey(caveArea),
                    "A failed to restore exactly its note and map set.");
                Console.WriteLine("PASS loaded A, only A note and town. Now reload B.");
                  WaitFor(() => Restored(caveArea, "Terra checkpoint B", "! Wichtig") && !maps.ContainsKey(1),
                    "B failed to restore exactly its note and map set.");
                Console.WriteLine("PASS reloaded B, only B note and cavern. Now load the unbound slot.");
                  WaitFor(() => At(1) && Draft().Notes.Count == 0 && !maps.ContainsKey(caveArea),
                    "Unbound slot must show no bound notes.");
                Console.WriteLine("PASS native A/B/A/B/unbound: both localized map views, matching notes and independent symbols.");
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }

    private static void CheckPicker(MainWindow ui, int[] active, bool expectArchive = false)
    {
        var entries = ui.Mm3LibraryEntries();
        Need(entries.Where(e => e.Explored && !e.Archived).Select(e => e.Level).SequenceEqual(active),
            "Only explored maps of the active playthrough are live.");
        var picker = new MapLibraryWindow("Terra", entries, english: true, hideReferencesByDefault: true);
        try
        {
            var root = (DockPanel)picker.Content;
            var filters = root.Children.OfType<StackPanel>().Single();
            var list = root.Children.OfType<ListBox>().Single();
            Need(list.Items.Cast<MapLibraryWindow.Entry>().Select(e => e.Level).SequenceEqual(active),
                "Only current maps appear by default.");
            if (expectArchive)
            {
                var history = filters.Children.OfType<CheckBox>().Single(c => c.Name == "ShowArchivedMaps");
                history.IsChecked = true;
                Need(list.Items.Cast<MapLibraryWindow.Entry>().Any(e => e.Level == 6 && e.Archived),
                    "The former cavern must be explicitly available through the archive filter.");
                history.IsChecked = false;
            }
            filters.Children.OfType<CheckBox>().Single(c => c.Name == "ShowReferenceMaps").IsChecked = true;
            Need(list.Items.Cast<MapLibraryWindow.Entry>().Any(e => !e.Explored) &&
                list.Items.Cast<MapLibraryWindow.Entry>().All(e => !e.Archived),
                "Reference and archive filters must be independent.");
        }
        finally { picker.Close(); }
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void Labels()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var ui = new MainWindow(Path.Combine(Path.GetTempPath(), "terra-qa-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var game = type.GetField("game", hidden)!;
                type.GetMethod("SwitchGame", hidden)!.Invoke(ui, [Enum.Parse(game.FieldType, "Mm3")]);
                var menu = (ComboBox)ui.FindName("UiLanguagePicker");
                var notes = (ComboBox)ui.FindName("NoteLanguage");
                var mapLabel = type.GetMethod("MapLabel", hidden)!;
                string Label() => (string)mapLabel.Invoke(ui, [Mm3DosMap.Overworld])!;
                menu.SelectedIndex = 1; notes.SelectedIndex = 0;
                if (Label() != "Overworld") throw new InvalidOperationException("English UI must use the English name, regardless of the note language.");
                menu.SelectedIndex = 0; notes.SelectedIndex = 1;
                if (Label() != "Oberwelt") throw new InvalidOperationException("German UI must use the German name, regardless of the note language.");
                Console.WriteLine("PASS Terra labels follow the interface, not the independent reference-note language.");
            }
            catch (Exception ex) { error = ex; }
            finally { ui.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }
}
