#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;
using static WhereAreWe.Wpf.SternenschweifDosLive;

internal static class SternenschweifGuideChecks
{
    internal static void Run(string? suppliedSheet)
    {
        static void Check(bool f,string message){if(!f)throw new InvalidOperationException(message);}
        var inventory=Towns.Concat(Dungeons).ToArray();
        Check(inventory.Length==22,"Original coverage changed");
        foreach(var area in inventory)
            Check(SternenschweifGuideWindow.ChapterFor(area.Id) is >=0 and <11,"Missing area shortcut");
        foreach(var ch in SternenschweifGuideWindow.Chapters)
            Check(ch.German.Length==ch.English.Length && ch.German.Length>=3 && !ch.German.SequenceEqual(ch.English)
              && ch.Page is >=17 and <=21,"Missing German or English guide steps");
        Check(!StarPasswordDocument.IsSheet(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"passwords.pdf"))
            && !StarPasswordDocument.IsSheet("other.pdf"),"Invalid document accepted");
        if(suppliedSheet!=null)
            Check(StarPasswordDocument.IsSheet(suppliedSheet) && StarPasswordDocument.Find(chosen:suppliedSheet)==suppliedSheet,
                "The English publisher sheet did not resolve");
        Exception? error=null;
        var thread=new Thread(()=>{
            MainWindow? main=null;
            SternenschweifGuideWindow? guide=null;
            try
            {
                guide=new SternenschweifGuideWindow(false,1016);
                Check(guide.Title.Contains("Komplettlösung") && guide.SelectedChapter==4
                    && guide.DisplayedSteps.Any(s=>s.Contains("Salamanderstein") || s.Contains("Lederausrüstung")), "German guide selection");
                guide.SetLanguage(true);
                Check(guide.Title.Contains("Walkthrough") && guide.SelectedChapter==4
                    && guide.DisplayedSteps.Any(s=>s.Contains("leather gear")), "English body did not replace German text");
                var fixture=new string('x',10);
                main=new MainWindow(Path.Combine(Path.GetTempPath(),"Star-Guide-"+Guid.NewGuid(),"settings.json"));
                T Button<T>(string name) where T:FrameworkElement=>(T)main.FindName(name);
                var options=Button<Button>("GameOptionsButton");
                Check(options.Visibility==Visibility.Collapsed && main.FindName("StarManualButton")==null,"Password help must be hidden until the matching game is detected");
                var map=new byte[20*20*2];var seen=new byte[20*20];int block=9*20+17;map[2*block]=3;seen[block]=1;
                main.ApplySternenschweifFrame(new Snapshot(17,9,null,map,seen,Forge));
                Check(Button<Button>("StarWalkthroughButton").Visibility==Visibility.Visible &&
                    Button<Button>("StarPasswordButton").Visibility==Visibility.Visible &&
                    options.Visibility==Visibility.Visible && main.FindName("StarManualButton")==null,"Sternenschweif did not expose a single set of help actions");
            }
            catch(Exception e){error=e;}
            finally{guide?.Close();main?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Star Trail guide UI failed",error);
        Console.WriteLine("PASS 22 area selections, 11 DE/EN chapters, live language swap and single visible set of help actions.");
        if(suppliedSheet!=null)Console.WriteLine("PASS English publisher password sheet resolves locally.");
    }
}
