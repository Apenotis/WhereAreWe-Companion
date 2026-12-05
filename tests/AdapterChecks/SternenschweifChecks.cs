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
        Cell(9,2,0x0f,false);Cell(13,2,0x17);
        if(!Decode(h,dm,df,out var dungeon)||dungeon?.Area!=Forge||dungeon.Block!=197)
            throw new InvalidOperationException("Forge identity, sight flags or party lost.");
        var forge=new LevelMap{Level=BingeForge,CustomWidth=20,CustomHeight=20};
        MainWindow.BuildSternenschweifMap(forge,dungeon);
        if(forge.Tiles.Contains(2*20+9)||forge.Tiles.Contains(8*20+17)||
           forge.SavedEdges.GetValueOrDefault((9*20+15)*4+3)!=DungeonEdge.DoorOpen||
           forge.SavedEdges.GetValueOrDefault((2*20+13)*4)!=DungeonEdge.Door||
           forge.SavedWalls.GetValueOrDefault((2*20+13)*4)!=DungeonWallFeature.Keyhole||
           forge.SavedWalls.GetValueOrDefault(197*4+1)!=DungeonWallFeature.Chest)
            throw new InvalidOperationException("Forge native geometry, chest or open/closed door mismatch.");
        Word(Party+34,0x0f10);
        if(!Decode(h,dm,df,out _))throw new InvalidOperationException("Previous area incorrectly changes current identity.");
        Word(Party+34,0x1063);
        if(Decode(h,dm,df,out _))throw new InvalidOperationException("Unknown 20x20 area mislabeled.");
        Console.WriteLine("PASS Sternenschweif forge layout, native fog and door/chest icons.");
        Console.WriteLine("PASS Sternenschweif compass (all four directions and signed east), invalid/area guards, native fog and temple.");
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
                Console.WriteLine($"PASS live doors {canvas.Map.SavedEdges.Count(d=>d.Value==DungeonEdge.DoorOpen)} open; chests {canvas.Map.SavedWalls.Count(d=>d.Value==DungeonWallFeature.Chest)}.");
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

