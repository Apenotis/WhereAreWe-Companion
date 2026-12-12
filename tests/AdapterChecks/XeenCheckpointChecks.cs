#nullable enable
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class XeenCheckpointChecks
{
    internal static void Fixtures()
    {
        foreach (bool cd in new[] { false, true })
        {
            var root = Path.Combine(Path.GetTempPath(), "xeen-pair-qa-" + Guid.NewGuid());
            Directory.CreateDirectory(root);
            var baseline = DateTime.UtcNow.AddMinutes(-1);
            var src = new XeenSaveObserver(root, cd, baseline);
            byte[] party = [2,2,0,1,0,0,0,0,0,0,0,25,10,29];
            byte[] otherParty = (byte[])party.Clone();
            otherParty[12]++;
            byte[] cloud = Archive(party, 8), dark = Archive(party, 9);
            string working = cd ? ".CUR" : ".DUR", ext = cd ? ".WOX" : ".SAV";
            void Write(string name, byte[] bytes, int ticks)
            {
                string file = Path.Combine(root,name);
                File.WriteAllBytes(file,bytes);
                File.SetLastWriteTimeUtc(file,baseline.AddSeconds(ticks));
            }
            void Pair(string suffix, int ticks)
            {
                Write("XEEN"+suffix,cloud,ticks);
                Write("DARK"+suffix,dark,ticks);
            }
            void Need(bool condition, string message) { if(!condition)throw new InvalidOperationException(message); }
            try
            {
                Need(XeenSaveObserver.PartyMatches(cloud,party) && !XeenSaveObserver.PartyMatches(cloud,otherParty) &&
                     !XeenSaveObserver.PartyMatches(cloud.AsSpan(0,20),party),"Corrupt archives and different live positions are rejected.");
                src.Poll(party,1,1000);
                Pair(working,1);
                Write("XEEN01"+ext, cloud, 2);
                src.Poll(party,1,1300);
                Need(src.Poll(party,1,2000)==null,"A partial pair must not create a checkpoint.");
                Write("DARK01"+ext, dark, 2);
                src.Poll(party,1,2300);
                Need(src.Poll(otherParty,1,3000)==null,"Exact files with different live coordinates must not bind.");
                var saved = src.Poll(party,1,3250);
                Need(saved is { Kind: XeenSaveObserver.Action.Saved, Key:not null },"A native paired write identifies a slot.");
                Pair(working,5);
                src.Poll(party,1,3450);
                var loaded=src.Poll(party,1,4050);
                Need(loaded?.Kind==XeenSaveObserver.Action.Loaded && loaded.Key==saved?.Key,"Both byte hashes and slot identify the same checkpoint.");
                Pair("02"+ext,6);
                Pair(working,7);
                src.Poll(party,1,4350);
                Need(src.Poll(party,1,5000) is { Kind:XeenSaveObserver.Action.Ambiguous,Key:null },"Identical copies do not prove which slot was loaded.");
            }
            finally
            {
                // Delete only our own enumerated fixture files and the empty directory.
                foreach (string file in Directory.EnumerateFiles(root)) File.Delete(file);
                Directory.Delete(root);
            }
        }
        ScummFixtures();
        Console.WriteLine("PASS Xeen save-pair identity, partial write, wrong live party, exact reload and duplicate-slot refusal.");
    }

    private static void ScummFixtures()
    {
        foreach (int side in new[] { 0, 1 })
        {
            string root = Path.Combine(Path.GetTempPath(), "xeen-scumm-fixture-" + Guid.NewGuid());
            Directory.CreateDirectory(root);
            try
            {
                var since = DateTime.UtcNow.AddMinutes(-2);
                var monitor = new XeenScummSaveObserver(root,"campaign",side,since);
                var pose = new XeenScummSaveObserver.Pose(2,29,25,10,0);
                var other = pose with { Y = 11 };
                byte[] archive = Archive([2,2,0,1,0,0,0,0,0,0,0,25,10,29],5);
                byte[] save = new byte[41+archive.Length];
                "XEEN\0"u8.CopyTo(save);
                save[7] = 2;
                "THMB"u8.CopyTo(save.AsSpan(9));
                BinaryPrimitives.WriteInt32BigEndian(save.AsSpan(13),9);
                BinaryPrimitives.WriteUInt32LittleEndian(save.AsSpan(28),120);
                BinaryPrimitives.WriteInt32LittleEndian(save.AsSpan(32+4*side),archive.Length);
                archive.CopyTo(save,36+4*side);
                save[^1] = (byte)side;
                void Need(bool condition, string message)
                { if (!condition) throw new InvalidOperationException(message); }
                void Write(int slot) => File.WriteAllBytes(Path.Combine(root,$"campaign.{slot:D3}"),save);
                Need(XeenScummSaveObserver.Parse(save,side) is { Frames:120 } native && native.Party == pose &&
                    XeenScummSaveObserver.Parse(save,1-side) == null &&
                    XeenScummSaveObserver.Parse(save[..^2],side) == null,
                    "Only an intact, matching standalone save header and archive may bind.");
                Write(0);
                Need(monitor.Poll(other,112,1000) == null && monitor.Poll(pose,119,1280) == null,
                    "An autosave or merely arriving at the same pose must not bind.");
                Write(3);
                var saved = monitor.Poll(pose,122,1510);
                Need(saved is { Kind:XeenSaveObserver.Action.Saved, Key:not null },"A single matching native slot was saved.");
                Need(monitor.Poll(other,200,6000) == null && monitor.Poll(pose,204,6300) == null,
                    "Ordinary revisits are not native reloads.");
                var loaded = monitor.Poll(pose,123,6850);
                Need(loaded?.Kind == XeenSaveObserver.Action.Loaded && loaded.Key == saved?.Key,
                    "Only the matching clock discontinuity restores the native slot.");
                Write(4);
                Need(monitor.Poll(pose,126,7100) is { Kind:XeenSaveObserver.Action.Ambiguous,Key:null },
                    "Identical slots must never be guessed.");
            }
            finally
            {
                foreach (string file in Directory.EnumerateFiles(root)) File.Delete(file);
                Directory.Delete(root);
            }
        }
        Console.WriteLine("PASS ScummVM Xeen save identity, autosave exclusion, wrong edition, truncation, revisit, clock rollback and duplicate slots.");
    }

    private static byte[] Archive(byte[] party, byte tail)
    {
        byte[] output = new byte[250100];
        BinaryPrimitives.WriteUInt16LittleEndian(output,1);
        Span<byte> row=stackalloc byte[8];
        row.Clear();
        ushort id=0;
        foreach(char c in "MAZE.PTY")
            id=(ushort)(((id>>7)|(id<<9))+c);
        BinaryPrimitives.WriteUInt16LittleEndian(row,id);
        row[2]=16; row[5]=(byte)party.Length;
        for(int i=0;i<row.Length;i++)
        {
            int value=(byte)(row[i]-0xAC-0x67*i);
            output[2+i]=(byte)((value>>2)|(value<<6));
        }
        party.CopyTo(output,16);
        output[^1]=tail;
        return output;
    }

    internal static void ScummProbe(int pid,string path)
    {
        using var process=Process.GetProcessById(pid);
        using var game=XeenSession.TryConnect(process) ?? throw new InvalidOperationException("No ScummVM Xeen game.");
        var parsed=XeenScummSaveObserver.Parse(File.ReadAllBytes(path),game.GameEdition==XeenSession.Edition.Clouds?0:1);
        if(!game.TryRead(out var p))throw new InvalidOperationException("Not a live map.");
        Console.WriteLine($"Observe: {game.CanObserveSaves}; map {p.Level}/{p.Block}; signal {game.CheckpointSignal}; file {parsed}");
        if(parsed == null || !game.CanObserveSaves || game.CheckpointSignal==null)
            throw new InvalidOperationException("Missing save path, parser or live clock.");
    }

    internal static void Live(int pid,bool scumm = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            string pref = Path.Combine(Path.GetTempPath(), "xeen-checkpoints-" + Guid.NewGuid(), "preferences.json");
            var ui = new MainWindow(pref)
                { ShowActivated=false, WindowStartupLocation=System.Windows.WindowStartupLocation.Manual,
                  Left=Math.Max(520,System.Windows.SystemParameters.WorkArea.Right-700),Top=30,Width=650,Height=680 };
            try
            {
                const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                var session = type.GetField("session", hidden)!;
                var position = type.GetField("position", hidden)!;
                var draftProp = type.GetProperty("XeenDraft", hidden)!;
                var maps = (Dictionary<int, LevelMap>)type.GetField("maps", hidden)!.GetValue(ui)!;
                var prefs = (MainWindow.Preferences)type.GetField("settings", hidden)!.GetValue(ui)!;
                MainWindow.Exploration Draft() => (MainWindow.Exploration)draftProp.GetValue(ui)!;
                DungeonPosition? Pos() => position.GetValue(ui) as DungeonPosition;
                void Wait(Func<bool> done,string reason,int limit=100)
                {
                    if(done()) return;
                    var frame=new DispatcherFrame();
                    var time=Stopwatch.StartNew();
                    var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(70) };
                    timer.Tick+=(_,_)=>{if(done()||time.Elapsed.TotalSeconds>=limit)frame.Continue=false;};
                    timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
                    if(!done()) throw new InvalidOperationException(reason);
                }
                void Set(string note, string category)
                {
                    var p=Pos()!;
                    string key=$"{p.Level}:{p.Block}";
                    Draft().Notes[key]=note; Draft().Categories[key]=category;
                    maps[p.Level].Notes[p.Block]=note; maps[p.Level].Categories[p.Block]=category;
                }
                bool Verify(int block,string note,string category)
                {
                    if(Pos() is not { } p || p.Block!=block || !maps.TryGetValue(p.Level,out var map))return false;
                    string key=$"{p.Level}:{p.Block}";
                    return Draft().Notes.Count==1 && Draft().Notes.GetValueOrDefault(key)==note &&
                        Draft().Categories.GetValueOrDefault(key)==category && map.Notes.GetValueOrDefault(block)==note &&
                        map.Categories.GetValueOrDefault(block)==category;
                }
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                if(scumm)
                {
                    using var process=Process.GetProcessById(pid);
                    var source=XeenSession.TryConnect(process) ?? throw new InvalidOperationException("Not a supported ScummVM Xeen process.");
                    session.SetValue(ui,source);
                    var title=Enum.Parse(type.GetField("game",hidden)!.FieldType,"Xeen");
                    type.GetMethod("SwitchGameScope",hidden)!.Invoke(ui,[title,source.GameEdition]);
                    type.GetMethod("BeginXeenRun",hidden)!.Invoke(ui,[source.ProcessKey]);
                }
                ui.Show();
                Wait(()=>Pos()!=null && (scumm ? session.GetValue(ui) is XeenSession { CanObserveSaves:true } :
                    session.GetValue(ui) is DosBoxEobSession.XeenDosSession dos && dos.CanObserveSaves &&
                    dos.ProcessKey.StartsWith(pid+":",StringComparison.Ordinal)),"Exact game process and unique native save folder required.",15);
                var pA=Pos()!;
                var initial=Stopwatch.StartNew();
                Wait(()=>initial.ElapsedMilliseconds>=900,"Initial native load must settle.",2);
                Set("Xeen A","? Unklar");
                Console.WriteLine($"READY A {pA.Level}/{pA.Block}: save the fresh A slot.");
                Wait(()=>prefs.XeenCheckpoints.Values.Any(e=>e.Notes.Values.Contains("Xeen A")),"A did not produce an exact native save receipt.");
                var a=prefs.XeenCheckpoints.Single(e=>e.Value.Notes.Values.Contains("Xeen A"));
                Console.WriteLine($"PASS A {a.Key.Split('|')[1]}; load the unbound slot at a different location.");
                Wait(()=>Pos() is { } p && (p.Block!=pA.Block || p.Level!=pA.Level) && Draft().Notes.Count==0,
                    "Unbound slot must not inherit A's note.");
                var pB=Pos()!;
                Set("Xeen B","! Wichtig");
                Console.WriteLine($"READY B {pB.Level}/{pB.Block}: save the current B slot.");
                Wait(()=>prefs.XeenCheckpoints.Values.Any(e=>e.Notes.Values.Contains("Xeen B")),"B did not produce an exact paired save receipt.");
                var b=prefs.XeenCheckpoints.Single(e=>e.Value.Notes.Values.Contains("Xeen B"));
                if(a.Key.Split('|')[1]==b.Key.Split('|')[1])throw new InvalidOperationException("Need two slots.");
                Console.WriteLine($"PASS B {b.Key.Split('|')[1]}; reload A.");
                Wait(()=>Verify(pA.Block,"Xeen A","? Unklar"),"A note, marker and position were not restored.");
                Console.WriteLine("PASS load A; reload B.");
                Wait(()=>Verify(pB.Block,"Xeen B","! Wichtig"),"B note, marker and position were not restored.");
                Console.WriteLine("PASS two native slots, no inheritance into an unbound save, restored notes and markers in A and B.");
            }
            catch(Exception e){error=e;}
            finally {ui.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Xeen checkpoint live test failed.",error);
    }
}
