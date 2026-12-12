#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.Wpf;

internal static class RivaCheckpointChecks
{
    internal static void Live(string log,int seconds)
    {
        using var output=new StreamWriter(log){AutoFlush=true};
        using var riva=RivaDosLive.Connect()??throw new InvalidOperationException("No unique stock Riva session.");
        if(!riva.TracksCheckpoints)throw new InvalidOperationException("No supported save directory.");
        var until=DateTime.UtcNow.AddSeconds(seconds);
        string previous="";
        while(DateTime.UtcNow<until)
        {
            if(riva.TryRead(out var result) && result is {} frame)
            {
                string sample=$"FRAME {frame.AreaId} {frame.X:F3} {frame.Y:F3} {frame.Angle}";
                if(previous!=sample){output.WriteLine(sample);previous=sample;}
                if(riva.ObserveCheckpoint(frame) is {} receipt)
                    output.WriteLine($"{receipt.Kind} {receipt.Key?[..12]??"-"}");
            }
            Thread.Sleep(45);
        }
    }

    internal static void LiveUi(string sessionFolder,int seconds,bool starTrail=false,bool blade=false)
    {
        const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        Exception? error=null;
        var thread=new Thread(()=>{
            using var log=new StreamWriter(Path.Combine(sessionFolder,"notes-live.txt")){AutoFlush=true};
            MainWindow? main=null;
            try
            {
                SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());
                main=new MainWindow(Path.Combine(sessionFolder,"isolated.json"));
                var canvas=(MapCanvas)main.FindName("Overview");
                var type=typeof(MainWindow);
                string prefixName=blade?"blade":starTrail?"star":"riva";
                string gameProfile=blade?SchicksalsklingeDosLive.Profile:starTrail?SternenschweifDosLive.Profile:RivaDosLive.Profile;
                var notes=type.GetField(prefixName+"Notes",Hidden)!;
                var dirty=type.GetField(prefixName+"NotesDirty",Hidden)!;
                var bound=type.GetField(prefixName+"NotesBound",Hidden)!;
                var loop=new System.Windows.Threading.DispatcherFrame();
                var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
                var until=DateTime.UtcNow.AddSeconds(seconds);
                int phase=0,tile=-1;
                string prefix="";
                MainWindow.Exploration? savedDraft=null;
                timer.Tick+=(_,_)=>{
                    if(DateTime.UtcNow>=until){loop.Continue=false;return;}
                    if(canvas.Map is not {} map || map.NoteProfile!=gameProfile || (!starTrail || phase>0) && !((bool)bound.GetValue(main)!))return;
                    var active=(MainWindow.Exploration)notes.GetValue(main)!;
                    if(phase==0)
                    {
                        tile=canvas.Party;
                        if(!map.Tiles.Contains(tile))return;
                        prefix=$"{map.Level}:{tile}";
                        active.Notes[prefix]="Archived test note";
                        active.Categories[prefix]="Hinweis";
                        map.Notes[tile]=active.Notes[prefix];
                        map.Categories[tile]=active.Categories[prefix];
                        dirty.SetValue(main,true);
                        phase=1;log.WriteLine("READY native save");
                    }
                    else if(phase==1 && File.Exists(Directory.EnumerateFiles(sessionFolder,"*.json",SearchOption.AllDirectories)
                        .FirstOrDefault(f=>Path.GetFileName(Path.GetDirectoryName(f))==(blade?"BladeOfDestinyNotes":starTrail?"StarTrailNotes":"RivaNotes"))))
                    {
                        phase=2;savedDraft=active;
                        active.Notes[prefix]="Unsaved draft";
                        active.Categories[prefix]="Offen";
                        map.Notes[tile]=active.Notes[prefix];
                        map.Categories[tile]=active.Categories[prefix];
                        dirty.SetValue(main,true);
                        log.WriteLine("READY native load");
                    }
                    else if(phase==2 && !ReferenceEquals(active,savedDraft))
                    {
                        if(active.Notes.GetValueOrDefault(prefix)!="Archived test note" ||
                           active.Categories.GetValueOrDefault(prefix)!="Hinweis" ||
                           map.Notes.GetValueOrDefault(tile)!="Archived test note" ||
                           map.Categories.GetValueOrDefault(tile)!="Hinweis")
                        {error=new InvalidOperationException("The active UI did not restore the saved annotations.");loop.Continue=false;return;}
                        phase=3;log.WriteLine("PASS native save → unsaved draft → native load restores text and marker in WPF.");
                        loop.Continue=false;
                    }
                };
                main.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.FrameworkElement.LoadedEvent));
                timer.Start();System.Windows.Threading.Dispatcher.PushFrame(loop);timer.Stop();
                if(phase!=3)throw new InvalidOperationException("Native save/reload sequence unfinished.");
            }
            catch(Exception e){error=e;}
            finally{main?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Native WPF checkpoint test failed",error);
    }


