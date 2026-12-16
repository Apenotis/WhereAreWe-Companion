#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.Wpf;
using WhereAreWe.EyeOfTheBeholder;

internal static class AtmospherePreviewChecks
{
    internal static void Run(string output)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? window = null;
            try
            {
                string folder = Path.Combine(Path.GetTempPath(),"wa-atmosphere-test-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                VerifyLiveLoreDoor(Path.Combine(folder,"lore.json"));
                VerifyCarriedTorch(Path.Combine(Path.GetDirectoryName(output)!,"Obsidian-Spielerfackel.png"));
                window = new MainWindow(Path.Combine(folder,"preferences.json")) { Width=1380, Height=960, ShowActivated=false, ShowInTaskbar=false, Opacity=0 };
                var map = (MapCanvas)window.FindName("Overview");
                var theme = (ComboBox)window.FindName("PalettePicker");
                var options = (FrameworkElement)window.FindName("AtmosphereOptions");
                var walking = (CheckBox)window.FindName("WalkingFigureToggle");
                var torches = (CheckBox)window.FindName("TorchToggle");
                var dim = (Slider)window.FindName("AtmosphereDimSlider");
                window.Show();
                ((Button)window.FindName("DemoButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                theme.SelectedIndex = theme.Items.Count - 1;
                Pump(170);
                Require(options.Visibility == Visibility.Visible && walking.IsChecked != true && torches.IsChecked != true, "Animations must remain opt-in.");
                ((Button)window.FindName("MapAppearanceButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.Width=1080;
                window.Height=720;
                Pump(170);
                var appearance=(ScrollViewer)window.FindName("AppearanceScroll");
                Console.WriteLine($"appearance width {appearance.ActualWidth}, cap {appearance.MaxHeight}, overflow {appearance.ScrollableHeight}");
                Require(appearance.MaxHeight is > 300 and < 360 && appearance.ScrollableHeight < 1,
                    $"The full standard-width appearance panel should fit without scrolling; cap {appearance.MaxHeight}, overflow {appearance.ScrollableHeight}.");
                window.Height=960;
                Pump(145);
                Require(appearance.MaxHeight>420,"Appearance scales with the window instead of height 238.");
                ((Button)window.FindName("MapAppearanceButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var fixtureToggle=(CheckBox)window.FindName("FixtureEffectsToggle");
                var fixturePreview=(Button)window.FindName("FixturePreviewButton");
                Require(fixtureToggle.IsChecked!=true && fixturePreview.Visibility==Visibility.Collapsed,
                    "Door effects must not run by default.");
                fixtureToggle.IsChecked=true;
                fixtureToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(fixturePreview.Visibility==Visibility.Visible,"An explicit demo preview should be available.");
                var effects=Field<DrawingVisual>(map,"reactionVisual");
                var swing=typeof(MapCanvas).GetMethod("DrawDoorTransition",BindingFlags.NonPublic|BindingFlags.Instance)!;
                VerifyLiftingDoor(map,swing,Path.Combine(Path.GetDirectoryName(output)!,"Tuerbewegung.png"));
                if(SystemParameters.ClientAreaAnimation)
                {
                    fixturePreview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(135);
                    Require(!effects.ContentBounds.IsEmpty && SpriteDraws(effects.Drawing)>=2,
                        "The demo visibly draws actual fixture artwork, not just a pulse.");
                    var pose=LeafImageTransforms(effects.Drawing,Matrix.Identity).ToArray();
                    Pump(190);
                    Require(!pose.SequenceEqual(LeafImageTransforms(effects.Drawing,Matrix.Identity)),"The door or lever sprite changes its pose over time.");
                    Save(map,Path.Combine(Path.GetDirectoryName(output)!,"Fixture-Motion.png"));
                    Pump(1450);
                    Require(effects.ContentBounds.IsEmpty,"The demo effect must expire.");
                }
                var rail=(Border)window.FindName("MarkerToolsPanel");
                var railToggle=(Button)window.FindName("MarkerToolsToggle");
                var railHost=(StackPanel)window.FindName("MarkerToolsRail");
                var railGrid=(FrameworkElement)railHost.Parent;
                var toolList=(StackPanel)window.FindName("MarkerToolList");
                string previews=Path.GetDirectoryName(output)!;
                double fullMapWidth=map.ActualWidth;
                var railTop=railHost.TranslatePoint(new Point(),map);
                Require(Math.Abs(fullMapWidth-railGrid.ActualWidth)<1 &&
                    Math.Abs(railTop.X+railHost.ActualWidth-fullMapWidth)<1 &&
                    Math.Abs(rail.ActualHeight-toolList.ActualHeight-10)<1 &&
                    railHost.ActualHeight<map.ActualHeight-15,
                    "The marker panel covers only the tools and sits over a full-width map.");
                Save(railGrid,Path.Combine(previews,"Markerleiste-Offen.png"));
                railToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(SystemParameters.ClientAreaAnimation)
                {
                    Require(rail.Visibility==Visibility.Visible && !rail.IsHitTestVisible &&
                        rail.RenderTransform is TranslateTransform { HasAnimatedProperties: true },
                        "Closing must slide the rail out before collapsing it.");
                    Pump(90);
                    Require(rail.RenderTransform.Value.OffsetX>0,"The rail moves to the right while closing.");
                    // Interrupt the close midway. Reopen from the current offset,
                    // and don't let a stale clock collapse the new open state.
                    double offset=rail.RenderTransform.Value.OffsetX;
                    railToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Require(Math.Abs(rail.RenderTransform.Value.OffsetX-offset)<3,"Reopening must not jump to the edge.");
                    Pump(510);
                    Require(rail.Visibility==Visibility.Visible && rail.IsHitTestVisible,
                        "A superseded close must not collapse the reopened rail.");
                    railToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(490);
                }
                if (!SystemParameters.ClientAreaAnimation) Pump(45);
                Require(rail.Visibility==Visibility.Collapsed,"The rail collapses after its closing transition.");
                Require(Math.Abs(railHost.ActualHeight-railToggle.ActualHeight-railToggle.Margin.Bottom)<1 &&
                    Math.Abs(map.ActualWidth-fullMapWidth)<1,
                    "Closing leaves just the toggle; no separate full-height rail or backdrop.");
                Save(railGrid,Path.Combine(previews,"Markerleiste-Eingeklappt.png"));
                railToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(rail.Visibility==Visibility.Visible &&
                    (!SystemParameters.ClientAreaAnimation || rail.RenderTransform is TranslateTransform { HasAnimatedProperties: true }),
                    "Reopening slides the tools from the right when system animations are enabled.");
                double mapWidth=map.ActualWidth;
                Pump(660);
                Require(Math.Abs(rail.RenderTransform.Value.OffsetX)<.01 && mapWidth==map.ActualWidth,
                    "The rail settles without resizing the map.");
                var workshopButton=(Button)typeof(MainWindow).GetField("spriteGalleryButton",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(window)!;
                var toolbar=(StackPanel)window.FindName("MarkerToolList");
                var adjacent=(Button)toolbar.Children[1];
                Require(workshopButton.Content is Image badge && workshopButton.Width==adjacent.Width &&
                    workshopButton.Height==adjacent.Height && badge.Width is 23 or 34 &&
                    ReferenceEquals(badge.Source,ReferenceMapAssets.Original("workshop-settings")),
                    "The dedicated settings artwork should use the toolbar's own button and icon sizes.");
                Save((FrameworkElement)window.FindName("MarkerToolsRail"),
                    Path.Combine(Path.GetDirectoryName(output)!,"Markerleiste.png"));
                var workshopHost=(Grid)window.FindName("WorkshopHost");
                workshopButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(workshopHost.Visibility==Visibility.Visible && window.OwnedWindows.Count==0,
                    "Opening the workshop should show an embedded drawer, not a native popup.");
                var track=(Grid)workshopHost.Children[0];
                var drawer=(Border)track.Children[0];
                Require(track.ClipToBounds,"The workshop should remain clipped to its track beside the toolbox button.");
                if(SystemParameters.ClientAreaAnimation)
                    Require(drawer.Opacity==1 && drawer.RenderTransform.Value.OffsetX==drawer.Width,
                        "The initial drawer should be entirely behind the edge of its own track.");
                Pump(700);
                for(int wait=0;wait<6 && Math.Abs(drawer.RenderTransform.Value.OffsetX)>.01;wait++) Pump(100);
                Require(drawer.Opacity==1 && Math.Abs(drawer.RenderTransform.Value.OffsetX)<.01 && Math.Abs(map.ActualWidth-mapWidth)<.1,
                    $"The open drawer must settle without resizing the map: x {drawer.RenderTransform.Value.OffsetX}, map {mapWidth} to {map.ActualWidth}.");
                Require(map.IsEnabled && workshopHost.Children.Count == 1 &&
                    drawer.ActualWidth >= workshopHost.ActualWidth * .76 &&
                    drawer.ActualWidth <= workshopHost.ActualWidth * .85,
                    "The open workshop must use the extra space while leaving a strip of map accessible.");
                var themeGallery = FindWorkshopItem<System.Windows.Controls.Primitives.UniformGrid>(drawer,"WorkshopThemeGallery")
                    ?? throw new InvalidOperationException("The Toolbox launches on the theme gallery.");
                Require(themeGallery.Children.Count == 6,

                    "The compact window shows the six featured themes first.");
                var themeHeader = FindWorkshopItem<Button>(drawer, $"WorkshopWholeTheme_{DungeonSprites.ChiseledBronze}")!;
                themeHeader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var showAll = FindWorkshopItem<Button>(drawer, "WorkshopThemeShowAll")!;
                double initialWindowWidth=window.Width;
                window.Width=1920;
                Pump(205);
                Save(drawer,Path.Combine(previews,"Workshop-Compact-Themes.png"));
                showAll.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(170);
                var preview = FindWorkshopItem<Border>(drawer, "WorkshopThemePreview")!;
                var mapIcons = FindWorkshopItem<WrapPanel>(preview, "WorkshopThemeMapIcons")!;
                Require(preview.Visibility == Visibility.Visible && mapIcons.ActualWidth > 500 && mapIcons.Children.Count == 16,
                    "A wide window must render the full expanded theme gallery.");
                Save(drawer,Path.Combine(previews,"Workshop-Drawer-Desktop.png"));
                showAll.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.Width=initialWindowWidth;
                Pump(250);
                mapWidth=map.ActualWidth;
                var surface=(FrameworkElement)window.Content;
                var mapPoint=map.TranslatePoint(new Point(map.ActualWidth*.08,map.ActualHeight*.55),surface);
                var hit=surface.InputHitTest(mapPoint) as DependencyObject;
                while (hit != null && hit != map) hit=VisualTreeHelper.GetParent(hit);
                Require(hit == map, "Pointer input beside the workshop must reach the map.");
                var zoomAt = typeof(MapCanvas).GetField("zoom", BindingFlags.NonPublic|BindingFlags.Instance)!;
                double beforeZoom = (double)zoomAt.GetValue(map)!;
                map.ZoomAt(surface.TranslatePoint(mapPoint,map),1);
                Require((double)zoomAt.GetValue(map)! > beforeZoom && workshopHost.Visibility==Visibility.Visible,
                    "Zooming the real map must not dismiss the workshop.");
                map.Fit();
                var workshopScroll=FindWorkshopItem<ScrollViewer>(drawer,"WorkshopMapSettingsScroll")!;
                window.Width=1380;
                window.Height=1420;
                Pump(170);
                var tallHeight=drawer.ActualHeight;
                Require(tallHeight<=drawer.MaxHeight+1 && workshopScroll.ViewportHeight>200,
                    $"Tall window: drawer {tallHeight:F0}/{drawer.MaxHeight:F0}, viewport/content {workshopScroll.ViewportHeight:F0}/{workshopScroll.ExtentHeight:F0}.");
                window.Height=620;
                Pump(170);
                Require(drawer.ActualHeight<tallHeight && workshopScroll.ScrollableHeight>0 && workshopScroll.ViewportHeight>80
                    && drawer.ActualHeight<=workshopHost.ActualHeight-drawer.Margin.Top+1,
                    "On a short window the drawer must fit, and only its contents should scroll.");
                window.Width=1080;
                window.Height=960;
                Pump(130);
                Save((FrameworkElement)window.Content,Path.Combine(Path.GetDirectoryName(output)!,"Workshop-Drawer.png"));
                ((Button)((DockPanel)((DockPanel)drawer.Child).Children[0]).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(105);
                if(SystemParameters.ClientAreaAnimation)
                    Require(drawer.Opacity==1 && drawer.RenderTransform.Value.OffsetX>0,"Closing should slide back behind the same edge.");
                Pump(560);
                Require(workshopHost.Visibility==Visibility.Collapsed && workshopHost.Children.Count==0,
                    "The workshop must be removed after the closing animation.");
                VerifyNotePane(window,map,Path.Combine(Path.GetDirectoryName(output)!,"Notes-Fog.png"));
                var legend = new WrapPanel();
                map.PopulateLegend(legend, MapCanvas.PartyLegend);
                var entry = (StackPanel)legend.Children[0];
                Require(((FrameworkElement)entry.Children[0]).Width == 36 &&
                    ((TextBlock)entry.Children[1]).FontSize == 17,
                    "Legend symbols and labels have larger, independent sizing.");
                map.ShowDetail();
                walking.IsChecked = true;
                walking.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                torches.IsChecked = true;
                torches.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                dim.Value=30;
                Pump(170);
                var lamp = Field<DrawingVisual>(map,"atmosphereVisual");
                var floor = Field<DrawingVisual>(map,"worldFloor");
                var party = Field<DrawingVisual>(map,"worldParty");
                Require(!lamp.ContentBounds.IsEmpty && !party.ContentBounds.IsEmpty && floor.Opacity == .7,
                    "Obsidian demo should show torches, a figure, and dim only the floor.");
                var roomCenter=new Point(50,50);
                Vector[] inward=[new(0,1),new(-1,0),new(0,-1),new(1,0)];
                for(int wall=0;wall<4;wall++)
                {
                    Matrix mount=MapCanvas.TorchFixtureTransform(roomCenter,wall,40);
                    Point root=mount.Transform(new Point(0,7.2));
                    Point tip=mount.Transform(new Point(0,-7));
                    Require((tip-root-inward[wall]*14.2).Length<.01 &&
                        (root-(roomCenter-inward[wall]*19.2)).Length<.01,
                        $"Torch on side {wall} must be fastened to its wall, with the flame pointing inward.");
                }
                var before = party.ContentBounds;
                int liveAnchor = map.Party;
                int count = map.Map!.Tiles.Count;
                int staticPaints = 0;
                map.RenderTiming = (phase,_)=> { if (phase is "floor" or "ink") staticPaints++; };
                Pump(1050);
                Require(before != party.ContentBounds && staticPaints == 0 &&
                    map.Party == liveAnchor && map.Map.Tiles.Count == count, "The preview tour moves without mutating exploration or repainting static layers.");
                Save(map,output);

                // Use the ordinary live-position path. A step updates the figure anchor immediately.
                map.SetAtmosphere(true,false,0,false);
                Pump(100);
                var oldAnchor = party.ContentBounds;
                int next = map.Map.Tiles.Where(t => t != map.Party).OrderBy(t => Math.Abs(t-map.Party)).First(t =>
                    t/map.Map.Width == map.Party/map.Map.Width);
                Require(map.TryRefreshPartyMarker(next,map.Facing) && party.ContentBounds != oldAnchor && map.Party == next,
                    "Live sample moves the figure immediately, without a queued tween.");
                Pump(620);
                var stationary = party.ContentBounds;
                Pump(205);
                Require(stationary == party.ContentBounds, "The walking pose must settle after movement stops.");
                // Observe a real state delta through the canvas snapshot contract.
                // The first sample is a baseline, never an animation.
                var simulated = new LevelMap { Level=5 };
                for(int y=8;y<13;y++) for(int x=8;x<13;x++) simulated.Tiles.Add(y*32+x);
                int fixtureTile=10*32+10;
                simulated.SavedEdges[fixtureTile*4+1]=DungeonEdge.Door;
                simulated.SavedEdges[(fixtureTile+1)*4+3]=DungeonEdge.Door;
                simulated.SavedWalls[fixtureTile*4]=DungeonWallFeature.LeverOff;
                map.Map=simulated;
                map.Party=fixtureTile;
                map.SetFixtureEffects(true,true);
                map.Fit();
                map.InvalidateVisual();
                Pump(100);
                var pulses=(System.Collections.IDictionary)Field<object>(map,"fixturePulses");
                Require(pulses.Count==0 && effects.ContentBounds.IsEmpty,"New floors and new observations are baselines.");
                simulated.SavedEdges[fixtureTile*4+1]=DungeonEdge.DoorOpen;
                simulated.SavedEdges[(fixtureTile+1)*4+3]=DungeonEdge.DoorOpen;
                simulated.SavedWalls[fixtureTile*4]=DungeonWallFeature.LeverOn;
                map.InvalidateVisual();
                Pump(130);
                Require(pulses.Count==2 && !effects.ContentBounds.IsEmpty,
                    "An actual door and lever delta produce two pulses, not one pulse per door side.");
                Pump(880);
                Require(pulses.Count==0 && effects.ContentBounds.IsEmpty,"Live effects must expire rather than continuously flash.");
                map.InvalidateVisual();
                Pump(120);
                Require(pulses.Count==0,"An unchanged state must not replay effects.");
                simulated.SavedEdges[fixtureTile*4+1]=DungeonEdge.Door;
                simulated.SavedEdges[(fixtureTile+1)*4+3]=DungeonEdge.Door;
                simulated.SavedWalls[fixtureTile*4]=DungeonWallFeature.LeverOff;
                map.InvalidateVisual();
                Pump(125);
                Require(pulses.Count==2 && SpriteDraws(effects.Drawing)>=2,
                    "Closing and returning the lever also animate existing artwork.");
                map.ResetFixtures();
                map.InvalidateVisual();
                Pump(100);
                Require(pulses.Count==0 && effects.ContentBounds.IsEmpty,"Reload clears motion instead of replaying it.");
                for(int i=0;i<theme.Items.Count;i++)
                {
                    theme.SelectedIndex=i;
                    Pump(100);
                    Require(options.Visibility==Visibility.Visible && fixtureToggle.IsChecked==true,
                        $"Preset index {i} must keep the animated options accessible and respect the user's opt-in settings.");
                    map.SetAtmosphere(true,true,20,true);
                    map.SetFixtureEffects(true,false);
                    map.InvalidateVisual();
                    Pump(105);
                    Require(floor.Opacity==.8 && map.PreviewFixtureEffects(),
                        $"Preset index {i} must support dimming and the fixture preview.");
                    Pump(95);
                    Require(SpriteDraws(effects.Drawing)>=2 && !party.ContentBounds.IsEmpty,
                        $"Preset index {i} must render the animated door, lever, and group.");
                    map.ResetFixtures();
                }
                walking.IsChecked=torches.IsChecked=false;
                dim.Value=0;
                walking.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int i=0;i<theme.Items.Count;i++)
                {
                    theme.SelectedIndex=i;
                    byte[]? closed=null;
                    foreach (bool opened in new[]{ false, true })
                    {
                        simulated.SavedEdges[fixtureTile*4+1] = simulated.SavedEdges[(fixtureTile+1)*4+3] =
                            opened ? DungeonEdge.DoorOpen : DungeonEdge.Door;
                        simulated.SavedWalls[fixtureTile*4] =
                            opened ? DungeonWallFeature.LeverOn : DungeonWallFeature.LeverOff;
                        map.InvalidateVisual();
                        Pump(110);
                        var still = MapPixels(map);
                        if (!opened) closed=still;
                        else Require(!still.AsSpan().SequenceEqual(closed),
                            $"Preset index {i} must distinguish the two fixture states.");
                        fixtureToggle.IsChecked=false;
                        fixtureToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Pump(110);
                        Require(effects.ContentBounds.IsEmpty && still.AsSpan().SequenceEqual(MapPixels(map)),
                            $"Preset index {i}, open={opened}: disabling motion must not change the resting map art.");
                        fixtureToggle.IsChecked=true;
                        fixtureToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                }
                fixtureToggle.IsChecked=false;
                fixtureToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                map.SetAtmosphere(false,false,0,false);
                Pump(120);
                Require(effects.ContentBounds.IsEmpty && lamp.ContentBounds.IsEmpty && floor.Opacity==1,
                    "Disabling effects restores ordinary rendering.");
                Console.WriteLine($"PASS animation opt-in for every preset, matched fixture poses, drawer fit and transitions (OS animations {SystemParameters.ClientAreaAnimation}).");
            }
            catch(Exception e) { error=e; }
            finally { window?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Atmosphere preview failed.",error);
    }

    private static void VerifyLiveLoreDoor(string preferences)
    {
        if(!SystemParameters.ClientAreaAnimation) return;
        var app=new MainWindow(preferences) { Width=1100,Height=760,ShowActivated=false,ShowInTaskbar=false,Opacity=0 };
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        void Set(string name,object value)=>typeof(MainWindow).GetField(name,hidden)!.SetValue(app,value);
        try
        {
            app.Show();
            ((DispatcherTimer)typeof(MainWindow).GetField("timer",hidden)!.GetValue(app)!).Stop();
            Set("loreLiveMode",true);
            Set("landsOfLoreDataFolder",Path.GetDirectoryName(preferences)!);
            Set("imported",new Dictionary<int,LevelMap>());
            var metadata=new byte[2+3*12];
            metadata[2+12]=1; metadata[2+12+4]=1; metadata[2+12+8]=0xaf; metadata[2+12+10]=13;
            metadata[2+24]=2; metadata[2+24+4]=1; metadata[2+24+8]=0x98; metadata[2+24+10]=13;
            ((Dictionary<int,LandsOfLoreFeatures>)typeof(MainWindow).GetField("loreWallTypes",hidden)!.GetValue(app)!)[14]=new(14,metadata,null);
            var apply=typeof(MainWindow).GetMethod("ApplyLandsOfLoreFrame",hidden)!;
            var toggle=(CheckBox)app.FindName("FixtureEffectsToggle");
            var canvas=(MapCanvas)app.FindName("Overview");
            int tile=330;
            var flags=new byte[1024]; flags[tile-1]=flags[tile]=flags[tile+1]=7;
            var walls=new byte[4096]; walls[tile*4+1]=walls[tile*4+3]=1;
            var closed=new LandsOfLoreLiveFrame(14,tile,DungeonFacing.East,walls,flags);
            apply.Invoke(app,[closed]);
            toggle.IsChecked=true;
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(150);
            var map=canvas.Map!;
            Require(MapCanvas.TryCenteredLoreDoor(map,tile,1,out var before) && before==DungeonEdge.Door &&
                MapCanvas.EdgeReportsCenteredLoreDoor(map,tile-1,1) && MapCanvas.EdgeReportsCenteredLoreDoor(map,tile+1,3),
                "Both approaches to one native gate resolve to the explored center.");
            map.Tiles.Remove(tile);
            Require(!MapCanvas.EdgeReportsCenteredLoreDoor(map,tile-1,1),
                "When the center is unseen, the observed edge remains in place.");
            map.Tiles.Add(tile);
            var unpaired=(byte[])walls.Clone(); unpaired[tile*4+3]=0; unpaired[(tile-1)*4+1]=1;
            var independent=LandsOfLoreSave.CreateMap(14,default);
            independent.Tiles.UnionWith(map.Tiles);
            var rules=((Dictionary<int,LandsOfLoreFeatures>)typeof(MainWindow).GetField("loreWallTypes",hidden)!.GetValue(app)!)[14];
            independent.Geometry=rules.Decode(unpaired,independent.Tiles);
            Require(!MapCanvas.TryCenteredLoreDoor(independent,tile,1,out _),
                "Unpaired walls must not be joined into a center door.");
            var changed=(byte[])walls.Clone(); changed[tile*4+1]=changed[tile*4+3]=2;
            var effects=Field<DrawingVisual>(canvas,"reactionVisual");
            apply.Invoke(app,[closed with { Walls=changed }]);
            Pump(150);
            Require(ReferenceEquals(map,canvas.Map) && MapCanvas.TryCenteredLoreDoor(map,tile,1,out var opened) && opened==DungeonEdge.DoorOpen && Field<System.Collections.IDictionary>(canvas,"fixturePulses").Count==1 &&
                !effects.ContentBounds.IsEmpty,"A live game frame must lift the door without the demo button.");
            Pump(830);
            Require(effects.ContentBounds.IsEmpty,"A live frame's open animation must settle.");
            apply.Invoke(app,[closed]);
            Pump(130);
            Require(MapCanvas.TryCenteredLoreDoor(map,tile,1,out var shut) && shut==DungeonEdge.Door && !effects.ContentBounds.IsEmpty,
                "The next live frame animates closing too.");
            Console.WriteLine("PASS WPF Lands of Lore live-data path: two game-format reports animate open and closed without the demo.");
        }
        finally { app.Close(); }
    }

    private static void VerifyLiftingDoor(MapCanvas map,MethodInfo swing,string output)
    {
        int? saved=map.DungeonSpritePreset;
        foreach(int style in DungeonSprites.Presets)
        {
            map.SetDungeonSpriteStyle(style);
            foreach (var axis in new[] {new Vector(1,0),new Vector(0,1),new Vector(-1,0),new Vector(0,-1)})
            foreach (double edge in new[]{10d,17d,32d,56d})
            {
                var start=new Point(80,80);
                var end=start+axis*edge;
                Rect? frame=null;
                foreach(double amount in new[]{0,.25,.5,.75,1,.75,.5,.25,0})
                {
                    var drawing=new DrawingVisual();
                    using(var dc=drawing.RenderOpen()) swing.Invoke(map,[dc,start,end,amount,1d]);
                    var ink=drawing.Drawing;
                    var images=LeafImageTransforms(ink,Matrix.Identity).ToArray();
                    Require(ink.Children.Count==1,"Doors must not draw detached side strokes.");
                    var layer=ink.Children.OfType<DrawingGroup>().Single();
                    Require(images.Length==(amount is 0 or 1 ? 1 : 2),
                        "The open door retains its own sprite as a fixed frame. Only intermediate poses need a second layer.");
                    Require(images.Last().M11==images.Last().M22 && images.Last().M12==0 && images.Last().M21==0,
                        "The fixed frame is never distorted or rotated.");
                    if(amount>0)
                    {
                        var surround=(DrawingGroup)layer.Children.Last();
                        Require(surround.ClipGeometry is CombinedGeometry cut &&
                            !cut.FillContains(new Point(12,14)) && cut.FillContains(new Point(4,14)) &&
                            cut.FillContains(new Point(12,4)), "Open exposes the center but retains both the sides and lintel.");
                        if(frame!=null) Require(frame==surround.Bounds,"The frame stays exactly in place throughout the clip.");
                        frame=surround.Bounds;
                    }
                    if(amount is >0 and <1)
                    {
                        var moving=(DrawingGroup)layer.Children.First();
                        var lift=(DrawingGroup)moving.Children.Single();
                        Require(moving.ClipGeometry!=null && lift.Transform is TranslateTransform slide && slide.Y<0 &&
                            ((DrawingGroup)lift.Children.Single()).ClipGeometry!=null,
                            "The translated panel is cropped both before and after the lift to avoid leaking.");
                    }
                }
            }
        }

        // Export the exact sprites and clip poses used by the mapper, including the neutral set.
        (int? Id,string Name)[] styles=[
            (0,"Dunkel · Klassisch"),(1,"Pergament"),(3,"Silbergravur · Klassisch"),
            (5,"Kalkstein"),(6,"Sandsteingewölbe"),(7,"Silbergravur · Relief"),
            (8,"Federstein"),(9,"Pergament · Prägung"),(11,"Kalkstein · Meißelrelief"),
            (12,"Obsidian"),(DungeonSprites.ChiseledBronze,"Meißelbronze"),(null,"Klassisch (ohne Sprite-Set)")];
        Require(styles.Where(x=>x.Id.HasValue).Select(x=>x.Id!.Value).SequenceEqual(DungeonSprites.Presets),
            "The storyboard includes every selectable sprite set.");
        string[] labels=["Zu","Hebt an","Fast offen","Offen"];
        double[] poses=[0d,1d/3,2d/3,1d];
        const int labelWidth=184, stepWidth=75, rowHeight=64, top=40;
        int width=labelWidth+stepWidth*4, height=top+styles.Length*rowHeight+6;
        var sheet=new DrawingVisual();
        using(var dc=sheet.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(26,33,38)),null,new Rect(0,0,width,height));
            for(int x=0;x<labels.Length;x++)
                Caption(labels[x],11.5,labelWidth+x*stepWidth+4,13);
            for(int y=0;y<styles.Length;y++)
            {
                var (style,name)=styles[y];
                map.SetDungeonSpriteStyle(style);
                double baseline=top+y*rowHeight;
                Caption(name,13,13,baseline+23);
                for(int x=0;x<poses.Length;x++)
                {
                    double left=labelWidth+x*stepWidth;
                    dc.DrawRoundedRectangle(style is 1 or 9 ? Brushes.Wheat : Brushes.DarkSlateGray,
                        null,new Rect(left,baseline,stepWidth-6,rowHeight-5),5,5);
                    swing.Invoke(map,[dc,new Point(left+1,baseline+30),new Point(left+stepWidth-7,baseline+30),poses[x],1d]);
                }
            }

            void Caption(string label,double size,double x,double y) =>
                dc.DrawText(new FormattedText(label,System.Globalization.CultureInfo.GetCultureInfo("de-DE"),
                    FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,Brushes.WhiteSmoke,1),new Point(x,y));
        }
        map.SetDungeonSpriteStyle(saved);
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(sheet);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(output)) png.Save(stream);
        Console.WriteLine("PASS WPF doors: all ten sprite styles preserve the frame and clip the lifting panel, from ten pixels upwards.");
    }

    private static IEnumerable<Matrix> LeafImageTransforms(Drawing drawing,Matrix ancestors)
    {
        if(drawing is ImageDrawing)
            yield return ancestors;
        if(drawing is not DrawingGroup group) yield break;
        var matrix=group.Transform?.Value??Matrix.Identity;
        matrix.Append(ancestors);
        foreach(var child in group.Children)
        foreach(var transform in LeafImageTransforms(child,matrix))
            yield return transform;
    }
    private static int SpriteDraws(Drawing drawing) => drawing switch
    {
        ImageDrawing => 1,
        DrawingGroup group => group.Children.Sum(SpriteDraws),
        _ => 0
    };

    private static void VerifyCarriedTorch(string preview)
    {
        var level=new LevelMap { Level=5 };
        level.Tiles.UnionWith([33,34,65,66]);
        var canvas=new MapCanvas { Theme=12,Map=level,Party=33,ShowNotes=false };
        canvas.SetFloorPattern(FloorPattern.DarkSlate);
        canvas.SetWallPattern(WallPattern.Obsidian,true);
        canvas.SetDungeonFog(true);
        canvas.SetAtmosphere(true,false,20,false);
        canvas.Measure(new Size(330,260));
        canvas.Arrange(new Rect(0,0,330,260));
        canvas.Fit();
        var layer=Field<DrawingVisual>(canvas,"worldParty");
        var tileBounds=typeof(MapCanvas).GetMethod("Bounds",BindingFlags.NonPublic|BindingFlags.Instance)!;

        Point CaptureLitTile(int tile)
        {
            canvas.Party=tile;
            canvas.InvalidateVisual();
            canvas.UpdateLayout();
            new RenderTargetBitmap(330,260,96,96,PixelFormats.Pbgra32).Render(canvas);
            var glow=Glow(layer.Drawing).Single();
            Require(glow.ClipGeometry is RectangleGeometry clip &&
                clip.Rect==(Rect)tileBounds.Invoke(canvas,[tile])! &&
                glow.Children.Count==2 &&
                glow.Children[0] is GeometryDrawing { Geometry: RectangleGeometry floor } &&
                floor.Rect==clip.Rect &&
                glow.Children[1] is GeometryDrawing { Geometry: EllipseGeometry },
                "The torch must light the whole tile, plus a local flame halo, with both clipped to the revealed tile.");
            return ((EllipseGeometry)((GeometryDrawing)glow.Children[1]).Geometry).Center;
        }

        var original=CaptureLitTile(33);
        var moved=CaptureLitTile(34);
        Require(moved.X>original.X && level.Tiles.SetEquals([33,34,65,66]),
            "The torch moves with the party without altering exploration.");
        var lit=MapPixels(canvas);
        Save(canvas,preview);
        canvas.Theme=11;
        canvas.InvalidateVisual();
        canvas.UpdateLayout();
        new RenderTargetBitmap(330,260,96,96,PixelFormats.Pbgra32).Render(canvas);
        Require(!Glow(layer.Drawing).Any(),"The carried torch is exclusive to Obsidian.");
        canvas.Theme=12;
        canvas.SetAtmosphere(false,false,20,false);
        canvas.UpdateLayout();
        new RenderTargetBitmap(330,260,96,96,PixelFormats.Pbgra32).Render(canvas);
        Require(!Glow(layer.Drawing).Any(),"An inactive walking figure must not emit a torch glow.");
        var dark=MapPixels(canvas);
        var current=(Rect)tileBounds.Invoke(canvas,[34])!;
        foreach (var (x,y) in new[]{(.12,.12),(.88,.12),(.12,.88),(.88,.88)})
        {
            int i=PixelOffset(new Point(current.Left+x*current.Width,current.Top+y*current.Height));
            Require(lit[i+1]>dark[i+1]+4,"Every corner of the current tile should be visibly brighter.");
        }
        var adjacent=(Rect)tileBounds.Invoke(canvas,[33])!;
        int neighbour=PixelOffset(new Point(adjacent.Right-adjacent.Width*.12,adjacent.Top+adjacent.Height*.12));
        Require(lit.AsSpan(neighbour,4).SequenceEqual(dark.AsSpan(neighbour,4)),
            "The torch must not change the nearby edge of the adjacent tile.");
        Console.WriteLine("PASS WPF: Obsidian player's torch lights all four corners, follows the figure and leaves adjacent tiles unchanged.");

        int PixelOffset(Point sample) => ((int)sample.Y*(int)canvas.ActualWidth+(int)sample.X)*4;

        static IEnumerable<DrawingGroup> Glow(Drawing drawing)
        {
            if (drawing is not DrawingGroup group) yield break;
            if (group.Children.Any(child=>child is GeometryDrawing { Brush: RadialGradientBrush }))
                yield return group;
            foreach (var child in group.Children.SelectMany(Glow)) yield return child;
        }
    }

    private static void VerifyNotePane(MainWindow window,MapCanvas canvas,string preview)
    {
        var map=canvas.Map!;
        var savedNotes=map.Notes.ToArray();
        var savedCategories=map.Categories.ToArray();
        map.Notes.Clear();
        map.Categories.Clear();
        var select=typeof(MainWindow).GetMethod("SelectTile",BindingFlags.NonPublic|BindingFlags.Instance)!;
        var note=(TextBox)window.FindName("Note");
        var remove=(Button)window.FindName("RemoveNoteButton");
        var actions=(Border)window.FindName("MapQuickActions");
        var slide=Field<TranslateTransform>(canvas,"notePaneTranslation");
        var shape=Field<RectangleGeometry>(canvas,"notePaneShape");
        var tiles=map.Tiles.Take(2).ToArray();
        bool fogWasOn=canvas.BackgroundCoveredByFog;
        canvas.SetDungeonFog(true);
        select.Invoke(window,[map.Level,tiles[0]]);
        Pump(420);
        Require(canvas.VisibleNotePaneHeight==0,"An empty notes pane should not reserve a visible panel.");
        Require(actions.Margin.Left==8,"With no notes the lower buttons align to the left.");
        var emptyMenu=window.BuildMarkerMenu(map.Level,tiles[0])!;
        note.Text="Prevent an unmarked note";
        Require(emptyMenu.Items.Count==1 && !note.IsEnabled && !map.Notes.ContainsKey(tiles[0]),
            "An unmarked tile offers symbols only and cannot save unmarked text.");
        PlaceHint(tiles[0]);
        note.Text="First note";
        Pump(90);
        if (SystemParameters.ClientAreaAnimation)
            Require(slide.X<-.5,"Saving the first note should slide the pane in from the left.");
        Pump(390);
        double one=canvas.VisibleNotePaneHeight;
        Require(one is >40 and <140 && Math.Abs(slide.X)<.01,"One note should occupy only a short panel.");
        var host=Field<ContainerVisual>(canvas,"notePaneSlide");
        Require(host.Children.Count == 1 && actions.Margin.Left==8,
            "A short note leaves the lower buttons at the left edge.");
        var fog=Field<DrawingVisual>(canvas,"fogVisual").Drawing.Children.OfType<GeometryDrawing>().Single();
        Require(fog.Geometry.FillContains(new Point(18,45)) &&
            fog.Geometry.FillContains(new Point(18,one+20)),
            "The same dungeon fog continues behind the note and through the empty space below it.");
        var card=typeof(MapCanvas).GetField("NoteCardDark",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null);
        var notesVisual=Field<DrawingVisual>(canvas,"notesVisual");
        var background=GeometryDrawings(notesVisual.Drawing)
            .Single(d=>ReferenceEquals(d.Brush,card));
        Require(GeometryDrawings(notesVisual.Drawing).Any(d=>ReferenceEquals(d.Geometry,shape) && d.Pen != null),
            "The journal outline follows the same animated shape as the background clip.");
        Require(background.Geometry.FillContains(new Point(18,10)) &&
            ReferenceEquals(background.Geometry,shape) &&
            notesVisual.Clip == shape && shape.FillContains(new Point(18,10)) &&
            !shape.FillContains(new Point(18,one+20)),
            "The note background is visible behind its header and stops at the animated content edge.");
        PlaceHint(tiles[1]);
        note.Text="Second note on a different tile";
        Pump(70);
        if(SystemParameters.ClientAreaAnimation)
            Require(shape.HasAnimatedProperties && !shape.FillContains(new Point(18,one+24)),
                "The background grows with the note transition, not ahead of it.");
        Pump(325);
        double two=canvas.VisibleNotePaneHeight;
        Require(two>=one+24,"A second note grows the pane down without adding a full-height background.");
        Save(canvas,preview);
        note.Text=string.Join("\n",Enumerable.Repeat("Long note with wrapped text",110));
        Pump(355);
        Require(canvas.VisibleNotePaneHeight<=canvas.ActualHeight+1 &&
            !Field<Rect>(canvas,"noteScrollThumb").IsEmpty,
            "Notes exceeding the available height must keep a usable scrolling track.");
        Require(Math.Abs(actions.Margin.Left - canvas.NotePaneWidth - 8)<.5,
            "When notes reach the bottom, the buttons move beside the pane.");
        remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(355);
        Require(map.Categories[tiles[1]]=="Hinweis" && !map.Notes.ContainsKey(tiles[1]),
            "Deleting the text leaves both the selected symbol and its category untouched.");
        RemoveMarker(tiles[1]);
        Pump(355);
        Require(Math.Abs(canvas.VisibleNotePaneHeight-one)<1,"Removing the remaining marker shrinks the panel to one note.");
        Require(actions.Margin.Left==8,"The buttons return to the left when the note pane shrinks.");
        select.Invoke(window,[map.Level,tiles[0]]);
        remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(map.Categories.ContainsKey(tiles[0]),"Deleting the last text must also keep its marker.");
        RemoveMarker(tiles[0]);
        Pump(75);
        if(SystemParameters.ClientAreaAnimation)
            Require(slide.X<-.5 && Field<DrawingVisual>(canvas,"notesVisual").ContentBounds.Height>0,
                "The old frame must remain visible as the final note slides out.");
        Pump(330);
        Require(canvas.VisibleNotePaneHeight==0 && Field<DrawingVisual>(canvas,"notesVisual").ContentBounds.IsEmpty,
            "The closing frame must be removed when the pane is empty.");
        foreach (var entry in savedNotes) map.Notes[entry.Key]=entry.Value;
        foreach (var entry in savedCategories) map.Categories[entry.Key]=entry.Value;
        canvas.SetDungeonFog(fogWasOn);
        select.Invoke(window,[map.Level,-1]);
        ((Border)window.FindName("FieldPanel")).Visibility=Visibility.Collapsed;
        Pump(410);

        void PlaceHint(int block)
        {
            var menu=window.BuildMarkerMenu(map.Level,block)!;
            var choices=(MenuItem)menu.Items[0];
            ((MenuItem)choices.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            select.Invoke(window,[map.Level,block]);
            Require(note.IsEnabled && map.Categories[block]=="Hinweis", "Setting an actual symbol enables its editor.");
        }

        void RemoveMarker(int block)
        {
            var menu=window.BuildMarkerMenu(map.Level,block)!;
            ((MenuItem)menu.Items[menu.Items.Count-1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Require(!map.Categories.ContainsKey(block) && !map.Notes.ContainsKey(block),
                "The separate symbol-removal action removes its marker.");
        }
    }

    private static IEnumerable<GeometryDrawing> GeometryDrawings(Drawing drawing) => drawing switch
    {
        GeometryDrawing geometry => new[] { geometry },
        DrawingGroup group => group.Children.SelectMany(GeometryDrawings),
        _ => Enumerable.Empty<GeometryDrawing>()
    };

    private static T Field<T>(MapCanvas map,string name) =>
        (T)typeof(MapCanvas).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(map)!;

    private static void Pump(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_,_) => { timer.Stop(); frame.Continue=false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void Save(FrameworkElement map,string output)
    {
        var bitmap = new RenderTargetBitmap((int)map.ActualWidth,(int)map.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(map);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(output);
        encoder.Save(stream);
    }

    private static T? FindWorkshopItem<T>(DependencyObject node,string id) where T : FrameworkElement
    {
        if (node is T element && AutomationProperties.GetAutomationId(element)==id) return element;
        for (int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
            if (FindWorkshopItem<T>(VisualTreeHelper.GetChild(node,i),id) is { } child) return child;
        return null;
    }

    private static byte[] MapPixels(FrameworkElement map)
    {
        var bitmap = new RenderTargetBitmap((int)map.ActualWidth,(int)map.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(map);
        int stride=bitmap.PixelWidth*4;
        var pixels=new byte[stride*bitmap.PixelHeight];
        bitmap.CopyPixels(pixels,stride,0);
        return pixels;
    }

    private static void Require(bool good,string message)
    {
        if (!good) throw new InvalidOperationException(message);
    }
}
