#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class MmTownChecks
{
    internal static void Run(string? output)
    {
        Exception? error=null;
        var ui=new Thread(() => {
            try { Check(output); }
            catch(Exception ex){error=ex;}
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start(); ui.Join();
        if(error!=null) throw new InvalidOperationException("MM town plan check failed.",error);
        Console.WriteLine("PASS 16 MM town references, three Xeen editions, live fog and classic/town/dungeon transitions, Example Map button DE/EN.");
    }

    private static void Check(string? output)
    {
        var terra=MapBookImport.LoadMm3Maps();
        var xeen=MapBookImport.LoadXeenMaps();
        Need(terra.Values.Count(m=>m.MmTownBook)==5 && xeen.Values.Count(m=>m.MmTownBook)==11,
            "The original book's 5 Terra and 11 Xeen towns must be selected without their underground maps.");
        Need(!terra[6].MmTownBook && !xeen[286].MmTownBook && !xeen[33].MmTownBook &&
            !terra[Mm3DosMap.Overworld].MmTownBook && !xeen[XeenSession.DarksideSurface].MmTownBook,
            "The town style must not apply to a cavern, sewer, mine, or outdoors.");
        foreach (var edition in Enum.GetValues<XeenSession.Edition>())
        {
            int expected = edition==XeenSession.Edition.Clouds ? 6 : edition==XeenSession.Edition.Darkside ? 5 : 11;
            Need(xeen.Values.Count(m=>m.MmTownBook && XeenSession.IncludesLevel(edition,m.Level))==expected,
                $"Edition {edition} must only see towns belonging to its map catalog.");
        }
        foreach(var map in terra.Values.Concat(xeen.Values).Where(m=>m.MmTownBook))
        {
            Need(map.MmTownPlaces.Count>0 && map.MmTownPlaces.Keys.All(map.Tiles.Contains), $"Town {map.Title} needs confirmed places.");
            Need(map.Tiles.Select(tile=>MmTownPlan.Ground(map,tile)).Distinct().Count()>=2, "Town footprints need differentiated surfaces.");
        }

        if(output!=null) Directory.CreateDirectory(output);
        foreach(var (book,town,dungeon) in new[]{(terra,1,6),(xeen,28,33),(xeen,285,286)})
        {
            var art=book[town];
            var preview=art.WithPersonalNotes();
            var canvas=new MapCanvas { Map=preview, Theme=6 };
            canvas.SetWallPattern(WallPattern.SandstoneRelief,useOverride:true);
            canvas.SetFloorPattern(FloorPattern.SandstoneSlabs);
            canvas.SetDungeonSpriteStyle(6);
            Need(canvas.TownReferenceFor(preview)==preview && canvas.TownArt(preview)==null,
                "The old presentation must remain the default.");
            string? Sample(string filename)=>output==null?null:Path.Combine(output,town+"-"+filename+".png");
            var classic=Paint(canvas,Sample("Klassisch"));
            canvas.MmTownPlanEnabled=true;
            var plan=Paint(canvas,Sample("Stadtplan"));
            Need(!classic.SequenceEqual(plan), "Town view must visibly differ from classic, not just change the label.");
            canvas.MmTownPlanEnabled=false;
            Need(classic.SequenceEqual(Paint(canvas,null)), "Switching back must restore exactly the existing presentation.");
            canvas.MmTownPlanEnabled=true;
            var live=new LevelMap { Level=town };
            var tiles=art.MmTownPlaces.Keys.Take(2).ToArray();
            live.Tiles.Add(tiles[0]);
            canvas.Map=live;
            canvas.MmTownReference=art;
            Need(canvas.TownArt(live)==art && MapCanvas.VisibleTownPlace(live,art,tiles[0])!=null &&
                MapCanvas.VisibleTownPlace(live,art,art.MmTownPlaces.Keys.First(tile=>tile!=tiles[0]))==null &&
                live.Tiles.Count==1 && live.Reference==null,
                "Live rendering must not import undiscovered geography, landmarks, or notes.");
            canvas.Map=book[dungeon];
            var withTown=Paint(canvas,null);
            canvas.MmTownPlanEnabled=false;
            Need(canvas.TownReferenceFor(canvas.Map)==null && withTown.SequenceEqual(Paint(canvas,null)),
                "Dungeon rendering must be identical whether city plans are enabled or not.");
        }
        VerifyMainWindow(terra);
    }

    private static void VerifyMainWindow(Dictionary<int,LevelMap> terra)
    {
        var path=Path.Combine(Path.GetTempPath(),"MapperTownChecks-"+Guid.NewGuid(),"settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{"EnglishUi":false,"OtherGames":{"Mm3":{}}}""");
        var window=new MainWindow(path,isolatedProfile:true);
        try
        {
            const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var type=typeof(MainWindow);
            void Set(string name,object? value)=>type.GetField(name,Flags)!.SetValue(window,value);
            void Refresh()=>type.GetMethod("Refresh",Flags)!.Invoke(window,null);
            var button=(Button)window.FindName("DemoButton");
            var toggle=(Button)window.FindName("ThorwalPlanButton");
            var canvas=(MapCanvas)window.FindName("Overview");
            var preview=terra[1].WithPersonalNotes();
            Set("game",Enum.Parse(type.GetNestedType("Game",BindingFlags.NonPublic)!,"Mm3"));
            Refresh();
            Need(button.Visibility==Visibility.Visible, "The example button must be visible initially.");
            var levelMap=new LevelMap { Level=1 };
            levelMap.Tiles.Add(68);
            var maps=(Dictionary<int,LevelMap>)type.GetField("maps",Flags)!.GetValue(window)!;
            maps[1]=levelMap;
            Need(DungeonPosition.TryDecode(1,68,0,out var livePosition,Mm3DosMap.MapLimit),"Live test pose fixture unavailable.");
            Set("position",livePosition);
            Set("live",true);
            Refresh();
            Need(button.Visibility==Visibility.Collapsed && toggle.Visibility==Visibility.Visible &&
                canvas.TownReferenceFor(canvas.Map)==terra[1],"Live city must hide the example button and show the town toggle.");
            type.GetMethod("ShowLibraryPreview",Flags)!.Invoke(window,[preview]);
            Need(button.Visibility==Visibility.Collapsed && Equals(toggle.Content,"Stadtplan"),"Library preview must keep the town toggle and hide Example.");
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Need(canvas.TownArt(canvas.Map)!=null && Equals(toggle.Content,"Klassische Karte"),"City plan toggle must apply and relabel.");
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Need(canvas.TownArt(canvas.Map)==null,"Second click must restore classic.");
            type.GetMethod("ReturnToCurrentMap",Flags)!.Invoke(window,[button,new RoutedEventArgs()]);
            Set("live",false);
            Refresh();
            Need(button.Visibility==Visibility.Visible,"The example button must return after the live map is gone.");
            ((ComboBox)window.FindName("UiLanguagePicker")).SelectedIndex=1;
            Refresh();
            Need(Equals(button.Content,"Example map"),"Example must be named correctly in English.");
        }
        finally {window.Close();}
    }

    private static byte[] Paint(MapCanvas canvas,string? file)
    {
        const int width=880,height=600;
        canvas.Measure(new Size(width,height));
        canvas.Arrange(new Rect(0,0,width,height));
        canvas.Fit();
        canvas.InvalidateVisual();
        canvas.UpdateLayout();
        var target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        target.Render(canvas);
        if(file!=null) {
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(target));
            using var stream=File.Create(file);
            png.Save(stream);
        }
        var pixels=new byte[width*height*4];
        target.CopyPixels(pixels,width*4,0);
        return pixels;
    }

    private static void Need(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }
}
