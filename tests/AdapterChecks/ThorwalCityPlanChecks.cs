#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class ThorwalCityPlanChecks
{
    private static void Need(bool condition,string error)
    {
        if(!condition)throw new InvalidOperationException(error);
    }

    internal static void Run(string output)
    {
        using var session=SchicksalsklingeDosLive.Connect();
        if(session is null || !session.TryRead(out var live) || live is not { Area:1, Dungeon:false })
            throw new InvalidOperationException("Run the original Blade of Destiny with an active party in Thorwal.");
        Directory.CreateDirectory(output);
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                byte[] tiles=new byte[16*16],visited=new byte[64];
                visited[4]=0x77;
                tiles[21]=0xa1;
                tiles[22]=0xb1;
                tiles[23]=0x24;
                tiles[24]=0xa4;
                byte[] places=[1,1,9,0,0,0, 1,2,4,0,0,0, 1,3,7,0,0,0, 1,4,4,0,0,0];
                // Native locations store y then x. Only x=1..3 here are explored.
                var frame=new SchicksalsklingeDosLive.Snapshot(1,16,1,1,DungeonFacing.North,false,tiles,visited,places);
                var synthetic=new LevelMap{Level=1,CustomWidth=16,CustomHeight=16}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
                SchicksalsklingeMap.Apply(synthetic,frame);
                Need(synthetic.Markers.GetValueOrDefault(17)=="Ma" && !synthetic.ThorwalBuildings!.ContainsKey(17)
                    && synthetic.ThorwalBuildings.Keys.Order().SequenceEqual(new[]{18,19}),
                    "Market became a roof, or a native building was lost or exposed through fog.");
                Need(synthetic.ThorwalTerrain.GetValueOrDefault(21)==ThorwalGround.Water &&
                    synthetic.ThorwalTerrain.GetValueOrDefault(22)==ThorwalGround.Grass &&
                    synthetic.ThorwalTerrain.GetValueOrDefault(23)==ThorwalGround.HouseBlock &&
                    !synthetic.ThorwalTerrain.ContainsKey(24) && !synthetic.Tiles.Contains(21) &&
                    !synthetic.Tiles.Contains(23) && synthetic.Tiles.Contains(22),
                    "Native terrain must remain fog-gated and non-walkable land/water cannot become editable floor.");
                var map=new LevelMap{Level=1,CustomWidth=live.Width,CustomHeight=16}.WithPersonalNotes(SchicksalsklingeDosLive.Profile);
                SchicksalsklingeMap.Apply(map,live);
                Need(MapCanvas.SupportsThorwalCityPlan(map) && map.ThorwalBuildings!.Count>0 &&
                    map.Markers.Values.Contains("Ma"),"The live party must have seen a market and a building.");
                string work=Path.Combine(output,"ui-check");
                Directory.CreateDirectory(work);
                foreach(bool english in new[]{false,true})
                {
                    var path=Path.Combine(work,english?"en.json":"de.json");
                    File.WriteAllText(path,english?"{\"EnglishUi\":true}":"{\"EnglishUi\":false}");
                    var main=new MainWindow(path,isolatedProfile:true,thorwalDebug:english);
                    try
                    {
                        var button=(Button)main.FindName("ThorwalPlanButton");
                        var canvas=(MapCanvas)main.FindName("Overview");
                        var debug=(Button)main.FindName("ThorwalDebugButton");
                        Need(debug.Visibility==Visibility.Collapsed,"Debug visible without Thorwal.");
                        Need(button.Visibility==Visibility.Collapsed,"City mode visible without a native town.");
                        main.ApplySchicksalsklingeFrame(live);
#if THORWAL_QA
                        bool showDebug=english;
#else
                        bool showDebug=false;
#endif
                        Need((debug.Visibility==Visibility.Visible)==showDebug,"Debug escaped or failed build/profile gating.");
                        Need(button.Visibility==Visibility.Visible && Equals(button.Content,english?"City plan":"Stadtplan")
                            && !canvas.ThorwalCityPlan,"Classic mode was not the default in Thorwal.");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Need(canvas.ThorwalCityPlan && Equals(button.Content,english?"Classic map":"Klassische Karte") &&
                            File.ReadAllText(path).Contains("\"ThorwalCityPlan\":true"),"City mode did not switch or persist.");
                        var city=canvas.Map!;
                        Need(canvas.UsesThorwalCityPlan(city) && city.Tiles.SetEquals(map.Tiles) &&
                            city.Markers.OrderBy(p=>p.Key).SequenceEqual(map.Markers.OrderBy(p=>p.Key)) &&
                            city.PreviewParty==live.Block,"Switch changed exploration, location anchors, or the party.");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Need(!canvas.UsesThorwalCityPlan(city),"Classic map could not be restored.");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                        var outside=live with { Area=2 };
                        main.ApplySchicksalsklingeFrame(outside);
                        Need(!canvas.UsesThorwalCityPlan(canvas.Map!) && button.Visibility==Visibility.Collapsed,
                            "Pilot leaked to another town.");
                        var dungeon=frame with { Area=1224, Dungeon=true, Locations=[] };
                        main.ApplySchicksalsklingeFrame(dungeon);
                        Need(!canvas.UsesThorwalCityPlan(canvas.Map!) && button.Visibility==Visibility.Collapsed &&
                            debug.Visibility==Visibility.Collapsed,"Pilot or debug mode leaked into a dungeon.");
                    }
                    finally { main.Close(); }
                }
                var render=new MapCanvas{Map=map,Party=live.Block,Facing=live.Facing,
                    DisableSoftwareBake=true,Theme=6};
                render.SetWallPattern(WallPattern.SandstoneRelief,true);
                render.SetFloorPattern(FloorPattern.SandstoneSlabs);
                void Save(string name,int width,int height,double scale)
                {
                    var size=new Size(width/scale,height/scale);
                    render.Measure(size);
                    render.Arrange(new Rect(size));
                    render.UpdateLayout();
                    render.InvalidateVisual();
                    var bitmap=new RenderTargetBitmap(width,height,96*scale,96*scale,PixelFormats.Pbgra32);
                    bitmap.Render(render);
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file=File.Create(Path.Combine(output,name+".png"));
                    png.Save(file);
                }
                Save("Thorwal-klassisch",1120,730,1);
                render.ThorwalCityPlan=true;
                Save("Thorwal-Stadtplan",1120,730,1);
                render.CenterTile(live.Block);
                render.ZoomAt(new Point(560,365),1);
                Save("Thorwal-Stadtplan-nah",1440,930,1.5);
#if THORWAL_QA
                var visitedBefore=live.Visited.ToArray();

                var full=ThorwalDebugWindow.FullMap(live);
                Need(full.Tiles.IsSupersetOf(map.Tiles) && full.Tiles.Count>map.Tiles.Count &&
                    full.ThorwalBuildings!.Count>map.ThorwalBuildings!.Count &&
                    visitedBefore.SequenceEqual(live.Visited) && full.Notes.Count==0,
                    "Debug map was incomplete or changed live exploration.");
                Need(MapCanvas.ThorwalMarketAnchors(full).Count==2 && full.ThorwalMarketSites.Count==15 &&
                    MapCanvas.ThorwalMarketAnchors(map).All(map.Tiles.Contains),
                    "The fifteen native market cells must render as two revealed market areas.");
                foreach(var (glyph,de,en) in new[]{("St","Schmied / Laden","Blacksmith / Shop"),("Te","Tempel","Temple"),
                    ("Zw","Alte Zwingfeste","Old Fortress"),("Ha","Hafen","Harbor")})
                {
                    var tile=full.Markers.First(p=>p.Value==glyph).Key;
                    Need(MapCanvas.BladeTownPlaceName(full,tile,false)==de && MapCanvas.BladeTownPlaceName(full,tile,true)==en,
                        $"Expected a bilingual pictogram for {glyph}.");
                }
                render.Map=full;
                render.Fit();
                render.Party=-1;
                Save("Thorwal-Gesamtkarte-Debug",1500,825,1);
                var broad=MapCanvas.ThorwalBroadGround(full);
                var partial=MapCanvas.ThorwalBroadGround(map);
                Need(broad.Count>0 && broad.IsSupersetOf(partial) &&
                    broad.All(p=>full.Tiles.Contains(p) && !full.Markers.ContainsKey(p) && !full.ThorwalBuildings!.ContainsKey(p)),
                    "Atlas open ground must be known, unmarked and independent from hidden tiles.");
                render.ThorwalAtlasPreview=true;
                Save("Thorwal-Atlas-Debug",1500,825,1);
                Need(full.ThorwalTerrain.Values.Contains(ThorwalGround.Water) &&
                    full.ThorwalTerrain.Values.Contains(ThorwalGround.HouseBlock) &&
                    map.ThorwalTerrain.All(p=>full.ThorwalTerrain.GetValueOrDefault(p.Key)==p.Value),
                    "Native terrain is missing or changed when debug fog was removed.");
                Console.WriteLine("Live Thorwal terrain: "+string.Join(", ",full.ThorwalTerrain.GroupBy(p=>p.Value)
                    .Select(g=>$"{g.Key}={g.Count()} (x {g.Min(p=>p.Key%live.Width)}–{g.Max(p=>p.Key%live.Width)}, y {g.Min(p=>p.Key/live.Width)}–{g.Max(p=>p.Key/live.Width)})")));
                Console.WriteLine("Atlas tint formerly covered: "+string.Join(", ",broad.GroupBy(p=>full.ThorwalTerrain.GetValueOrDefault(p))
                    .Select(g=>$"{g.Key}={g.Count()}")));
                render.ThorwalAtlasPaving=true;
                Save("Thorwal-Pflaster-Stadtplan",1500,825,1);
                Save("Thorwal-Pflaster-Stadtplan-4K",3840,2160,1.5);
                var edgeMap=new LevelMap{CustomWidth=3,CustomHeight=2};
                edgeMap.Tiles.UnionWith([0,1,3]);
                Need(MapCanvas.ThorwalAtlasEdgeMask(edgeMap,0)==9 &&
                    MapCanvas.ThorwalAtlasEdgeMask(edgeMap,1)==7 &&
                    MapCanvas.ThorwalAtlasEdgeMask(edgeMap,3)==14,
                    "Paved edge leaked across an explored neighbour or wrapped a row.");
                Console.WriteLine($"PASS Thorwal atlas: {broad.Count} tiles of broad open ground; no atlas tint on hidden tiles or landmarks.");
                Console.WriteLine($"PASS isolated full map: {full.Tiles.Count} native street/site tiles, {full.ThorwalBuildings!.Count} building sites, actual visited mask unchanged.");
#endif
                Console.WriteLine($"PASS Thorwal DE/EN, native fog and market layout: {map.Tiles.Count} explored tiles, {map.ThorwalBuildings!.Count} verified building sites, {map.Markers.Values.Count(v=>v=="Ma")} market stands; classic mode and dungeon isolation.");
            }
            catch(Exception e) { error=e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null)throw error;
    }
}
