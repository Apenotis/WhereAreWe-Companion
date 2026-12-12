#nullable enable
using System.IO;
using System.Text;
using WhereAreWe.EyeOfTheBeholder;

internal static class AesopGogSlotSignalChecks
{
    internal static void Run()
    {
        const int all = (1 << 14) - 1;
        int loads = all ^ (1 << 2);
        Assert(AesopGogSlotSignal.IsRestore(loads, 0, 3), "Slot 02 restore");
        Assert(AesopGogSlotSignal.IsRestore(loads, 0, 3), "Same slot restore, new file burst");
        Assert(!AesopGogSlotSignal.IsRestore(loads, 0, 4), "Wrong active level");
        Assert(!AesopGogSlotSignal.IsRestore(1 << 2, 0, 3), "Ordinary level write");
        Assert(!AesopGogSlotSignal.IsRestore(0, 0, 3), "Movement or cancelled menu");
        Assert(!AesopGogSlotSignal.IsRestore(loads, 1 << 4, 3), "Overlapping save/restore");
        Assert(AesopGogSlotSignal.IsSave(0, 1 << 4, all, 5, true, true), "Complete slot 05 save");
        Assert(!AesopGogSlotSignal.IsSave(0, 1 << 4, all, 5, false, true), "Incomplete items");
        Assert(!AesopGogSlotSignal.IsSave(0, 1 << 4, all, 4, true, true), "Wrong slot");
        Assert(!AesopGogSlotSignal.IsSave(0, 1 << 4, loads, 5, true, true), "Incomplete levels");
        var region = new byte[256];
        Write(region, 3, "ITEMS_02.BIN");
        Write(region, 25, "LVL14_02.BIN");
        Assert(AesopGogSlotSignal.FindSlotPair(region, out _) == -1, "Unrelated menu filenames");
        Write(region, 99, "ITEMS_03.BIN");
        Write(region, 143, "LVL14_03.BIN");
        Assert(AesopGogSlotSignal.FindSlotPair(region, out int slot) == 99 && slot == 3, "Live pair");
        Write(region, 143, "LVL14_04.BIN");
        Assert(AesopGogSlotSignal.FindSlotPair(region, out _) == -1, "Partially updated pair");
        Write(region, 143, "LVL14_03.BIN");
        Write(region, 180, "ITEMS_12.BIN");
        Write(region, 224, "LVL14_12.BIN");
        Assert(AesopGogSlotSignal.FindSlotPair(region, out int ambiguous) == -2 && ambiguous == 0, "Ambiguous pairs");
        Assert(AesopGogSlotSignal.TryReadSlotPair(region.AsSpan(180), out slot) && slot == 12, "Last legal slot");
        Write(region, 180, "ITEMS_00.BIN");
        Write(region, 224, "LVL14_00.BIN");
        Assert(!AesopGogSlotSignal.TryReadSlotPair(region.AsSpan(180), out _), "Internal slot is not a user save");
        TestFreshColdAttach();
        TestJournal();
        TestInfo();
        TestManualNotes();
        TestCheckpoints();
        AesopGogExactCheckpointChecks.Run();
        TestGogOverlay();
        Console.WriteLine("PASS EOB III GOG: settled writes, unambiguous slots, versioned checkpoints and retained personal notes.");
    }

