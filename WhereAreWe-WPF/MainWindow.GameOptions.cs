#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private readonly Dictionary<int,SchicksalsklingeDosLive.Snapshot> schickDungeonFrames=new();
    private bool schickShowSpoilers;
    private bool rivaExpandedVision;

    private string? lastGameOptionsProfile;
    private const string BookOneGuideProfile = "book-one-guide";
    private const string GatesGuideProfile = "gates-guide";
    private const string TerraGuideProfile = "terra-guide";
    private const string CloudsGuideProfile = "clouds-guide";
    private const string DarksideGuideProfile = "darkside-guide";
    private CloudsGuideWindow? cloudsGuide;
    private GatesGuideWindow? gatesGuide;
    private TerraGuideWindow? terraGuide;
    private BookOneGuideWindow? bookOneGuide;

    private void OpenBookOneGuide(object sender, RoutedEventArgs e)
    {
        if (ActiveGameOptionsProfile is CloudsGuideProfile or DarksideGuideProfile)
        {
            if (cloudsGuide is { } existingClouds) { RestoreHelpWindow(existingClouds); return; }
            bool darkside = ActiveGameOptionsProfile == DarksideGuideProfile;
            var window = new CloudsGuideWindow(settings.EnglishUi, position?.Level ?? 0, darkside,
                combined: session is EyeOfTheBeholder.DosBoxEobSession.XeenDosSession or XeenSession { IsCombined: true }) { Owner = this };
            cloudsGuide = window;
            window.Closed += (_, _) => cloudsGuide = null;
            window.Show();
            return;
        }
        if (ActiveGameOptionsProfile == TerraGuideProfile)
        {
            if (terraGuide is { } existingTerra) { RestoreHelpWindow(existingTerra); return; }
            var window = new TerraGuideWindow(settings.EnglishUi, position?.Level ?? 0, MarkTerraHint, () => Overview.SetBookOneHintFocus(null)) { Owner = this };
            terraGuide = window;
            window.Closed += (_, _) => { terraGuide = null; Overview.SetBookOneHintFocus(null); };
            window.Show();
            return;
        }
        if (ActiveGameOptionsProfile == GatesGuideProfile)
        {
            if (gatesGuide is { } gatesExisting) { gatesExisting.Activate(); return; }
            var window = new GatesGuideWindow(settings.EnglishUi, position?.Level ?? 0,
                (session as EyeOfTheBeholder.DosBoxEobSession)?.GatesGameFolder, MarkGatesHint) { Owner = this };
            gatesGuide = window;
            window.Closed += (_, _) => { gatesGuide = null; Overview.SetBookOneHintFocus(null); };
            window.Show();
            return;
        }
        if (ActiveGameOptionsProfile != BookOneGuideProfile) return;
        if (bookOneGuide is { } existing) { existing.Activate(); return; }
        string? executable = CurrentBookOneExecutable;
        var catalog = BookOneDosItems.Read(executable);
        string? folder = catalog.Length > 0 ? System.IO.Path.GetDirectoryName(executable) : null;
        string? path = folder == null ? null : System.IO.Path.Combine(folder, "Manual.pdf");
        var anchors = BookOneQuestAnchors.ReadVerified(folder);
        var guide = new BookOneGuideWindow(settings.EnglishUi, position?.Level ?? 0, catalog,
            System.IO.File.Exists(path) ? path : null,
            (level, tile) => ShowBookOneHintTile(level, tile,
                executable != null && string.Equals(CurrentBookOneExecutable,
                    executable, StringComparison.OrdinalIgnoreCase) && anchors.Any(a => a.Area == level && a.Tile == tile)),
            () => Overview.SetBookOneHintFocus(null), anchors) { Owner = this };
        bookOneGuide = guide;
        guide.Closed += (_, _) => bookOneGuide = null;
        guide.Show();
    }

    private bool MarkTerraHint(TerraGuideWindow.Hint hint)
    {
        if (ActiveGameOptionsProfile != TerraGuideProfile || !live || position?.Level != hint.Area ||
            !maps.TryGetValue(hint.Area, out var map) || Overview.Map != map || !map.Tiles.Contains(hint.Block) ||
            (!IsVerifiedTerraLandmark(hint) && map.Floor(hint.Block) is not (EyeOfTheBeholder.DungeonTileFeature.Pit or
                EyeOfTheBeholder.DungeonTileFeature.StairsUp or EyeOfTheBeholder.DungeonTileFeature.AreaExit)))
            return false;
        StopFollowing();
        Overview.SetBookOneHintFocus(new LoreHintFocus(hint.Area, [hint.Block], 3));
        Overview.CenterTile(hint.Block);
        return true;
    }

    private static bool IsVerifiedTerraLandmark(TerraGuideWindow.Hint hint) =>
        hint is { Area: 23, Block: TerraGuideWindow.WaterManeBlock };

    private bool MarkGatesHint(GatesGuideWindow.Hint hint)
    {
        if (ActiveGameOptionsProfile != GatesGuideProfile || !live || position?.Level != hint.Area ||
            !maps.TryGetValue(hint.Area, out var map) || Overview.Map != map ||
            !map.Tiles.Contains(hint.Block) ||
            map.Floor(hint.Block) is not (EyeOfTheBeholder.DungeonTileFeature.AreaExit or
                EyeOfTheBeholder.DungeonTileFeature.StairsDown or EyeOfTheBeholder.DungeonTileFeature.StairsUp))
            return false;
        StopFollowing();
        Overview.SetBookOneHintFocus(new LoreHintFocus(hint.Area, [hint.Block], 3));
        Overview.CenterTile(hint.Block);
        return true;
    }

    private string? CurrentBookOneExecutable => (session as EyeOfTheBeholder.DosBoxEobSession)?.BookOneExecutable ??
        (session as BookOneScummVmSession)?.GameData?.Executable;

    private LoreHintMarkResult ShowBookOneHintTile(int level, int tile, bool verifiedQuestAnchor)
    {
        if (ActiveGameOptionsProfile != BookOneGuideProfile || !live || position?.Level != level ||
            !maps.TryGetValue(level, out var map) || map.Geometry == null ||
            !(verifiedQuestAnchor || BookOneGuide.IsHintAnchor(level, tile, map.Floor(tile))))
            return LoreHintMarkResult.None;

        if (!map.Tiles.Contains(tile))
        {
            Overview.SetBookOneHintFocus(null);
            return LoreHintMarkResult.Unexplored;
        }

        if (Overview.Map != map)
        {
            UpdateLevels();
            Refresh();
            if (Overview.Map != map) return LoreHintMarkResult.None;
        }
        StopFollowing();
        Overview.SetBookOneHintFocus(new LoreHintFocus(level, [tile], 3));
        Overview.CenterTile(tile);
        return LoreHintMarkResult.Explored;
    }

    private string? ActiveGameOptionsProfile
    {
        get
        {
            if (demo)
                return null;
            // A displayed map takes precedence over any other game running in
            // the background, even if the other game has not loaded a party.
            if (Overview.Map is { } map)
            {
                if (game == Game.BookOne && live && imported == null && !map.Underkeep && !map.Grimrock)
                    return BookOneGuideProfile;
                if (game == Game.Gates && live && imported == null && !map.Underkeep && !map.Grimrock)
                    return GatesGuideProfile;
                if (game == Game.Xeen && live && imported == null && !demo && !map.Underkeep && !map.Grimrock &&
                    position is { } xeen)
                {
                    if (CloudsGuideWindow.IsCloudside(xeen.Level)) return CloudsGuideProfile;
                    if (CloudsGuideWindow.IsDarkside(xeen.Level)) return DarksideGuideProfile;
                }
                if (game == Game.Mm3 && live && imported == null && !map.Underkeep && !map.Grimrock)
                    return TerraGuideProfile;
                if (map.Underkeep && UnderkeepHelpActive) return UnderkeepGuide.Profile;
                if (map.Grimrock && GrimrockOneHelpLevel.HasValue) return GrimrockOneGuide.Profile;
                if (map.Grimrock2 && GrimrockTwoHelpLevel.HasValue) return GrimrockTwoGuide.Profile;
                return HasLiveEobNotes ? EobNotesProfile :
                    map.Underkeep || map.Grimrock ? null : ResolveGameOptionsProfile(map.NoteProfile);
            }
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
        bool bookOneOptions = profile == BookOneGuideProfile;
        bool gatesOptions = profile == GatesGuideProfile;
        bool terraOptions = profile == TerraGuideProfile;
        bool cloudsOptions = profile is CloudsGuideProfile or DarksideGuideProfile;
        BookOneGuideButton.Visibility = bookOneOptions || gatesOptions || terraOptions || cloudsOptions ? Visibility.Visible : Visibility.Collapsed;
        if (!cloudsOptions || cloudsGuide?.English != settings.EnglishUi || cloudsGuide?.IsDark != (profile == DarksideGuideProfile)) cloudsGuide?.Close();
        else cloudsGuide?.SetArea(position?.Level ?? 0);
        BookOneGuideButton.Content = Ui("Spielhilfe", "Game guide");
        if (!bookOneOptions || bookOneGuide?.English != settings.EnglishUi)
            bookOneGuide?.Close();
        else
            bookOneGuide?.SetArea(position?.Level ?? 0);
        if (!gatesOptions || gatesGuide?.English != settings.EnglishUi) gatesGuide?.Close();
        else gatesGuide?.SetArea(position?.Level ?? 0);
        if (!terraOptions || terraGuide?.English != settings.EnglishUi) terraGuide?.Close();
        else terraGuide?.SetArea(position?.Level ?? 0);
        bool eobOptions = profile == EobNotesProfile;
        EobNoteOptions.Visibility = eobOptions ? Visibility.Visible : Visibility.Collapsed;
        if (eobOptions) UpdateEobNotesButtons();
        bool beholderHelp = eobOptions && game is (Game.Beholder or Game.MythDrannor);
        int beholderLevels = game == Game.MythDrannor ? 14 : 12;
        bool beholderHints = beholderHelp && imported == null && position?.Level is int activeHelpLevel && activeHelpLevel >= 1 && activeHelpLevel <= beholderLevels;
        BeholderHintsButton.Visibility = beholderHints ? Visibility.Visible : Visibility.Collapsed;
        BeholderWalkthroughButton.Visibility = BeholderItemsButton.Visibility = beholderHelp ? Visibility.Visible : Visibility.Collapsed;
        BeholderHintsButton.Content = Ui("Gebietshinweise", "Area hints");
        BeholderWalkthroughButton.Content = Ui("Offline-Lösungsweg (Spoiler)", "Offline walkthrough (spoilers)");
        BeholderItemsButton.Content = Ui("Gegenstandslexikon", "Item reference");
        if (!beholderHelp || game != Game.Beholder || beholderItemLanguage != settings.EnglishUi) beholderItemCatalog?.Close();
        if (!beholderHelp || game != beholderReferenceGame || beholderReferenceLanguage != settings.EnglishUi)
        {
            foreach (var reference in beholderReferences.Values.ToArray()) reference.Close();
        }
        else if (beholderReferences.TryGetValue(BeholderReferenceWindow.Page.Hints, out var reference))
        {
            if (beholderHints)
            {
                reference.SetLevel(position!.Level);
                reference.RefreshHintAnchor();
            }
            else reference.Close();
        }
        bool moonHelp = eobOptions && game == Game.DarkMoon;
        DarkMoonClueBookButton.Visibility = moonHelp ? Visibility.Visible : Visibility.Collapsed;
        DarkMoonClueBookButton.Content = Ui("Offline-Lösungsweg (Spoiler)", "Offline walkthrough (spoilers)");
        int moonLevel = position?.Level ?? 0;
        DarkMoonHintsButton.Visibility = moonHelp && imported == null && DarkMoonHintsWindow.Supports(moonLevel)
            ? Visibility.Visible : Visibility.Collapsed;
        DarkMoonHintsButton.Content = Ui("Gebietshinweise", "Area hints");
        if (!moonHelp || imported != null) darkMoonHints?.Close();
        else if (darkMoonHints is { } hints)
        {
            hints.SetLevel(moonLevel);
            hints.RefreshMapButton();
        }
        if (!moonHelp) darkMoonClueBook?.Close();
        DarkMoonItemGuideButton.Visibility = moonHelp ? Visibility.Visible : Visibility.Collapsed;
        DarkMoonItemGuideButton.Content = Ui("Gegenstandslexikon", "Item reference");
        if (!moonHelp) darkMoonItemGuide?.Close();
        EobSpellLibraryButton.Content = Ui("Zauberbibliothek", "Spell library");
        if (eobSpellLibrary != null && (!eobOptions || eobSpellLibrary.Part != EobSpellPart))
            eobSpellLibrary.Close();
        UpdateArkaniaHintContext(profile);
        UpdateGrimrockOneGuide(profile);
        UpdateUnderkeepGuide(profile);
        bool schickOptions=profile==SchicksalsklingeDosLive.Profile;
        bool starOptions=profile==SternenschweifDosLive.Profile;
        bool rivaOptions=profile==RivaDosLive.Profile;
        bool loreOptions=profile==LandsOfLoreSave.Profile;
        LoreGameOptions.Visibility=loreOptions ? Visibility.Visible : Visibility.Collapsed;
        LoreGameHelpButton.Content=Ui("Spielhilfe","Game help");
        UpdateLoreHelpContext(loreOptions);
        LoreItemHelpButton.Content=Ui("Gegenstandslexikon","Item guide");
        RivaGameOptions.Visibility=rivaOptions ? Visibility.Visible : Visibility.Collapsed;
        UpdateRivaNoteActions(rivaOptions);
        RivaDirectoryButton.Content=Ui("Riva: Ortsverzeichnis","Riva: City directory");
        RivaDirectoryButton.IsEnabled=riva?.Landmarks.Length>0;
        RivaHelpButton.Content=Ui("Spielhilfe: Zauber","Game help: Spells");
        RivaWalkthroughButton.Content=Ui("Komplettlösung (Spoiler)","Walkthrough (spoilers)");
        RivaCompanionDungeonToggle.Visibility=rivaOptions && Overview.Map is {} rivaMap &&
            RivaDosLive.SupportsCompanionDungeonMap(rivaMap.Level-1) ? Visibility.Visible : Visibility.Collapsed;
        RivaCompanionDungeonToggle.Content=Ui("Companion-Karte für Dungeons","Companion map for dungeons");
        RivaCompanionDungeonToggle.ToolTip=Ui("Zeigt erkundete Wände und Gänge im gewählten Companion-Stil. Die Stadtkarte bleibt unverändert.",
            "Draws explored walls and corridors in the selected Companion style. The city map is unchanged.");
        RivaCompanionDungeonToggle.IsChecked=settings.RivaCompanionDungeonMap;
        RivaVisionToggle.Content=Ui("Größerer Gruppenradius (Spoiler)","Larger party reveal radius (spoilers)");
        RivaVisionToggle.ToolTip=Ui("Deckt im Mapper einen größeren Umkreis direkt um die Gruppe auf. Ändert keinen Spielstand.",
            "Reveals a larger area around the party in the Mapper. Does not change saves.");
        RivaVisionToggle.IsChecked=rivaExpandedVision;
        StarHelpButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        UpdateStarNoteActions(starOptions);
        StarHelpButton.Content=Ui("Spielhilfe: Zauber","Game help: Spells");
        StarWalkthroughButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        StarWalkthroughButton.Content=Ui("Komplettlösung (Spoiler)","Walkthrough (spoilers)");
        StarPasswordButton.Visibility=starOptions ? Visibility.Visible : Visibility.Collapsed;
        StarPasswordButton.Content=Ui("Passwort-Hilfe (EN)","Password help (English)");
        GameOptionsButton.Visibility=profile==null ? Visibility.Collapsed : Visibility.Visible;
        SchickGameOptions.Visibility=schickOptions ? Visibility.Visible : Visibility.Collapsed;
        ThorwalDebugButton.Visibility=thorwalDebugEnabled && schickOptions && !IsSeparateLibraryPreview &&
            MapCanvas.SupportsThorwalCityPlan(Overview.Map) && schickLast is { Area:1, Dungeon:false }
            ? Visibility.Visible : Visibility.Collapsed;
        ThorwalDebugButton.Content=Ui("Debug: Ganz Thorwal","Debug: All of Thorwal");
        ThorwalDebugButton.ToolTip=Ui("Öffnet eine separate Gesamtkarte. Erkundung und Spielstand bleiben unverändert.",
            "Opens a separate full map. Exploration and saves are not changed.");
        UpdateBladeNoteActions(schickOptions);
        if(profile==null)
        {
            CloseGameOptions();
            return;
        }
        GameOptionsHeading.Text=profile==UnderkeepGuide.Profile ? "Underkeep" : profile==GrimrockTwoGuide.Profile ? "Legend of Grimrock II" : profile==GrimrockOneGuide.Profile ? "Legend of Grimrock" : eobOptions || bookOneOptions || gatesOptions || terraOptions ? GameTitleFor(game) : loreOptions ? "Lands of Lore" : rivaOptions ? Ui("Schatten über Riva","Shadows over Riva") : starOptions ? Ui("Sternenschweif","Star Trail") : Ui("Schicksalsklinge", "Blade of Destiny");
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
            (GameOptionsDrawer.Expanded ? " ▴" : " ▾");
        GameOptionsButton.ToolTip=Ui("Einstellungen für das erkannte Spiel", "Settings for the detected game");
    }

    private void CloseGameOptions(bool animate = false)
    {
        GameOptionsDrawer.SetExpanded(false, animate);
        EobNotesAdvanced.IsExpanded = false;
        UpdateGameOptionsButton();
    }

    private void ToggleGameOptions(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile==null)return;
        if(GameOptionsDrawer.Expanded)
        {
            CloseGameOptions(animate: true);
            return;
        }
        MapAppearanceDrawer.SetExpanded(false);
        MoreToolbarDrawer.SetExpanded(false);
        UpdateAppearanceButton();
        UpdateMoreToolbarButton();
        GameOptionsDrawer.SetExpanded(true);
        UpdateGameOptionsButton();
    }

    private readonly Dictionary<BeholderReferenceWindow.Page, BeholderReferenceWindow> beholderReferences = new();
    private bool beholderReferenceLanguage;
    private Game beholderReferenceGame;

    private void OpenBeholderHints(object sender, RoutedEventArgs e) => OpenBeholderReference(BeholderReferenceWindow.Page.Hints);
    private void OpenBeholderWalkthrough(object sender, RoutedEventArgs e) => OpenBeholderReference(BeholderReferenceWindow.Page.Walkthrough);
    private BeholderItemCatalogWindow? beholderItemCatalog;
    private bool beholderItemLanguage;

    private void OpenBeholderItems(object sender, RoutedEventArgs e)
    {
        if (game == Game.MythDrannor) { OpenBeholderReference(BeholderReferenceWindow.Page.Items); return; }
        if (ActiveGameOptionsProfile != EobNotesProfile || game != Game.Beholder) return;
        if (beholderItemCatalog is { } current) { RestoreHelpWindow(current); return; }
        beholderItemLanguage = settings.EnglishUi;
        var window = new BeholderItemCatalogWindow(beholderItemLanguage) { Owner = this };
        beholderItemCatalog = window;
        window.Closed += (_, _) => beholderItemCatalog = null;
        window.Show();
    }

    private void OpenBeholderReference(BeholderReferenceWindow.Page page)
    {
        if (ActiveGameOptionsProfile != EobNotesProfile || game is not (Game.Beholder or Game.MythDrannor)) return;
        bool myth = game == Game.MythDrannor;
        int level = position?.Level ?? 0;
        if (page == BeholderReferenceWindow.Page.Hints && (imported != null || level < 1 || level > (myth ? 14 : 12))) return;
        if (beholderReferences.TryGetValue(page, out var reference)) { RestoreHelpWindow(reference); return; }
        beholderReferenceLanguage = settings.EnglishUi;
        beholderReferenceGame = game;
        var window = new BeholderReferenceWindow(page, settings.EnglishUi, level,
            Overview.CanMarkBeholderHintTile, ShowBeholderHintTile,
            Overview.ClearBeholderHint, mythDrannor: myth) { Owner = this };
        beholderReferences.Add(page, window);
        window.Closed += (_, _) => beholderReferences.Remove(page);
        window.Show();
    }

    private void ShowBeholderHintTile(int level, int tile)
    {
        if (position?.Level != level || !Overview.MarkBeholderHintTile(level, tile)) return;
        StopFollowing();
        Overview.CenterTile(tile);
    }

    private DarkMoonHintsWindow? darkMoonHints;
    private void OpenDarkMoonHints(object sender, RoutedEventArgs e)
    {
        if (DarkMoonHintsButton.Visibility != Visibility.Visible || position is not { } current) return;
        if (darkMoonHints != null) { RestoreHelpWindow(darkMoonHints); return; }
        darkMoonHints = new DarkMoonHintsWindow(settings.EnglishUi, current.Level,
            Overview.CanMarkDarkMoonTile, ShowDarkMoonHintTile, Overview.ClearDarkMoonHint) { Owner = this };
        darkMoonHints.Closed += (_, _) => darkMoonHints = null;
        darkMoonHints.Show();
    }

    private void ShowDarkMoonHintTile(int level, int tile)
    {
        if (position?.Level != level || !Overview.MarkDarkMoonTile(level, tile)) return;
        StopFollowing();
        Overview.CenterTile(tile);
    }

    private DarkMoonClueBookWindow? darkMoonClueBook;

    private void OpenDarkMoonClueBook(object sender, RoutedEventArgs e)
    {
        if (ActiveGameOptionsProfile != EobNotesProfile || game != Game.DarkMoon) return;
        if (darkMoonClueBook != null) { RestoreHelpWindow(darkMoonClueBook); return; }
        darkMoonClueBook = new DarkMoonClueBookWindow(settings.EnglishUi, position?.Level ?? -1) { Owner = this };
        darkMoonClueBook.Closed += (_, _) => darkMoonClueBook = null;
        darkMoonClueBook.Show();
    }

    private DarkMoonItemGuideWindow? darkMoonItemGuide;

    private void OpenDarkMoonItemGuide(object sender, RoutedEventArgs e)
    {
        if (ActiveGameOptionsProfile != EobNotesProfile || game != Game.DarkMoon) return;
        if (darkMoonItemGuide is { } existing) { RestoreHelpWindow(existing); return; }
        darkMoonItemGuide = new DarkMoonItemGuideWindow(settings.EnglishUi) { Owner = this };
        darkMoonItemGuide.Closed += (_, _) => darkMoonItemGuide = null;
        darkMoonItemGuide.Show();
    }

    private EobSpellLibraryWindow? eobSpellLibrary;
    private int EobSpellPart => game switch
    {
        Game.Beholder => 1,
        Game.DarkMoon => 2,
        Game.MythDrannor => 3,
        _ => 0
    };

    private void OpenEobSpellLibrary(object sender, RoutedEventArgs e)
    {
        if (ActiveGameOptionsProfile != EobNotesProfile || EobSpellPart == 0) return;
        if (eobSpellLibrary is { } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Activate();
            return;
        }
        var library = new EobSpellLibraryWindow(EobSpellPart, GameTitleFor(game), settings.EnglishUi) { Owner = this };
        eobSpellLibrary = library;
        library.Closed += (_, _) => eobSpellLibrary = null;
        library.Show();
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
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi,nativeAliases:schick?.SpellMenuNames){Owner=this};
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
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi,starTrail:true,nativeAliases:star?.SpellMenuNames){Owner=this};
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
        var help=new SchicksalsklingeSpellHelp(settings.EnglishUi,riva:true,nativeAliases:riva?.SpellMenuNames){Owner=this};
        rivaHelp=help;
        help.Closed+=(_,_)=>rivaHelp=null;
        help.Show();
    }

    private static void RestoreHelpWindow(Window window)
    {
        if(window.WindowState==WindowState.Minimized) window.WindowState=WindowState.Normal;
        window.Activate();
    }

    private void ToggleRivaDungeonMap(object sender,RoutedEventArgs e)
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile || Overview.Map is not {} map ||
            !RivaDosLive.SupportsCompanionDungeonMap(map.Level-1))return;
        settings.RivaCompanionDungeonMap=RivaCompanionDungeonToggle.IsChecked==true;
        Refresh();
        Persist();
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

