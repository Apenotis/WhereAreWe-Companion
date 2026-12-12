#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class AesopGogChecks
{
    internal static void Profile(string archive)
    {
        byte[] file = File.ReadAllBytes(archive);
        int directory = BitConverter.ToInt32(file,24);
        byte[]? first = null;
        for(int level=1;level<=14;level++)
        {
            int entry=BitConverter.ToInt32(file,directory+132+(level+4)*4);
            var cells=file.AsSpan(entry+12,1024);
            Require(AesopGogLiveMap.MatchesMap(level,cells), $"Wrong GOG profile hash for {level}.");
            int block=cells.IndexOf((byte)255);
            Require(block>=0, $"Empty map {level}.");
            var frame=new byte[AesopGogLiveMap.SnapshotSize];
            AesopGogLiveMap.Anchor.CopyTo(frame);
            int i=AesopGogLiveMap.Anchor.Length;
            frame[i]=(byte)(block%32); frame[i+1]=(byte)(block/32); frame[i+2]=1; frame[i+3]=(byte)level;
            cells.CopyTo(frame.AsSpan(i+AesopGogLiveMap.MapFromPosition));
            Require(AesopGogLiveMap.FindSnapshot(frame)==0, $"No unique match for area {level}.");
            Require(AesopGogLiveMap.TryRead(frame,out var parsed)&&parsed.Level==level&&parsed.Block==block,"Invalid decoded position.");
            var geometry=AesopSaveMap.DecodeWalls(frame,i+AesopGogLiveMap.MapFromPosition);
            Require(!Enumerable.Range(0,1024).Any(geometry.WasVisited),"Static terrain must not invent exploration.");
            if (level is 1 or 3)
            {
                int relocated = i + AesopGogLiveMap.RelocatedMapFromPosition;
                var tomb = frame.ToArray();
                var standard = i + AesopGogLiveMap.MapFromPosition;
                tomb.AsSpan(standard, AesopGogLiveMap.MapSize).Clear();
                cells.CopyTo(tomb.AsSpan(relocated));
                Require(AesopGogLiveMap.FindSnapshot(tomb) == 0, "Relocated map not found.");
                Require(AesopGogLiveMap.TryRead(tomb, out var tombPosition, out int offset)
                    && tombPosition.Level == level && offset == relocated, "Wrong live geometry offset after relocation.");
                Require(!Enumerable.Range(0, 1024).Any(AesopSaveMap.DecodeWalls(tomb, offset).WasVisited),
                    "Relocated geometry must not invent exploration.");
                cells.CopyTo(tomb.AsSpan(standard));
                Require(AesopGogLiveMap.FindSnapshot(tomb) == -1, "Ambiguous map placement accepted.");
                tomb.AsSpan(standard, AesopGogLiveMap.MapSize).Clear();
                tomb[relocated + 1023] ^= 1;
                Require(AesopGogLiveMap.FindSnapshot(tomb) == -1, "Damaged relocated map accepted.");
            }

            first??=frame.ToArray();
            Require(AesopGogLiveMap.FindSnapshot(frame.AsSpan(0,frame.Length-1))==-1,"Truncated map accepted.");
            frame[^1]^=1;
            Require(AesopGogLiveMap.FindSnapshot(frame)==-1,"Changed map accepted.");
        }
        Require(AesopGogLiveMap.FindSnapshot(first!.Concat(first!).ToArray())==-2,"Ambiguous matches accepted.");
        Console.WriteLine("PASS 14 real GOG map profiles, position, no invented exploration, damaged and ambiguous snapshots.");
    }

    internal static void WatchWindow(string destination,int seconds,string? mapGame=null,string? preferences=null,string? replaySave=null)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            using var log=new StreamWriter(destination,false) { AutoFlush=true };
            var app = new MainWindow(preferences ?? Path.Combine(Path.GetTempPath(),"EOB3-GOG-QA-"+Guid.NewGuid(),"settings.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var liveField=typeof(MainWindow).GetField("live",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                var positionField=typeof(MainWindow).GetField("position",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                var gameField=typeof(MainWindow).GetField("game",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                var status=(TextBlock)app.FindName("Status");
                var mapsField=typeof(MainWindow).GetField("maps",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                var viewMaps=typeof(MainWindow).GetMethod("ViewMaps",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                var frame=new DispatcherFrame();
                int[] probeBlocks = (Environment.GetEnvironmentVariable("WA_EOB_WATCH_BLOCKS") ??
                    Environment.GetEnvironmentVariable("WA_EOB2_WATCH_BLOCKS") ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(int.Parse).Where(block => block is >= 0 and < 1024).Distinct().ToArray();
                var noteQueue = mapGame == "MythDrannor" && preferences != null ?
                    Environment.GetEnvironmentVariable("WA_EOB3_TEST_NOTE_QUEUE") : null;
                int noteRequests = 0;
                var eobNotesField = typeof(MainWindow).GetField("eobNotes", System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);
                var visibleCapture = Environment.GetEnvironmentVariable("WA_EOB2_VISIBLE_CAPTURE");
                bool captureStarted = false;
                int replayState=0;
                DateTime replayAt=default;
                string? replayDirectory=replaySave == null ? null : Path.Combine(Path.GetDirectoryName(preferences!)!, "replay-dos-overlay");
                if (replayDirectory != null) Directory.CreateDirectory(replayDirectory);
                var end=DateTime.UtcNow.AddSeconds(seconds);
                string last="";
                var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(250) };
                timer.Tick+=(_,_) =>
                {
                    if (DateTime.UtcNow>=end) { frame.Continue=false; return; }
                    if(liveField.GetValue(app) is not true || positionField.GetValue(app) is not DungeonPosition p)
                    {
                        if(last!="offline") { log.WriteLine("offline"); last="offline"; }
                        return;
                    }
                    string? currentGame=gameField?.GetValue(app)?.ToString();
                    if (currentGame == "DarkMoon" && replaySave != null && replayDirectory != null)
                    {
                        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                        if (replayState == 0 && typeof(MainWindow).GetField("session", Hidden)?.GetValue(app) is DosBoxEobSession dos)
                        {
                            var observerField=typeof(DosBoxEobSession).GetField("classicSaveObserver", Hidden)!;
                            if (observerField.GetValue(dos) == null)
                                throw new InvalidOperationException("The GOG live session did not initialize a save observer.");
                            observerField.SetValue(dos, new EobDosSaveObserver(replayDirectory, true));
                            replayAt=DateTime.UtcNow.AddSeconds(1.5);
                            replayState=1;
                            log.WriteLine("replay watcher ready on live DarkMoon");
                        }
                        if (replayState == 1 && DateTime.UtcNow >= replayAt)
                        {
                            File.Copy(replaySave, Path.Combine(replayDirectory, Path.GetFileName(replaySave)), overwrite:false);
                            replayState=2;
                            log.WriteLine("copied real test slot into isolated overlay");
                        }
                        if (replayState == 2 && Directory.Exists(Path.Combine(Path.GetDirectoryName(preferences!)!, "EobDosCheckpoints")))
                        {
                            replayState=3;
                            log.WriteLine("checkpoint created through live Mapper poll");
                        }
                    }
                    string next=$"{p.Level},{p.Block},{p.Facing},{status.Text},{currentGame}";
                    if(mapGame!=null)
                    {
                        if(currentGame!=mapGame || mapsField.GetValue(app) is not Dictionary<int,LevelMap> maps ||
                            !maps.TryGetValue(p.Level,out var map)) return;
                        if (noteQueue != null && File.Exists(noteQueue) && eobNotesField?.GetValue(app) is MainWindow.Exploration partyNotes)
                        {
                            var pendingNotes = File.ReadAllLines(noteQueue);
                            while (noteRequests < pendingNotes.Length)
                            {
                                string message = pendingNotes[noteRequests++];
                                partyNotes.Notes[$"{p.Level}:{p.Block}"] = message;
                                map.Notes[p.Block] = message;
                            }
                        }
                        if (!captureStarted && visibleCapture != null && currentGame == "DarkMoon" &&
                            p.Level == 2 && map.Geometry != null)
                        {
                            captureStarted = true;
                            DarkMoonVisibleChecks.Run(map, p, visibleCapture, log, () => frame.Continue = false);
                        }
                        next=$"{p.Level},{p.Block},{(int)p.Facing},{map.Tiles.Count},{string.Join(";",map.Tiles.Order())}";
                        if (currentGame is ("Beholder" or "DarkMoon") && probeBlocks.Length > 0)
                            next += ",floor=" + string.Join(";", probeBlocks.Select(block => $"{block}:{map.Floor(block)}"));
                        if (currentGame is "BookOne" or "Gates")
                            next += ",title=" + (app.FindName("MapHeading") as TextBlock)?.Text;
                        if (currentGame == "Gates")
                        {
                            var transition = typeof(MainWindow).GetMethod("MapTransition",
                                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                            next += ",floor=" + map.Floor(p.Block) + ",links=" +
                                transition?.Invoke(app, [1, 5]) + ";" + transition?.Invoke(app, [12, 391]) +
                                ",stairs=" + transition?.Invoke(app, [1, 488]) + ";" + transition?.Invoke(app, [18, 239]) +
                                ",castle=" + transition?.Invoke(app, [8, 35]) + ";" + transition?.Invoke(app, [57, 488]);
                        }
                        if (currentGame is ("Beholder" or "DarkMoon" or "MythDrannor" or "BookOne" or "Gates") && viewMaps.Invoke(app, null) is Dictionary<int, LevelMap> visible)
                            next += ",library=" + string.Join(";", visible.Values.Where(level => level.Tiles.Count > 0).Select(level => level.Level).Order());
                        if (currentGame == "MythDrannor" && noteQueue != null)
                            next += ",note=" + map.Notes.GetValueOrDefault(p.Block, "");
                        if (currentGame == "Beholder" && Environment.GetEnvironmentVariable("WA_EOB_WATCH_NOTE") == "1")
                            next += ",note=" + map.Notes.GetValueOrDefault(p.Block, "");
                    }
                    if(next!=last) { log.WriteLine(next); last=next; }
                };
                app.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                log.WriteLine("finished");
            }
            catch(Exception e) { error=e; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null) throw new InvalidOperationException("GOG window test failed",error);
    }

    private static void Require(bool good,string message)
    {
        if(!good) throw new InvalidOperationException(message);
    }
}

