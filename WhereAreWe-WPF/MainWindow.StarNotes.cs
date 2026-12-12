#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string StarDraftKey="StarTrailUnboundDraft";
    private Exploration starNotes=new();
    private bool starNotesBound,starNotesDirty;
    private LandsOfLoreNoteCheckpoints StarNoteFiles()=>new(preferencesPath,"StarTrailNotes");

    private void KeepStarDraft()
    {
        if(!starNotesDirty || !HasNotes(starNotes))return;
        settings.OtherGames[StarDraftKey]=LandsOfLoreNoteCheckpoints.Copy(starNotes);
        Persist();
    }

    private void ResetStarNotes()
    {
        KeepStarDraft();
        starNotes=new();starNotesBound=starNotesDirty=false;
    }

    internal bool ApplyStarNoteReceipt(RivaSaveObserver.Receipt result)
    {
        var notes=StarNoteFiles();
        if(result is { Kind:RivaSaveObserver.Action.Saved,Key:{} saved })
        {
            if(notes.Save(saved,starNotes)){starNotesBound=true;starNotesDirty=false;}
            return true;
        }
        KeepStarDraft();
        // Another slot might have less exploration, even in the current area.
        CloseImportedLibrary();
        imported=null;starLast=null;
        ReplaceStarNotes(notes.Load(result.Key));
        starNotesBound=result.Key!=null;starNotesDirty=false;
        return true;
    }

    private void ReplaceStarNotes(Exploration notes)
    {
        starNotes=notes;
        if(imported==null)return;
        foreach(var map in imported.Values.Where(m=>m.NoteProfile==SternenschweifDosLive.Profile))
        {
            map.Notes.Clear();map.Categories.Clear();
            RestoreNotes(starNotes,map.Level,map);
        }
        CloseFieldPanel();
    }

    private void UpdateStarNoteActions(bool starOptions)
    {
        bool enabled=starOptions && star?.TracksCheckpoints==true && starLast!=null;
        StarNoteMode.Visibility=enabled?Visibility.Visible:Visibility.Collapsed;
        StarRecallNotes.Visibility=enabled&&(settings.OtherGames.ContainsKey(StarDraftKey)||
            settings.OtherGames.ContainsKey(SternenschweifDosLive.Profile))?Visibility.Visible:Visibility.Collapsed;
        StarRecallNotes.Content=Ui("Vorhandene Notizen übernehmen","Bring in existing notes");
        StarNoteMode.Text=starNotesBound
            ? Ui("Notizen folgen dem erkannten Spielstand. Neue Notizen werden beim nächsten Speichern zugeordnet.",
                 "Notes follow the recognized save. New notes are attached the next time you save in the game.")
            : Ui("Noch kein eindeutiger Spielstand erkannt. Notizen bleiben bis zum Speichern ein Entwurf.",
                 "No unique save recognized yet. Notes remain a draft until you save in the game.");
    }

    private void RecallStarNotes(object sender,RoutedEventArgs e)
    {
        if(star?.TracksCheckpoints!=true || starLast==null || ActiveGameOptionsProfile!=SternenschweifDosLive.Profile)return;
        if(HasNotes(starNotes))
        {
            MessageBox.Show(this,Ui("Übernahme nur in einen leeren Notizsatz möglich.",
                "Existing notes can only be brought into an empty note set."),Title);
            return;
        }
        var source=settings.OtherGames.GetValueOrDefault(StarDraftKey) ??
            settings.OtherGames.GetValueOrDefault(SternenschweifDosLive.Profile);
        if(source==null || !HasNotes(source))return;
        if(MessageBox.Show(this,Ui("Eine Kopie der zuletzt gesicherten Notizen in diese Partie übernehmen? Beim nächsten Speichern werden sie diesem Spielstand zugeordnet.",
            "Bring a copy of the last retained notes into this party? The next in-game save will attach them to its slot."),
            Ui("Kartennotizen","Map notes"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        ReplaceStarNotes(LandsOfLoreNoteCheckpoints.Copy(source));
        starNotesDirty=true;Refresh();
    }
}
