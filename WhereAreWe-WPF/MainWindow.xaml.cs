#nullable enable
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow : Window
{
    private const int MapHotkey = 1;
    private const int HotkeyMessage = 0x0312;
    private const uint CtrlAltNoRepeat = 0x4003;
    private HwndSource? windowSource;
    private bool hotkeyRegistered;
    private readonly Dictionary<int, LevelMap> maps = new();
    private readonly BookOneDosMap.TransitionGuard bookOneTransitionGuard = new();
    private readonly DarkMoonDosTransitionGuard darkMoonDosTransitionGuard = new();
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan GrimrockLivePollInterval = TimeSpan.FromMilliseconds(80);
    private readonly DispatcherTimer timer = new() { Interval = DefaultPollInterval };
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WhereAreWe.Wpf", "settings.json");
    private readonly string preferencesPath;
    private Preferences settings = new();
    private DungeonPosition? position;
    private IEobLiveSession? session;
    private Game game;
    private enum Game { Beholder, DarkMoon, MythDrannor, Xeen, Mm3, BookOne, Gates }
    private XeenSession.Edition? standaloneXeenEdition;
    private string ClassicExplorationKey => game == Game.Xeen && standaloneXeenEdition is { } edition
        ? $"XeenStandalone{edition}" : game.ToString();
    private Exploration CurrentExploration => game == Game.Beholder ? settings
        : settings.OtherGames[ClassicExplorationKey];

    private int LevelCount => game switch
    {
        Game.DarkMoon => ScummVmLivePosition.DarkMoonLevelCount,
        Game.MythDrannor => AesopSaveMap.LevelCount,
        Game.Xeen => XeenSession.MapLimit,
        Game.Mm3 => Mm3DosMap.MapLimit,
        Game.BookOne => BookOneDosMap.MapLimit,
        Game.Gates => GatesDosMap.AreaCount,
        _ => DungeonPosition.LevelCount
    };

    private string GameTitleFor(Game title) => title switch
    {
        Game.DarkMoon => "Eye of the Beholder II",
        Game.MythDrannor => "Eye of the Beholder III",
        Game.Xeen when standaloneXeenEdition == XeenSession.Edition.Clouds => "Might and Magic IV: Clouds of Xeen",
        Game.Xeen when standaloneXeenEdition == XeenSession.Edition.Darkside => "Might and Magic V: Darkside of Xeen",
        Game.Xeen => "Might and Magic: World of Xeen",
        Game.Mm3 => "Might and Magic III: Isles of Terra",
        Game.BookOne => "Might and Magic: Book One",
        Game.Gates => "Might and Magic II: Gates to Another World",
        _ => "Eye of the Beholder I"
    };
    private bool scanning;
    private bool scanningUnderkeep;
    private UnderkeepLive? underkeepConnection;
    private int underkeepProcessId;
    private UnderkeepLive.Sample? underkeepPosition;
    private int underkeepSavedLevel;
    private IReadOnlySet<(int X, int Y)>? underkeepAppliedFog;
    private int underkeepLiveLevel;
    private int grimrockSavedLevel;
    private bool grimrockAutomatic;
    private bool scanningGrimrock;
    private bool connectingGrimrock;
    private GrimrockLive? grimrockConnection;
    private GrimrockLive.Sample? grimrockLive;
    private DateTime nextGrimrockConnect;
    private DateTime lastGrimrockSample;
    private DateTime nextGrimrockScan;
    private bool underkeepAutomatic;
    private DateTime nextUnderkeepScan;
    private DateTime nextUnderkeepConnect;
    private (string Path, DateTime Modified, long Length) underkeepStamp;
    private string? underkeepConnectionReason;
    private readonly Dictionary<(string Path, DateTime Modified, long Length),UnderkeepSave.Identity> underkeepSaveCandidates = new();
    private Exploration underkeepDraftNotes = new();
    private string? underkeepBoundProfile;
    private bool closed;
    private DateTime nextScan;
    private bool live;
    private bool demo;
    private Dictionary<int, LevelMap>? imported;
    private bool compact;
    private bool updatingNote;
    private bool updatingSearch;
    private ulong? displayedLegend;
    private int displayedMmReferenceEdges;
    private bool displayedStarDoubleLock;
    private (string Kind,string Name)[] displayedRivaObstacleLegend=[];
    private int displayedTerraGate;
    private LandsOfLorePlace[] displayedLorePlaces = [];
    private static readonly string[] NoteCategories =
        { "Ohne Kategorie", "Hinweis", "Schlüssel", "Offen", "Erledigt", "× Gesperrt", "? Unklar", "! Wichtig" };
    private static readonly string[] EnglishNoteCategories =
        ["Uncategorized", "Hint", "Key", "Open", "Done", "✖ Blocked", "? Unclear", "! Important"];

    internal static int MarkerCategoryId(string? category) => Array.IndexOf(NoteCategories, category);
    internal static string NoteCategoryLabel(string category, bool english)
    {
        int index = english ? MarkerCategoryId(category) : -1;
        return index >= 0 ? EnglishNoteCategories[index] : category;
    }
    internal static string UncategorizedNoteLabel(bool english) => NoteCategoryLabel(NoteCategories[0], english);
    private sealed record SearchHit(int Level, int Block, string Label);
    private bool updatingWallWidth;
    private static readonly double[] WallWidths = { 1.5, 2.5, 4.0, 6.0 };
    private int selected = -1;
    private int shownLevel;
    private int selectedLevel;

    private const int DemoPartyBlock = 11 * 32 + 5;
    private readonly LevelMap example = MakeDemo();

    static MainWindow() => System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

    public MainWindow() : this(SettingsPath, enableFirstStart: true) { }

    internal MainWindow(string preferencesPath, bool isolatedProfile = false, bool thorwalDebug = false, bool enableFirstStart = false)
    {
#if THORWAL_QA
        thorwalDebugEnabled=isolatedProfile && thorwalDebug;
#endif
        this.preferencesPath = preferencesPath;
        InitializeComponent();
        if (isolatedProfile) MapperUpdateButton.Visibility = Visibility.Collapsed;
        Overview.NotePaneGeometryChanged += QueueMapQuickActionsPlacement;
        MapQuickActions.SizeChanged += (_, _) => PlaceMapQuickActions();
        Resources["MapperChromeBrush"] = ReferenceMapAssets.MapperShell;
        ConfigurePresetPicker();
        ConfigureLandsOfLoreTools();
        InitSchicksalsklinge();
        bool hasProfile = File.Exists(preferencesPath);
        try { if (hasProfile) settings = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(preferencesPath)) ?? new(); }
        catch (IOException) { }
        catch (JsonException) { }
        if (!hasProfile && enableFirstStart) settings.WelcomeCompleted = false;
        if (enableFirstStart && settings.WelcomeCompleted == false)
        {
            EventHandler? firstRender = null;
            firstRender = (_, _) =>
            {
                ContentRendered -= firstRender;
                RunFirstStart();
            };
            ContentRendered += firstRender;
        }
        LoadExploration();
        foreach (string category in NoteCategories)
            NoteCategory.Items.Add(new ComboBoxItem { Content = category });
        SearchCategory.SelectedIndex = 0;
        ApplyNotesVisibility();
        UpdateLevels();
        NoteLanguage.SelectedIndex = settings.EnglishNotes ? 1 : 0;
        Overview.NoteMarkerClicked += block =>
        {
            settings.HideNotes = false;
            SelectTile(shownLevel, block);
            Overview.ScrollToNote(block);
        };
        Overview.NoteSelected += block => SelectTile(shownLevel, block);
        Overview.NoteEditRequested += OpenMarkerMenu;
        InitializeMarkerTools();
        Overview.TransitionClicked += FollowMapTransition;
        Overview.MapClicked += CloseFieldPanel;
        Overview.CameraMovedByUser += StopFollowing;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && activeMarkerTool != null)
            {
                ActivateMarkerTool(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && FieldPanel.Visibility == Visibility.Visible)
            {
                CloseFieldPanel();
                e.Handled = true;
            }
        };
        Topmost = settings.Topmost;
        PinButton.Content = Topmost ? Ui("Angeheftet", "Pinned") : Ui("Vordergrund", "Always on top");
        if (settings.Width >= MinWidth && settings.Height >= MinHeight)
        {
            Width = settings.Width;
            Height = settings.Height;
        }
        if (settings.Left is double x && settings.Top is double y &&
            new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight).Contains(new Point(x + 20, y + 20)))
        {
            Left = x;
            Top = y;
        }
        SetLayout(settings.Compact, false);
        if (!VisibleMapStyles.Contains(settings.Theme))
            settings.Theme = 0;
        if (settings.ManualWallPattern is null && settings.Theme == 5 && settings.FloorPattern == (int)FloorPattern.Grid)
            settings.FloorPattern = (int)FloorPattern.Limestone;
        settings.ManualWallPattern ??= settings.WallPattern != (int)WallPattern.Line && settings.WallPattern != (int)WallPattern.SandstoneRelief;
        UpgradeLegacyLimestoneAppearance();
        SyncMapAppearanceControls();
        DungeonFogToggle.IsChecked = settings.ShowDungeonFog;
        Overview.SetDungeonFog(settings.ShowDungeonFog);
        UpdateBackgroundOptionsForFog();
        NoteSizeSlider.Value = Math.Clamp(settings.NoteFontSize, 12, 22);
        ApplyNoteFontSize(NoteSizeSlider.Value);
        ApplyPalette();
        UiLanguagePicker.SelectedIndex = settings.EnglishUi ? 1 : 0;
        UpdateOverlaySettingsText();
        if (isolatedProfile && Environment.GetCommandLineArgs().Contains("--overlay-trace", StringComparer.Ordinal))
            overlayTrace = Path.Combine(Path.GetDirectoryName(preferencesPath)!, "overlay.log");
        timer.Tick += Poll;
        SourceInitialized += (_, _) => RegisterMapHotkey();
        Loaded += (_, _) => { Refresh(); timer.Start(); StartMapperUpdateCheck(); };
        Closed += (_, _) =>
        {
            closed = true;
            var normalOverlayWindow = formerOverlayWindow;
            var normalTopmost = Topmost || settings.Topmost;
            ReleaseIntegratedShortcut();
            StopOverlayForegroundMonitor();
            updateLifetime.Cancel();
            StopLandsOfLoreLive();
            StopSchicksalsklinge();
            StopSternenschweif();
            StopRiva();
            underkeepConnection?.Dispose();
            grimrockConnection?.Dispose();
            KeepGrimrockOneDraft();
            timer.Stop();
            if (windowSource != null && !windowSource.IsDisposed)
            {
                if (hotkeyRegistered)
                    UnregisterHotKey(windowSource.Handle, MapHotkey);
                windowSource.RemoveHook(ProcessWindowMessage);
            }
            session?.Dispose();
            var b = normalOverlayWindow?.Bounds ?? RestoreBounds;
            if (double.IsFinite(b.Left) && double.IsFinite(b.Top))
            {
                settings.Left = b.Left;
                settings.Top = b.Top;
            }
            if (double.IsFinite(b.Width) && double.IsFinite(b.Height) && b.Width > 0 && b.Height > 0)
            {
                settings.Width = b.Width;
                settings.Height = b.Height;
            }
            settings.Compact = compact; settings.Topmost = normalOverlayWindow?.Topmost ?? normalTopmost;
            SaveExploration();
            Persist();
        };
    }

    private void LoadExploration()
    {
        if (game == Game.Xeen)
            MigrateSurfacePilot();
        foreach (var (level, saved) in CurrentExploration.Maps)
        {
            if (level < 1 || level > LevelCount)
                continue;
            var map = maps[level] = RestoreMap(CurrentExploration, level, saved);
            CurrentExploration.DiscoveredSymbols |= MapCanvas.ObservedSymbols(map);
        }
    }

    private void MigrateSurfacePilot()
    {
        var exploration = CurrentExploration;
        int world = XeenSession.CloudsideSurface;
        if (!exploration.Maps.TryGetValue(world, out var saved) || saved.Width == XeenSession.SurfaceWidth)
            return;

        static int Remap(int block) => XeenSession.SurfaceBlock(block < 512 ? 22 : 23, block % 512);
        saved.Tiles = saved.Tiles.Where(block => block is >= 0 and < 1024).Select(Remap).ToArray();
        saved.Width = XeenSession.SurfaceWidth;
        foreach (var entries in new[] { exploration.Notes, exploration.Categories })
        {
            string prefix = $"{world}:";
            var pilot = entries.Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            foreach (var entry in pilot)
                entries.Remove(entry.Key);
            foreach (var entry in pilot)
                if (int.TryParse(entry.Key[prefix.Length..], out int block) && block is >= 0 and < 1024)
                    entries[$"{prefix}{Remap(block)}"] = entry.Value;
        }
    }

    private static LevelMap RestoreMap(Exploration exploration, int level, SavedLevel saved)
    {
        var map = new LevelMap { Level = level };
        map.Tiles.UnionWith(saved.Tiles.Where(tile => tile >= 0 && tile < map.Width * map.Height));
        foreach (var (key, edge) in saved.Edges) map.SavedEdges[key] = edge;
        foreach (var (key, wall) in saved.Walls) map.SavedWalls[key] = wall;
        foreach (var (key, floor) in saved.Floors) map.SavedFloors[key] = floor;
        RestoreNotes(exploration, level, map);
        if (LevelMap.IsOverworld(level))
            ApplySurfaceColors(map);
        return map;
    }

    private static void ApplySurfaceColors(LevelMap map)
    {
        if (map.Fills.Count != 0)
            return;
        var book = map.Level == Mm3DosMap.Overworld ? MapBookImport.LoadMm3Maps() : MapBookImport.LoadXeenMaps();
        foreach (var (block, brush) in book[map.Level].Fills)
            map.Fills.Add(block, brush);
    }

    private int[] levelIds = [];

    private int SelectedMap() => Levels.SelectedIndex > 0 && Levels.SelectedIndex <= levelIds.Length
        ? levelIds[Levels.SelectedIndex - 1] : 0;

    private string XeenMapLabel(int id, string? title = null) =>
        XeenLibraryLabel(id, settings.EnglishUi, title);

    internal static string XeenLibraryLabel(int id, bool english, string? title = null)
    {
        string side = id > 256 && id != XeenSession.CloudsideSurface ? "Darkside" : "Cloudside";
        string location = XeenSession.IsSurface(id)
            ? (english ? "Overworld" : "Oberwelt")
            : title ?? MapBookImport.LoadXeenMaps().GetValueOrDefault(id)?.LocalTitle(english)
                ?? $"{(english ? "Map" : "Karte")} {id % 256}";
        return $"{side} · {location}";
    }

    private string Coordinates(int level, int block)
    {
        if (imported?.GetValueOrDefault(level) is { } preview &&
            (preview.Underkeep || preview.Grimrock || preview.NoteProfile==SternenschweifDosLive.Profile))
            return $"{block % preview.Width + preview.OriginX}, {block / preview.Width + preview.OriginY}";
        int width = LevelMap.IsOverworld(level) ? XeenSession.SurfaceWidth : 32;
        return $"{block % width}, {block / width}";
    }

    private string MapLabel(int id)
    {
        var currentMap = imported?.GetValueOrDefault(id);
        string? title = currentMap?.LocalTitle(MapTitleUsesEnglish(currentMap));
        if (currentMap?.NoteProfile is LandsOfLoreSave.Profile or SchicksalsklingeDosLive.Profile or SternenschweifDosLive.Profile or RivaDosLive.Profile)
            return title ?? Ui($"Gebiet {id}", $"Area {id}");
        if (imported?.GetValueOrDefault(id) is { } importedMap && (importedMap.Underkeep || importedMap.Grimrock))
            return title ?? $"Karte {id}";
        if (game == Game.DarkMoon && !demo && imported == null)
            return DarkMoonAreaNames.ForLevel(id, settings.EnglishUi) ?? Ui($"Ebene {id}", $"Level {id}");
        if (game == Game.MythDrannor && !demo && imported == null)
            return BeholderReferenceWindow.MythDrannorHintChapter(id) is int chapter
                ? MythDrannorReference.Chapters[chapter].Name.Text(settings.EnglishUi)
                : Ui($"Ebene {id}", $"Level {id}");
        if (game == Game.Gates && !demo)
            return GatesAreaNames.ForLevel(id, settings.EnglishUi) ?? Ui($"Gebiet {id}", $"Area {id}");
        if (game == Game.BookOne && !demo)
            return BookOneDosMap.KnownTitle(id, settings.EnglishUi) ?? Ui($"Gebiet {id}", $"Area {id}");
        if (game == Game.Mm3 && !demo)
            return title ?? MapBookImport.LoadMm3Maps().GetValueOrDefault(id)?.LocalTitle(settings.EnglishUi) ?? Ui($"Karte {id}", $"Map {id}");
        if (title != null || (game == Game.Xeen && imported == null && !demo))
            return XeenMapLabel(id, title);
        return $"Ebene {id}";
    }

    private bool updatingLevels;
    private int[] AvailableLevelIds() => demo ? [] : (imported ?? maps)
        .Where(entry => entry.Value.Tiles.Count > 0 &&
            (imported != null || !classicUnverifiedLevels.Contains(entry.Key)))
        .Select(entry => entry.Key).Order().ToArray();

    private void UpdateLevels(int selected = 0) => SetAvailableLevels(AvailableLevelIds(), selected);

    private void SetAvailableLevels(int[] available, int selected)
    {
        var labels = new[] { Ui("Aktuelle Karte", "Current map") }.Concat(available.Select(MapLabel)).ToArray();
        updatingLevels = true;
        try
        {
            levelIds = available;
            if (Levels.ItemsSource is not string[] oldLabels || !oldLabels.SequenceEqual(labels))
                Levels.ItemsSource = labels;
            Levels.SelectedIndex = Array.IndexOf(levelIds, selected) + 1;
            Levels.Visibility = levelIds.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        }
        finally { updatingLevels = false; }
    }

    private void SwitchGame(Game next) => SwitchGameScope(next,null);

    private void SwitchGameScope(Game next, XeenSession.Edition? detectedEdition) =>
        ChangeGameScope(next,detectedEdition,previousAlreadySaved:false);

    private void ChangeGameScope(Game next, XeenSession.Edition? detectedEdition, bool previousAlreadySaved)
    {
        var nextEdition = next == Game.Xeen && detectedEdition is XeenSession.Edition.Clouds or XeenSession.Edition.Darkside
            ? detectedEdition : null;
        if (game == next && standaloneXeenEdition == nextEdition)
            return;

        if (!previousAlreadySaved) SaveExploration();
        ResetTerraSpellHelp();
        ResetXeenContextHelp();
        cloudsGuide?.Close();
        game = next;
        standaloneXeenEdition = nextEdition;
        if (game != Game.Beholder)
            settings.OtherGames.TryAdd(ClassicExplorationKey, new Exploration());
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        eobEntryTiles.Clear();
        bookOneProcessKey = null;
        gatesProcessKey = null;
        mm3ProcessKey = null;
        xeenProcessKey = null;
        gatesInRosterSelection = false;
        // Never seed Book One's new observations from the historical archive.
        if (game is not (Game.BookOne or Game.Gates or Game.Mm3) && !UsesXeenDraft) LoadExploration();
        position = null;
        shownLevel = 0;
        eobNotes = new Exploration();
        CloseFieldPanel();
        Overview.Fit();
        UpdateLevels();
        Persist();
    }

    private void RegisterMapHotkey()
    {
        if (windowSource != null) return;
        windowSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        if (windowSource == null)
            return;
        windowSource.AddHook(ProcessWindowMessage);
        StartOverlayForegroundMonitor();
        hotkeyRegistered = RegisterHotKey(windowSource.Handle, MapHotkey, CtrlAltNoRepeat, (uint)KeyInterop.VirtualKeyFromKey(overlayTarget == null ? Key.M : Key.O));
        LayoutButton.ToolTip = overlayTarget != null
            ? "Strg+Alt+O blendet die Karte über DOSBox ein oder aus."
            : hotkeyRegistered
            ? "Strg+Alt+M blendet die Karte ein oder aus."
            : "Strg+Alt+M ist bereits belegt oder konnte nicht registriert werden.";
    }

    private IntPtr ProcessWindowMessage(IntPtr window, int message, IntPtr key, IntPtr data, ref bool handled)
    {
        if (message != HotkeyMessage) return IntPtr.Zero;
        if (key.ToInt32() == InGameOverlayHotkey)
        {
            handled = true;
            ToggleIntegratedOverlay();
            return IntPtr.Zero;
        }
        if (key.ToInt32() != MapHotkey) return IntPtr.Zero;

        handled = true;
        if (overlayTarget != null)
        {
            ToggleDosboxOverlay();
            return IntPtr.Zero;
        }
        if (shownOverGame != IntPtr.Zero)
        {
            EndIntegratedOverlay(returnFocus: true);
            return IntPtr.Zero;
        }
        if (IsVisible && WindowState != WindowState.Minimized)
            Hide();
        else
        {
            ShowActivated = false;
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Show();
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    internal bool IsGrimrockViewBusy => Overview.IsGrimrockZooming;

    private async void Poll(object? sender, EventArgs args)
    {
        if (overlayTarget != null)
        {
            PollDosboxOverlay();
            return;
        }
        PollInGameOverlay();
        PollDosBoxDisplay();
        // Leave the dispatcher to the wheel gesture; read the latest live state on the next normal tick.
        if (IsGrimrockViewBusy)
            return;
        if (loreLiveMode)
        {
            PollLandsOfLore();
            return;
        }
        if (SchickLiveMode && PollSchicksalsklinge()) return;
        if (StarLiveMode && PollSternenschweif()) return;
        if (RivaLiveMode)
        {
            if(timer.Interval!=GrimrockLivePollInterval)timer.Interval=GrimrockLivePollInterval;
            if(PollRiva())return;
        }
        if (CanUseGrimrockAutomatically)
        {
            PollGrimrock();
            PollGrimrockLive();
        }
        var pollInterval = CanUseGrimrockAutomatically && grimrockConnection != null && grimrockLive is { SecondGame: false }
            ? GrimrockLivePollInterval : DefaultPollInterval;
        if (timer.Interval != pollInterval)
            timer.Interval = pollInterval;
        if (!demo && (imported == null || underkeepAutomatic))
            PollUnderkeep();
        if (underkeepAutomatic || (!demo && imported == null && underkeepConnection != null))
            UpdateUnderkeepPosition();
        if (demo || imported != null)
        {
            ResetTerraSpellHelp();
            ResetXeenContextHelp();
            return;
        }
        if (game == Game.Xeen && position != null && !IsSeparateLibraryPreview &&
            session is DosBoxEobSession.XeenDosSession contextSession && contextSession.TryReadContextHelp(out var context))
        {
            if (!live) { live = true; Refresh(); }
            UpdateXeenContextHelp(context);
            return;
        }
        if (session is not XeenSession { IsCombined: false }) ResetXeenContextHelp();
        if (session is DosBoxEobSession gatesRoster && HoldGatesRosterSelection(gatesRoster))
            return;
        if (session != null && session.TryReadMap(out var next, out var geometry))
        {
            if (game == Game.Gates && session is DosBoxEobSession gatesPlay)
                ResumeGatesAfterRoster(gatesPlay, next);
            if (session is BookOneScummVmSession bookOneScumm)
            {
                ApplyBookOneScummSample(bookOneScumm, next, geometry);
                return;
            }
            if (game != Game.Mm3 || !live || position == null)
                mm3TransitionGuard.Reset();
            else if (mm3TransitionGuard.Hold(position, next, Environment.TickCount64))
            {
                ResetTerraSpellHelp();
                return;
            }

            if (game != Game.BookOne || !live || position == null)
                bookOneTransitionGuard.Reset();
            else if (bookOneTransitionGuard.Hold(position, next, Environment.TickCount64))
                return;

            if (game == Game.Mm3 && session is DosBoxEobSession mm3Dos)
            {
                var terraReceipt = mm3Dos.PollMm3Checkpoint(next, mm3AllowInitialReceipt);
                bool restore = terraReceipt is { Kind: not Mm3SaveObserver.Action.Saved };
                if (restore) RestoreMm3Checkpoint(terraReceipt!.Key);
                ApplyClassicLiveSample(next, geometry, restore);
                UpdateTerraSpellHelp(restore ? null : mm3Dos.ReadTerraSpellContext());
                if (terraGuide?.IsPartySpellPage == true)
                    terraGuide.SetPartySpells(mm3Dos.ReadTerraPartySpells());
                if (terraReceipt is { Kind: Mm3SaveObserver.Action.Saved, Key: { } key })
                    RememberMm3Checkpoint(key);
                return;
            }

            if (game == Game.Xeen && session is DosBoxEobSession.XeenDosSession xeenDos)
            {
                var receipt = xeenDos.PollCheckpoint();
                bool restore = receipt is { Kind: not XeenSaveObserver.Action.Saved };
                if (restore) RestoreXeenCheckpoint(receipt!.Key);
                ApplyClassicLiveSample(next, geometry, restore);
                if (receipt is { Kind: XeenSaveObserver.Action.Saved, Key: { } key })
                    RememberXeenCheckpoint(key);
                return;
            }
            if (game == Game.Xeen && session is XeenSession { IsCombined: false } xeenScumm)
            {
                var receipt = xeenScumm.PollCheckpoint();
                bool restore = receipt is { Kind: not XeenSaveObserver.Action.Saved };
                if (restore) RestoreXeenCheckpoint(receipt!.Key);
                ApplyClassicLiveSample(next,geometry,restore);
                UpdateXeenContextHelp(!restore && !IsSeparateLibraryPreview &&
                    xeenScumm.TryReadContextHelp(out var selection) ? selection : null);
                if (receipt is { Kind: XeenSaveObserver.Action.Saved, Key: { } key })
                    RememberXeenCheckpoint(key);
                return;
            }

            bool restored = game == Game.MythDrannor && session is DosBoxEobSession dos &&
                ApplyPendingAesopGogRestore(dos, next);
            // A full cache recreation and an exact slot match can identify a
            // EOB load even when the previous live level was different.
            bool mayCheckDosReload = live && game is (Game.Beholder or Game.DarkMoon);
            if (game is (Game.Beholder or Game.DarkMoon) && session is (ScummVmLivePosition { MapSaveReloaded: true } or ScummVmLivePosition { MapPlayTimeRewound: true }))
            {
                ApplyScummEobConfirmedReload(next);
                restored = true;
            }
            if (game == Game.DarkMoon && session is DosBoxEobSession darkMoonDos)
            {
                var checkedLoad = darkMoonDos.ClassicReloadObserver?.Poll(next, mayCheckDosReload);
                if (checkedLoad != null || !live || separateEobRunOnNextSample)
                    darkMoonDosTransitionGuard.Reset();
                else if (position != null && maps.TryGetValue(position.Level, out var previousMap) &&
                    darkMoonDosTransitionGuard.Hold(position, previousMap.Geometry, next, Environment.TickCount64))
                    return;

                ApplyClassicLiveSample(next, geometry, restored);
                if (checkedLoad != null)
                    ApplyConfirmedEobDosReload(checkedLoad, geometry);
            }
            else
            {
                darkMoonDosTransitionGuard.Reset();
                var reload = (session as DosBoxEobSession)?.ClassicReloadObserver;
                var loaded = reload?.Poll(next, mayCheckDosReload);
                if (game == Game.Beholder && live && loaded == null && reload?.IsCheckingReload(Environment.TickCount64) == true)
                    return;
                ApplyClassicLiveSample(next, geometry, restored || loaded != null);
                if (loaded != null)
                    ApplyConfirmedEobDosReload(loaded, geometry);
            }
            if (session is DosBoxEobSession classic && classic.PollClassicSave(next) is { } saved)
                TryArchiveAutomaticEobFileCheckpoint(saved);
            return;
        }
        mm3TransitionGuard.Reset();
        ResetTerraSpellHelp();
        ResetXeenContextHelp();
        bookOneTransitionGuard.Reset();
        if (live && session is (ScummVmLivePosition { HoldPreviousMap: true } or DosBoxEobSession { HoldingAesopGogMap: true }
            or BookOneScummVmSession { HoldPreviousMap: true }))
            return;
        // Xeen can temporarily stop exposing a complete position when the overlay takes focus.
        // Keep the last accepted map only for the already-open, still verified DOSBox guest.
        if (live && position != null && shownOverGame != IntPtr.Zero &&
            session is DosBoxEobSession.XeenDosSession { CurrentProgramIsXeen: true } overlayXeen &&
            VerifiedOverlayWindow(overlayXeen.OverlayWindow, overlayXeen.OverlayProcessId) == shownOverGame &&
            IsAdditionalDosBoxOverlayReady(shownOverGame))
            return;
        if (live)
        {
            live = false;
            Refresh();
        }
        if (session is DosBoxEobSession.XeenDosSession { CurrentProgramIsXeen: true }) return;
        if (scanning || DateTime.UtcNow < nextScan)
            return;
        nextScan = DateTime.UtcNow.AddSeconds(2);
        scanning = true;
        try
        {
            if (schick==null)
            {
                var ready=await Task.Run(SchicksalsklingeDosLive.Connect);
                if (ready!=null)
                {
                    if (closed || demo || imported!=null) ready.Dispose();
                    else AcceptSchicksalsklinge(ready);
                }
            }
            if (PollSchicksalsklinge() || closed || demo || imported!=null) return;
            if (star==null)
            {
                var ready=await Task.Run(SternenschweifDosLive.Connect);
                if (ready!=null)
                {
                    if(closed || demo || imported!=null)ready.Dispose();
                    else {star=ready; Refresh();}
                }
            }
            if(PollSternenschweif() || closed || demo || imported!=null) return;
            if (riva==null)
            {
                var ready=await Task.Run(RivaDosLive.Connect);
                if (ready!=null)
                {
                    if(closed||demo||imported!=null)ready.Dispose();
                    else AcceptRiva(ready);
                }
            }
            if(PollRiva()||closed||demo||imported!=null)return;
            var previousLoreFolder=landsOfLoreDataFolder;
            var lore=await Task.Run(() => FindLandsOfLore(previousLoreFolder));
            if (lore!=null)
            {
                if (closed || demo || imported!=null || loreConnecting) lore.Dispose();
                else { StartLandsOfLoreLive(lore); return; }
            }
            if (closed || demo || imported!=null) return;
            var candidate = await Task.Run(() => FindGame(Path.Combine(Path.GetDirectoryName(preferencesPath)!, "Eob3GogCheckpoints")));
            if (closed || demo || imported != null)
                candidate.Session?.Dispose();
            else
            {
                if (candidate.Session != null) SaveExploration();
                session?.Dispose();
                session = candidate.Session;
                if (session != null)
                {
                    ChangeGameScope(candidate.Title,(session as XeenSession)?.GameEdition,previousAlreadySaved:true);
                    if (candidate.Title == Game.BookOne && session is DosBoxEobSession bookOne)
                        BeginBookOneRun(bookOne.BookOneProcessKey);
                    else if (session is BookOneScummVmSession scummBookOne)
                        BeginBookOneRun(scummBookOne.ProcessKey);
                    else if (candidate.Title == Game.Gates && session is DosBoxEobSession gates)
                        BeginGatesRun(gates.GatesProcessKey);
                    else if (candidate.Title == Game.Mm3 && session is DosBoxEobSession terra)
                        BeginMm3Run(terra.Mm3ProcessKey);
                    else if (session is DosBoxEobSession.XeenDosSession xeenDos)
                        BeginXeenRun(xeenDos.ProcessKey);
                    else if (session is XeenSession { IsCombined: false } xeenScumm)
                        BeginXeenRun(xeenScumm.ProcessKey);
                    separateEobRunOnNextSample = true;
                }
            }
        }
        finally
        {
            scanning = false;
        }
    }

    private static (IEobLiveSession? Session, Game Title) FindGame(string aesopCheckpointRoot)
    {
        foreach (string name in new[] { "scummvm", "dosbox", "dosbox-x", "dosbox-staging", "dosbox-ece" })
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var process in processes)
                {
                    var games = name == "scummvm"
                        ? new[] { Game.BookOne, Game.Xeen, Game.Beholder, Game.DarkMoon }
                        : new[] { Game.Beholder, Game.DarkMoon, Game.MythDrannor, Game.Mm3, Game.BookOne, Game.Gates, Game.Xeen };
                    foreach (var game in games)
                    {
                        IEobLiveSession? candidate = (name == "scummvm", game) switch
                        {
                            (true, Game.Xeen) => XeenSession.TryConnect(process),
                            (true, Game.BookOne) => BookOneScummVmSession.TryConnect(process),
                            (true, Game.Beholder) => ScummVmLivePosition.TryConnect(process),
                            (true, _) => ScummVmLivePosition.TryConnectDarkMoon(process),
                            (false, Game.Beholder) => DosBoxEobSession.TryConnect(process),
                            (false, Game.DarkMoon) => DosBoxEobSession.TryConnectDarkMoon(process),
                            (false, Game.Mm3) => DosBoxEobSession.TryConnectMm3(process),
                            (false, Game.BookOne) => DosBoxEobSession.TryConnectBookOne(process),
                            (false, Game.Gates) => DosBoxEobSession.TryConnectGates(process),
                            (false, Game.Xeen) => DosBoxEobSession.XeenDosSession.Connect(process),
                            _ => DosBoxEobSession.TryConnectAesop(process, aesopCheckpointRoot)
                        };
                        if (candidate == null)
                            continue;
                        if (candidate.TryReadMap(out _, out _))
                            return (candidate, game);
                        candidate.Dispose();
                    }
                }
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }
        }
        return default;
    }

    private bool ShowExampleMapButton => demo || (!IsSeparateLibraryPreview &&
        !(live && position!=null) && !underkeepAutomatic &&
        !grimrockAutomatic && !SchickLiveMode && !StarLiveMode &&
        !RivaLiveMode && (!loreLiveMode || LoreDebugTools));

    private void Refresh()
    {
        int[] available = AvailableLevelIds();
        if (!levelIds.AsSpan().SequenceEqual(available))
            SetAvailableLevels(available, SelectedMap());
        DemoButton.Visibility = ShowExampleMapButton ? Visibility.Visible : Visibility.Collapsed;
        int level = demo ? demoLevel : SelectedMap() is > 0 and var activeMap ? activeMap
            : SchickLiveMode ? schickArea
            : starLast is { } starFrame ? starFrame.Area.Id
            : rivaLast is { } rivaFrame ? rivaFrame.Level
            : loreLiveMode ? loreLiveArea
            : imported != null && underkeepSavedLevel > 0 && imported.GetValueOrDefault(underkeepSavedLevel)?.Underkeep == true
                ? underkeepLiveLevel > 0 ? underkeepLiveLevel : underkeepSavedLevel
                : imported?.GetValueOrDefault(grimrockSavedLevel)?.Grimrock == true ? grimrockSavedLevel
                // Saved exploration is a manual preview, not a live map.
                : imported != null ? levelIds.FirstOrDefault() : (live ? position?.Level ?? 0 : 0);
        if (shownLevel != level)
            Overview.Fit();
        shownLevel = level;
        if (selectedLevel != shownLevel)
            selected = -1;
        UpdateCanvas(Overview, shownLevel);
        ApplyAtmosphereOptions();
        UpdateBackgroundOptionsForFog();
        UpdateMarkerToolsVisibility();
        MapQuickActions.Visibility = Overview.Map is { Tiles.Count: > 0 } ? Visibility.Visible : Visibility.Collapsed;
        bool mmTown=Overview.TownReferenceFor(Overview.Map)!=null;
        bool cityPlanEnabled=mmTown ? settings.MmTownPlan : settings.ThorwalCityPlan;
        ThorwalPlanButton.Visibility=mmTown || MapCanvas.SupportsThorwalCityPlan(Overview.Map) ? Visibility.Visible : Visibility.Collapsed;
        ThorwalPlanButton.Content=cityPlanEnabled ? Ui("Klassische Karte","Classic map") : Ui("Stadtplan","City plan");
        ThorwalPlanButton.ToolTip=cityPlanEnabled
            ? Ui("Zur klassischen Karte wechseln.","Switch to the classic map.")
            : Ui("Zur Stadtansicht wechseln.","Switch to the town plan.");
        System.Windows.Automation.AutomationProperties.SetName(ThorwalPlanButton,(string)ThorwalPlanButton.Content);
        CurrentMapButton.Visibility = !demo && (IsSeparateLibraryPreview ||
            (SelectedMap() > 0 && (live || imported is { Count: > 0 })))
            ? Visibility.Visible : Visibility.Collapsed;
        UpdateGameOptions();
        ConfigureLandsOfLoreTools();
        UpdateExplorationTools();
        MapHeading.Text = VisibleMapName(level);
        MapHeading.Visibility = string.IsNullOrWhiteSpace(MapHeading.Text) ? Visibility.Collapsed : Visibility.Visible;
        ApplyNotesVisibility();
        RefreshLegend();
        PartyButton.IsEnabled = Overview.Party >= 0 || (imported == null && live && position != null);
        GameHeading.Text = Overview.Map?.NoteProfile == SchicksalsklingeDosLive.Profile ? SchicksalsklingeDosLive.Title
            : Overview.Map?.NoteProfile == SternenschweifDosLive.Profile ? SternenschweifDosLive.Title
            : Overview.Map?.NoteProfile == RivaDosLive.Profile ? RivaDosLive.Title
            : Overview.Map?.NoteProfile == LandsOfLoreSave.Profile ? "Lands of Lore: The Throne of Chaos"
            : Overview.Map?.Underkeep == true ? "Underkeep"
            : Overview.Map?.Grimrock == true ? GrimrockTitle(Overview.Map)
            : !demo && (live || (imported != null && session != null)) ? GameTitleFor(game) : "";
        GameHeading.Visibility = GameHeading.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        bool arkaniaArchive=Overview.Map?.NoteProfile switch
        {
            SchicksalsklingeDosLive.Profile=>level!=schickArea,
            SternenschweifDosLive.Profile=>level!=starLast?.Area.Id,
            RivaDosLive.Profile=>level!=rivaLast?.Level,
            _=>false
        };
        Status.Text = arkaniaArchive ? Ui("Kartenbibliothek · erkundet","Map library · explored")
            : Overview.Map?.NoteProfile == SternenschweifDosLive.Profile ? StarStatus()
            : Overview.Map?.NoteProfile == RivaDosLive.Profile ? RivaStatus()
            : Overview.Map?.NoteProfile == SchicksalsklingeDosLive.Profile ? SchickStatus()
            : Overview.Map?.NoteProfile == LandsOfLoreSave.Profile
            ? LandsOfLoreStatus(level)
            : Overview.Map?.Grimrock == true ? GrimrockTitle(Overview.Map) + (grimrockAutomatic
            ? (grimrockLive != null ? Ui(" · Live-Position", " · Live position") : Ui(" · letzte Karte, keine Live-Position", " · last map, no live position"))
            : Ui(" · gespeicherter Kartenstand", " · Saved map"))
            : Overview.Map?.Underkeep == true ? "Underkeep" + (underkeepAutomatic
                ? (underkeepLiveLevel == level ? Ui(" · Live-Position", " · Live position") : Ui(" · letzte Karte, keine Live-Position", " · last map, no live position"))
                : Ui(" · gespeicherter Kartenstand", " · Saved map"))
            : demo ? Ui("Beispielkarte", "Example map")
            : imported != null ? (imported.GetValueOrDefault(level)?.Title != null
                ? Ui("Kartenvorschau · Erics Kartenbuch", "Map preview · Eric's map book")
                : Ui("Kartenbuch · lokale Vorschau", "Map book · Local preview"))
            : live && position != null
            ? $"Live · {(session is DosBoxEobSession or DosBoxEobSession.XeenDosSession ? "DOSBox" : "ScummVM")} · {MapLabel(position.Level)} · {Ui("Feld", "Tile")} {Coordinates(position.Level, position.Block)}"
            : Overview.Map != null ? Ui("Gespeicherte Karte · keine Livekarte", "Saved map · not live")
            : riva?.IsOpen==true ? Ui("Riva erkannt · warte auf die Hafenstadt", "Riva detected · waiting for the city")
            : star?.IsOpen==true ? Ui("Sternenschweif erkannt · warte auf eine unterstützte Karte", "Star Trail detected · waiting for a supported map")
            : schick?.IsOpen==true ? Ui("Schicksalsklinge erkannt · warte auf eine aktive Gruppe", "Blade of Destiny detected · waiting for an active party")
            : session != null ? Ui("Warte auf eine geladene Partie.", "Waiting for a loaded game.")
            : Ui("Noch kein Spiel gefunden.", "No game detected yet.");
        if (!demo && (imported == null || underkeepAutomatic) && underkeepProcessId != 0
            && Overview.Map?.Grimrock != true && !live)
        {
            if (Overview.Map?.Underkeep != true)
                Status.Text = Ui("Underkeep erkannt · warte auf eine geladene Partie", "Underkeep detected · Waiting for a loaded game");
            if (underkeepConnectionReason is { } reason)
                Status.Text += " · " + reason;
        }

        bool waitingForMap = level == 0 && Overview.Map == null;
        Overview.Visibility = waitingForMap ? Visibility.Hidden : Visibility.Visible;
        WaitingForMapNotice.Visibility = waitingForMap ? Visibility.Visible : Visibility.Collapsed;
        if (waitingForMap)
            WaitingForMapNotice.Text = Status.Text + "\n" + Ui(
                "Starte ein unterstütztes Spiel und lade eine Partie, um die Livekarte anzuzeigen.",
                "Start a supported game and load a save to see the live map.");

        ShowSelection();
        UpdateNoteSearch();
    }

    private string? VisibleMapName(int level)
    {
        if (Overview.Map is not { Tiles.Count: > 0 } map)
            return null;
        if (demo)
            return level == 2 ? Ui("Das untere Archiv", "The lower archive") : Ui("Das alte Gewölbe", "The old vault");
        if (XeenSession.IsSurface(level))
            return XeenMapLabel(level);
        // A live adapter may know the level ID before (or without ever) supplying a name.
        // In that case the roll still says where the party is, without guessing a title.
        string? title = map.LocalTitle(MapTitleUsesEnglish(map));
        if (string.IsNullOrWhiteSpace(title))
            title = map.Reference?.LocalTitle(game is Game.Mm3 or Game.Xeen ? settings.EnglishUi : settings.EnglishNotes);
        if (!string.IsNullOrWhiteSpace(title))
            return title;
        if (imported == null)
        {
            if (game == Game.DarkMoon)
                return DarkMoonAreaNames.ForLevel(level, settings.EnglishUi) ?? Ui($"Ebene {level}", $"Level {level}");
            if (game == Game.Gates)
                return GatesAreaNames.ForLevel(level, settings.EnglishUi) ?? Ui($"Gebiet {level}", $"Area {level}");
            if (game == Game.BookOne)
                return BookOneDosMap.KnownTitle(level, settings.EnglishUi) ?? Ui($"Gebiet {level}", $"Area {level}");
            if (game == Game.Mm3)
                return MapBookImport.LoadMm3Maps().GetValueOrDefault(level)?.LocalTitle(settings.EnglishUi)
                    ?? Ui($"Karte {level}", $"Map {level}");
            if (game == Game.Xeen)
                return MapBookImport.LoadXeenMaps().GetValueOrDefault(level)?.LocalTitle(settings.EnglishUi)
                    ?? Ui($"Karte {level % 256}", $"Map {level % 256}");
        }
        return map.NoteProfile is LandsOfLoreSave.Profile or RivaDosLive.Profile or SchicksalsklingeDosLive.Profile or SternenschweifDosLive.Profile
            ? Ui($"Gebiet {level}", $"Area {level}") : Ui($"Ebene {level}", $"Level {level}");
    }

    private void UpdateCanvas(MapCanvas canvas, int level)
    {
        canvas.LiveDarkMoonHintContext = HasLiveEobNotes && game == Game.DarkMoon && position?.Level == level;
        if (!canvas.LiveDarkMoonHintContext) canvas.ClearDarkMoonHint();
        canvas.LiveBeholderHintContext = HasLiveEobNotes && !IsSeparateLibraryPreview &&
            game == Game.Beholder && position?.Level == level;
        canvas.LiveMythDrannorHintContext = HasLiveEobNotes && !IsSeparateLibraryPreview &&
            game == Game.MythDrannor && position?.Level == level;
        if (!canvas.LiveBeholderHintContext && !canvas.LiveMythDrannorHintContext) canvas.ClearBeholderHint();
        canvas.Map = MapForLevel(level);
        // Keep the town art separate from notes/geometry. An original book
        // tile never enlarges the explored footprint of a live or saved map.
        canvas.MmTownPlanEnabled = settings.MmTownPlan;
        canvas.MmTownReference = !demo && (imported==null || IsSeparateLibraryPreview && canvas.Map?.NoteProfile==null) && canvas.Map!=null
            ? game switch
            {
                Game.Mm3 when MmTownPlan.IsTerraTown(level) => MapBookImport.LoadMm3Maps().GetValueOrDefault(level),
                Game.Xeen when MmTownPlan.IsXeenTown(level) => MapBookImport.LoadXeenMaps().GetValueOrDefault(level),
                _ => null
            } : null;
        canvas.ThorwalCityPlan = settings.ThorwalCityPlan;
        canvas.FitInset = demo ? 34 : 12;
        DetailViewButton.Visibility = canvas.Map?.Underkeep == true ? Visibility.Visible : Visibility.Collapsed;
        if (!demo && imported == null && game == Game.Xeen && level == 28 && canvas.Map is { Reference: null } vertigo)
            vertigo.Reference = MapBookImport.LoadXeenMaps()[28];
        // The Castleview wooden door was matched on both sides in the native game.
        // Do not import the reference book's other fixtures or clues into its live map.
        if ((IsXeenDosRun || standaloneXeenEdition == XeenSession.Edition.Darkside) &&
            !demo && imported == null && level == 285 && canvas.Map is { } castleview)
            castleview.VerifiedXeenDoorLayout = true;
        canvas.Party = demo ? (level == 1 ? DemoPartyBlock : -1) : imported == null && position?.Level == level ? position.Block : canvas.Map?.PreviewParty ?? -1;
        canvas.PartyDirectionUnknown = !demo && canvas.Map?.NoteProfile == SternenschweifDosLive.Profile &&
            starLast is { Facing: null } starPose && starPose.Area.Id==level;
        bool rivaMap=!demo && canvas.Map?.NoteProfile==RivaDosLive.Profile;
        var cityPose=rivaMap && rivaLast?.Level==level ? rivaLast:null;
        var rivaView=rivaMap ? cityPose ?? rivaVisited.GetValueOrDefault(level) : null;
        canvas.RivaSchematic = rivaMap && settings.RivaCompanionDungeonMap &&
            RivaDosLive.SupportsCompanionDungeonMap(level-1);
        canvas.RivaArtwork = rivaMap && !canvas.RivaSchematic ? rivaArtwork.GetValueOrDefault(level) : null;
        canvas.RivaPlaces = rivaView?.AreaId==14
            ? riva?.CryptSymbols.Visible(rivaView,settings.EnglishUi) ?? []
            : rivaView?.AreaId is 2 or 3 ? riva?.SecondSewerGates.Visible(rivaView,settings.EnglishUi) ?? []
            : rivaView?.AreaId==0
                ? cityPose!=null ? rivaPlaces : riva?.Landmarks.Where(p=>RivaCityLandmarks.IsExplored(p,rivaView.Fog)).ToArray() ?? []
                : [];
        canvas.PreciseParty=cityPose is { } pose ? new Point(pose.X,pose.Y):null;
        canvas.PartyBearing=cityPose is { } heading ? RivaBearing(heading.Angle):null;
        canvas.Facing = demo ? DungeonFacing.East
            : canvas.Map is { } preview && (preview.Underkeep || preview.Grimrock || preview.NoteProfile==SternenschweifDosLive.Profile || (preview.NoteProfile == LandsOfLoreSave.Profile || preview.NoteProfile == SchicksalsklingeDosLive.Profile)) ? preview.PreviewFacing
            : position?.Facing ?? DungeonFacing.North;
        if (underkeepAutomatic && underkeepPosition is { } sample && canvas.Map is { Underkeep: true } map)
        {
            canvas.Party = level == underkeepLiveLevel
                ? (sample.Y - map.OriginY) * map.Width + sample.X - map.OriginX : -1;
            canvas.Facing = sample.Facing;
        }
        canvas.Selection = selectedLevel == level ? selected : -1;
        canvas.InvalidateVisual();
    }

    private void FitMap(object sender, RoutedEventArgs e)
    {
        StopFollowing();
        Overview.Fit();
    }

    private void ShowMapDetail(object sender, RoutedEventArgs e)
    {
        Overview.ShowDetail();
        if (!Overview.FollowParty && Overview.Party >= 0)
            CenterParty(sender, e);
    }

    private void CenterParty(object sender, RoutedEventArgs e)
    {
        if (Overview.FollowParty)
        {
            StopFollowing();
            return;
        }
        if (!demo && (imported == null || underkeepAutomatic || grimrockAutomatic || loreLiveMode || SchickLiveMode) && Levels.SelectedIndex != 0)
            Levels.SelectedIndex = 0;
        Overview.CenterParty();
        Overview.FollowParty = true;
        PartyButton.Content = Ui("Folgen beenden", "Stop following");
    }

    private void StopFollowing()
    {
        if (Overview?.FollowParty != true)
            return;
        Overview.CenterParty();
        Overview.FollowParty = false;
        PartyButton.Content = Ui("Gruppe folgen", "Follow party");
    }

    private void SelectLevel(object sender, SelectionChangedEventArgs e)
    {
        if (updatingLevels || loreUpdatingLevels || schickUpdatingLevels) return;
        StopFollowing();
        Refresh();
    }
    private void SelectTile(int level, int block)
    {
        selectedLevel = level;
        selected = block;
        FieldPanel.Visibility = Visibility.Visible;
        Refresh();
    }
    private void CloseFieldPanel() => FieldPanel.Visibility = Visibility.Collapsed;

    private void OpenMarkerMenu(int block)
    {
        int level = shownLevel;
        if (level == Grimrock2Save.WorldMapLevel)
        {
            SelectTile(level, block);
            return;
        }
        if (BuildMarkerMenu(level, block) is { } menu)
            menu.IsOpen = true;
    }

    internal ContextMenu? BuildMarkerMenu(int level, int block)
    {
        if (level == Grimrock2Save.WorldMapLevel || MapForLevel(level) is not { } map || !map.Tiles.Contains(block))
            return null;
        var menu = new ContextMenu { PlacementTarget = Overview, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(ItemsControl parent, string label, Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => action();
            parent.Items.Add(item);
        }
        var symbols = new MenuItem { Header = Ui("Symbol setzen", "Set symbol") };
        menu.Items.Add(symbols);
        Add(symbols, Ui("Notizsymbol", "Note icon"), () => ChangeMarker(0));
        for (int i = 1; i < NoteCategories.Length; i++)
        {
            int category = i;
            Add(symbols, NoteCategoryLabel(NoteCategories[i], settings.EnglishUi), () => ChangeMarker(category));
        }
        if (HasPersonalNoteMarker(map, block))
            Add(menu, Ui("Notiz bearbeiten", "Edit note"), () =>
            {
                SelectTile(level, block);
                Note.Focus();
                Note.CaretIndex = Note.Text.Length;
            });
        if (map.Notes.ContainsKey(block))
            Add(menu, Ui("Notiztext löschen", "Delete note text"), () =>
            {
                SelectTile(level, block);
                RemoveNote(this, new RoutedEventArgs());
                CloseFieldPanel();
            });
        if (HasPersonalNoteMarker(map, block))
            Add(menu, map.Notes.ContainsKey(block) ? Ui("Symbol und Notiz entfernen", "Remove symbol and note")
                : Ui("Symbol löschen", "Delete symbol"), () => DeletePersonalMarker(level, block));
        return menu;

        void ChangeMarker(int category)
        {
            SetTileCategory(level, block, category);
            CloseFieldPanel();
        }
    }

    private void TogglePin(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        PinButton.Content = Topmost ? Ui("Angeheftet", "Pinned") : Ui("Vordergrund", "Always on top");
    }
    private void ToggleDemo(object sender, RoutedEventArgs e)
    {
        if (underkeepAutomatic || grimrockAutomatic || SchickLiveMode)
            return;
        StopFollowing();
        bool backToLive = demo || imported != null;
        StopLandsOfLoreLive();
        imported = null;
        if (backToLive)
        {
            underkeepStamp = default;
            nextUnderkeepScan = default;
            nextGrimrockScan = default;
        }
        demo = !backToLive;
        demoLevel = 1;
        selected = -1;
        DemoButton.Content = demo ? Ui("Zur Live-Karte", "Back to live map") : Ui("Beispielkarte", "Example map");
        Levels.IsEnabled = !demo;
        if (backToLive) UpdateLevels();
        Refresh();
    }
    private string MapLabelForReference(LevelMap map, Game title) => title == Game.Xeen
        ? XeenMapLabel(map.Level, map.LocalTitle(settings.EnglishUi))
        : map.LocalTitle(title == Game.Mm3 ? settings.EnglishUi : settings.EnglishNotes) ?? $"{Ui("Karte", "Map")} {map.Level}";

    private LevelMap? libraryPreview;
    private bool IsSeparateLibraryPreview => libraryPreview != null &&
        imported is { Count: 1 } && ReferenceEquals(imported.GetValueOrDefault(libraryPreview.Level), libraryPreview);

    private void ReturnToCurrentMap(object sender, RoutedEventArgs e)
    {
        if (demo || CurrentMapButton.Visibility != Visibility.Visible)
            return;
        StopFollowing();
        if (IsSeparateLibraryPreview)
        {
            // Only temporary library previews are disposable. Native/other
            // adapters keep their map collection and continue the live session.
            imported = null;
            DemoButton.Content = Ui("Beispielkarte", "Example map");
        }
        libraryPreview = null;
        selected = -1;
        CloseFieldPanel();
        UpdateLevels();
        Overview.Fit();
        Refresh();
    }

    internal MapLibraryWindow.Entry[] EobLibraryEntries()
    {
        var current = AvailableLevelIds().Select(level =>
            new MapLibraryWindow.Entry(level, $"{Ui("Erkundet", "Explored")} · {MapLabel(level)}", true));
        var archive = CurrentExploration.Maps.Where(entry => entry.Value.Tiles.Length > 0 &&
            (!maps.TryGetValue(entry.Key, out var currentMap) ||
             classicUnverifiedLevels.Contains(entry.Key) || !currentMap.Tiles.SetEquals(entry.Value.Tiles) ||
             CurrentExploration.Notes.Keys.Any(key => key.StartsWith($"{entry.Key}:", StringComparison.Ordinal)) ||
             CurrentExploration.Categories.Keys.Any(key => key.StartsWith($"{entry.Key}:", StringComparison.Ordinal))))
            .OrderBy(entry => entry.Key)
            .Select(entry => new MapLibraryWindow.Entry(entry.Key,
                $"{Ui("Archiv", "Archive")} · {MapLabel(entry.Key)}", true, Archived: true));
        return current.Concat(archive).ToArray();
    }

    private void OpenMapLibrary(object sender, RoutedEventArgs e)
    {
        if (imported != null && Overview.Map?.NoteProfile == SternenschweifDosLive.Profile)
        {
            OpenImportedGameLibrary(SternenschweifDosLive.Title);
            return;
        }
        if (imported != null && Overview.Map?.NoteProfile == SchicksalsklingeDosLive.Profile)
        {
            OpenImportedGameLibrary(SchicksalsklingeDosLive.Title);
            return;
        }

        if (imported != null && Overview.Map?.NoteProfile == RivaDosLive.Profile)
        {
            OpenImportedGameLibrary(RivaDosLive.Title);
            return;
        }

        if (imported != null && Overview.Map?.NoteProfile == LandsOfLoreSave.Profile)
        {
            OpenImportedGameLibrary("Lands of Lore: The Throne of Chaos");
            return;
        }

        if (imported is { Count: > 0 } && imported.Values.All(map => map.Underkeep))
        {
            OpenImportedGameLibrary("Underkeep");
            return;
        }
        if (imported is { Count: > 0 } && imported.Values.All(map => map.Grimrock))
        {
            OpenImportedGameLibrary(GrimrockTitle(imported.Values.First()));
            return;
        }

        if (!live)
        {
            MessageBox.Show(this,
                Ui("Es wurde noch kein Spiel geladen, für das Karten angezeigt werden können.",
                    "No game has been loaded yet that the mapper can show maps for."),
                Ui("Kartenbibliothek", "Map library"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SaveExploration();
        var title = game;
        var exploration = CurrentExploration;
        bool splitArchive = UsesXeenDraft || title is Game.Beholder or Game.DarkMoon or Game.MythDrannor or Game.BookOne or Game.Gates or Game.Mm3;
        var referenceMaps = title switch
        {
            Game.Xeen => MapBookImport.LoadXeenMaps(),
            Game.Mm3 => MapBookImport.LoadMm3Maps(),
            _ => null
        };
        var entries = UsesXeenDraft ? XeenLibraryEntries() :
            splitArchive ? (title == Game.Mm3 ? Mm3LibraryEntries() : EobLibraryEntries()) : (referenceMaps?.Values.Where(map => title != Game.Xeen || XeenSession.IncludesLevel(standaloneXeenEdition,map.Level)).Select(map =>
                new MapLibraryWindow.Entry(map.Level, $"{Ui("Referenz", "Reference")} · {MapLabelForReference(map, title)}", AlternateLabel: title == Game.Xeen ? XeenLibraryLabel(map.Level, !settings.EnglishUi) : map.LocalTitle(!settings.EnglishUi)))
                ?? Enumerable.Empty<MapLibraryWindow.Entry>())
            .Concat(exploration.Maps.Keys.Order().Select(level => new MapLibraryWindow.Entry(level,
                title == Game.Xeen ? $"{Ui("Erkundet", "Explored")} · {XeenMapLabel(level)}"
                    : $"{Ui("Erkundet", "Explored")} · {MapLabel(level)}", true,
                AlternateLabel: title == Game.Xeen ? XeenLibraryLabel(level, !settings.EnglishUi) : null)))
            .ToArray();
        var picker = new MapLibraryWindow(GameTitleFor(title), entries, settings.EnglishUi, hideReferencesByDefault: title is Game.Mm3 or Game.Xeen) { Owner = this };
        if (picker.ShowDialog() != true || picker.SelectedMap is not { } entry)
            return;

        if (splitArchive && entry.Explored && !entry.Archived)
        {
            if (!AvailableLevelIds().Contains(entry.Level))
                return;
            StopFollowing();
            CloseFieldPanel();
            UpdateLevels(entry.Level);
            Overview.Fit();
            Refresh();
            return;
        }

        var preview = entry.Explored
            ? RestoreMap(exploration, entry.Level, exploration.Maps[entry.Level])
            : referenceMaps![entry.Level].WithPersonalNotes();
        if (entry.Explored || title is not (Game.Mm3 or Game.Xeen)) RestoreNotes(exploration, entry.Level, preview);
        ShowLibraryPreview(preview);
    }

    private void ShowLibraryPreview(LevelMap preview)
    {
        libraryPreview = preview;
        StopFollowing();
        underkeepAutomatic = false;
        imported = new() { [preview.Level] = preview };
        demo = false;
        selected = -1;
        Levels.IsEnabled = true;
        UpdateLevels(preview.Level);
        DemoButton.Content = Ui("Zur Live-Karte", "Back to live map");
        Refresh();
    }

    private static string GrimrockTitle(LevelMap map) => map.Grimrock2 ? "Legend of Grimrock 2" : "Legend of Grimrock";

    private MapLibraryWindow? importedLibrary;
    private void CloseImportedLibrary()=>importedLibrary?.Close();

    private void OpenImportedGameLibrary(string title)
    {
        var entries = ImportedLibraryEntries();
        var picker = new MapLibraryWindow(title, entries, settings.EnglishUi) { Owner = this };
        importedLibrary=picker;
        try
        {
            if(picker.ShowDialog()==true && picker.SelectedMap is {} entry &&
               imported?.ContainsKey(entry.Level)==true && Array.IndexOf(levelIds,entry.Level) is >=0 and var index)
                Levels.SelectedIndex=index+1;
        }
        finally { importedLibrary=null; }
    }

    internal MapLibraryWindow.Entry[] ImportedLibraryEntries() => imported!.Values
            .Where(map => map.Tiles.Count > 0)
            .Select(map => new MapLibraryWindow.Entry(map.Level, MapLabel(map.Level), true,
                map.LocalTitle(!MapTitleUsesEnglish(map))))
            .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    private static IEnumerable<string> UnderkeepFolders()
    {
        string users = Path.Combine(UnderkeepSave.SteamRoot(), "userdata");
        if (!Directory.Exists(users))
            yield break;
        foreach (string profile in Directory.EnumerateDirectories(users))
        {
            string remote = Path.Combine(profile, "2411200", "remote");
            if (Directory.Exists(remote))
                yield return remote;
        }
    }

    private async void PollUnderkeep()
    {
        if (scanningUnderkeep || DateTime.UtcNow < nextUnderkeepScan)
            return;
        scanningUnderkeep = true;
        nextUnderkeepScan = DateTime.UtcNow.AddSeconds(2);
        var previous = underkeepStamp;
        var liveSample = underkeepConnection?.Read();
        var liveFog = liveSample == null ? null : underkeepConnection?.ReadFog(liveSample);
        bool hasLiveReader = underkeepConnection != null;
        try
        {
            var result = await Task.Run(() =>
            {
                var processes = Process.GetProcessesByName("underkeep");
                int pid = processes.Length == 1 ? processes[0].Id : 0;
                foreach (var process in processes) process.Dispose();
                if (pid == 0 || hasLiveReader && (liveSample == null || liveFog == null))
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0, false);
                var files = UnderkeepFolders().SelectMany(folder => Directory.EnumerateFiles(folder, "save_*"))
                    .Select(path => new FileInfo(path)).OrderByDescending(file => file.LastWriteTimeUtc)
                    .Take(64).ToArray();
                var stamps = files.Select(file => (file.FullName, file.LastWriteTimeUtc, file.Length)).ToHashSet();
                foreach (var stale in underkeepSaveCandidates.Keys.Where(stamp => !stamps.Contains(stamp)).ToArray())
                    underkeepSaveCandidates.Remove(stale);
                var matches = new List<(string Path, DateTime Modified, long Length)>();
                foreach (var file in files)
                {
                    var stamp = (file.FullName, file.LastWriteTimeUtc, file.Length);
                    try
                    {
                        if (!underkeepSaveCandidates.TryGetValue(stamp, out var saved))
                        {
                            saved = UnderkeepSave.Probe(file.FullName);
                            underkeepSaveCandidates[stamp] = saved;
                        }
                        if (!hasLiveReader || UnderkeepSave.Matches(saved, liveSample!, liveFog!))
                            matches.Add(stamp);
                        if (!hasLiveReader && matches.Count>0) break;
                    }
                    catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or FormatException) {}
                }
                if (matches.Count>1)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0, true);
                if (matches.Count==0 || matches[0]==previous)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0, false);
                var selected = matches[0];
                var loaded = UnderkeepSave.Load(selected.Path, bindNotes: true);
                var after = new FileInfo(selected.Path);
                if (after.LastWriteTimeUtc!=selected.Modified || after.Length!=selected.Length)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0, false);
                return (pid, selected, (Dictionary<int, LevelMap>?)loaded.Maps, loaded.Current, false);
            });
            if (closed || demo || (imported != null && !underkeepAutomatic))
                return;
            bool statusChanged = underkeepProcessId != result.Item1;
            if (statusChanged)
            {
                underkeepConnection?.Dispose();
                underkeepConnection = null;
                underkeepPosition = null;
                underkeepLiveLevel = 0;
                underkeepSavedLevel = 0;
                underkeepProcessId = result.Item1;
                underkeepConnectionReason = null;
                underkeepStamp = default;
                nextUnderkeepConnect = default;
            }
            if (underkeepProcessId != 0 && underkeepConnection == null && DateTime.UtcNow >= nextUnderkeepConnect)
            {
                nextUnderkeepConnect = DateTime.UtcNow.AddSeconds(15);
                var (connection, reason) = await Task.Run(() =>
                {
                    try
                    {
                        using var process = Process.GetProcessById(result.Item1);
                        var candidate = UnderkeepLive.Connect(process, out string? failure);
                        return (candidate, failure);
                    }
                    catch (ArgumentException) { return ((UnderkeepLive?)null, "Spielprozess nicht mehr verfügbar"); }
                });
                if (closed || demo || (imported != null && !underkeepAutomatic))
                {
                    connection?.Dispose();
                    return;
                }
                underkeepConnection = connection;
                statusChanged |= underkeepConnectionReason != reason;
                underkeepConnectionReason = reason;
            }
            if (result.Item1 == 0)
            {
                underkeepStamp = default;
                underkeepBoundProfile = null;
                underkeepDraftNotes = new();
                if (underkeepAutomatic)
                {
                    underkeepAutomatic = false;
                    imported = null;
                    DemoButton.Content = Ui("Beispielkarte", "Example map");
                    UpdateLevels();
                    Refresh();
                }
                else if (statusChanged)
                    Refresh();
                return;
            }
            if (statusChanged)
            {
                underkeepBoundProfile = null;
                underkeepDraftNotes = new();
                if (underkeepAutomatic && underkeepConnection != null)
                {
                    imported = null;
                    underkeepAutomatic = false;
                    UpdateLevels();
                }
            }
            var currentSample = underkeepConnection?.Read();
            bool stillMatches = hasLiveReader && liveSample != null && currentSample == liveSample &&
                underkeepConnection?.ReadFog(liveSample) is { } currentFog && currentFog.SetEquals(liveFog!);
            if (result.Item5 && stillMatches && underkeepBoundProfile != null)
            {
                // A position/fog match cannot distinguish these slots. Do not retain
                // the previous slot's personal notes or archived rooms as active.
                imported = null;
                underkeepBoundProfile = null;
                underkeepStamp = default;
                underkeepDraftNotes = new();
                underkeepAppliedFog = null;
                underkeepSavedLevel = 0;
                UpdateLevels();
                ApplyUnderkeepPosition(liveSample);
            }
            else if (result.Item3 != null && (hasLiveReader ? stillMatches : underkeepConnection==null))
            {
                underkeepStamp = result.Item2;
                underkeepAutomatic = true;
                ShowUnderkeep(result.Item3, result.Item4);
            }
            else if (statusChanged)
                Refresh();
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or FormatException)
        {
            // Steam can replace a save while it is being read. Keep the last valid preview and retry.
        }
        finally
        {
            scanningUnderkeep = false;
        }
    }

    private void UpdateUnderkeepPosition()
    {
        ApplyUnderkeepPosition(underkeepConnection?.Read());
    }

    private void ApplyUnderkeepPosition(UnderkeepLive.Sample? sample)
    {
        LevelMap? map = sample == null ? null : imported?.Values
            .FirstOrDefault(candidate => candidate.UnderkeepLevelName == sample.LevelName
                && candidate.UnderkeepBounds == sample.Bounds);
        bool changed = false;
        if (map == null && sample?.LevelName is { Length: > 0 } name
            && imported?.Values.Any(candidate => candidate.UnderkeepLevelName == name) != true)
        {
            int selection = SelectedMap();
            bool follow = Overview.FollowParty && underkeepAutomatic;
            imported ??= new Dictionary<int, LevelMap>();
            map = UnderkeepSave.CreateLiveMap(imported.Keys.DefaultIfEmpty(0).Max() + 1, sample);
            if (underkeepBoundProfile != null) map = map.WithPersonalNotes(underkeepBoundProfile, "Underkeep");
            RestoreNotes(NoteStore(map), map.Level, map);
            imported.Add(map.Level, map);
            underkeepAutomatic = true;
            if (underkeepSavedLevel == 0 || !imported.ContainsKey(underkeepSavedLevel))
                underkeepSavedLevel = map.Level;
            UpdateLevels(selection);
            if (follow)
            {
                Overview.FollowParty = true;
                PartyButton.Content = Ui("Folgen beenden", "Stop following");
            }
            changed = true;
        }
        if (map == null)
            sample = null;
        else if (sample != null)
        {
            var fog = underkeepConnection?.ReadFog(sample);
            if (fog != null && (!ReferenceEquals(fog, underkeepAppliedFog) || sample != underkeepPosition))
            {
                changed |= ApplyUnderkeepFog(map, sample, fog);
                underkeepAppliedFog = fog;
            }
            else if (fog == null)
            {
                int block = (sample.Y - map.OriginY) * map.Width + sample.X - map.OriginX;
                changed |= map.Tiles.Add(block);
                underkeepAppliedFog = null;
            }
        }

        int level = map?.Level ?? 0;
        if (!changed && sample == underkeepPosition && level == underkeepLiveLevel)
        {
            TrackNativeTransitions();
            return;
        }
        underkeepPosition = sample;
        underkeepLiveLevel = level;
        Refresh();
    }

    internal static bool ApplyUnderkeepFog(LevelMap map, UnderkeepLive.Sample sample, IReadOnlySet<(int X, int Y)> fog)
    {
        int Block(int x, int y) => (y - map.OriginY) * map.Width + x - map.OriginX;
        int party = Block(sample.X, sample.Y);
        var visible = new HashSet<int>(fog.Count + 1) { party };
        foreach (var (x, y) in fog)
        {
            if ((long)x - map.OriginX < 0 || (long)x - map.OriginX >= map.Width
                || (long)y - map.OriginY < 0 || (long)y - map.OriginY >= map.Height)
                continue;
            int block = Block(x, y);
            if (!map.UnderkeepSolidTiles.Contains(block))
                visible.Add(block);
        }
        if (map.Tiles.SetEquals(visible))
            return false;
        map.Tiles.Clear();
        map.Tiles.UnionWith(visible);
        return true;
    }

    private void ShowUnderkeep(Dictionary<int, LevelMap> preview, int current)
    {
        bool follow = Overview.FollowParty && imported?.GetValueOrDefault(shownLevel)?.Underkeep == true;
        int selectedLevel = 0;
        if (!follow && SelectedMap() > 0 && imported?.GetValueOrDefault(shownLevel) is { Underkeep: true } previous)
            selectedLevel = preview.Values.FirstOrDefault(map => map.Title == previous.Title)?.Level ?? 0;
        StopFollowing();
        underkeepPosition = null;
        underkeepLiveLevel = 0;
        underkeepSavedLevel = current;
        underkeepBoundProfile = preview.GetValueOrDefault(current)?.NoteProfile;
        underkeepAppliedFog = null;
        underkeepConnection?.ResetFog();
        imported = preview;
        foreach (var (level, map) in preview)
            RestoreNotes(NoteStore(map), level, map);
        demo = false;
        selected = -1;
        Levels.IsEnabled = true;
        UpdateLevels(selectedLevel);
        DemoButton.Content = Ui("Zur Live-Karte", "Back to live map");
        Refresh();
        if (follow && Overview.Party >= 0 && !Overview.FollowParty)
            CenterParty(this, new RoutedEventArgs());
    }

    private void ShowGrimrock(GrimrockSave.Snapshot snapshot)
    {
        bool continuing = grimrockAutomatic;
        int mapSelection = continuing ? SelectedMap() : 0;
        bool follow = continuing && Overview.FollowParty;
        StopFollowing();
        underkeepAutomatic = false;
        grimrockAutomatic = true;
        imported = snapshot.Maps;
        foreach (var (level, map) in imported)
            RestoreNotes(NoteStore(map), level, map);
        grimrockSavedLevel = snapshot.Level;
        demo = false;
        selected = -1;
        Levels.IsEnabled = true;
        UpdateLevels(mapSelection);
        DemoButton.Content = Ui("Zur Live-Karte", "Back to live map");
        Refresh();
        if (follow && Overview.Party >= 0)
            CenterParty(this, new RoutedEventArgs());
    }

    private bool CanUseGrimrockAutomatically => !closed && !demo && (grimrockAutomatic || (imported == null && !live));

    private async void PollGrimrock()
    {
        if (scanningGrimrock || DateTime.UtcNow < nextGrimrockScan)
            return;
        scanningGrimrock = true;
        nextGrimrockScan = DateTime.UtcNow.AddSeconds(2);
        try
        {
            bool running = await Task.Run(() => ProcessRunning("grimrock2") || ProcessRunning("grimrock"));
            if (!CanUseGrimrockAutomatically)
                return;
            if (IsGrimrockViewBusy)
            {
                nextGrimrockScan = default;
                return;
            }
            if (!running)
            {
                if (!grimrockAutomatic)
                    return;
                grimrockAutomatic = false;
                KeepGrimrockOneDraft();
                grimrockOneOrigin=null;
                grimrockConnection?.Dispose();
                grimrockConnection = null;
                grimrockLive = null;
                lastGrimrockSample = default;
                nextGrimrockConnect = default;
                imported = null;
                DemoButton.Content = Ui("Beispielkarte", "Example map");
                UpdateLevels();
                Refresh();
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            // A save may still be in flight. Keep the last valid map and retry.
        }
        finally
        {
            scanningGrimrock = false;
        }
    }

    private static bool ProcessRunning(string name)
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes)
            process.Dispose();
        return processes.Length != 0;
    }

    private async void PollGrimrockLive()
    {
        if (grimrockConnection != null)
        {
            if (grimrockConnection.Read() is { } sample &&
                !(sample.SecondGame && (string.IsNullOrWhiteSpace(sample.Title) || sample.Title=="Unnamed")))
            {
                lastGrimrockSample = DateTime.UtcNow;
                if (!grimrockAutomatic)
                {
                    StopFollowing();
                    grimrockAutomatic = true;
                    imported = new Dictionary<int, LevelMap>();
                    Levels.IsEnabled = true;
                }
                ApplyGrimrockLive(sample);
                return;
            }
            if (DateTime.UtcNow - lastGrimrockSample < TimeSpan.FromSeconds(2))
                return;
            grimrockConnection.Dispose();
            grimrockConnection = null;
            grimrockLive = null;
            nextGrimrockConnect = default;
            Refresh();
        }

        if (connectingGrimrock || DateTime.UtcNow < nextGrimrockConnect)
            return;
        connectingGrimrock = true;
        nextGrimrockConnect = DateTime.UtcNow.AddSeconds(10);
        try
        {
            var connection = await Task.Run(() =>
            {
                var processes = Process.GetProcessesByName("grimrock2");
                if (processes.Length == 0)
                    processes = Process.GetProcessesByName("grimrock");
                try
                {
                    return processes.Length == 1 ? GrimrockLive.Connect(processes[0]) : null;
                }
                finally
                {
                    foreach (var process in processes)
                        process.Dispose();
                }
            });
            if (!CanUseGrimrockAutomatically)
                connection?.Dispose();
            else
            {
                grimrockConnection = connection;
                lastGrimrockSample = DateTime.UtcNow;
            }
        }
        finally
        {
            connectingGrimrock = false;
        }
    }

    private void ApplyGrimrockLive(GrimrockLive.Sample sample)
    {
        var previous = grimrockLive;
        if(previous==null || previous.SecondGame!=sample.SecondGame || previous.PartyIdentity!=sample.PartyIdentity)
        {
            CloseImportedLibrary();
            CloseFieldPanel();
            StartGrimrockOneSession(sample);
            imported?.Clear();
            previous=null;
        }
        PollGrimrockOneCheckpoints(sample);
        bool sameLiveMap = previous?.MapIdentity == sample.MapIdentity && previous.Level == sample.Level
            && previous.SecondGame == sample.SecondGame && previous.Region == sample.Region;
        bool sameGrid = sameLiveMap && (sample.SecondGame
                ? previous!.Cells.AsSpan().SequenceEqual(sample.Cells)
                : GrimrockSave.SameVisibleGrid(previous!.Cells, sample.Cells))
            && previous.Features.AsSpan().SequenceEqual(sample.Features);
        if (sameGrid && previous!.Block == sample.Block && previous.Facing == sample.Facing
            && imported?.GetValueOrDefault(sample.Level)?.PreviewParty == sample.Block)
        {
            grimrockLive = sample;
            TrackNativeTransitions();
            return;
        }
        if (imported == null)
            return;
        if (imported.Count != 0 && imported.Values.First().Grimrock2 != sample.SecondGame)
        {
            StopFollowing();
            imported.Clear();
        }
        var current = imported.GetValueOrDefault(sample.Level);
        bool needsMapRefresh = !sameGrid || current == null || current.PreviewParty != previous!.Block;
        if (needsMapRefresh)
        {
            LevelMap replacement;
            try
            {
                replacement = sample.SecondGame
                    ? Grimrock2Save.CreateLiveMap(sample.Level, sample.Title, 32, 32, sample.Region, sample.Cells)
                    : GrimrockSave.CreateMap(sample.Level, sample.Title, sample.Cells);
            }
            catch (InvalidDataException) { return; }
            if (current != null)
            {
                foreach (var (block, note) in current.Notes)
                    replacement.Notes[block] = note;
                foreach (var (block, floor) in current.SavedFloors)
                    replacement.SavedFloors[block] = floor;
                foreach (var (edge, wall) in current.SavedWalls)
                    replacement.SavedWalls[edge] = wall;
                foreach (var (block, symbol) in current.Markers)
                    replacement.Markers[block] = symbol;
            }
            foreach (var feature in sample.Features)
                feature.AddTo(replacement);
            RestoreNotes(NoteStore(replacement), sample.Level, replacement);
            if (sameLiveMap && current != null && current.Tiles.IsSubsetOf(replacement.Tiles))
                Overview.ContinueLiveFixtureHistory(current, replacement);
            imported[sample.Level] = replacement;
            current = replacement;
        }
        foreach (var map in imported.Values)
            map.PreviewParty = -1;
        current!.PreviewParty = sample.Block;
        current.PreviewFacing = sample.Facing;
        grimrockSavedLevel = sample.Level;
        grimrockLive = sample;
        if (!sample.SecondGame && !needsMapRefresh && shownLevel == sample.Level
            && ReferenceEquals(Overview.Map, current) && Overview.TryRefreshPartyMarker(sample.Block, sample.Facing))
        {
            TrackNativeTransitions();
            return;
        }
        if (sample.SecondGame && Grimrock2Save.CreateWorldMap(imported.Values) is { } world)
            imported[Grimrock2Save.WorldMapLevel] = world;
        if (Levels.Items.Count != imported.Count + 1)
            UpdateLevels(SelectedMap());
        Refresh();
    }

    private void ToggleMapAppearance(object sender, RoutedEventArgs e)
    {
        bool open = !MapAppearanceDrawer.Expanded;
        MapAppearanceDrawer.SetExpanded(open);
        if (open) CloseGameOptions(animate: true);
        if (open && MoreToolbarDrawer.Expanded)
        {
            MoreToolbarDrawer.SetExpanded(false);
            UpdateMoreToolbarButton();
        }
        UpdateAppearanceButton();
    }

    private string Ui(string german, string english) => settings.EnglishUi ? english : german;

    private void UpdateAppearanceButton() => MapAppearanceButton.Content =
        Ui("Einstellungen", "Settings") + (MapAppearanceDrawer.Expanded ? " ▴" : " ▾");

    private void ChangeUiLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (Overview == null || UiLanguagePicker.SelectedIndex < 0)
            return;
        bool changed=settings.EnglishUi != (UiLanguagePicker.SelectedIndex == 1);
        settings.EnglishUi = UiLanguagePicker.SelectedIndex == 1;
        if(changed && rivaWalkthrough is { } guide)
        {
            var guideSelection=guide.GuideSelection;
            guide.Close();
            OpenRivaWalkthrough(this,new RoutedEventArgs());
            rivaWalkthrough?.RestoreSelection(guideSelection);
        }
        if(changed)schickWalkthrough?.SetLanguage(settings.EnglishUi);
        if(changed)starWalkthrough?.SetLanguage(settings.EnglishUi);
        Overview.EnglishUi = settings.EnglishUi;
        displayedLegend = null;
        for (int i = 0; i < NoteCategory.Items.Count; i++)
            ((ComboBoxItem)NoteCategory.Items[i]).Content = i == 0 ? Ui("Notizsymbol", "Note icon")
                : NoteCategoryLabel(NoteCategories[i], settings.EnglishUi);
        System.Windows.Automation.AutomationProperties.SetName(NoteCategory, Ui("Notizkategorie", "Note category"));
        System.Windows.Automation.AutomationProperties.SetName(Note, Ui("Kartennotiz", "Map note"));
        System.Windows.Automation.AutomationProperties.SetName(EricNote, Ui("Hinweis aus Erics Kartenbuch", "Hint from Eric's map book"));
        System.Windows.Automation.AutomationProperties.SetName(NoteQuery, Ui("Suchtext", "Search text"));
        UpdateAppearanceButton();
        MapAppearanceButton.ToolTip = Ui("Sprache, Fenster und Notizleiste", "Language, window and note list");
        GeneralSettingsHeading.Text = Ui("Allgemein", "General");
        UpdateOverlaySettingsText();
        if (shownOverGame != IntPtr.Zero || overlayTarget != null) ShowOverlayControls();
        UpdateMoreToolbarButton();
        UpdateMarkerToolLabels();
        PresetHeading.Text = Ui("Kartenthema", "Map theme");
        ApplyDefaultPresetButton.Content = Ui("Standard wiederherstellen", "Restore defaults");
        LoadPersonalPresetButton.Content = Ui("Eigene Variante laden", "Load personal variant");
        AdvancedMapSettings.Header = Ui("Kartendetails anpassen", "Customize map details");
        WallSectionHeading.Text = Ui("Wände", "Walls");
        FloorSectionHeading.Text = Ui("Boden", "Floor");
        BackgroundSectionHeading.Text = Ui("Hintergrund", "Background");
        BackgroundFogHint.Text = Ui("Der Dungeon-Nebel verdeckt den Hintergrund.", "Dungeon fog covers the background.");
        LoreDoorControlsToggle.Content = Ui("Türknöpfe am Rahmen (Lands of Lore)", "Door buttons on the frame (Lands of Lore)");
        ParchmentReliefToggle.Content = Ui("Dezentes Mauerrelief", "Subtle wall relief");
        AtmosphereHeading.Text = Ui("Kartenanimationen", "Map animations");
        WalkingFigureToggle.Content = Ui("Laufende Spielfigur", "Walking party figure");
        TorchToggle.Content = Ui("Wandfackeln", "Wall torches");
        FixtureEffectsToggle.Content = Ui("Tür- und Schaltereffekte", "Door and switch effects");
        FixturePreviewButton.Content = Ui("Tür und Hebel vorführen", "Preview door and lever");
        AtmosphereDimLabel.Text = Ui("Karte abdunkeln", "Dim map floor");
        AtmosphereTourHint.Text = Ui("In der Beispielkarte läuft die Figur automatisch.", "The figure walks automatically in the sample map.");
        ParchmentReliefToggle.ToolTip = Ui("Feine Schatten geben den Pergamentmauern etwas Tiefe.",
            "Soft shadows add a little depth to parchment walls.");
        DungeonFogToggle.Content = Ui("Dungeon-Nebel", "Dungeon fog");
        DungeonFogToggle.ToolTip = Ui("Unerforschte Bereiche mit ruhigem Nebel abdunkeln.",
            "Darken unexplored areas with still fog.");
        UpdatePresetStatus();
        UpdateMapperUpdateButton();
        MapperInfoButton.ToolTip = Ui("Funktionen, Spiele und Version anzeigen", "View features, supported games and version");
        if (changed) mapperInfo?.SetLanguage(settings.EnglishUi);
        if (changed) loreItemHelp?.SetLanguage(settings.EnglishUi);
        if (changed) eobSpellLibrary?.SetLanguage(settings.EnglishUi);
        if (changed) darkMoonItemGuide?.SetLanguage(settings.EnglishUi);
        HelpButton.Content = Ui("_Hilfe", "_Help");
        HelpButton.ToolTip = Ui("Bedienungsanleitung öffnen", "Open the user guide");
        LibraryButton.Content = Ui("Kartenbibliothek", "Map library");
        BackgroundColorLabel.Text = Ui("Farbe …", "Color …");
        System.Windows.Automation.AutomationProperties.SetName(BackgroundButton, Ui("Hintergrundfarbe", "Background color"));
        BackgroundButton.ToolTip = Ui("Farbkreis für den Kartenhintergrund öffnen", "Open the map background color wheel");
        SearchButton.ToolTip = Ui("Notizen durchsuchen", "Search notes");
        System.Windows.Automation.AutomationProperties.SetName(SearchButton, (string)SearchButton.ToolTip);
        SearchAllLevels.Content = Ui("Alle Ebenen", "All levels");
        string[] categories = [Ui("Alle Markierungen", "All markers"), Ui("Offen", "Open"),
            Ui("Unklar", "Unclear"), Ui("Wichtig", "Important")];
        for (int i = 0; i < categories.Length; i++)
            ((ComboBoxItem)SearchCategory.Items[i]).Content = categories[i];
        System.Windows.Automation.AutomationProperties.SetName(SearchCategory, Ui("Marker filtern", "Filter markers"));
        FitButton.Content = Ui("Einpassen", "Fit map");
        CurrentMapButton.Content = Ui("Zur aktuellen Karte", "Back to current map");
        CurrentMapButton.ToolTip = Ui("Zur aktuellen Karte der Gruppe wechseln", "Return to the party's current map");
        LegendButton.Content = Ui("Legende", "Legend");
        UpdateExplorationLabels();
        DetailViewButton.Content = Ui("Nahansicht", "Close view");
        DetailViewButton.ToolTip = Ui("Den Kartenausschnitt in gut lesbarer Größe anzeigen", "Show a readable section of the map");
        RemoveNoteButton.Content = Ui("Notiztext löschen", "Delete note text");
        LayoutButton.Content = compact ? Ui("Breites Fenster", "Wide window") : Ui("Kompakt", "Compact");
        PinButton.Content = Topmost ? Ui("Angeheftet", "Pinned") : Ui("Vordergrund", "Always on top");
        DemoButton.Content = loreLiveMode ? Ui("Lands of Lore trennen", "Disconnect Lands of Lore")
            : demo || imported != null ? Ui("Zur Live-Karte", "Back to live map") : Ui("Beispielkarte", "Example map");
        PartyButton.Content = Overview.FollowParty ? Ui("Folgen beenden", "Stop following") : Ui("Gruppe folgen", "Follow party");
        NotesButton.ToolTip = Ui("Notizleiste ein- oder ausblenden", "Show or hide the note list");
        Overview.ToolTip = Ui("Mausrad zum Zoomen · Mit linker Maustaste ziehen · Rechtsklick für Notizen",
            "Scroll to zoom · Hold the left mouse button to pan · Right-click for notes");
        ApplyNotesVisibility();
        ApplyNoteFontSize(NoteSizeSlider.Value);

        void SetOptions(ComboBox picker, string name, params string[] labels)
        {
            System.Windows.Automation.AutomationProperties.SetName(picker, name);
            picker.ToolTip = name;
            for (int i = 0; i < labels.Length; i++)
                ((ComboBoxItem)picker.Items[i]).Content = labels[i];
        }

        SetOptions(PalettePicker, Ui("Kartenstil", "Map style"),
            Ui("Dunkel · Klassisch", "Dark · Classic"), Ui("Pergament", "Parchment"), Ui("Silbergravur · Klassisch", "Silver engraving · Classic"),
            Ui("Kalkstein", "Limestone"), Ui("Sandsteingewölbe", "Sandstone vault"), Ui("Silbergravur · Relief", "Silver engraving · Relief"), Ui("Federstein", "Quillstone"), Ui("Pergament · Prägung", "Parchment · Embossed"), Ui("Kalkstein · Meißelrelief", "Limestone · Chiseled relief"), Ui("Obsidian","Obsidian"), Ui("Meißelbronze", "Chiseled bronze"));
        string thickness = Ui("Wandstärke", "Wall thickness");
        SetOptions(WallWidthPicker, thickness, Ui("Wände · Fein", "Walls · Thin"), Ui("Wände · Normal", "Walls · Normal"),
            Ui("Wände · Kräftig", "Walls · Thick"), Ui("Wände · Sehr kräftig", "Walls · Extra thick"), Ui("Wände · Individuell", "Walls · Custom"));
        SetOptions(WallPatternPicker, Ui("Wanddarstellung", "Wall style"),
            Ui("Wandstil · Linie", "Walls · Line"), Ui("Wandstil · Doppellinie", "Walls · Double line"),
            Ui("Wandstil · Schraffur", "Walls · Hatching"), Ui("Wandstil · Mauerwerk", "Walls · Masonry"), Ui("Wandstil · Felskante", "Walls · Rock edge"),
            Ui("Wandstil · Geröllsaum", "Walls · Rubble"), Ui("Wandstil · Stichsaum", "Walls · Engraving"), Ui("Wandstil · Quaderfugen", "Walls · Ashlar"),
            Ui("Wandstil · Sandsteinrelief", "Walls · Sandstone relief"),
            Ui("Wandstil · Silberrelief", "Walls · Silver relief"),
            Ui("Wandstil · Federsteinmauern", "Walls · Quillstone masonry"),
            Ui("Wandstil · Papierprägung", "Walls · Embossed paper"),
            Ui("Wandstil · Gemeißelter Kalkstein", "Walls · Chiseled limestone"),
            Ui("Wandstil · Obsidian", "Walls · Obsidian"),
            Ui("Wandstil · Meißelbronze", "Walls · Chiseled bronze"),
            Ui("Wandstil · Kalksteinbruch", "Walls · Weathered limestone"),
            Ui("Wandstil · Wie Kartenthema", "Walls · Follow map theme"));
        SetOptions(BackgroundTexturePicker, Ui("Hintergrund / Papier", "Background / paper"),
            Ui("Standard", "Default"), Ui("Papyrus", "Papyrus"), Ui("Gealtertes Papier", "Aged paper"),
            Ui("Leinenpapier", "Linen paper"), Ui("Schriftrolle", "Scroll"),
            Ui("Gefaltete Reisekarte", "Folded travel map"), Ui("Handgeschöpftes Papier", "Handmade paper"));
        SetOptions(FloorPatternPicker, Ui("Bodendarstellung", "Floor style"),
            Ui("Boden · Raster", "Floor · Grid"), Ui("Boden · Ohne Raster", "Floor · No grid"), Ui("Boden · Rundkacheln", "Floor · Rounded tiles"),
            Ui("Boden · Steinplatten", "Floor · Stone slabs"), Ui("Boden · Kopfstein", "Floor · Cobblestone"), Ui("Boden · Rasterkreuze", "Floor · Grid crosses"),
            Ui("Boden · Kalkstein (klassisch)", "Floor · Limestone (classic)"), Ui("Boden · Sandsteinplatten", "Floor · Sandstone slabs"),
            Ui("Boden · Gravierte Silberplatten", "Floor · Engraved silver slabs"),
            Ui("Boden · Federsteinplatten", "Floor · Quillstone slabs"),
            Ui("Boden · Pergament-Punktraster", "Floor · Parchment dot grid"),
            Ui("Boden · Kalksteinplatten mit Fossilien", "Floor · Fossil limestone slabs"),
            Ui("Boden · Dunkler Schiefer", "Floor · Dark slate"),
            Ui("Boden · Basaltplatten", "Floor · Basalt slabs"),
            Ui("Boden · Verwitterter Kalkstein", "Floor · Weathered limestone"));
        System.Windows.Automation.AutomationProperties.SetName(NoteLanguage, Ui("Sprache der Kartenhinweise", "Map hint language"));
        System.Windows.Automation.AutomationProperties.SetName(NoteSizeSlider, Ui("Schriftgröße der Notizen", "Note font size"));
        UpdateLevels(SelectedMap());
        Refresh();
        if (IsLoaded)
            Persist();
    }

    private void OpenMapHelp(object sender, RoutedEventArgs e)
    {
        new MapHelpWindow(settings.EnglishUi) { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner }.ShowDialog();
    }

    // Keep saved style IDs stable when hiding entries from the picker.
    private static readonly int[] VisibleMapStyles = [0, 1, 3, 5, 6, 7, 8, 9, 11, 12, DungeonSprites.ChiseledBronze];

    private void SelectPalette(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || Overview == null || PalettePicker.SelectedIndex < 0)
            return;
        ApplyMapPreset(VisibleMapStyles[PalettePicker.SelectedIndex]);
    }

    private void ApplyPalette()
    {
        Overview.Theme = settings.Theme;
        ApplyDungeonSpriteStyle();
        Overview.SetMapBackground(ParseMapColor(settings.MapBackgrounds?.GetValueOrDefault(settings.Theme)),
            settings.MapPapers?.GetValueOrDefault(settings.Theme) ?? 0);
        displayedLegend = null;
        RefreshLegend();
        ApplyWallSettings();
        Overview.SetFloorPattern((FloorPattern)settings.FloorPattern);
        ApplyAtmosphereOptions();
        UpdatePresetStatus();
    }

    private static Color? ParseMapColor(string? value)
    {
        if (value == null || !System.Text.RegularExpressions.Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$"))
            return null;
        return (Color)ColorConverter.ConvertFromString(value);
    }

    private void UpdateBackgroundOptionsForFog()
    {
        bool covered = Overview.BackgroundCoveredByFog;
        BackgroundOptions.Visibility = covered ? Visibility.Collapsed : Visibility.Visible;
        BackgroundFogHint.Visibility = covered ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ToggleDungeonFog(object sender, RoutedEventArgs e)
    {
        settings.ShowDungeonFog = DungeonFogToggle.IsChecked == true;
        Overview.SetDungeonFog(settings.ShowDungeonFog);
        UpdateBackgroundOptionsForFog();
        Persist();
    }

    private void CustomizeMapBackground(object sender, RoutedEventArgs e)
    {
        int theme = settings.Theme;
        Color? original = ParseMapColor(settings.MapBackgrounds?.GetValueOrDefault(theme));
        Color? selected = original;
        int originalPaper = Math.Clamp(settings.MapPapers?.GetValueOrDefault(theme) ?? 0, 0, 6);
        var wheel = new BackgroundColorWheel(original ?? Overview.BackgroundBaseColor(originalPaper));
        System.Windows.Automation.AutomationProperties.SetName(wheel,
            Ui("Farbkreis, mit Pfeiltasten verschiebbar", "Color wheel, use the arrow keys to move the selection"));
        var panel = new StackPanel { Margin = new Thickness(16) };
        var dialog = new Window
        {
            Owner = this, Title = Ui("Hintergrundfarbe", "Background color"), Content = panel, Width = 280,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = Left + 16, Top = Top + 64
        };
        var label = new TextBlock { Text = Ui("Helligkeit", "Brightness"), Margin = new Thickness(0, 12, 0, 2) };
        var brightness = new Slider { Minimum = 0, Maximum = 1, Value = wheel.Brightness, SmallChange = .01, LargeChange = .1 };
        System.Windows.Automation.AutomationProperties.SetName(brightness, Ui("Helligkeit", "Brightness"));
        var sample = new Border { Width = 28, Height = 18, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };
        var rgb = new TextBlock { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var colorRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        colorRow.Children.Add(sample);
        colorRow.Children.Add(rgb);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var reset = new Button { Content = Ui("Standard", "Default"), Margin = new Thickness(0, 0, 8, 0) };
        var accept = new Button { Content = Ui("Übernehmen", "Apply"), IsDefault = true };
        var cancel = new Button { Content = Ui("Abbrechen", "Cancel"), IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        actions.Children.Add(reset);
        actions.Children.Add(accept);
        actions.Children.Add(cancel);
        foreach (var element in new UIElement[] { wheel, label, brightness, colorRow, actions })
            panel.Children.Add(element);

        void Preview(Color? color)
        {
            selected = color;
            Color display = color ?? Overview.BackgroundBaseColor(originalPaper);
            sample.Background = new SolidColorBrush(display);
            rgb.Text = color.HasValue ? $"#{display.R:X2}{display.G:X2}{display.B:X2}" : Ui("Standardfarbe", "Default color");
            Overview.SetMapBackground(color, originalPaper);
        }

        wheel.ColorChanged += color => Preview(color);
        brightness.ValueChanged += (_, _) => wheel.Brightness = brightness.Value;
        reset.Click += (_, _) =>
        {
            wheel.SetColor(Overview.BackgroundBaseColor(originalPaper));
            brightness.Value = wheel.Brightness;
            Preview(null);
        };
        accept.Click += (_, _) => dialog.DialogResult = true;
        Preview(original);
        if (dialog.ShowDialog() == true)
        {
            var backgrounds = settings.MapBackgrounds ??= new();
            if (selected is Color color)
                backgrounds[theme] = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            else
                backgrounds.Remove(theme);
            UpdatePresetStatus();
            Persist();
        }
        else
            Overview.SetMapBackground(original, originalPaper);
    }

    private void SelectBackgroundTexture(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || Overview == null || BackgroundTexturePicker.SelectedIndex < 0)
            return;
        int theme = settings.Theme;
        int paper = BackgroundTexturePicker.SelectedIndex;
        if (paper == 0)
            settings.MapPapers?.Remove(theme);
        else
            (settings.MapPapers ??= new())[theme] = paper;
        Overview.SetMapBackground(ParseMapColor(settings.MapBackgrounds?.GetValueOrDefault(theme)), paper);
        UpdatePresetStatus();
        if (IsLoaded)
            Persist();
    }

    private void SelectWallPattern(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || Overview == null || WallPatternPicker.SelectedIndex < 0)
            return;
        bool usePresetWall = WallPatternPicker.SelectedIndex == WallPatternPicker.Items.Count - 1;
        var preset = MapPresets[settings.Theme];
        settings.WallPattern = usePresetWall ? (int)preset.Wall : WallPatternPicker.SelectedIndex;
        settings.ManualWallPattern = !usePresetWall || preset.ManualWall;
        if (usePresetWall && preset.ManualWall)
            SyncMapAppearanceControls();
        Overview.SetWallPattern((WallPattern)settings.WallPattern, useOverride: UsesManualWall);
        UpdatePresetStatus();
        if (IsLoaded)
            Persist();
    }

    private void SelectFloorPattern(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || Overview == null || FloorPatternPicker.SelectedIndex < 0)
            return;
        settings.FloorPattern = FloorPatternPicker.SelectedIndex;
        Overview.SetFloorPattern((FloorPattern)settings.FloorPattern);
        UpdatePresetStatus();
        if (IsLoaded)
            Persist();
    }

    private void ShowWallWidth()
    {
        int preset = Array.IndexOf(WallWidths, settings.WallWidth);
        updatingWallWidth = true;
        WallWidthPicker.SelectedIndex = preset >= 0 ? preset : WallWidths.Length;
        updatingWallWidth = false;
    }

    private void SelectWallWidth(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || updatingWallWidth || Overview == null || WallWidthPicker.SelectedIndex < 0)
            return;
        int index = WallWidthPicker.SelectedIndex;
        if (index == WallWidths.Length)
        {
            CustomizeMap();
            return;
        }

        settings.WallWidth = WallWidths[index];
        ApplyWallSettings();
        UpdatePresetStatus();
        if (IsLoaded)
            Persist();
    }

    private void ReopenWallAdjustment(object sender, MouseButtonEventArgs e) => ReopenSelectedWallAdjustment(e);

    private void ReopenWallAdjustmentWithKey(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space)
            ReopenSelectedWallAdjustment(e);
    }

    private void ReopenSelectedWallAdjustment(RoutedEventArgs e)
    {
        if (WallWidthPicker.SelectedIndex != WallWidths.Length || !WallWidthPicker.IsDropDownOpen)
            return;
        e.Handled = true;
        WallWidthPicker.IsDropDownOpen = false;
        Dispatcher.BeginInvoke(new Action(CustomizeMap));
    }

    private void CustomizeMap()
    {
        double originalWidth = settings.WallWidth;
        string? originalColor = settings.WallColor;
        var panel = new StackPanel { Margin = new Thickness(16) };
        var dialog = new Window
        {
            Owner = this, Title = Ui("Wände anpassen", "Customize walls"), Content = panel, Width = 340,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var widthLabel = new TextBlock { Margin = new Thickness(0, 0, 0, 5) };
        var slider = new Slider { Minimum = 1, Maximum = 7, Value = originalWidth, TickFrequency = .5, IsSnapToTickEnabled = true };
        var colorLabel = new TextBlock { Text = Ui("Wandfarbe · #RRGGBB oder leer für Kartenstil", "Wall color · #RRGGBB or leave blank for the map style"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 5) };
        var color = new TextBox { Text = originalColor ?? "", MaxLength = 7 };
        var swatches = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        foreach (var (label, hex) in new[] { (Ui("Standard", "Default"), ""), (Ui("Hell", "Light"), "#E3E8E6"), (Ui("Dunkel", "Dark"), "#392817"),
            ("Gold", "#B77A30"), (Ui("Türkis", "Turquoise"), "#37978A") })
        {
            var swatch = new Button { Content = label, Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(5, 2, 5, 2) };
            swatch.Click += (_, _) => color.Text = hex;
            swatches.Children.Add(swatch);
        }
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var reset = new Button { Content = Ui("Zurücksetzen", "Reset"), Margin = new Thickness(0, 0, 8, 0) };
        var accept = new Button { Content = Ui("Übernehmen", "Apply"), IsDefault = true };
        var cancel = new Button { Content = Ui("Abbrechen", "Cancel"), IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        foreach (var element in new UIElement[] { widthLabel, slider, colorLabel, color, swatches, buttons })
            panel.Children.Add(element);
        foreach (var button in new[] { reset, accept, cancel })
            buttons.Children.Add(button);

        void Preview()
        {
            widthLabel.Text = $"{Ui("Wandstärke", "Wall thickness")} · {slider.Value:0.0}";
            var parsed = ParseMapColor(color.Text);
            accept.IsEnabled = color.Text.Length == 0 || parsed.HasValue;
            Overview.SetWallStyle(slider.Value, parsed);
        }

        slider.ValueChanged += (_, _) => Preview();
        color.TextChanged += (_, _) => Preview();
        reset.Click += (_, _) => { slider.Value = 2.5; color.Text = ""; };
        accept.Click += (_, _) => dialog.DialogResult = true;
        Preview();
        if (dialog.ShowDialog() == true)
        {
            settings.WallWidth = slider.Value;
            settings.WallColor = color.Text.Length == 0 ? null : color.Text;
            Persist();
        }
        ApplyWallSettings();
        UpdatePresetStatus();
        ShowWallWidth();
    }

    private void RefreshLegend()
    {
        ulong symbols;
        if (Overview.Map == null)
        {
            symbols = 0;
        }
        else if (demo || HasLiveEobNotes)
        {
            // A live EOB legend belongs to the displayed map. A cumulative flag
            // would retain exits after rewinding and obstacles after breaking them.
            symbols = MapCanvas.ObservedSymbols(Overview.Map);
            if (Overview.Party >= 0)
                symbols |= MapCanvas.PartyLegend;
        }
        else if (imported != null)
        {
            symbols = Overview.Map is { Underkeep: true } or { Grimrock: true } ||
                Overview.Map.NoteProfile is SchicksalsklingeDosLive.Profile or SternenschweifDosLive.Profile or RivaDosLive.Profile
                ? MapCanvas.ObservedSymbols(Overview.Map)
                : imported.Values.Aggregate(0UL, (found, map) => found | MapCanvas.ObservedSymbols(map));
            if (Overview.Party >= 0)
                symbols |= MapCanvas.PartyLegend;
        }
        else
        {
            if (Overview.Map is { } explored)
                CurrentExploration.DiscoveredSymbols |= MapCanvas.ObservedSymbols(explored);
            if (Overview.Party >= 0)
                CurrentExploration.DiscoveredSymbols |= MapCanvas.PartyLegend;
            symbols = CurrentExploration.DiscoveredSymbols;
        }
        var lorePlaces=Overview.VisibleLorePlaces();
        var terraGate = MapCanvas.TerraGateLegendStates(Overview.Map)
            .Aggregate(MapCanvas.ShowsOpenedTerraWall(Overview.Map) ? 4 : 0, (mask, gate) => mask | (gate == DungeonEdge.DoorOpen ? 2 : 1));
        bool starDoubleLock=SternenschweifForgeSymbols.ShowsDoubleLock(Overview.Map);
        var rivaObstacles=Overview.RivaObstacleLegend();
        int mmReferenceEdges=MapCanvas.VisibleMmReferenceEdgeMask(Overview.Map);
        if (displayedLegend == symbols && displayedMmReferenceEdges==mmReferenceEdges && displayedTerraGate == terraGate && displayedStarDoubleLock==starDoubleLock &&
            displayedRivaObstacleLegend.AsSpan().SequenceEqual(rivaObstacles) &&
            displayedLorePlaces.AsSpan().SequenceEqual(lorePlaces))
            return;
        displayedLegend = symbols;
        displayedMmReferenceEdges = mmReferenceEdges;
        displayedStarDoubleLock=starDoubleLock;
        displayedRivaObstacleLegend=rivaObstacles;
        displayedTerraGate = terraGate;
        displayedLorePlaces = lorePlaces;
        Legend.Children.Clear();
        Overview.PopulateLegend(Legend, symbols);
    }

    private void ToggleLegend(object sender, RoutedEventArgs e) =>
        LegendDrawer.SetExpanded(!LegendDrawer.Expanded);

    private void ToggleLayout(object sender, RoutedEventArgs e) => SetLayout(!compact, true);
    private void SetLayout(bool compactMode, bool resize)
    {
        compact = compactMode;
        LegendDrawer.SetExpanded(!compact, animate: resize);
        LayoutButton.Content = compact ? Ui("Breites Fenster", "Wide window") : Ui("Kompakt", "Compact");
        if (resize && WindowState == WindowState.Normal)
        {
            Width = compact ? 375 : 1080;
            Height = compact ? 560 : 720;
        }
    }
    private void ToggleNotes(object sender, RoutedEventArgs e)
    {
        settings.HideNotes = !settings.HideNotes;
        ApplyNotesVisibility();
        Persist();
    }

    private void ApplyNotesVisibility()
    {
        var map = Overview.Map;
        bool hasNotes = map?.HasVisibleNotes == true;
        NoteLanguage.Visibility = map?.HasGermanNotes == true ? Visibility.Visible : Visibility.Collapsed;
        NotesButton.Visibility = hasNotes ? Visibility.Visible : Visibility.Collapsed;
        Overview.ShowNotes = hasNotes && !settings.HideNotes;
        UpdateNoteSearchButton();
        NoteSizeControls.Visibility = Overview.ShowNotes ? Visibility.Visible : Visibility.Collapsed;
        NotesButton.Content = settings.HideNotes ? Ui("Notizen zeigen", "Show notes") : Ui("Notizleiste", "Notes");
        Overview.InvalidateVisual();
    }

    private void ChangeNoteLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (Overview == null || NoteLanguage.SelectedIndex < 0)
            return;
        settings.EnglishNotes = NoteLanguage.SelectedIndex == 1;
        Overview.EnglishNotes = settings.EnglishNotes;
        if (Overview.Map != null)
        {
            UpdateLevels(SelectedMap());
            Refresh();
        }
        Overview.InvalidateVisual();
        if (selected >= 0)
        {
            ShowSelection();
            Overview.ScrollToNote(selected);
        }
    }

    private void ChangeNoteSize(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (Overview != null && Note != null)
            ApplyNoteFontSize(e.NewValue);
    }

    private void ApplyNoteFontSize(double size)
    {
        settings.NoteFontSize = size;
        Overview.NoteFontSize = size;
        UpdateNoteSearchButton();
        Note.FontSize = size;
        NoteSizeLabel.Text = $"{Ui("Notizschrift", "Note font size")} {size:0}";
        Overview.InvalidateVisual();
    }

    private void ToggleSearch(object sender, RoutedEventArgs e)
    {
        SearchPanel.Visibility = SearchPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        UpdateNoteSearch();
        if (SearchPanel.Visibility == Visibility.Visible)
            NoteQuery.Focus();
    }

    private void UpdateNoteSearchButton(object sender, SizeChangedEventArgs e) => UpdateNoteSearchButton();

    private bool mapQuickActionsPlacementQueued;

    private void QueueMapQuickActionsPlacement()
    {
        if (mapQuickActionsPlacementQueued)
            return;
        mapQuickActionsPlacementQueued = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, new Action(() =>
        {
            mapQuickActionsPlacementQueued = false;
            PlaceMapQuickActions();
        }));
    }

    private void PlaceMapQuickActions()
    {
        if (MapQuickActions is null || Overview is null)
            return;
        const double inset = 8, gap = 5;
        double top = Overview.ActualHeight - inset - MapQuickActions.ActualHeight;
        bool besideNotes = Overview.NotePaneDockWidth > 0 && Overview.VisibleNotePaneBottom + gap > top;
        var margin = new Thickness(inset + (besideNotes ? Overview.NotePaneDockWidth : 0), 0, inset, inset);
        if (MapQuickActions.Margin != margin)
            MapQuickActions.Margin = margin;
    }

    private void UpdateNoteSearchButton()
    {
        if (SearchButton == null)
            return;
        double width = Overview.NotePaneWidth;
        // The title lives above the canvas, but shares its horizontal boundaries.
        MapHeader.SetMapInsets(width, 0);
        MapQuickActionsButtons.Tag = Overview.ActualWidth - width >= 500 ? "Labeled" : "Compact";
        PlaceMapQuickActions();
        SearchButton.Visibility = width > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (width > 0)
            SearchButton.Margin = new Thickness(width - Overview.NoteSearchInset, 3, 0, 0);
        else if (SearchPanel != null)
            SearchPanel.Visibility = Visibility.Collapsed;
    }

    private void SearchNotesChanged(object sender, TextChangedEventArgs e) => UpdateNoteSearch();

    private void SearchScopeChanged(object sender, RoutedEventArgs e) => UpdateNoteSearch();

    private void UpdateNoteSearch()
    {
        if (SearchPanel?.Visibility != Visibility.Visible || SearchResults == null || NoteQuery == null)
            return;
        var source = ViewMaps();
        string query = NoteQuery.Text.Trim();
        string? category = SearchCategory?.SelectedIndex switch
        {
            1 => NoteCategories[3], 2 => NoteCategories[6], 3 => NoteCategories[7], _ => null
        };
        var hits = source.Where(entry => SearchAllLevels.IsChecked == true || entry.Key == shownLevel)
            .OrderBy(entry => entry.Key)
            .SelectMany(entry => entry.Value.Notes.Keys.Union(entry.Value.Categories.Keys).Order()
                .Where(block => entry.Value.Tiles.Contains(block) &&
                    (category == null || entry.Value.Categories.GetValueOrDefault(block) == category))
                .Select(block => new SearchHit(entry.Key, block,
                    MapCanvas.NoteLabel(entry.Value, block, entry.Value.Notes.GetValueOrDefault(block) ?? "", settings.EnglishUi))))
            .Where(hit => hit.Label.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Select(hit => hit with { Label = $"{MapLabel(hit.Level)} · {Coordinates(hit.Level, hit.Block)} · {hit.Label}" })
            .ToArray();
        updatingSearch = true;
        SearchResults.ItemsSource = hits;
        updatingSearch = false;
    }

    private void JumpSearchResult(object sender, SelectionChangedEventArgs e)
    {
        if (!updatingSearch && SearchResults.SelectedItem is SearchHit hit)
            GoToTile(hit.Level, hit.Block);
    }

    private void GoToTile(int level, int block)
    {
        StopFollowing();
        if (demo)
        {
            demoLevel = level;
            Refresh();
        }
        else
            Levels.SelectedIndex = Array.IndexOf(levelIds, level) + 1;
        SelectTile(level, block);
        Overview.CenterTile(block);
    }

    private void ChangeNoteCategory(object sender, SelectionChangedEventArgs e)
    {
        if (updatingNote || NoteCategory?.IsEnabled != true || NoteCategory.SelectedIndex < 0)
            return;
        SetTileCategory(selectedLevel, selected, NoteCategory.SelectedIndex);
    }

    private static bool HasPersonalNoteMarker(LevelMap map, int block) =>
        map.Categories.ContainsKey(block) || map.Notes.ContainsKey(block);

    private bool SetTileCategory(int level, int block, int categoryIndex)
    {
        if (level == Grimrock2Save.WorldMapLevel || MapForLevel(level) is not { } map
            || !map.Tiles.Contains(block) || categoryIndex < 0 || categoryIndex >= NoteCategories.Length)
            return false;
        string category = NoteCategories[categoryIndex];
        if (!map.HasVisibleNotes)
            settings.HideNotes = false;
        map.Categories[block] = category;
        if (!demo) NoteStore(map).Categories[NoteKey(map, level, block)] = category;
        Overview.InvalidateVisual();
        ApplyNotesVisibility();
        RefreshLegend();
        if (selectedLevel == level && selected == block)
            ShowSelection();
        UpdateNoteSearch();
        if (!demo)
        {
            if (ReferenceEquals(NoteStore(map),rivaNotes)) rivaNotesDirty=true;
            if (ReferenceEquals(NoteStore(map),starNotes)) starNotesDirty=true;
            if (ReferenceEquals(NoteStore(map),bladeNotes)) bladeNotesDirty=true;
            if (map.Grimrock && grimrockAutomatic)
            {
                grimrockOneNotesBound=false;
                UpdateGrimrockOneNoteControls((GrimrockOneHelpLevel??GrimrockTwoHelpLevel).HasValue);
            }
            if (ReferenceEquals(NoteStore(map), eobNotes))
                RememberEobDraft(replaceEmpty: true);
            Persist();
        }
        return true;
    }

    private void UpdateRemoveNoteButton(LevelMap? map)
    {
        RemoveNoteButton.Visibility = Note.IsEnabled && !Note.IsReadOnly && map != null
            && map.Notes.ContainsKey(selected)
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RemoveNote(object sender, RoutedEventArgs e)
    {
        if (!Note.IsEnabled || Note.IsReadOnly)
            return;
        RemovePersonalNote(selectedLevel, selected, removeMarker: false);
    }

    private void DeletePersonalMarker(int level, int block) => RemovePersonalNote(level, block, removeMarker: true);

    private void RemovePersonalNote(int level, int block, bool removeMarker)
    {
        if (level == Grimrock2Save.WorldMapLevel || MapForLevel(level) is not { } map || !map.Tiles.Contains(block))
            return;
        if (!removeMarker && map.Notes.ContainsKey(block))
            PreserveNoteMarker(map, level, block);
        map.Notes.Remove(block);
        if (removeMarker) map.Categories.Remove(block);
        if (!demo)
        {
            string key = NoteKey(map, level, block);
            var store = NoteStore(map);
            store.Notes.Remove(key);
            if (removeMarker) store.Categories.Remove(key);
            if (ReferenceEquals(store,rivaNotes)) rivaNotesDirty=true;
            if (ReferenceEquals(store,starNotes)) starNotesDirty=true;
            if (ReferenceEquals(store,bladeNotes)) bladeNotesDirty=true;
            if (ReferenceEquals(store, eobNotes))
                RememberEobDraft(replaceEmpty: true);
            Persist();
        }
        ShowSelection();
        ApplyNotesVisibility();
        RefreshLegend();
        UpdateNoteSearch();
        Overview.InvalidateVisual();
    }

    private void PreserveNoteMarker(LevelMap map, int level, int block)
    {
        if (map.Categories.TryAdd(block, NoteCategories[0]) && !demo)
            NoteStore(map).Categories[NoteKey(map, level, block)] = NoteCategories[0];
    }

    private bool RememberTransition(DungeonPosition next, bool wasLive)
    {
        if (!wasLive || position == null || !maps.TryGetValue(position.Level, out var previousMap))
            return false;
        var type = previousMap.Floor(position.Block);
        int distance = Math.Abs(next.Block % 32 - position.Block % 32) + Math.Abs(next.Block / 32 - position.Block / 32);
        if (next.Level == position.Level && (type != DungeonTileFeature.Teleporter || distance <= 1))
            return false;
        if (game == Game.Gates && !GatesDosMap.IsKnownPassage(position, next))
            return false;
        if (type == DungeonTileFeature.AreaExit)
        {
            // An exit marker alone does not prove which destination a script took.
            if (!(game == Game.DarkMoon && DarkMoonPublicExits.IsVerifiedTransition(position, next)
                || game == Game.BookOne && BookOneDosMap.IsKnownPassage(position, next)
                || game == Game.Gates && GatesDosMap.IsKnownPassage(position, next)))
                return false;
        }
        else if (type is not (DungeonTileFeature.StairsUp or DungeonTileFeature.StairsDown or DungeonTileFeature.Teleporter))
            return false;
        string key = $"{position.Level}:{position.Block}";
        var destination = new TransitionTarget(next.Level, next.Block);
        var links = HasLiveEobNotes ? eobLiveTransitions : ClassicActiveNotes.Transitions;
        if (links.GetValueOrDefault(key) == destination)
            return false;
        links[key] = destination;
        return true;
    }

    private TransitionTarget? SelectedTransition() => selected < 0 ? null : MapTransition(selectedLevel, selected);

    private bool IsVertigoEntrance => selected == XeenSession.SurfaceBlock(23, 2 * 32 + 10)
        && shownLevel == XeenSession.CloudsideSurface && imported?.GetValueOrDefault(shownLevel)?.Title != null;

    private void JumpTransition(object sender, RoutedEventArgs e)
    {
        if (IsVertigoEntrance)
        {
            var preview = MapBookImport.LoadXeenMaps()[28].WithPersonalNotes();
            RestoreNotes(CurrentExploration, 28, preview);
            imported = new() { [28] = preview };
            UpdateLevels(28);
            Refresh();
            return;
        }
        if (SelectedTransition() is { } destination)
            GoToTile(destination.Level, destination.Block);
    }

    private void ShowSelection()
    {
        updatingNote = true;
        var map = MapForLevel(selectedLevel);
        bool explored = map != null && selected >= 0 && map.Tiles.Contains(selected);
        Note.IsReadOnly = selectedLevel == Grimrock2Save.WorldMapLevel;
        Note.IsEnabled = explored && (Note.IsReadOnly
            ? !string.IsNullOrWhiteSpace(map!.ReferenceNote(selected, settings.EnglishNotes))
            : HasPersonalNoteMarker(map!, selected));
        Note.Visibility = Note.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        NoteCategory.IsEnabled = explored && !Note.IsReadOnly;
        NoteCategory.SelectedIndex = explored && HasPersonalNoteMarker(map!, selected)
            ? Math.Max(0, MarkerCategoryId(map!.Categories.GetValueOrDefault(selected))) : -1;
        UpdateRemoveNoteButton(map);
        var transition = SelectedTransition();
        TransitionButton.Visibility = transition == null && !IsVertigoEntrance ? Visibility.Collapsed : Visibility.Visible;
        if (IsVertigoEntrance)
            TransitionButton.Content = Ui("Vertigo ansehen", "View Vertigo");
        else if (transition != null)
            TransitionButton.Content = Ui($"Zum Ziel · Ebene {transition.Level}", $"Go to destination · Level {transition.Level}");
        Selection.Text = explored
            ? $"{MapLabel(selectedLevel)} · {Ui("Feld", "Tile")} {Coordinates(selectedLevel, selected)}"
            : Ui("Wähle ein erkundetes Feld.", "Select an explored tile.");
        if (explored && map != null)
        {
            var floor = MapSymbolLabels.Floor(map.Floor(selected), settings.EnglishUi);
            if (floor.Length != 0)
                Selection.Text += " · " + floor;
            var features = Enumerable.Range(0, 4)
                .Select(side => MapSymbolLabels.Wall(map.Wall(selected, side), settings.EnglishUi))
                .Where(label => label.Length != 0).Distinct();
            foreach (string feature in features)
                Selection.Text += " · " + feature;
        }
        EricNote.Text = explored && map?.HasReferenceNotes == true ? map.ReferenceNote(selected, settings.EnglishNotes) : null;
        EricNote.Visibility = string.IsNullOrWhiteSpace(EricNote.Text) ? Visibility.Collapsed : Visibility.Visible;
        if (EricNote.Visibility == Visibility.Visible)
            EricNote.Text = map!.ReferenceLabel + " · " + EricNote.Text;
        string value = Note.IsEnabled ? (Note.IsReadOnly ? map!.ReferenceNote(selected, settings.EnglishNotes) : map!.Notes.GetValueOrDefault(selected)) ?? "" : "";
        if (Note.Text != value)
            Note.Text = value;
        updatingNote = false;
    }
    private void SaveNote(object sender, TextChangedEventArgs e)
    {
        if (updatingNote || Note?.IsEnabled != true || Note.IsReadOnly)
            return;
        var map = MapForLevel(selectedLevel);
        if (map == null || !HasPersonalNoteMarker(map, selected))
            return;
        string key = NoteKey(map, selectedLevel, selected);
        if (string.IsNullOrWhiteSpace(Note.Text))
        {
            if (map.Notes.ContainsKey(selected))
                PreserveNoteMarker(map, selectedLevel, selected);
            map.Notes.Remove(selected);
            if (!demo) NoteStore(map).Notes.Remove(key);
        }
        else
        {
            if (map.Notes.Count == 0)
                settings.HideNotes = false;
            map.Notes[selected] = Note.Text;
            if (!demo) NoteStore(map).Notes[key] = Note.Text;
        }
        ApplyNotesVisibility();
        RefreshLegend();
        UpdateRemoveNoteButton(map);
        UpdateExplorationTools();
        UpdateNoteSearch();

        if (!demo)
        {
            if (ReferenceEquals(NoteStore(map),rivaNotes)) rivaNotesDirty=true;
            if (ReferenceEquals(NoteStore(map),starNotes)) starNotesDirty=true;
            if (ReferenceEquals(NoteStore(map),bladeNotes)) bladeNotesDirty=true;
            if (map.Grimrock && grimrockAutomatic)
            {
                grimrockOneNotesBound=false;
                UpdateGrimrockOneNoteControls((GrimrockOneHelpLevel??GrimrockTwoHelpLevel).HasValue);
            }
            if (ReferenceEquals(NoteStore(map), eobNotes))
                RememberEobDraft(replaceEmpty: true);
            Persist();
        }
    }

    private Exploration NoteStore(LevelMap map)
    {
        if (map.Underkeep && underkeepAutomatic && map.NoteProfile == null) return underkeepDraftNotes;
        if (map.Grimrock && grimrockAutomatic) return grimrockOneNotes;
        if (map.NoteProfile == LandsOfLoreSave.Profile) return loreSessionNotes;
        if (map.NoteProfile == RivaDosLive.Profile && riva?.TracksCheckpoints==true) return rivaNotes;
        if (map.NoteProfile == SternenschweifDosLive.Profile && star?.TracksCheckpoints==true) return starNotes;
        if (map.NoteProfile == SchicksalsklingeDosLive.Profile && schick?.TracksCheckpoints==true) return bladeNotes;
        if ((game is (Game.BookOne or Game.Gates or Game.Mm3) || IsXeenDosRun) &&
            ReferenceEquals(maps.GetValueOrDefault(map.Level), map))
            return ClassicActiveNotes;
        string? key = map.NoteProfile ?? (map.Underkeep ? "Underkeep" : map.Grimrock2 ? "Grimrock2" : map.Grimrock ? "Grimrock" : null);
        if (key == null)
            return HasLiveEobNotes && maps.GetValueOrDefault(map.Level) == map ? eobNotes : CurrentExploration;
        if (!settings.OtherGames.TryGetValue(key, out var store))
            settings.OtherGames[key] = store = new Exploration();
        return store;
    }

    private static string NoteKeyPrefix(LevelMap map, int level) => map.Underkeep
        ? $"{map.UnderkeepLevelName}:"
        : $"{level}:";

    private static string NoteKey(LevelMap map, int level, int block) => NoteKeyPrefix(map, level)
        + (map.Underkeep ? $"{map.OriginX + block % map.Width},{map.OriginY + block / map.Width}" : block.ToString());

    private static void RestoreNotes(Exploration exploration, int level, LevelMap map)
    {
        string prefix = NoteKeyPrefix(map, level);
        Restore(exploration.Notes, map.Notes);
        Restore(exploration.Categories, map.Categories);

        void Restore(Dictionary<string, string> source, Dictionary<int, string> target)
        {
            foreach (var (key, value) in source)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal))
                    continue;
                var suffix = key.AsSpan(prefix.Length);
                if (map.Underkeep)
                {
                    int comma = suffix.IndexOf(',');
                    if (comma < 0 || !int.TryParse(suffix[..comma], out int x) || !int.TryParse(suffix[(comma + 1)..], out int y))
                        continue;
                    long column = (long)x - map.OriginX, row = (long)y - map.OriginY;
                    if (column >= 0 && column < map.Width && row >= 0 && row < map.Height)
                        target[(int)(row * map.Width + column)] = value;
                }
                else if (int.TryParse(suffix, out int block) && block >= 0 && block < map.Width * map.Height)
                    target[block] = value;
            }
        }
    }

    private static SavedLevel CaptureExploredLevel(LevelMap map)
    {
        var saved = new SavedLevel { Width = map.Width, Tiles = map.Tiles.OrderBy(tile => tile).ToArray() };
        foreach (int block in saved.Tiles)
        {
            var floor = map.Floor(block);
            if (floor != DungeonTileFeature.None)
                saved.Floors[block] = floor;
            for (int side = 0; side < 4; side++)
            {
                int key = block * 4 + side;
                var edge = map.Edge(block, side);
                var wall = map.Wall(block, side);
                // Older archive records do not distinguish a Terra grate from
                // a door. Keep traversability, without inventing a saved sprite.
                if (MapCanvas.IsTerraPortcullis(map, block, side))
                    edge = edge == DungeonEdge.DoorOpen ? DungeonEdge.Open : DungeonEdge.Wall;
                if (edge != DungeonEdge.Open)
                    saved.Edges[key] = edge;
                if (wall != DungeonWallFeature.None)
                    saved.Walls[key] = wall;
            }
        }
        return saved;
    }

    private void SaveExploration()
    {
        foreach (var (level, map) in maps)
        {
            // Legacy checkpoints may restore only tile footprints, without an
            // independently verified door state for the archived area.
            if (map.CheckpointFixturesUnavailable) continue;
            var saved = CaptureExploredLevel(map);
            if (game == Game.BookOne && bookOneProcessKey != null)
                BookOneDraft.Maps[level] = CaptureExploredLevel(map);
            if (game == Game.Gates && gatesProcessKey != null && !classicUnverifiedLevels.Contains(level))
                GatesDraft.Maps[level] = CaptureExploredLevel(map);
            if (game == Game.Mm3 && mm3ProcessKey != null && !classicUnverifiedLevels.Contains(level))
                Mm3Draft.Maps[level] = CaptureExploredLevel(map);
            if (UsesXeenDraft && !classicUnverifiedLevels.Contains(level)) XeenDraft.Maps[level] = CaptureExploredLevel(map);
            // The archive is an explicit historical view, not an input to an authoritative live snapshot.
            // Retain already archived tiles and their geometry when a game reload hides them again.
            if (CurrentExploration.Maps.TryGetValue(level, out var archived) && archived.Width == saved.Width)
            {
                foreach (var (key, edge) in archived.Edges)
                    if (!map.Tiles.Contains(key / 4))
                        saved.Edges[key] = edge;
                foreach (var (key, wall) in archived.Walls)
                    if (!map.Tiles.Contains(key / 4))
                        saved.Walls[key] = wall;
                foreach (var (block, floor) in archived.Floors)
                    if (!map.Tiles.Contains(block))
                        saved.Floors[block] = floor;
                saved.Tiles = saved.Tiles.Union(archived.Tiles).OrderBy(tile => tile).ToArray();
            }
            CurrentExploration.Maps[level] = saved;
        }
    }

    private void Persist() => TryPersist();

    private bool TryPersist()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(preferencesPath)!);
            string temp = preferencesPath + "." + Environment.ProcessId + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings));
            File.Move(temp, preferencesPath, true);
            return true;
        }
        catch (IOException) { Status.Text = "Die Einstellungen konnten nicht gespeichert werden."; }
        catch (UnauthorizedAccessException) { Status.Text = "Die Einstellungen konnten nicht gespeichert werden."; }
        return false;
    }

    internal sealed class SavedLevel
    {
        public int Width { get; set; } = 32;
        public int[] Tiles { get; set; } = Array.Empty<int>();
        public Dictionary<int, DungeonEdge> Edges { get; set; } = new();
        public Dictionary<int, DungeonWallFeature> Walls { get; set; } = new();
        public Dictionary<int, DungeonTileFeature> Floors { get; set; } = new();
    }

    internal sealed record TransitionTarget(int Level, int Block);

    internal sealed class Preferences : Exploration
    {
        public double? Left { get; set; }
        public double? Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool Compact { get; set; }
        public int Theme { get; set; }
        public int LimestoneThemeVersion { get; set; }
        public double WallWidth { get; set; } = 2.5;
        public bool ShowParchmentRelief { get; set; }
        public bool ShowLoreDoorControls { get; set; } = true;
        public bool ExperimentalWalkingFigure { get; set; }
        public bool ExperimentalWallTorches { get; set; }
        public bool ExperimentalFixtureEffects { get; set; }
        public int ExperimentalAtmosphereDim { get; set; }
        public int WallPattern { get; set; }
        public bool? ManualWallPattern { get; set; }
        public int FloorPattern { get; set; }
        public string? WallColor { get; set; }
        public Dictionary<int, string>? MapBackgrounds { get; set; }
        public Dictionary<int, int>? MapPapers { get; set; }
        public Dictionary<int, MapPreset>? SavedMapPresets { get; set; }
        public bool Topmost { get; set; }
        public bool HideNotes { get; set; }
        public bool ShowDungeonFog { get; set; }
        public bool UseDungeonSprites { get; set; }
        public int? MapObjectStyle { get; set; }
        public int MapSymbolSizePercent { get; set; } = MapSymbolSize.Default;
        public Dictionary<string, int>? MapObjectStyles { get; set; }
        public bool UsePresetMapSymbols { get; set; }
        public Dictionary<int, int?>? MarkerToolStyles { get; set; }
        public bool EnglishNotes { get; set; }
        public string? LastMapperUpdateReminderVersion { get; set; }
        public DateTimeOffset? LastMapperUpdateReminderUtc { get; set; }
        public bool EnglishUi { get; set; } = true;
        // Null denotes a profile that predates the introduction.
        public bool? WelcomeCompleted { get; set; }
        public bool OverlayControlsSeen { get; set; }
        public bool InGameOverlayEnabled { get; set; } = true;
        public Key OverlayKey { get; set; } = Key.O;
        public ModifierKeys OverlayModifiers { get; set; } = ModifierKeys.Control | ModifierKeys.Alt;
        public bool RivaCompanionDungeonMap { get; set; }
        public bool ThorwalCityPlan { get; set; }
        public bool MmTownPlan { get; set; }
        public double NoteFontSize { get; set; } = 14;
        public Dictionary<string, Exploration> OtherGames { get; set; } = new();
        public string? BookOneDraftProcessKey { get; set; }
        public string? GatesDraftProcessKey { get; set; }
        public string? Mm3DraftProcessKey { get; set; }
        public string? XeenDraftProcessKey { get; set; }
        public Dictionary<string, Exploration> XeenCheckpoints { get; set; } = new();
        public Dictionary<string, Exploration> Mm3Checkpoints { get; set; } = new();
        public Dictionary<string, Exploration> GatesCheckpoints { get; set; } = new();
        public Dictionary<string, int> GatesCheckpointLocations { get; set; } = new();
        public Dictionary<string, Exploration> EobSaveNotes { get; set; } = new();
        public Dictionary<string, EobMapCheckpoint> EobSaveMaps { get; set; } = new();
        public Dictionary<string, Exploration> EobNoteDrafts { get; set; } = new();
    }

    internal class Exploration
    {
        public ulong DiscoveredSymbols { get; set; }
        public Dictionary<string, string> Categories { get; set; } = new();
        public Dictionary<string, TransitionTarget> Transitions { get; set; } = new();
        public Dictionary<string, string> Notes { get; set; } = new();
        public Dictionary<int, SavedLevel> Maps { get; set; } = new();
    }
}
