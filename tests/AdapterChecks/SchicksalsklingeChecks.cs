#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Windows;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class SchicksalsklingeChecks
{
    internal static void Live()
    {
        using var session=SchicksalsklingeDosLive.Connect()??throw new InvalidOperationException("SCHICKM DOS guest not detected.");
        for(int i=0;i<60;i++)
        {
            if(session.TryRead(out var frame) && frame is not null)
            {
                Console.WriteLine($"PASS live SCHICKM: {frame.MapName(false)}, {frame.X}/{frame.Y}, {frame.Facing}, {frame.Width}x16");
                if(!frame.Dungeon && frame.Area==1 && (frame.Visited[14*4]&0x20)!=0)
                {
                    var map=new LevelMap{Level=1,CustomWidth=32,CustomHeight=16}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
                    SchicksalsklingeMap.Apply(map,frame);
                    if(map.Markers.GetValueOrDefault(450)!="Zw") throw new InvalidOperationException("Live Old Fortress marker missing.");
                    Console.WriteLine("PASS live Old Fortress at 2/14.");
                }
                if(frame.Dungeon)
                {
                    var map=new LevelMap{Level=frame.Area,CustomWidth=16,CustomHeight=16}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
                    SchicksalsklingeMap.Apply(map,frame);
                    if(frame.Area==1224 && (frame.Visited[14*4]&0x80)!=0 &&
                        map.Floor(14*16)!=DungeonTileFeature.StairsUp)
                        throw new InvalidOperationException("Live Old Fortress exit marker missing.");
                    Console.WriteLine($"Live archive lock entries: {frame.LockTiles?.Count ?? 0}; floors "+string.Join(", ",map.SavedFloors.GroupBy(x=>x.Value).Select(g=>$"{g.Key}={g.Count()}"))+
                        "; walls "+string.Join(", ",map.SavedWalls.GroupBy(x=>x.Value).Select(g=>$"{g.Key}={g.Count()}")));
                }
                VerifyWindow(frame);
                return;
            }
            System.Threading.Thread.Sleep(125);
        }
        throw new InvalidOperationException("SCHICKM found but no active party.");
    }

    internal static void VerifyAutomatic()
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Schick-Auto-"+Guid.NewGuid(),"settings.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());
                var canvas=(MapCanvas)window.FindName("Overview");
                var status=(System.Windows.Controls.TextBlock)window.FindName("Status");
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                var frame=new System.Windows.Threading.DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(35);
                var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
                timer.Tick+=(_,_) =>
                {
                    if(canvas.Party>=0 || DateTime.UtcNow>=until)frame.Continue=false;
                };
                timer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                timer.Stop();
                if(canvas.Party<0 || canvas.Map?.NoteProfile!=SchicksalsklingeDosLive.Profile || !status.Text.Contains("DOSBox"))
                    throw new InvalidOperationException("No automatic Schicksalsklinge map: "+status.Text);
                Console.WriteLine($"PASS automatic live map: {status.Text}, {canvas.Map.Tiles.Count} explored tiles, facing {canvas.Facing}.");
            }
            catch(Exception e) { error=e; }
            finally { window.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Automatic WPF detection failed.",error);
    }

    private static void VerifyWindow(SchicksalsklingeDosLive.Snapshot frame)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                string settings=Path.Combine(Path.GetTempPath(),"Schick-Mapper-"+Guid.NewGuid(),"settings.json");
                var window=new MainWindow(settings);
                try
                {
                    window.ApplySchicksalsklingeFrame(frame);
                    var canvas=(MapCanvas)window.FindName("Overview");
                    var status=(System.Windows.Controls.TextBlock)window.FindName("Status");
                    if(canvas.Party!=frame.Block || canvas.Facing!=frame.Facing || !status.Text.Contains("DOSBox"))
                        throw new InvalidOperationException("Wrong plotted party or connection.");
                    if(window.FindName("SchickManualButton")!=null ||
                       ((FrameworkElement)window.FindName("SchickGameOptions")).Visibility!=Visibility.Visible ||
                       ((FrameworkElement)window.FindName("SchickPasswordHelpButton")).Visibility!=Visibility.Visible)
                        throw new InvalidOperationException("Active Schicksalsklinge should show help only in Game options.");
                    if(canvas.Map!.Markers.ContainsValue("Zw") && (MapCanvas.ObservedSymbols(canvas.Map)&(1UL<<51))==0) throw new InvalidOperationException("Fortress legend missing.");
                    canvas.Measure(new Size(650,460));
                    canvas.Arrange(new Rect(0,0,650,460));
                    var image=new System.Windows.Media.Imaging.RenderTargetBitmap(650,460,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    image.Render(canvas);
                    Console.WriteLine($"PASS WPF map and handout button; {canvas.Map!.Tiles.Count} explored tiles.");
                }
                finally{window.Close();}
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("WPF verification failed.",error);
    }

    internal static void NativeSpells(string german,string english)
    {
        foreach(var (folder,isEnglish) in new[]{(german,false),(english,true)})
        {
            var names=BladeNativeSpellNames.Load(folder,isEnglish);
            if(names.Length!=85 || BladeNativeSpellNames.Load(folder,!isEnglish).Length!=0)
                throw new InvalidOperationException("Native spell list missing or wrong edition accepted.");
            var guide=SchicksalsklingeSpellHelp.Search("",nativeAliases:names).ToArray();
            if(!guide.Select(s=>s.NativeName).SequenceEqual(names) ||
               guide.Any(s=>SchicksalsklingeSpellHelp.Search(s.NativeName!,nativeAliases:names).First().De!=s.De))
                throw new InvalidOperationException("An exact native menu name did not select its own card first.");
            string Expected(string name)=>SchicksalsklingeSpellHelp.Search(name,nativeAliases:names).First().De;
            if(Expected(isEnglish?"FIAT LUX":"FLIM FLAM")!="Flim Flam Funkel" ||
               Expected(isEnglish?"BALM":"BALSAM")!="Balsam Salabunde" ||
               Expected(isEnglish?"BAMBALADAM":"BANNBALADIN")!="Bannbaladin" ||
               Expected("FORAMEN")!="Foramen Foraminor" ||
               Expected(isEnglish?"PENETRATING":"PENETRIZZEL")!="Penetrizzel Holz und Stein" ||
               Expected(isEnglish?"BLOOD AND F.":"FUROR BLUT")!="Furor Blut" ||
               Expected(isEnglish?"CALM THE STORM":"STURMGEBRÜLL")!="Sturmgebrüll")
                throw new InvalidOperationException("Known identities shifted from the native slot order.");
        }
        if(BladeNativeSpellNames.Read(System.Text.Encoding.ASCII.GetBytes("INTUITION\0DOMINATION\0DESTRUCTION\0GARDIANUM\0"),true).Length!=0)
            throw new InvalidOperationException("Truncated table accepted.");
        Console.WriteLine("PASS 85 exact Blade DOS spell names per edition, correct search priority and wrong-edition/truncation guards.");
    }

    internal static void SpellHelp()
    {
        if(SchicksalsklingeSpellHelp.Search("").Count!=85 ||
           SchicksalsklingeSpellHelp.Search("licht").First().En!="Fiat Lux" ||
           SchicksalsklingeSpellHelp.Search("flim light").Single().De!="Flim Flam Funkel" ||
           SchicksalsklingeSpellHelp.Search("tür schloss").First().De!="Foramen Foraminor" ||
           SchicksalsklingeSpellHelp.Search("balsam health").Single().En!="Balm of Roond" ||
           SchicksalsklingeSpellHelp.Search("unbekanntxyz").Count!=0 ||
           SchicksalsklingeSpellHelp.Search("").Select(s=>s.De).Distinct().Count()!=85 ||
           SchicksalsklingeSpellHelp.Search("solidirid").Single().Status!=SchicksalsklingeSpellHelp.Availability.NoStandardEffect ||
           SchicksalsklingeSpellHelp.Search("krähenruf").Single().Status!=SchicksalsklingeSpellHelp.Availability.Situational)
            throw new InvalidOperationException("Bilingual spell search failed.");
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                var help=new SchicksalsklingeSpellHelp(false);
                try
                {
                    var body=(System.Windows.Controls.DockPanel)help.Content;
                    var header=(System.Windows.Controls.StackPanel)body.Children[0];
                    var filter=(System.Windows.Controls.DockPanel)header.Children[1];
                    var language=(System.Windows.Controls.ComboBox)filter.Children[0];
                    var query=(System.Windows.Controls.TextBox)filter.Children[1];
                    var rows=(System.Windows.Controls.StackPanel)((System.Windows.Controls.ScrollViewer)body.Children[2]).Content;
                    string Label()=>((System.Windows.Controls.TextBlock)((System.Windows.Controls.StackPanel)
                        ((System.Windows.Controls.Border)rows.Children[0]).Child).Children[0]).Text;
                    query.Text="Fiat Lux";
                    if(rows.Children.Count!=1 || Label()!="Flim Flam Funkel")
                        throw new InvalidOperationException("German filtered help card missing.");
                    language.SelectedIndex=1;
                    if(!help.Title.Contains("Spell guide") || rows.Children.Count!=1 || Label()!="Fiat Lux" || query.Text!="Fiat Lux")
                        throw new InvalidOperationException("Changing language did not retain the search and translate the card.");
                    var size=new Size(320,340);
                    body.Measure(size);
                    body.Arrange(new Rect(size));
                    var image=new System.Windows.Media.Imaging.RenderTargetBitmap(320,340,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    image.Render(body);
                }
                finally{help.Close();}
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("WPF spell help failed.",error);
        Console.WriteLine("PASS 85 bilingual spell cards, German/English effect and alias search, retained query and compact WPF layout.");
    }

    internal static void GameOptions()
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Schick-Options-"+Guid.NewGuid(),"settings.json"));
                try
                {
                    var button=(System.Windows.Controls.Button)window.FindName("GameOptionsButton");
                    var panel=(FrameworkElement)window.FindName("GameOptionsPanel");
                    var toggle=(System.Windows.Controls.CheckBox)window.FindName("SchickSpoilerToggle");
                    var canvas=(MapCanvas)window.FindName("Overview");
                    if(button.Visibility!=Visibility.Collapsed)
                        throw new InvalidOperationException("No-game options should be hidden.");
                    var frame=new SchicksalsklingeDosLive.Snapshot(1224,16,4,11,DungeonFacing.East,true,
                        new byte[256],new byte[64],[]);
                    const int secret=11*16+4, unseen=7*16+11;
                    frame.Visited[11*4]=8;
                    frame.Tiles[secret+1]=0xa0;
                    frame.Tiles[unseen+1]=0xa0;
                    window.ApplySchicksalsklingeFrame(frame);
                    if(button.Visibility!=Visibility.Visible || toggle.IsChecked!=false)
                        throw new InvalidOperationException("Wrong game or unsafe default.");
                    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    if(panel.Visibility!=Visibility.Visible)throw new InvalidOperationException("Menu not opened.");
                    var map=canvas.Map!;
                    void Switch(bool enabled)
                    {
                        toggle.IsChecked=enabled;
                        toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    Switch(true);
                    if(map.Wall(secret,1)!=DungeonWallFeature.SecretDoorSpoiler || map.Edge(secret,1)!=DungeonEdge.Wall ||
                        map.Wall(unseen,1)!=DungeonWallFeature.None || map.Tiles.Contains(unseen) ||
                        (MapCanvas.ObservedSymbols(map)&(1UL<<52))==0)
                        throw new InvalidOperationException("Spoiler badge, unchanged wall, fog or legend mismatch.");
                    canvas.Measure(new Size(650,460));
                    canvas.Arrange(new Rect(0,0,650,460));
                    new System.Windows.Media.Imaging.RenderTargetBitmap(650,460,96,96,System.Windows.Media.PixelFormats.Pbgra32).Render(canvas);
                    Switch(false);
                    if(map.Wall(secret,1)!=DungeonWallFeature.None || (MapCanvas.ObservedSymbols(map)&(1UL<<52))!=0)
                        throw new InvalidOperationException("Spoiler did not clear immediately.");
                    window.ApplySchicksalsklingeFrame(frame with {FeatureFlags=1});
                    Switch(true);
                    if(map.Edge(secret,1)!=DungeonEdge.Door || map.Wall(secret,1)==DungeonWallFeature.SecretDoorSpoiler)
                        throw new InvalidOperationException("An ordinary discovered door acquired a spoiler badge.");
                    Console.WriteLine("PASS WPF contextual menu, opt-in and off, spoiler legend and rendering, fog, unchanged game geometry.");
                    ArkaniaMapTitleChecks.Run();
                }
                finally{window.Close();}
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Game options verification failed.",error);
    }

    internal static void Synthetic()
    {
        byte[] raw=new byte[SchicksalsklingeDosLive.Body];
        int A(int offset)=>offset-SchicksalsklingeDosLive.Base;
        void Set(int address,int value)=>raw[A(address)]=(byte)value;
        void Num(int address,int value)=>BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(A(address)),(ushort)value);
        Set(0x2ca7,1);Num(0x2ccb,1);Set(0x2d36,1);Set(0x2d3c,1);Set(0x2d3d,1);
        Num(0x2d44,9);Num(0x2d46,8);Set(0x2d67,1);Set(0xbd94,32);
        Set(0xbd95+8*32+10,45);
        Set(0xe442+4*8+1,0x60);
        Num(0x5eb8,12);Num(0xc025,10*256+8);Set(0xc027,2);Num(0xc02b,0xffff);
        Num(0xbd25,1);
        if(SchicksalsklingeDosLive.Decode(raw,out _))throw new InvalidOperationException("Pregame accepted.");
        Num(0xbd25,0);
        if(!SchicksalsklingeDosLive.Decode(raw,out var frame) || frame is null ||
            frame.MapName(false)!="Thorwal" || frame.Block!=265 || frame.Facing!=DungeonFacing.East)
            throw new InvalidOperationException("Town test parsed incorrectly.");
        var map=new LevelMap{Level=1,CustomWidth=32,CustomHeight=16}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
        SchicksalsklingeMap.Apply(map,frame);
        if(map.Markers.GetValueOrDefault(266)!="Te" || !map.Tiles.SetEquals(new[]{265,266}))
            throw new InvalidOperationException("Town symbols/fog mismatch.");

        byte[] gate=new byte[6];
        BinaryPrimitives.WriteUInt16LittleEndian(gate,2*256+14);
        gate[2]=17; gate[3]=45;
        var townWithGate=frame with {Locations=gate, Visited=(byte[])frame.Visited.Clone()};
        townWithGate.Tiles[14*32+2]=96;
        SchicksalsklingeMap.Apply(map,townWithGate);
        if(map.Markers.ContainsKey(450)) throw new InvalidOperationException("Unexplored fortress leaked.");
        townWithGate.Visited[14*4]=0x20;
        SchicksalsklingeMap.Apply(map,townWithGate);
        if(map.Markers.GetValueOrDefault(450)!="Zw")
            throw new InvalidOperationException("Fortress marker missing.");
        SchicksalsklingeMap.Apply(map,townWithGate with {Area=2});
        if(map.Markers.ContainsKey(450)) throw new InvalidOperationException("Fortress leaked into another town.");
        Console.WriteLine("PASS explored Old Fortress marker and legend; no reveal in fog or other towns.");

        var native=frame with {Area=1032,Width=16,X=2,Y=2,Dungeon=true,Tiles=new byte[256],Visited=new byte[64],Locations=[]};
        native.Visited[8]=0x38;
        native.Tiles[35]=0x10;
        native.Tiles[36]=0x60;
        var dungeon=new LevelMap{Level=native.Area,CustomWidth=16,CustomHeight=16};
        SchicksalsklingeMap.Apply(dungeon,native);
        if(dungeon.Edge(34,1)!=DungeonEdge.Door || dungeon.Floor(36)!=DungeonTileFeature.Pit)
            throw new InvalidOperationException("Closed door/pit mismatch.");
        if(dungeon.CenteredTileDoors.Count!=1 || !MapCanvas.TryCenteredLoreDoor(dungeon,35,0,out var spatialDoor) ||
           spatialDoor!=DungeonEdge.Door || !MapCanvas.IsEdgeToNativeDoorTile(dungeon,34,1))
            throw new InvalidOperationException("Closed native door did not resolve to one center.");
        native.Tiles[35]=0x20;
        SchicksalsklingeMap.Apply(dungeon,native);
        if(dungeon.Edge(34,1)!=DungeonEdge.DoorOpen) throw new InvalidOperationException("Door state failed to update.");
        var corridor=native with { Area=1048,Tiles=Enumerable.Repeat((byte)0xf0,256).ToArray(),Visited=new byte[64] };
        corridor.Tiles[7*16+10]=corridor.Tiles[9*16+10]=corridor.Tiles[11*16+10]=0x01;
        corridor.Tiles[8*16+10]=0x20;
        corridor.Tiles[10*16+10]=0x10;
        foreach(int y in Enumerable.Range(7,5)) corridor.Visited[y*4+1]=0x20;
        SchicksalsklingeMap.Apply(dungeon,corridor);
        if(dungeon.CenteredTileDoors.Count!=2 ||
           !MapCanvas.TryCenteredLoreDoor(dungeon,8*16+10,0,out var corridorOpen) || corridorOpen!=DungeonEdge.DoorOpen ||
           !MapCanvas.TryCenteredLoreDoor(dungeon,10*16+10,0,out var corridorClosed) || corridorClosed!=DungeonEdge.Door ||
           !MapCanvas.EdgeReportsCenteredLoreDoor(dungeon,7*16+10,2) ||
           !MapCanvas.EdgeReportsCenteredLoreDoor(dungeon,9*16+10,0) ||
           !MapCanvas.EdgeReportsCenteredLoreDoor(dungeon,9*16+10,2))
            throw new InvalidOperationException("Through-tile doors doubled or two distinct doors merged.");
        corridor.Visited[8*4+1]=0;
        SchicksalsklingeMap.Apply(dungeon,corridor);
        if(dungeon.CenteredTileDoors.Count!=1 || MapCanvas.TryCenteredLoreDoor(dungeon,8*16+10,0,out _))
            throw new InvalidOperationException("Unexplored door exposed.");
        Console.WriteLine("PASS one centered symbol per native door tile; distinct doors and native fog preserved.");
        var fortress=native with {Area=1224, Tiles=new byte[256],Visited=new byte[64],LockTiles=new HashSet<int>{35}};
        void Seen(SchicksalsklingeDosLive.Snapshot f,int x,int y)=>f.Visited[y*4+(x>>3)]|=(byte)(128>>(x&7));
        foreach(var (x,y) in new[]{(2,2),(3,2),(4,2),(5,2),(4,11),(7,6),(6,11)})
            Seen(fortress,x,y);
        fortress.Tiles[35]=0x10;
        fortress.Tiles[36]=0x30;
        fortress.Tiles[37]=0x40;
        fortress.Tiles[post(5,11)]=0xa0;
        int post(int x,int y)=>y*16+x;
        SchicksalsklingeMap.Apply(dungeon,fortress);
        if(dungeon.Wall(34,1)!=DungeonWallFeature.Keyhole ||
            dungeon.Floor(36)!=DungeonTileFeature.StairsDown || dungeon.Floor(37)!=DungeonTileFeature.StairsUp ||
            dungeon.Edge(post(4,11),1)!=DungeonEdge.Wall || dungeon.Wall(post(7,6),0)!=DungeonWallFeature.Chest)
            throw new InvalidOperationException("Fortress lock/stairs/loot/fog mismatch.");
        var found=fortress with {FeatureFlags=1};
        if(SchicksalsklingeMap.SameMap(fortress,found))throw new InvalidOperationException("Feature-only update was ignored.");
        SchicksalsklingeMap.Apply(dungeon,found);
        if(dungeon.Edge(post(4,11),1)!=DungeonEdge.Door)throw new InvalidOperationException("Discovered secret door missing.");
        SchicksalsklingeMap.Apply(dungeon,found with {FeatureFlags=2});
        if(dungeon.Edge(post(4,11),1)!=DungeonEdge.DoorOpen)throw new InvalidOperationException("Secret door did not open.");
        fortress.Tiles[35]=0x20;
        SchicksalsklingeMap.Apply(dungeon,fortress);
        if(dungeon.Wall(34,1)!=DungeonWallFeature.None)throw new InvalidOperationException("Open door has a lock icon.");
        var lever=fortress with {Area=1048,FeatureFlags=0,Tiles=new byte[256],Visited=new byte[64]};
        SchicksalsklingeMap.Apply(dungeon,lever);
        if(dungeon.Wall(post(9,11),3)!=DungeonWallFeature.None)throw new InvalidOperationException("Unexplored lever leaked.");
        Seen(lever,9,11);
        SchicksalsklingeMap.Apply(dungeon,lever);
        if(dungeon.Wall(post(9,11),3)!=DungeonWallFeature.LeverOff)throw new InvalidOperationException("Lever missing.");
        SchicksalsklingeMap.Apply(dungeon,lever with {FeatureFlags=1});
        if(dungeon.Wall(post(9,11),3)!=DungeonWallFeature.LeverOn)throw new InvalidOperationException("Lever state mismatch.");
        var hint=fortress with {Area=1033,Tiles=new byte[256],Visited=new byte[64]};
        Seen(hint,12,5);
        SchicksalsklingeMap.Apply(dungeon,hint);
        if(dungeon.Wall(post(12,5),0)!=DungeonWallFeature.Inscription)throw new InvalidOperationException("Inscription missing.");
        Console.WriteLine("PASS stairs both ways, lock follows door, secret discovery and opening, depot, lever states, inscription and fog.");
        Console.WriteLine("PASS no map during pregame; Thorwal position/fog/temple, dungeon door transition and pit.");
        VerifyWindow(townWithGate);
    }
}
