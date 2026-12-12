#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class LandsOfLoreHelpChecks
{
    internal static void Run(string output)
    {
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                Directory.CreateDirectory(output);
                CheckBookDecoder(); CheckCampaignData();
                var prefs=Path.Combine(Path.GetTempPath(),"LoLHelp-"+Guid.NewGuid(),"preferences.json");
                var main=new MainWindow(prefs);
                main.ShowActivated=false;
                main.ShowInTaskbar=false;
                main.Opacity=0;
                try { main.Show(); CheckWindow(main,output); CheckRouteWindow(main,output); CheckCompletedHints(main); CheckMineStages(main); CheckSessionNotes(main,prefs); }
                finally { main.Close(); }
            }
            catch(Exception ex) { error=ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null) throw new InvalidOperationException("Lands of Lore help did not pass.",error);
        Console.WriteLine("PASS Lands of Lore help: contextual opt-in spoilers, bilingual spell ranks, loaded spellbook, isolated game menu.");
    }

    private static void CheckSessionNotes(MainWindow main,string prefs)
    {
        const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var type=typeof(MainWindow);
        object? Call(string name,params object?[] args)=>type.GetMethod(name,Hidden)!.Invoke(main,args);
        void Set(string name,object value)=>type.GetField(name,Hidden)!.SetValue(main,value);
        var settings=type.GetField("settings",Hidden)!.GetValue(main)!;
        var old=(Dictionary<string,MainWindow.Exploration>)settings.GetType().GetProperty("OtherGames")!.GetValue(settings)!;
        old[LandsOfLoreSave.Profile]=new(){Notes=new(){{"1:557","old-shared-note"}}};
        LevelMap Map()
        {
            var map=LandsOfLoreSave.CreateMap(1,("Start","Start"));
            map.Tiles.Add(557); map.PreviewParty=557;
            return map;
        }
        var a=Map();
        var snap=new LandsOfLoreSave.Snapshot(1,557,DungeonFacing.North,new(){{1,a}},true);
        main.ShowLandsOfLore(snap);
        Check(a.Notes.Count==0,"Legacy shared notes are not exposed in a new run.");
        var store=(MainWindow.Exploration)Call("NoteStore",a)!;
        Check((bool)Call("SetTileCategory",1,557,0)!,"An explored tile accepts a personal marker.");
        Set("selectedLevel",1);
        Set("selected",557);
        var note=(TextBox)main.FindName("Note");
        note.IsEnabled=true;
        note.IsReadOnly=false;
        note.Text="only-in-this-run";
        Check(a.Notes.GetValueOrDefault(557)=="only-in-this-run" &&
            store.Notes.GetValueOrDefault("1:557")=="only-in-this-run","The real note editor routes to the draft.");
        Call("Persist");
        var json=File.ReadAllText(prefs);
        Check(json.Contains("old-shared-note")&&!json.Contains("only-in-this-run"),"Existing notes are preserved and new notes never serialized.");
        var frame=new LandsOfLoreLiveFrame(1,557,DungeonFacing.North,new byte[4096],new byte[1024],50);
        Set("loreLast",frame);
        Set("loreLiveArea",1);
        // Same surface, one ordinary tick: do not lose the running notes.
        Call("ApplyLandsOfLoreFrame",frame with { PlaySeconds=51 });
        Check(a.Notes.ContainsKey(557)&&ReferenceEquals(store,Call("NoteStore",a)),"Ordinary updates preserve notes.");
        var wallTypes=(Dictionary<int,LandsOfLoreFeatures>)type.GetField("loreWallTypes",Hidden)!.GetValue(main)!;
        wallTypes[1]=new LandsOfLoreFeatures(1,new byte[14],new byte[12]);
        Set("landsOfLoreDataFolder",Path.GetDirectoryName(prefs)!);
        var checkpoints=new LandsOfLoreNoteCheckpoints(prefs);
        string exact=new('A',64), older=new('B',64);
        Check(checkpoints.Save(exact,store),"The exact save accepts a note checkpoint.");
        store.Notes["1:557"]="after-save-only";
        LevelMap Restore(string digest)
        {
            var next=Map();
            Call("UpdateLandsOfLoreFrame",frame,new LandsOfLoreSave.Snapshot(1,557,DungeonFacing.North,new(){{1,next}},false)
                {NotesCheckpoint=digest});
            return next;
        }
        var b=Restore(older);
        Check(b.Notes.Count==0&&b.Categories.Count==0,"A different save has no inherited notes or markers.");
        var saved=Restore(exact);
        Check(saved.Notes[557]=="only-in-this-run"&&saved.Categories.ContainsKey(557),"Reloading the same saved bytes restores the captured notes and markers, not later edits.");
        var afterDos=(MainWindow.Exploration)Call("NoteStore",b)!;
        afterDos.Notes["1:557"]="scumm-running";
        Call("ApplyLandsOfLoreFrame",frame with { PlaySeconds=10 });
        Check(((MainWindow.Exploration)Call("NoteStore",b)!).Notes.Count==0,"An unbound ScummVM rewind cannot inherit prior notes.");
        Check(!MainWindow.LoreClockJumpedForward(10,11,100) &&
            !MainWindow.LoreClockJumpedForward(10,17,6500) &&
            !MainWindow.LoreClockJumpedForward(10,20,9000) &&
            MainWindow.LoreClockJumpedForward(20,25000,100),
            "Only a forward jump larger than real elapsed time can be checked as a load.");
        Call("UpdateLandsOfLoreFrameCore",frame with { PlaySeconds=25000 },null,exact);
        Check(((MainWindow.Exploration)Call("NoteStore",b)!).Notes["1:557"]=="only-in-this-run",
            "A corroborated forward load brings back the correct checkpoint.");
        Check(LandsOfLoreScummVmLive.NoteWallMatches(76,78,true) &&
            !LandsOfLoreScummVmLive.NoteWallMatches(76,78,false) &&
            !LandsOfLoreScummVmLive.NoteWallMatches(78,79,true) &&
            !LandsOfLoreScummVmLive.NoteWallMatches(8,12,true),
            "Only verified cosmetic frames may differ; door state mismatches still reject the save.");
        var reopened=new LandsOfLoreNoteCheckpoints(prefs);
        Check(reopened.Load(exact).Notes["1:557"]=="only-in-this-run"&&
            reopened.Load(older).Notes.Count==0&&!checkpoints.Save("../invalid",store),"Checkpoint identity persists and cannot escape its folder.");
        Check(old[LandsOfLoreSave.Profile].Notes["1:557"]=="old-shared-note","Legacy storage still unchanged.");
        Console.WriteLine("PASS Lands of Lore notes: saved text and markers isolated by exact snapshot, unsaved edits discarded, legacy kept.");
    }
    private static void CheckCampaignData()
    {
        var de=LandsOfLoreHelpJourney.Hints(false);
        var en=LandsOfLoreHelpJourney.Hints(true);
        Check(de.Select(x=>x.Area).Distinct().Order().SequenceEqual(Enumerable.Range(1,29)), "All 29 areas have a hint.");
        Check(de.Count==en.Count && de.Zip(en).All(x=>x.First.Area==x.Second.Area &&
            x.First.Anchors.SequenceEqual(x.Second.Anchors) && x.First.Completion==x.Second.Completion &&
            x.First.Topic!=x.Second.Topic && x.First.Nudge!=x.Second.Nudge &&
            x.First.Detail!=x.Second.Detail && x.First.Solution!=x.Second.Solution &&
            x.First.Anchors.All(t=>(uint)t<1024)), "Bilingual campaign hints have identical native locations and completion.");
        (int Flag,LoreHelpProgress Expected)[] bits=[
            (25,LoreHelpProgress.SailedToSouthland),(29,LoreHelpProgress.RolandMet),
            (56,LoreHelpProgress.LoraRescued),(60,LoreHelpProgress.DraracleOfferingAccepted),
            (230,LoreHelpProgress.PaulsonRecruited),(359,LoreHelpProgress.CrucibleTaken),
            (451,LoreHelpProgress.DawnFreed)];
        foreach(var (flag,expected) in bits)
        {
            var raw=new byte[LandsOfLoreHelpProgress.BytesNeeded];
            raw[flag/8]=(byte)(1<<(flag%8));
            Check(LandsOfLoreHelpProgress.Decode(raw)==expected &&
                LandsOfLoreHelpProgress.Decode(raw.AsSpan(0,flag/8))==LoreHelpProgress.None,
                $"Only present and verified flag {flag} can complete its own hint.");
            Check(de.Count(x=>x.Completion==expected)==1,"Each validated flag has exactly one local card.");
        }
        // One permissive signal alone is never enough, including zeroed geometry
        // or a partly finished sequence. Only the exact passage and all steps count.
        byte[] walls=new byte[4096],flags=new byte[LandsOfLoreHelpProgress.BytesNeeded];
        int i=268*4;
        walls[i]=1;walls[i+1]=45;walls[i+2]=2;walls[i+3]=2;
        for(int bit=142;bit<=145;bit++) flags[bit/8]|=(byte)(1<<(bit%8));
        LoreHelpProgress Puzzle(int area=7)=>LandsOfLoreHelpProgress.Decode(flags,
            LandsOfLoreHelpProgress.Geometry(area,walls));
        Check(Puzzle()==LoreHelpProgress.None,"Four steps alone do not open the passage.");
        walls[i+1]=0;
        Check(Puzzle()==LoreHelpProgress.None,"One changed wall does not open the passage.");
        Array.Clear(walls,i,4);
        Check(Puzzle()==LoreHelpProgress.NichePassageOpened && Puzzle(6)==LoreHelpProgress.None,
            "The exact open passage in area 7 is required.");
        flags[145/8]=0;
        Check(Puzzle()==LoreHelpProgress.None,"An open-looking passage without all four steps is insufficient.");
        AssertFlag(310,LoreHelpProgress.ElixirCollected);
        AssertFlag(312,LoreHelpProgress.DawnTrailFound);
        AssertFlag(316,LoreHelpProgress.RecipeDeciphered);
        AssertFlag(452,LoreHelpProgress.RichardCured);
        void AssertFlag(int bit,LoreHelpProgress expected)
        {
            Array.Clear(flags);
            flags[bit/8]=(byte)(1<<(bit%8));
            Check(LandsOfLoreHelpProgress.Decode(flags)==expected,$"Flag {bit} confirms exactly its matching outcome.");
        }
        foreach(int bit in new[]{208,209,210,211}) flags[bit/8]|=(byte)(1<<(bit%8));
        Check(LandsOfLoreHelpProgress.Decode(flags).HasFlag(LoreHelpProgress.PumpRunning),"All pump prerequisites must hold.");
        flags[26]&=unchecked((byte)~(1<<2));
        Check(!LandsOfLoreHelpProgress.Decode(flags).HasFlag(LoreHelpProgress.PumpRunning),"Fuel alone does not confirm the pump.");
        Array.Clear(flags);
        flags[325/8]=(byte)(1<<(325%8));
        Array.Fill(walls,(byte)1);
        walls[240*4+2]=47;
        Check(LandsOfLoreHelpProgress.Decode(flags,LandsOfLoreHelpProgress.Geometry(17,walls))==LoreHelpProgress.None,
            "The barrier cutscene is not a completion.");
        Array.Clear(walls,240*4,4);
        Check(LandsOfLoreHelpProgress.Decode(flags,LandsOfLoreHelpProgress.Geometry(17,walls))==LoreHelpProgress.BarrierRemoved,
            "Only the exact fully opened barrier qualifies.");
        Array.Clear(flags);
        Array.Clear(walls,262*4,4);
        walls[295*4+3]=66;
        Check(LandsOfLoreHelpProgress.Decode(flags,LandsOfLoreHelpProgress.Geometry(7,walls))==LoreHelpProgress.DragonRouteOpened,
            "One verified dragon opening completes the alternate route.");
        var checks=new (int Area,int[] Items,LoreHelpProgress Expected)[]{
            (1,[244],LoreHelpProgress.WritObtained),(7,[246],LoreHelpProgress.SilverGobletObtained),
            (11,[220,212],LoreHelpProgress.RubyObtained|LoreHelpProgress.SwampWaterReady),
            (12,[28],LoreHelpProgress.PickObtained),(16,[200],LoreHelpProgress.PaulsonKeyObtained),
            (17,[213],LoreHelpProgress.HoneyReady),(22,[214],LoreHelpProgress.EarthPowderReady),
            (26,[221],LoreHelpProgress.DiamondObtained),(27,[20,21],LoreHelpProgress.CobraAndDragonObtained),
            (28,[23],LoreHelpProgress.UnicornObtained),(29,[22],LoreHelpProgress.HumanoidObtained)};
        foreach(var (area,items,expected) in checks)
        {
            Check(LandsOfLoreHelpProgress.WithPossession(area,0,items)==expected &&
                  LandsOfLoreHelpProgress.WithPossession(area,0,[])==0,"Exact current inventory, no cached completion.");
        }
        Check(LandsOfLoreHelpProgress.WithPossession(27,0,[20])==0,"A partially collected pair stays open.");
        Check(LandsOfLoreHelpProgress.WithPossession(11,LoreHelpProgress.ElixirCollected,[]).HasFlag(LoreHelpProgress.SwampWaterReady),
            "A later proven use keeps the ingredient complete.");
        Check(de.Count(h=>h.Completion!=0)==27 && de.Where(h=>h.Completion!=0).Select(h=>h.Completion).Distinct().Count()==27,
            "Coverage is documented by individual cards, no catch-all completion.");
        Console.WriteLine($"PASS {en.Count} bilingual hints in all 29 areas and 27 guarded hint conditions.");
    }
    private static void CheckBookDecoder()
    {
        Check(LandsOfLoreSave.DecodeSpellbook([0,5,1,255,255,255,255])?.SequenceEqual([0,5,1])==true,"Book slot order.");
        Check(LandsOfLoreSave.DecodeSpellbook([0,2,2,255,255,255,255])==null,"Duplicate spells are not a trusted book.");
        Check(LandsOfLoreSave.DecodeSpellbook([0,255,2,255,255,255,255])==null,"Non-contiguous spells are not a trusted book.");
        Check(LandsOfLoreSave.DecodeSpellbook([0,1,41,255,255,255,255])==null,"Unknown spells are not a trusted book.");
        Check(LandsOfLoreSave.DecodeSpellbook([255,255,255,255,255,255,255])==null,"Unavailable is not a blank book.");
    }

    private static void CheckWindow(MainWindow main,string output)
    {
        ((ComboBox)main.FindName("UiLanguagePicker")).SelectedIndex=0;
        var menu=(WrapPanel)main.FindName("LoreGameOptions");
        Check(menu.Visibility==Visibility.Collapsed,"No Lands of Lore options at launch.");
        LevelMap Map(int n,string de,string en)
        {
            var map=LandsOfLoreSave.CreateMap(n,(de,en));
            map.Tiles.Add(100);
            map.PreviewParty=n==7?100:-1;
            return map;
        }
        var level=Map(7,"Höhlen Level 2","Caves Level 2");
        var other=Map(16,"Anderes Gebiet","Another area");
        for(int y=0;y<8;y++) for(int x=0;x<8;x++)
            if((x,y)!=(1,3)) level.Tiles.Add(y*32+x);
        int discovered=level.Tiles.Count;
        main.ShowLandsOfLore(new(7,100,DungeonFacing.North,new(){{7,level},{16,other}},true){KnownSpells=[0,1,2]});
        Check(menu.Visibility==Visibility.Visible,"Game help is registered beside the item guide.");
        Click((Button)main.FindName("LoreGameHelpButton"));
        var help=main.OwnedWindows.OfType<LandsOfLoreHelpWindow>().Single();
        Check(HasText(help,"Höhlen Level 2"),"Context uses the active party area: "+string.Join(" | ",Tree(help).OfType<TextBlock>().Select(t=>t.Text)));
        Check(!HasText(help,LandsOfLoreHelpJourney.Hints(false).First(h=>h.Area==7).Nudge),"Hints start unspoiled.");
        var overview=(MapCanvas)main.FindName("Overview");
        Check(overview.LoreHintSelection==null,"Opening hints must not mark the map.");
        Click(Find(help,"Grob auf Karte zeigen"));
        var broad=overview.LoreHintSelection;
        Check(broad?.Stage==1 && broad.DiscoveredTiles(level.Tiles).Length==63,"The broad selection only covers explored tiles.");
        Check(!broad!.DiscoveredTiles(level.Tiles).Contains(97),"Unvisited tile remains hidden inside a broad selection.");
        Click(Find(help,"Kleinen Hinweis zeigen"));
        Check(HasText(help,LandsOfLoreHelpJourney.Hints(false).First(h=>h.Area==7).Nudge),"First click reveals only hint.");
        Check(!HasText(help,LandsOfLoreHelpJourney.Hints(false).First(h=>h.Area==7).Solution),"First click cannot reveal solution.");
        Click(Find(help,"Genaueren Tipp zeigen"));
        Click(Find(help,"Bereich eingrenzen"));
        var narrow=overview.LoreHintSelection;
        Check(narrow?.Stage==2 && narrow.DiscoveredTiles(level.Tiles).Length==15,"Second hint uses a smaller explored sector.");
        Click(Find(help,"Lösung zeigen"));
        Check(overview.LoreHintSelection?.Stage==2,"Revealing text must not mark the precise spot automatically.");
        Click(Find(help,"Genaue Stelle zeigen"));
        var precise=overview.LoreHintSelection;
        Check(precise?.Stage==3 && precise.DiscoveredTiles(level.Tiles).SequenceEqual([98]),"Exact selection only on explicit click.");
        Check(level.Tiles.Count==discovered && !level.Tiles.Contains(97),"Hint overlay must not affect discovery.");
        Click(Find(help,"Kartenmarkierung ausblenden"));
        Check(overview.LoreHintSelection==null,"Explicit close clears the overlay.");
        Click(Find(help,"Genaue Stelle zeigen"));
        Check(HasText(help,LandsOfLoreHelpJourney.Hints(false).First(h=>h.Area==7).Solution),"Final click reveals solution.");
        Capture(help,Path.Combine(output,"Spielhilfe-Hinweise.png"));

        Click(Find(help,"Fähigkeiten"));
        Check(overview.LoreHintSelection==null,"Leaving Hints clears the overlay.");
        Check(HasText(help,"Kämpfer"),"Bilingual skill content.");
        Click(Find(help,"Zauberbuch"));
        Check(HasText(help,LandsOfLoreHelpReference.Spells(false).First(s=>s.Id==1).Name),"Known spell is listed.");
        Check(!HasText(help,LandsOfLoreHelpReference.Spells(false).First(s=>s.Id==6).Name),"Unknown spell is excluded until requested.");
        Capture(help,Path.Combine(output,"Spielhilfe-Zauberbuch.png"));
        Click(Find(help,"Alle Zauber anzeigen"));
        Check(HasText(help,LandsOfLoreHelpReference.Spells(false).First(s=>s.Id==6).Name),"All spells is an explicit opt-in.");

        Click(Find(help,"Lösungsweg"));
        Check(!HasText(help,LandsOfLoreHelpJourney.Chapters(false)[0].Title),"Walkthrough starts unspoiled.");
        Click(Find(help,"Kapitel anzeigen (Spoiler)"));
        Check(HasText(help,LandsOfLoreHelpJourney.Chapters(false)[0].Title),"Chapter list after opt-in.");
        ((ComboBox)main.FindName("UiLanguagePicker")).SelectedIndex=1;
        Check(HasText(help,"Caves Level 2")&&Find(help,"Spellbook")!=null,"English navigation and localized lockstep area.");
        help.SetContext(true,16,"Another area");
        Check(!HasText(help,LandsOfLoreHelpJourney.Chapters(true)[0].Title),"Area change closes spoiler view.");
        Click(Find(help,"Hints"));
        Check(HasText(help,"Finding Paulson") && !HasText(help,"Pod room"),
            "The live area selects localized hints all the way through the campaign.");
        help.SetContext(true,-1,"");
        Check(HasText(help,"No area hints yet") && !HasText(help,"Finding Paulson"),
            "No active game does not reveal area cards.");
        Check(new LoreHintFocus(7,[98],3).DiscoveredTiles([97,99]).Length==0,"A fog dot never adds the exact spot to discovered tiles.");
        Check(new LoreHintFocus(7,[98],0).DiscoveredTiles(level.Tiles).Length==0,"Invalid stage does not display.");
        help.Close();

        var fallback=new LandsOfLoreHelpWindow(true,()=>null);
        try
        {
            Click(Find(fallback,"Spellbook"));
            Check(HasText(fallback,"not available")&&!HasText(fallback,"Lightning"),"Unknown book does not claim learned spells.");
            Click(Find(fallback,"Show all spells"));
            Check(HasText(fallback,"Lightning"),"Catalog works without decoding.");
        }
        finally { fallback.Close(); }
    }

    private static void CheckRouteWindow(MainWindow main,string output)
    {
        ((ComboBox)main.FindName("UiLanguagePicker")).SelectedIndex=0;
        var active=new Dictionary<int,LevelMap>();
        void Arrive(int area,int party,params int[] explored)
        {
            foreach(var m in active.Values) m.PreviewParty=-1;
            if(!active.TryGetValue(area,out var map))
                active[area]=map=LandsOfLoreSave.CreateMap(area,($"Höhlen Level {area-5}",$"Caves Level {area-5}"));
            map.PreviewParty=party;
            map.Tiles.Add(party);
            map.Tiles.UnionWith(explored);
            main.ShowLandsOfLore(new(area,party,DungeonFacing.North,active,true));
        }
        Arrive(7,432);
        var overview=(MapCanvas)main.FindName("Overview");
        Click((Button)main.FindName("LoreGameHelpButton"));
        var help=main.OwnedWindows.OfType<LandsOfLoreHelpWindow>().Single();
        Check(HasText(help,"Weg zum Drarakel")&&!HasText(help,"Gabe für das Drarakel"),"Route proposal starts spoiler-free.");
        Click(Find(help,"Weghinweis zeigen"));
        Click(Find(help,"Weg genauer erklären"));
        Click(Find(help,"Übergang auf Karte zeigen"));
        Check(overview.LoreHintSelection==null&&active.Count==1,"Unknown branch does not guess or load a future map.");
        active[7].Tiles.Add(495);
        Click(Find(help,"Übergang auf Karte zeigen"));
        Check(overview.LoreHintSelection is {Area:7,Stage:2} upper &&
            upper.Anchors.SequenceEqual([495]) && active.Count==1,"Only an explored branch stair is chosen.");
        Arrive(8,495);
        Check(HasText(help,"Nächster Abschnitt") && overview.LoreHintSelection==null && !active.ContainsKey(9),
            "Level crossing switches to the next hint, clears the older marker, and does not preload the destination.");
        Click(Find(help,"Weghinweis zeigen"));
        Click(Find(help,"Weg genauer erklären"));
        Click(Find(help,"Übergang auf Karte zeigen"));
        Check(overview.LoreHintSelection is {Area:8,Stage:2} descent &&
            descent.Anchors.SequenceEqual([509]) && descent.FogTiles(active[8].Tiles).Length==1 &&
            !descent.FogTiles(active[8].Tiles).Contains(509) && !active.ContainsKey(9),
            "Mid-stage dot points at the current sector without revealing exact depth or loading the next map.");
        Click(Find(help,"Letzten Weghinweis zeigen"));
        Click(Find(help,"Genauen Übergang zeigen"));
        Check(overview.LoreHintSelection?.FogTiles(active[8].Tiles).SequenceEqual([509])==true &&
            !active[8].Tiles.Contains(509),"The last explicit click marks a hidden transition without discovering it.");
        Arrive(9,477);
        Click(Find(help,"Weghinweis zeigen"));
        Click(Find(help,"Weg genauer erklären"));
        Click(Find(help,"Übergang auf Karte zeigen"));
        Check(overview.LoreHintSelection?.Anchors.SequenceEqual([218])==true,"Lower level sends the player to the northeast exit, not the entrance.");
        Arrive(8,541);
        Check(Find(help,"Weghinweis zeigen")!=null &&
            LandsOfLoreHelpRoutes.Resolve(8,541)==LandsOfLoreHelpRoutes.Leg.Descent,"Returning via the entrance is not mistaken for reaching the lair.");
        Arrive(9,217);
        Arrive(8,219);
        Check(HasText(help,"Nächster Abschnitt") && overview.LoreHintSelection==null &&
            !HasText(help,"Silberkelch"),"Returning through the lair entrance still does not spoil the solution.");
        Click(Find(help,"Weghinweis zeigen"));
        Click(Find(help,"Weg genauer erklären"));
        Click(Find(help,"Lösung zur Audienz zeigen"));
        Check(HasText(help,"Silberkelch"),"Audience solution remains an explicit action.");
        Click(Find(help,"Audienzstelle genau zeigen"));
        Check(overview.LoreHintSelection is {Area:8,Stage:3} audience && audience.Anchors.SequenceEqual([254]),
            "Exact audience spot is on the current map.");
        Capture(help,Path.Combine(output,"Spielhilfe-Drarakel.png"));
        help.Close();
        Check(overview.LoreHintSelection==null,"Closing route help clears the last marker.");
        Console.WriteLine("PASS Draracle route: 7/8/9/8; explicit map marks, same-area lair, no future maps loaded.");
    }

    private static void CheckCompletedHints(MainWindow main)
    {
        Check(LandsOfLoreHelpProgress.Decode([0,0,0,0,0,0,0,0x04])==LoreHelpProgress.None,
            "An unrelated flag cannot complete a puzzle.");
        Check(LandsOfLoreHelpProgress.Decode([0,0,0,0,0,0,0,0x11])==
            (LoreHelpProgress.LoraRescued|LoreHelpProgress.DraracleOfferingAccepted),
            "Only the original confirmed flags mark these tasks.");
        var map=LandsOfLoreSave.CreateMap(7,("Höhlen Level 2","Caves Level 2"));
        map.Tiles.Add(98);
        void Load(LoreHelpProgress solved)=>main.ShowLandsOfLore(new(7,98,DungeonFacing.North,
            new(){{7,map}},true){HelpProgress=solved});
        Load(LoreHelpProgress.LoraRescued);
        Click((Button)main.FindName("LoreGameHelpButton"));
        var help=main.OwnedWindows.OfType<LandsOfLoreHelpWindow>().Single();
        var group=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"✓ Erledigt (1)"));
        Check(!group.IsExpanded && HasText(group,"✓ Schotenraum"),"Only verified solved hints collapse under Completed.");
        var stillOpen=Tree(help).OfType<TextBlock>().Any(x=>x.Text=="Drachenreliefs");
        Check(stillOpen&&!HasText(group,"Drachenreliefs"),"Unverified puzzles stay in the main list.");
        Load(LoreHelpProgress.None);
        help.RefreshHelpData();
        Check(!Tree(help).OfType<Expander>().Any(e=>Equals(e.Header,"✓ Erledigt (1)")) &&
              Tree(help).OfType<TextBlock>().Any(t=>t.Text=="Schotenraum"),"Loading an older state restores the open card.");
        Load(LoreHelpProgress.DraracleOfferingAccepted);
        help.RefreshHelpData();
        group=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"✓ Erledigt (1)"));
        Check(!group.IsExpanded && HasText(group,"✓ Weg zum Drarakel")&&HasText(group,"Rätselformel noch fehlt"),
            "Gift acceptance ends the route, but does not claim that the scroll was collected.");
        Load(LoreHelpProgress.NichePassageOpened);
        help.RefreshHelpData();
        group=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"✓ Erledigt (1)"));
        Check(!group.IsExpanded && HasText(group,"✓ Nische und Wandknopf"),"The opened passage completes its own card.");
        Load(LoreHelpProgress.None);
        help.RefreshHelpData();
        Check(!Tree(help).OfType<Expander>().Any(e=>Equals(e.Header,"✓ Erledigt (1)")) &&
              HasText(help,"Nische und Wandknopf"),"An older snapshot reopens the niche hint.");
        var swamp=LandsOfLoreSave.CreateMap(11,("Sumpf","Swamp"));
        swamp.Tiles.Add(45);
        void LoadSwamp(int[] inventory,LoreHelpProgress solved=0)=>main.ShowLandsOfLore(new(11,45,DungeonFacing.North,
            new(){{11,swamp}},false){HelpProgress=solved,Inventory=inventory});
        LoadSwamp([220,212]);
        help.RefreshHelpData();
        group=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"✓ Erledigt (2)"));
        Check(HasText(group,"Der Rubin der Wahrheit") && HasText(group,"Sumpfwasser mitnehmen"),
            "The public help window uses matching item types from the current save.");
        LoadSwamp([],LoreHelpProgress.ElixirCollected);
        help.RefreshHelpData();
        group=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"✓ Erledigt (1)"));
        Check(HasText(group,"Sumpfwasser mitnehmen")&&!HasText(group,"Der Rubin der Wahrheit"),
            "Consumed water is confirmed by its follow-up; an unrelated item is not cached.");
        LoadSwamp([]);
        help.RefreshHelpData();
        Check(!Tree(help).OfType<Expander>().Any()&&HasText(help,"Sumpfwasser mitnehmen"),
            "Older saves cannot inherit another save's inventory or ingredient proof.");
        help.Close();
        Console.WriteLine("PASS completed Lore hints: correct flags, collapsed group and same-area rollback.");
    }

    private static void CheckMineStages(MainWindow main)
    {
        byte[] walls=new byte[4096], visits=new byte[1024], packed=new byte[LandsOfLoreHelpProgress.BytesNeeded];
        LoreHelpProgress Read(int area,int party=-1)=>LandsOfLoreHelpProgress.Decode(packed,
            LandsOfLoreHelpProgress.Geometry(area,walls,visits,party));
        walls[291*4]=walls[291*4+2]=8;
        var key=LandsOfLoreHelpProgress.WithPossession(14,Read(14),[177]);
        Check(key==LoreHelpProgress.MineKeyHeld,"Key alone confirms only the first gate stage.");
        walls[291*4]=walls[291*4+2]=11;
        Check(Read(14)==0,"Opening animation hasn't reached full open.");
        walls[291*4]=walls[291*4+2]=12;
        Check(Read(14)==LoreHelpProgress.MineGatePassable,"The exact gate is passable with the key no longer held.");
        walls[291*4]=walls[291*4+2]=8;
        Check(Read(14)==0,"Closing gate or loading the older state clears current passability.");
        var geom=walls.AsSpan(52*4,4);
        geom.Fill(38);
        Check(Read(13)==LoreHelpProgress.MinePitActive,"An active pit is not the portal.");
        walls[21*4+2]=31;walls[85*4]=32;
        Check(Read(13)==LoreHelpProgress.MinePitActive,"Lever states alone don't arm the portal.");
        walls.AsSpan(116*4,4).Fill(44);
        var portal=Read(13);
        Check(portal==(LoreHelpProgress.MinePitActive|LoreHelpProgress.MinePortalReady),"Correct conjunction arms the portal.");
        walls[85*4]=31;
        Check(Read(13)==LoreHelpProgress.MinePitActive,"Wrong branch isn't the destination.");
        Check(Read(14,180)==0 && Read(14,332)==LoreHelpProgress.MinePortalDestinationReached,"Pit landing is not the portal objective.");
        visits[332]=7;
        Check(Read(14,333)==LoreHelpProgress.MinePortalDestinationReached,"Native discovery confirms the actual destination.");
        visits[332]=0;
        Check(Read(14,333)==0,"An older save doesn't inherit the reached destination.");

        var map=LandsOfLoreSave.CreateMap(13,("Bergwerk Level 1","Mines Level 1"));
        map.Tiles.Add(84);map.PreviewParty=84;
        void Load(LoreHelpProgress solved)=>main.ShowLandsOfLore(new(13,84,DungeonFacing.West,
            new(){{13,map}},false){HelpProgress=solved});
        Load(0);
        Click((Button)main.FindName("LoreGameHelpButton"));
        var help=main.OwnedWindows.OfType<LandsOfLoreHelpWindow>().Single();
        var phases=Tree(help).OfType<Expander>().Single(e=>Equals(e.Header,"Etappen anzeigen"));
        Check(!phases.IsExpanded,"Stage details start hidden.");
        phases.IsExpanded=true;
        Load(portal);
        help.RefreshHelpData();
        Check(phases.IsExpanded&&HasText(phases,"Übergang zum Ziel aktiv · ✓ Bestätigt")&&
            HasText(phases,"Fallgrube aktiv · ✓ Bestätigt"),"Both reversible stages refresh without collapsing.");
        Load(0);
        help.RefreshHelpData();
        Check(phases.IsExpanded&&!HasText(phases,"✓ Bestätigt"),"Reload removes both reversible confirmations.");
        help.Close();
        Console.WriteLine("PASS mine puzzle stages: key, exact passable gate, combination, separate pit, destination and rollback.");
    }
    private static void Capture(Window window,string path)
    {
        window.ApplyTemplate();
        window.UpdateLayout();
        var body=(FrameworkElement)window.Content;
        int w=(int)body.ActualWidth,h=(int)body.ActualHeight;
        Check(w>0&&h>0,"Window layout must have a drawable area.");
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())
        {
            dc.DrawRectangle(window.Background,null,new Rect(0,0,w,h));
            dc.DrawRectangle(new VisualBrush(body),null,new Rect(0,0,w,h));
        }
        bitmap.Render(visual);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(path);png.Save(stream);
    }

    private static IEnumerable<DependencyObject> Tree(DependencyObject node)
    {
        yield return node;
        if(node is Window { Content: DependencyObject content })
        {
            foreach(var descendant in Tree(content)) yield return descendant;
            yield break;
        }
        foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach(var descendant in Tree(child)) yield return descendant;
    }
    private static bool HasText(DependencyObject node,string text)=>
        Tree(node).OfType<TextBlock>().Any(x=>x.Text.Contains(text,StringComparison.OrdinalIgnoreCase));
    private static Button Find(DependencyObject root,string title)=>
        Tree(root).OfType<Button>().First(b=>Equals(b.Content,title));
    private static void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Check(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
}
