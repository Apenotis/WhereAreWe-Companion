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
                VerifyDoorRebuild(false);
                VerifyDoorRebuild(true);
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
        Console.WriteLine("PASS Grimrock crystal rendering, world-cache party updates and live door animations in both games.");
    }

    private static void VerifyDoorRebuild(bool sequel)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var root = Path.Combine(Path.GetTempPath(), "Mapper-GrimrockDoor-" + Guid.NewGuid());
        var window = new MainWindow(Path.Combine(root, "prefs.json"));
        try
        {
            typeof(MainWindow).GetField("grimrockAutomatic", hidden)!.SetValue(window, true);
            typeof(MainWindow).GetField("imported", hidden)!.SetValue(window, new Dictionary<int, LevelMap>());
            var apply = typeof(MainWindow).GetMethod("ApplyGrimrockLive", hidden)!;
            var canvas = (MapCanvas)window.FindName("Overview");
            var toggle = (System.Windows.Controls.CheckBox)window.FindName("FixtureEffectsToggle");
            toggle.IsChecked = true;
            toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            int Pulses() => ((System.Collections.IDictionary)typeof(MapCanvas)
                .GetField("fixturePulses", hidden)!.GetValue(canvas)!).Count;
            LevelMap Frame(bool open, uint identity = 42, bool showOtherFace = true)
            {
                var cells = new byte[32 * 32 * sizeof(double)];
                uint explored = sequel ? Grimrock2Save.ExploredFlag : 1u << 21;
                void Cell(int block, uint flags) => System.Buffers.Binary.BinaryPrimitives
                    .WriteDoubleLittleEndian(cells.AsSpan(block * sizeof(double)), flags);
                Cell(130, explored | (sequel ? 0u : (1u << 26) | (open ? 0u : 1u << 7)));
                if (showOtherFace)
                    Cell(98, explored | (sequel ? 0u : 1u << 28));
                GrimrockSave.MapFeature[] features = sequel
                    ? [new(130, 0, DungeonTileFeature.None, DungeonWallFeature.None, Edge: open ? DungeonEdge.DoorOpen : DungeonEdge.Door)]
                    : [];
                apply.Invoke(window, [new GrimrockLive.Sample(1, 130, DungeonFacing.North, "Door QA", cells,
                    features, sequel, sequel ? (0, 0, 0) : null, identity)]);
                canvas.SetFixtureEffects(true, true);
                canvas.Measure(new Size(400, 320));
                canvas.Arrange(new Rect(0, 0, 400, 320));
                canvas.UpdateLayout();
                new RenderTargetBitmap(400, 320, 96, 96, PixelFormats.Pbgra32).Render(canvas);
                Need(canvas.DisplayTileSize >= 17, "Fixture test requires readable scale.");
                return canvas.Map!;
            }
            var closed = Frame(false);
            Need(Pulses() == 0 && closed.Edge(130, 0) == DungeonEdge.Door, "First observation does not animate.");
            if (!sequel) Need(closed.Edge(98, 2) == DungeonEdge.Door, "Closed face wins over stale open face.");
            var opened = Frame(true);
            Need(closed != opened && opened.Edge(130, 0) == DungeonEdge.DoorOpen && Pulses() == 1,
                "A live rebuild must animate the shared doorway exactly once.");
            Frame(false);
            Need(Pulses() == 1, "An immediate reverse should update, not duplicate, the pulse.");
            Frame(true, identity: 43);
            Need(Pulses() == 0, "A new native map with the same level number must not animate a reload.");
            Frame(false, identity: 43, showOtherFace: false);
            Need(Pulses() == 0, "A rewind that un-explores tiles must not animate.");
        }
        finally { window.Close(); }
    }

    private static void Need(bool condition,string error) { if (!condition) throw new InvalidOperationException(error); }
}