    private static void TestFreshColdAttach()
    {
        long now = DateTime.UtcNow.Ticks;
        long start = now - TimeSpan.FromMinutes(1).Ticks;
        long write = now - TimeSpan.FromSeconds(1).Ticks;
        var files = new Dictionary<string, AesopGogWriteJournal.FileStamp>(StringComparer.OrdinalIgnoreCase);
        for (int level = 2; level <= 14; level++)
            files[$"LVL{level:00}.TMP"] = new(write, 800);
        files["LVL01.TMP"] = new(start - 1, 900);
        files["ITEMS_03.BIN"] = new(start - 20, 200);
        Assert(AesopGogWriteJournal.IsFreshStartupRestore(files, 1, start, now), "Recognize complete cold-start restore");
        Assert(!AesopGogWriteJournal.IsFreshStartupRestore(files, 3, start, now), "Wrong cold-start level rejected");
        Assert(!AesopGogWriteJournal.IsFreshStartupRestore(files, 1, write + 1, now), "Previous process files rejected");
        Assert(!AesopGogWriteJournal.IsFreshStartupRestore(files, 1, start, now + TimeSpan.FromSeconds(10).Ticks), "Stale files rejected");
        files["ITEMS_03.BIN"] = new(write + 1, 200);
        Assert(!AesopGogWriteJournal.IsFreshStartupRestore(files, 1, start, now), "Later numbered write rejected");
        files["ITEMS_03.BIN"] = new(start - 20, 200);
        files["LVL14.TMP"] = new(write, 0);
        Assert(!AesopGogWriteJournal.IsFreshStartupRestore(files, 1, start, now), "Incomplete cold-start burst rejected");

        string dir = Path.Combine(Path.GetTempPath(), "wa-eob3-startup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "ITEMS_03.BIN");
        try
        {
            var bytes = new byte[256];
            bytes[252] = 14; bytes[253] = 16; bytes[254] = 1; bytes[255] = 1;
            File.WriteAllBytes(file, bytes);
            Assert(AesopGogCheckpoints.SavedPositionMatches(dir, 3, null, 1, 526, 1), "Confirmed native saved position");
            Assert(!AesopGogCheckpoints.SavedPositionMatches(dir, 3, null, 1, 527, 1), "Reject a moved party");
            Assert(!AesopGogCheckpoints.SavedPositionMatches(dir, 3, null, 1, 526, 2), "Reject a turned party");
        }
        finally { File.Delete(file); Directory.Delete(dir); }
    }

    private static void TestManualNotes()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            WhereAreWe.Wpf.MainWindow? window = null;
            try
            {
                const System.Reflection.BindingFlags lookup = System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic;
                var type = typeof(WhereAreWe.Wpf.MainWindow);
                window = new WhereAreWe.Wpf.MainWindow(Path.Combine(Path.GetTempPath(), "wa-eob3-notes-" +
                    Guid.NewGuid().ToString("N"), "settings.json"));
                var game = type.GetField("game", lookup)!;
                type.GetMethod("SwitchGame", lookup)!.Invoke(window, [Enum.Parse(game.FieldType, "MythDrannor")]);
                type.GetField("live", lookup)!.SetValue(window, true);
                var maps = (Dictionary<int, WhereAreWe.Wpf.LevelMap>)type.GetField("maps", lookup)!.GetValue(window)!;
                var active = maps[3] = new WhereAreWe.Wpf.LevelMap { Level = 3 };
                active.Tiles.UnionWith([743, 775]);
                active.Notes[743] = "Persoenliche Notiz";
                var second = maps[4] = new WhereAreWe.Wpf.LevelMap { Level = 4 };
                second.Tiles.Add(526);
                second.Notes[526] = "Notiz auf anderer Ebene";
                Assert(DungeonPosition.TryDecode(3, 775, 1, out var party, 14), "Valid party position");
                type.GetMethod("ApplyAesopGogExploration", lookup)!.Invoke(window,
                    [party, new Dictionary<int, int[]> { [3] = [775] }]);
                var hidden = (HashSet<int>)type.GetField("classicUnverifiedLevels", lookup)!.GetValue(window)!;
                Assert(active.Tiles.SetEquals([775]) && second.Tiles.Count == 0 && hidden.Contains(4), "No later tiles or levels");
                Assert(active.Notes[743] == "Persoenliche Notiz" && second.Notes[526] == "Notiz auf anderer Ebene",
                    "Notes remain when fields or levels are hidden");
                type.GetMethod("ApplyAesopGogExploration", lookup)!.Invoke(window,
                    [party, new Dictionary<int, int[]> { [3] = [743, 775], [4] = [526] }]);
                Assert(active.Tiles.SetEquals([743, 775]) && second.Tiles.SetEquals([526]) && !hidden.Contains(4) &&
                    active.Notes.ContainsKey(743) && second.Notes.ContainsKey(526), "Notes return with their level and tile");

                // The live save path freezes notes before asynchronous writes;
                // editing a note during the write must not change its saved value.
                var working = (WhereAreWe.Wpf.MainWindow.Exploration)type.GetField("eobNotes", lookup)!.GetValue(window)!;
                working.Notes["3:775"] = "At save";
                var archive = window.CaptureAesopGogNoteArchive();
                working.Notes["3:775"] = "After save";
                archive("verified-slot");
                window.ApplyAesopGogRestorePayload(party, new Dictionary<int, int[]> { [3] = [775] }, "verified-slot");
                Assert(active.Notes[775] == "At save", "Saved notes match the checkpoint polling tick");
                window.ApplyAesopGogRestorePayload(party, new(), null);
                Assert(active.Notes.Count == 0 && second.Notes.Count == 0,
                    "Confirmed load without a verified map must not inherit another slot's notes");
            }
            catch (Exception e) { error = e; }
            finally { window?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null)
            throw new InvalidOperationException("EOB III manual notes check failed", error);
    }

