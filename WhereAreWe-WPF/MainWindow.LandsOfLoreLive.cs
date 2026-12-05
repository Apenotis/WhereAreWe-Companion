#nullable enable
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows;
using Microsoft.Win32;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private LandsOfLoreScummVmLive? loreScummLive;
    private LandsOfLoreDosBoxLive? loreDosLive;
    private LandsOfLoreDosReload? loreDosReload;
    private bool loreLiveMode, loreConnecting, loreMissing;
    private int loreLiveArea;
    private LandsOfLoreLiveFrame? loreLast;
    private DateTime loreRetryAfter, loreLastSeen, loreArchiveRetry;
    private bool loreArchivePending;
    private static readonly bool LoreDebugTools=Environment.GetCommandLineArgs()
        .Contains("--debug-lands-of-lore",StringComparer.OrdinalIgnoreCase);
    private bool loreUpdatingLevels;
    private readonly Dictionary<int,LandsOfLoreFeatures> loreWallTypes = new();

    private void ConfigureLandsOfLoreTools()
    {
        var map = Overview.Map;
        bool loreContext = map?.NoteProfile == LandsOfLoreSave.Profile;
        bool debugSetup = map == null && !demo && !live && imported == null &&
            !underkeepAutomatic && !grimrockAutomatic && ActiveGameOptionsProfile == null;
        Visibility visibility = LoreDebugTools && (loreContext || debugSetup)
            ? Visibility.Visible : Visibility.Collapsed;
        LandsOfLoreImportButton.Visibility=LandsOfLoreScummLiveButton.Visibility=LandsOfLoreDosLiveButton.Visibility=visibility;
    }

    private sealed record LoreCandidate(string Root, LandsOfLoreLiveFrame First, LandsOfLoreFeatures Features,
        LandsOfLoreScummVmLive? Scumm, LandsOfLoreDosBoxLive? Dos) : IDisposable
    {
        public void Dispose() { Scumm?.Dispose(); Dos?.Dispose(); }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    private static LoreCandidate? FindLandsOfLore(string? previous)
    {
        string? profile=ScummVmLandsOfLorePath();
        IntPtr active=GetForegroundWindow();
        bool preferDos=LandsOfLoreDosBoxLive.HasCaption(active);
        return preferDos ? FindLoreDos(profile,previous,active) ?? FindLoreScumm(profile,previous)
                         : FindLoreScumm(profile,previous) ?? FindLoreDos(profile,previous,active);
    }

    private static LoreCandidate? FindLoreScumm(string? profile,string? previous)
    {
        if (LandsOfLoreScummVmLive.Connect() is not { } sc) return null;
        try
        {
            // Different German and English ScummVM targets can point to different game folders.
            string? root=profile ?? (sc.GameLocale is { } locale ? ScummVmLandsOfLorePath(locale:locale) : null) ?? previous;
            if (LandsOfLoreSave.HasData(root) && sc.TryRead(out var first) && first is not null)
                return new(root!,first,LandsOfLoreSave.LoadFeatures(root!,first.Area),sc,null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        { } // Automatic probing does not interrupt another game or open dialogs.
        sc.Dispose();
        return null;
    }

    private static LoreCandidate? FindLoreDos(string? profile,string? previous,IntPtr active)
    {
        // GOG runs DOSBOX\\dosbox.exe under the game's install directory.
        // A central DOSBox installation can use an already known local game-data root.
        var processes=Process.GetProcessesByName("dosbox");
        try
        {
            foreach (var proc in processes.OrderByDescending(p=>WindowMatches(p,active)))
            {
                LandsOfLoreDosBoxLive? dos=null;
                try
                {
                    if (!LandsOfLoreDosBoxLive.HasCaption(proc.MainWindowHandle)) continue;
                    string? dir=Path.GetDirectoryName(proc.MainModule?.FileName);
                    string? parent=Path.GetDirectoryName(dir);
                    string? root=LandsOfLoreSave.HasData(dir) ? dir : LandsOfLoreSave.HasData(parent) ? parent :
                        LandsOfLoreSave.HasData(previous) ? previous : profile;
                    if (!LandsOfLoreSave.HasData(root) || (dos=LandsOfLoreDosBoxLive.Connect(root!,proc.Id))==null)
                        continue;
                    if (dos.TryRead(out var first) && first is not null)
                    {
                        var result=new LoreCandidate(root!,first,LandsOfLoreSave.LoadFeatures(root!,first.Area),null,dos);
                        dos=null;
                        return result;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
                    or InvalidDataException or Win32Exception or InvalidOperationException) { }
                finally { dos?.Dispose(); }
            }
        }
        finally { foreach (var proc in processes) proc.Dispose(); }
        return null;
    }

    private static bool WindowMatches(Process proc,IntPtr window)
    {
        if (window==IntPtr.Zero) return false;
        try { return proc.MainWindowHandle==window; }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { return false; }
    }

    private void StartLandsOfLoreLive(LoreCandidate candidate)
    {
        StopLandsOfLoreLive();
        StopFollowing();
        session?.Dispose();
        session=null;
        position=null;
        live=false;
        loreScummLive=candidate.Scumm;
        loreDosLive=candidate.Dos;
        if (loreDosLive?.UsesAdjacentGameFolder==true) loreDosReload=LandsOfLoreDosReload.Start(candidate.Root,preferencesPath);
        loreLiveMode=true;
        loreLastSeen=DateTime.UtcNow;
        loreWallTypes.Add(candidate.First.Area,candidate.Features);
        landsOfLoreScummVm=candidate.Scumm!=null;
        landsOfLoreDataFolder=candidate.Root;
        underkeepAutomatic=grimrockAutomatic=demo=false;
        selected=-1;
        CloseFieldPanel();
        imported=new();
        Levels.IsEnabled=true;
        DemoButton.Content=Ui("Lands of Lore trennen","Disconnect Lands of Lore");
        ApplyLandsOfLoreFrame(candidate.First);
    }

    private async void OpenLandsOfLoreLive(object sender,RoutedEventArgs e)
    {
        if (loreConnecting || !LandsOfLoreImportButton.IsEnabled) return;
        bool scumm = ReferenceEquals(sender,LandsOfLoreScummLiveButton);
        string? root = landsOfLoreDataFolder;
        if (!LandsOfLoreSave.HasData(root))
            root = ScummVmLandsOfLorePath();
        if (!LandsOfLoreSave.HasData(root))
        {
            var dialog = new OpenFolderDialog { Title=Ui("Lands-of-Lore-Spielordner wählen","Choose Lands of Lore game folder") };
            if (dialog.ShowDialog(this)!=true) return;
            root=dialog.FolderName;
            if (!LandsOfLoreSave.HasData(root))
            {
                MessageBox.Show(this,Ui("Im Ordner fehlt L01.PAK oder DATA\\L01.PAK.","L01.PAK or DATA\\L01.PAK is missing."),"Lands of Lore");
                return;
            }
        }

        loreConnecting=true;
        var oldScumm = loreScummLive;
        var oldDos = loreDosLive;
        var oldMaps = imported;
        var wasDemo = demo;
        LandsOfLoreScummVmLive? sc=null;
        LandsOfLoreDosBoxLive? dos=null;
        try
        {
            if (scumm) sc=await Task.Run(LandsOfLoreScummVmLive.Connect);
            else dos=await Task.Run(() => LandsOfLoreDosBoxLive.Connect(root!));
            if (closed || oldScumm!=loreScummLive || oldDos!=loreDosLive || oldMaps!=imported || wasDemo!=demo) return;
            LandsOfLoreLiveFrame? first=null;
            if (!(sc!=null ? sc.TryRead(out first) : dos!=null && dos.TryRead(out first))
                || first is null)
            {
                MessageBox.Show(this,Ui("Keine aktive, unterstützte Partie erkannt. Lade zuerst einen Spielstand oder starte ein neues Spiel.",
                    "No active, supported game found. Load a save or start a new game first."), "Lands of Lore");
                return;
            }
            var features=LandsOfLoreSave.LoadFeatures(root!,first.Area);
            StartLandsOfLoreLive(new(root!,first,features,sc,dos));
            sc=null;
            dos=null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            if (!closed) MessageBox.Show(this,ex.Message,"Lands of Lore",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        finally
        {
            sc?.Dispose();
            dos?.Dispose();
            loreConnecting=false;
        }
    }

    private int[]? ReadLoreInventory()
    {
        if(!loreLiveMode||loreLast==null)return null;
        int[] inventory=[];
        return (loreScummLive?.TryReadInventory(out inventory)??loreDosLive?.TryReadInventory(out inventory)??false)
            ? inventory : null;
    }

    private void PollLandsOfLore()
    {
        if (DateTime.UtcNow<loreRetryAfter) return;
        LandsOfLoreLiveFrame? frame=null;
        if (!(loreScummLive?.TryRead(out frame) ?? loreDosLive?.TryRead(out frame) ?? false) || frame is null)
        {
            HandleLandsOfLoreNoFrame(loreScummLive?.HasGameWindow ?? loreDosLive?.HasGameWindow ?? false,
                DateTime.UtcNow);
            return;
        }
        loreLastSeen=DateTime.UtcNow;
        try
        {
            var restored = imported is { } maps ? loreDosReload?.Poll(frame,maps) : null;
            if (restored is null) ApplyLandsOfLoreFrame(frame);
            else UpdateLandsOfLoreFrame(frame,restored);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            loreRetryAfter=DateTime.UtcNow.AddSeconds(1);
            MarkLandsOfLoreFrameMissing();
            Status.Text=ex.Message;
        }
    }

    internal void HandleLandsOfLoreNoFrame(bool sameGameWindow, DateTime now)
    {
        // ScummVM can leave the live area unavailable during a long cutscene.
        // An invalid frame is not a disconnect while the same game is still open.
        if (!sameGameWindow && now-loreLastSeen>TimeSpan.FromSeconds(2))
        {
            StopLandsOfLoreLive();
            StopFollowing();
            imported=null;
            selected=-1;
            CloseFieldPanel();
            nextScan=default;
            DemoButton.Content=Ui("Beispielkarte","Example map");
            UpdateLevels();
            Refresh();
            return;
        }
        MarkLandsOfLoreFrameMissing();
    }

    private void MarkLandsOfLoreFrameMissing()
    {
        if (loreMissing) return;
        loreMissing=true;
        if (imported?.GetValueOrDefault(loreLiveArea) is { } map) map.PreviewParty=-1;
        // Keep the last valid frame for save-load detection after the gap.
        Refresh();
    }

    private void ApplyLandsOfLoreFrame(LandsOfLoreLiveFrame frame) => UpdateLandsOfLoreFrame(frame,null);

    private void UpdateLandsOfLoreFrame(LandsOfLoreLiveFrame frame, LandsOfLoreSave.Snapshot? dosRestore)
    {
        bool restored=dosRestore!=null || (frame.PlaySeconds is uint elapsed &&
            loreLast?.PlaySeconds is uint before && elapsed<before);
        if (restored)
        {
            // The old collection describes a later (or different) run. Rebuild
            // from the live game's flags and party position, not from stale visits.
            imported!.Clear();
            if (dosRestore is { } saved)
                foreach (var (level, snapshotMap) in saved.Maps)
                {
                    RestoreNotes(NoteStore(snapshotMap),level,snapshotMap);
                    imported.Add(level,snapshotMap);
                }
            loreLast=null;
            loreLiveArea=0;
            selected=-1;
            StopFollowing();
            CloseFieldPanel();
        }
        bool levelChanged=loreLiveArea!=frame.Area;
        if(loreScummLive!=null && levelChanged)
        {
            loreArchivePending=true;
            loreArchiveRetry=default;
        }
        bool archiveChanged=false;
        if(loreArchivePending && loreScummLive is { } scumm && DateTime.UtcNow>=loreArchiveRetry)
        {
            loreArchiveRetry=DateTime.UtcNow.AddSeconds(1);
            if(scumm.TryReadArchivedAreas(frame.Area,out var archives))
            {
                archiveChanged=MergeLandsOfLoreArchive(archives);
                loreArchivePending=false;
            }
        }
        bool sameWalls=loreLast?.Area==frame.Area && frame.Walls.AsSpan().SequenceEqual(loreLast.Walls);
        bool sameFlags=loreLast?.Area==frame.Area && frame.Flags.AsSpan().SequenceEqual(loreLast.Flags);
        if (!archiveChanged && !loreMissing && sameWalls && sameFlags && frame.Party==loreLast!.Party &&
            frame.Facing==loreLast.Facing)
        {
            loreLast=frame; // The clock may advance even while standing still.
            return;
        }
        bool recovered=loreMissing;
        bool firstMap=imported!.Count==0;
        loreMissing=false;
        if (!loreWallTypes.TryGetValue(frame.Area,out var wallFlags))
            loreWallTypes.Add(frame.Area,wallFlags=LandsOfLoreSave.LoadFeatures(landsOfLoreDataFolder!,frame.Area));
        if (levelChanged && imported!.GetValueOrDefault(loreLiveArea) is { } old)
            old.PreviewParty=-1;
        loreLiveArea=frame.Area;
        bool newMap=!imported!.TryGetValue(frame.Area,out var map);
        if (newMap)
        {
            var titles = LandsOfLoreSave.ReadMapTitles(landsOfLoreDataFolder!);
            map = LandsOfLoreSave.CreateMap(frame.Area, titles.GetValueOrDefault(frame.Area));
            RestoreNotes(NoteStore(map),map.Level,map);
            imported.Add(frame.Area,map);
        }
        map!.PreviewParty=frame.Party;
        map.PreviewFacing=frame.Facing;
        bool nativeExploration=Array.Exists(frame.Flags,flag=>(flag&7)==7);
        bool tilesChanged=false;
        if (nativeExploration)
        {
            if (!sameFlags || newMap || loreLast?.Party!=frame.Party)
            {
                var visited=new HashSet<int> { frame.Party };
                for (int tile=0;tile<1024;tile++)
                    if ((frame.Flags[tile]&7)==7) visited.Add(tile);
                if (!map.Tiles.SetEquals(visited))
                {
                    map.Tiles.Clear();
                    map.Tiles.UnionWith(visited);
                    tilesChanged=true;
                }
            }
        }
        else
        {
            // Before the party owns the original automap, only track cells actually walked.
            if (loreLast?.Area==frame.Area && Array.Exists(loreLast.Flags,flag=>(flag&7)==7))
            {
                map.Tiles.Clear();
                tilesChanged=true;
            }
            tilesChanged |= map.Tiles.Add(frame.Party);
        }
        if (!sameWalls || newMap || (wallFlags.HasWarnings && tilesChanged))
            map.Geometry=wallFlags.Decode(frame.Walls,map.Tiles);
        loreLast=frame;
        if (newMap || restored || archiveChanged)
        {
            loreUpdatingLevels=true;
            try { UpdateLevels(firstMap || Overview.FollowParty ? 0 : SelectedMap()); }
            finally { loreUpdatingLevels=false; }
        }
        if (!archiveChanged && !newMap && sameWalls && sameFlags && !recovered && shownLevel==frame.Area
            && Overview.Map==map && !tilesChanged &&
            Overview.TryRefreshPartyMarker(frame.Party,frame.Facing))
            Status.Text=LandsOfLoreStatus(shownLevel);
        else Refresh();
    }

    private bool MergeLandsOfLoreArchive(LandsOfLoreArchivedArea[] areas)
    {
        if(areas.Length==0 || imported==null || landsOfLoreDataFolder is not { } root) return false;
        var titles=LandsOfLoreSave.ReadMapTitles(root);
        bool changed=false;
        foreach(var entry in areas)
        {
            try
            {
                var map=LandsOfLoreSave.CreateMap(entry.Area,titles.GetValueOrDefault(entry.Area));
                map.Tiles.UnionWith(entry.Visited);
                map.Geometry=LandsOfLoreSave.DecodeGeometry(root,entry.Area,entry.WallChanges,map.Tiles);
                RestoreNotes(NoteStore(map),entry.Area,map);
                imported[entry.Area]=map;
                changed=true;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
            { } // An unavailable resource must not hide the rest of the library.
        }
        return changed;
    }

    internal string LandsOfLoreStatus(int level) =>
        (loreLiveMode ? loreMissing ? Ui("Live-Verbindung unterbrochen","Live connection interrupted") : "Live"
                      : Ui("Gespeicherte Karte","Saved map"))
        +" · "+(landsOfLoreScummVm ? "ScummVM" : "DOSBox")+" · "+MapLabel(level);

    private void StopLandsOfLoreLive()
    {
        loreScummLive?.Dispose(); loreScummLive=null;
        loreDosLive?.Dispose(); loreDosLive=null;
        loreDosReload?.Dispose(); loreDosReload=null;
        loreLiveMode=loreMissing=false;
        loreLiveArea=0;
        loreRetryAfter=loreArchiveRetry=default;
        loreArchivePending=false;
        loreLast=null;
        loreWallTypes.Clear();
    }
}
