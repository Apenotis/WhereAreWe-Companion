#nullable enable
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class GrimrockSavedWindowChecks
{
    internal static void Run(string root, string report)
    {
        Exception? error=null;
        var thread=new Thread(() => {
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Grimrock-saves-qa-"+Guid.NewGuid(),"settings.json"));
            try
            {
                var show=typeof(MainWindow).GetMethod("ShowGrimrock",BindingFlags.Instance|BindingFlags.NonPublic)!;
                var canvas=(MapCanvas)window.FindName("Overview");
                var levels=(ComboBox)window.FindName("Levels");
                using var result=new StreamWriter(report);
                result.WriteLine("Game,Slot,Area,ArrowCell,Facing,ExploredTiles,MapCount,Result");
                int loaded=0,moved=0,charted=0;
                foreach(var name in new[]{"Legend of Grimrock","Legend of Grimrock 2"})
                foreach(var path in Directory.EnumerateFiles(Path.Combine(root,name),"*.sav").Order())
                {
                    var snap=GrimrockSave.Load(path);
                    var current=snap.Maps[snap.Level];
                    show.Invoke(window,[snap]);
                    levels.SelectedIndex=0;
                    if(canvas.Map?.Level!=snap.Level || canvas.Party!=current.PreviewParty ||
                       canvas.Facing!=current.PreviewFacing || !canvas.Map.Tiles.SetEquals(current.Tiles))
                        throw new InvalidOperationException("The view does not match the saved active map or party.");
                    if(current.Grimrock2)
                    {
                        var cells=new byte[current.Width*current.Height*sizeof(double)];
                        foreach(var tile in current.Tiles)
                            System.Buffers.Binary.BinaryPrimitives.WriteDoubleLittleEndian(cells.AsSpan(tile*sizeof(double)),Grimrock2Save.ExploredFlag);
                        var sample=new GrimrockLive.Sample(snap.Level,current.PreviewParty,current.PreviewFacing,
                            current.Title,cells,[],true,current.GrimrockRegion,1,1);
                        if(!MainWindow.MatchesGrimrockOneFrame(snap,sample) ||
                           MainWindow.MatchesGrimrockOneFrame(snap,sample with { Block=(sample.Block+1)%(current.Width*current.Height) }) ||
                           MainWindow.MatchesGrimrockOneFrame(snap,sample with { SecondGame=false }) ||
                           MainWindow.MatchesGrimrockOneFrame(snap,sample with { Region=(99,99,0) }))
                            throw new InvalidOperationException("Checkpoint matched the wrong live pose, edition or region.");
                        if(snap.Level==32 && !current.SavedWalls.Values.Contains(WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.PullChain))
                            throw new InvalidOperationException("The native cave save has no recognized pull chain.");
                    }
                    if(current.Grimrock2 && snap.Maps.GetValueOrDefault(Grimrock2Save.WorldMapLevel) is {} island &&
                        (island.Tiles.Count==0 || (current.GrimrockRegion is {Depth:>0} && island.PreviewParty>=0)))
                        throw new InvalidOperationException("Island overview must never show a cave party on land.");
                    if(snap.Maps.Count>1)
                    {
                        var entries=window.ImportedLibraryEntries();
                        var idx=snap.Maps.Keys.Order().ToList();
                        if(!entries.Select(e=>e.Level).Order().SequenceEqual(idx) || entries.Any(e=>!e.Explored))
                            throw new InvalidOperationException("The library must list exactly the explored native maps.");
                        int other=idx.First(k=>k!=snap.Level);
                        levels.SelectedIndex=idx.IndexOf(other)+1;
                        if(canvas.Map?.Level!=other || (other!=Grimrock2Save.WorldMapLevel && canvas.Party>=0))
                            throw new InvalidOperationException("The library preview did not open without the live party arrow.");
                        levels.SelectedIndex=0;
                        if(canvas.Map?.Level!=snap.Level || canvas.Party!=current.PreviewParty)
                            throw new InvalidOperationException("Switching back did not restore the active map and party.");
                        charted++;
                    }
                    result.WriteLine($"{name},{Path.GetFileName(path)},{snap.Level},{canvas.Party},{canvas.Facing},{current.Tiles.Count},{snap.Maps.Count},PASS");
                    loaded++;
                    if(canvas.Party>=0) moved++;
                }
                if(loaded<6 || moved!=loaded || charted==0)
                    throw new InvalidOperationException("Need saved parties, both games and real map switches.");
                Console.WriteLine($"PASS {loaded} real Grimrock I/II save copies show the correct arrow; {charted} include confirmed manual area switches.");
            }
            catch(Exception e){error=e;}
            finally {window.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if(error!=null) throw new InvalidOperationException("Grimrock saved window verification failed.",error);
    }
}

