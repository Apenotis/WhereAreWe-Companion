#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.SternenschweifDosLive;

internal static class SternenschweifChecks
{
    internal static void Synthetic()
    {
        const int Base=0xb656, Party=0xc30f;
        byte[] h=new byte[HeaderLength],map=new byte[Width*Height*2],fog=new byte[64*Height];
        void Word(int addr,int v)=>BinaryPrimitives.WriteUInt16LittleEndian(h.AsSpan(addr-Base),(ushort)v);
        if(Decode(h,map,fog,out _))throw new InvalidOperationException("Menu snapshot accepted.");
        Word(Base,Width);Word(Base+2,Height);
        Word(0xc4c5,Party);Word(0xc4c7,0x268d);
        Word(0xb65e,8);Word(0xb660,0x474f);
        Word(0xbfa5,8);Word(0xbfa7,0x4e4c);
        Word(Party+28,3);Word(Party+32,1);Word(Party+38,15);Word(Party+42,8);
        int start=8*Width+15;
        map[start*2]=2;map[(start+1)*2]=145;map[(start+1)*2+1]=1;map[(start+2)*2]=3;
        fog[8*64+15]=129;fog[8*64+16]=1;
        if(Decode(h,map,fog,out _))throw new InvalidOperationException("A loaded map without a party was accepted.");
        Word(Party+2,0x4fff);
        if(!Decode(h,map,fog,out var frame) || frame is null || frame.Block!=start || frame.Facing!=DungeonFacing.East)
            throw new InvalidOperationException("Wrong Kvirasim coordinate or facing.");
        var level=new LevelMap{Level=1,CustomWidth=Width,CustomHeight=Height};
        MainWindow.BuildSternenschweifMap(level,frame);
        if(!level.Tiles.SetEquals(new[]{start,start+1})||level.MarkerAt(start+1)!="Te"||level.Tiles.Contains(start+2))
            throw new InvalidOperationException("Wrong native discovery, dimensions, or temple marker.");
        foreach(var (raw,direction) in new (int,DungeonFacing)[] {
            (0,DungeonFacing.South),(1,DungeonFacing.West),(2,DungeonFacing.North),
            (3,DungeonFacing.East),(255,DungeonFacing.East)})
        {
            Word(Party+28,raw);
            if(!Decode(h,map,fog,out var turn) || turn?.Facing!=direction || turn.Block!=start)
                throw new InvalidOperationException($"Wrong Sternenschweif compass for {raw}.");
        }
        Word(Party+28,7);
        if(!Decode(h,map,fog,out var idle) || idle is null || idle.Block!=start ||
           idle.Facing.HasValue || !idle.SameMap(frame))
            throw new InvalidOperationException("Known area without compass lost the map or showed a false arrow.");
        Word(Party+28,255);
        Word(Party+32,2);
        if(Decode(h,map,fog,out _))throw new InvalidOperationException("Incorrect dimensions accepted for Gashok.");
        Word(Base,20);Word(Base+2,20);
        Word(Party+32,0);Word(Party+34,0x0e10);
        Word(Party+38,17);Word(Party+42,9);
        byte[] dm=new byte[20*20*2],df=new byte[64*20];
        void Cell(int x,int y,byte code,bool seen=true)
        {
            dm[(y*20+x)*2]=code;
            df[y*64+x]=seen?(byte)1:(byte)0;
        }
        Cell(17,9,3);Cell(18,9,0x1b);Cell(17,8,11);
        Cell(15,9,0x33);Cell(14,9,4);Cell(16,9,5);
        Cell(9,2,0x0f,false);Cell(13,2,0x17);Cell(17,15,0x14);
        if(!Decode(h,dm,df,out var dungeon)||dungeon?.Area!=Forge||dungeon.Block!=197)
            throw new InvalidOperationException("Forge identity, sight flags or party lost.");
        var forge=new LevelMap{Level=BingeForge,CustomWidth=20,CustomHeight=20}.WithPersonalNotes(Profile);
        MainWindow.BuildSternenschweifMap(forge,dungeon);
        if(forge.Tiles.Contains(2*20+9)||forge.Tiles.Contains(8*20+17)||
           forge.SavedEdges.GetValueOrDefault((9*20+15)*4+3)!=DungeonEdge.DoorOpen||
           forge.SavedEdges.GetValueOrDefault((2*20+13)*4)!=DungeonEdge.Door||
           forge.SavedWalls.GetValueOrDefault((2*20+13)*4)!=DungeonWallFeature.StarForgeDoubleLock||
           forge.SavedWalls.GetValueOrDefault((15*20+17)*4)!=DungeonWallFeature.Keyhole ||
           forge.SavedWalls.GetValueOrDefault(197*4+1)!=DungeonWallFeature.Chest)
            throw new InvalidOperationException("Forge native geometry, chest or open/closed door mismatch.");
        // Preserve the actual, known double-key icon only while its native tile is visible.
        // Rebuilding the same level must discard stale lock geometry across reloads.
        int lockTile=2*20+13, lockEdge=lockTile*4;
        Cell(13,2,0x35);
        if(!Decode(h,dm,df,out var unlocked) || unlocked is null)
            throw new InvalidOperationException("Known opened forge door snapshot rejected.");
        MainWindow.BuildSternenschweifMap(forge,unlocked);
        if(forge.Edge(lockTile,0)!=DungeonEdge.DoorOpen || forge.Wall(lockTile,0)!=DungeonWallFeature.None ||
           SternenschweifForgeSymbols.ShowsDoubleLock(forge))
            throw new InvalidOperationException("Opened forge door retained a stale keyhole.");
        MainWindow.BuildSternenschweifMap(forge,dungeon);
        if(forge.Edge(lockTile,0)!=DungeonEdge.Door || forge.Wall(lockTile,0)!=DungeonWallFeature.StarForgeDoubleLock ||
           !SternenschweifForgeSymbols.ShowsDoubleLock(forge))
            throw new InvalidOperationException("Old forge snapshot did not restore its locked door.");
        Cell(13,2,0x17,false);
        if(!Decode(h,dm,df,out var concealed) || concealed is null)
            throw new InvalidOperationException("Forge snapshot with concealed door rejected.");
        MainWindow.BuildSternenschweifMap(forge,concealed);
        if(forge.Tiles.Contains(lockTile) || forge.SavedEdges.ContainsKey(lockEdge) || forge.SavedWalls.ContainsKey(lockEdge))
            throw new InvalidOperationException("Concealed forge door leaked after replacing snapshot.");
        var disk=new byte[804];disk[0]=disk[2]=20;
        var unchanged=dungeon.Map.ToArray();
        unchanged.CopyTo(disk,4);
        disk[4+2*lockTile]=0x35; disk[4+2*(15*20+17)]=0x34;
        disk[4+2*197]=0x55;
        if(SternenschweifForgeSymbols.MergeNativeDoorState(unchanged,disk) ||
            !unchanged.AsSpan().SequenceEqual(dungeon.Map))throw new InvalidOperationException("Stale scratch data rewrote the map.");
        disk[4+2*197]=dungeon.Map[2*197];
        if(!SternenschweifForgeSymbols.MergeNativeDoorState(unchanged,disk) ||
            unchanged[2*lockTile]!=0x35 || unchanged[2*(15*20+17)]!=0x34)
            throw new InvalidOperationException("Matching native scratch map did not supply the two opened doors.");
        Array.Copy(dungeon.Map,0,disk,4,800);
        if(!SternenschweifForgeSymbols.MergeNativeDoorState(unchanged,disk) ||
            !unchanged.AsSpan().SequenceEqual(dungeon.Map))
            throw new InvalidOperationException("Older native door states were not restored.");
        Console.WriteLine("PASS Binge double-key door reload: open state clears keyhole, old state restores it, native fog hides both.");
        Word(Party+34,0x0f10);
        if(!Decode(h,dm,df,out _))throw new InvalidOperationException("Previous area incorrectly changes current identity.");
        Word(Party+34,0x1063);
        if(Decode(h,dm,df,out _))throw new InvalidOperationException("Unknown 20x20 area mislabeled.");
        VerifiedStairs();
        LocalDoubleLockLegend();
        ForgeDoorSpans();
        Console.WriteLine("PASS Sternenschweif forge layout, native fog and door/chest icons.");
        Console.WriteLine("PASS Sternenschweif compass (all four directions and signed east), invalid/area guards, native fog and temple.");
    }

