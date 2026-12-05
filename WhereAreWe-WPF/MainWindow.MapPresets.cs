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
        [5] = new(WallPattern.Line, 2.5, null, FloorPattern.Limestone, null, 0),
        [6] = new(WallPattern.SandstoneRelief, 2.5, null, FloorPattern.SandstoneSlabs, null, 0, ManualWall: true),
        [7] = new(WallPattern.SilverRelief, 2.5, null, FloorPattern.SilverEngravedSlabs, null, 0, ManualWall: true),
        [8] = new(WallPattern.QuillStoneRelief, 2.5, null, FloorPattern.QuillStoneSlabs, null, 0, ManualWall: true),
        [9] = new(WallPattern.EmbossedPaper, 2.5, null, FloorPattern.EmbossedPaperGrid, null, 0, ManualWall: true),
        [11] = new(WallPattern.ChiseledLimestone,2.5,null,FloorPattern.FossilLimestone,null,0,ManualWall:true),
        [12] = new(WallPattern.Obsidian,2.5,null,FloorPattern.DarkSlate,null,0,ManualWall:true)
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
        bool fixtureStyleChanged = settings.ExperimentalFixtureEffects != (FixtureEffectsToggle.IsChecked == true);
        settings.ExperimentalFixtureEffects = FixtureEffectsToggle.IsChecked == true;
        settings.ExperimentalAtmosphereDim = (int)AtmosphereDimSlider.Value;
        ApplyAtmosphereOptions();
        if (fixtureStyleChanged)
        {
            displayedLegend = null;
            RefreshLegend();
        }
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

    private void ApplyWallSettings()
    {
        Overview.SetWallStyle(settings.WallWidth, ParseMapColor(settings.WallColor));
        Overview.SetLoreJambControls(settings.ShowLoreDoorControls);
        Overview.SetParchmentRelief(settings.ShowParchmentRelief);
        Overview.SetWallPattern((WallPattern)settings.WallPattern, UsesManualWall);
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

    private void ApplyDefaultPreset(object sender, RoutedEventArgs e) => ApplyMapPreset(settings.Theme);

    private void LoadPersonalPreset(object sender, RoutedEventArgs e) =>
        ApplyMapPreset(settings.Theme, loadPersonal: true);

    private void ApplyMapPreset(int theme, bool loadPersonal = false)
    {
        if (!MapPresets.ContainsKey(theme))
            return;
        var preset = loadPersonal ? settings.SavedMapPresets?.GetValueOrDefault(theme) : MapPresets[theme];
        if (preset == null) return;

        settings.Theme = theme;
        if (!loadPersonal)
            settings.UsePresetMapSymbols = true;
        settings.WallWidth = preset.Width;
        settings.WallColor = preset.WallColor;
        settings.WallPattern = (int)preset.Wall;
        settings.ManualWallPattern = preset.ManualWall;
        settings.FloorPattern = (int)preset.Floor;
        if (preset.Background is string color)
            (settings.MapBackgrounds ??= new())[theme] = color;
        else
            settings.MapBackgrounds?.Remove(theme);
        if (preset.Paper != 0)
            (settings.MapPapers ??= new())[theme] = preset.Paper;
        else
            settings.MapPapers?.Remove(theme);

        SyncMapAppearanceControls();
        ApplyPalette();
        if (IsLoaded)
            Persist();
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
        bool open = MoreToolbarPanel.Visibility != Visibility.Visible;
        MoreToolbarPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) CloseGameOptions();
        if (open && MapAppearancePanel.Visibility == Visibility.Visible)
        {
            MapAppearancePanel.Visibility = Visibility.Collapsed;
            UpdateAppearanceButton();
        }
        UpdateMoreToolbarButton();
    }

    private void UpdateMoreToolbarButton()
    {
        if (MoreToolbarButton == null)
            return;
        MoreToolbarButton.Content = Ui("Mehr", "More") +
            (MoreToolbarPanel.Visibility == Visibility.Visible ? " ▴" : " ▾");
        LandsOfLoreImportButton.Content = Ui("Lands of Lore: Spielstand öffnen…", "Lands of Lore: Open save…");
        MoreToolbarButton.ToolTip = Ui("Weitere Bedienelemente", "More controls");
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
