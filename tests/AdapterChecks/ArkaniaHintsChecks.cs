#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class ArkaniaHintsChecks
{
    private sealed class HintTestScope(ArkaniaHintsWindow window) : IDisposable
    {
        internal ArkaniaHintsWindow Window { get; } = window;
        public void Dispose()=>Window.Close();
    }

    internal static void Run()
    {
        static void Check(bool value,string label)
        {
            if(!value)throw new InvalidOperationException(label);
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                foreach(var (profile,topics) in ArkaniaHintsWindow.Catalog)
                {
                    foreach(var topic in topics)
                        Check(topic.Areas.Length>0 && topic.German.Length==3 && topic.English.Length==3 &&
                            topic.German.Distinct().Count()==3 && topic.English.Distinct().Count()==3 &&
                            !topic.German.SequenceEqual(topic.English),"Missing progressive bilingual content");
                    int clears=0;
                    var first=topics[0];
                    var guide=new ArkaniaHintsWindow(profile,false,first.Areas[0],_=>false,()=>clears++);
                    Check(guide.Stage==0 && !first.German.Contains(guide.RevealedText),"Spoiler exposed on open");
                    for(int i=1;i<=3;i++)
                    {
                        guide.Advance();
                        Check(guide.Stage==i && guide.RevealedText==first.German[i-1],"German stage mismatch");
                    }
                    int prior=clears;
                    guide.UpdateContext(true,first.Areas[0]);
                    Check(guide.Stage==0 && clears>prior,"Language switch kept previous spoiler or marker");
                    guide.Advance();
                    Check(guide.RevealedText==first.English[0],"English stage mismatch");
                    guide.UpdateContext(true,987654);
                    guide.Advance();
                    Check(guide.Stage==0 && !first.English.Contains(guide.RevealedText),"Old area spoiler was retained");
                    guide.Close();
                    foreach(var topic in topics.Where(t=>t.Landmark!=null))
                    {
                        int area=topic.LandmarkArea??topic.Areas[0];
                        using var scope = new HintTestScope(new ArkaniaHintsWindow(profile,false,area,_=>false,()=>{}));
                        // Some areas have multiple topics; select the actual entry, as a player would.
                        var selector=((StackPanel)((ScrollViewer)scope.Window.Content).Content).Children.OfType<ComboBox>().Single();
                        selector.SelectedItem=topic.De;
                        Check(scope.Window.Stage==0,"Landmark hint was revealed initially");
                        for(int i=0;i<3;i++)scope.Window.Advance();
                        Check(scope.Window.RevealedText==topic.German[2],"Wrong German landmark solution");
                        scope.Window.UpdateContext(true,area);
                        selector.SelectedItem=topic.En;
                        Check(scope.Window.Stage==0,"Language switch kept landmark solution");
                        for(int i=0;i<3;i++)scope.Window.Advance();
                        Check(scope.Window.RevealedText==topic.English[2],"Wrong English landmark solution");
                    }
                }
                foreach(bool uiEnglish in new[]{false,true})
                {
                    const int x=3,y=2,width=16,tile=y*width+x;
                    byte[] visited=new byte[64], tiles=new byte[width*16];
                    tiles[tile]=98; // Solid house, not an ordinary traversable map tile.
                    var frame=new SchicksalsklingeDosLive.Snapshot(43,width,2,2,0,false,
                        tiles,visited,[y,x,13,9,0,0,255,255,0,0,0,0]);
                    var map=new LevelMap{Level=43,CustomWidth=width,CustomHeight=16};
                    var canvas=new MapCanvas{Map=map};
                    SchicksalsklingeMap.Apply(map,frame);
                    Check(map.BladeInformerTile==null && !canvas.MarkArkaniaHint(map,tile,allowBladeInformer:true),"Informer house revealed in fog");
                    visited[y*4]=(byte)(0x80>>x);
                    SchicksalsklingeMap.Apply(map,frame);
                    Check(map.BladeInformerTile==tile && !map.Tiles.Contains(tile) && !map.Markers.ContainsKey(tile) &&
                        !canvas.MarkArkaniaHint(map,tile),"Informer house polluted ordinary geometry or markers");
                    int clicked=0;
                    using var scope=new HintTestScope(new ArkaniaHintsWindow(SchicksalsklingeDosLive.Profile,uiEnglish,43,
                        topic=>{clicked++; return topic.Landmark=="BladeInformer" && canvas.MarkArkaniaHint(map,tile,allowBladeInformer:true);},
                        canvas.ClearArkaniaHint));
                    var body=(StackPanel)((ScrollViewer)scope.Window.Content).Content;
                    var button=body.Children.OfType<Button>().Single(b=>Equals(b.Content,uiEnglish?
                        "I know the address: Show house on map":"Adresse erfahren: Haus auf Karte zeigen"));
                    for(int i=0;i<3;i++)
                    {
                        Check(button.Visibility==Visibility.Collapsed && clicked==0,"Informer pin offered too early");
                        scope.Window.Advance();
                    }
                    Check(button.Visibility==Visibility.Visible && clicked==0,"Informer must be opt-in");
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(clicked==1 && body.Children.OfType<TextBlock>().Any(t=>t.Text==(uiEnglish?"Marked on the map.":"Auf der Karte markiert.")),
                        "Confirmed address did not mark the original house");
                    SchicksalsklingeMap.Apply(map,frame with {Locations=[y,x,13,9,0,0,y,5,13,9,0,0,255,255,0,0,0,0]});
                    Check(map.BladeInformerTile==null,"Two candidate houses must never resolve to a pin");
                    scope.Window.UpdateContext(uiEnglish,1);
                    Check(button.Visibility==Visibility.Collapsed,"Informer action leaked to another town");
                }
                Check(GrimrockOneGuide.Chapters.Length==13 &&
                    Enumerable.Range(1,13).All(level=>GrimrockOneGuide.Hints.Any(t=>t.Areas.Contains(level))),
                    "Grimrock I main route and hint floors are incomplete");
                foreach(bool english in new[]{false,true})
                {
                    var route=new GrimrockOneGuideWindow(english,12);
                    try { Check(route.VisibleSteps.Contains(english?"remove all four parts":"alle vier Teile"),
                        "Missing the final disassembly step"); }
                    finally { route.Close(); }
                }
                Check(GrimrockTwoGuide.Chapters.SelectMany(c=>c.Levels).Order().SequenceEqual(Enumerable.Range(1,34)), "Grimrock II guide groups are incomplete.");
                using(var scope=new HintTestScope(new ArkaniaHintsWindow(GrimrockTwoGuide.Profile,false,31,_=>false,()=>{})))
                {
                    var panel=(StackPanel)((ScrollViewer)scope.Window.Content).Content;
                    var textButton=panel.Children.OfType<Button>().Single(b=>Equals(b.Content,"Inschrift lesen"));
                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(scope.Window.Stage==0 && panel.Children.OfType<TextBlock>().Any(x=>x.Text=="X markiert die Stelle." && x.Visibility==Visibility.Visible),
                        "Reading an inscription must not reveal a hint or solution.");
                    scope.Window.Advance();
                    scope.Window.UpdateContext(true,32);
                    Check(scope.Window.Stage==0 && textButton.Visibility==Visibility.Collapsed,
                        "A translated inscription leaked between areas.");
                }
                foreach(bool uiEnglish in new[]{false,true})
                {
                    using var roof=new HintTestScope(new ArkaniaHintsWindow(GrimrockTwoGuide.Profile,uiEnglish,25,_=>false,()=>{}));
                    var shield=GrimrockTwoGuide.Hints.First(t=>t.Areas.Contains(25));
                    var reveal=uiEnglish?shield.English:shield.German;
                    Check(roof.Window.Stage==0 && !reveal.Contains(roof.Window.RevealedText),"Roof hint spoiled an encounter on open");
                    for(int i=1;i<=3;i++)
                    {
                        roof.Window.Advance();
                        Check(roof.Window.Stage==i && roof.Window.RevealedText==reveal[i-1],"Lindworm hint stage mismatch");
                    }
                    roof.Window.UpdateContext(uiEnglish,26);
                    Check(roof.Window.Stage==0 && !reveal.Contains(roof.Window.RevealedText),"Roof hint leaked into another level");
                }
                var sequel=new LevelMap{Level=32,Grimrock=true,Grimrock2=true,Title="Dead Sailors' Cave",CustomWidth=32,CustomHeight=32};
                const int chainTile=17*32+29;
                sequel.SavedWalls[chainTile*4+2]=WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.PullChain;
                Check(MainWindow.GrimrockTwoHintTile(sequel,"CaveChain")==null,"Sequel chain exposed in fog.");
                sequel.Tiles.Add(chainTile);
                Check(MainWindow.GrimrockTwoHintTile(sequel,"CaveChain")==chainTile &&
                    MainWindow.GrimrockTwoHintTile(sequel,"TorchGate")==null,"The map pin must target the verified chain only.");
                sequel.SavedWalls[chainTile*4]=WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.Inscription;
                sequel.SavedFloors[chainTile]=WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.StairsUp;
                foreach(bool uiEnglish in new[]{false,true})
                {
                    var mini=new MapCanvas{Map=sequel,EnglishUi=uiEnglish};
                    var legend=new WrapPanel();
                    mini.PopulateLegend(legend,MapCanvas.ObservedSymbols(sequel));
                    var labels=legend.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<TextBlock>()).Select(t=>t.Text).ToArray();
                    Check(labels.Contains(uiEnglish?"Pull chain":"Zugkette") && !labels.Contains(uiEnglish?"Magic guild":"Magiergilde"),
                        "A pull chain must not share a legend flag with a Xeen marker.");
                    foreach(var entry in legend.Children.OfType<StackPanel>())
                    {
                        var glyph=(FrameworkElement)entry.Children[0];
                        glyph.Measure(new Size(36,36));
                        glyph.Arrange(new Rect(0,0,36,36));
                        glyph.UpdateLayout();
                        var raster=new System.Windows.Media.Imaging.RenderTargetBitmap(36,36,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                        raster.Render(glyph);
                        var pixels=new byte[36*36*4]; raster.CopyPixels(pixels,36*4,0);
                        var visible=Enumerable.Range(0,36*36).Where(i=>pixels[i*4+3]>64).ToArray();
                        Check(visible.Length>9,"Legend glyph missing or too faint");
                        int w=visible.Max(i=>i%36)-visible.Min(i=>i%36)+1;
                        int h=visible.Max(i=>i/36)-visible.Min(i=>i/36)+1;
                        Check(Math.Max(w,h) is >=17 and <=20,"Legend symbols do not have uniform painted size.");
                    }
                }
                var grim=new LevelMap{Level=1,Grimrock=true,Title="Into the Dark",CustomWidth=32,CustomHeight=32};
                grim.SavedEdges[130*4]=WhereAreWe.EyeOfTheBeholder.DungeonEdge.Door;
                Check(MainWindow.GrimrockOneHintTile(grim,"TorchGate")==null,"Grimrock I pin exposed fog");
                grim.Tiles.Add(130);
                Check(MainWindow.GrimrockOneHintTile(grim,"TorchGate")==130 &&
                    MainWindow.GrimrockOneHintTile(grim,"StoneFace")==null,"Incorrect Grimrock I pin");
                grim.Tiles.Add(10+13*32);
                Check(MainWindow.GrimrockOneHintTile(grim,"StoneFace")==null,"Unverified native anchor accepted");
                grim.SavedWalls[(10+13*32)*4]=WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.Inscription;
                Check(MainWindow.GrimrockOneHintTile(grim,"StoneFace")==10+13*32,"Inscription anchor was not recognized");
                var pillars=new LevelMap{Level=3,Grimrock=true,Title="Pillars of Light",CustomWidth=32,CustomHeight=32};
                const int holder=11+24*32, exit=11+25*32;
                pillars.Tiles.Add(exit);
                pillars.SavedWalls[exit*4+3]=WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.Inscription;
                pillars.SavedEdges[holder*4]=WhereAreWe.EyeOfTheBeholder.DungeonEdge.Wall;
                Check(MainWindow.GrimrockOneHintTile(pillars,"Pillar")==null,"The exit inscription is not the pillar, and the holder must be explored.");
                pillars.Tiles.Add(holder);
                Check(MainWindow.GrimrockOneHintTile(pillars,"Pillar")==holder,"The pillar's south holder should be the map target.");
                using(var scope=new HintTestScope(new ArkaniaHintsWindow(GrimrockOneGuide.Profile,true,1,_=>false,()=>{})))
                {
                    var selector=((StackPanel)((ScrollViewer)scope.Window.Content).Content).Children.OfType<ComboBox>().Single();
                    Check(selector.Items.Count==3 && !selector.Items.Cast<string>().Any(i=>i.Contains("cube",StringComparison.OrdinalIgnoreCase)),
                        "Future-floor puzzle titles spoiled Grimrock I");
                }
                Check(SchicksalsklingeGuide.ChapterFor(1112)==6 && SchicksalsklingeGuide.ChapterFor(1128)==8 &&
                    SchicksalsklingeGuide.ChapterFor(1144)==4 && SchicksalsklingeGuide.ChapterFor(1243)==7,
                    "Blade quest dungeons did not open the right guide chapter");
                var bladeFinale=SchicksalsklingeGuide.Chapters[SchicksalsklingeGuide.ChapterFor(21)];
                Check(bladeFinale.German.Any(s=>s.Contains("10. Peraine 17 HAL") && s.Contains("keine Zauber")) &&
                    bladeFinale.English.Any(s=>s.Contains("10 Peraine 17 HAL") && s.Contains("do not cast spells")),
                    "Blade finale chapter omitted the native date or duel rule");
                Check(ArkaniaHintsWindow.Catalog[SchicksalsklingeDosLive.Profile].Single(t=>t.Areas.Contains(1128))
                    is {Landmark:null} or {Landmark:""}, "Unverified orc-cave pin");
                foreach(double size in new[]{12.0,28.0,110.0})
                {
                    var center=new Point(25,70);
                    var frame=new Rect(center.X-size*.5,center.Y-size*.5,size,size);
                    var keyhole=MapCanvas.CenteredDoorKeyhole(center,size);
                    var onKnob=MapCanvas.CenteredDoorKeyhole(center,size,doorStyle:6);
                    Check(frame.Contains(onKnob) && onKnob.Contains(center+new Vector(size*.245,size*.012)) &&
                        onKnob.Top<keyhole.Top, "Sandstone lock was not on the native sprite's knob");
                    Check(frame.Contains(keyhole) && keyhole.Width<size*.5,
                        "Centered native door drew its lock as a separate tile icon");
                }
                var finale=new[]{10,11,27};
                var late=finale.Select(area=>ArkaniaHintsWindow.Catalog[RivaDosLive.Profile].Single(t=>t.Areas.Contains(area))).ToArray();
                Check(late.Distinct().Count()==3 && late.All(t=>t.Landmark==null),
                    "Final areas should neither share a generic topic nor offer unverified pins");
                using(var scope=new HintTestScope(new ArkaniaHintsWindow(RivaDosLive.Profile,false,10,_=>false,()=>{})))
                    foreach(bool english in new[]{false,true})
                        for(int i=0;i<finale.Length;i++)
                        {
                            scope.Window.UpdateContext(english,finale[i]);
                            var stages=english?late[i].English:late[i].German;
                            Check(scope.Window.Stage==0 && !stages.Contains(scope.Window.RevealedText),
                                "Finale area or language switch retained a spoiler");
                            for(int stage=0;stage<3;stage++)
                            {
                                scope.Window.Advance();
                                Check(scope.Window.RevealedText==stages[stage],
                                    "Finale area did not reveal the correct bilingual hint in order");
                            }
                        }
                var main=new MainWindow(Path.Combine(Path.GetTempPath(),"ArkaniaHints-"+Guid.NewGuid(),"settings.json"));
                try
                {
                    Button Button(string name)=>(Button)main.FindName(name);
                    Check(Button("StarHintsButton").Visibility==Visibility.Collapsed &&
                        !Button("RivaHintsButton").IsEnabled && !Button("SchickHintsButton").IsEnabled,"Hint actions active without a game");
                    var bladeTown=new LevelMap{Level=1}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
                    bladeTown.Markers[34]="Ma";bladeTown.Markers[35]="He";bladeTown.Markers[36]="In";
                    Check(MapCanvas.BladeTownPlaceName(bladeTown,34,false)==null,"Unexplored town marker was exposed");
                    bladeTown.Tiles.UnionWith([34,35,36]);
                    Check(MapCanvas.BladeTownPlaceName(bladeTown,34,false)=="Markt" &&
                        MapCanvas.BladeTownPlaceName(bladeTown,35,true)=="Healer" &&
                        MapCanvas.BladeTownPlaceName(bladeTown,36,false)=="Gasthaus" &&
                        MapCanvas.BladeTownPlaceWidth(12,2)<=12*.82 && MapCanvas.BladeTownPlaceWidth(500,2)==29,
                        "Blade landmark terms or bounded symbols failed");
                    var bladeTownCanvas=new MapCanvas{Map=bladeTown};
                    var bladeLegend=new WrapPanel();
                    bladeTownCanvas.PopulateLegend(bladeLegend,MapCanvas.ObservedSymbols(bladeTown));
                    Check(bladeLegend.Children.Count==3,"Missing or duplicate town legend symbols");
                    var town=SternenschweifDosLive.Town;
                    var map=new byte[town.Width*town.Height*2];
                    var seen=new byte[town.Width*town.Height];
                    var field=town.Width+1;
                    map[2*field]=1;
                    map[2*field+1]=1;
                    seen[field]=1;
                    main.ApplySternenschweifFrame(new SternenschweifDosLive.Snapshot(1,1,null,map,seen,town));
                    var canvas=(MapCanvas)main.FindName("Overview");
                    Check(canvas.Map is { } current && !canvas.MarkArkaniaHint(current,field+1) &&
                        canvas.MarkArkaniaHint(current,field),"Map pin accepted fog or rejected discovered tile");
                    canvas.ClearArkaniaHint();
                    var origin=canvas.Map!;
                    origin.SavedWalls[field*4]=WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.LeverOn;
                    origin.MmReferenceEdges[(field+1)*4]=MmReferenceEdgeKind.OneWay;
                    var legend=new WrapPanel();
                    string[] Labels()=>legend.Children.OfType<StackPanel>()
                        .SelectMany(row=>row.Children.OfType<TextBlock>()).Select(label=>label.Text).ToArray();
                    canvas.PopulateLegend(legend,MapCanvas.ObservedSymbols(origin));
                    Check(Labels().Any(l=>l is "Lever" or "Hebel") &&
                        !Labels().Any(l=>l.Contains("(map book)")||l.Contains("(Kartenbuch)")),
                        "Lever imported reference-book labels or unrevealed edge");
                    origin.MmReferenceEdges[field*4+1]=MmReferenceEdgeKind.Portcullis;
                    legend.Children.Clear();
                    canvas.PopulateLegend(legend,MapCanvas.ObservedSymbols(origin));
                    Check(Labels().Count(l=>l.Contains("(map book)")||l.Contains("(Kartenbuch)"))==1 &&
                        Labels().Any(l=>l is "Portcullis (map book)" or "Fallgitter (Kartenbuch)"),
                        "Legend did not show precisely the visible reference edge");

                    Check(Button("StarHintsButton").Visibility==Visibility.Visible &&
                        !Button("SchickHintsButton").IsEnabled && !Button("RivaHintsButton").IsEnabled,"Wrong game hint actions shown");
                }
                finally{main.Close();}
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Arkania hint window failed",error);
        Console.WriteLine("PASS Nordland trilogy and Grimrock I hint panels: DE/EN stages, language/area reset, active game and discovered-only map pins.");
    }
}
