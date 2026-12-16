#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    internal sealed record MapPreset(WallPattern Wall, double Width, string? WallColor,
        FloorPattern Floor, string? Background, int Paper, bool ManualWall = false);

    // A null color uses the selected profile's built-in ink or background texture.
    // The existing styles are provisional; only the Limestone combination is settled.
    private static readonly IReadOnlyDictionary<int,MapPreset> MapPresets = new Dictionary<int, MapPreset>
    {
        [0] = new(WallPattern.Line, 2.5, null, FloorPattern.Grid, null, 0),
        [1] = new(WallPattern.Line, 1.9, null, FloorPattern.Grid, null, 0),
        [3] = new(WallPattern.Line, 2.5, null, FloorPattern.Grid, null, 0),
        [5] = new(WallPattern.KarstLimestone, 2.5, null, FloorPattern.KarstPaving, null, 0, ManualWall: true),
        [6] = new(WallPattern.SandstoneRelief, 2.5, null, FloorPattern.SandstoneSlabs, null, 0, ManualWall: true),
        [7] = new(WallPattern.SilverRelief, 2.5, null, FloorPattern.SilverEngravedSlabs, null, 0, ManualWall: true),
        [8] = new(WallPattern.QuillStoneRelief, 2.5, null, FloorPattern.QuillStoneSlabs, null, 0, ManualWall: true),
        [9] = new(WallPattern.EmbossedPaper, 2.5, null, FloorPattern.EmbossedPaperGrid, null, 0, ManualWall: true),
        [11] = new(WallPattern.ChiseledLimestone,2.5,null,FloorPattern.FossilLimestone,null,0,ManualWall:true),
        [12] = new(WallPattern.Obsidian,2.5,null,FloorPattern.DarkSlate,null,0,ManualWall:true),
        [DungeonSprites.ChiseledBronze] = new(WallPattern.ChiseledBronze,2.5,null,FloorPattern.BasaltSlabs,null,0,ManualWall:true)
    };
    private bool syncingMapAppearance;
    private bool syncingAtmosphere;

    private void ApplyAtmosphereOptions()
    {
        if (AtmosphereOptions == null || Overview == null) return;
        syncingAtmosphere = true;
        try
        {
            AtmosphereOptions.Visibility = Visibility.Visible;
            AtmosphereTourHint.Visibility = demo ? Visibility.Visible : Visibility.Collapsed;
            WalkingFigureToggle.IsChecked = settings.ExperimentalWalkingFigure;
            TorchToggle.IsChecked = settings.ExperimentalWallTorches;
            FixtureEffectsToggle.IsChecked = settings.ExperimentalFixtureEffects;
            FixturePreviewButton.Visibility = demo && settings.ExperimentalFixtureEffects ? Visibility.Visible : Visibility.Collapsed;
            AtmosphereDimSlider.Value = Math.Clamp(settings.ExperimentalAtmosphereDim,0,55);
            Overview.SetAtmosphere(settings.ExperimentalWalkingFigure, settings.ExperimentalWallTorches,
                settings.ExperimentalAtmosphereDim,demo);
            bool liveMap = !demo && !IsSeparateLibraryPreview && Overview.Party >= 0 &&
                (live || loreLiveMode || underkeepAutomatic || grimrockAutomatic || SchickLiveMode || StarLiveMode || RivaLiveMode);
            Overview.SetFixtureEffects(settings.ExperimentalFixtureEffects && SystemParameters.ClientAreaAnimation,liveMap);
        }
        finally { syncingAtmosphere = false; }
    }

    private void PreviewFixtureEffects(object sender,RoutedEventArgs e) => Overview.PreviewFixtureEffects();

    private void AtmosphereChanged(object sender,RoutedEventArgs e)
    {
        if (syncingAtmosphere || Overview == null || WalkingFigureToggle == null || TorchToggle == null || FixtureEffectsToggle == null || AtmosphereDimSlider == null)
            return;
        settings.ExperimentalWalkingFigure = WalkingFigureToggle.IsChecked == true;
        settings.ExperimentalWallTorches = TorchToggle.IsChecked == true;
        settings.ExperimentalFixtureEffects = FixtureEffectsToggle.IsChecked == true;
        settings.ExperimentalAtmosphereDim = (int)AtmosphereDimSlider.Value;
        ApplyAtmosphereOptions();
        Persist();
    }

    private void SyncMapAppearanceControls()
    {
        syncingMapAppearance = true;
        try
        {
            PalettePicker.SelectedIndex = Array.IndexOf(VisibleMapStyles, settings.Theme);
            ShowWallWidth();
            LoreDoorControlsToggle.IsChecked = settings.ShowLoreDoorControls;
            ParchmentReliefToggle.Visibility = settings.Theme == 1 ? Visibility.Visible : Visibility.Collapsed;
            ParchmentReliefToggle.IsChecked = settings.ShowParchmentRelief;
            WallPatternPicker.SelectedIndex = UsesManualWall
                ? Math.Clamp(settings.WallPattern, 0, WallPatternPicker.Items.Count - 2)
                : WallPatternPicker.Items.Count - 1;
            FloorPatternPicker.SelectedIndex = Math.Clamp(settings.FloorPattern, 0, FloorPatternPicker.Items.Count - 1);
            BackgroundTexturePicker.SelectedIndex = Math.Clamp(settings.MapPapers?.GetValueOrDefault(settings.Theme) ?? 0,
                0, BackgroundTexturePicker.Items.Count - 1);
        }
        finally { syncingMapAppearance = false; }
    }

    private void ToggleLoreDoorControls(object sender, RoutedEventArgs e)
    {
        settings.ShowLoreDoorControls = LoreDoorControlsToggle.IsChecked == true;
        Overview.SetLoreJambControls(settings.ShowLoreDoorControls);
        displayedLegend = null;
        RefreshLegend();
        Persist();
    }

    private void ToggleParchmentRelief(object sender, RoutedEventArgs e)
    {
        if (settings.Theme != 1)
            return;
        settings.ShowParchmentRelief = ParchmentReliefToggle.IsChecked == true;
        Overview.SetParchmentRelief(settings.ShowParchmentRelief);
        Persist();
    }

    private bool UsesManualWall => settings.ManualWallPattern ?? (settings.WallPattern != (int)WallPattern.Line);

    private void UpgradeLegacyLimestoneAppearance()
    {
        if (settings.LimestoneThemeVersion >= 1)
            return;
        settings.LimestoneThemeVersion = 1;
        // Only migrate the old unmodified stock look. An explicit wall,
        // paper, width or floor override remains a personal choice.
        if (settings.Theme == 5 && !UsesManualWall && settings.WallPattern == (int)WallPattern.Line &&
            settings.FloorPattern == (int)FloorPattern.Limestone && settings.WallWidth == 2.5 &&
            settings.WallColor == null && settings.MapBackgrounds?.GetValueOrDefault(5) == null &&
            (settings.MapPapers?.GetValueOrDefault(5) ?? 0) == 0)
            SetMapMaterials(MapPresets[5]);
    }

    private void ApplyWallSettings()
    {
        Overview.SetWallPattern((WallPattern)settings.WallPattern, UsesManualWall);
        Overview.SetWallStyle(settings.WallWidth, ParseMapColor(settings.WallColor));
        Overview.SetLoreJambControls(settings.ShowLoreDoorControls);
        Overview.SetParchmentRelief(settings.ShowParchmentRelief);
    }

    private MapPreset CurrentMapAppearance() => new(
        (WallPattern)settings.WallPattern, settings.WallWidth, settings.WallColor,
        (FloorPattern)settings.FloorPattern, settings.MapBackgrounds?.GetValueOrDefault(settings.Theme),
        settings.MapPapers?.GetValueOrDefault(settings.Theme) ?? 0, UsesManualWall);

    private void ConfigurePresetPicker()
    {
        foreach (var item in PalettePicker.Items.OfType<ComboBoxItem>())
            item.AddHandler(PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler((_, _) => ReapplySelectedPreset(item)), true);
        PalettePicker.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || !PalettePicker.IsDropDownOpen) return;
            var highlighted = PalettePicker.Items.OfType<ComboBoxItem>().FirstOrDefault(item => item.IsHighlighted);
            ReapplySelectedPreset(highlighted ?? PalettePicker.SelectedItem);
        };
    }

    private void ReapplySelectedPreset(object? item)
    {
        // WPF raises SelectionChanged only when choosing a different entry.
        // Confirming the same item restores its stock palette, too.
        if (!syncingMapAppearance &&
            item != null && ReferenceEquals(item,PalettePicker.SelectedItem))
            ApplyMapPreset(settings.Theme);
    }

    private void ApplyDefaultPreset(object sender, RoutedEventArgs e) => ApplyMapPreset(settings.Theme, preserveSymbols: true);

    private void LoadPersonalPreset(object sender, RoutedEventArgs e) =>
        ApplyMapPreset(settings.Theme, loadPersonal: true);

    private void ApplyMapPreset(int theme, bool loadPersonal = false, bool preserveSymbols = false)
    {
        if (!MapPresets.ContainsKey(theme))
            return;
        var preset = loadPersonal ? settings.SavedMapPresets?.GetValueOrDefault(theme) : MapPresets[theme];
        if (preset == null) return;

        if (!loadPersonal && !preserveSymbols)
            settings.UsePresetMapSymbols = true;
        SetMapPresetData(theme,preset);

        SyncMapAppearanceControls();
        ApplyPalette();
        if (IsLoaded)
            Persist();
    }

    // One atomic theme choice. Leave accessibility settings, notes and saved
    // personal appearance variants untouched. The last custom map-icon set
    // remains stored but dormant until the user chooses to restore it.
    internal static int WorkshopToolbarStyleForTheme(int theme) => MarkerPalette.AutomaticStyleForTheme(theme);

    private bool IsWholeWorkshopThemeActive(int theme) =>
        settings.Theme == theme && MapPresets.TryGetValue(theme, out var preset) &&
        CurrentMapAppearance() == preset && settings.UsePresetMapSymbols &&
        settings.UseDungeonSprites && MarkerTools.All(tool =>
            MarkerPalette.ResolvedStyle(tool.Id, settings.MarkerToolStyles, true, theme) ==
            WorkshopToolbarStyleForTheme(theme));

    private sealed record WorkshopThemeSnapshot(int Theme, MapPreset MapAppearance, bool DefaultSymbols,
        bool AutomaticTools, Dictionary<int, int?>? Tools, Dictionary<int, string>? Backgrounds,
        Dictionary<int, int>? Papers);

    private WorkshopThemeSnapshot? undoWholeWorkshopTheme;
    private int? appliedWorkshopTheme;

    private WorkshopThemeSnapshot CaptureWorkshopTheme() =>
        new(settings.Theme, CurrentMapAppearance(), settings.UsePresetMapSymbols, settings.UseDungeonSprites,
            settings.MarkerToolStyles, settings.MapBackgrounds, settings.MapPapers);

    private void RestoreWorkshopTheme(WorkshopThemeSnapshot previous)
    {
        settings.Theme = previous.Theme;
        SetMapMaterials(previous.MapAppearance);
        settings.UsePresetMapSymbols = previous.DefaultSymbols;
        settings.UseDungeonSprites = previous.AutomaticTools;
        settings.MarkerToolStyles = previous.Tools;
        settings.MapBackgrounds = previous.Backgrounds;
        settings.MapPapers = previous.Papers;
    }

    private bool ApplyWholeWorkshopTheme(int theme)
    {
        if (!MapPresets.TryGetValue(theme, out var preset))
            return false;

        var previous = CaptureWorkshopTheme();
        // Detach before writing the new theme's entries so failure and Undo
        // restore every per-theme customization, not only the active one.
        if (settings.MapBackgrounds is { } backgrounds) settings.MapBackgrounds = new(backgrounds);
        if (settings.MapPapers is { } papers) settings.MapPapers = new(papers);
        SetMapPresetData(theme, preset);
        settings.UsePresetMapSymbols = true;
        settings.UseDungeonSprites = true;
        settings.MarkerToolStyles = null;
        if (!TryPersist())
        {
            RestoreWorkshopTheme(previous);
            return false;
        }
        undoWholeWorkshopTheme = previous;
        appliedWorkshopTheme = theme;
        RefreshWholeWorkshopTheme();
        return true;
    }

    private bool CanUndoWholeWorkshopTheme => undoWholeWorkshopTheme != null &&
        appliedWorkshopTheme is int theme && IsWholeWorkshopThemeActive(theme);

    private bool UndoWholeWorkshopTheme()
    {
        if (!CanUndoWholeWorkshopTheme || undoWholeWorkshopTheme is not { } previous)
            return false;
        var current = CaptureWorkshopTheme();
        RestoreWorkshopTheme(previous);
        if (!TryPersist())
        {
            RestoreWorkshopTheme(current);
            return false;
        }
        undoWholeWorkshopTheme = null;
        appliedWorkshopTheme = null;
        RefreshWholeWorkshopTheme();
        return true;
    }

    private void RefreshWholeWorkshopTheme()
    {
        // Do not let an old, unapplied symbol preview cover the selected pack.
        previewMarkerToolStyles = null;
        Overview.ClearDungeonSpriteStylePreview();
        Overview.PreviewMapSymbolSize(null);
        SyncMapAppearanceControls();
        ApplyPalette();
    }

    private void SetMapMaterials(MapPreset preset)
    {
        settings.WallWidth = preset.Width;
        settings.WallColor = preset.WallColor;
        settings.WallPattern = (int)preset.Wall;
        settings.ManualWallPattern = preset.ManualWall;
        settings.FloorPattern = (int)preset.Floor;
    }

    private void SetMapPresetData(int theme, MapPreset preset)
    {
        settings.Theme = theme;
        SetMapMaterials(preset);
        if (preset.Background is string color)
            (settings.MapBackgrounds ??= new())[theme] = color;
        else
            settings.MapBackgrounds?.Remove(theme);
        if (preset.Paper != 0)
            (settings.MapPapers ??= new())[theme] = preset.Paper;
        else
            settings.MapPapers?.Remove(theme);
    }
    private void SaveMapPreset(object sender, RoutedEventArgs e)
    {
        int theme = settings.Theme;
        if (!MapPresets.ContainsKey(theme))
            return;

        var saved = settings.SavedMapPresets ??= new();
        saved.TryGetValue(theme, out var previous);
        saved[theme] = CurrentMapAppearance();
        if (!TryPersist())
        {
            if (previous != null)
                saved[theme] = previous;
            else
                saved.Remove(theme);
            PresetStatus.Text = Ui("Das Preset konnte nicht gespeichert werden.", "The preset could not be saved.");
            return;
        }

        UpdatePresetStatus();
        string name = (PalettePicker.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "";
        PresetStatus.Text = Ui($"Preset „{name}“ gespeichert.", $"Preset “{name}” saved.");
    }

    private void ResizeToolbarPanels(object sender, SizeChangedEventArgs e)
    {
        if (AppearanceScroll == null || LegendScroll == null)
            return;
        bool narrow = e.NewSize.Width < 510;
        AppearanceScroll.MaxHeight = Math.Max(105, e.NewSize.Height * .50 - 3);
        LegendScroll.MaxHeight = narrow ? Math.Clamp(e.NewSize.Height * .13, 45, 70) : 100;
    }

    private void ToggleMoreToolbar(object sender, RoutedEventArgs e)
    {
        bool open = !MoreToolbarDrawer.Expanded;
        MoreToolbarDrawer.SetExpanded(open);
        if (open) CloseGameOptions(animate: true);
        if (open && MapAppearanceDrawer.Expanded)
        {
            MapAppearanceDrawer.SetExpanded(false);
            UpdateAppearanceButton();
        }
        UpdateMoreToolbarButton();
    }

    private void UpdateMoreToolbarButton()
    {
        if (MoreToolbarButton == null)
            return;
        MoreToolbarButton.Content = Ui("Hilfe & Extras", "Help & extras") +
            (MoreToolbarDrawer.Expanded ? " ▴" : " ▾");
        LandsOfLoreImportButton.Content = Ui("Lands of Lore: Spielstand öffnen…", "Lands of Lore: Open save…");
        MoreToolbarButton.ToolTip = Ui("Hilfe, Updates und Lands of Lore verbinden", "Help, updates and connecting Lands of Lore");
    }

    private void UpdatePresetStatus()
    {
        if (PresetStatus == null || !MapPresets.ContainsKey(settings.Theme))
            return;
        var stock = MapPresets[settings.Theme];
        var personal = settings.SavedMapPresets?.GetValueOrDefault(settings.Theme);
        var current = CurrentMapAppearance();
        LoadPersonalPresetButton.Visibility = personal != null ? Visibility.Visible : Visibility.Collapsed;
        SavePresetButton.Content = Ui("Eigene Variante speichern", "Save personal variant");
        SavePresetButton.ToolTip = Ui("Wände, Boden und Hintergrund als eigene Variante speichern.",
            "Save walls, floor and background as a personal variant.");
        ApplyDefaultPresetButton.ToolTip = Ui("Voreingestellte Wände, Boden und Hintergrund laden.",
            "Apply the preset's built-in walls, floor and background.");
        PresetStatus.Text = current == stock
            ? Ui("Die voreingestellte Kombination ist aktiv.", "The built-in combination is active.")
            : current == personal
                ? Ui("Deine gespeicherte Variante ist aktiv.", "Your saved variant is active.")
                : Ui("Wand, Boden oder Hintergrund sind individuell angepasst.", "Walls, floor or background are customized.");
    }
}
