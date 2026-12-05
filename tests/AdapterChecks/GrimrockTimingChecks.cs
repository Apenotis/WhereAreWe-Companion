#nullable enable
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GrimrockTimingChecks
{
    internal static void Run()
    {
        var path = Environment.GetEnvironmentVariable("MAPPER_GRIMROCK_READONLY_SAVE")
            ?? throw new InvalidOperationException("Set the save path.");
        var snap=GrimrockSave.Load(path);
        var map=snap.Maps.Values.OrderByDescending(x=>x.Tiles.Count).First();
        Exception? error=null;
        var thread=new Thread(() => {
            try {
                // Both modes exercise the same zoom sequence and settings on the same saved map.
                foreach (var size in new[]{new Size(1920,1080),new Size(3840,2160)})
                    foreach (var legacy in new[]{true,false,false,true})
                        Profile(map,size,legacy);
            } catch(Exception e){error=e;}
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error!=null) throw new InvalidOperationException(error.Message,error);
    }
    private static void Pump(int ms) {
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval=TimeSpan.FromMilliseconds(ms) };
        timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    private static void Profile(LevelMap map,Size size,bool legacy)
    {
        var measures=new ConcurrentBag<(string Name,double Ms)>();
        var stage=new MapCanvas{Map=map,Party=map.Tiles.First(),Facing=DungeonFacing.North,Theme=5,
            DisableSoftwareBake=true,UseLegacyLimestoneFloor=legacy,RenderTiming=(p,ms)=>measures.Add((p,ms))};
        stage.SetFloorPattern(FloorPattern.Limestone);
        void Arrange() { stage.Measure(size);stage.Arrange(new Rect(size));stage.UpdateLayout(); }
        Arrange();
        Pump(460);
        for(int i=0;i<5;i++){
            int d=i%2==0?1:-1;
            var center=new Point(size.Width*.60,size.Height*.47);
            stage.ZoomAt(center,d);
            stage.ZoomAt(center,d);
            Pump(185);
            Arrange();
            Pump(440);
        }
        foreach(var group in measures.GroupBy(x=>x.Name).OrderBy(g=>g.Key)){
            var xs=group.Select(x=>x.Ms).Order().ToArray();
            Console.WriteLine($"{size.Width}x{size.Height} legacy={legacy} nTiles={map.Tiles.Count} {group.Key}: n={xs.Length} median={xs[xs.Length/2]:F2} max={xs[^1]:F2} ms");
        }
        if (!measures.Any(x=>x.Name=="draw") || !measures.Any(x=>x.Name=="wheel") ||
            measures.Any(x=>x.Name=="bitmap"))
            throw new InvalidOperationException("Timing run did not exercise expected work.");
        stage.Map=null;stage.InvalidateVisual();Arrange();
        Pump(160);
    }
}
