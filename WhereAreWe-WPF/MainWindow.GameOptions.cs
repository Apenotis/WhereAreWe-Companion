#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private readonly Dictionary<int,SchicksalsklingeDosLive.Snapshot> schickDungeonFrames=new();
    private bool schickShowSpoilers;
    private bool rivaExpandedVision=true;

    private string? lastGameOptionsProfile;

    private string? ActiveGameOptionsProfile
    {
        get
        {
            if (demo)
                return null;
            // A displayed map takes precedence over any other game running in
            // the background, even if the other game has not loaded a party.
            if (Overview.Map is { } map)
                return HasLiveEobNotes ? EobNotesProfile :
                    map.Underkeep || map.Grimrock ? null : ResolveGameOptionsProfile(map.NoteProfile);
            if (live || imported != null || underkeepAutomatic || grimrockAutomatic || loreLiveMode)
                return null;
            return PendingGameOptionsProfile(schick?.IsOpen == true, star?.IsOpen == true, riva?.IsOpen == true);
        }
    }

    private static string? ResolveGameOptionsProfile(string? profile) => profile is
        SchicksalsklingeDosLive.Profile or SternenschweifDosLive.Profile or RivaDosLive.Profile or LandsOfLoreSave.Profile
        ? profile : null;

    // Password help must be reachable at the matching game's copy check, before
    // a map exists. Never pick an unrelated game when detection is ambiguous.
    internal static string? PendingGameOptionsProfile(bool blade, bool star, bool riva)
    {
        if ((blade ? 1 : 0) + (star ? 1 : 0) + (riva ? 1 : 0) != 1)
            return null;
        return blade ? SchicksalsklingeDosLive.Profile
            : star ? SternenschweifDosLive.Profile : RivaDosLive.Profile;
    }

    private void UpdateGameOptions()
    {
        // Register each game's options here; a game without options gets no empty panel.
        var profile=ActiveGameOptionsProfile;
        if (profile != lastGameOptionsProfile)
        {
            lastGameOptionsProfile = profile;
            CloseGameOptions();
        }
        bool eobOptions = profile == EobNotesProfile;
        EobNoteOptions.Visibility = eobOptions ? Visibility.Visible : Visibility.Collapsed;
        if (eobOptions) UpdateEobNotesButtons();
        bool schickOptions=profile==SchicksalsklingeDosLive.Profile;
        bool starOptions=profile==SternenschweifDosLive.Profile;
        bool rivaOptions=profile==RivaDosLive.Profile;
        bool loreOptions=profile==LandsOfLoreSave.Profile;
        LoreItemHelpButton.Visibility=loreOptions ? Visibility.Visible : Visibility.Collapsed;
        LoreItemHelpButton.Content=Ui("Gegenstandslexikon","Item guide");
        RivaGameOptions.Visibility=rivaOptions ? Visibility.Visible : Visibility.Collapsed;
        RivaDirectoryButton.Content=Ui("Riva: Ortsverzeichnis","Riva: City directory");
        RivaDirectoryButton.IsEnabled=riva?.Landmarks.Length>0;
        RivaHelpButton.Content=Ui("Spielhilfe: Zauber","Game help: Spells");
        RivaWalkthroughButton.Content=Ui("Komplettlösung (Spoiler)","Walkthrough (spoilers)");
        RivaVisionToggle.Content=Ui("Größerer Gruppenradius (Spoiler)","Larger party reveal radius (spoilers)");
        RivaVisionToggle.ToolTip=Ui("Deckt im Mapper einen größeren Umkreis direkt um die Gruppe auf. Ändert keinen Spielstand.",
            "Reveals a larger area around the party in the Mapper. Does not change saves.");
        RivaVisionToggle.IsChecked=rivaExpandedVision;
        StarHelpButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        StarHelpButton.Content=Ui("Spielhilfe: Zauber","Game help: Spells");
        StarWalkthroughButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        StarWalkthroughButton.Content=Ui("Komplettlösung (Spoiler)","Walkthrough (spoilers)");
        StarPasswordButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        StarPasswordButton.Content=Ui("Passwort-Hilfe (EN)","Password help (English)");
        GameOptionsButton.Visibility=profile==null ? Visibility.Collapsed : Visibility.Visible;
        SchickGameOptions.Visibility=schickOptions ? Visibility.Visible : Visibility.Collapsed;
        if(profile==null)
        {
            CloseGameOptions();
            return;
        }
        GameOptionsHeading.Text=eobOptions ? GameTitleFor(game) : loreOptions ? "Lands of Lore" : rivaOptions ? Ui("Schatten über Riva","Shadows over Riva") : starOptions ? Ui("Sternenschweif","Star Trail") : Ui("Schicksalsklinge", "Blade of Destiny");
        SchickHelpButton.Content=Ui("Spielhilfe: Zauber", "Game help: Spells");
        SchickWalkthroughButton.Content=Ui("Komplettl\u00f6sung (Spoiler)","Walkthrough (spoilers)");
        SchickEnglishPasswordButton.Content=Ui("Passwort-Hilfe (EN)","Password help (English)");
        SchickPasswordHelpButton.Content=Ui("Passwort-Hilfe (DE)", "Password help (German)");
        SchickSpoilerToggle.Content=Ui("Geheimtüren anzeigen (Spoiler)", "Show hidden doors (spoilers)");
        SchickSpoilerToggle.IsChecked=schickShowSpoilers;
        SchickSpoilerExplanation.Text=Ui(
            "Markiert bekannte Geheimtürstellen in bereits erkundeten Gängen der Alten Zwingfeste. Gilt nur für diese Mapper-Sitzung.",
            "Marks known hidden door locations in explored parts of the Old Fortress. Applies only to this Mapper session.");
        UpdateGameOptionsButton();
    }

    private void UpdateGameOptionsButton()
    {
        GameOptionsButton.Content=Ui("Spieloptionen", "Game options")+
            (GameOptionsPanel.Visibility==Visibility.Visible ? " ▴" : " ▾");
        GameOptionsButton.ToolTip=Ui("Einstellungen für das erkannte Spiel", "Settings for the detected game");
    }

    private void CloseGameOptions()
    {
        GameOptionsPanel.Visibility=Visibility.Collapsed;
        UpdateGameOptionsButton();
    }

    private void ToggleGameOptions(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile==null)return;
        if(GameOptionsPanel.Visibility==Visibility.Visible)
        {
            CloseGameOptions();
            return;
        }
        MapAppearancePanel.Visibility=Visibility.Collapsed;
        MoreToolbarPanel.Visibility=Visibility.Collapsed;
        UpdateAppearanceButton();
        UpdateMoreToolbarButton();
        GameOptionsPanel.Visibility=Visibility.Visible;
        UpdateGameOptionsButton();
    }

    private SchicksalsklingeSpellHelp? schickHelp;
    private void OpenSchickHelp(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile)return;
        if(schickHelp!=null)
        {
            if(schickHelp.WindowState==WindowState.Minimized)schickHelp.WindowState=WindowState.Normal;
            schickHelp.Activate();
            return;
        }
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi){Owner=this};
        schickHelp=help;
        help.Closed+=(_,_)=>schickHelp=null;
        help.Show();
    }

    private SchicksalsklingeSpellHelp? starHelp;
    private void OpenStarHelp(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SternenschweifDosLive.Profile)return;
        if(starHelp!=null)
        {
            if(starHelp.WindowState==WindowState.Minimized)starHelp.WindowState=WindowState.Normal;
            starHelp.Activate();
            return;
        }
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi,starTrail:true){Owner=this};
        starHelp=help;
        help.Closed+=(_,_)=>starHelp=null;
        help.Show();
    }

    private LandsOfLoreItemHelp? loreItemHelp;
    private async void OpenLoreItemHelp(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=LandsOfLoreSave.Profile || landsOfLoreDataFolder is not { } root) return;
        if(loreItemHelp!=null) { RestoreHelpWindow(loreItemHelp); return; }
        LoreItemHelpButton.IsEnabled=false;
        try
        {
            var (entries,icons)=await Task.Run(()=>(LandsOfLoreItems.Load(root),LandsOfLoreItemIcons.Load(root)));
            if(closed || ActiveGameOptionsProfile!=LandsOfLoreSave.Profile)return;
            Func<int[]?>? inventoryReader=loreLiveMode ? ()=>string.Equals(root,landsOfLoreDataFolder,StringComparison.OrdinalIgnoreCase) ? ReadLoreInventory() : null : null;
            var help=new LandsOfLoreItemHelp(entries,loreLiveMode?null:loreImportedInventory,settings.EnglishUi,icons,inventoryReader){Owner=this};
            loreItemHelp=help;help.Closed+=(_,_)=>loreItemHelp=null;help.Show();
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or System.IO.InvalidDataException)
        {
            if(!closed)MessageBox.Show(this,Ui("Die Gegenstandsdaten dieser Installation ließen sich nicht lesen.",
                "Could not read this installation's item data."),"Lands of Lore");
        }
        finally {if(!closed)LoreItemHelpButton.IsEnabled=true;}
    }

    private SchicksalsklingeSpellHelp? rivaHelp;
    private RivaWalkthroughWindow? rivaWalkthrough;
    private string? rivaSelectedHintArchive;

    private void OpenRivaWalkthrough(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile)return;
        if(rivaWalkthrough!=null){RestoreHelpWindow(rivaWalkthrough);return;}
        var path=rivaSelectedHintArchive is {} selected && RivaWalkthrough.HasCompleteGuide(selected)
            ? selected : riva?.HintArchive;
        var guide=new RivaWalkthroughWindow(path,settings.EnglishUi,rivaLast?.AreaId??0,ChooseRivaHintArchive){Owner=this};
        rivaWalkthrough=guide;
        guide.Closed+=(_,_)=>rivaWalkthrough=null;
        guide.Show();
    }
    private void ChooseRivaHintArchive()
    {
        if(rivaWalkthrough is not {} guide || ActiveGameOptionsProfile!=RivaDosLive.Profile)return;
        var picker=new Microsoft.Win32.OpenFileDialog
        {
            Title=Ui("Vollst\u00e4ndiges Riva-L\u00f6sungsarchiv ausw\u00e4hlen","Choose the full Riva hint book"),
            Filter=Ui("Riva-L\u00f6sungsarchiv|*.alf","Riva hint book|*.alf"),
            CheckFileExists=true,Multiselect=false
        };
        if(picker.ShowDialog(guide)!=true)return;
        if(!RivaWalkthrough.HasCompleteGuide(picker.FileName))
        {
            MessageBox.Show(guide,Ui("Dieses Archiv enth\u00e4lt nicht die vollst\u00e4ndige Riva-Komplettl\u00f6sung.",
                "This archive does not contain the full Riva walkthrough."),guide.Title);
            return;
        }
        rivaSelectedHintArchive=picker.FileName;
        guide.Close();
        OpenRivaWalkthrough(this,new RoutedEventArgs());
    }
    private RivaCityDirectory? rivaDirectory;

    private void OpenRivaDirectory(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile || riva is not { } game || game.Landmarks.Length==0)return;
        if(rivaDirectory!=null){RestoreHelpWindow(rivaDirectory);return;}
        var directory=new RivaCityDirectory(settings.EnglishUi,game.Landmarks,JumpToRivaPlace){Owner=this};
        rivaDirectory=directory;
        directory.SetExplored(rivaLast?.AreaId==0 ? rivaPlaces : []);
        directory.Closed+=(_,_)=>rivaDirectory=null;
        directory.Show();
    }
    private void JumpToRivaPlace(RivaCityLandmarks.Place place)
    {
        if(rivaLast?.AreaId!=0 || !rivaPlaces.Contains(place))return;
        CloseGameOptions();
        StopFollowing();
        Overview.HighlightRivaPlace(place);
        Activate();
    }

    private void OpenRivaHelp(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile)return;
        if(rivaHelp!=null) { RestoreHelpWindow(rivaHelp); return; }
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi,riva:true){Owner=this};
        rivaHelp=help;
        help.Closed+=(_,_)=>rivaHelp=null;
        help.Show();
    }

    private static void RestoreHelpWindow(Window window)
    {
        if(window.WindowState==WindowState.Minimized) window.WindowState=WindowState.Normal;
        window.Activate();
    }

    private void ToggleRivaVision(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile)return;
        rivaExpandedVision=RivaVisionToggle.IsChecked==true;
        if(rivaLast is { } frame) ApplyRivaFrame(frame,visibilityChanged:true);
    }

    private void ToggleSchickSpoilers(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=SchicksalsklingeDosLive.Profile || imported==null)return;
        schickShowSpoilers=SchickSpoilerToggle.IsChecked==true;
        foreach(var (area,saved) in schickDungeonFrames)
        {
            if(!imported.TryGetValue(area,out var map) || map.NoteProfile!=SchicksalsklingeDosLive.Profile)
                continue;
            var frame=schickLast is { } current && current.Area==area ? current : saved;
            SchicksalsklingeMap.Apply(map,frame,schickShowSpoilers);
            if(area!=schickArea)map.PreviewParty=-1;
        }
        Refresh();
    }
}