    private static void LocalDoubleLockLegend()
    {
        Exception? error=null;
        var thread=new Thread(()=>
        {
            MainWindow? w=null;
            try
            {
                w=new MainWindow(Path.Combine(Path.GetTempPath(),"Star-Local-Legend-"+Guid.NewGuid(),"settings.json"));
                var legend=(System.Windows.Controls.WrapPanel)w.FindName("Legend");
                var ui=(System.Windows.Controls.ComboBox)w.FindName("UiLanguagePicker");
                bool Has(string label)=>legend.Children.OfType<System.Windows.Controls.StackPanel>()
                    .SelectMany(row=>row.Children.OfType<System.Windows.Controls.TextBlock>()).Any(t=>t.Text==label);
                Snapshot Frame(Area area,byte state)
                {
                    var cells=new byte[area.Width*area.Height*2];var fog=new byte[cells.Length/2];
                    cells[(area.Width+1)*2]=3;fog[area.Width+1]=1;
                    cells[2*DoubleTile()]=state;fog[DoubleTile()]=1;
                    return new(1,1,null,cells,fog,area);
                }
                static int DoubleTile()=>SternenschweifForgeSymbols.DoubleLockTile;
                const string de="Schloss für Doppelbartschlüssel",en="Double-bearded key lock";
                w.ApplySternenschweifFrame(Frame(Forge,0x17));
                if(!Has(en))throw new InvalidOperationException("The locked forge has no English legend.");
                ui.SelectedIndex=0;
                if(!Has(de)||Has(en))throw new InvalidOperationException("The contextual symbol was not localized.");
                w.ApplySternenschweifFrame(Frame(Town,0x17));
                if(Has(de))throw new InvalidOperationException("The forge symbol leaked into the town's legend.");
                w.ApplySternenschweifFrame(Frame(Forge,0x35));
                if(Has(de))throw new InvalidOperationException("An open door kept its double-lock legend.");
                if(MapCanvas.MapSymbolKinds.Any(k=>k.De==de || k.En==en))
                    throw new InvalidOperationException("The common symbol workshop was extended by a game-specific glyph.");
            }
            catch(Exception e){error=e;}
            finally{w?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Star Trail contextual double-lock legend failed.",error);
        Console.WriteLine("PASS bilingual double-lock legend only on the current forge map; open door and shared workshop stay clear.");
    }

    private static void VerifiedStairs()
    {
        foreach(var (area,x,y,code,feature) in new (Area,int,int,byte,DungeonTileFeature)[]
        {
            (Forge,15,2,0x0e,DungeonTileFeature.StairsUp),
            (Dungeons.Single(a=>a.Id==1014),4,2,0x1b,DungeonTileFeature.StairsDown)
        })
        {
            int tile=y*area.Width+x;
            var map=new LevelMap{Level=area.Id,CustomWidth=area.Width,CustomHeight=area.Height};
            var pixels=new byte[area.Width*area.Height*2];
            var discovered=new byte[pixels.Length/2];
            var frame=new Snapshot(x,y+1,null,pixels,discovered,area);
            pixels[tile*2]=pixels[(tile+1)*2]=code;
            discovered[tile]=discovered[tile+1]=1;
            MainWindow.BuildSternenschweifMap(map,frame);
            if(map.SavedFloors.GetValueOrDefault(tile)!=feature || map.SavedFloors.Count!=1)
                throw new InvalidOperationException("Verified stair not shown or icon reused on a different tile.");
            discovered[tile]=0;
            MainWindow.BuildSternenschweifMap(map,frame);
            if(map.SavedFloors.Count!=0 || map.Tiles.Contains(tile))
                throw new InvalidOperationException("Hidden stairs were not removed.");
            discovered[tile]=1;pixels[tile*2]=1;
            MainWindow.BuildSternenschweifMap(map,frame);
            if(map.SavedFloors.Count!=0)
                throw new InvalidOperationException("Unconfirmed live symbol interpreted as a stair.");
        }
        Console.WriteLine("PASS both native Star Trail stairs, exact tile/shape, fog and no speculative reuse.");
    }

    private static void ForgeDoorSpans()
    {
        var plain=new LevelMap{Level=BingeForge,CustomWidth=20,CustomHeight=20};
        var forge=plain.WithPersonalNotes(Profile);
        (int X,int Y,int Side)[] doors=
        [
            (9,2,0),(14,4,3),(12,7,3),(16,8,0),(15,9,3),(17,15,0),(13,2,0)
        ];
        var boundaryKeys=new HashSet<int>();
        foreach(var (x,y,side) in doors)
        {
            int tile=y*20+x;
            Point a=side==0 ? new(100,50) : new(100,66);
            Point b=side==0 ? new(116,50) : new(100,50);
            var actual=SternenschweifForgeSymbols.DoorSpan(forge,tile,side,a,b);
            Vector offset=side==0 ? new(0,8) : new(8,0);
            if(actual!=(a+offset,b+offset) ||
               SternenschweifForgeSymbols.DoorSpan(plain,tile,side,a,b)!=(a,b) ||
               SternenschweifForgeSymbols.DoorSpan(forge,tile,(side+2)%4,a,b)!=(a,b))
                throw new InvalidOperationException($"Wrong native door inset at {x},{y},{side}.");
            int neighbour=side==0 ? tile-20 : tile-1;
            if(!boundaryKeys.Add(Math.Min(tile*4+side,neighbour*4+(side+2)%4)))
                throw new InvalidOperationException("Two Binge fixtures would share a single animation.");
        }
        Console.WriteLine("PASS seven centered Binge door bands, including the double-key door; separate animation keys.");
    }

    // Read-only observer for manually driven native test loads in one DOSBox.
    // Wait for a coherent map in two consecutive polls before logging an area.
    internal static void Watch(string log)
    {
        using var game=Connect()??throw new InvalidOperationException("No verified Sternenschweif process.");
        using var writer=new StreamWriter(log,append:false){AutoFlush=true};
        int prior=0, repeat=0;
        var seen=new HashSet<int>();
        var end=DateTime.UtcNow.AddMinutes(40);
        while(game.IsOpen && DateTime.UtcNow<end)
        {
            if(game.TryRead(out var s) && s!=null)
            {
                if(prior!=s.Area.Id){prior=s.Area.Id;repeat=0;}
                if(++repeat>=2 && seen.Add(s.Area.Id))
                {
                    var level=new LevelMap{Level=s.Area.Id,CustomWidth=s.Area.Width,CustomHeight=s.Area.Height};
                    MainWindow.BuildSternenschweifMap(level,s);
                    if(!level.Tiles.Contains(s.Block))throw new InvalidOperationException("Map omitted the party.");
                    writer.WriteLine($"PASS {s.Area.Id} {s.Area.Width}x{s.Area.Height} {s.X},{s.Y} {s.Facing} {level.Tiles.Count} {s.Area.English}");
                }
            }
            else {prior=0;repeat=0;}
            Thread.Sleep(150);
            if(seen.Count==Towns.Length+Dungeons.Length)break;
        }
    }

    internal static void Live(bool expectForge=false,Area? expected=null)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Star-Trail-Mapper-"+Guid.NewGuid(),"settings.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var canvas=(MapCanvas)window.FindName("Overview");
                var status=(System.Windows.Controls.TextBlock)window.FindName("Status");
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                var loop=new DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(15);
                var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(50)};
                DateTime? firstMap=null;
                timer.Tick+=(_,_)=>{
                    if(canvas.Map?.NoteProfile==Profile) firstMap??=DateTime.UtcNow;
                    else if(firstMap.HasValue){loop.Continue=false;return;}
                    if(DateTime.UtcNow>=until || (firstMap is { } first && DateTime.UtcNow-first>=TimeSpan.FromSeconds(4)))loop.Continue=false;
                };
                timer.Start(); Dispatcher.PushFrame(loop); timer.Stop();
                var area=expected??(expectForge?Forge:Town);
                if(canvas.Map?.NoteProfile!=Profile || canvas.Party<0 ||
                   !(status.Text.Contains(area.German)||status.Text.Contains(area.English)) ||
                   canvas.Map.Level!=area.Id ||canvas.Map.Width!=area.Width ||canvas.Map.Height!=area.Height ||
                   ((FrameworkElement)window.FindName("MarkerToolsRail")).Visibility!=Visibility.Visible)
                    throw new InvalidOperationException("No verified map for "+area.German+": "+status.Text);
                canvas.Measure(new Size(650,460)); canvas.Arrange(new Rect(0,0,650,460));
                new System.Windows.Media.Imaging.RenderTargetBitmap(650,460,96,96,System.Windows.Media.PixelFormats.Pbgra32).Render(canvas);
                Console.WriteLine($"PASS WPF auto {status.Text}: {canvas.Map.Tiles.Count} native explored tiles, party {(canvas.PartyDirectionUnknown ? "dot" : "arrow")}, marker rail visible.");
                if(expectForge && (!canvas.Map.SavedEdges.ContainsValue(DungeonEdge.DoorOpen) ||
                    !canvas.Map.SavedWalls.ContainsValue(DungeonWallFeature.Chest)))
                    throw new InvalidOperationException("BINGW visible door/chest events are missing.");
                if(expectForge)
                {
                    var doors=canvas.Map.SavedEdges.Where(edge=>edge.Value is DungeonEdge.Door or DungeonEdge.DoorOpen).ToArray();
                    var tiles=new HashSet<int>();
                    foreach(var door in doors)
                    {
                        int tile=door.Key/4, side=door.Key%4;
                        var a=side==0 ? new Point(0,0) : new Point(0,16);
                        var b=side==0 ? new Point(16,0) : new Point(0,0);
                        var (start,end)=SternenschweifForgeSymbols.DoorSpan(canvas.Map,tile,side,a,b);
                        if(side is not (0 or 3) || !canvas.Map.Tiles.Contains(tile) || !tiles.Add(tile) ||
                           (start.X+end.X)*.5!=8 || (start.Y+end.Y)*.5!=8)
                            throw new InvalidOperationException("Live forge door duplicated or not centered.");
                    }
                    Console.WriteLine($"PASS {tiles.Count} observed forge doors: one centered anchor per native door tile.");
                    if(tiles.Contains(15*20+17))
                        Console.WriteLine($"South door (17,15): {canvas.Map.Edge(15*20+17,0)}.");
                    if(tiles.Contains(SternenschweifForgeSymbols.DoubleLockTile))
                        Console.WriteLine($"Double-bearded-key door (13,2): {canvas.Map.Edge(SternenschweifForgeSymbols.DoubleLockTile,0)}.");
                }
                Console.WriteLine($"PASS live doors {canvas.Map.SavedEdges.Count(d=>d.Value==DungeonEdge.DoorOpen)} open; chests {canvas.Map.SavedWalls.Count(d=>d.Value==DungeonWallFeature.Chest)}.");
                var originalMap=canvas.Map;
                var originalParty=canvas.Party;
                canvas.Measure(new Size(2560,1440));
                canvas.Arrange(new Rect(0,0,2560,1440));
                canvas.CenterTile(originalParty);
                canvas.ZoomAt(new Point(1280,720),1);
                canvas.PanFrom(new Point(originalParty%originalMap.Width+.5,originalParty/originalMap.Width+.5),
                    new Vector(48,-22),36);
                canvas.UpdateLayout();
                var hires=new System.Windows.Media.Imaging.RenderTargetBitmap(3840,2160,144,144,
                    System.Windows.Media.PixelFormats.Pbgra32);
                hires.Render(canvas);
                if(canvas.Map!=originalMap || canvas.Party!=originalParty || originalMap.Tiles.Count==0)
                    throw new InvalidOperationException("4K fit, zoom or pan changed the active map or party.");
                canvas.Fit();
                Console.WriteLine("PASS this native area at 3840x2160/150% with zoom, pan and fit.");
                var mapBytes=new byte[Width*Height*2];
                var seen=new byte[Width*Height];
                for(int i=0;i<seen.Length;i++) { seen[i]=1;mapBytes[i*2]=2; }
                var frame=new Snapshot(Width/2,Height/2,null,mapBytes,seen);
                var party=(System.Windows.Media.DrawingVisual)typeof(MapCanvas)
                    .GetField("worldParty",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!
                    .GetValue(canvas)!;
                void CheckMarker(Snapshot sample, Type geometry)
                {
                    window.ApplySternenschweifFrame(sample);
                    canvas.Measure(new Size(650,460)); canvas.Arrange(new Rect(0,0,650,460));
                    canvas.UpdateLayout();
                    if(canvas.Party!=sample.Block || canvas.PartyDirectionUnknown!=(!sample.Facing.HasValue))
                        throw new InvalidOperationException("Party position or marker mode lost.");
                    var shapes=party.Drawing?.Children.OfType<System.Windows.Media.GeometryDrawing>();
                    if(shapes?.Any(d=>d.Geometry.GetType()==geometry)!=true)
                        throw new InvalidOperationException("Party did not render as "+geometry.Name);
                }
                CheckMarker(frame,typeof(System.Windows.Media.EllipseGeometry));
                CheckMarker(frame with { Facing=DungeonFacing.East },typeof(System.Windows.Media.StreamGeometry));
                CheckMarker(frame,typeof(System.Windows.Media.EllipseGeometry));
                Console.WriteLine("PASS WPF party dot/arrow/dot renders at the same party position.");
            }
            catch(Exception e){error=e;}
            finally{window.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Star Trail live test failed.",error);
    }
}