    private static void TestInfo()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var info = new WhereAreWe.Wpf.MapperInfoWindow(false);
                try
                {
                    Assert(info.Title == "Informationen zum Mapper", "German info");
                    var tabs = (System.Windows.Controls.TabControl)((System.Windows.Controls.DockPanel)info.Content).Children[2];
                    tabs.SelectedIndex = 1;
                    Assert(((System.Windows.Controls.TabItem)tabs.Items[1]).Header.Equals("Spiele"), "German games tab");
                    info.SetLanguage(true);
                    Assert(info.Title == "About the mapper" && tabs.SelectedIndex == 1, "English info and selection");
                    var tab = (System.Windows.Controls.TabItem)tabs.Items[1];
                    Assert(tab.Header.Equals("Games"), "English games tab");
                    var entries = (System.Windows.Controls.StackPanel)((System.Windows.Controls.ScrollViewer)tab.Content).Content;
                    Assert(entries.Children.OfType<System.Windows.Controls.TextBlock>().Any(x =>
                        x.Text.Contains("English GOG edition with bundled DOSBox", StringComparison.Ordinal)), "Accurate GOG support text");
                }
                finally { info.Close(); }
            }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null)
            throw new InvalidOperationException("Mapper info check failed", error);
    }

    private static void TestJournal()
    {
        var journal = new AesopGogWriteJournal();
        var state = new Dictionary<string, AesopGogWriteJournal.FileStamp>(StringComparer.OrdinalIgnoreCase);
        var before = new Dictionary<string, AesopGogWriteJournal.FileStamp>(state);
        Assert(journal.Observe(before, 1000) == null, "Baseline ignored");
        for (int level = 1; level <= 14; level++)
            if (level != 3)
                state[$"LVL{level:00}.TMP"] = new(101, 100);
        Assert(journal.Observe(new(state), 1100) == null, "Wait for settled restore");
        var restore = journal.Observe(new(state), 1600);
        Assert(restore != null && AesopGogSlotSignal.IsRestore(restore.TemporaryLevels, restore.WrittenSlots, 3), "Restore detected");
        foreach (string key in state.Keys.ToArray())
            state[key] = new(102, 100);
        Assert(journal.Observe(new(state), 1800) == null, "Same slot restore waits");
        Assert(journal.Observe(new(state), 2300) == restore, "Same slot really emits again");
        state["ITEMS_05.BIN"] = new(103, 0);
        Assert(journal.Observe(new(state), 2400) == null, "Partial save waits");
        state["ITEMS_05.BIN"] = new(104, 100);
        state["SAVEGAME.DIR"] = new(104, 50);
        for (int level = 1; level <= 14; level++)
            state[$"LVL{level:00}_05.BIN"] = new(104, 100);
        Assert(journal.Observe(new(state), 2700) == null, "Completed writes still settle");
        var save = journal.Observe(new(state), 3200);
        Assert(save != null && AesopGogSlotSignal.IsSave(save.TemporaryLevels, save.WrittenSlots, save.NumberedLevels,
            save.Slot, save.Items, save.Directory) && save.Slot == 5, "Save detected separately");
        Assert(journal.Observe(new(state), 3800) == null, "No repeated operation");
    }

    private static void TestCheckpoints()
    {
        string sandbox = Path.Combine(Path.GetTempPath(), "wa-eob3-checkpoint-test-" + Guid.NewGuid().ToString("N"));
        string saves = Path.Combine(sandbox, "game", "SAVEGAME");
        string cache = Path.Combine(sandbox, "mapper");
        Directory.CreateDirectory(saves);
        for (int i = 0; i <= 14; i++)
            File.WriteAllBytes(Path.Combine(saves, i == 0 ? "ITEMS_02.BIN" : $"LVL{i:00}_02.BIN"), [2, (byte)i]);
        string version = AesopGogCheckpoints.ReadSlotVersion(saves, 2) ?? throw new InvalidOperationException("Complete slot not identified");
        Assert(AesopGogCheckpoints.ReadSlotVersion(saves, 2) == version, "Stable version");
        Assert(AesopGogCheckpoints.ReadSlotVersion(saves, 4) == null, "Missing slot");
        var checkpoints = new AesopGogCheckpoints(cache, saves);
        Assert(checkpoints.Store(2, version, new Dictionary<int, int[]> { [3] = [775], [4] = [526, 527] }), "Write snapshot");
        string noteIdentity = checkpoints.NoteIdentity(2, version);
        Assert(noteIdentity != checkpoints.NoteIdentity(3, version), "Note identity must include slot.");
        Assert(noteIdentity != new AesopGogCheckpoints(cache, Path.Combine(sandbox, "other")).NoteIdentity(2, version),
            "Note identity must include the game installation.");
        var restored = new AesopGogCheckpoints(cache, saves).Read(2, version);
        Assert(restored != null && restored[3].SequenceEqual(new[] { 775 }) && restored[4].Length == 2, "Read exact visits after restart");
        Assert(checkpoints.Read(3, version) == null, "Other slot");
        Assert(new AesopGogCheckpoints(cache, Path.Combine(sandbox, "other")).Read(2, version) == null, "Other installation");
        File.WriteAllBytes(Path.Combine(saves, "LVL03_02.BIN"), [2, 4]);
        string edited = AesopGogCheckpoints.ReadSlotVersion(saves, 2) ?? throw new InvalidOperationException("Overwritten slot not identified");
        Assert(version != edited && checkpoints.Read(2, edited) == null, "No stale coverage after slot overwrite");
        Assert(!checkpoints.Store(2, edited, new Dictionary<int, int[]> { [3] = [1024] }), "Out of range tile rejected");
    }

    private static void TestGogOverlay()
    {
        string game = Path.Combine(Path.GetTempPath(), "wa-eob3-overlay-" + Guid.NewGuid().ToString("N"));
        string baseSaves=Path.Combine(game,"SAVEGAME"), cloud=Path.Combine(game,"cloud_saves");
        Directory.CreateDirectory(baseSaves);
        Directory.CreateDirectory(cloud);
        Assert(DosBoxEobSession.FindGogSaveOverlay(game)==null,"No overlay without the GOG mount configuration");
        File.WriteAllText(Path.Combine(game,"dosbox_eob3_single.conf"),"[autoexec]\nmount c \"..\"\nmount C \"..\\cloud_saves\" -t overlay\n");
        string overlay=Path.Combine(cloud,"SAVEGAME");
        Assert(DosBoxEobSession.FindGogSaveOverlay(game)==overlay,"Stock GOG overlay resolved");
        Assert(AesopGogWriteJournal.Snapshot(overlay,missingIsEmpty:true)?.Count==0,"Observe before the first overlaid write");
        for (int i=0;i<=14;i++)
            File.WriteAllBytes(Path.Combine(baseSaves,i==0?"ITEMS_02.BIN":$"LVL{i:00}_02.BIN"),[2,(byte)i]);
        string original=AesopGogCheckpoints.ReadSlotVersion(baseSaves,2)!;
        Assert(original!=null && AesopGogCheckpoints.ReadSlotVersion(baseSaves,2,overlay)==original,"Bundled save is found through the overlay");
        Directory.CreateDirectory(overlay);
        File.WriteAllBytes(Path.Combine(overlay,"LVL03_02.BIN"),[99]);
        string changed=AesopGogCheckpoints.ReadSlotVersion(baseSaves,2,overlay)!;
        Assert(changed!=null && changed!=original,"Overlay content takes precedence");
        Assert(AesopGogCheckpoints.ReadSlotVersion(baseSaves,2)==original,"Base game files untouched");
        File.WriteAllBytes(Path.Combine(overlay,"LVL03_02.BIN"),[]);
        Assert(AesopGogCheckpoints.ReadSlotVersion(baseSaves,2,overlay)==null,"Incomplete overlay save does not fall back");
    }

    private static void Write(byte[] data, int index, string value) =>
        Encoding.ASCII.GetBytes(value).CopyTo(data, index);

    private static void Assert(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException(label);
    }
}
