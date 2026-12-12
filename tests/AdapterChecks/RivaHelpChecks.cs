#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.RivaDosLive;

internal static class RivaHelpChecks
{
    internal static void Run(string? germanArchive=null,string? englishArchive=null)
    {
        static void Require(bool good,string issue){if(!good)throw new InvalidOperationException(issue);}
        var spells=SchicksalsklingeSpellHelp.Search("",riva:true);
        Require(spells.Count==85&&spells.Select(s=>s.De).Distinct().Count()==85,"Riva roster");
        Require(SchicksalsklingeSpellHelp.Search("fiat lux",riva:true).Single().De=="Flim Flam Funkel","English alias");
        Require(SchicksalsklingeSpellHelp.Search("Foramen Foraminor",riva:true).Single().EffectEn.Contains("6 astral"),"Riva Foramen");
        Require(SchicksalsklingeSpellHelp.Search("Schmelze",riva:true).Any(s=>s.De=="Hartes Schmelze"),"Riva abbreviation");
        if(germanArchive!=null && englishArchive!=null)
        {
            var german=RivaNativeSpellNames.Load(germanArchive,false);
            var english=RivaNativeSpellNames.Load(englishArchive,true);
            Require(german.Length==85 && english.Length==85,"Native spell labels in both editions");
            var list=SchicksalsklingeSpellHelp.Search("",riva:true,nativeAliases:english);
            for(int i=0;i<85;i++)
            {
                Require(list[i].Terms.EndsWith(" "+german[i],StringComparison.Ordinal) && list[i].NativeName==english[i],
                    "Native spell slot does not match the catalog identity");
                Require(SchicksalsklingeSpellHelp.Search(english[i],riva:true,nativeAliases:english).FirstOrDefault()==list[i],
                    "English spell menu label not searchable: "+english[i]);
            }
            Require(RivaNativeSpellNames.Load(englishArchive,false).Length==0,"Wrong archive language accepted");
            Require(SchicksalsklingeSpellHelp.Search("Bambaladam",riva:true,nativeAliases:english).Single().De.StartsWith("Bannbaladin"),
                "English edition alias did not reach the right effect");
            Console.WriteLine("PASS 85 exact native DE/EN Riva spell names and search by the installed English labels.");
        }
        Require(RivaDungeonGuide.Steps(false).Length==5&&RivaDungeonGuide.Steps(true).Length==5,"Guide steps");
        byte[] source=new byte[PackedLength],terrain=new byte[PackedLength];
        void Set(byte[] a,int x,int y,int v)=>a[y*Stride+x/4]|=(byte)(v<<((x&3)*2));
        Set(source,10,10,2);Set(source,80,40,1);
        for(int x=10;x<145;x++)Set(terrain,x,10,1);
        for(int x=10;x<145;x++)Set(terrain,x,8,1);
        Set(terrain,80,40,1);Set(terrain,81,40,1);
        var now=new Snapshot(10.5,10.5,0,source,terrain);
        var tracker=new RivaCityVision();
        byte[] boost=tracker.Update(now);
        int edge=10+RivaCityVision.Radius;
        Require(Cell(source,edge,10)==0&&Cell(boost,edge,10)==1,"Circle fails at radius or modified native fog");
        Require(Cell(boost,edge+1,10)==0&&Cell(boost,10,8)==0,"Radius or line of sight breached");
        Require(Cell(boost,81,40)==0,"Distant previously explored region must not be widened");
        Require(ReferenceEquals(boost,tracker.Update(now with {Angle=1234})),"Rotation invalidated circular fog");
        var moved=now with { X=75.5 };
        var movedFog=tracker.Update(moved);
        Require(Cell(movedFog,80,10)!=0&&Cell(movedFog,edge,10)!=0,"Radius did not follow or keep discoveries");
        var reloaded=(byte[])source.Clone();
        reloaded[40*Stride+80/4]=0;
        var rewind=tracker.Update(moved with {Fog=reloaded});
        Require(Cell(rewind,edge,10)==0,"Bonus survived a rewind of the native map");
        Console.WriteLine("PASS 85 Riva spells and bilingual guide; radial bonus follows party, blocks walls and resets on rewind.");
        Exception? error=null;
        var thread=new Thread(()=>
        {
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"RivaHelp-"+Guid.NewGuid(),"settings.json"));
            try
            {
                var menu=(Button)window.FindName("GameOptionsButton");
                Require(menu.Visibility==Visibility.Collapsed,"Riva options before detection");
                window.ApplyRivaFrame(new Snapshot(10.5,10.5,0,source,terrain));
                menu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var panel=(FrameworkElement)window.FindName("GameOptionsPanel");
                var options=(FrameworkElement)window.FindName("RivaGameOptions");
                Require(panel.Visibility==Visibility.Visible&&options.Visibility==Visibility.Visible,"Riva options unavailable");
                Require(window.FindName("RivaDungeonButton")==null && window.FindName("RivaWalkthroughButton") is Button,
                    "Riva should have one walkthrough entry");
                var spellHelp=new SchicksalsklingeSpellHelp(false,riva:true);
                Require(spellHelp.Title.Contains("Riva"),"Wrong spell help title");
                spellHelp.Close();
                var guide=new RivaDungeonGuide(true);
                Require(guide.Content is ScrollViewer&&guide.Title.Contains("Boron's Field"),"Wrong guide");
                guide.Close();
                var toggle=(CheckBox)window.FindName("RivaVisionToggle");
                var map=(MapCanvas)window.FindName("Overview");
                Require(toggle.IsChecked==false && !map.Map!.Tiles.Contains(10*GridSize+edge),"The map revealed extra tiles before opt-in");
                toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(map.Map!.Tiles.Contains(10*GridSize+edge),"Extended view did not update immediately");
                toggle.IsChecked=false;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(!map.Map!.Tiles.Contains(10*GridSize+edge),"Turning off extended view did not restore native fog");
                var harbour=map.Map;
                foreach(int destination in Enumerable.Range(1,27).Where(n=>n!=12).Append(0))
                {
                    var transition=now with {AreaId=destination};
                    window.ApplyRivaFrame(transition);
                    Require(map.Map?.Level==destination+1 && ReferenceEquals(map.Map,harbour)==(destination==0),"Riva map transition retained old scene");
                }

            }
            catch(Exception e){error=e;}
            finally{window.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Riva game menu check failed",error);
        Console.WriteLine("PASS Riva game options and immediate on/off with original fog restored.");
    }
}

