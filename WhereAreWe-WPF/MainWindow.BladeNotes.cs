#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string BladeDraftKey="BladeOfDestinyUnboundDraft";
    private Exploration bladeNotes=new();
    private bool bladeNotesBound,bladeNotesDirty;
    private LandsOfLoreNoteCheckpoints BladeNoteFiles()=>new(preferencesPath,"BladeOfDestinyNotes");

    private void KeepBladeDraft()
    {
        if(!bladeNotesDirty || !HasNotes(bladeNotes))return;
        settings.OtherGames[BladeDraftKey]=LandsOfLoreNoteCheckpoints.Copy(bladeNotes);
        Persist();
    }

    private void ResetBladeNotes()
    {
        KeepBladeDraft();
        bladeNotes=new();bladeNotesBound=bladeNotesDirty=false;
    }

    internal bool ApplyBladeNoteReceipt(RivaSaveObserver.Receipt result)
    {
        var notes=BladeNoteFiles();
        if(result is { Kind:RivaSaveObserver.Action.Saved,Key:{} saved })
        {
            if(notes.Save(saved,bladeNotes)){bladeNotesBound=true;bladeNotesDirty=false;}
            return true;
        }
        KeepBladeDraft();
        // A native load starts a new map collection. Previously explored maps
        // can belong to a newer or altogether different party.
        CloseImportedLibrary();
        imported=null;schickArea=0;schickLast=null;schickDungeonFrames.Clear();
        ReplaceBladeNotes(notes.Load(result.Key));
        bladeNotesBound=result.Key!=null;bladeNotesDirty=false;
        return true;
    }

    private void ReplaceBladeNotes(Exploration notes)
    {
        bladeNotes=notes;
        if(imported==null)return;
        foreach(var map in imported.Values.Where(m=>m.NoteProfile==SchicksalsklingeDosLive.Profile))
        {
            map.Notes.Clear();map.Categories.Clear();
            RestoreNotes(bladeNotes,map.Level,map);
        }
        CloseFieldPanel();
    }

    private void UpdateBladeNoteActions(bool bladeOptions)
    {
        bool enabled=bladeOptions && schick?.TracksCheckpoints==true && schickLast!=null;
        BladeNoteMode.Visibility=enabled?Visibility.Visible:Visibility.Collapsed;
        BladeRecallNotes.Visibility=enabled&&(settings.OtherGames.ContainsKey(BladeDraftKey)||
            settings.OtherGames.ContainsKey(SchicksalsklingeDosLive.Profile))?Visibility.Visible:Visibility.Collapsed;
        BladeRecallNotes.Content=Ui("Vorhandene Notizen übernehmen","Bring in existing notes");
        BladeNoteMode.Text=bladeNotesBound
            ? Ui("Notizen folgen dem erkannten Spielstand. Neue Notizen werden beim nächsten Speichern zugeordnet.",
                 "Notes follow the recognized save. New notes are attached the next time you save in the game.")
            : Ui("Noch kein eindeutiger Spielstand erkannt. Notizen bleiben bis zum Speichern ein Entwurf.",
                 "No unique save recognized yet. Notes remain a draft until you save in the game.");
    }

    private void RecallBladeNotes(object sender,RoutedEventArgs e)
    {
        if(schick?.TracksCheckpoints!=true || schickLast==null || ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile)return;
        if(HasNotes(bladeNotes))
        {
            MessageBox.Show(this,Ui("Übernahme nur in einen leeren Notizsatz möglich.",
                "Existing notes can only be brought into an empty note set."),Title);
            return;
        }
        var source=settings.OtherGames.GetValueOrDefault(BladeDraftKey) ??
            settings.OtherGames.GetValueOrDefault(SchicksalsklingeDosLive.Profile);
        if(source==null || !HasNotes(source))return;
        if(MessageBox.Show(this,Ui("Eine Kopie der zuletzt gesicherten Notizen in diese Partie übernehmen? Beim nächsten Speichern werden sie diesem Spielstand zugeordnet.",
            "Bring a copy of the last retained notes into this party? The next in-game save will attach them to its slot."),
            Ui("Kartennotizen","Map notes"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        ReplaceBladeNotes(LandsOfLoreNoteCheckpoints.Copy(source));
        bladeNotesDirty=true;Refresh();
    }
}
