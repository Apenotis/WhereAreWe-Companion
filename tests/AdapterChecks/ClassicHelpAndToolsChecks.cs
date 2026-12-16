#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class ClassicHelpAndToolsChecks
{
    internal static void Run(string loreRoot)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                string folder=Path.Combine(Path.GetTempPath(),"ClassicTools-"+Guid.NewGuid());
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"SCHICKM.EXE"),"fixture");
                var local=Path.Combine(folder,"passcodes.pdf");
                File.WriteAllText(local,"fixture");
                if(MainWindow.ManualIn(folder)!=local || MainWindow.SchickPasswordHelpTarget(local)!=local ||
                    MainWindow.SchickPasswordHelpTarget(null)!=MainWindow.SchickOnlinePasswordHelp ||
                    MainWindow.SchickPasswordHelpTarget(Path.Combine(folder,"missing.pdf"))!=MainWindow.SchickOnlinePasswordHelp)
                    throw new InvalidOperationException("Password-help paths are not edition-independent.");
                var window=new MainWindow(Path.Combine(folder,"preferences.json"));
                try
                {
                    var rail=(FrameworkElement)window.FindName("MarkerToolsRail");
                    var options=(Button)window.FindName("GameOptionsButton");
                    var library=(Button)window.FindName("LibraryButton");
                    var language=(ComboBox)window.FindName("UiLanguagePicker");
                    var canvas=(MapCanvas)window.FindName("Overview");
                    language.SelectedIndex=0;
                    if(!Equals(library.Content,"Kartenbibliothek"))
                        throw new InvalidOperationException("German library label must not use a trailing ellipsis.");
                    language.SelectedIndex=1;
                    if(!Equals(library.Content,"Map library"))
                        throw new InvalidOperationException("English library label must not use a trailing ellipsis.");
                    AssertGenericMore(window,options);
                    VerifyLibraryNotice();
                    VerifyLibraryReturn(window,canvas);
                    var demo=(Button)window.FindName("DemoButton");
                    demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    AssertGenericMore(window,options);
                    demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if(rail.Visibility!=Visibility.Collapsed ||
                        MainWindow.PendingGameOptionsProfile(true,false,false)!=SchicksalsklingeDosLive.Profile ||
                        MainWindow.PendingGameOptionsProfile(false,true,false)!=SternenschweifDosLive.Profile ||
                        MainWindow.PendingGameOptionsProfile(false,false,true)!=RivaDosLive.Profile ||
                        MainWindow.PendingGameOptionsProfile(false,false,false)!=null ||
                        MainWindow.PendingGameOptionsProfile(true,true,false)!=null)
                        throw new InvalidOperationException("Unexpected startup tools or pending game context.");
                    var nativeMap=new LevelMap { Level=1, Underkeep=true, UnderkeepLevelName="Village" };
                    nativeMap.Tiles.Add(1);
                    Set(window,"imported",new Dictionary<int,LevelMap>{[1]=nativeMap});
                    Invoke(window,"Refresh");
                    if(canvas.Map?.Underkeep!=true)
                        throw new InvalidOperationException("Test did not reach an Underkeep map.");
                    AssertGenericMore(window,options);
                    Set(window,"imported",null);
                    var tiles=new byte[512]; var visited=new byte[64]; visited[0]=0xc0;
                    window.ApplySchicksalsklingeFrame(new SchicksalsklingeDosLive.Snapshot(1,32,1,0,DungeonFacing.East,false,tiles,visited,[]));
                    CheckMarker(window,rail,canvas,1,"Schicksalsklinge");
                    if(options.Visibility!=Visibility.Visible ||
                        ((FrameworkElement)window.FindName("SchickGameOptions")).Visibility!=Visibility.Visible ||
                        ((FrameworkElement)window.FindName("StarPasswordButton")).Visibility!=Visibility.Collapsed)
                        throw new InvalidOperationException("Schicksalsklinge game-specific controls were not scoped correctly.");
                    options.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if(!((VerticalDrawer)window.FindName("GameOptionsDrawer")).Expanded)
                        throw new InvalidOperationException("Schicksalsklinge game options did not open.");
                    // A brief read gap in the same game is harmless. A closed emulator
                    // during that same grace period must unblock the next game's scan.
                    var lastSeen=(DateTime)Get(window,"schickSeen")!;
                    var grace=lastSeen.AddMilliseconds(200);
                    if(!window.HandleSchicksalsklingeNoFrame(true,grace) || canvas.Map?.NoteProfile!=SchicksalsklingeDosLive.Profile)
                        throw new InvalidOperationException("A short Schicksalsklinge read gap dropped the live map.");
                    Set(window,"nextScan",lastSeen.AddSeconds(5));
                    if(window.HandleSchicksalsklingeNoFrame(false,grace) || Get(window,"imported")!=null ||
                        (DateTime)Get(window,"nextScan")! != default || canvas.Map?.NoteProfile==SchicksalsklingeDosLive.Profile)
                        throw new InvalidOperationException("A fast Schicksalsklinge exit retained the stale map or blocked the next scan.");
                    var reopened=new SchicksalsklingeDosLive.Snapshot(1,32,1,0,DungeonFacing.East,false,tiles,visited,[]);
                    window.ApplySchicksalsklingeFrame(reopened);
                    if(window.HandleSchicksalsklingeNoFrame(true,((DateTime)Get(window,"schickSeen")!).AddSeconds(3)) ||
                        Get(window,"imported")!=null)
                        throw new InvalidOperationException("The read timeout did not release the live map.");
                    Set(window,"loreLiveMode",true);
                    Set(window,"landsOfLoreDataFolder",loreRoot);
                    Set(window,"imported",new Dictionary<int,LevelMap>());
                    var flags=new byte[1024]; flags[64]=7;
                    Invoke(window,"ApplyLandsOfLoreFrame",new LandsOfLoreLiveFrame(1,64,DungeonFacing.North,new byte[4096],flags));
                    CheckMarker(window,rail,canvas,64,"Lands of Lore");
                    // Lands of Lore stores markers with a native save digest, not in general preferences.
                    var loreNotes=(MainWindow.Exploration)Get(window,"loreSessionNotes")!;
                    var digest=new string('A',64);
                    Invoke(window,"SaveLoreNotes",digest,loreNotes);
                    var savedLoreNotes=new LandsOfLoreNoteCheckpoints(Path.Combine(folder,"preferences.json")).Load(digest);
                    if(!savedLoreNotes.Categories.TryGetValue("1:64",out var savedMarker) ||
                        !loreNotes.Categories.TryGetValue("1:64",out var placedMarker) || savedMarker!=placedMarker)
                        throw new InvalidOperationException("The Lands of Lore save checkpoint lost its marker.");
                    if(options.Visibility!=Visibility.Visible ||
                        ((FrameworkElement)window.FindName("LoreItemHelpButton")).Visibility!=Visibility.Visible ||
                        ((FrameworkElement)window.FindName("SchickGameOptions")).Visibility!=Visibility.Collapsed ||
                        ((VerticalDrawer)window.FindName("GameOptionsDrawer")).Expanded)
                        throw new InvalidOperationException("Switching to Lands of Lore left a foreign game option open.");
                    var beforeLoad=new LandsOfLoreLiveFrame(1,64,DungeonFacing.North,new byte[4096],new byte[1024],12);
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad);
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad with { Party=65, PlaySeconds=13 });
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad with { PlaySeconds=14 });
                    if(canvas.Map?.Tiles.SetEquals([64,65])!=true)
                        throw new InvalidOperationException("Returning on foot incorrectly reset exploration.");
                    var timestamp=DateTime.UtcNow;
                    Set(window,"loreLastSeen",timestamp);
                    window.HandleLandsOfLoreNoFrame(true,timestamp.AddSeconds(12));
                    if(window.ImportedLibraryEntries().Length!=1 || canvas.Party!=-1)
                        throw new InvalidOperationException("A long transition in the same game dropped the library or left a stale player marker.");
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad with { Area=2, Party=100, PlaySeconds=27 });
                    var picker=(ComboBox)window.FindName("Levels");
                    if(picker.Visibility!=Visibility.Visible || picker.Items.Count!=3 ||
                        !window.ImportedLibraryEntries().Select(x=>x.Level).Order().SequenceEqual(new[]{1,2}) ||
                        ((Dictionary<int,LevelMap>)Get(window,"imported")!)[1].Tiles.SetEquals([64,65])!=true)
                        throw new InvalidOperationException("A transition must retain both explored areas and the original tiles.");
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad with { Area=2, Party=100, PlaySeconds=35 });
                    window.HandleLandsOfLoreNoFrame(true,timestamp.AddSeconds(14));
                    Invoke(window,"ApplyLandsOfLoreFrame",beforeLoad with { PlaySeconds=31 });
                    if(canvas.Map?.Tiles.SetEquals([64])!=true || window.ImportedLibraryEntries().Length!=1 ||
                        picker.Visibility!=Visibility.Collapsed)
                        throw new InvalidOperationException("An older play time at the same location kept later exploration.");
                    window.HandleLandsOfLoreNoFrame(false,timestamp.AddSeconds(15));
                    if(Get(window,"imported")!=null) throw new InvalidOperationException("A closed game must release its live maps.");
                    string persisted=File.ReadAllText(Path.Combine(folder,"preferences.json"));
                    if(!persisted.Contains("Schicksalsklinge") || persisted.Contains("LandsOfLore"))
                        throw new InvalidOperationException("Game-specific marker records were not saved.");
                    Console.WriteLine("PASS WPF classic marker rail, marker placement and per-game save for both game adapters; properly scoped game menus, password help context, and localized library labels and notices, and return to the current map.");
                }
                finally{window.Close();}
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Classic UI verification failed.",error);
    }

    private static void AssertGenericMore(MainWindow window, Button options)
    {
        var more = (Button)window.FindName("MoreToolbarButton");
        var drawer = (VerticalDrawer)window.FindName("MoreToolbarDrawer");
        var panel = (Border)window.FindName("MoreToolbarPanel");
        if(!drawer.Expanded)
            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var buttons = ((WrapPanel)panel.Child).Children.OfType<Button>()
            .Where(button => button.Visibility == Visibility.Visible).Select(button => button.Name).ToArray();
        if(!drawer.Expanded || options.Visibility != Visibility.Collapsed ||
            !new[] { "HelpButton", "MapperInfoButton", "MapperUpdateButton" }.All(buttons.Contains) ||
            buttons.Any(name => name is not ("HelpButton" or "MapperInfoButton" or "MapperUpdateButton" or "LandsOfLoreScummLiveButton" or "LandsOfLoreDosLiveButton" or "LandsOfLoreImportButton")))
            throw new InvalidOperationException($"Unexpected More: expanded={drawer.Expanded}, options={options.Visibility}, buttons={string.Join(",",buttons)}.");
        more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void VerifyLibraryReturn(MainWindow window, MapCanvas canvas)
    {
        var back=(Button)window.FindName("CurrentMapButton");
        if(back.Visibility!=Visibility.Collapsed)
            throw new InvalidOperationException("The return button should be hidden at startup.");

        // Native/live collection: selecting a library area must not unload it.
        foreach(var profile in new string?[] { null, SchicksalsklingeDosLive.Profile, SternenschweifDosLive.Profile,
            RivaDosLive.Profile, LandsOfLoreSave.Profile, "Grimrock", "Grimrock2" })
        {
            LevelMap Make(int level) => new LevelMap { Level=level, Underkeep=profile==null,
                UnderkeepLevelName=profile==null ? "Village" : null, Grimrock=profile is "Grimrock" or "Grimrock2",
                Grimrock2=profile=="Grimrock2" }.WithPersonalNotes(profile);
            var active=Make(1);
            var other=Make(2);
            active.Tiles.Add(1);
            other.Tiles.Add(2);
            var collection=new Dictionary<int,LevelMap>{ [1]=active, [2]=other };
            Set(window,"imported",collection);
            Invoke(window,"UpdateLevels",2);
            Invoke(window,"Refresh");
            if(back.Visibility!=Visibility.Visible || canvas.Map!=other)
                throw new InvalidOperationException("Return button unavailable in " + (profile ?? "Underkeep"));
            back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(back.Visibility!=Visibility.Collapsed || canvas.Map!=active || !ReferenceEquals(Get(window,"imported"),collection))
                throw new InvalidOperationException("Return lost the active map collection in " + (profile ?? "Underkeep"));
        }

        // Classic live session: a separate library snapshot is discarded, not the live map.
        Set(window,"imported",null);
        if(!DungeonPosition.TryDecode(1,11,1,out var party))
            throw new InvalidOperationException("Invalid test party");
        var geometry=new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],new byte[DungeonGeometry.WallFlagCount]);
        window.ApplyClassicLiveSample(party,geometry);
        var original=canvas.Map;
        var reference=new LevelMap{Level=1};
        reference.Tiles.UnionWith([11,12,13]);
        Invoke(window,"ShowLibraryPreview",reference);
        if(back.Visibility!=Visibility.Visible || canvas.Map!=reference || !canvas.Map.Tiles.Contains(13))
            throw new InvalidOperationException("Reference preview did not open.");
        back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(back.Visibility!=Visibility.Collapsed || canvas.Map!=original || canvas.Map!.Tiles.Contains(13) || Get(window,"imported")!=null)
            throw new InvalidOperationException("Reference preview modified live exploration or failed to return.");
        Set(window,"live",false);
        Set(window,"position",null);
        Invoke(window,"UpdateLevels",0);
        Invoke(window,"Refresh");
    }
    private static void VerifyLibraryNotice()
    {
        foreach(bool english in new[] { false, true })
        {
            var entries = new MapLibraryWindow.Entry[] { new(1, "Visited", true), new(2, "Reference") };
            var window=new MapLibraryWindow("Test",entries,english);
            try
            {
                var layout=(DockPanel)window.Content;
                var text=(TextBlock)((StackPanel)layout.Children[0]).Children[0];
                if(!window.Title.StartsWith(english ? "Map library" : "Kartenbibliothek",StringComparison.Ordinal) ||
                    !text.Text.Contains(english ? "unexplored areas" : "unerforschte Gebiete",StringComparison.Ordinal) ||
                    !text.Text.Contains(english ? "live map" : "Live-Karte",StringComparison.Ordinal))
                    throw new InvalidOperationException("Localized reference map notice missing.");
            }
            finally { window.Close(); }
        }
        var explored=new MapLibraryWindow("Underkeep",[new(1,"Village",true)],true);
        try
        {
            var filters=(StackPanel)((DockPanel)explored.Content).Children[0];
            if(!((TextBlock)filters.Children[0]).Text.Contains("already explored",StringComparison.Ordinal))
                throw new InvalidOperationException("Explored-only libraries need the correct notice.");
        }
        finally { explored.Close(); }
    }
    private static void CheckMarker(MainWindow window,FrameworkElement rail,MapCanvas canvas,int block,string game)
    {
        if(rail.Visibility!=Visibility.Visible || Invoke(window,"PlaceMarkerTool",7,block) is not true ||
            !canvas.Map!.Categories.ContainsKey(block) || Invoke(window,"PlaceMarkerTool",7,block+2) is not false)
            throw new InvalidOperationException(game+" marker rail or explored-tile placement failed.");
    }

    private static object? Invoke(MainWindow window,string name,params object[] args)=>
        typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(window,args);

    private static object? Get(MainWindow window,string name)=>
        typeof(MainWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(window);

    private static void Set(MainWindow window,string name,object? value)=>
        typeof(MainWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(window,value);
}

