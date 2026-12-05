#nullable enable
using System.Buffers.Binary;
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class LandsOfLoreSymbolChecks
{
    internal static void Synthetic()
    {
        byte[] wll=new byte[2+11*12];
        void Wall(int id,int spec,int flags,int map)
        {
            int p=2+id*12;
            wll[p]=(byte)id; wll[p+4]=1; wll[p+6]=(byte)spec;
            wll[p+8]=(byte)flags; wll[p+10]=(byte)map;
        }
        Wall(0,0,0,63); Wall(1,5,0xaf,13); Wall(2,0,0x98,13);
        Wall(3,1,7,15); Wall(4,2,7,15); Wall(5,3,7,15);
        Wall(6,0,0,11); Wall(7,0,0,10); Wall(8,0,0,25); Wall(9,1,7,31); Wall(10,1,7,18);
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
        var closed=rules.Decode(walls,seen);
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
            (3,DungeonWallFeature.DoorButton),(4,DungeonWallFeature.LeverOff),(5,DungeonWallFeature.LeverOn),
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
        var titles = LandsOfLoreSave.ReadMapTitles(root);
        if (titles.Count != 29 || titles.Values.Any(t => string.IsNullOrWhiteSpace(t.German) || string.IsNullOrWhiteSpace(t.English)))
            throw new InvalidOperationException("The DOS CD automap titles were not loaded in both languages for all 29 areas.");
        Console.WriteLine($"CD automap area 16: {titles[16].German} / {titles[16].English}");
        if (titles[16].German != "Bergwerk Level 4" ||
            titles[16].English?.Contains("Mine", StringComparison.OrdinalIgnoreCase) != true ||
            !titles[16].English!.EndsWith("4", StringComparison.Ordinal))
            throw new InvalidOperationException("Area 16 must match the in-game mine title.");
        CheckTitleInWindow(titles[16]);
        var cells=Enumerable.Range(0,1024).ToHashSet();
        var noChanges=new byte[4096];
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
            if(edges==0)throw new InvalidOperationException($"CD area {area} produced no wall data.");
            Console.WriteLine($"PASS CD area {area:00}: DE + EN resources, {edges} non-open edges");
        }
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
