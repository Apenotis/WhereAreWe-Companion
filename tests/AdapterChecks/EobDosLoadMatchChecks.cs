#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class EobDosLoadMatchChecks
{
    internal static void Run()
    {
        foreach (bool darkMoon in new [] { false, true })
        {
            int length = darkMoon ? 36210 : 24480;
            int payload = darkMoon ? 10582 : 8522;
            int positionOffset = darkMoon ? 2090 : 1458;
            int blockOffset = positionOffset + (darkMoon ? 4 : 2);
            var cache = new byte[length];
            cache[9] = 62;
            var bytes = new byte[darkMoon ? 46891 : 33101];
            cache.CopyTo(bytes, payload);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(positionOffset), 4);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(blockOffset), 140);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(blockOffset + 2), 2);
            var copy = bytes.ToArray();
            copy[3] = 17; // different caption/bytes before level data, same live position and cache
            if (!DungeonPosition.TryDecode(4, 140, 2, out var current) ||
                !DungeonPosition.TryDecode(4, 141, 2, out var walked))
                throw new InvalidOperationException("Bad test position.");
            var a = new EobDosLoadMatch.Slot("older", bytes);
            var b = new EobDosLoadMatch.Slot("newer", copy);
            void Expect(EobDosLoadMatch.Status status, string? id,
                byte[] snapshot, DungeonPosition position, params EobDosLoadMatch.Slot[] slots)
            {
                if (EobDosLoadMatch.Compare(snapshot, slots, position, darkMoon) != new EobDosLoadMatch.Result(status, id))
                    throw new InvalidOperationException($"Unexpected save match ({darkMoon}, {status}).");
            }
            Expect(EobDosLoadMatch.Status.Unique, "older", cache, current, a);
            Expect(EobDosLoadMatch.Status.Ambiguous, null, cache, current, a, b);
            Expect(EobDosLoadMatch.Status.Ambiguous, null, cache, current, b, a);
            Expect(EobDosLoadMatch.Status.NoMatch, null, cache, walked, a, b);
            Expect(EobDosLoadMatch.Status.NoMatch, null, cache[..^1], current, a, b);
            Expect(EobDosLoadMatch.Status.NoMatch, null, cache, current, new EobDosLoadMatch.Slot("partial", bytes[..^1]));
            Expect(EobDosLoadMatch.Status.NoMatch, null, cache, current, a, new EobDosLoadMatch.Slot("partial", bytes[..^1]));
            copy[payload + 9] = 63;
            Expect(EobDosLoadMatch.Status.Unique, "older", cache, current, b, a);
            Console.WriteLine($"PASS EOB {(darkMoon ? "II" : "I")}: exact match, duplicate slots, wrong position and incomplete data.");
        }
    }

    internal static void VerifyReloadPipeline()
    {
        VerifyReloadPipeline(darkMoon: false);
        VerifyReloadPipeline(darkMoon: true);
    }

    private static void VerifyReloadPipeline(bool darkMoon)
    {
        string slotName = darkMoon ? "EOBDATA0.SAV" : "EOBDATA.SAV";
        int positionOffset = darkMoon ? 2090 : 1458;
        int blockOffset = positionOffset + (darkMoon ? 4 : 2);
        string root = Path.Combine(Path.GetTempPath(), "wa-classic-reload-" + Guid.NewGuid());
        string overlay = Path.Combine(root, "cloud_saves");
        Directory.CreateDirectory(overlay);
        using var obs = new EobDosReloadObserver(overlay, root, watchFiles: false, darkMoon: darkMoon);
        if (!DungeonPosition.TryDecode(4, 140, 2, out var current))
            throw new InvalidOperationException("Bad test position.");
        var temp = new byte[darkMoon ? 36210 : 24480]; temp[77] = 51;
        var slot = new byte[darkMoon ? 46891 : 33101];
        temp.CopyTo(slot, darkMoon ? 10582 : 8522);
        BinaryPrimitives.WriteUInt16LittleEndian(slot.AsSpan(positionOffset), 4);
        BinaryPrimitives.WriteUInt16LittleEndian(slot.AsSpan(blockOffset), 140);
        BinaryPrimitives.WriteUInt16LittleEndian(slot.AsSpan(blockOffset + 2), 2);
        File.WriteAllBytes(Path.Combine(overlay, "LEVELS.TMP"), temp);
        var baseSlot = Path.Combine(root, slotName);
        File.WriteAllBytes(baseSlot, slot);
        void Replace(long at)
        {
            obs.Observe("LEVELS.TMP", WatcherChangeTypes.Deleted, at);
            obs.Observe("LEVELS.TMP", WatcherChangeTypes.Created, at + 1);
            obs.Observe("LEVELS.TMP", WatcherChangeTypes.Changed, at + 2);
        }

        obs.Observe("LEVELS.TMP", WatcherChangeTypes.Changed, 10);
        if (obs.TakeEvent(600, true) != null)
            throw new InvalidOperationException("In-place level write became a reload.");
        Replace(1000);
        if (obs.TakeEvent(1005, false) != null || obs.TakeEvent(1600, true) != null)
            throw new InvalidOperationException("A level change during a burst was not excluded.");
        Replace(2000);
        obs.Observe(slotName, WatcherChangeTypes.Changed, 2040);
        if (obs.TakeEvent(2600, true) != null)
            throw new InvalidOperationException("A concurrent save became a reload.");
        Replace(3000);
        if (obs.TakeEvent(3050, true) != null)
            throw new InvalidOperationException("A fresh event was not allowed to settle.");
        var first = obs.TakeEvent(3500, true) ?? throw new InvalidOperationException("No event after cache recreation.");
        var resolved = obs.Resolve(current, first) ?? throw new InvalidOperationException("Slot resolution failed.");
        if (resolved.Identity != MainWindow.EobSaveFileIdentity(baseSlot) || obs.TakeEvent(3600, true) != null)
            throw new InvalidOperationException("Wrong slot identity or repeated handling.");
        Replace(4000);
        var second = obs.TakeEvent(4500, true) ?? throw new InvalidOperationException("Repeated load was missed.");
        if (first == second || obs.Resolve(current, first) != null || obs.Resolve(current, second) == null)
            throw new InvalidOperationException("Old event may still be applied or new load was not resolved.");
        if (darkMoon)
        {
            slot[4] = 1;
            File.WriteAllBytes(Path.Combine(overlay, "EOBDATA1.SAV"), slot);
            Replace(5000);
            var third = obs.TakeEvent(5500, true) ?? throw new InvalidOperationException("No event for duplicate probe.");
            if (obs.Resolve(current, third) != null)
                throw new InvalidOperationException("An arbitrary slot was selected.");
        }
        Replace(7000);
        if (obs.TakeEvent(9000, true) != null)
            throw new InvalidOperationException("A stale event was used.");
        // Confirm the real Windows watcher, not just injected event objects.
        string liveOverlay = Path.Combine(root, "watched");
        Directory.CreateDirectory(liveOverlay);
        string liveCache = Path.Combine(liveOverlay, "LEVELS.TMP");
        File.WriteAllBytes(liveCache, temp);
        using var watched = new EobDosReloadObserver(liveOverlay, root, darkMoon: darkMoon);
        File.WriteAllBytes(liveCache, temp);
        Thread.Sleep(500);
        if (watched.Poll(current, true) != null)
            throw new InvalidOperationException("The live watcher treated an in-place write as a reload.");
        File.Delete(liveCache);
        File.WriteAllBytes(liveCache, temp);
        var limit = System.Diagnostics.Stopwatch.StartNew();
        EobDosReloadObserver.Reload? watchedResult = null;
        while (limit.ElapsedMilliseconds < 2500 && watchedResult == null)
        {
            watchedResult = watched.Poll(current, true);
            Thread.Sleep(15);
        }
        if (watchedResult?.Identity != MainWindow.EobSaveFileIdentity(baseSlot))
            throw new InvalidOperationException("The live watcher did not resolve an actual file recreation.");

        Console.WriteLine($"PASS EOB {(darkMoon ? "II" : "I")} reload gate: in-place write, movement, concurrent saves, expiry, repeated same-position reload.");
    }

    internal static void VerifyEob2Duplicate(string cache, string first, string second)
    {
        if (!DungeonPosition.TryDecode(4, 140, 2, out var current))
            throw new InvalidOperationException("Bad EOB II fixture position.");
        var temp = File.ReadAllBytes(cache);
        var a = new EobDosLoadMatch.Slot("first", File.ReadAllBytes(first));
        var b = new EobDosLoadMatch.Slot("second", File.ReadAllBytes(second));
        if (EobDosLoadMatch.Compare(temp, [a], current, true) != new EobDosLoadMatch.Result(EobDosLoadMatch.Status.Unique, "first")
            || EobDosLoadMatch.Compare(temp, [b], current, true) != new EobDosLoadMatch.Result(EobDosLoadMatch.Status.Unique, "second")
            || EobDosLoadMatch.Compare(temp, [a,b], current, true) != new EobDosLoadMatch.Result(EobDosLoadMatch.Status.Ambiguous, null))
            throw new InvalidOperationException("Actual EOB II duplicates were not safely detected.");
        Console.WriteLine("PASS actual EOB II duplicate slots: no slot selected.");
    }
}

