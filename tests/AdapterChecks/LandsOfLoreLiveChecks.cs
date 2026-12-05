#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class LandsOfLoreLiveChecks
{
    internal static void DecodeDos()
    {
        const int lead=0x233;
        var sample=new byte[lead+1024*10];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(sample,1023);
        sample[15]=3;
        sample[21]=29;
        sample[lead+3]=12;
        sample[lead+1023*10]=20;
        sample[^1]=7;
        if(!LandsOfLoreDosBoxLive.TryDecode(sample,out var frame) || frame is null ||
            frame.Area!=29 || frame.Party!=1023 || (int)frame.Facing!=3 || frame.Walls[3]!=12 ||
            frame.Walls[4092]!=20 || frame.Flags[1023]!=7)
            throw new InvalidOperationException("DOS CD04 sample was decoded incorrectly.");
        if(LandsOfLoreDosBoxLive.TryDecode(sample.AsSpan(1),out _))
            throw new InvalidOperationException("Truncated DOS snapshot accepted.");
        sample[15]=4;
        if(LandsOfLoreDosBoxLive.TryDecode(sample,out _))
            throw new InvalidOperationException("Invalid DOS facing accepted.");
        Console.WriteLine("PASS DOSBox CD04 field selection, extent and invalid facing.");
    }

    internal static void VerifyWindow(string mode,bool automatic=false,bool fresh=false,bool? englishUi=null,int[]? requiredAreas=null)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            var folder=Path.Combine(Path.GetTempPath(),"LoL-Live-Mapper-"+Guid.NewGuid());
            Directory.CreateDirectory(folder);
            var app=new MainWindow(Path.Combine(folder,"preferences.json"));
            try
            {
                bool scumm=mode=="scummvm";
                var overview=(MapCanvas)app.FindName("Overview");
                var status=(System.Windows.Controls.TextBlock)app.FindName("Status");
                string buttonName=scumm ? "LandsOfLoreScummLiveButton" : "LandsOfLoreDosLiveButton";
                var button=(System.Windows.Controls.Button)app.FindName(buttonName);
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var languagePicker=(System.Windows.Controls.ComboBox)app.FindName("UiLanguagePicker");
                if(englishUi.HasValue)languagePicker.SelectedIndex=englishUi==true?1:0;
                if (automatic)
                {
                    if (button.Visibility!=Visibility.Collapsed ||
                        ((System.Windows.Controls.Button)app.FindName("LandsOfLoreImportButton")).Visibility!=Visibility.Collapsed)
                        throw new InvalidOperationException("Debug buttons leaked into regular mode.");
                    if(englishUi.HasValue)
                    {
                        app.ShowActivated=false;app.ShowInTaskbar=false;app.Opacity=0;
                        app.Show();
                    }
                    else app.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                }
                else button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                var frame=new DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(6);
                var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(20) };
                timer.Tick+=(_,_) =>
                {
                    if (overview.Party>=0 || DateTime.UtcNow>=until) frame.Continue=false;
                };
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (overview.Map?.NoteProfile!=LandsOfLoreSave.Profile || overview.Party<0 ||
                    !overview.Map.Tiles.Contains(overview.Party) || !status.Text.StartsWith("Live") ||
                    !status.Text.Contains(scumm ? "ScummVM" : "DOSBox"))
                    throw new InvalidOperationException("The live menu did not show a live party/map.");
                if(requiredAreas!=null)
                {
                    var library=app.ImportedLibraryEntries().Select(e=>e.Level).Order().ToArray();
                    var picker=(System.Windows.Controls.ComboBox)app.FindName("Levels");
                    if(requiredAreas.Any(a=>!library.Contains(a)) ||
                       picker.Visibility!=Visibility.Visible || picker.Items.Count!=library.Length+1)
                        throw new InvalidOperationException("The fresh Mapper window did not reconstruct this party's native map library: "+string.Join(",",library));
                    Console.WriteLine("PASS ScummVM native history on a fresh Mapper window: "+string.Join(",",library));
                    if(requiredAreas.Contains(2))
                    {
                        const System.Reflection.BindingFlags lookup=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                        var maps=(Dictionary<int,LevelMap>)typeof(MainWindow).GetField("imported",lookup)!.GetValue(app)!;
                        var forest=maps[2];
                        var exits=forest.Geometry!.LorePlaces.Where(p=>p.Kind==LandsOfLorePlaceKind.RegionExit).ToArray();
                        if(exits.Length!=5 || exits.Any(exit=>exit.VisibleTile(forest.Tiles) is int tile && !forest.Tiles.Contains(tile)))
                            throw new InvalidOperationException("The restored Forest must retain all exit definitions and only show explored exits.");
                        var visible=exits.Where(exit=>exit.VisibleTile(forest.Tiles)!=null).Select(exit=>exit.English);
                        Console.WriteLine("PASS Forest's native exits restored with archive; visible: "+string.Join(", ",visible));
                    }
                }
                if (fresh && (overview.Map.Level!=1 || overview.Map.Tiles.Count!=1))
                    throw new InvalidOperationException("The selected game is not a freshly started Lands of Lore party.");
                if(englishUi.HasValue)
                {
                    var gameMenu=(System.Windows.Controls.Button)app.FindName("GameOptionsButton");
                    gameMenu.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    var guideButton=(System.Windows.Controls.Button)app.FindName("LoreItemHelpButton");
                    if(guideButton.Visibility!=Visibility.Visible ||
                        !Equals(guideButton.Content,englishUi==true?"Item guide":"Gegenstandslexikon"))
                        throw new InvalidOperationException("The live game menu is not localized.");
                    guideButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    var ui=new DispatcherFrame();
                    var waitUntil=DateTime.UtcNow.AddSeconds(4);
                    var check=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(20) };
                    LandsOfLoreItemHelp? help=null;
                    check.Tick+=(_,_) =>
                    {
                        help=app.OwnedWindows.OfType<LandsOfLoreItemHelp>().SingleOrDefault();
                        if(help!=null || DateTime.UtcNow>=waitUntil)ui.Continue=false;
                    };
                    check.Start();Dispatcher.PushFrame(ui);check.Stop();
                    if(help==null)throw new InvalidOperationException("Live glossary did not open.");
                    string current=englishUi==true?"Item guide":"Gegenstandslexikon";
                    string other=englishUi==true?"Gegenstandslexikon":"Item guide";
                    if(!help.Title.EndsWith(current)||help.Results("",false).Length==0)
                        throw new InvalidOperationException("Live glossary has wrong language or empty inventory.");
                    languagePicker.SelectedIndex=englishUi==true?0:1;
                    if(!help.Title.EndsWith(other)||help.Results("",false).Length==0)
                        throw new InvalidOperationException("Open live glossary did not follow app language.");
                    help.Close();
                }
                overview.Measure(new Size(640,480));
                overview.Arrange(new Rect(0,0,640,480));
                var raster=new System.Windows.Media.Imaging.RenderTargetBitmap(640,480,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                raster.Render(overview);
                Console.WriteLine($"PASS {mode} WPF {(automatic ? "automatic detection" : "live menu")}, area {overview.Map.Level}, player {overview.Party}, {overview.Map.Tiles.Count} shown tiles.");
            }
            catch(Exception e) { error=e; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground=true;
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(15))) throw new TimeoutException("WPF live window timing out.");
        if (error is not null) throw new InvalidOperationException("WPF live window failed.",error);
    }

    internal static void ObserveUiTransition(int fromArea,int fromBlock,int toArea,int toBlock,int facing)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            var app=new MainWindow(Path.Combine(Path.GetTempPath(),"LoL-transition-"+Guid.NewGuid(),"preferences.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var map=(MapCanvas)app.FindName("Overview");
                map.FollowParty=true;
                app.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                void Await(Func<bool> ready,int seconds,string phase)
                {
                    var deadline=DateTime.UtcNow.AddSeconds(seconds);
                    var frame=new DispatcherFrame();
                    var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(20)};
                    timer.Tick+=(_,_)=>{if(ready()||DateTime.UtcNow>=deadline)frame.Continue=false;};
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                    if(!ready())throw new TimeoutException($"{phase}: displayed {map.Map?.Level}/{map.Party}.");
                }
                bool Match(int area,int party)=>map.Map?.NoteProfile==LandsOfLoreSave.Profile &&
                    map.Map.Level==area && map.Party==party && map.Map.Tiles.Contains(party);
                Await(()=>Match(fromArea,fromBlock),10,"Source");
                var original=map.Map!;
                Console.WriteLine($"READY on {fromArea}/{fromBlock}");
                Console.Out.Flush();
                Await(()=>Match(toArea,toBlock),75,"Destination");
                if(original.PreviewParty!=-1 || (int)map.Map!.PreviewFacing!=facing)
                    throw new InvalidOperationException("Stale source marker or wrong destination facing.");
                Console.WriteLine($"PASS continuous WPF transition {fromArea}/{fromBlock} to {toArea}/{toBlock}, facing {facing}");
            }
            catch(Exception e){error=e;}
            finally{app.Close();}
        }){IsBackground=true};
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if(!thread.Join(TimeSpan.FromSeconds(90)))throw new TimeoutException("WPF transition check did not stop.");
        if(error!=null)throw new InvalidOperationException("WPF transition failed",error);
    }

    internal static void Live(string mode,string root)
    {
        bool scumm=mode=="scummvm";
        using var sc=scumm ? LandsOfLoreScummVmLive.Connect() : null;
        using var dos=scumm ? null : LandsOfLoreDosBoxLive.Connect(root);
        if (sc==null && dos==null) throw new InvalidOperationException("No verified running party: "+mode);
        int reads=0;
        var changes=new List<(int Level,int Block,int Facing,int Seen)>();
        for(int i=0;i<80;i++)
        {
            LandsOfLoreLiveFrame? frame;
            if ((sc?.TryRead(out frame) ?? dos!.TryRead(out frame)) && frame is not null)
            {
                reads++;
                var next=(frame.Area,frame.Party,(int)frame.Facing,frame.Flags.Count(b=>(b&7)==7));
                if(changes.Count==0 || changes[^1]!=next)
                {
                    changes.Add(next);
                    var geom=LandsOfLoreSave.LoadFeatures(root,frame.Area).Decode(frame.Walls,new HashSet<int> { frame.Party });
                    if (geom==null || frame.Walls.Length!=4096 || frame.Flags.Length!=1024)
                        throw new InvalidOperationException("Invalid real map payload.");
                    Console.WriteLine(mode+" "+next);
                }
            }
            System.Threading.Thread.Sleep(125);
        }
        if(reads<20) throw new InvalidOperationException("Live polling failed repeatedly.");
        Console.WriteLine($"PASS {reads} verified bounded reads, {changes.Count} distinct states.");
    }
}
