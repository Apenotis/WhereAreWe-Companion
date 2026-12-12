#nullable enable
using System.Buffers.Binary;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class LandsOfLoreSymbolChecks
{
    internal static void Synthetic()
    {
        byte[] wll=new byte[2+13*12];
        void Wall(int id,int spec,int flags,int map)
        {
            int p=2+id*12;
            wll[p]=(byte)id; wll[p+4]=1; wll[p+6]=(byte)spec;
            wll[p+8]=(byte)flags; wll[p+10]=(byte)map;
        }
        Wall(0,0,0,63); Wall(1,5,0xaf,13); Wall(2,0,0x98,13);
        Wall(3,1,7,15); Wall(4,2,7,15); Wall(5,3,7,15);
        Wall(6,0,0,11); Wall(7,0,0,10); Wall(8,0,0,25); Wall(9,1,7,31); Wall(10,1,7,18);
        Wall(11,0,0,23); Wall(12,0,0,214);
        byte[] clue=new byte[12];
        clue[0]=clue[2]=6; clue[6]=clue[8]=5;
        BinaryPrimitives.WriteUInt16LittleEndian(clue.AsSpan(10),0x41ec);
        var rules=new LandsOfLoreFeatures(14,wll,clue);
        var walls=new byte[LandsOfLoreFeatures.WallBytes];
        // Feature lives on facing side of destination tile (the same as movement).
        var party=new Point(10,10);
        int face=(10*32+11)*4+3;
        walls[face]=1;
        walls[400*4]=6; walls[401*4]=7; walls[402*4]=8;
        var seen=new HashSet<int> { 330,400,401,402,198 };
        walls[403*4]=11;
        walls[404*4]=12;
        var closed=rules.Decode(walls,seen);
        var spin=closed.LorePlaces.Single(p=>p.Kind==LandsOfLorePlaceKind.SpinSquare);
        if(spin.Kind!=LandsOfLorePlaceKind.SpinSquare || spin.DiscoveryTile!=403 ||
           spin.VisibleTile(seen)!=null || spin.VisibleTile(new HashSet<int>{403})!=403 ||
           closed.FeatureAt(new Point(20,12),DungeonFacing.North)!=DungeonWallFeature.None)
            throw new InvalidOperationException("Spin square must be discovery-gated without treating a secret as a generic wall object.");

        var secret=closed.LorePlaces.Single(p=>p.Kind==LandsOfLorePlaceKind.SecretPassage);
        if(secret.DiscoveryTile!=372 || secret.ApproachFace!=2 ||
           secret.VisibleTile(seen)!=null || secret.VisibleTile(new HashSet<int>{404})!=null ||
           secret.VisibleTile(new HashSet<int>{372})!=372)
            throw new InvalidOperationException("A secret must show precisely on the explored approach edge, not its far side.");
        var hiddenSide=new LevelMap { Geometry=closed,CustomWidth=32,CustomHeight=32 };
        hiddenSide.Tiles.Add(404);
        ulong hiddenLegend=MapCanvas.ObservedSymbols(hiddenSide);
        hiddenSide.Tiles.Add(372);
        if(MapCanvas.ObservedSymbols(hiddenSide)==hiddenLegend)
            throw new InvalidOperationException("The secret legend must be gated by the approach tile too.");
        walls[404*4]=0;
        if(rules.Decode(walls,seen).LorePlaces.Any(p=>p.Kind==LandsOfLorePlaceKind.SecretPassage))
            throw new InvalidOperationException("A wall with no remaining native secret symbol left a stale marker.");
        if(closed.EdgeAt(party,DungeonFacing.East)!=DungeonEdge.Door ||
            closed.FeatureAt(party,DungeonFacing.East)!=DungeonWallFeature.DoorButton ||
            closed.TileFeatureAt(new Point(16,12))!=DungeonTileFeature.Pit ||
            closed.TileFeatureAt(new Point(17,12))!=DungeonTileFeature.PressurePlate ||
            closed.TileFeatureAt(new Point(18,12))!=DungeonTileFeature.StairsUp ||
            closed.TileFeatureAt(new Point(6,6))!=DungeonTileFeature.None)
            throw new InvalidOperationException("Bad Lands of Lore closed door, floor or clue visibility.");
        walls[face]=2;
        seen.Add(165);
        var open=rules.Decode(walls,seen);
        if(open.EdgeAt(party,DungeonFacing.East)!=DungeonEdge.DoorOpen ||
            open.FeatureAt(party,DungeonFacing.East)!=DungeonWallFeature.None ||
            open.TileFeatureAt(new Point(6,6))!=DungeonTileFeature.Hint)
            throw new InvalidOperationException("Bad Lands of Lore open door/live clue update.");
        foreach(var (id,kind) in new (int,DungeonWallFeature)[] {
            (3,DungeonWallFeature.WallButton),(4,DungeonWallFeature.LeverOff),(5,DungeonWallFeature.LeverOn),
            (9,DungeonWallFeature.None),(10,DungeonWallFeature.Chest)})
        {
            walls[face]=(byte)id;
            var current=rules.Decode(walls,seen);
            if(current.FeatureAt(party,DungeonFacing.East)!=kind) throw new InvalidOperationException("Wrong Lands of Lore wall icon.");
            var map=new LevelMap { Geometry=current,CustomWidth=32,CustomHeight=32 };
            if(MapCanvas.ObservedSymbols(map)!=0) throw new InvalidOperationException("Unexplored map exposed symbols.");
        }
        Console.WriteLine("PASS Lands of Lore native symbols, closed/open door, both lever states, unrecognized script suppression, visibility and clue gating.");
    }

    internal static void AllCdAreas(string root)
    {
        string data=System.IO.File.Exists(System.IO.Path.Combine(root,"L01.PAK")) ? root : System.IO.Path.Combine(root,"DATA");
        string fixture=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"wa-lol-profiles-"+Guid.NewGuid());
        string de=System.IO.Path.Combine(fixture,"Deutsch");
        string en=System.IO.Path.Combine(fixture,"English");
        try
        {
            System.IO.Directory.CreateDirectory(de);
            System.IO.Directory.CreateDirectory(en);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(de,"L01.PAK"),[]);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(en,"L01.PAK"),[]);
            string[] profiles=["[lol-de]","gameid=lol","language=de", "path = "+de,
                "[lol-en]","gameid=lol","language=en_US","path="+en,
                "[lol-en-alt]","gameid=lol","language=en","path="+en+System.IO.Path.DirectorySeparatorChar];
            if(MainWindow.ResolveLoreScummProfile(profiles,null,"de")!=de ||
                MainWindow.ResolveLoreScummProfile(profiles,null,"en")!=en ||
                MainWindow.ResolveLoreScummProfile(profiles,null,null)!=null ||
                MainWindow.ResolveLoreScummProfile(profiles,"lol-de","en")!=de)
                throw new InvalidOperationException("Language-specific ScummVM profile resolution failed.");
            Console.WriteLine("PASS ScummVM separate DE/EN game folders and equivalent trailing-slash paths.");
        }
        finally { if(System.IO.Directory.Exists(fixture))System.IO.Directory.Delete(fixture,true); }
        var gladstone=RoutedPlaces(root,1);
        var geron=gladstone.Single(p=>p.Name(false)?.Contains("Amtsstube",StringComparison.OrdinalIgnoreCase)==true);
        if(geron.Name(true)?.Contains("Geron",StringComparison.OrdinalIgnoreCase)!=true ||
            geron.LabelTile!=13*32+9 || geron.DiscoveryTile!=13*32+10 ||
            geron.VisibleTile(new HashSet<int>())!=null ||
            geron.VisibleTile(new HashSet<int>{geron.LabelTile})!=null ||
            geron.VisibleTile(new HashSet<int>{geron.DiscoveryTile})!=geron.DiscoveryTile ||
            geron.VisibleTile(new HashSet<int>{geron.DiscoveryTile,geron.LabelTile})!=geron.LabelTile)
            throw new InvalidOperationException("Geron's office must follow the German and English CD discovery trigger.");
        if(!gladstone.Any(p=>p.Name(false)?.Contains("Victor",StringComparison.OrdinalIgnoreCase)==true) ||
           !gladstone.Any(p=>p.Name(false)?.Contains("Nathaniel",StringComparison.OrdinalIgnoreCase)==true) ||
           !gladstone.Any(p=>p.Kind==LandsOfLorePlaceKind.Fountain) || !RoutedPlaces(root,22).Any(p=>p.Name(true)?.Contains("Sadie",StringComparison.OrdinalIgnoreCase)==true))
            throw new InvalidOperationException("Expected NPC rooms, shop and fountain missing from GOG CD data.");
        var merchants=Enumerable.Range(1,29).SelectMany(area=>RoutedPlaces(root,area))
            .Where(p=>p.Kind==LandsOfLorePlaceKind.Merchant).ToArray();
        if(merchants.Length!=8 || merchants.Any(p=>p.German==null || p.English==null ||
            p.VisibleTile(new HashSet<int>())!=null ||
            p.VisibleTile(new HashSet<int>{p.DiscoveryTile})==null) ||
            geron.Kind!=LandsOfLorePlaceKind.Person)
            throw new InvalidOperationException("Merchants must be distinct, localized, and discovery-gated.");
        foreach(int preset in DungeonSprites.Presets)
            if(ReferenceEquals(DungeonSprites.Object("lore-merchant",preset),DungeonSprites.Object("lore-person",preset)))
                throw new InvalidOperationException("Merchant icon must be distinct from an NPC icon.");
        var northland=RoutedPlaces(root,2).Where(p=>p.Kind==LandsOfLorePlaceKind.RegionExit).ToArray();
        (int X,int Y,int RevealX,int RevealY,int Icon,string Label)[] exact=
        [
            (10,2,10,3,4,"Gladstone Keep"),
            (0,3,1,3,8,"Thug's Cave"),
            (8,11,8,10,1,"Marina"),
            (13,0,13,0,3,"Draracle's Cave"),
            (13,9,12,9,5,"Lake Dread")
        ];
        if(northland.Length!=exact.Length) throw new InvalidOperationException("The Northland Forest must show its five native exits.");
        foreach(var (x,y,gx,gy,icon,label) in exact)
        {
            int tile=y*32+x,reveal=gy*32+gx;
            var route=northland.Single(p=>p.LabelTile==tile);
            if(route.DiscoveryTile!=reveal || route.NativeIcon!=icon || route.English!=label ||
               string.IsNullOrWhiteSpace(route.German) || route.VisibleTile(new HashSet<int>())!=null ||
               route.VisibleTile(new HashSet<int>{reveal})!=reveal ||
               route.VisibleTile(new HashSet<int>{reveal,tile})!=tile)
                throw new InvalidOperationException($"Northland Forest native route mismatch: {label}.");
        }
        var exits=Enumerable.Range(1,29).SelectMany(area=>RoutedPlaces(root,area))
            .Where(p=>p.Kind==LandsOfLorePlaceKind.RegionExit).ToArray();
        if(exits.Length!=27 || exits.Any(p=>p.German==null || p.English==null))
            throw new InvalidOperationException($"CD native region exit count: {exits.Length}; all routes must be localized.");
        var landmarks=Enumerable.Range(1,29).SelectMany(area=>RoutedPlaces(root,area))
            .Where(p=>p.Kind==LandsOfLorePlaceKind.Landmark).ToArray();
        if(landmarks.Length!=8 || landmarks.Any(p=>p.German==null || p.English==null ||
            p.VisibleTile(new HashSet<int>())!=null) ||
           !landmarks.Any(p=>p.English=="Mine Car") || !landmarks.Any(p=>p.English=="Crystal Ball"))
            throw new InvalidOperationException("Eight additional native landmarks must be localized and discovery-gated.");
        CheckRouteLegend(root,northland);
        Console.WriteLine("PASS 8 native special landmarks, independent of NPC or exit symbols.");
        Console.WriteLine($"PASS {exits.Length} localized native region exits in CD maps, with exact native Northland Forest locations and discovery.");
        var namedPlaces=Enumerable.Range(1,29).Sum(area=>RoutedPlaces(root,area).Length);
        Console.WriteLine($"PASS {namedPlaces} Lands of Lore CD places from native legend; discovery and both languages checked.");
        static LandsOfLorePlace[] RoutedPlaces(string path,int area) => LandsOfLoreSave.LoadFeatures(path,area)
            .Decode(new byte[LandsOfLoreFeatures.WallBytes],new HashSet<int>()).LorePlaces;

        var titles = LandsOfLoreSave.ReadMapTitles(root);
        if (titles.Count != 29 || titles.Values.Any(t => string.IsNullOrWhiteSpace(t.German) || string.IsNullOrWhiteSpace(t.English)))
            throw new InvalidOperationException("The DOS CD automap titles were not loaded in both languages for all 29 areas.");
        Console.WriteLine($"CD automap area 16: {titles[16].German} / {titles[16].English}");
        if (titles[16].German != "Bergwerk Level 4" ||
            titles[16].English?.Contains("Mine", StringComparison.OrdinalIgnoreCase) != true ||
            !titles[16].English!.EndsWith("4", StringComparison.Ordinal))
            throw new InvalidOperationException("Area 16 must match the in-game mine title.");
        CheckTitleInWindow(titles[16]);
        CheckSecretPassages(root);
        var cells=Enumerable.Range(0,1024).ToHashSet();
        var noChanges=new byte[4096];
        int ordinaryButtons=0;
        for(int area=1;area<=29;area++)
        {
            byte[] pak=System.IO.File.ReadAllBytes(System.IO.Path.Combine(data,$"L{area:00}.PAK"));
            int? slots=null;
            foreach(string language in new[]{"GER","ENG"})
            {
                var strings=LandsOfLoreSave.PakEntry(pak,$"LEVEL{area:00}.{language}");
                if(strings.Length<4)throw new InvalidOperationException($"Missing {language} area strings: {area}");
                int table=System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(strings);
                if(table<2 || table>=strings.Length || table%2!=0 || (slots.HasValue && slots!=table))
                    throw new InvalidOperationException($"Unmatched localized string table: {area} {language}");
                slots=table;
            }
            var geometry=LandsOfLoreSave.DecodeGeometry(root,area,noChanges,cells);
            var map=new LevelMap { Level=area,Geometry=geometry,CustomWidth=32,CustomHeight=32 };
            map.Tiles.UnionWith(cells);
            int edges=cells.Sum(tile=>Enumerable.Range(0,4).Count(face=>map.Edge(tile,face)!=DungeonEdge.Open));
            ordinaryButtons+=cells.Sum(tile=>Enumerable.Range(0,4).Count(face=>map.Wall(tile,face)==DungeonWallFeature.WallButton));
            if(edges==0)throw new InvalidOperationException($"CD area {area} produced no wall data.");
            Console.WriteLine($"PASS CD area {area:00}: DE + EN resources, {edges} non-open edges");
        }
        if(ordinaryButtons==0) throw new InvalidOperationException("No standalone wall buttons were decoded from the original CD maps.");
        Console.WriteLine($"PASS {ordinaryButtons} separate wall buttons across the original CD maps.");
    }

    private static void CheckSecretPassages(string root)
    {
        // Original CD cave and dungeon cases have raw WLL symbols 214 and 22.
        var cases=new[] { (Area:7,Approach:107,Face:1,Far:108), (Area:26,Approach:82,Face:1,Far:83) };
        var worlds=Enumerable.Range(1,29).ToDictionary(a=>a,a=>
            LandsOfLoreSave.DecodeGeometry(root,a,new byte[LandsOfLoreFeatures.WallBytes],new HashSet<int>())
                .LorePlaces.Where(p=>p.Kind==LandsOfLorePlaceKind.SecretPassage).ToArray());
        if(worlds.Values.Sum(x=>x.Length)!=74 || worlds.Count(x=>x.Value.Length!=0)!=12)
            throw new InvalidOperationException("Native CD secret passage classification changed.");
        foreach(var (area,approach,face,far) in cases)
        {
            var marker=worlds[area].Single(p=>p.DiscoveryTile==approach&&p.ApproachFace==face);
            if(marker.NativeIcon!=22 || marker.VisibleTile(new HashSet<int>())!=null ||
               marker.VisibleTile(new HashSet<int>{far})!=null ||
               marker.VisibleTile(new HashSet<int>{approach})!=approach)
                throw new InvalidOperationException("Original CD secret passage doesn't have its native discovery and orientation.");
        }
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                var map=LandsOfLoreSave.CreateMap(7,(null,null));
                map.Tiles.UnionWith([107,109]);
                map.Geometry=LandsOfLoreSave.DecodeGeometry(root,7,new byte[LandsOfLoreFeatures.WallBytes],map.Tiles);
                var canvas=new MapCanvas { Map=map };
                var legend=new System.Windows.Controls.WrapPanel();
                foreach(bool en in new[]{true,false})
                {
                    canvas.EnglishUi=en;
                    legend.Children.Clear();
                    canvas.PopulateLegend(legend,MapCanvas.ObservedSymbols(map));
                    var labels=legend.Children.OfType<System.Windows.Controls.StackPanel>()
                        .Select(p=>((System.Windows.Controls.TextBlock)p.Children[1]).Text);
                    if(labels.Count(s=>s==(en?"Secret passage":"Geheimgang"))!=1 ||
                       canvas.VisibleLorePlaces().Count(p=>p.Kind==LandsOfLorePlaceKind.SecretPassage)!=2 ||
                       map.Tiles.Contains(108))
                        throw new InvalidOperationException("The localized secret legend is not unique, or the marker exposed the far tile.");
                }
            }
            catch(Exception e) { error=e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null) throw new InvalidOperationException("Lands of Lore secret passage legend",error);
        Console.WriteLine("PASS 74 secret-passage approach sides in 12 CD areas, two exact native cases and one bilingual legend entry.");
    }

    private static void CheckRouteLegend(string root,LandsOfLorePlace[] routes)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                var map=LandsOfLoreSave.CreateMap(2,LandsOfLoreSave.ReadMapTitles(root)[2]);
                map.Tiles.UnionWith(routes.SelectMany(p=>new[]{p.DiscoveryTile,p.LabelTile}));
                map.Geometry=LandsOfLoreSave.DecodeGeometry(root,2,new byte[LandsOfLoreFeatures.WallBytes],map.Tiles);
                var canvas=new MapCanvas { Map=map };
                var legend=new System.Windows.Controls.WrapPanel();
                foreach(bool en in new[]{true,false})
                {
                    canvas.EnglishUi=en;
                    legend.Children.Clear();
                    canvas.PopulateLegend(legend,MapCanvas.ObservedSymbols(map));
                    var labels=legend.Children.OfType<System.Windows.Controls.StackPanel>()
                        .Select(p=>((System.Windows.Controls.TextBlock)p.Children[1]).Text).ToHashSet();
                    if(routes.Any(route=>!labels.Contains(route.Name(en)!)))
                        throw new InvalidOperationException("Missing native region exit in the rendered localized legend.");
                }
            }
            catch(Exception e) { error=e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null) throw new InvalidOperationException("Lands of Lore route legend",error);
    }

    private static void CheckTitleInWindow((string? German, string? English) title)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? window = null;
            try
            {
                var prefs = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wa-lol-title-" + Guid.NewGuid(), "preferences.json");
                window = new MainWindow(prefs);
                const System.Reflection.BindingFlags find = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var map = LandsOfLoreSave.CreateMap(16, title);
                map.Tiles.Add(100);
                typeof(MainWindow).GetField("imported", find)!.SetValue(window, new Dictionary<int, LevelMap> { [16] = map });
                var language = (System.Windows.Controls.ComboBox)window.FindName("UiLanguagePicker");
                var levels = (System.Windows.Controls.ComboBox)window.FindName("Levels");
                var heading = (System.Windows.Controls.TextBlock)window.FindName("MapHeading");
                foreach (var (index, expected) in new[] { (0, title.German), (1, title.English) })
                {
                    language.SelectedIndex = index;
                    typeof(MainWindow).GetMethod("UpdateLevels", find)!.Invoke(window, [16]);
                    typeof(MainWindow).GetMethod("Refresh", find)!.Invoke(window, null);
                    if (heading.Text != expected || !Equals(levels.Items[1], expected))
                        throw new InvalidOperationException($"Mapper area 16 title/dropdown disagrees with game data, language {index}.");
                }
            }
            catch (Exception ex) { error = ex; }
            finally { window?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Lands of Lore map title UI check failed.", error);
        Console.WriteLine("PASS WPF: original DE and EN title on the scroll and in the area selector.");
    }

    internal static void Real(string root,params string[] paths)
    {
        var found=new Dictionary<string,int>();
        void Count(string s)=>found[s]=found.GetValueOrDefault(s)+1;
        foreach(string path in paths)
        {
            var snapshot=LandsOfLoreSave.Load(path,root);
            foreach(var map in snapshot.Maps.Values)
            foreach(int tile in map.Tiles)
            {
                if(map.Floor(tile)!=DungeonTileFeature.None) Count("Floor "+map.Floor(tile));
                for(int face=0;face<4;face++)
                {
                    if(map.Wall(tile,face)!=DungeonWallFeature.None) Count("Wall "+map.Wall(tile,face));
                    if(map.Edge(tile,face) is DungeonEdge.Door or DungeonEdge.DoorOpen) Count("Edge "+map.Edge(tile,face));
                }
            }
        }
        foreach(var pair in found.OrderBy(p=>p.Key)) Console.WriteLine($"{pair.Key}: {pair.Value}");
        foreach(string need in new []{"Edge Door","Edge DoorOpen","Wall DoorButton","Wall Keyhole","Floor Pit","Wall Inscription"})
            if(!found.ContainsKey(need)) throw new InvalidOperationException("No real saved case for "+need);
        Console.WriteLine("PASS Lands of Lore real CD fixtures expose native map symbols without requiring external hints.");
    }
}
