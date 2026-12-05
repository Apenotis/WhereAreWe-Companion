#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private SternenschweifGuideWindow? starWalkthrough;
    private string? starChosenPasswordSheet;
    private void OpenStarWalkthrough(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SternenschweifDosLive.Profile)return;
        if(starWalkthrough!=null){RestoreHelpWindow(starWalkthrough);return;}
        var window=new SternenschweifGuideWindow(settings.EnglishUi,starLast?.Area.Id??0){Owner=this};
        starWalkthrough=window;
        window.Closed+=(_,_)=>starWalkthrough=null;
        window.Show();
    }
    private void OpenStarPasswordHelp(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SternenschweifDosLive.Profile)return;
        var path=StarPasswordDocument.Find(star?.InstallFolder,starChosenPasswordSheet);
        if(path==null)
        {
            var choose=new Microsoft.Win32.OpenFileDialog
            {
                Title=Ui("Englische Sternenschweif-Passworthilfe auswählen","Choose the English Star Trail password sheet"),
                Filter=Ui("Englische Passworthilfe (passwords.pdf)|passwords.pdf","English password sheet (passwords.pdf)|passwords.pdf"),
                FileName="passwords.pdf",CheckFileExists=true,Multiselect=false
            };
            if(choose.ShowDialog(this)!=true)return;
            if(!StarPasswordDocument.IsSheet(choose.FileName))
            {
                MessageBox.Show(this,Ui("Bitte die passwords.pdf aus der englischen Classic-Ausgabe auswählen.",
                    "Select passwords.pdf from the English Classic edition."),"Star Trail");
                return;
            }
            starChosenPasswordSheet=path=choose.FileName;
        }
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true})?.Dispose();}
        catch(Win32Exception ex){MessageBox.Show(this,ex.Message,"Star Trail");}
    }
}

internal static class StarPasswordDocument
{
    internal static string CachedSheet=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WhereAreWe.Wpf","StarTrailDocs","passwords.pdf");

    internal static bool IsSheet(string? path)
    {
        if(path==null||!Path.GetFileName(path).Equals("passwords.pdf",StringComparison.OrdinalIgnoreCase))return false;
        try
        {
            using var file=File.OpenRead(path);
            Span<byte> header=stackalloc byte[5];
            return file.Length is >5 and <=5_000_000 && file.Read(header)==5 && header.SequenceEqual("%PDF-"u8);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {return false;}
    }

    internal static string? Find(string? install=null,string? chosen=null)
    {
        static string? In(string? root)=>root==null?null:Path.Combine(root,"passwords.pdf");
        if(IsSheet(chosen))return chosen;
        if(In(install) is {} direct && IsSheet(direct))return direct;
        if(CachedSheet is {} cache && IsSheet(cache))return cache;
        try
        {
            string root=UnderkeepSave.SteamRoot();
            var libraries=new List<string>{root};
            string manifest=Path.Combine(root,"steamapps","libraryfolders.vdf");
            if(File.Exists(manifest) && new FileInfo(manifest).Length<1_000_000)
                foreach(Match m in Regex.Matches(File.ReadAllText(manifest),@"""path""\s+""([^""]+)"""))
                    libraries.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
            foreach(var library in libraries)
            {
                var file=Path.Combine(library,"steamapps","common","Realms of Arkania 2 Startrail Classic","passwords.pdf");
                if(IsSheet(file))return file;
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) {}
        return null;
    }
}
