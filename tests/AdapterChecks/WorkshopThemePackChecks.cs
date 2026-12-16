#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class WorkshopThemePackChecks
{
    internal static void Run()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { Check(); }
            catch(Exception e) { failure = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw new InvalidOperationException("Workshop theme pack check failed.",failure);
    }

    private static void Check()
    {
        const BindingFlags privateMember = BindingFlags.Instance|BindingFlags.NonPublic;
        string folder=Path.Combine(Path.GetTempPath(),"WhereAreWe-PackTest-"+Guid.NewGuid());
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"settings.json");
        var app = new MainWindow(file);
        try
        {
            var settings=(MainWindow.Preferences)typeof(MainWindow).GetField("settings",privateMember)!.GetValue(app)!;
            var map=(MapCanvas)app.FindName("Overview");
            var apply=typeof(MainWindow).GetMethod("ApplyWholeWorkshopTheme",privateMember)!;
            var active=typeof(MainWindow).GetMethod("IsWholeWorkshopThemeActive",privateMember)!;
            var undo=typeof(MainWindow).GetMethod("UndoWholeWorkshopTheme",privateMember)!;
            settings.MarkerToolStyles=new Dictionary<int,int?>{[0]=1,[1]=null};
            settings.MapObjectStyles=new Dictionary<string,int>{["door"]=8};
            settings.MapObjectStyle=7;
            settings.UsePresetMapSymbols=false;
            settings.MapSymbolSizePercent=145;
            settings.MapBackgrounds=new Dictionary<int,string>{[13]="#333333",[5]="#445566"};
            settings.MapPapers=new Dictionary<int,int>{[13]=2};
            settings.SavedMapPresets=new Dictionary<int,MainWindow.MapPreset>
            {
                [13]=new(WallPattern.Masonry, 3.2, "#334455", FloorPattern.Cobble, "#332211", 2, true)
            };
            var previous=settings.Theme;
            Require(!(bool)apply.Invoke(app,[41])!,"Unknown theme rejected.");
            Require((bool)apply.Invoke(app,[13])! && (bool)active.Invoke(app,[13])!,"Full bronze pack active.");
            Require(settings.MapObjectStyles["door"]==8 && settings.MapObjectStyle==7 &&
                settings.SavedMapPresets[13].Paper==2 && settings.MapBackgrounds[5]=="#445566",
                "Inactive custom symbol set and saved personal variants preserved.");
            Require(map.Theme==13 && map.ObjectStyle("door")==13 && settings.MapSymbolSizePercent==145 &&
                MainWindow.WorkshopToolbarStyleForTheme(13)==DungeonSprites.BrassNotes && settings.MarkerToolStyles==null,
                "All symbols and toolbar follow theme without resetting map size.");
            var saved=JsonSerializer.Deserialize<MainWindow.Preferences>(File.ReadAllText(file))!;
            Require(saved.Theme==13 && saved.UsePresetMapSymbols && saved.UseDungeonSprites &&
                saved.WallPattern==(int)WallPattern.ChiseledBronze && saved.FloorPattern==(int)FloorPattern.BasaltSlabs,
                "Actual full pack persisted for restart.");
            Require((bool)undo.Invoke(app,null)! && settings.Theme==previous && settings.MarkerToolStyles![0]==1 &&
                settings.MarkerToolStyles[1]==null && settings.MapBackgrounds![13]=="#333333" && settings.MapPapers![13]==2,
                "Undo restores last look including custom and hidden tools.");
            int[] themes=[0,1,3,5,6,7,8,9,11,12,13];
            foreach(int theme in themes)
            {
                Require((bool)apply.Invoke(app,[theme])! && (bool)active.Invoke(app,[theme])! &&
                   map.Theme==theme && MapCanvas.MapSymbolKinds.All(k=>map.ObjectStyle(k.Key)==theme),
                   $"Whole map and all map symbols for {theme}.");
                for(int id=0;id<8;id++)
                    Require(MarkerPalette.ResolvedStyle(id,settings.MarkerToolStyles,settings.UseDungeonSprites,theme)
                        ==MainWindow.WorkshopToolbarStyleForTheme(theme),$"Toolbar item {id} follows {theme}.");
            }
            settings.UsePresetMapSymbols=false;
            settings.MapObjectStyle=8;
            ((Button)app.FindName("ApplyDefaultPresetButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(!settings.UsePresetMapSymbols && settings.MapObjectStyle==8 && map.ObjectStyle("door")==8,
                "Advanced map reset does not reset independent symbols.");
            Require(!(bool)undo.Invoke(app,null)!,"Undo cannot clobber settings after a custom edit.");

            // Make the destination non-writable as a file, without permission
            // changes (used only with this throwaway directory).
            File.Delete(file);
            Directory.CreateDirectory(file);
            try
            {
                Require(!(bool)apply.Invoke(app,[0])! && map.Theme==13 && settings.Theme==13 &&
                    settings.MapObjectStyle==8 && !settings.UsePresetMapSymbols,
                    "Failed disk write keeps original profile and visible map.");
            }
            finally { Directory.Delete(file); }
            Console.WriteLine("PASS 11 complete theme packs, 16 map + 8 toolbar choices each, saved variants/size retained, undo and write failure rollback.");
        }
        finally
        {
            app.Close();
            File.Delete(file);
        }
    }

    private static void Require(bool expected,string message)
    {
        if(!expected) throw new InvalidOperationException(message);
    }
}