#nullable enable
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private string? landsOfLoreDataFolder;
    private bool landsOfLoreScummVm;
    private int[]? loreImportedInventory;

    private async void OpenLandsOfLoreSave(object sender, RoutedEventArgs e)
    {
        if (LandsOfLoreImportButton.IsEnabled == false)
            return;
        var saves = new OpenFileDialog
        {
            Title = Ui("Lands of Lore: Spielstand wählen","Lands of Lore: Choose save"),
            Filter = Ui("Lands-of-Lore-Spielstände|_SAVE*.DAT;*.0??;*.9??|Alle Dateien|*.*",
                        "Lands of Lore saves|_SAVE*.DAT;*.0??;*.9??|All files|*.*"),
            CheckFileExists = true
        };
        if (saves.ShowDialog(this) != true) return;
        string? folder = Path.GetDirectoryName(saves.FileName);
        if (!LandsOfLoreSave.HasData(folder))
            folder = ScummVmLandsOfLorePath(saves.FileName) ?? landsOfLoreDataFolder;
        if (!LandsOfLoreSave.HasData(folder))
        {
            var game = new OpenFolderDialog
            {
                Title = Ui("Lands-of-Lore-Spielordner oder DATA wählen","Choose Lands of Lore game folder or DATA")
            };
            if (game.ShowDialog(this) != true) return;
            folder = game.FolderName;
        }

        LandsOfLoreImportButton.IsEnabled = false;
        try
        {
            string path = saves.FileName;
            var snapshot = await Task.Run(() => LandsOfLoreSave.Load(path, folder!));
            if (closed) return;
            landsOfLoreDataFolder = folder;
            loreImportedInventory=snapshot.Inventory;
            ShowLandsOfLore(snapshot);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            if (!closed)
                MessageBox.Show(this,ex.Message,"Lands of Lore",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        finally
        {
            if (!closed)
                LandsOfLoreImportButton.IsEnabled = true;
        }
    }

    private static string? ScummVmLandsOfLorePath(string? save=null,string? locale=null)
    {
        if (save != null && !int.TryParse(Path.GetExtension(save).TrimStart('.'),out _))
            return null;
        string? target=save==null? null : Path.GetFileNameWithoutExtension(save);
        string ini=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ScummVM","scummvm.ini");
        try
        {
            if (!File.Exists(ini) || new FileInfo(ini).Length>262144) return null;
            return ResolveLoreScummProfile(File.ReadLines(ini),target,locale);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    internal static string? ResolveLoreScummProfile(IEnumerable<string> lines,string? target,string? locale)
    {
        var all=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var localized=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? section=null,game=null,path=null,language=null;
        void FinishSection()
        {
            if(section==null || (target!=null && !section.Equals(target,StringComparison.OrdinalIgnoreCase))
                || !string.Equals(game,"lol",StringComparison.OrdinalIgnoreCase)
                || path==null || !Path.IsPathFullyQualified(path) || !LandsOfLoreSave.HasData(path))
                return;
            string root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            all.Add(root);
            if(locale!=null && language!=null &&
                string.Equals(locale,language.Split('-', '_')[0],StringComparison.OrdinalIgnoreCase))
                localized.Add(root);
        }
        foreach(string source in lines)
        {
            string line=source.Trim();
            if(line.StartsWith("[") && line.EndsWith("]"))
            {
                FinishSection();
                section=line[1..^1];
                game=path=language=null;
            }
            else
            {
                int equals=line.IndexOf('=');
                if(equals<1)continue;
                string value=line[(equals+1)..].Trim();
                switch(line[..equals].Trim().ToLowerInvariant())
                {
                    case "gameid": game=value;break;
                    case "path": path=value;break;
                    case "language": language=value;break;
                }
            }
        }
        FinishSection();
        if(localized.Count==1)return localized.First();
        return all.Count==1 ? all.First() : null;
    }

    internal void ShowLandsOfLore(LandsOfLoreSave.Snapshot snapshot)
    {
        StopLandsOfLoreLive();
        StopFollowing();
        underkeepAutomatic = false;
        grimrockAutomatic = false;
        landsOfLoreScummVm = snapshot.ScummVm;
        imported = snapshot.Maps;
        foreach (var (level,map) in imported)
            RestoreNotes(NoteStore(map),level,map);
        demo = false;
        selected = -1;
        CloseFieldPanel();
        Levels.IsEnabled = true;
        UpdateLevels(snapshot.Area);
        DemoButton.Content = Ui("Zur Live-Karte","Back to live map");
        Refresh();
    }
}

