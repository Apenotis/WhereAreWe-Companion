#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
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
                var swing=typeof(MapCanvas).GetMethod("DrawSwingingDoorSprite",BindingFlags.NonPublic|BindingFlags.Instance)!;
                foreach (double opening in new[]{.1,.4,.7,.95,1})
                {
                    var single=new DrawingVisual();
                    using(var dc=single.RenderOpen())
                        swing.Invoke(map,[dc,new Point(20,40),new Point(20+map.DisplayTileSize,40),opening,1d]);
                    Require(SpriteDraws(single.Drawing)==1,
                        $"A door frame must contain one sprite, never an open marker under the swinging leaf ({opening}).");
                }
                if(SystemParameters.ClientAreaAnimation)
                {
                    fixturePreview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(135);
                    Require(!effects.ContentBounds.IsEmpty && SpriteDraws(effects.Drawing)>=2,
                        "The demo visibly draws actual fixture artwork, not just a pulse.");
                    var pose=effects.Drawing.Bounds;
                    Pump(190);
                    Require(effects.Drawing.Bounds!=pose,"The door or lever sprite changes its pose over time.");
                    Save(map,Path.Combine(Path.GetDirectoryName(output)!,"Fixture-Motion.png"));
                    Pump(1010);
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
                var track=(Grid)workshopHost.Children[1];
                var drawer=(Border)track.Children[0];
                Require(track.ClipToBounds,"The workshop should remain clipped to its track beside the toolbox button.");
                if(SystemParameters.ClientAreaAnimation)
                    Require(drawer.Opacity==1 && drawer.RenderTransform.Value.OffsetX==drawer.Width,
                        "The initial drawer should be entirely behind the edge of its own track.");
                Pump(700);
                for(int wait=0;wait<6 && Math.Abs(drawer.RenderTransform.Value.OffsetX)>.01;wait++) Pump(100);
                Require(drawer.Opacity==1 && Math.Abs(drawer.RenderTransform.Value.OffsetX)<.01 && Math.Abs(map.ActualWidth-mapWidth)<.1,
                    $"The open drawer must settle without resizing the map: x {drawer.RenderTransform.Value.OffsetX}, map {mapWidth} to {map.ActualWidth}.");
                var drawerLayout=(DockPanel)drawer.Child;
                var workshopLayout=(DockPanel)drawerLayout.Children[1];
                var workshopScroll=workshopLayout.Children.OfType<ScrollViewer>().Single();
                window.Width=1380;
                window.Height=1420;
                Pump(170);
                var tallHeight=drawer.ActualHeight;
                Require(tallHeight<drawer.MaxHeight-24
                    && Math.Abs(workshopScroll.ViewportHeight-workshopScroll.ExtentHeight)<3,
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
                Pump(740);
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

    private static int SpriteDraws(Drawing drawing) => drawing switch
    {
        ImageDrawing => 1,
        DrawingGroup group => group.Children.Sum(SpriteDraws),
        _ => 0
    };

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
            notesVisual.Clip == shape && shape.FillContains(new Point(18,10)) &&
            !shape.FillContains(new Point(18,one+20)),
            "The note background is visible behind its header and stops at the animated content edge.");
        select.Invoke(window,[map.Level,tiles[1]]);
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
        Require(Math.Abs(canvas.VisibleNotePaneHeight-one)<1,"Deleting a note should shrink the panel to the remaining text.");
        Require(actions.Margin.Left==8,"The buttons return to the left when the note pane shrinks.");
        select.Invoke(window,[map.Level,tiles[0]]);
        remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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

    private static void Require(bool good,string message)
    {
        if (!good) throw new InvalidOperationException(message);
    }
}
