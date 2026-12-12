
#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.RivaDosLive;

internal static class RivaDirectoryChecks
{
    internal static void Run(string archive)
    {
        static void Check(bool f,string why){if(!f)throw new InvalidOperationException(why);}
        var points=RivaCityLandmarks.Load(archive);
        Console.WriteLine(string.Join(" | ",points.Select(p=>$"{p.Id} {p.Name}")));
        Check(points.Length>=20,"Missing original city records");
        var selected=points.Single(p=>p.Name.Contains("Burian"));
        Check(RivaCityDirectory.Filter(points,[],false,null,"",false).Length==0,"Default leaked location");
        Check(RivaCityDirectory.Filter(points,[selected.Id],false,"smith","rodebrecht",false).Single()==selected,"Search/filter");
        Check(RivaCityDirectory.Filter(points,[],true,"smith","Smithy",true).Contains(selected),"English lookup or opt-in");
        var symbols=RivaCryptSymbols.Load(archive);
        Check(symbols.Doors.Length==7&&symbols.Exit.HasValue,"Expected seven real crypt doors and exit geometry");
        Check(symbols.Exit is { } stairs && Math.Abs(stairs.X-47.48)<.1 && Math.Abs(stairs.Y-20.46)<.1,
            "The crypt exit must use native trigger 0101, not the bookcase-room event 0702.");

        var frame=new Snapshot(50,20,0,new byte[PackedLength],new byte[PackedLength],14);
        static void Set(byte[] data,int x,int y,int value)
        {
            int k=y*Stride+x/4,shift=(x&3)*2;
            data[k]=(byte)((data[k]&~(3<<shift))|(value<<shift));
        }
        var allDoorCenters=new HashSet<Point>();
        foreach(var door in symbols.Doors)
        {
            foreach(var c in door.Cells)Set(frame.Terrain,c.X,c.Y,c.Closed);
            Check(symbols.Visible(frame,false).Length==0,"Undiscovered door was shown");
            var first=door.Cells[0];
            Set(frame.Fog,first.X,first.Y,1);
            var shut=symbols.Visible(frame,false).Single();
            var center=new Point((door.Cells.Min(c=>c.X)+door.Cells.Max(c=>c.X)+1)*.5,
                (door.Cells.Min(c=>c.Y)+door.Cells.Max(c=>c.Y)+1)*.5);
            Check(shut.Kind=="door-shut" && shut.Id==door.Id && shut.Center==center && allDoorCenters.Add(center),
                "Closed door must show exactly one glyph at its unique doorway center");
            foreach(var c in door.Cells)Set(frame.Terrain,c.X,c.Y,c.Open);
            foreach(var c in door.Cells)Set(frame.Fog,c.X,c.Y,1);
            var openDoor=symbols.Visible(frame,true).Single();
            Check(openDoor.Kind=="door-open" && openDoor.Id==door.Id && openDoor.Center==shut.Center,
                "Revealing the whole door or opening it must not duplicate or move the glyph");
            Set(frame.Terrain,first.X,first.Y,2);
            Check(symbols.Visible(frame,false).Length==0,"Unknown door state was shown");
            foreach(var c in door.Cells)Set(frame.Fog,c.X,c.Y,0);
        }
        Console.WriteLine("PASS seven distinct Riva crypt doors stay centered across visibility, language and state.");
        var exit=symbols.Exit!.Value;
        Set(frame.Fog,(int)exit.X,(int)exit.Y,1);
        Check(symbols.Visible(frame,false).Single().Kind=="stairs","Exit symbol");
        Check(symbols.Visible(frame with {AreaId=13},false).Length==0,"Crypt point leaked into another area");
        if(RivaDosLive.Connect() is {} game)
        {
            using(game)
                if(game.TryRead(out var live)&&live!=null)
                    Console.WriteLine($"LIVE area {live.AreaId}: "+string.Join(", ",symbols.Visible(live,false).Select(p=>$"{p.Id}:{p.Name}@{p.Center.X:F2},{p.Center.Y:F2}")));
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                Rect FineCell(int i)=>new(i%5*10,i/5*10,10,10);
                var corridor=MapCanvas.RivaCorridorShape(5,[1,2,6,7,9],FineCell);
                Check(corridor.FillContains(new Point(20,5)) && corridor.FillContains(new Point(15,10)) &&
                    !corridor.FillContains(new Point(35,15)) && corridor.FillContains(new Point(45,15)),
                    "Schematic must join explored cells without connecting separate corridors or exposing fog.");
                Check(!SupportsCompanionDungeonMap(0) && !SupportsCompanionDungeonMap(13) &&
                    SupportsCompanionDungeonMap(3) && SupportsCompanionDungeonMap(14),
                    "Schematic preference must be limited to dungeons.");
                RivaCityLandmarks.Place? clicked=null;
                var other=points.Single(p=>p.Id==10);
                var map=new LevelMap{Level=City,CustomWidth=GridSize,CustomHeight=GridSize}.WithPersonalNotes(Profile,Title);
                foreach(var place in new[]{selected,other})
                    for(int y=(int)place.Center.Y-16;y<place.Center.Y+16;y++)
                        for(int x=(int)place.Center.X-16;x<place.Center.X+16;x++)
                            map.Tiles.Add(y*GridSize+x);
                var canvas=new MapCanvas{Map=map,RivaPlaces=[selected,other]};
                Check(canvas.RivaObstacleLegend().Length==0,"City locations were all added to the symbol list.");
                var closed=new RivaCityLandmarks.Place(8011,"Closed portcullis","gate-shut",default,default);
                var open=new RivaCityLandmarks.Place(8011,"Open portcullis","gate-open",default,default);
                var underground=new LevelMap{Level=4,CustomWidth=256,CustomHeight=256}.WithPersonalNotes(Profile,Title);
                canvas.Map=underground;
                canvas.RivaPlaces=[closed,closed];
                Check(canvas.RivaObstacleLegend() is [("gate-shut","Closed portcullis")],"Gate legend is missing or duplicated.");
                var legend=new WrapPanel();
                canvas.PopulateLegend(legend,0);
                Check(legend.Children.OfType<StackPanel>().SelectMany(row=>row.Children.OfType<TextBlock>())
                    .Any(t=>t.Text=="Closed portcullis"),"The closed gate was not rendered in the actual legend.");
                canvas.RivaPlaces=[open];
                Check(canvas.RivaObstacleLegend() is [("gate-open","Open portcullis")],"Open gate kept the old legend label.");
                canvas.Map=new LevelMap{Level=1};
                Check(canvas.RivaObstacleLegend().Length==0,"Riva glyph leaked into an unrelated map.");
                double overview=MapCanvas.RivaObstacleBadgeWidth(1.4,1),zoom=MapCanvas.RivaObstacleBadgeWidth(48,1);
                Check(overview is >=10 and <=12 && zoom is >=17 and <=20 &&
                    MapCanvas.RivaObstacleBadgeWidth(24,.5)<MapCanvas.RivaObstacleBadgeWidth(24,1) &&
                    MapCanvas.RivaObstacleBadgeWidth(24,2)>MapCanvas.RivaObstacleBadgeWidth(24,1) &&
                    MapCanvas.RivaObstacleBadgeWidth(48,4)==24,"Riva glyph needs readable, bounded zoom and scale behavior.");
                (int Width,byte[] Pixels) RenderGate(string kind,double badgeWidth,int dpi)
                {
                    var v=new DrawingVisual();
                    using(var dc=v.RenderOpen())canvas.DrawRivaObstacleGlyph(dc,new Point(32,32),kind,badgeWidth);
                    int n=64*dpi/96;
                    var bitmap=new RenderTargetBitmap(n,n,dpi,dpi,PixelFormats.Pbgra32);
                    bitmap.Render(v);
                    byte[] pixels=new byte[n*n*4];bitmap.CopyPixels(pixels,n*4,0);
                    var lit=Enumerable.Range(0,n).Where(px=>Enumerable.Range(0,n)
                        .Any(py=>pixels[(py*n+px)*4+3]>100)).ToArray();
                    return (lit[^1]-lit[0]+1,pixels);
                }
                var overviewGlyph=RenderGate("gate-shut",overview,96);
                var zoomGlyph=RenderGate("gate-shut",zoom,96);
                var scaledGlyph=RenderGate("gate-shut",overview,192);
                var openGlyph=RenderGate("gate-open",overview,96);
                Check(overviewGlyph.Width is >=10 and <=14 && zoomGlyph.Width is >=18 and <=22 &&
                    Math.Abs(scaledGlyph.Width-2*overviewGlyph.Width)<=3 &&
                    !openGlyph.Pixels.SequenceEqual(overviewGlyph.Pixels),"Rendered glyphs have incorrect size, DPI or state.");
                Console.WriteLine($"PASS Riva glyph width: {overviewGlyph.Width}px overview, {zoomGlyph.Width}px detail, {scaledGlyph.Width}px at 200%; open/closed differ.");
                canvas.Map=map;canvas.RivaPlaces=[selected,other];
                const int width=650,height=460;
                int TargetInk()
                {
                    canvas.Measure(new Size(width,height));
                    canvas.Arrange(new Rect(0,0,width,height));
                    var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                    image.Render(canvas);
                    byte[] pixels=new byte[width*height*4];
                    image.CopyPixels(pixels,width*4,0);
                    int ink=0;
                    for(int y=height/2-70;y<=height/2+12;y++)
                        for(int x=width/2-140;x<=width/2+140;x++)
                        {
                            int i=(y*width+x)*4;
                            if(pixels[i]==254&&pixels[i+1]==235&&pixels[i+2]==82&&pixels[i+3]==255)ink++;
                        }
                    return ink;
                }
                Check(TargetInk()==0,"No point selected yet");
                var window=new RivaCityDirectory(false,points,p=>{clicked=p;canvas.HighlightRivaPlace(p);});
                Check(window.RowCount==0,"Default directory listed hidden names");
                window.SetExplored([selected]);
                Check(window.RowCount==1,"Discovered place not listed");
                var layout=(DockPanel)window.Content;
                var entries=(StackPanel)((ScrollViewer)layout.Children[1]).Content;
                ((Button)entries.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(clicked==selected,"City directory button failed");
                Check(TargetInk()>160,"Selection pin and name did not appear at the map center");
                canvas.ZoomAt(new Point(width/2,height/2),1);
                Check(TargetInk()>160,"Zoom lost the selected pin or title");
                canvas.HighlightRivaPlace(other);
                Check(TargetInk()>160,"Replacement selection was not shown");
                canvas.RivaPlaces=[selected];
                canvas.InvalidateVisual();
                Check(TargetInk()==0,"Unlisted place retained highlight");
                var top=(StackPanel)layout.Children[0];
                var all=top.Children.OfType<CheckBox>().Single();
                all.IsChecked=true;
                Check(window.RowCount==points.Length&&entries.Children.OfType<Button>().Count()==1,"Hidden entries should not be clickable");
                window.SetExplored([]);
                Check(!entries.Children.OfType<Button>().Any(),"City jump carried into other area");
                window.Close();
            }catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("City directory window test",error);
        Console.WriteLine("PASS WPF city directory, search, opt-in and jump; installed crypt records and open/closed/unknown/fog gating.");
    }
}

