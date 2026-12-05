#nullable enable
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class GrimrockResponseChecks
{
    internal static void Run()
    {
        Exception? error=null;
        var thread=new Thread(() => {
            try {
                var stage=new MapCanvas{Party=1,Facing=DungeonFacing.North};
                var map=new LevelMap{Level=1,Grimrock=true};
                map.Tiles.UnionWith([0,1,2,33,34]);
                stage.Map=map;
                void Layout() {
                    stage.Measure(new Size(400,320));
                    stage.Arrange(new Rect(0,0,400,320));
                    stage.UpdateLayout();
                }
                Layout();
                byte[] Pixel() {
                    var raster=new RenderTargetBitmap(400,320,96,96,PixelFormats.Pbgra32);
                    raster.Render(stage);
                    var bytes=new byte[400*320*4];
                    raster.CopyPixels(bytes,400*4,0);
                    return bytes;
                }
                var blank=Pixel();
                Need(GrimrockSave.MarkerFor("healing_crystal")=="GrimrockCrystal" &&
                    GrimrockSave.MarkerFor("crystalPit1")==null,"Only known crystal entity types should be mapped.");
                map.Markers[64]="GrimrockCrystal";
                Need((MapCanvas.ObservedSymbols(map)&(1UL<<43))==0,"Unexplored crystal must not enter the legend.");
                map.Markers[2]=GrimrockSave.MarkerFor("healing_crystal")!;
                Need((MapCanvas.ObservedSymbols(map)&(1UL<<43))!=0,"Explored Grimrock 1 crystal enters the legend.");
                stage=new MapCanvas{Map=map,Party=1,Facing=DungeonFacing.North};
                Layout();
                var drawn=Pixel();
                Need(!blank.SequenceEqual(drawn),"Crystal changes rendered pixels.");
                var world=typeof(MapCanvas).GetField("worldScene",BindingFlags.Instance|BindingFlags.NonPublic)!;
                Need(world.GetValue(stage)!=null,"Test requires rendered tiles.");
                var source=world.GetValue(stage);
                Need(stage.TryRefreshPartyMarker(33,DungeonFacing.East),"A stable move should use the overlay fast path.");
                Need(stage.Party==33 && stage.Facing==DungeonFacing.East && ReferenceEquals(source,world.GetValue(stage)) && !drawn.SequenceEqual(Pixel()),
                    "Party position, direction and rendered pixels change without rebuilding the scene.");
                stage.FollowParty=true;
                stage.InvalidateVisual();
                Layout();
                _=Pixel();
                source=world.GetValue(stage);
                Need(stage.TryRefreshPartyMarker(34,DungeonFacing.South) && ReferenceEquals(source,world.GetValue(stage)),
                    "Following should reuse covered artwork.");
                map.Tiles.Add(35);
                Need(!stage.TryRefreshPartyMarker(35,DungeonFacing.West),"Discovering a tile must take the full render path.");
                string? save=Environment.GetEnvironmentVariable("MAPPER_GRIMROCK_READONLY_SAVE");
                if (!string.IsNullOrEmpty(save)) {
                    var actual=GrimrockSave.Load(save);
                    int crystals=actual.Maps.Values.Sum(x=>x.Markers.Values.Count(value=>value=="GrimrockCrystal"));
                    Need(crystals>0,"A real Grimrock 1 save must yield known crystal records.");
                    Console.WriteLine($"PASS real Grimrock 1 save: {crystals} crystal records parsed read-only.");
                }
            } catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error!=null) throw new InvalidOperationException(error.Message,error);
        Console.WriteLine("PASS Grimrock 1 crystal rendering, fog-of-war legend and world-cache party updates.");
    }
    private static void Need(bool condition,string error) { if (!condition) throw new InvalidOperationException(error); }
}
