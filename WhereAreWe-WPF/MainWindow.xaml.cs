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
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WhereAreWe.Wpf", "settings.json");
    private readonly string preferencesPath;
    private Preferences settings = new();
    private DungeonPosition? position;
    private IEobLiveSession? session;
    private Game game;
    private enum Game { Beholder, DarkMoon, MythDrannor, Xeen, Mm3 }
    private Exploration CurrentExploration => game == Game.Beholder ? settings
        : settings.OtherGames[game.ToString()];

    private int LevelCount => game switch
    {
        Game.DarkMoon => ScummVmLivePosition.DarkMoonLevelCount,
        Game.MythDrannor => AesopSaveMap.LevelCount,
        Game.Xeen => XeenSession.MapLimit,
        Game.Mm3 => Mm3DosMap.MapLimit,
        _ => DungeonPosition.LevelCount
    };

    private static string GameTitleFor(Game title) => title switch
    {
        Game.DarkMoon => "Eye of the Beholder II",
        Game.MythDrannor => "Eye of the Beholder III",
        Game.Xeen => "Might and Magic: World of Xeen",
        Game.Mm3 => "Might and Magic III: Isles of Terra",
        _ => "Eye of the Beholder I"
    };
    private bool scanning;
    private bool scanningUnderkeep;
    private UnderkeepLive? underkeepConnection;
    private int underkeepProcessId;
    private UnderkeepLive.Sample? underkeepPosition;
    private int underkeepSavedLevel;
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
    private (string Path, DateTime Modified, long Length) grimrockStamp;
    private bool underkeepAutomatic;
    private DateTime nextUnderkeepScan;
    private DateTime nextUnderkeepConnect;
    private (string Path, DateTime Modified, long Length) underkeepStamp;
    private string? underkeepConnectionReason;
    private bool closed;
    private DateTime nextScan;
    private bool live;
    private bool demo;
    private Dictionary<int, LevelMap>? imported;
    private bool compact;
    private bool updatingNote;
    private bool updatingSearch;
    private ulong? displayedLegend;
    private static readonly string[] NoteCategories =
        { "Ohne Kategorie", "Hinweis", "Schlüssel", "Offen", "Erledigt", "× Gesperrt", "? Unklar", "! Wichtig" };
    private sealed record SearchHit(int Level, int Block, string Label);
    private bool updatingWallWidth;
    private static readonly double[] WallWidths = { 1.5, 2.5, 4.0, 6.0 };
    private int selected = -1;
    private int shownLevel;
    private int selectedLevel;

    private const int DemoPartyBlock = 11 * 32 + 5;
    private readonly LevelMap example = MakeDemo();

    static MainWindow() => System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

    public MainWindow() : this(SettingsPath) { }

    internal MainWindow(string preferencesPath)
    {
        this.preferencesPath = preferencesPath;
        InitializeComponent();
        try { if (File.Exists(preferencesPath)) settings = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(preferencesPath)) ?? new(); }
        catch (IOException) { }
        catch (JsonException) { }
        LoadExploration();
        NoteCategory.ItemsSource = NoteCategories;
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
        settings.ManualWallPattern ??= settings.WallPattern != (int)WallPattern.Line;
        SyncMapAppearanceControls();
        DungeonFogToggle.IsChecked = settings.ShowDungeonFog;
        Overview.SetDungeonFog(settings.ShowDungeonFog);
        NoteSizeSlider.Value = Math.Clamp(settings.NoteFontSize, 12, 22);
        ApplyNoteFontSize(NoteSizeSlider.Value);
        ApplyPalette();
        UiLanguagePicker.SelectedIndex = settings.EnglishUi ? 1 : 0;
        timer.Tick += Poll;
        SourceInitialized += (_, _) => RegisterMapHotkey();
        Loaded += (_, _) => { Refresh(); timer.Start(); };
        Closed += (_, _) =>
        {
            closed = true;
            underkeepConnection?.Dispose();
            grimrockConnection?.Dispose();
            timer.Stop();
            if (windowSource != null && !windowSource.IsDisposed)
            {
                if (hotkeyRegistered)
                    UnregisterHotKey(windowSource.Handle, MapHotkey);
                windowSource.RemoveHook(ProcessWindowMessage);
            }
            session?.Dispose();
            var b = RestoreBounds;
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
            settings.Compact = compact; settings.Topmost = Topmost;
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

    private string XeenMapLabel(int id, string? title = null) => XeenSession.IsSurface(id)
        ? $"{(id == XeenSession.CloudsideSurface ? "Cloudside" : "Darkside")} · {(settings.EnglishNotes ? "Overworld" : "Oberwelt")}"
        : $"{(id > 256 ? "Darkside" : "Cloudside")} · {title ?? $"Karte {id % 256}"}";

    private string Coordinates(int level, int block)
    {
        if (imported?.GetValueOrDefault(level) is { } preview && (preview.Underkeep || preview.Grimrock))
            return $"{block % preview.Width + preview.OriginX}, {block / preview.Width + preview.OriginY}";
        int width = LevelMap.IsOverworld(level) ? XeenSession.SurfaceWidth : 32;
        return $"{block % width}, {block / width}";
    }

    private string MapLabel(int id)
    {
        string? title = imported?.GetValueOrDefault(id)?.LocalTitle(settings.EnglishNotes);
        if (imported?.GetValueOrDefault(id) is { } importedMap && (importedMap.Underkeep || importedMap.Grimrock))
            return title ?? $"Karte {id}";
        if (game == Game.Mm3 && !demo)
            return title ?? MapBookImport.LoadMm3Maps().GetValueOrDefault(id)?.LocalTitle(settings.EnglishNotes) ?? $"Karte {id}";
        if (title != null || (game == Game.Xeen && imported == null && !demo))
            return XeenMapLabel(id, title);
        return $"Ebene {id}";
    }

    private void UpdateLevels(int selected = 0)
    {
        levelIds = imported != null ? imported.Keys.Order().ToArray()
            : game is Game.Xeen or Game.Mm3 ? maps.Keys.Order().ToArray() : Enumerable.Range(1, LevelCount).ToArray();
        Levels.ItemsSource = new[] { Ui("Aktuelle Karte", "Current map") }.Concat(levelIds.Select(MapLabel));
        Levels.SelectedIndex = Array.IndexOf(levelIds, selected) + 1;
    }

    private void SwitchGame(Game next)
    {
        if (game == next)
            return;

        SaveExploration();
        game = next;
        if (game != Game.Beholder)
            settings.OtherGames.TryAdd(game.ToString(), new Exploration());
        maps.Clear();
        classicSampledScopes.Clear();
        classicUnverifiedLevels.Clear();
        LoadExploration();
        position = null;
        shownLevel = 0;
        CloseFieldPanel();
        Overview.Fit();
        UpdateLevels();
        Persist();
    }

    private void RegisterMapHotkey()
    {
        windowSource = (HwndSource)PresentationSource.FromVisual(this);
        if (windowSource == null)
            return;
        windowSource.AddHook(ProcessWindowMessage);
        hotkeyRegistered = RegisterHotKey(windowSource.Handle, MapHotkey, CtrlAltNoRepeat, (uint)KeyInterop.VirtualKeyFromKey(Key.M));
        LayoutButton.ToolTip = hotkeyRegistered
            ? "Strg+Alt+M blendet die Karte ein oder aus."
            : "Strg+Alt+M ist bereits belegt oder konnte nicht registriert werden.";
    }

    private IntPtr ProcessWindowMessage(IntPtr window, int message, IntPtr key, IntPtr data, ref bool handled)
    {
        if (message != HotkeyMessage || key.ToInt32() != MapHotkey)
            return IntPtr.Zero;

        handled = true;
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

    private async void Poll(object? sender, EventArgs args)
    {
        if (CanUseGrimrockAutomatically)
        {
            PollGrimrock();
            PollGrimrockLive();
        }
        if (!demo && (imported == null || underkeepAutomatic))
            PollUnderkeep();
        if (underkeepAutomatic || (!demo && imported == null && underkeepConnection != null))
            UpdateUnderkeepPosition();
        if (demo || imported != null)
            return;
        if (session != null && session.TryReadMap(out var next, out var geometry))
        {
            ApplyClassicLiveSample(next, geometry);
            return;
        }
        if (live)
        {
            live = false;
            Refresh();
        }
        if (scanning || DateTime.UtcNow < nextScan)
            return;
        nextScan = DateTime.UtcNow.AddSeconds(2);
        scanning = true;
        try
        {
            var candidate = await Task.Run(FindGame);
            if (closed || demo || imported != null)
                candidate.Session?.Dispose();
            else
            {
                session?.Dispose();
                session = candidate.Session;
                if (session != null)
                    SwitchGame(candidate.Title);
            }
        }
        finally
        {
            scanning = false;
        }
    }

    private static (IEobLiveSession? Session, Game Title) FindGame()
    {
        foreach (string name in new[] { "scummvm", "dosbox", "dosbox-x", "dosbox-staging", "dosbox-ece" })
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var process in processes)
                {
                    var games = name == "scummvm"
                        ? new[] { Game.Xeen, Game.Beholder, Game.DarkMoon }
                        : new[] { Game.Beholder, Game.DarkMoon, Game.MythDrannor, Game.Mm3 };
                    foreach (var game in games)
                    {
                        IEobLiveSession? candidate = (name == "scummvm", game) switch
                        {
                            (true, Game.Xeen) => XeenSession.TryConnect(process),
                            (true, Game.Beholder) => ScummVmLivePosition.TryConnect(process),
                            (true, _) => ScummVmLivePosition.TryConnectDarkMoon(process),
                            (false, Game.Beholder) => DosBoxEobSession.TryConnect(process),
                            (false, Game.DarkMoon) => DosBoxEobSession.TryConnectDarkMoon(process),
                            (false, Game.Mm3) => DosBoxEobSession.TryConnectMm3(process),
                            _ => DosBoxEobSession.TryConnectAesop(process)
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

    private void Refresh()
    {
        DemoButton.Visibility = underkeepAutomatic || grimrockAutomatic ? Visibility.Collapsed : Visibility.Visible;
        int level = demo ? demoLevel : SelectedMap() is > 0 and var activeMap ? activeMap
            : imported != null && underkeepSavedLevel > 0 && imported.GetValueOrDefault(underkeepSavedLevel)?.Underkeep == true
                ? underkeepLiveLevel > 0 ? underkeepLiveLevel : underkeepSavedLevel
                : imported?.GetValueOrDefault(grimrockSavedLevel)?.Grimrock == true ? grimrockSavedLevel
                // Saved exploration is a manual preview, not a live map.
                : imported?.Keys.Min() ?? (live ? position?.Level ?? 0 : 0);
        if (shownLevel != level)
            Overview.Fit();
        shownLevel = level;
        if (selectedLevel != shownLevel)
            selected = -1;
        UpdateCanvas(Overview, shownLevel);
        UpdateMarkerToolsVisibility();
        UpdateExplorationTools();
        MapHeading.Text = VisibleMapName(level);
        MapHeading.Visibility = string.IsNullOrWhiteSpace(MapHeading.Text) ? Visibility.Collapsed : Visibility.Visible;
        ApplyNotesVisibility();
        RefreshLegend();
        PartyButton.IsEnabled = Overview.Party >= 0 || (imported == null && live && position != null);
        GameHeading.Text = Overview.Map?.Underkeep == true ? "Underkeep"
            : Overview.Map?.Grimrock == true ? GrimrockTitle(Overview.Map)
            : !demo && (live || (imported != null && session != null)) ? GameTitleFor(game) : "";
        GameHeading.Visibility = GameHeading.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = Overview.Map?.Grimrock == true ? GrimrockTitle(Overview.Map) + (grimrockAutomatic
            ? (grimrockLive != null ? Ui(" · Live-Position", " · Live position") : Ui(" · wird beim Speichern aktualisiert", " · Updates when you save"))
            : Ui(" · gespeicherter Kartenstand", " · Saved map"))
            : Overview.Map?.Underkeep == true ? "Underkeep" + (underkeepAutomatic
                ? (underkeepLiveLevel == level ? Ui(" · Live-Position", " · Live position") : Ui(" · wird beim Speichern aktualisiert", " · Updates when you save"))
                : Ui(" · gespeicherter Kartenstand", " · Saved map"))
            : demo ? Ui("Beispielkarte", "Example map")
            : imported != null ? (imported.GetValueOrDefault(level)?.Title != null
                ? Ui("Kartenvorschau · Erics Kartenbuch", "Map preview · Eric's map book")
                : Ui("Kartenbuch · lokale Vorschau", "Map book · Local preview"))
            : live && position != null
            ? $"Live · {(session is DosBoxEobSession ? "DOSBox" : "ScummVM")} · {MapLabel(position.Level)} · {Ui("Feld", "Tile")} {Coordinates(position.Level, position.Block)}"
            : Overview.Map != null ? Ui("Gespeicherte Karte · keine Livekarte", "Saved map · not live")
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
        if (demo)
            return null;
        if (imported != null)
        {
            string? title = imported.GetValueOrDefault(level)?.LocalTitle(settings.EnglishNotes);
            return XeenSession.IsSurface(level) ? XeenMapLabel(level) : title;
        }
        if (game == Game.Mm3 && level != 0)
            return MapBookImport.LoadMm3Maps().GetValueOrDefault(level)?.LocalTitle(settings.EnglishNotes);
        if (game != Game.Xeen || level == 0)
            return null;
        return XeenSession.IsSurface(level) ? XeenMapLabel(level)
            : MapBookImport.LoadXeenMaps().GetValueOrDefault(level)?.LocalTitle(settings.EnglishNotes);
    }

    private void UpdateCanvas(MapCanvas canvas, int level)
    {
        canvas.Map = MapForLevel(level);
        DetailViewButton.Visibility = canvas.Map?.Underkeep == true ? Visibility.Visible : Visibility.Collapsed;
        if (!demo && imported == null && game == Game.Xeen && level == 28 && canvas.Map is { Reference: null } vertigo)
            vertigo.Reference = MapBookImport.LoadXeenMaps()[28];
        canvas.Party = demo ? (level == 1 ? DemoPartyBlock : -1) : imported == null && position?.Level == level ? position.Block : canvas.Map?.PreviewParty ?? -1;
        canvas.Facing = demo ? DungeonFacing.East
            : canvas.Map is { } preview && (preview.Underkeep || preview.Grimrock) ? preview.PreviewFacing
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
        if (!demo && (imported == null || underkeepAutomatic || grimrockAutomatic) && Levels.SelectedIndex != 0)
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
        var map = MapForLevel(level);
        if (map == null)
            return;
        if (level == Grimrock2Save.WorldMapLevel)
        {
            SelectTile(level, block);
            return;
        }

        var menu = new ContextMenu { PlacementTarget = Overview, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(ItemsControl parent, string label, Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => action();
            parent.Items.Add(item);
        }
        var symbols = new MenuItem { Header = Ui("Symbol setzen", "Set symbol") };
        menu.Items.Add(symbols);
        for (int i = 1; i < NoteCategories.Length; i++)
        {
            int category = i;
            Add(symbols, NoteCategories[i], () => ChangeMarker(category));
        }
        Add(menu, Ui("Notiz bearbeiten", "Edit note"), () =>
        {
            SelectTile(level, block);
            Note.Focus();
            Note.CaretIndex = Note.Text.Length;
        });
        if (map.Categories.ContainsKey(block))
            Add(menu, Ui("Symbol löschen", "Delete symbol"), () => ChangeMarker(0));
        if (map.Notes.ContainsKey(block))
            Add(menu, Ui("Marker und Notiz entfernen", "Remove marker and note"), () =>
            {
                SelectTile(level, block);
                RemoveNote(this, new RoutedEventArgs());
                CloseFieldPanel();
            });
        menu.IsOpen = true;

        void ChangeMarker(int category)
        {
            SelectTile(level, block);
            NoteCategory.SelectedIndex = category;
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
        if (underkeepAutomatic || grimrockAutomatic)
            return;
        StopFollowing();
        bool backToLive = demo || imported != null;
        imported = null;
        if (backToLive)
        {
            underkeepStamp = default;
            nextUnderkeepScan = default;
            grimrockStamp = default;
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
        ? XeenMapLabel(map.Level, map.LocalTitle(settings.EnglishNotes))
        : map.LocalTitle(settings.EnglishNotes) ?? $"Karte {map.Level}";

    private void OpenMapLibrary(object sender, RoutedEventArgs e)
    {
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
        var referenceMaps = title switch
        {
            Game.Xeen => MapBookImport.LoadXeenMaps(),
            Game.Mm3 => MapBookImport.LoadMm3Maps(),
            _ => null
        };
        var entries = (referenceMaps?.Values.Select(map =>
                new MapLibraryWindow.Entry(map.Level, MapLabelForReference(map, title), AlternateLabel: map.LocalTitle(!settings.EnglishNotes)))
                ?? Enumerable.Empty<MapLibraryWindow.Entry>())
            .Concat(exploration.Maps.Keys.Order().Select(level => new MapLibraryWindow.Entry(level,
                title == Game.Xeen ? $"Erkundet · {XeenMapLabel(level)}"
                    : $"Erkundet · {MapLabel(level)}", true)))
            .ToArray();
        var picker = new MapLibraryWindow(GameTitleFor(title), entries) { Owner = this };
        if (picker.ShowDialog() != true || picker.SelectedMap is not { } entry)
            return;

        var preview = entry.Explored
            ? RestoreMap(exploration, entry.Level, exploration.Maps[entry.Level])
            : referenceMaps![entry.Level].WithPersonalNotes();
        RestoreNotes(exploration, entry.Level, preview);
        StopFollowing();
        underkeepAutomatic = false;
        imported = new() { [entry.Level] = preview };
        demo = false;
        selected = -1;
        Levels.IsEnabled = true;
        UpdateLevels(entry.Level);
        DemoButton.Content = Ui("Zur Live-Karte", "Back to live map");
        Refresh();
    }

    private static string GrimrockTitle(LevelMap map) => map.Grimrock2 ? "Legend of Grimrock 2" : "Legend of Grimrock";

    private void OpenImportedGameLibrary(string title)
    {
        var entries = imported!.Values
            .Where(map => map.Tiles.Count > 0)
            .Select(map => new MapLibraryWindow.Entry(map.Level, MapLabel(map.Level), true,
                map.LocalTitle(!settings.EnglishNotes)))
            .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        var picker = new MapLibraryWindow(title, entries) { Owner = this };
        if (picker.ShowDialog() != true || picker.SelectedMap is not { } selectedEntry
            || imported?.ContainsKey(selectedEntry.Level) != true)
            return;

        Levels.SelectedIndex = Array.IndexOf(levelIds, selectedEntry.Level) + 1;
    }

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
        try
        {
            var result = await Task.Run(() =>
            {
                var processes = Process.GetProcessesByName("underkeep");
                int pid = processes.Length == 1 ? processes[0].Id : 0;
                foreach (var process in processes)
                    process.Dispose();
                if (pid == 0)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0);

                var latest = UnderkeepFolders().SelectMany(folder => Directory.EnumerateFiles(folder, "save_*"))
                    .Select(path => new FileInfo(path)).OrderByDescending(file => file.LastWriteTimeUtc).FirstOrDefault();
                if (latest == null)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0);
                var stamp = (latest.FullName, latest.LastWriteTimeUtc, latest.Length);
                if (stamp == previous)
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0);
                try
                {
                    var loaded = UnderkeepSave.Load(latest.FullName);
                    return (pid, stamp, (Dictionary<int, LevelMap>?)loaded.Maps, loaded.Current);
                }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or FormatException)
                {
                    // A save can be replaced during the read. Keep it eligible for retry without blocking live detection.
                    return (pid, previous, (Dictionary<int, LevelMap>?)null, 0);
                }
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
            if (result.Item3 != null)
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
            int Block(int x, int y) => (y - map.OriginY) * map.Width + x - map.OriginX;
            changed = map.Tiles.Add(Block(sample.X, sample.Y));
            if (underkeepConnection != null)
                foreach (var (x, y) in underkeepConnection.ReadNewFog(sample))
                {
                    int block = Block(x, y);
                    if (!map.UnderkeepSolidTiles.Contains(block))
                        changed |= map.Tiles.Add(block);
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
        var previous = grimrockStamp;
        try
        {
            var result = await Task.Run(() =>
            {
                bool sequel = ProcessRunning("grimrock2");
                bool running = sequel || ProcessRunning("grimrock");
                string folder = sequel ? Grimrock2Save.SaveFolder : GrimrockSave.SaveFolder;
                if (!running || !Directory.Exists(folder))
                    return (running, previous, (GrimrockSave.Snapshot?)null);
                var file = Directory.EnumerateFiles(folder, "*.sav").Select(path => new FileInfo(path))
                    .OrderByDescending(info => info.LastWriteTimeUtc).FirstOrDefault();
                if (file == null)
                    return (running, previous, (GrimrockSave.Snapshot?)null);
                var stamp = (file.FullName, file.LastWriteTimeUtc, file.Length);
                return (running, stamp, stamp == previous ? null : GrimrockSave.Load(file.FullName));
            });
            if (!CanUseGrimrockAutomatically)
                return;
            if (!result.running)
            {
                grimrockStamp = default;
                if (!grimrockAutomatic)
                    return;
                grimrockAutomatic = false;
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
            else if (result.Item3 is { } snapshot)
            {
                grimrockStamp = result.Item2;
                if (grimrockConnection != null && grimrockConnection.SecondGame != snapshot.Maps[snapshot.Level].Grimrock2)
                {
                    grimrockConnection?.Dispose();
                    grimrockConnection = null;
                    grimrockLive = null;
                }
                ShowGrimrock(snapshot);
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
            if (grimrockConnection.Read() is { } sample)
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
        bool sameGrid = previous?.Level == sample.Level && previous.SecondGame == sample.SecondGame
            && previous.Region == sample.Region && previous.Cells.AsSpan().SequenceEqual(sample.Cells)
            && previous.Features.AsSpan().SequenceEqual(sample.Features);
        if (sameGrid && previous!.Block == sample.Block && previous.Facing == sample.Facing
            && imported?.GetValueOrDefault(sample.Level)?.PreviewParty == sample.Block)
        {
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
        if (!sameGrid || current == null || current.PreviewParty != previous!.Block)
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
            imported[sample.Level] = replacement;
            current = replacement;
        }
        foreach (var map in imported.Values)
            map.PreviewParty = -1;
        current.PreviewParty = sample.Block;
        current.PreviewFacing = sample.Facing;
        grimrockSavedLevel = sample.Level;
        grimrockLive = sample;
        if (sample.SecondGame && Grimrock2Save.CreateWorldMap(imported.Values) is { } world)
            imported[Grimrock2Save.WorldMapLevel] = world;
        if (Levels.Items.Count != imported.Count + 1)
            UpdateLevels(SelectedMap());
        Refresh();
    }

    private void ToggleMapAppearance(object sender, RoutedEventArgs e)
    {
        bool open = MapAppearancePanel.Visibility != Visibility.Visible;
        MapAppearancePanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open && MoreToolbarPanel.Visibility == Visibility.Visible)
        {
            MoreToolbarPanel.Visibility = Visibility.Collapsed;
            UpdateMoreToolbarButton();
        }
        UpdateAppearanceButton();
    }

    private string Ui(string german, string english) => settings.EnglishUi ? english : german;

    private void UpdateAppearanceButton() => MapAppearanceButton.Content =
        Ui("Darstellung", "Appearance") + (MapAppearancePanel.Visibility == Visibility.Visible ? " ▴" : " ▾");

    private void ChangeUiLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (Overview == null || UiLanguagePicker.SelectedIndex < 0)
            return;
        settings.EnglishUi = UiLanguagePicker.SelectedIndex == 1;
        Overview.EnglishUi = settings.EnglishUi;
        UpdateAppearanceButton();
        MapAppearanceButton.ToolTip = Ui("Kartenpreset und Einzelanpassungen", "Map preset and individual adjustments");
        UpdateMoreToolbarButton();
        UpdateMarkerToolLabels();
        PresetHeading.Text = Ui("Kartenpreset", "Map preset");
        SavePresetButton.Content = Ui("Preset speichern", "Save preset");
        SavePresetButton.ToolTip = Ui("Aktuelle Wände, Boden und Hintergrund in diesem Preset speichern",
            "Save the current walls, floor and background in this preset");
        MapAdjustmentsHeading.Text = Ui("Einzelanpassung", "Individual adjustments");
        WallSectionHeading.Text = Ui("Wände", "Walls");
        FloorSectionHeading.Text = Ui("Boden", "Floor");
        BackgroundSectionHeading.Text = Ui("Hintergrund", "Background");
        DungeonFogToggle.Content = Ui("Dungeon-Nebel", "Dungeon fog");
        DungeonFogToggle.ToolTip = Ui("Unerforschte Bereiche mit ruhigem Nebel abdunkeln.",
            "Darken unexplored areas with still fog.");
        UpdatePresetStatus();
        HelpButton.Content = Ui("_Hilfe", "_Help");
        HelpButton.ToolTip = Ui("Bedienungsanleitung öffnen", "Open the user guide");
        LibraryButton.Content = Ui("Kartenbibliothek…", "Map library…");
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
        LegendButton.Content = Ui("Legende", "Legend");
        UpdateExplorationLabels();
        DetailViewButton.Content = Ui("Nahansicht", "Close view");
        DetailViewButton.ToolTip = Ui("Den Kartenausschnitt in gut lesbarer Größe anzeigen", "Show a readable section of the map");
        RemoveNoteButton.Content = Ui("Marker entfernen", "Remove marker");
        LayoutButton.Content = compact ? Ui("Breites Fenster", "Wide window") : Ui("Kompakt", "Compact");
        PinButton.Content = Topmost ? Ui("Angeheftet", "Pinned") : Ui("Vordergrund", "Always on top");
        DemoButton.Content = demo || imported != null ? Ui("Zur Live-Karte", "Back to live map") : Ui("Beispielkarte", "Example map");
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
            Ui("Dunkel", "Dark"), Ui("Pergament", "Parchment"), Ui("Silbergravur", "Silver engraving"),
            Ui("Kalkstein", "Limestone"), Ui("Kalksteinhöhle", "Limestone cave"));
        string thickness = Ui("Wandstärke", "Wall thickness");
        SetOptions(WallWidthPicker, thickness, Ui("Wände · Fein", "Walls · Thin"), Ui("Wände · Normal", "Walls · Normal"),
            Ui("Wände · Kräftig", "Walls · Thick"), Ui("Wände · Sehr kräftig", "Walls · Extra thick"), Ui("Wände · Individuell", "Walls · Custom"));
        SetOptions(WallPatternPicker, Ui("Wanddarstellung", "Wall style"),
            Ui("Wandstil · Linie", "Walls · Line"), Ui("Wandstil · Doppellinie", "Walls · Double line"),
            Ui("Wandstil · Schraffur", "Walls · Hatching"), Ui("Wandstil · Mauerwerk", "Walls · Masonry"), Ui("Wandstil · Felskante", "Walls · Rock edge"),
            Ui("Wandstil · Geröllsaum", "Walls · Rubble"), Ui("Wandstil · Stichsaum", "Walls · Engraving"), Ui("Wandstil · Quaderfugen", "Walls · Ashlar"),
            Ui("Wandstil · Preset", "Walls · Preset"));
        SetOptions(BackgroundTexturePicker, Ui("Hintergrund / Papier", "Background / paper"),
            Ui("Standard", "Default"), Ui("Papyrus", "Papyrus"), Ui("Gealtertes Papier", "Aged paper"),
            Ui("Leinenpapier", "Linen paper"), Ui("Schriftrolle", "Scroll"),
            Ui("Gefaltete Reisekarte", "Folded travel map"), Ui("Handgeschöpftes Papier", "Handmade paper"));
        SetOptions(FloorPatternPicker, Ui("Bodendarstellung", "Floor style"),
            Ui("Boden · Raster", "Floor · Grid"), Ui("Boden · Ohne Raster", "Floor · No grid"), Ui("Boden · Rundkacheln", "Floor · Rounded tiles"),
            Ui("Boden · Steinplatten", "Floor · Stone slabs"), Ui("Boden · Kopfstein", "Floor · Cobblestone"), Ui("Boden · Rasterkreuze", "Floor · Grid crosses"),
            Ui("Boden · Kalkstein", "Floor · Limestone"));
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
    private static readonly int[] VisibleMapStyles = [0, 1, 3, 5, 6];

    private void SelectPalette(object sender, SelectionChangedEventArgs e)
    {
        if (syncingMapAppearance || Overview == null || PalettePicker.SelectedIndex < 0)
            return;
        ApplyMapPreset(VisibleMapStyles[PalettePicker.SelectedIndex]);
    }

    private void ApplyPalette()
    {
        var background = new SolidColorBrush(settings.Theme switch
        {
            1 => Color.FromRgb(237, 218, 171),
            2 => Color.FromRgb(20, 47, 90),
            _ => Color.FromRgb(24, 37, 45)
        });
        OverviewPanel.Background = background;
        OverviewPanel.SetValue(TextBlock.ForegroundProperty, settings.Theme == 1 ? Brushes.SaddleBrown : Foreground);
        Overview.Theme = settings.Theme;
        ApplyDungeonSpriteStyle();
        Overview.SetMapBackground(ParseMapColor(settings.MapBackgrounds?.GetValueOrDefault(settings.Theme)),
            settings.MapPapers?.GetValueOrDefault(settings.Theme) ?? 0);
        displayedLegend = null;
        RefreshLegend();
        ApplyWallSettings();
        Overview.SetFloorPattern((FloorPattern)settings.FloorPattern);
        UpdatePresetStatus();
    }

    private static Color? ParseMapColor(string? value)
    {
        if (value == null || !System.Text.RegularExpressions.Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$"))
            return null;
        return (Color)ColorConverter.ConvertFromString(value);
    }

    private void ToggleDungeonFog(object sender, RoutedEventArgs e)
    {
        settings.ShowDungeonFog = DungeonFogToggle.IsChecked == true;
        Overview.SetDungeonFog(settings.ShowDungeonFog);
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
        var preset = EffectiveMapPreset(settings.Theme);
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
        else if (demo)
        {
            symbols = MapCanvas.DemoLegend;
        }
        else if (imported != null)
        {
            symbols = Overview.Map is { Underkeep: true } underkeepMap
                ? MapCanvas.ObservedSymbols(underkeepMap)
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
        if (displayedLegend == symbols)
            return;
        displayedLegend = symbols;
        Legend.Children.Clear();
        Overview.PopulateLegend(Legend, symbols);
    }

    private void ToggleLegend(object sender, RoutedEventArgs e) =>
        Legend.Visibility = Legend.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void ToggleLayout(object sender, RoutedEventArgs e) => SetLayout(!compact, true);
    private void SetLayout(bool compactMode, bool resize)
    {
        compact = compactMode;
        Legend.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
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

    private void UpdateNoteSearchButton()
    {
        if (SearchButton == null)
            return;
        double width = Overview.NotePaneWidth;
        SearchButton.Visibility = width > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (width > 0)
            SearchButton.Margin = new Thickness(width - 33, 3, 0, 0);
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
                    MapCanvas.NoteLabel(entry.Value, block, entry.Value.Notes.GetValueOrDefault(block) ?? ""))))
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
        if (updatingNote || Note?.IsEnabled != true || Note.IsReadOnly || NoteCategory.SelectedIndex < 0)
            return;
        SetTileCategory(selectedLevel, selected, NoteCategory.SelectedIndex);
    }

    private bool SetTileCategory(int level, int block, int categoryIndex)
    {
        if (level == Grimrock2Save.WorldMapLevel || MapForLevel(level) is not { } map
            || !map.Tiles.Contains(block) || categoryIndex < 0 || categoryIndex >= NoteCategories.Length)
            return false;
        string key = NoteKey(map, level, block);
        if (categoryIndex == 0)
        {
            map.Categories.Remove(block);
            if (!demo) NoteStore(map).Categories.Remove(key);
        }
        else
        {
            string category = NoteCategories[categoryIndex];
            if (!map.HasVisibleNotes)
                settings.HideNotes = false;
            map.Categories[block] = category;
            if (!demo) NoteStore(map).Categories[key] = category;
        }
        Overview.InvalidateVisual();
        ApplyNotesVisibility();
        RefreshLegend();
        if (selectedLevel == level && selected == block)
            ShowSelection();
        UpdateNoteSearch();
        if (!demo) Persist();
        return true;
    }

    private void UpdateRemoveNoteButton(LevelMap? map)
    {
        RemoveNoteButton.Visibility = Note.IsEnabled && !Note.IsReadOnly && map != null
            && (map.Notes.ContainsKey(selected) || map.Categories.ContainsKey(selected))
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RemoveNote(object sender, RoutedEventArgs e)
    {
        if (!Note.IsEnabled || Note.IsReadOnly)
            return;
        var map = MapForLevel(selectedLevel);
        if (map == null)
            return;
        map.Notes.Remove(selected);
        map.Categories.Remove(selected);
        if (!demo)
        {
            string key = NoteKey(map, selectedLevel, selected);
            var store = NoteStore(map);
            store.Notes.Remove(key);
            store.Categories.Remove(key);
            Persist();
        }
        ShowSelection();
        ApplyNotesVisibility();
        RefreshLegend();
        UpdateNoteSearch();
        Overview.InvalidateVisual();
    }

    private bool RememberTransition(DungeonPosition next, bool wasLive)
    {
        if (!wasLive || position == null || !maps.TryGetValue(position.Level, out var previousMap))
            return false;
        var type = previousMap.Floor(position.Block);
        int distance = Math.Abs(next.Block % 32 - position.Block % 32) + Math.Abs(next.Block / 32 - position.Block / 32);
        if (next.Level == position.Level && (type != DungeonTileFeature.Teleporter || distance <= 1))
            return false;
        if (type is not (DungeonTileFeature.StairsUp or DungeonTileFeature.StairsDown or DungeonTileFeature.Teleporter))
            return false;
        string key = $"{position.Level}:{position.Block}";
        var destination = new TransitionTarget(next.Level, next.Block);
        if (CurrentExploration.Transitions.GetValueOrDefault(key) == destination)
            return false;
        CurrentExploration.Transitions[key] = destination;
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
        Note.IsEnabled = map != null && selected >= 0 && map.Tiles.Contains(selected);
        Note.IsReadOnly = selectedLevel == Grimrock2Save.WorldMapLevel;
        NoteCategory.IsEnabled = Note.IsEnabled && !Note.IsReadOnly;
        NoteCategory.SelectedIndex = Math.Max(0, Array.IndexOf(NoteCategories, map?.Categories.GetValueOrDefault(selected)));
        UpdateRemoveNoteButton(map);
        var transition = SelectedTransition();
        TransitionButton.Visibility = transition == null && !IsVertigoEntrance ? Visibility.Collapsed : Visibility.Visible;
        if (IsVertigoEntrance)
            TransitionButton.Content = "Vertigo ansehen";
        else if (transition != null)
            TransitionButton.Content = $"Zum Ziel · Ebene {transition.Level}";
        Selection.Text = Note.IsEnabled
            ? $"{MapLabel(selectedLevel)} · Feld {Coordinates(selectedLevel, selected)}"
            : "Wähle ein erkundetes Feld.";
        if (Note.IsEnabled && map != null)
        {
            var floor = map.Floor(selected);
            if (floor != DungeonTileFeature.None)
                Selection.Text += " · " + FloorName(floor);
            var features = Enumerable.Range(0, 4).Select(side => map.Wall(selected, side)).Distinct()
                .Where(feature => feature != DungeonWallFeature.None).Select(WallName).Distinct();
            foreach (string feature in features)
                Selection.Text += " · " + feature;
        }
        EricNote.Text = Note.IsEnabled && map?.HasReferenceNotes == true ? map.ReferenceNote(selected, settings.EnglishNotes) : null;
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
        if (map == null)
            return;
        string key = NoteKey(map, selectedLevel, selected);
        if (string.IsNullOrWhiteSpace(Note.Text))
        {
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

        if (!demo) Persist();
    }

    private Exploration NoteStore(LevelMap map)
    {
        string? key = map.NoteProfile ?? (map.Underkeep ? "Underkeep" : map.Grimrock2 ? "Grimrock2" : map.Grimrock ? "Grimrock" : null);
        if (key == null)
            return CurrentExploration;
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

    private void SaveExploration()
    {
        foreach (var (level, map) in maps)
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
                    if (edge != DungeonEdge.Open)
                        saved.Edges[key] = edge;
                    if (wall != DungeonWallFeature.None)
                        saved.Walls[key] = wall;
                }
            }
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

    private static string FloorName(DungeonTileFeature feature) => feature switch
    {
        DungeonTileFeature.StairsUp => "Treppe nach oben", DungeonTileFeature.StairsDown => "Treppe nach unten",
        DungeonTileFeature.PressurePlate => "Druckplatte", DungeonTileFeature.Pit => "Fallgrube",
        DungeonTileFeature.Teleporter => "Teleporter", _ => "Kraftwand"
    };
    private static string WallName(DungeonWallFeature feature) => feature switch
    {
        DungeonWallFeature.Niche => "Wandnische", DungeonWallFeature.InteractiveObject => "Wandobjekt",
        DungeonWallFeature.Inscription => "Inschrift", DungeonWallFeature.DrainGrate => "Abflussrost",
        DungeonWallFeature.StonePortal => "Steinportal", DungeonWallFeature.Keyhole => "Schlüsselloch",
        DungeonWallFeature.DoorButton => "Türknopf", _ => "Hebel"
    };

    private static LevelMap MakeDemo()
    {
        var map = new LevelMap { Level = 1 };
        const int grid = DungeonPosition.GridSize;
        int[] adjacent = { -grid, 1, grid, -1 };
        string[] rows =
        {
            "######......#####.",
            "N#####......###U#.",
            "#############O###.",
            "####D###########B.",
            "##..###.###.#####.",
            "#####.#.#.###.....",
            "....#.#.#.P##.....",
            ".####.#.#####.....",
            ".####.#.....#####.",
            ".###D.##...######.",
            ".######T######H##.",
            ".L############....",
            "..#####..###..#...",
            "......####.W#E#..."
        };
        var blocks = new byte[DungeonGeometry.BlockDataSize];
        var passability = new byte[DungeonGeometry.WallFlagCount];
        var wallTypes = new byte[DungeonGeometry.WallFlagCount];
        var floor = new DungeonTileFeature[grid * grid];
        const int range = 12;
        passability[0] = 1;
        passability[2] = 8;
        passability[7] = 9;
        wallTypes[3] = 1;
        wallTypes[4] = 3;
        wallTypes[5] = 10;
        wallTypes[6] = 2;

        var symbols = new Dictionary<int, char>();
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            char symbol = rows[y][x];
            if (symbol == '.')
                continue;
            int block = (y + 8) * grid + x + 4;
            map.Tiles.Add(block);
            symbols.Add(block, symbol);
        }
        foreach (var (block, symbol) in symbols)
        {
            int exterior = -1;
            for (int side = 0; side < adjacent.Length; side++)
            {
                int neighbor = block + adjacent[side];
                if (map.Tiles.Contains(neighbor))
                    continue;
                blocks[neighbor * range + (side ^ 2)] = 1;
                if (exterior < 0)
                    exterior = side;
            }

            floor[block] = symbol switch
            {
                'U' => DungeonTileFeature.StairsUp, 'E' => DungeonTileFeature.StairsDown,
                'P' => DungeonTileFeature.PressurePlate, 'H' => DungeonTileFeature.Pit,
                'T' => DungeonTileFeature.Teleporter, _ => DungeonTileFeature.None
            };

            if (symbol is 'D' or 'O')
            {
                int side = Array.FindIndex(adjacent, delta => map.Tiles.Contains(block + delta));
                byte door = symbol == 'O' ? (byte)7 : (byte)2;
                blocks[block * range + side] = door;
                blocks[(block + adjacent[side]) * range + (side ^ 2)] = door;
            }

            byte wall = symbol switch { 'B' => 3, 'L' => 4, 'N' => 5, 'W' => 6, _ => 0 };
            if (wall != 0 && exterior >= 0)
                blocks[(block + adjacent[exterior]) * range + (exterior ^ 2)] = wall;
        }
        map.Geometry = new DungeonGeometry(blocks, passability, wallTypes, floorFeatures: floor);
        map.Notes[DemoPartyBlock] = "Hier beginnt die Erkundung.";
        map.Categories[DemoPartyBlock] = NoteCategories[7];
        map.Categories[11 * 32 + 8] = NoteCategories[6];
        map.Categories[11 * 32 + 11] = NoteCategories[3];
        map.Notes[11 * 32 + 8] = "Hebel geprüft • Lever checked";
        map.Notes[11 * 32 + 11] = "Schlüssel fehlt • Key needed";
        return map;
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
        public double WallWidth { get; set; } = 2.5;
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
        public bool EnglishNotes { get; set; }
        public bool EnglishUi { get; set; } = true;
        public double NoteFontSize { get; set; } = 14;
        public Dictionary<string, Exploration> OtherGames { get; set; } = new();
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
