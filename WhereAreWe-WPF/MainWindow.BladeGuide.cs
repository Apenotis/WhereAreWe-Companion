#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private SternenschweifGuideWindow? schickWalkthrough;
    private string? schickEnglishSheet;

    private void OpenSchickWalkthrough(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile)return;
        if(schickWalkthrough!=null){RestoreHelpWindow(schickWalkthrough);return;}
        var window=new SternenschweifGuideWindow(settings.EnglishUi,schickLast?.Area??0,blade:true){Owner=this};
        schickWalkthrough=window;
        window.Closed+=(_,_)=>schickWalkthrough=null;
        window.Show();
    }

    private void OpenSchickEnglishPassword(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile)return;
        var path=BladePasswordDocument.Find(schick?.InstallFolder,schickEnglishSheet);
        if(path==null)
        {
            var choose=new Microsoft.Win32.OpenFileDialog
            {
                Title=Ui("Englische Schicksalsklinge-Passworthilfe ausw\u00e4hlen","Choose the English Blade of Destiny password sheet"),
                Filter="Password sheet (passwords.pdf)|passwords.pdf",
                FileName="passwords.pdf",CheckFileExists=true,Multiselect=false
            };
            if(choose.ShowDialog(this)!=true)return;
            if(!StarPasswordDocument.IsSheet(choose.FileName))
            {
                MessageBox.Show(this,Ui("Bitte die passwords.pdf aus Blade of Destiny Classic ausw\u00e4hlen.",
                    "Select passwords.pdf from Blade of Destiny Classic."),"Blade of Destiny");
                return;
            }
            schickEnglishSheet=path=choose.FileName;
        }
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true})?.Dispose();}
        catch(Win32Exception ex){MessageBox.Show(this,ex.Message,"Blade of Destiny");}
    }
}

internal static class BladePasswordDocument
{
    internal static string Cache=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WhereAreWe.Wpf","BladeOfDestinyDocs","passwords.pdf");

    internal static string ClueBook=>Path.Combine(Path.GetDirectoryName(Cache)!,"Cluebook.pdf");

    internal static string? Find(string? install=null,string? chosen=null)
    {
        if(StarPasswordDocument.IsSheet(chosen))return chosen;
        if(install!=null && File.Exists(Path.Combine(install,"BLADEM.EXE")) &&
           Path.Combine(install,"Documentation","passwords.pdf") is {} direct && StarPasswordDocument.IsSheet(direct))return direct;
        if(StarPasswordDocument.IsSheet(Cache))return Cache;
        try
        {
            var root=UnderkeepSave.SteamRoot();
            var libraries=new List<string>{root};
            var vdf=Path.Combine(root,"steamapps","libraryfolders.vdf");
            if(File.Exists(vdf) && new FileInfo(vdf).Length<1_000_000)
                foreach(Match m in Regex.Matches(File.ReadAllText(vdf),@"""path""\s+""([^""]+)"""))
                    libraries.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
            foreach(var library in libraries)
            {
                var file=Path.Combine(library,"steamapps","common","Realms of Arkania 1 BoD Classic","Documentation","passwords.pdf");
                if(StarPasswordDocument.IsSheet(file))return file;
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) {}
        return null;
    }
}
