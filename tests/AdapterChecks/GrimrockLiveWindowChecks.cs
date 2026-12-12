#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class GrimrockLiveWindowChecks
{
    internal static void Run(string path,bool underkeep=false,bool verifyMenus=false,bool secondGame=true)
    {
        Exception? error=null;
        var thread=new Thread(() => {
            var w=new MainWindow(Path.Combine(Path.GetTempPath(),"Grimrock2-live-qa-"+Guid.NewGuid(),"settings.json"));
            try {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var c=(MapCanvas)w.FindName("Overview");
                c.FollowParty=true;
                var live=typeof(MainWindow).GetField("grimrockLive",BindingFlags.Instance|BindingFlags.NonPublic)!;
                using var log=new StreamWriter(path){AutoFlush=true};
                log.WriteLine(underkeep ? "Area,X,Y,Facing,FloorCount,FloorHash,BoundProfile,HasTestNote" : "Map,Tile,Facing,LiveMap,LiveTile,LiveFacing,Visible,Title,PartyIdentity,MapIdentity,Doors");
                var under=typeof(MainWindow).GetField("underkeepPosition",BindingFlags.Instance|BindingFlags.NonPublic)!;
                var end=DateTime.UtcNow.AddSeconds(verifyMenus ? 22 : underkeep ? 180 : 480);
                string? verifiedTowerNote = null;
                string last="";
                var frame=new DispatcherFrame();
                var timer=new DispatcherTimer(){Interval=TimeSpan.FromMilliseconds(100)};
                timer.Tick+=(_,_)=>{
                                        if(DateTime.UtcNow>=end)
                    {
                        if(verifyMenus) error=new InvalidOperationException("No live Underkeep map to verify.");
                        frame.Continue=false;
                        return;
                    }
                    if(underkeep) {
                        if(under.GetValue(w) is not UnderkeepLive.Sample u || c.Map is not {Underkeep:true} m || m.UnderkeepLevelName!=u.LevelName || c.Party<0) return;
                        if (verifyMenus)
                        {
                            try
                            {
                                var more=(System.Windows.Controls.Button)w.FindName("MoreToolbarButton");
                                var options=(FrameworkElement)w.FindName("GameOptionsButton");
                                var panel=(System.Windows.Controls.Border)w.FindName("MoreToolbarPanel");
                                var language=(System.Windows.Controls.ComboBox)w.FindName("UiLanguagePicker");
                                var library=(System.Windows.Controls.Button)w.FindName("LibraryButton");
                                more.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                                foreach(int locale in new[] {0,1})
                                {
                                    language.SelectedIndex=locale;
                                    if(c.Map?.Underkeep!=true || options.Visibility!=Visibility.Visible ||
                                        panel.Visibility!=Visibility.Visible ||
                                        !Equals(library.Content,locale==0 ? "Kartenbibliothek" : "Map library"))
                                        throw new InvalidOperationException("Unexpected Underkeep map controls.");
                                    var foreign=((System.Windows.Controls.WrapPanel)panel.Child).Children
                                        .OfType<System.Windows.Controls.Button>().Where(b=>b.Visibility==Visibility.Visible)
                                        .Any(b=>b.Name is not ("HelpButton" or "LayoutButton" or "NotesButton" or "PinButton" or "MapperInfoButton" or "MapperUpdateButton"));
                                    if(foreign) throw new InvalidOperationException("A foreign game-specific button leaked into live Underkeep.");
                                }
                                log.WriteLine("PASS live Underkeep: own game options and general controls in German and English.");
                            }
                            catch(Exception failure) { error=failure; }
                            frame.Continue=false;
                            return;
                        }
                        if (m.NoteProfile is { } profile && profile.StartsWith("Underkeep@",StringComparison.Ordinal) && c.Party>=0)
                        {
                            const string qaNote="isolated underkeep QA";
                            string noteKey=$"{m.UnderkeepLevelName}:{u.X},{u.Y}";
                            if(m.UnderkeepLevelName=="Tower_Level5" && u.X==3 && u.Y==0)
                            {
                                if(verifiedTowerNote==null)
                                {
                                    var store=(MainWindow.Exploration)typeof(MainWindow).GetMethod("NoteStore",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(w,[m])!;
                                    store.Notes[noteKey]=qaNote;m.Notes[c.Party]=qaNote;verifiedTowerNote=profile;
                                    log.WriteLine("CHECK note created on Tower_Level5");
                                }

                            }

                        }
                        string tiles=string.Join(";",m.Tiles.Select(t=>(X:m.OriginX+t%m.Width,Y:m.OriginY+t/m.Width)).OrderBy(t=>t.X).ThenBy(t=>t.Y));
                        string state=$"{m.UnderkeepLevelName},{u.X},{u.Y},{c.Facing},{m.Tiles.Count},{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(tiles)))},{m.NoteProfile?.Substring(0,Math.Min(18,m.NoteProfile.Length))},{m.Notes.Values.Contains("isolated underkeep QA")}";
                        if(state!=last){log.WriteLine(state);last=state;} return;
                    }
                    if(live.GetValue(w) is not GrimrockLive.Sample a || a.SecondGame!=secondGame || c.Map is null) return;
                    string row=$"{c.Map.Level},{c.Party},{c.Facing},{a.Level},{a.Block},{a.Facing},{c.Map.Tiles.Contains(c.Party)},{a.Title},{a.PartyIdentity:X},{a.MapIdentity:X},{c.Map.SavedEdges.GetValueOrDefault(130*4)}";
                    if(row!=last){log.WriteLine(row);last=row;}
                };
                w.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start(); Dispatcher.PushFrame(frame);timer.Stop();
            } catch(Exception e){error=e;} finally{w.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null) throw new InvalidOperationException("Grimrock native live watch failed",error);
    }
}
