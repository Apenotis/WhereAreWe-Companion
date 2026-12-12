#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GrimrockZoomChecks
{
    internal static void Run()
    {
        const int explored=1<<21;
        byte[] before=new byte[32*32*8], after=new byte[32*32*8];
        void Set(byte[] b,int i,double d) => BinaryPrimitives.WriteDoubleLittleEndian(b.AsSpan(i*8),d);
        Set(before,0,explored);
        Set(after,0,explored|2);
        Set(after,1,1u<<22);
        Need(GrimrockSave.SameVisibleGrid(before,after),"Invisible flags and unexplored cells must not invalidate the map.");
        Set(after,1,explored);
        Need(!GrimrockSave.SameVisibleGrid(before,after),"New exploration must invalidate the map.");
        Set(after,1,0); Set(after,0,explored|(1<<26));
        Need(!GrimrockSave.SameVisibleGrid(before,after),"A visible door change must invalidate the map.");
        Set(after,0,double.NaN);
        Need(!GrimrockSave.SameVisibleGrid(before,after),"Invalid data must not bypass validation.");
        Exception? error=null;
        var thread=new Thread(() => {
            try {
                string? save=Environment.GetEnvironmentVariable("MAPPER_GRIMROCK_READONLY_SAVE");
                if (!string.IsNullOrEmpty(save)) {
                    var snap=GrimrockSave.Load(save);
                    var biggest=snap.Maps.Values.OrderByDescending(x=>x.Tiles.Count).First();
                    Verify(biggest,"2026");
                }
                var large=new LevelMap{Level=1,Grimrock=true};
                large.Tiles.UnionWith(Enumerable.Range(0,32*32));
                Verify(large,"1024-tile map");
                VerifyStoneTileReuse();
            } catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null)throw new InvalidOperationException(error.Message,error);
    }
    private static void Verify(LevelMap map,string label)
    {
        bool wide = Environment.GetEnvironmentVariable("MAPPER_GRIMROCK_4K_RENDER") == "1";
        int width=wide ? 3840 : 1100, height=wide ? 2160 : 780;
        var cells=map.Tiles.Order().ToArray();
        Need(cells.Length>4,"Requires multiple explored tiles.");
        var canvas=new MapCanvas{Map=map,Party=cells[0],Facing=DungeonFacing.North};
        canvas.SetDungeonFog(true);
        void Layout(){
            canvas.Measure(new Size(width,height));
            canvas.Arrange(new Rect(0,0,width,height));
            canvas.UpdateLayout();
        }
        byte[] Pixels() {
            var raster=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            raster.Render(canvas);
            var pixel=new byte[width*height*4]; raster.CopyPixels(pixel,width*4,0); return pixel;
        }
        const BindingFlags field=BindingFlags.Instance|BindingFlags.NonPublic;
        var f=typeof(MapCanvas).GetField("worldScene",field)!;
        var zoom=typeof(MapCanvas).GetField("zoom",field)!;
        var party=cells[cells.Length/2];
        Layout();
        var original=Pixels();
        var scene=f.GetValue(canvas);
        Need(scene!=null,"Missing original world drawing.");
        var mouse=new Point(width*.618,height*.429);
        var partyVisual=(DrawingVisual)typeof(MapCanvas).GetField("worldParty",field)!.GetValue(canvas)!;
        var fog=(DrawingVisual)typeof(MapCanvas).GetField("fogVisual",field)!.GetValue(canvas)!;
        var floor=(DrawingVisual)typeof(MapCanvas).GetField("worldFloor",field)!.GetValue(canvas)!;
        foreach (int d in new[]{1,1,-1,1,-1,1,-1,1}) {
            canvas.ZoomAt(mouse,d);
            Need(ReferenceEquals(scene,f.GetValue(canvas)),"Mouse wheel must reuse the world scene during the burst.");
            Need(canvas.IsGrimrockZooming && !canvas.TryRefreshPartyMarker(party,DungeonFacing.East) &&
                canvas.Party==cells[0] && partyVisual.Transform is MatrixTransform &&
                fog.Opacity==1 && !fog.ContentBounds.IsEmpty && RenderOptions.GetBitmapScalingMode(floor)==BitmapScalingMode.LowQuality,
                "A wheel burst transforms existing layers and uses fast scaling while live updates pause.");
        }
        Need((double)zoom.GetValue(canvas)!>1 && !original.SequenceEqual(Pixels()),"Zoom and overlay must visibly update.");
        canvas.ZoomAt(mouse,1);
        canvas.ZoomAt(mouse,1); // 225%: some explored tiles are well outside the displayed region.
        var frame=new DispatcherFrame();
        var watchdog=new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval=TimeSpan.FromMilliseconds(250) };
        watchdog.Tick+=(_,_)=>{watchdog.Stop();frame.Continue=false;};
        watchdog.Start();
        Dispatcher.PushFrame(frame);
        Need(!canvas.IsGrimrockZooming,"The real idle timer must end the zoom gesture.");
        canvas.InvalidateArrange();
        Layout();
        _=Pixels();
        Need(!ReferenceEquals(scene,f.GetValue(canvas)),"Settled zoom must redraw at the final scale.");
        var finalScene=f.GetValue(canvas)!;
        var type=finalScene.GetType();
        var cached=(int[])type.GetProperty("Tiles")!.GetValue(finalScene)!;
        Need(cached.Length>0 && cached.Length<cells.Length,$"At close zoom only the viewport and its apron should be drawn: {label} {cached.Length}/{cells.Length}.");
        Need(!canvas.IsGrimrockZooming && fog.Opacity==1 &&
            RenderOptions.GetBitmapScalingMode(floor)!=BitmapScalingMode.LowQuality &&
            canvas.TryRefreshPartyMarker(party,DungeonFacing.East) &&
            canvas.Party==party,"Overlays and live updates must resume when zoom settles.");
        var oldCached=(int[])scene!.GetType().GetProperty("Tiles")!.GetValue(scene)!;
        int outside=cells.Last(x=>!cached.Contains(x));
        canvas.CenterTile(outside);
        canvas.InvalidateArrange();
        Layout();
        _=Pixels();
        var moved=f.GetValue(canvas)!;
        var recached=(int[])moved.GetType().GetProperty("Tiles")!.GetValue(moved)!;
        Need(recached.Contains(outside),"Panning to a previously omitted tile must draw it.");
        Console.WriteLine($"PASS {label} ({width}x{height}): at close zoom {cached.Length}/{cells.Length} tiles redrawn; fit cached {oldCached.Length}; moving outside coverage loaded the new region.");
    }
    private static void VerifyStoneTileReuse()
    {
        const BindingFlags field=BindingFlags.Instance|BindingFlags.NonPublic;
        var level=new LevelMap{Level=1,Grimrock=true};
        level.Tiles.UnionWith([0,2,32,33,34,64,65,66]);
        var canvas=new MapCanvas{Map=level,Theme=5};
        canvas.SetFloorPattern(FloorPattern.Limestone);
        void Render() {
            canvas.Measure(new Size(450,360));
            canvas.Arrange(new Rect(0,0,450,360));
            canvas.UpdateLayout();
            new RenderTargetBitmap(450,360,96,96,PixelFormats.Pbgra32).Render(canvas);
        }
        var caches=(System.Collections.IDictionary)typeof(MapCanvas).GetField("grimrockSlabs",field)!.GetValue(canvas)!;
        Render();
        int oldCount=caches.Count;
        Need(oldCount==8,"Initial drawing records exactly one slab per explored tile.");
        var keys=caches.Keys.Cast<object>().ToArray();
        var drawings=keys.Select(k=>caches[k]).ToArray();
        canvas.ZoomAt(new Point(230,150),1);
        canvas.CommitZoomPreview();
        canvas.InvalidateArrange();
        Render();
        Need(caches.Count==oldCount && keys.Select((k,i)=>ReferenceEquals(caches[k],drawings[i])).All(x=>x),
            "Changing scale must reuse the same detailed stone drawings.");
        level.Tiles.Add(1);
        canvas.InvalidateVisual();
        canvas.InvalidateArrange();
        Render();
        Need(caches.Count==oldCount+2 && keys.Select((k,i)=>ReferenceEquals(caches[k],drawings[i])).All(x=>x),
            "One new tile only creates its texture and the changed neighbor joint.");
        Console.WriteLine("PASS one newly explored tile regenerates only two stone textures; other textures are reused.");
    }

    private static void Need(bool condition,string error) { if(!condition)throw new InvalidOperationException(error); }
}
