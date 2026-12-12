#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private SchicksalsklingeDosLive? schick;
    private SchicksalsklingeDosLive.Snapshot? schickLast;
    private DateTime schickSeen;
    private string? schickManual;
    internal const string SchickOnlinePasswordHelp=
        "https://www.mogelpower.de/manuals/DSA1_Die_Schicksalsklinge_Bundle_Handbuch.pdf#page=2";
#if THORWAL_QA
    private readonly bool thorwalDebugEnabled;
    private Window? thorwalDebugWindow;
#else
    private const bool thorwalDebugEnabled=false;
#endif
    private int schickArea;
    private bool schickUpdatingLevels;
    private bool SchickLiveMode=>schickArea!=0;

    private void InitSchicksalsklinge()
    {
        schickManual=FindSchickManual();
    }

    private static string? FindSchickManual()
    {
        string sub=Path.Combine("steamapps","common","Realms of Arkania 1 BoD Classic");
        // Common Steam layouts; use the active game's installation as a fallback.
        foreach(var drive in DriveInfo.GetDrives())
        {
            try
            {
                if(drive.DriveType!=DriveType.Fixed || !drive.IsReady) continue;
                foreach(string parent in new[]{"SteamLibrary","Steam",Path.Combine("Program Files (x86)","Steam")})
                {
                    string? path=ManualIn(Path.Combine(drive.RootDirectory.FullName,parent,sub));
                    if(path!=null) return path;
                }
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        }
        return null;
    }

    internal static string? ManualIn(string? root)
    {
        if(root==null || (!File.Exists(Path.Combine(root,"DSA1","SCHICKM.EXE")) &&
            !File.Exists(Path.Combine(root,"SCHICKM.EXE"))))return null;
        try
        {
            foreach(var pattern in new[]{"dsa1_pass*.pdf","passcodes.pdf"})
            {
                string? match=Directory.EnumerateFiles(root,pattern,SearchOption.TopDirectoryOnly).FirstOrDefault();
                if(match!=null)return match;
            }
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        return null;
    }

    internal static string SchickPasswordHelpTarget(string? localPdf)=>
        localPdf!=null && File.Exists(localPdf) ? localPdf : SchickOnlinePasswordHelp;

    private void OpenSchickManual(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile)return;
        var local=ManualIn(schick?.InstallFolder)??schickManual;
        try { Process.Start(new ProcessStartInfo(SchickPasswordHelpTarget(local)){UseShellExecute=true})?.Dispose(); }
        catch(Win32Exception ex) { MessageBox.Show(this,ex.Message,SchicksalsklingeDosLive.Title); }
    }

    private void AcceptSchicksalsklinge(SchicksalsklingeDosLive candidate)
    {
        schick?.Dispose();
        schick=candidate;
        if(schickManual==null && ManualIn(candidate.InstallFolder) is { } manual)
        {
            schickManual=manual;
        }
        Refresh();
    }

    private bool PollSchicksalsklinge()
    {
        if(schick==null || demo || (imported!=null && !SchickLiveMode))return false;
        if(!schick.TryRead(out var frame) || frame is null)
            return HandleSchicksalsklingeNoFrame(schick.IsOpen,DateTime.UtcNow);
        bool noteChange=schick.ObserveCheckpoint(frame) is {} receipt && ApplyBladeNoteReceipt(receipt);
        ApplySchicksalsklingeFrame(frame,noteChange);
        return true;
    }

    internal bool HandleSchicksalsklingeNoFrame(bool connected,DateTime now)
    {
        bool hadMap=SchickLiveMode;
        if(connected && (!hadMap || now-schickSeen<=TimeSpan.FromSeconds(2)))
            return hadMap;

        if(!connected)StopSchicksalsklinge();
        else
        {
            // Menus can hide the native map for seconds. Do not lose the
            // pending note draft or the native slot observer in that time.
            schickLast=null;schickArea=0;schickDungeonFrames.Clear();
        }
        nextScan=default;
        if(hadMap)
        {
            CloseImportedLibrary();
            // A fast disconnect must release the live map just like the timeout.
            // Otherwise it looks like a manual import and blocks all game discovery.
            imported=null;
            selected=-1;
            StopFollowing();
            CloseFieldPanel();
            UpdateLevels();
        }
        Refresh();
        return false;
    }

    internal void ApplySchicksalsklingeFrame(SchicksalsklingeDosLive.Snapshot frame,bool notesChanged=false)
    {
        schickSeen=DateTime.UtcNow;
        if(!SchickLiveMode)
        {
            session?.Dispose();session=null;
            live=false;position=null;
            StopFollowing();
            selected=-1;
            CloseFieldPanel();
            imported=new();
            Levels.IsEnabled=true;
        }
        if(schickArea!=frame.Area && imported!.GetValueOrDefault(schickArea) is { } old) old.PreviewParty=-1;
        schickArea=frame.Area;
        bool newlyAdded=!imported!.TryGetValue(frame.Area,out var map) || map.Width!=frame.Width;
        if(newlyAdded)
        {
            map=new LevelMap{Level=frame.Area,CustomWidth=frame.Width,CustomHeight=16,
                Title=frame.MapName(true),GermanTitle=frame.MapName(false)}
                .WithPersonalNotes(SchicksalsklingeDosLive.Profile,SchicksalsklingeDosLive.Title);
            RestoreNotes(NoteStore(map),map.Level,map);
            imported[frame.Area]=map;
        }
        if(!newlyAdded && !notesChanged && schickLast is { } prior && SchicksalsklingeMap.SameMap(prior,frame)
            && map!.Tiles.Contains(frame.Block))
        {
            schickLast=frame;
            if(frame.Block==prior.Block && frame.Facing==prior.Facing)return;
            map.PreviewParty=frame.Block; map.PreviewFacing=frame.Facing;
            if(shownLevel==frame.Area && Overview.TryRefreshPartyMarker(frame.Block,frame.Facing))
                Status.Text=SchickStatus();
            else Refresh();
            return;
        }
        schickLast=frame;
        if(frame.Dungeon)schickDungeonFrames[frame.Area]=frame;
        SchicksalsklingeMap.Apply(map!,frame,schickShowSpoilers);
        if(newlyAdded)
        {
            schickUpdatingLevels=true;
            try { UpdateLevels(imported.Count==1||Overview.FollowParty?0:SelectedMap()); }
            finally { schickUpdatingLevels=false; }
        }
        Refresh();
    }

    private void OpenThorwalDebugMap(object sender,RoutedEventArgs e)
    {
#if THORWAL_QA
        if(!thorwalDebugEnabled || !MapCanvas.SupportsThorwalCityPlan(Overview.Map) ||
            schickLast is not { Area:1, Dungeon:false } frame)return;
        if(thorwalDebugWindow is { } existing){RestoreHelpWindow(existing);return;}
        var window=new ThorwalDebugWindow(frame,settings.EnglishUi){Owner=this};
        thorwalDebugWindow=window;
        window.Closed+=(_,_)=>thorwalDebugWindow=null;
        window.Show();
#endif
    }

    private void ToggleCityPlan(object sender,RoutedEventArgs e)
    {
        if(Overview.TownReferenceFor(Overview.Map)!=null)
            settings.MmTownPlan=!settings.MmTownPlan;
        else if(MapCanvas.SupportsThorwalCityPlan(Overview.Map))
            settings.ThorwalCityPlan=!settings.ThorwalCityPlan;
        else return;
        Refresh();
        Persist();
    }

    private string SchickStatus()=>schickLast is not { } last ? "" :
        $"Live · DOSBox · {last.MapName(settings.EnglishUi)} · {Ui("Feld","Tile")} {last.X}, {last.Y}";

    private void StopSchicksalsklinge()
    {
        ResetBladeNotes();
        schick?.Dispose();schick=null;
        schickLast=null;schickArea=0;schickSeen=default;
        schickDungeonFrames.Clear();
        schickShowSpoilers=false;
        schickHelp?.Close();
    }
}
