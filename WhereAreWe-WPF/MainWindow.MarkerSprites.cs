#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private bool UseDungeonSprites => settings.UseDungeonSprites;
    private Button? spriteGalleryButton;
    private IReadOnlyDictionary<int, int?>? previewMarkerToolStyles;
    private bool previewAutomaticMarkerSprites;

    private int MapObjectChoice => settings.MapObjectStyle is int fixedChoice &&
        (fixedChoice == MarkerPalette.Classic || fixedChoice == MarkerPalette.FollowMap || DungeonSprites.Presets.Contains(fixedChoice))
        ? fixedChoice
        : UseDungeonSprites ? MarkerPalette.FollowMap : MarkerPalette.Classic;

    private int? MapObjectPreset(int choice) => choice == MarkerPalette.Classic ? null :
        choice == MarkerPalette.FollowMap ? settings.Theme : choice;

    private void AddSpriteGalleryButton()
    {
        spriteGalleryButton = new Button
        {
            Width = 33, Height = 30, Margin = new Thickness(0,0,0,5), Padding = new Thickness(0),
            Content = SpriteImage(DungeonSprites.Object("door"), 17)
        };
        spriteGalleryButton.Click += (_, _) => OpenSpriteGallery();
        MarkerToolList.Children.Add(spriteGalleryButton);
        Overview.MarkerPreviewSprite = id => MarkerToolStyle(id) is int style && style != MarkerPalette.Classic
            ? DungeonSprites.Tool(id, style) : null;
    }

    private int? MarkerToolStyle(int id) => previewMarkerToolStyles is { } preview
        ? MarkerPalette.ResolvedStyle(id, preview, previewAutomaticMarkerSprites, settings.Theme)
        : MarkerPalette.ResolvedStyle(id, settings.MarkerToolStyles, UseDungeonSprites, settings.Theme);

    private static FrameworkElement CreateMarkerToolContent(MarkerTool tool, int style) =>
        style == MarkerPalette.Classic ? ClassicMarkerGlyph(tool) : SpriteImage(DungeonSprites.Tool(tool.Id, style), 23);

    private void RefreshMarkerToolPalette(bool cancelHiddenTool = true)
    {
        foreach (var tool in MarkerTools)
            if (markerButtons.TryGetValue(tool.Id, out var button))
            {
                int? style = MarkerToolStyle(tool.Id);
                button.Visibility = style.HasValue ? Visibility.Visible : Visibility.Collapsed;
                if (style is int visibleStyle)
                    button.Content = CreateMarkerToolContent(tool, visibleStyle);
            }
        if (cancelHiddenTool && activeMarkerTool is int id && MarkerToolStyle(id) == null)
            ActivateMarkerTool(null);
    }

    private static FrameworkElement ClassicMarkerGlyph(MarkerTool tool) => new TextBlock
        {
            Text = tool.Glyph, FontSize = 21, FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Foreground = MarkerBrushes[tool.Id]
        };

    private void ApplyDungeonSpriteStyle()
    {
        Overview.SetDungeonSpriteStyle(MapObjectPreset(MapObjectChoice), settings.MapObjectStyles, settings.MapSymbolSizePercent);
        RefreshMarkerToolPalette();
        if (spriteGalleryButton != null)
            spriteGalleryButton.Content = SpriteImage(DungeonSprites.Object("door", MapObjectPreset(MapObjectChoice) ?? settings.Theme), 17);
    }

    private static Image SpriteImage(ImageSource source, double size) => new()
    {
        Source = source, Width = size, Height = size, Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };

    private void UpdateSpriteGalleryLabel()
    {
        if (spriteGalleryButton == null)
            return;
        var title = Ui("Werkzeugleiste anpassen", "Customize toolbar");
        spriteGalleryButton.ToolTip = title;
        AutomationProperties.SetName(spriteGalleryButton, title);
    }

    private void OpenSpriteGallery()
    {
        CreateSpriteGallery(this).ShowDialog();
    }

    internal Window CreateSpriteGallery(Window? owner = null)
    {
        var title = Ui("Symbolwerkstatt", "Icon workshop");
        var gallery = new Window
        {
            Title = title, ShowInTaskbar = false, Icon = Icon,
            Width = 690, MinWidth = 390, MinHeight = 210, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.CanResizeWithGrip,
            FontFamily = FontFamily, FontSize = FontSize, Background = new SolidColorBrush(Color.FromRgb(26,39,47)),
            Foreground = Brushes.WhiteSmoke
        };
        if (owner != null)
        {
            gallery.Owner = owner;
            gallery.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FitGalleryToMonitor(gallery, owner);
        }
        gallery.Resources[typeof(Button)] = Resources[typeof(Button)];
        bool toolsPreviewed = false, objectsPreviewed = false;
        var body = new StackPanel { Margin = new Thickness(19,15,19,14) };
        body.Children.Add(new TextBlock
        {
            Text = Ui("Meine Werkzeugleiste", "My toolbar"), FontSize = 25, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(242,212,159))
        });
        body.Children.Add(new TextBlock
        {
            Text = Ui("Pro Spalte ein Symbol anklicken. Ein zweiter Klick blendet das Werkzeug aus. Feste Stile bleiben beim Kartenwechsel erhalten.",
                "Click one icon per column. Click it again to hide the tool. Fixed styles stay the same when the map preset changes."),
            Foreground = new SolidColorBrush(Color.FromRgb(187,203,212)), TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0,4,0,9)
        });

        string PresetName(int preset) => preset switch
        {
            MarkerPalette.FollowMap => Ui("Wie Kartenpreset", "Follow map preset"),
            MarkerPalette.Classic => Ui("Klassisch", "Classic"),
            0 => Ui("Dunkel", "Dark"),
            1 => Ui("Pergament", "Parchment"),
            3 => Ui("Silbergravur", "Silver engraving"),
            5 => Ui("Kalkstein", "Limestone"),
            6 => Ui("Kalksteinhöhle", "Limestone cave"),
            _ => Ui("Kartenpreset", "Map preset")
        };
        var draft = settings.MarkerToolStyles == null ? new Dictionary<int, int?>() : new(settings.MarkerToolStyles);
        var mapIcons = new CheckBox
        {
            Content = Ui("Automatische Werkzeuge folgen dem Kartenpreset", "Automatic tools follow the map preset"),
            IsChecked = UseDungeonSprites, Foreground = Brushes.WhiteSmoke, Margin = new Thickness(0,0,0,6)
        };
        AutomationProperties.SetAutomationId(mapIcons, "PaletteAutoTools");
        var matrix = new Grid { MinWidth = 582 };
        matrix.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(131) });
        foreach (var tool in MarkerTools)
            matrix.ColumnDefinitions.Add(new ColumnDefinition());
        void AddCell(UIElement cell, int row, int column)
        {
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            matrix.Children.Add(cell);
        }

        string ShortName(int id) => id switch
        {
            0 => Ui("Notiz", "Note"), 1 => Ui("Hinweis", "Hint"), 2 => Ui("Schlüssel", "Key"),
            3 => Ui("Offen", "Open"), 4 => Ui("Erledigt", "Done"), 5 => Ui("Gesperrt", "Blocked"),
            6 => Ui("Unklar", "Unknown"), _ => Ui("Wichtig", "Important")
        };
        matrix.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddCell(new TextBlock { Text = Ui("Symbolstil", "Icon style"), FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(2,0,0,4) }, 0, 0);
        for (int col = 0; col < MarkerTools.Length; col++)
            AddCell(new TextBlock { Text = ShortName(MarkerTools[col].Id), FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0,0,0,4) }, 0, col + 1);

        var count = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.LightSteelBlue };
        var cells = new List<(int Choice, MarkerTool Tool, Button Button, Grid Artwork, TextBlock Check)>();
        foreach (var choice in new[] { MarkerPalette.FollowMap, MarkerPalette.Classic }.Concat(DungeonSprites.Presets))
        {
            int row = matrix.RowDefinitions.Count;
            matrix.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            AddCell(new TextBlock
            {
                Text = PresetName(choice), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2,0,3,0),
                Foreground = choice == MarkerPalette.FollowMap ? Brushes.LightSteelBlue : Brushes.WhiteSmoke
            }, row, 0);
            for (int col = 0; col < MarkerTools.Length; col++)
            {
                var tool = MarkerTools[col];
                var artwork = new Grid();
                var check = new TextBlock { Text = "✓", Foreground = Brushes.PaleGreen, FontSize = 10,
                    FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0,0,2,0), IsHitTestVisible = false };
                var cell = new Button { Content = artwork, Height = 33, Margin = new Thickness(2), Padding = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                AutomationProperties.SetAutomationId(cell, $"PaletteStyle_{tool.Id}_{choice}");
                AutomationProperties.SetName(cell, $"{Ui(tool.De, tool.En)}: {PresetName(choice)}");
                cell.ToolTip = AutomationProperties.GetName(cell);
                cells.Add((choice, tool, cell, artwork, check));
                cell.Click += (_, _) => { MarkerPalette.Toggle(draft, tool.Id, choice); UpdateSelection(); PreviewTools(); };
                AddCell(cell, row, col + 1);
            }
        }

        void PreviewTools()
        {
            toolsPreviewed = true;
            previewMarkerToolStyles = draft;
            previewAutomaticMarkerSprites = mapIcons.IsChecked == true;
            RefreshMarkerToolPalette(cancelHiddenTool: false);
            Overview.InvalidateVisual();
        }

        var reset = new Button { Content = Ui("Standard wiederherstellen", "Restore defaults"), Margin = new Thickness(9,0,0,0),
            Padding = new Thickness(8,3,8,3) };
        AutomationProperties.SetAutomationId(reset, "PaletteReset");
        reset.Click += (_, _) => { draft.Clear(); UpdateSelection(); PreviewTools(); };
        void UpdateSelection()
        {
            foreach (var (choice, tool, cell, artwork, check) in cells)
            {
                bool selected = MarkerPalette.ChoiceFor(tool.Id, draft) == choice;
                int style = choice == MarkerPalette.FollowMap
                    ? MarkerPalette.ResolvedStyle(tool.Id, null, mapIcons.IsChecked == true, settings.Theme)!.Value : choice;
                artwork.Children.Clear();
                artwork.Children.Add(CreateMarkerToolContent(tool, style));
                artwork.Children.Add(check);
                check.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
                cell.Background = selected ? Brushes.DarkSlateGray : Brushes.Transparent;
                AutomationProperties.SetItemStatus(cell, selected ? Ui("Ausgewählt", "Selected") : "");
            }
            int amount = MarkerTools.Count(tool => MarkerPalette.ChoiceFor(tool.Id, draft).HasValue);
            count.Text = Ui($"{amount} von {MarkerTools.Length} Werkzeugen sichtbar", $"{amount} of {MarkerTools.Length} tools visible");
        }
        var matrixScroll = new ScrollViewer { Content = matrix, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        body.Children.Add(matrixScroll);
        var summary = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2,7,0,2) };
        summary.Children.Add(count);
        summary.Children.Add(reset);
        body.Children.Add(summary);
        body.Children.Add(mapIcons);
        mapIcons.Margin = new Thickness(2,7,0,1);
        mapIcons.Checked += (_, _) => { UpdateSelection(); PreviewTools(); };
        mapIcons.Unchecked += (_, _) => { UpdateSelection(); PreviewTools(); };
        UpdateSelection();

        body.Children.Add(GalleryCaption(Ui("Kartensymbole aus dem Spiel", "Map symbols detected in-game")));
        body.Children.Add(new TextBlock
        {
            Text = Ui("Beim Anklicken ändern sich Karte und Legende sofort. Eigene Werkzeugmarker stehen nicht in der Legende.",
                "Click a variant to preview it on the map and in the legend. Manual tool markers are not listed in the legend."),
            Foreground = Brushes.LightSteelBlue, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,7)
        });
        var scaleRow = new DockPanel { Margin = new Thickness(2,1,1,9) };
        var scaleName = Ui("Symbolgröße auf der Karte:", "Map symbol size:");
        var scaleLabel = new TextBlock { Text = scaleName, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0,0,10,0) };
        var scaleValue = new TextBlock { Width = 45, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brushes.LightSteelBlue };
        var sizeSlider = new Slider
        {
            Minimum = MapSymbolSize.Minimum, Maximum = MapSymbolSize.Maximum,
            TickFrequency = MapSymbolSize.Step, IsSnapToTickEnabled = true, SmallChange = MapSymbolSize.Step, LargeChange = 10,
            Value = MapSymbolSize.Normalize(settings.MapSymbolSizePercent), IsMoveToPointEnabled = true,
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = Ui("Skaliert Spielobjekte und eigene Marker auf der Karte. Werkzeugleiste und Legende bleiben gleich groß.",
                "Scales detected objects and personal markers on the map. Toolbar and legend keep their size.")
        };
        AutomationProperties.SetAutomationId(sizeSlider, "PaletteMapSymbolSize");
        AutomationProperties.SetName(sizeSlider, scaleName);
        AutomationProperties.SetAutomationId(scaleValue, "PaletteMapSymbolSizeValue");
        var sizePreview = SpriteImage(DungeonSprites.Object("door", settings.Theme), 16);
        var previewFrame = new Border { Width = 68, Height = 66, Margin = new Thickness(4,0,0,0), Child = sizePreview };
        int ChosenSize() => MapSymbolSize.Normalize((int)sizeSlider.Value);
        void UpdateSizeLabel()
        {
            int percent = ChosenSize();
            scaleValue.Text = $"{percent} %";
            sizePreview.Width = sizePreview.Height = 16 * MapSymbolSize.Factor(percent);
        }
        sizeSlider.ValueChanged += (_, _) =>
        {
            UpdateSizeLabel();
            Overview.PreviewMapSymbolSize(ChosenSize());
        };
        UpdateSizeLabel();
        DockPanel.SetDock(scaleValue, Dock.Right);
        DockPanel.SetDock(previewFrame, Dock.Right);
        scaleRow.Children.Add(scaleLabel);
        scaleRow.Children.Add(previewFrame);
        scaleRow.Children.Add(scaleValue);
        scaleRow.Children.Add(sizeSlider);
        body.Children.Add(scaleRow);
        var draftObjects = settings.MapObjectStyles == null ? new Dictionary<string, int>(StringComparer.Ordinal)
            : new(settings.MapObjectStyles, StringComparer.Ordinal);
        var mapStyle = new ComboBox
        {
            Width = 165, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(8,0,0,0)
        };
        AutomationProperties.SetAutomationId(mapStyle, "PaletteMapStyle");
        AutomationProperties.SetName(mapStyle, Ui("Standardstil für Kartenobjekte", "Default icon style for map objects"));
        foreach (int choice in new[] { MarkerPalette.FollowMap, MarkerPalette.Classic }.Concat(DungeonSprites.Presets))
            mapStyle.Items.Add(new ComboBoxItem { Content = PresetName(choice), Tag = choice });
        mapStyle.SelectedItem = mapStyle.Items.OfType<ComboBoxItem>().Single(item => (int)item.Tag == MapObjectChoice);
        int ChosenMapStyle() => (int)((ComboBoxItem)mapStyle.SelectedItem).Tag;
        var baseStyle = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2,0,0,6) };
        baseStyle.Children.Add(new TextBlock { Text = Ui("Standardstil:", "Default style:"), VerticalAlignment = VerticalAlignment.Center });
        baseStyle.Children.Add(mapStyle);
        body.Children.Add(baseStyle);

        var objects = new Grid { MinWidth = 570 };
        objects.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        int[] variants = [MapSymbolPalette.FollowDefault, MapSymbolPalette.Classic, .. DungeonSprites.Presets];
        for (int i = 0; i < variants.Length; i++)
            objects.ColumnDefinitions.Add(new ColumnDefinition());
        void AddObjectCell(UIElement cell, int r, int c)
        {
            Grid.SetRow(cell, r);
            Grid.SetColumn(cell, c);
            objects.Children.Add(cell);
        }

        string VariantName(int choice) => choice == MapSymbolPalette.FollowDefault ? Ui("Standard", "Default") : PresetName(choice);
        objects.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddObjectCell(new TextBlock { Text = Ui("Spielobjekt", "In-game object"), FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2,0,0,0) }, 0, 0);
        for (int col = 0; col < variants.Length; col++)
            AddObjectCell(new TextBlock { Text = VariantName(variants[col]), FontSize = 10.5, TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2,0,2,2) }, 0, col + 1);

        var classicCanvas = new MapCanvas { Theme = 0 };
        var classics = MapCanvas.MapSymbolKinds.ToDictionary(o => o.Key, o => classicCanvas.ClassicObjectPreview(o.Key));
        var previews = new List<(string Key, int Variant, Button Cell, Grid Artwork, TextBlock Check)>();
        for (int row = 0; row < MapCanvas.MapSymbolKinds.Length; row++)
        {
            var (key, de, en) = MapCanvas.MapSymbolKinds[row];
            var label = Ui(de, en);
            objects.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            AddObjectCell(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2,0,2,0), FontSize = 12 }, row + 1, 0);
            for (int col = 0; col < variants.Length; col++)
            {
                int variant = variants[col];
                var artwork = new Grid();
                var check = new TextBlock { Text = "✓", Foreground = Brushes.PaleGreen, FontSize = 10,
                    FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0,0,2,0), IsHitTestVisible = false };
                var cell = new Button { Content = artwork, Height = 31, Margin = new Thickness(2), Padding = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                AutomationProperties.SetAutomationId(cell, $"MapObject_{key}_{variant}");
                AutomationProperties.SetName(cell, $"{label}: {VariantName(variant)}");
                cell.ToolTip = AutomationProperties.GetName(cell);
                cell.Click += (_, _) =>
                {
                    MapSymbolPalette.Select(draftObjects, key, variant, DungeonSprites.Presets);
                    PreviewMapChoices();
                };
                previews.Add((key, variant, cell, artwork, check));
                AddObjectCell(cell, row + 1, col + 1);
            }
        }

        void UpdateMapPreview()
        {
            int doorChoice = MapSymbolPalette.Choice("door", draftObjects, DungeonSprites.Presets);
            int? doorStyle = doorChoice == MapSymbolPalette.FollowDefault ? MapObjectPreset(ChosenMapStyle()) :
                doorChoice == MapSymbolPalette.Classic ? null : doorChoice;
            sizePreview.Source = doorStyle is int fixedDoor ? DungeonSprites.Object("door", fixedDoor) : classics["door"];
            foreach (var (key, variant, cell, artwork, check) in previews)
            {
                bool selected = MapSymbolPalette.Choice(key, draftObjects, DungeonSprites.Presets) == variant;
                int? style = variant == MapSymbolPalette.FollowDefault ? MapObjectPreset(ChosenMapStyle()) :
                    variant == MapSymbolPalette.Classic ? null : variant;
                var art = style is int preset ? DungeonSprites.Object(key == "stairs" ? "stairs-up" : key, preset) : classics[key];
                artwork.Children.Clear();
                artwork.Children.Add(SpriteImage(art, 22));
                artwork.Children.Add(check);
                check.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
                cell.Background = selected ? Brushes.DarkSlateGray : Brushes.Transparent;
                AutomationProperties.SetItemStatus(cell, selected ? Ui("Ausgewählt", "Selected") : "");
            }
        }
        var objectScroll = new ScrollViewer { Content = objects, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        body.Children.Add(objectScroll);
        void PreviewMapChoices()
        {
            objectsPreviewed = true;
            UpdateMapPreview();
            Overview.PreviewDungeonSpriteStyle(MapObjectPreset(ChosenMapStyle()), draftObjects);
            displayedLegend = null;
            RefreshLegend();
        }

        mapStyle.SelectionChanged += (_, _) => PreviewMapChoices();
        UpdateMapPreview();

        // Apply commits settings before closing. Any other close just drops all temporary overrides.
        gallery.Closed += (_, _) =>
        {
            Overview.PreviewMapSymbolSize(null);
            if (toolsPreviewed)
            {
                previewMarkerToolStyles = null;
                RefreshMarkerToolPalette();
                Overview.InvalidateVisual();
            }
            if (objectsPreviewed)
            {
                Overview.ClearDungeonSpriteStylePreview();
                displayedLegend = null;
                RefreshLegend();
            }
        };

        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var feedback = new TextBlock
        {
            Foreground = Brushes.LightSalmon, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(19,0,19,4)
        };
        var save = new Button
        {
            Content = Ui("Übernehmen", "Apply"), Margin = new Thickness(0,0,7,0), Padding = new Thickness(10,4,10,4),
            IsDefault = true
        };
        AutomationProperties.SetAutomationId(save, "PaletteApply");
        save.Click += (_, _) =>
        {
            var previous = settings.MarkerToolStyles;
            bool previousAutoTools = UseDungeonSprites;
            var previousMapStyle = settings.MapObjectStyle;
            int previousSymbolSize = settings.MapSymbolSizePercent;
            var previousObjectStyles = settings.MapObjectStyles;
            settings.MarkerToolStyles = draft.Count == 0 ? null : new(draft);
            settings.UseDungeonSprites = mapIcons.IsChecked == true;
            settings.MapObjectStyle = ChosenMapStyle();
            settings.MapSymbolSizePercent = ChosenSize();
            settings.MapObjectStyles = draftObjects.Count == 0 ? null : new(draftObjects, StringComparer.Ordinal);
            if (!TryPersist())
            {
                settings.MarkerToolStyles = previous;
                settings.UseDungeonSprites = previousAutoTools;
                settings.MapObjectStyle = previousMapStyle;
                settings.MapSymbolSizePercent = previousSymbolSize;
                settings.MapObjectStyles = previousObjectStyles;
                feedback.Text = Ui("Die Auswahl konnte nicht gespeichert werden.", "Could not save your selection.");
                feedback.Visibility = Visibility.Visible;
                return;
            }
            ApplyDungeonSpriteStyle();
            displayedLegend = null;
            RefreshLegend();
            gallery.Close();
        };
        var close = new Button { Content = Ui("Abbrechen", "Cancel"), IsCancel = true, Padding = new Thickness(9,4,9,4) };
        AutomationProperties.SetAutomationId(close, "PaletteCancel");
        footer.Children.Add(save);
        footer.Children.Add(close);
        var layout = new DockPanel();
        footer.Margin = new Thickness(19,7,19,13);
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        DockPanel.SetDock(feedback, Dock.Bottom);
        feedback.Visibility = Visibility.Collapsed;
        layout.Children.Add(feedback);
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        AutomationProperties.SetAutomationId(scroll, "PaletteScroll");
        // The inner horizontal viewers consume the vertical wheel even though they cannot scroll vertically.
        scroll.PreviewMouseWheel += (_, e) =>
        {
            if (scroll.ScrollableHeight <= 0 || e.Delta == 0 || mapStyle.IsDropDownOpen)
                return;
            e.Handled = true;
            scroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = Mouse.MouseWheelEvent
            });
        };
        layout.Children.Add(scroll);
        gallery.Content = layout;
        return gallery;
    }

    private static void FitGalleryToMonitor(Window gallery, Window owner)
    {
        void Constrain(MonitorWorkArea work)
        {
            // Reserve a little space for monitor edges and fractional device-pixel rounding.
            double width = Math.Max(1, work.WidthDip - 12);
            double height = Math.Max(1, work.HeightDip - 12);
            gallery.MinWidth = Math.Min(390, width);
            gallery.MinHeight = Math.Min(210, height);
            gallery.MaxWidth = width;
            gallery.MaxHeight = height;
        }

        // Limit SizeToContent for the very first layout, before the dialog has an HWND.
        if (MonitorWorkArea.ForWindow(new WindowInteropHelper(owner).Handle) is { } initial)
            Constrain(initial);

        bool queued = false;
        bool movingOrSizing = false;
        HwndSource? source = null;
        void QueueFit()
        {
            if (queued || !gallery.IsVisible)
                return;
            queued = true;
            gallery.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                queued = false;
                if (!gallery.IsVisible || gallery.WindowState != WindowState.Normal ||
                    source is not { IsDisposed: false } ||
                    MonitorWorkArea.ForWindow(source.Handle) is not { } work)
                    return;
                Constrain(work);
                if (!movingOrSizing)
                {
                    gallery.UpdateLayout();
                    work.KeepVisible(source.Handle);
                }
            }));
        }
        nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
        {
            const int enterSizeMove = 0x0231, exitSizeMove = 0x0232;
            const int displayChange = 0x007E, settingChange = 0x001A, setWorkArea = 0x002F;
            if (message == enterSizeMove)
                movingOrSizing = true;
            else if (message == exitSizeMove)
            {
                movingOrSizing = false;
                QueueFit();
            }
            else if (message == displayChange || (message == settingChange && wParam == setWorkArea))
                QueueFit();
            return 0;
        }

        gallery.SourceInitialized += (_, _) =>
        {
            source = HwndSource.FromHwnd(new WindowInteropHelper(gallery).Handle);
            source?.AddHook(OnMessage);
        };
        gallery.ContentRendered += (_, _) => QueueFit();
        gallery.LocationChanged += (_, _) => QueueFit();
        gallery.DpiChanged += (_, _) => QueueFit();
        gallery.StateChanged += (_, _) => QueueFit();
        gallery.Closed += (_, _) =>
        {
            if (source is { IsDisposed: false })
                source.RemoveHook(OnMessage);
        };
    }

    private static TextBlock GalleryCaption(string text) => new()
    {
        Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,13,0,5)
    };

}