    internal static void LiveMatrix(string saves,string prefs,int seconds,bool starTrail=false)
    {
        const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        Directory.CreateDirectory(prefs);
        string settings=Path.Combine(prefs,"settings.json");
        var store=new LandsOfLoreNoteCheckpoints(settings,starTrail?"StarTrailNotes":"RivaNotes");
        var cases=starTrail?new[]{("BINGW.GAM",1016,17,9),("MAPTEST.GAM",2,9,15)}:
            new[]{("FIRST.GAM",0,185,143),("SECOND.GAM",0,187,143),("CRYPT.GAM",14,59,45)};
        int Level(int area)=>starTrail?area:area+1;
        int Width(int area)=>starTrail?
            (SternenschweifDosLive.AreaFor(area<1000?area:0,area>=1000?area-1000:0)?.Width??0):RivaDosLive.GridSize;
        foreach(var (file,area,x,y) in cases)
        {
            string key=RivaSaveObserver.Key(saves,file,File.ReadAllBytes(Path.Combine(saves,file)));
            string field=$"{Level(area)}:{y*Width(area)+x}";
            if(!store.Save(key,new(){Notes=new(){[field]=file},Categories=new(){[field]="Hinweis"}}))
                throw new InvalidOperationException("Failed to prepare isolated note fixture.");
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            using var log=new StreamWriter(Path.Combine(prefs,"matrix.txt")){AutoFlush=true};
            MainWindow? main=null;
            try
            {
                SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());
                main=new MainWindow(settings);
                var canvas=(MapCanvas)main.FindName("Overview");
                var notes=typeof(MainWindow).GetField(starTrail?"starNotes":"rivaNotes",Hidden)!;
                var loop=new System.Windows.Threading.DispatcherFrame();
                var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
                var until=DateTime.UtcNow.AddSeconds(seconds);
                int matched=0;
                int[] order=starTrail?[0,1,0]:[0,1,2,0];
                timer.Tick+=(_,_)=>{
                    if(DateTime.UtcNow>=until){loop.Continue=false;return;}
                    if(canvas.Map is not {} map || map.NoteProfile!=(starTrail?SternenschweifDosLive.Profile:RivaDosLive.Profile))return;
                    var (expected,area,x,y)=cases[order[matched]];
                    var current=(MainWindow.Exploration)notes.GetValue(main)!;
                    int tile=y*Width(area)+x;
                    if(map.Level!=Level(area) || canvas.Party!=tile)return;
                    if(current.Notes.Count!=1 || current.Notes.Values.Single()!=expected)return;
                    if(map.Notes.Count!=1 || map.Notes.GetValueOrDefault(tile)!=expected ||
                       map.Categories.Count!=1 || map.Categories.GetValueOrDefault(tile)!="Hinweis" || !map.Tiles.Contains(tile))
                        return;
                    log.WriteLine("PASS "+expected+" | "+area+":"+x+","+y);
                    if(++matched==order.Length)loop.Continue=false;
                };
                main.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.FrameworkElement.LoadedEvent));
                timer.Start();System.Windows.Threading.Dispatcher.PushFrame(loop);timer.Stop();
                if(matched!=order.Length)throw new InvalidOperationException($"Matched only {matched}/{order.Length} native states.");
            }
            catch(Exception e){error=e;}
            finally{main?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Riva WPF native note matrix failed",error);
    }


    internal static void Fixtures()
    {
        static void Check(bool test,string message)
        {
            if(!test)throw new InvalidOperationException(message);
        }
        var dir=Path.Combine(Path.GetTempPath(),"Riva-checkpoints-"+Guid.NewGuid().ToString("N"));
        string temp=Directory.CreateDirectory(Path.Combine(dir,"TEMP")).FullName;
        dir=Path.Combine(dir,"GAMES");
        Directory.CreateDirectory(dir);
        var started=DateTime.UtcNow.AddSeconds(-30);
        var frame=new RivaDosLive.Snapshot(100,75,0x2720,[],[]);
        var a=Payload(frame,false,17);var b=Payload(frame,false,18);
        byte[] location=Enumerable.Range(1,54).Select(x=>(byte)x).ToArray(); location.CopyTo(b,900);
        Check(RivaSaveObserver.MatchesNative(a,frame,false) &&
              !RivaSaveObserver.MatchesNative(a,frame with {X=101},false) &&
              !RivaSaveObserver.MatchesNative(a,frame,true),"Scope or native state was ignored.");
        Check(RivaSaveObserver.MatchesNative(Payload(frame,true,17),frame,true),"English version not recognized.");
        var truncated=a[..200];
        Check(!RivaSaveObserver.MatchesNative(truncated,frame,false),"Incomplete PART table accepted.");
        var pathA=Path.Combine(dir,"FIRST.GAM");var pathB=Path.Combine(dir,"SECOND.GAM");
        var working=Path.Combine(dir,"LASTGAME");
        Write(pathA,a,1);Write(working,a,2);
        using var observer=new RivaSaveObserver(dir,started,false,watchWrites:false);
        Check(observer.Poll(frame,100)==null,"Unsettled copy accepted.");
        var one=observer.Poll(frame,550);
        Check(one is {Kind:RivaSaveObserver.Action.Loaded,Key:not null},"Cold attach did not bind existing native load.");
        Write(pathB,b,3);Write(working,b,3);
        Check(observer.Poll(frame,800)==null,"Save not settled.");
        var two=observer.Poll(frame,1300);
        Check(two is {Kind:RivaSaveObserver.Action.Saved,Key:not null} && two.Key!=one!.Key,"Same pose or timestamp collapsed different saves.");
        Write(working,a,4);observer.Poll(frame,1500);
        Check(observer.Poll(frame,2000)==one,"Original slot key not restored.");
        Write(Path.Combine(dir,"COPY.GAM"),a,4);Write(working,a,5);observer.Poll(frame,2200);
        Check(observer.Poll(frame,2700) is {Kind:RivaSaveObserver.Action.Unverified,Key:null},"Duplicate silently selected.");
        using var hot=new RivaSaveObserver(dir,started,false,watchWrites:false);
        hot.Poll(frame,100);hot.Poll(frame,600);
        File.SetLastWriteTimeUtc(pathB,started.AddSeconds(6));
        Write(Path.Combine(temp,"LOC_IPOS.DAT"),location,6);
        hot.Poll(frame,850);
        Check(hot.Poll(frame,1400)==(two! with {Kind=RivaSaveObserver.Action.Loaded}),
            "Real in-game load pattern was not recognized when LASTGAME still pointed at another slot.");
        var stores=new LandsOfLoreNoteCheckpoints(Path.Combine(dir,"isolated.json"),"RivaNotes");
        Check(stores.Save(one!.Key!,new(){Notes=new(){["1:8"]="A"},Categories=new(){["1:8"]="one"}}),"Failed to archive A");
        Check(stores.Save(two!.Key!,new(){Notes=new(){["1:8"]="B"}}),"Failed to archive B");
        Check(stores.Load(one.Key).Notes["1:8"]=="A" && stores.Load(two.Key).Notes["1:8"]=="B" &&
            stores.Load(null).Notes.Count==0 && stores.Load(one.Key).Categories["1:8"]=="one","Saved annotations mixed.");
        Console.WriteLine("PASS Riva exact slots DE/EN, native pose guard, duplicate rejection and separate notes/markers.");
        void Write(string file,byte[] bytes,int step)
        {
            File.WriteAllBytes(file,bytes);File.SetLastWriteTimeUtc(file,started.AddSeconds(step));
        }
    }

    private static byte[] Payload(RivaDosLive.Snapshot frame,bool english,byte unique)
    {
        var b=new byte[2048];
        "DSA VERSION\0"u8.CopyTo(b);b[13]=3;b[14]=(byte)(english?2:1);b[^1]=unique;
        const int record=103;
        for(int i=0;i<6;i++)"PART\x61\0"u8.CopyTo(b.AsSpan(300+i*record,6));
        var active=b.AsSpan(306,97);
        active[0x1c]=6;
        BinaryPrimitives.WriteUInt16LittleEndian(active[0x25..],(ushort)frame.AreaId);
        BinaryPrimitives.WriteUInt16LittleEndian(active[0x27..],frame.Angle);
        var area=RivaDosLive.MapArea(frame.AreaId)!;
        BinaryPrimitives.WriteInt32LittleEndian(active[0x2d..],(int)((frame.X*15+area.OriginX)*65536));
        BinaryPrimitives.WriteInt32LittleEndian(active[0x35..],(int)((frame.Y*15+area.OriginY)*65536));
        return b;
    }
}
