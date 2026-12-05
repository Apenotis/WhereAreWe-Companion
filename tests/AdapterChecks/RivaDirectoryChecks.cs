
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
        foreach(var door in symbols.Doors)
        {
            foreach(var c in door.Cells)Set(frame.Terrain,c.X,c.Y,c.Closed);
            Check(symbols.Visible(frame,false).Length==0,"Undiscovered door was shown");
            var first=door.Cells[0];
            Set(frame.Fog,first.X,first.Y,1);
            Check(symbols.Visible(frame,false).Single().Kind=="door-shut","Closed door");
            foreach(var c in door.Cells)Set(frame.Terrain,c.X,c.Y,c.Open);
            Check(symbols.Visible(frame,false).Single().Kind=="door-open","Open door");
            Set(frame.Terrain,first.X,first.Y,2);
            Check(symbols.Visible(frame,false).Length==0,"Unknown door state was shown");
            Set(frame.Fog,first.X,first.Y,0);
        }
        var exit=symbols.Exit!.Value;
        Set(frame.Fog,(int)exit.X,(int)exit.Y,1);
        Check(symbols.Visible(frame,false).Single().Kind=="stairs","Exit symbol");
        Check(symbols.Visible(frame with {AreaId=13},false).Length==0,"Crypt point leaked into another area");
        if(RivaDosLive.Connect() is {} game)
        {
            using(game)
                if(game.TryRead(out var live)&&live!=null)
                    Console.WriteLine($"LIVE area {live.AreaId}: "+string.Join(", ",symbols.Visible(live,false).Select(p=>$"{p.Id}:{p.Name}")));
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                RivaCityLandmarks.Place? clicked=null;
                var other=points.Single(p=>p.Id==10);
                var map=new LevelMap{Level=City,CustomWidth=GridSize,CustomHeight=GridSize}.WithPersonalNotes(Profile,Title);
                foreach(var place in new[]{selected,other})
                    for(int y=(int)place.Center.Y-16;y<place.Center.Y+16;y++)
                        for(int x=(int)place.Center.X-16;x<place.Center.X+16;x++)
                            map.Tiles.Add(y*GridSize+x);
                var canvas=new MapCanvas{Map=map,RivaPlaces=[selected,other]};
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

