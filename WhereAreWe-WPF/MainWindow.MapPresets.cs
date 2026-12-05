#nullable enable
using System.Windows;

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
        [6] = new(WallPattern.Line, 2.5, null, FloorPattern.Grid, null, 0)
    };
    private bool syncingMapAppearance;

    private void SyncMapAppearanceControls()
    {
        syncingMapAppearance = true;
        try
        {
            PalettePicker.SelectedIndex = Array.IndexOf(VisibleMapStyles, settings.Theme);
            ShowWallWidth();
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
        Overview.SetParchmentRelief(settings.ShowParchmentRelief);
        Overview.SetWallPattern((WallPattern)settings.WallPattern, UsesManualWall);
    }

    private MapPreset EffectiveMapPreset(int theme) =>
        settings.SavedMapPresets?.GetValueOrDefault(theme) ?? MapPresets[theme];

    private MapPreset CurrentMapAppearance() => new(
        (WallPattern)settings.WallPattern, settings.WallWidth, settings.WallColor,
        (FloorPattern)settings.FloorPattern, settings.MapBackgrounds?.GetValueOrDefault(settings.Theme),
        settings.MapPapers?.GetValueOrDefault(settings.Theme) ?? 0, UsesManualWall);

    private void ApplyMapPreset(int theme)
    {
        if (!MapPresets.ContainsKey(theme))
            return;
        var preset = EffectiveMapPreset(theme);

        settings.Theme = theme;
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

        string name = (PalettePicker.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "";
        PresetStatus.Text = Ui($"Preset „{name}“ gespeichert.", $"Preset “{name}” saved.");
    }

    private void ResizeToolbarPanels(object sender, SizeChangedEventArgs e)
    {
        if (AppearanceScroll == null || LegendScroll == null)
            return;
        bool narrow = e.NewSize.Width < 510;
        AppearanceScroll.MaxHeight = narrow ? Math.Clamp(e.NewSize.Height * .28, 90, 155) : 238;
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
        bool customized = CurrentMapAppearance() != EffectiveMapPreset(settings.Theme);
        bool hasSavedPreset = settings.SavedMapPresets?.ContainsKey(settings.Theme) == true;
        PresetStatus.Text = customized
            ? Ui("Individuell angepasst. Mit „Preset speichern“ übernimmst du diese Einstellungen.",
                "Customized. Choose Save preset to keep these settings.")
            : hasSavedPreset
                ? Ui("Eigene Einstellungen als Preset gespeichert.", "Your saved preset settings are active.")
                : Ui("Ein Preset lädt Wände, Boden und Hintergrund gemeinsam.",
                    "A preset loads walls, floor and background together.");
    }
}
