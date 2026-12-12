#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class LandsOfLoreDosReloadChecks
{
    internal static void Run(string assets)
    {
        string root = Path.Combine(Path.GetTempPath(), "MapperLoreReloadCheck-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string data = Directory.Exists(Path.Combine(assets,"DATA")) ? Path.Combine(assets,"DATA") : assets;
            for (int i=1;i<=2;i++) File.Copy(Path.Combine(data,$"L{i:00}.PAK"),Path.Combine(root,$"L{i:00}.PAK"));
            const string first = "_SAVE000.DAT", second = "_SAVE001.DAT", copy = "_SAVE002.DAT";
            var pose = new LandsOfLoreLiveFrame(1,557,DungeonFacing.North,new byte[4096],new byte[1024]);
            var maps = new Dictionary<int,LevelMap> { [1]=LandsOfLoreSave.CreateMap(1,default) };
            maps[1].Tiles.UnionWith([557,558]);
            byte[] baseline = Create(1), other = Create(2), multi = Create(3,3);
            string baselineDigest = Convert.ToHexString(SHA256.HashData(baseline));
            string otherDigest = Convert.ToHexString(SHA256.HashData(other));
            File.WriteAllBytes(Path.Combine(root,first),baseline);
            File.WriteAllBytes(Path.Combine(root,second),other);
            string prefs = Path.Combine(root,"mapper","settings.json");
            var obs = new LandsOfLoreDosReload(root,prefs,false);
            using (obs)
            {
                if (Fire(1) != null) Fail("no file event must not rewind");
                if (Fire(2000,"_LEVEL2.TMP") != null) Fail("file for area left must not rewind");
                File.WriteAllBytes(Path.Combine(root,"_LEVEL1.TMP"),baseline.AsSpan(7563,10).ToArray());
                var draft = new MainWindow.Exploration
                {
                    Notes = { ["1:557"] = "At save" },
                    Categories = { ["1:557"] = "quest" }
                };
                obs.Observe("_LEVEL1.TMP",4000);
                obs.Observe(first,4000);
                if (obs.Poll(pose,maps,4100,draft) != null || obs.TakeSavedNotes() != null)
                    Fail("debouncing a save must not restore a map or confirm notes early");
                draft.Notes["1:557"] = "Unsaved edit";
                draft.Categories.Clear();
                if (Fire(4000) != null || obs.LastRestoredDigest != null) Fail("saving must not trigger load");
                var receipt = obs.TakeSavedNotes();
                if (receipt?.Digest != baselineDigest || receipt.Value.Notes.Notes.GetValueOrDefault("1:557") != "At save" ||
                    receipt.Value.Notes.Categories.GetValueOrDefault("1:557") != "quest" || obs.TakeSavedNotes() != null)
                    Fail("one save receipt must hold the exact raw digest and a frozen note/category draft");
                if (Fire(6000,"_LEVEL1.TMP")?.Maps[1].Tiles.SetEquals([557,558]) != true)
                    Fail("loading archived slot must restore its visited tiles");

                if (obs.LastRestoredDigest != baselineDigest || obs.TakeSavedNotes() != null)
                    Fail("loading archived slot must expose its exact digest but no save receipt");
                if (obs.Poll(pose,maps,6501) != null || obs.LastRestoredDigest != null)
                    Fail("load digest must not leak into a later poll");

                WriteLevel(1,other);
                if (Fire(8000,"_LEVEL1.TMP")?.Maps[1].Tiles.SetEquals([557]) != true)
                    Fail("another slot at the same position must not inherit visits");
                if (obs.LastRestoredDigest != otherDigest)
                    Fail("a different slot at the same pose must have a different note key");
                File.WriteAllBytes(Path.Combine(root,copy),other);
                if (Fire(10000,"_LEVEL1.TMP")?.Maps[1].Tiles.SetEquals([557]) != true)
                    Fail("identical files must still restore their common native map");
                File.WriteAllBytes(Path.Combine(root,copy),baseline);
                WriteLevel(1,baseline);
                if (Fire(10500,"_LEVEL1.TMP")?.Maps[1].Tiles.SetEquals([557]) != true)
                    Fail("identical slots must not inherit visits from one ambiguous checkpoint");
                byte[] different = (byte[])baseline.Clone();
                different[0] = 65;
                File.WriteAllBytes(Path.Combine(root,copy),different);
                if (Fire(11000,"_LEVEL1.TMP") != null) Fail("distinct possible saves must not be resolved arbitrarily");
                if (obs.LastRestoredDigest != null)
                    Fail("ambiguous restores must not expose any note key");
                File.Delete(Path.Combine(root,copy));
                File.WriteAllBytes(Path.Combine(root,copy),multi);
                WriteLevel(1,multi);
                WriteLevel(2,multi);
                if (Fire(12000,"_LEVEL1.TMP") != null) Fail("all native level records must be observed");
                if (Fire(14000,"_LEVEL1.TMP","_LEVEL2.TMP")?.Maps[1].Tiles.SetEquals([557]) != true)
                    Fail("full native load should apply");
                WriteLevel(1,baseline);
                var otherPose = pose with { Party=558 };
                obs.Observe("_LEVEL1.TMP",16000);
                for (int i=0;i<20;i++)
                    if (obs.Poll(otherPose,maps,16500)!=null) Fail("a mismatching pose must not rewind");
            }
            using var reopened = new LandsOfLoreDosReload(root,prefs,false);
            obs = reopened;
            if (Fire(18000,"_LEVEL1.TMP")?.Maps[1].Tiles.SetEquals([557,558]) != true)
                Fail("archive must survive a Mapper restart");
            if (obs.LastRestoredDigest != baselineDigest) Fail("load receipt survives a mapper restart");
            obs.Observe(first,20000);
            if (obs.Poll(pose,maps,20100,new MainWindow.Exploration()) != null || Fire(20000) != null)
                Fail("an empty draft must save without triggering a load");
            var emptyReceipt = obs.TakeSavedNotes();
            if (emptyReceipt?.Digest != baselineDigest || emptyReceipt.Value.Notes.Notes.Count != 0 ||
                emptyReceipt.Value.Notes.Categories.Count != 0)
                Fail("saving deliberately empty notes must issue a receipt for the exact snapshot");
            if (!File.ReadAllBytes(Path.Combine(root,first)).AsSpan().SequenceEqual(baseline) ||
                !File.ReadAllBytes(Path.Combine(root,second)).AsSpan().SequenceEqual(other))
                Fail("the game files must never be edited");
            Console.WriteLine("PASS LoL GOG DOS restore: same position, save/ordinary events, identical and distinct slots, full cache, persisted visits and exact note receipts.");

            void WriteLevel(int level, byte[] raw) => File.WriteAllBytes(Path.Combine(root,$"_LEVEL{level}.TMP"),
                raw.AsSpan(7563+(level-1)*2500,10).ToArray());
            LandsOfLoreSave.Snapshot? Fire(long tick, params string?[] files)
            {
                if (files is not null)
                    foreach (var name in files) obs.Observe(name,tick);
                LandsOfLoreSave.Snapshot? result = null;
                long deadline = Environment.TickCount64+250;
                do
                {
                    if ((result=obs.Poll(pose,maps,tick+500)) != null) return result;
                    Thread.Sleep(3);
                } while (Environment.TickCount64 < deadline);
                return null;
            }
        }
        finally { Directory.Delete(root,true); }
    }

    private static void Fail(string condition) => throw new InvalidOperationException(condition);

    private static byte[] Create(byte marker, uint present=1)
    {
        byte[] raw = new byte[82559];
        "CD04"u8.CopyTo(raw.AsSpan(60));
        " CD1"u8.CopyTo(raw.AsSpan(66));
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(596),557);
        raw[617]=1;
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(1149),present);
        for (int level=0;level<2;level++)
        {
            if ((present & (1u<<level))==0) continue;
            var record=raw.AsSpan(7559+level*2500);
            record[0]=10; record[4]=5;
            new byte[]{ 0xfe, 0x00, 0x14, 0x00, 0x80 }.CopyTo(record[6..]);
            record[11]=marker;
        }
        return raw;
    }
}
