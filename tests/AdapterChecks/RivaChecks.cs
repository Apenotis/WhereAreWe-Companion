#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.RivaDosLive;

internal static class RivaChecks
{
    internal static void Live(int expectedArea=0)
    {
        using(var dos=RivaDosLive.Connect())
        {
            if(dos==null || !dos.TryRead(out var current)||current==null)
                throw new InvalidOperationException("No live Riva map sample.");
            if(current.AreaId!=expectedArea)throw new InvalidOperationException($"Expected area {expectedArea}, got {current.AreaId}.");
            if(expectedArea==0)
            {
                var places=dos.Landmarks;
                var smith=places.Single(p=>p.Id==20);
                var tavern=places.Single(p=>p.Id==10);
                if(places.Length<20||!smith.Name.Contains("Burian Rodebrecht")||!tavern.Name.Contains(dos.IsEnglishEdition?"Prickear":"Spitzohr")||
                   Math.Abs(smith.Center.X-241.7)>.15||Math.Abs(smith.Center.Y-182.8)>.15)
                    throw new InvalidOperationException("Bad city building IDs, titles or world projection.");
                byte[] blind=new byte[PackedLength];
                if(places.Any(p=>RivaCityLandmarks.IsExplored(p,blind)))
                    throw new InvalidOperationException("Unexplored city leaked a name.");
                int x=(int)smith.Center.X,y=(int)smith.Center.Y;
                blind[y*Stride+x/4]=(byte)(1<<((x&3)*2));
                if(!RivaCityLandmarks.IsExplored(smith,blind)||RivaCityLandmarks.IsExplored(tavern,blind))
                    throw new InvalidOperationException("The city discovery filter used the wrong entrance.");
                Console.WriteLine($"PASS {places.Length} original names and matching 3D entrances; no hidden labels.");
                Console.WriteLine("Live visible: "+string.Join(", ",places.Where(p=>RivaCityLandmarks.IsExplored(p,current.Fog)).Select(p=>p.Name)));
            }
            if(expectedArea is 2 or 3) Console.WriteLine("LIVE sewer obstacles: "+string.Join(", ",dos.SecondSewerGates.Visible(current,true).Select(x=>x.Id+":"+x.Kind)));
            var art=dos.ArtworkFor(expectedArea) ?? throw new InvalidOperationException("Original artwork could not be decoded.");
            var mask=new byte[PackedLength];
            mask[12*Stride+3] = 2;
            var bitmap=new FormatConvertedBitmap(art.MaskedImage(mask),PixelFormats.Bgra32,null,0);
            byte[] pixels=new byte[6*4];
            bitmap.CopyPixels(new Int32Rect(36,36,6,1),pixels,6*4,0);
            if(pixels[3]!=255 || pixels[11]!=255 || pixels[15]!=0 || pixels[23]!=0)
                throw new InvalidOperationException("Artwork leaked into a hidden cell.");
            Console.WriteLine("PASS original city art decoded; neighboring fog stays fully transparent.");
            Console.WriteLine($"PASS live area {expectedArea} coords {current.X:F3},{current.Y:F3}, facing {-MainWindow.RivaBearing(current.Angle)*180/Math.PI:F1} native degrees.");
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Riva-Mapper-"+Guid.NewGuid(),"settings.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var canvas=(MapCanvas)window.FindName("Overview");
                var status=(System.Windows.Controls.TextBlock)window.FindName("Status");
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                var loop=new DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(18);
                var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(50)};
                DateTime? first=null;
                timer.Tick+=(_,_)=>{
                    if(canvas.Map?.NoteProfile==Profile) first??=DateTime.UtcNow;
                    else if(first.HasValue){loop.Continue=false;return;}
                    if(DateTime.UtcNow>=until || (first is { } start && DateTime.UtcNow-start>=TimeSpan.FromSeconds(4)))loop.Continue=false;
                };
                timer.Start();Dispatcher.PushFrame(loop);timer.Stop();
                if(canvas.Map?.NoteProfile!=Profile||canvas.Map.Width!=GridSize||canvas.Map.Level!=expectedArea+1||canvas.Map.Tiles.Count<5
                   ||canvas.Party<0||canvas.PreciseParty==null||canvas.PartyBearing==null||canvas.RivaArtwork==null||
                    ((FrameworkElement)window.FindName("MarkerToolsRail")).Visibility!=Visibility.Visible)
                    throw new InvalidOperationException("No stable Riva map: "+status.Text);
                var pose=canvas.PreciseParty.Value;
                var band=canvas.Map.Tiles.Count;
                RenderTargetBitmap Render()
                {
                    canvas.Measure(new Size(650,460));canvas.Arrange(new Rect(0,0,650,460));
                    var bitmap = new RenderTargetBitmap(650,460,96,96,PixelFormats.Pbgra32);
                    bitmap.Render(canvas);
                    return bitmap;
                }
                static void CheckArrow(RenderTargetBitmap bitmap)
                {
                    byte[] pixels = new byte[650 * 460 * 4];
                    bitmap.CopyPixels(pixels,650*4,0);
                    var colored=0;
                    for(int i=0;i<pixels.Length;i+=4)
                        if(pixels[i]==39&&pixels[i+1]==199&&pixels[i+2]==255&&pixels[i+3]==255)colored++;
                    if(colored<100)throw new InvalidOperationException($"Riva arrow lacks a readable solid fill: {colored} pixels.");

                }
                CheckArrow(Render());
                if(canvas.Party!=(int)pose.Y*GridSize+(int)pose.X)
                    throw new InvalidOperationException("Continuous pose and map cell diverged.");
                if(expectedArea==0 && canvas.RivaPlaces.Length==0 || (expectedArea is 1 or 13) && canvas.RivaPlaces.Length!=0 ||
                    expectedArea==14 && canvas.RivaPlaces.Any(p=>p.Kind is not ("stairs" or "door-open" or "door-shut")))
                    throw new InvalidOperationException("No explored landmark reached the WPF city canvas.");
                Console.WriteLine($"PASS WPF shows {canvas.RivaPlaces.Length} explored landmarks.");
                if(expectedArea is 2 or 3)
                    Console.WriteLine("WPF sewer obstacles: "+string.Join(", ",canvas.RivaPlaces.Select(x=>x.Id+":"+x.Kind)));
                Console.WriteLine($"PASS WPF auto {status.Text}: {band} visible cells, directional overlay, marker tools.");
                var area=MapArea(expectedArea)!;
                if(canvas.RivaArtwork.PixelWidth!=area.PixelWidth || canvas.RivaArtwork.PixelHeight!=area.PixelHeight ||
                   !status.Text.Contains(area.English) && !status.Text.Contains(area.German))
                    throw new InvalidOperationException("Wrong live area artwork or title.");
                var toggle=(System.Windows.Controls.CheckBox)window.FindName("RivaCompanionDungeonToggle");
                if(SupportsCompanionDungeonMap(expectedArea))
                {
                    if(toggle.Visibility!=Visibility.Visible || toggle.IsChecked==true)
                        throw new InvalidOperationException("The original dungeon artwork must remain the default.");
                    var native=canvas.RivaArtwork;
                    var liveMap=canvas.Map;
                    var tiles=liveMap.Tiles.ToHashSet();
                    var places=canvas.RivaPlaces.ToArray();
                    var bearing=canvas.PartyBearing;
                    byte[] Pixels(RenderTargetBitmap image)
                    {
                        byte[] result=new byte[650*460*4];
                        image.CopyPixels(result,650*4,0);
                        return result;
                    }
                    var source=Pixels(Render());
                    toggle.IsChecked=true;
                    toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    var schematic=Render();
                    CheckArrow(schematic);
                    if(!canvas.RivaSchematic || canvas.RivaArtwork!=null || !ReferenceEquals(liveMap,canvas.Map) ||
                       !tiles.SetEquals(canvas.Map.Tiles) || !places.SequenceEqual(canvas.RivaPlaces) ||
                       canvas.PreciseParty!=pose || canvas.PartyBearing!=bearing || source.SequenceEqual(Pixels(schematic)))
                        throw new InvalidOperationException("Switching map art must visibly redraw without changing the map, fog, landmarks or pose.");
                    toggle.IsChecked=false;
                    toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    if(canvas.RivaSchematic || !ReferenceEquals(canvas.RivaArtwork,native))
                        throw new InvalidOperationException("Original artwork did not return.");
                    Console.WriteLine("PASS WPF Riva live artwork toggle: visible redraw, original restored, native fog and overlays preserved.");
                }
                else if(toggle.Visibility!=Visibility.Collapsed)
                    throw new InvalidOperationException("Dungeon map toggle leaked into an outdoor area.");
                if(expectedArea!=0)return;
                var map=canvas.Map;
                var fit=canvas.DisplayTileSize;
                var mouse=new Point(325,230);
                canvas.ZoomAt(mouse,4);Render();
                var legacyLimit=fit*2.25;
                for(int i=0;i<30;i++){canvas.ZoomAt(mouse,1);Render();}
                // A small native-fog patch can already fit above the legacy relative limit. Ignore it when it exceeds the absolute cap.
                if((legacyLimit<48-.001 && canvas.DisplayTileSize<=legacyLimit) || Math.Abs(canvas.DisplayTileSize-48)>.001)
                    throw new InvalidOperationException($"Riva zoom capped early: {canvas.DisplayTileSize} vs legacy {legacyLimit}.");
                canvas.Fit();Render();
                canvas.FollowParty=true;CheckArrow(Render());
                if(canvas.DisplayTileSize<fit||canvas.DisplayTileSize<10)
                    throw new InvalidOperationException("Follow did not switch to a useful city scale.");
                canvas.ZoomAt(mouse,4);Render();
                if(canvas.DisplayTileSize<25)
                    throw new InvalidOperationException("Follow did not allow near zoom.");
                canvas.FollowParty=false;canvas.Fit();Render();
                Console.WriteLine("PASS gold Riva arrow rendered at both fit and follow scales.");
                Console.WriteLine($"PASS Riva zoom from {fit:F2} to 48 DIPs/cell, closer follow and wheel zoom.");

                var shifted=new Point(Math.Floor(pose.X)+(pose.X%1<0.5?0.8:0.2),pose.Y);
                if(!canvas.TryRefreshPartyMarker(canvas.Party,WhereAreWe.EyeOfTheBeholder.DungeonFacing.North,false,shifted,Math.PI/4)||
                   canvas.PreciseParty!=shifted||canvas.PartyBearing!=Math.PI/4||!ReferenceEquals(map,canvas.Map))
                    throw new InvalidOperationException("Sub-cell movement did not use the cached overlay.");
                Console.WriteLine("PASS WPF sub-cell move and rotation update the overlay in the same map.");
            }
            catch(Exception e){error=e;}
            finally{window.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Riva WPF live test failed.",error);
    }
}
