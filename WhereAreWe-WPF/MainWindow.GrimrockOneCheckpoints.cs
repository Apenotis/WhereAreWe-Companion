#nullable enable
using System.IO;
using System.Security.Cryptography;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private string GrimrockDraftKey => grimrockOneOrigin?.SecondGame==true ? "GrimrockTwoUnboundDraft" : "GrimrockOneUnboundDraft";
    private string GrimrockLegacyKey => grimrockOneOrigin?.SecondGame==true ? "Grimrock2" : "Grimrock";
    private Exploration grimrockOneNotes=new();
    private GrimrockLive.Sample? grimrockOneOrigin;
    private DateTime grimrockOneNextCheckpoint;
    private bool grimrockOneScanning,grimrockOneResolved,grimrockOneNotesBound;
    private Dictionary<string,(DateTime Time,long Size)>? grimrockOneSaveStamps;
    private LandsOfLoreNoteCheckpoints GrimrockOneNoteFiles(bool sequel)=>new(preferencesPath,sequel?"GrimrockTwoNotes":"GrimrockOneNotes");

    private void KeepGrimrockOneDraft()
    {
        if(grimrockOneOrigin==null || grimrockOneNotesBound || !HasNotes(grimrockOneNotes))return;
        settings.OtherGames[GrimrockDraftKey]=LandsOfLoreNoteCheckpoints.Copy(grimrockOneNotes);
        Persist();
    }

    private void StartGrimrockOneSession(GrimrockLive.Sample sample)
    {
        KeepGrimrockOneDraft();
        grimrockOneOrigin=sample;
        grimrockOneNotes=new();
        grimrockOneSaveStamps=null;grimrockOneResolved=grimrockOneNotesBound=false;grimrockOneNextCheckpoint=default;
    }

    private void UpdateGrimrockOneNoteControls(bool active)
    {
        GrimrockOneNoteStatus.Text=grimrockOneNotesBound
            ? Ui("Notizen dem Spielstand zugeordnet.","Notes linked to the checkpoint.")
            : Ui("Notizen bis zum Speichern als Entwurf.","Notes stay a draft until a save is recognized.");
        GrimrockOneRecallNotes.Content=Ui("Notizentwurf übernehmen","Bring in note draft");
        GrimrockOneRecallNotes.Visibility=active && !HasNotes(grimrockOneNotes) &&
            (settings.OtherGames.ContainsKey(GrimrockDraftKey) || settings.OtherGames.ContainsKey(GrimrockLegacyKey))
            ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    private void RecallGrimrockOneNotes(object sender,System.Windows.RoutedEventArgs args)
    {
        if((GrimrockOneHelpLevel??GrimrockTwoHelpLevel)==null || HasNotes(grimrockOneNotes) || imported==null)return;
        var source=settings.OtherGames.GetValueOrDefault(GrimrockDraftKey) ?? settings.OtherGames.GetValueOrDefault(GrimrockLegacyKey);
        if(source==null || !HasNotes(source))return;
        if(System.Windows.MessageBox.Show(this,Ui("Eine Kopie der bisherigen Kartennotizen in diese Partie übernehmen?",
            "Bring a copy of the previous map notes into this game?"),Title,
            System.Windows.MessageBoxButton.YesNo,System.Windows.MessageBoxImage.Question)!=System.Windows.MessageBoxResult.Yes)return;
        grimrockOneNotes=LandsOfLoreNoteCheckpoints.Copy(source);
        grimrockOneNotesBound=false;
        foreach(var (level,map) in imported)RestoreNotes(grimrockOneNotes,level,map);
        KeepGrimrockOneDraft();
        Refresh();
    }

    internal static bool MatchesGrimrockOneFrame(GrimrockSave.Snapshot saved,GrimrockLive.Sample sample)
    {
        if(saved.Level!=sample.Level ||
            !saved.Maps.TryGetValue(saved.Level,out var map) || map.Grimrock2!=sample.SecondGame ||
            !string.Equals(map.Title,sample.Title,StringComparison.OrdinalIgnoreCase) ||
            (sample.SecondGame && map.GrimrockRegion!=sample.Region) || map.PreviewParty!=sample.Block || map.PreviewFacing!=sample.Facing)return false;
        return map.Tiles.SetEquals(sample.SecondGame
            ? Grimrock2Save.CreateLiveMap(sample.Level,sample.Title,map.Width,map.Height,sample.Region,sample.Cells).Tiles
            : GrimrockSave.CreateMap(sample.Level,sample.Title,sample.Cells).Tiles);
    }

    private sealed record GrimrockOneSaved(string Path,string Digest,GrimrockSave.Snapshot Snapshot);

    private async void PollGrimrockOneCheckpoints(GrimrockLive.Sample current)
    {
        if(grimrockOneScanning || DateTime.UtcNow<grimrockOneNextCheckpoint || grimrockOneOrigin is not {} origin)return;
        grimrockOneScanning=true;
        grimrockOneNextCheckpoint=DateTime.UtcNow.AddSeconds(2);
        var previous=grimrockOneSaveStamps;
        var resolveOrigin=!grimrockOneResolved;
        try
        {
            var scan=await Task.Run(()=>
            {
                string folder=origin.SecondGame?Grimrock2Save.SaveFolder:GrimrockSave.SaveFolder;
                var files=Directory.Exists(folder)
                    ? Directory.EnumerateFiles(folder,"*.sav").Select(p=>new FileInfo(p)).ToArray()
                    : [];
                var stamps=new Dictionary<string,(DateTime Time,long Size)>(StringComparer.OrdinalIgnoreCase);
                var originals=new List<GrimrockOneSaved>();
                var writes=new List<GrimrockOneSaved>();
                foreach(var file in files)
                {
                    if(file.Length is <12 or >32_000_000)continue;
                    var stamp=(file.LastWriteTimeUtc,file.Length);
                    stamps[file.FullName]=stamp;
                    bool changed=previous!=null && (!previous.TryGetValue(file.FullName,out var old) || old!=stamp);
                    if(!resolveOrigin && !changed)continue;
                    try
                    {
                        byte[] bytes=File.ReadAllBytes(file.FullName);
                        file.Refresh();
                        if(!file.Exists || stamp!=(file.LastWriteTimeUtc,file.Length) || bytes.LongLength!=file.Length)
                        {
                            stamps.Remove(file.FullName);
                            continue;
                        }
                        using var data=new MemoryStream(bytes,writable:false);
                        var snapshot=GrimrockSave.Load(data);
                        if(resolveOrigin && MatchesGrimrockOneFrame(snapshot,origin))
                            originals.Add(new(file.FullName,Convert.ToHexString(SHA256.HashData(bytes)),snapshot));
                        if(changed && MatchesGrimrockOneFrame(snapshot,current))
                            writes.Add(new(file.FullName,Convert.ToHexString(SHA256.HashData(bytes)),snapshot));
                    }
                    catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
                    {
                        stamps.Remove(file.FullName);
                    }
                }
                return (stamps,originals,writes);
            });
            if(closed || !ReferenceEquals(grimrockOneOrigin,origin) || !grimrockAutomatic ||
                grimrockLive is not {} checkedLive || checkedLive.SecondGame!=origin.SecondGame || checkedLive.PartyIdentity!=origin.PartyIdentity)
                return;
            grimrockOneSaveStamps=scan.stamps;
            if(resolveOrigin)
            {
                grimrockOneResolved=true;
                // Two saves can share a pose. Never guess which note set belongs to it.
                if(scan.originals.Count==1 && imported!=null)
                {
                    var match=scan.originals[0];
                    if(!HasNotes(grimrockOneNotes))
                    {
                        grimrockOneNotes=GrimrockOneNoteFiles(origin.SecondGame).Load(match.Digest);
                        grimrockOneNotesBound=true;
                    }
                    foreach(var (level,map) in match.Snapshot.Maps)
                        if(level!=checkedLive.Level && level!=Grimrock2Save.WorldMapLevel && !imported.ContainsKey(level))
                        {
                            map.PreviewParty=-1;
                            imported.Add(level,map);
                        }
                    foreach(var (level,map) in imported)
                        RestoreNotes(grimrockOneNotes,level,map);
                    if(origin.SecondGame && Grimrock2Save.CreateWorldMap(imported.Values) is {} world)
                        imported[Grimrock2Save.WorldMapLevel]=world;
                    UpdateLevels(SelectedMap());
                    Refresh();
                }
            }
            if(scan.writes.Count==1 && checkedLive.PartyIdentity==current.PartyIdentity &&
                GrimrockOneNoteFiles(origin.SecondGame).Save(scan.writes[0].Digest,grimrockOneNotes))
            {
                grimrockOneNotesBound=true;
                UpdateGrimrockOneNoteControls((GrimrockOneHelpLevel??GrimrockTwoHelpLevel).HasValue);
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        finally {grimrockOneScanning=false;}
    }
}
