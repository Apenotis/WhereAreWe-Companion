#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class ArkaniaLibraryChecks
{
    internal static void Run()
    {
        Exception? error=null;
        var thread=new Thread(()=>
        {
            try
            {
                static SchicksalsklingeDosLive.Snapshot Blade(int area,int x)
                {
                    var seen=new byte[64];seen[11*4]=8;
                    return new(area,16,x,11,DungeonFacing.East,true,new byte[256],seen,[]);
                }
                static SternenschweifDosLive.Snapshot Star(SternenschweifDosLive.Area area,int x)
                {
                    var seen=new byte[area.Width*area.Height];var map=new byte[seen.Length*2];
                    int p=area.Width+x;seen[p]=1;map[p*2]=3;
                    return new(x,1,null,map,seen,area);
                }
                static RivaDosLive.Snapshot Riva(int area,int x)
                {
                    var fog=new byte[RivaDosLive.PackedLength];var ground=new byte[fog.Length];
                    fog[RivaDosLive.Stride]=(byte)(1<<(2*x));ground[RivaDosLive.Stride]=0x55;
                    return new(x+0.5,1.5,0,fog,ground,area);
                }

                Check((w,i)=>w.ApplySchicksalsklingeFrame(i==0?Blade(1224,4):Blade(1225,5)),
                    (w,r)=>w.ApplyBladeNoteReceipt(r),1224,1225);
                Check((w,i)=>w.ApplySternenschweifFrame(i==0?Star(SternenschweifDosLive.Forge,1):Star(SternenschweifDosLive.Town,2)),
                    (w,r)=>w.ApplyStarNoteReceipt(r),SternenschweifDosLive.Forge.Id,SternenschweifDosLive.Town.Id);
                Check((w,i)=>w.ApplyRivaFrame(i==0?Riva(0,1):Riva(2,2)),
                    (w,r)=>w.ApplyRivaNoteReceipt(r),1,3);
                Console.WriteLine("PASS all three Nordland WPF library dialogs: DE/EN labels, explored areas only, no archived party, return to live, load isolation.");
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Nordland map-library WPF check failed.",error);
    }

    private static void Check(Action<MainWindow,int> sample, Action<MainWindow,RivaSaveObserver.Receipt> receipt, int a,int b)
    {
        var path=Path.Combine(Path.GetTempPath(),"Arkania-Library-"+Guid.NewGuid(),"settings.json");
        var w=new MainWindow(path){ShowActivated=false,ShowInTaskbar=false,Opacity=0};
        new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
        try
        {
            T Get<T>(string name) where T:class => (T)w.FindName(name);
            var view=Get<MapCanvas>("Overview");
            var current=Get<Button>("CurrentMapButton");
            var heading=Get<TextBlock>("MapHeading");
            var library=Get<Button>("LibraryButton");
            var ui=Get<ComboBox>("UiLanguagePicker");
            sample(w,0);
            var tiles=view.Map!.Tiles.ToHashSet();
            if(tiles.Count==0 || view.Party<0)throw new InvalidOperationException($"No initial live map {a}.");
            sample(w,1);
            if(view.Map?.Level!=b || view.Party<0 || view.Map.PreviewParty!=view.Party ||
               !w.ImportedLibraryEntries().Select(e=>e.Level).Order().SequenceEqual(new[]{a,b}.Order()))
                throw new InvalidOperationException($"Wrong live map or archive after {a} to {b}.");

            foreach(int language in new[]{0,1})
            {
                ui.SelectedIndex=language;
                var entry=w.ImportedLibraryEntries().Single(e=>e.Level==a);
                Exception? modalError=null;
                w.Dispatcher.InvokeAsync(()=>
                {
                    var dialog=w.OwnedWindows.OfType<MapLibraryWindow>().SingleOrDefault();
                    if(dialog==null){modalError=new InvalidOperationException("No library dialog.");return;}
                    try
                    {
                        var panel=(DockPanel)dialog.Content;
                        var rows=panel.Children.OfType<ListBox>().Single();
                        var pick=rows.Items.OfType<MapLibraryWindow.Entry>().Single(e=>e.Level==a);
                        var open=panel.Children.OfType<DockPanel>().Single().Children.OfType<Button>().Single();
                        rows.SelectedItem=pick;
                        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    catch(Exception ex){modalError=ex;dialog.Close();}
                },DispatcherPriority.ApplicationIdle);
                library.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(modalError!=null)throw modalError;
                if(view.Map?.Level!=a || !view.Map.Tiles.SetEquals(tiles) || heading.Text!=entry.Label ||
                   !Get<TextBlock>("Status").Text.StartsWith(language==0?"Kartenbibliothek":"Map library") ||
                   view.Party!=-1 || view.PreciseParty!=null || view.PartyBearing!=null || current.Visibility!=Visibility.Visible)
                    throw new InvalidOperationException($"Invalid archived display {a}/{language}: {heading.Text} level {view.Map?.Level} party {view.Party}.");
                current.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(view.Map?.Level!=b || view.Party<0 || current.Visibility!=Visibility.Collapsed)
                    throw new InvalidOperationException($"Return to live failed {b}/{language}.");
            }

            // Before reapplying a real game frame, save preserves the collection;
            // load (including one without a uniquely identifiable slot) drops it.
            receipt(w,new(RivaSaveObserver.Action.Saved,"probe"));
            sample(w,1);
            if(w.ImportedLibraryEntries().Length!=2)throw new InvalidOperationException("Saving lost the archive.");
            bool closedOnLoad=false;
            w.Dispatcher.InvokeAsync(()=>
            {
                receipt(w,new(RivaSaveObserver.Action.Unverified,null));
                sample(w,1);
                // Close on failure too so the modal test cannot hang.
                var staleDialog=w.OwnedWindows.OfType<MapLibraryWindow>().SingleOrDefault();
                closedOnLoad=staleDialog==null;
                staleDialog?.Close();
            },DispatcherPriority.ApplicationIdle);
            library.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(!closedOnLoad || w.ImportedLibraryEntries() is not [{Level:var only}] || only!=b || view.Map?.Level!=b || view.Party<0)
                throw new InvalidOperationException($"Previous run still visible after load into {b}.");
        }
        finally{w.Close();}
    }
}
