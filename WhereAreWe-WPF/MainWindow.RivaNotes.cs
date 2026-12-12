#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const string RivaDraftKey="RivaUnboundDraft";
    private Exploration rivaNotes=new();
    private bool rivaNotesBound,rivaNotesDirty;
    private readonly string rivaCheckpointDirectory="RivaNotes";
    private LandsOfLoreNoteCheckpoints RivaNoteFiles()=>new(preferencesPath,rivaCheckpointDirectory);
    private static bool HasNotes(Exploration notes)=>notes.Notes.Count!=0 || notes.Categories.Count!=0;

    private void KeepRivaDraft()
    {
        if(!rivaNotesDirty || !HasNotes(rivaNotes))return;
        settings.OtherGames[RivaDraftKey]=LandsOfLoreNoteCheckpoints.Copy(rivaNotes);
        Persist();
    }

    private void ResetRivaNotes()
    {
        KeepRivaDraft();
        rivaNotes=new();rivaNotesBound=rivaNotesDirty=false;
    }

    internal bool ApplyRivaNoteReceipt(RivaSaveObserver.Receipt result)
    {
        var notes=RivaNoteFiles();
        if(result is { Kind:RivaSaveObserver.Action.Saved,Key:{} saved })
        {
            if(notes.Save(saved,rivaNotes)){rivaNotesBound=true;rivaNotesDirty=false;}
            return true;
        }
        KeepRivaDraft();
        CloseImportedLibrary();
        imported=null;rivaLast=null;rivaArtwork.Clear();rivaVisited.Clear();
        ReplaceRivaNotes(notes.Load(result.Key));
        rivaNotesBound=result.Key!=null;
        rivaNotesDirty=false;
        return true;
    }

    private void ReplaceRivaNotes(Exploration notes)
    {
        rivaNotes=notes;
        if(imported==null)return;
        foreach(var map in imported.Values.Where(m=>m.NoteProfile==RivaDosLive.Profile))
        {
            map.Notes.Clear();map.Categories.Clear();
            RestoreNotes(rivaNotes,map.Level,map);
        }
        CloseFieldPanel();
    }

    private void UpdateRivaNoteActions(bool rivaOptions)
    {
        bool enabled=rivaOptions && riva?.TracksCheckpoints==true && rivaLast!=null;
        RivaNoteMode.Visibility=enabled?Visibility.Visible:Visibility.Collapsed;
        RivaRecallNotes.Visibility=enabled&&(settings.OtherGames.ContainsKey(RivaDraftKey)||
            settings.OtherGames.ContainsKey(RivaDosLive.Profile))?Visibility.Visible:Visibility.Collapsed;
        RivaRecallNotes.Content=Ui("Vorhandene Notizen übernehmen","Bring in existing notes");
        RivaNoteMode.Text=rivaNotesBound
            ? Ui("Notizen folgen dem erkannten Spielstand. Neue Notizen werden beim nächsten Speichern zugeordnet.",
                 "Notes follow the recognized save. New notes are attached the next time you save in the game.")
            : Ui("Noch kein eindeutiger Spielstand erkannt. Notizen bleiben bis zum Speichern ein Entwurf.",
                 "No unique save recognized yet. Notes remain a draft until you save in the game.");
    }

    private void RecallRivaNotes(object sender,RoutedEventArgs e)
    {
        if(riva?.TracksCheckpoints!=true || rivaLast==null || ActiveGameOptionsProfile!=RivaDosLive.Profile)return;
        // Never merge or replace the active party's annotations behind the user's back.
        if(HasNotes(rivaNotes))
        {
            MessageBox.Show(this,Ui("Übernahme nur in einen leeren Notizsatz möglich.",
                "Existing notes can only be brought into an empty note set."),Title);
            return;
        }
        var source=settings.OtherGames.GetValueOrDefault(RivaDraftKey) ??
            settings.OtherGames.GetValueOrDefault(RivaDosLive.Profile);
        if(source==null || !HasNotes(source))return;
        if(MessageBox.Show(this,Ui("Eine Kopie der zuletzt gesicherten Notizen in diese Partie übernehmen? Beim nächsten Speichern werden sie diesem Spielstand zugeordnet.",
            "Bring a copy of the last retained notes into this party? The next in-game save will attach them to its slot."),
            Ui("Kartennotizen","Map notes"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        ReplaceRivaNotes(LandsOfLoreNoteCheckpoints.Copy(source));
        rivaNotesDirty=true;Refresh();
    }
}
