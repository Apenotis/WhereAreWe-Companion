#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private bool UseDungeonSprites => settings.UseDungeonSprites;
    private Button? spriteGalleryButton;
    private IReadOnlyDictionary<int, int?>? previewMarkerToolStyles;
    private bool previewAutomaticMarkerSprites;

    private int MapObjectChoice => settings.UsePresetMapSymbols ? MarkerPalette.FollowMap : CustomMapObjectChoice;

    private int CustomMapObjectChoice => settings.MapObjectStyle is int fixedChoice &&
        (fixedChoice == MarkerPalette.Classic || fixedChoice == MarkerPalette.FollowMap || DungeonSprites.Presets.Contains(fixedChoice))
        ? fixedChoice
        : UseDungeonSprites ? MarkerPalette.FollowMap : MarkerPalette.Classic;

    private int? MapObjectPreset(int choice) => choice == MarkerPalette.Classic ? null :
        choice == MarkerPalette.FollowMap ? IconTheme : choice;

    private int IconTheme => settings.Theme;

    private void AddSpriteGalleryButton()
    {
        spriteGalleryButton = new Button
        {
            Width = 33, Height = 32, Margin = new Thickness(0,0,0,5), Padding = new Thickness(0),
            Content = SpriteImage(ReferenceMapAssets.Original("workshop-settings"),23)
        };
        spriteGalleryButton.Click += (_, _) => OpenSpriteGallery();
        MarkerToolList.Children.Add(spriteGalleryButton);
        Overview.MarkerPreviewSprite = id => MarkerToolStyle(id) is int style && style != MarkerPalette.Classic
            ? DungeonSprites.Tool(id, style) : null;
    }

    private int? MarkerToolStyle(int id) => previewMarkerToolStyles is { } preview
        ? MarkerPalette.ResolvedStyle(id, preview, previewAutomaticMarkerSprites, IconTheme)
        : MarkerPalette.ResolvedStyle(id, settings.MarkerToolStyles, UseDungeonSprites, IconTheme);

    private static FrameworkElement CreateMarkerToolContent(MarkerTool tool, int style, double size = 23) =>
        style == MarkerPalette.Classic ? ClassicMarkerGlyph(tool) : SpriteImage(DungeonSprites.Tool(tool.Id, style), size);

    private void RefreshMarkerToolPalette(bool cancelHiddenTool = true)
    {
        bool hasBrass = MarkerTools.Any(tool => MarkerToolStyle(tool.Id) == DungeonSprites.BrassNotes);
        MarkerToolsRail.Width = hasBrass ? 55 : 43;
        if (spriteGalleryButton != null)
        {
            spriteGalleryButton.Width = hasBrass ? 45 : 33;
            spriteGalleryButton.Height = hasBrass ? 42 : 32;
            double size=hasBrass ? 34 : 23;
            if (spriteGalleryButton.Content is Image icon)
                icon.Width=icon.Height=size;
        }
        foreach (var tool in MarkerTools)
            if (markerButtons.TryGetValue(tool.Id, out var button))
            {
                button.Width = hasBrass ? 45 : 33;
                button.Height = hasBrass ? 42 : 32;
                button.Background = MarkerToolBackground(activeMarkerTool == tool.Id);
                int? style = MarkerToolStyle(tool.Id);
                button.Visibility = style.HasValue ? Visibility.Visible : Visibility.Collapsed;
                if (style is int visibleStyle)
                    button.Content = CreateMarkerToolContent(tool, visibleStyle,
                        visibleStyle == DungeonSprites.BrassNotes ? 34 : 23);
            }
        UpdateNoteSearchButton();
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
        Overview.SetDungeonSpriteStyle(MapObjectPreset(MapObjectChoice),
            settings.UsePresetMapSymbols ? null : settings.MapObjectStyles, settings.MapSymbolSizePercent);
        RefreshMarkerToolPalette();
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
        var title = Ui("Symbolwerkstatt öffnen", "Open icon workshop");
        spriteGalleryButton.ToolTip = title;
        AutomationProperties.SetName(spriteGalleryButton, title);
    }

    private static bool DrawerAnimationsEnabled => DrawerMotion.Enabled;

    private void OpenSpriteGallery()
    {
        if (WorkshopHost.Visibility != Visibility.Visible)
            BuildSpriteGallery(owner: null, showDrawer: PresentWorkshopDrawer);
    }

    internal Window CreateSpriteGallery(Window? owner = null) => BuildSpriteGallery(owner,showDrawer:null)!;

    private Window? BuildSpriteGallery(Window? owner, Action<FrameworkElement,Action>? showDrawer)
    {
        var title = Ui("Symbolwerkstatt", "Icon workshop");
        const double objectLabelWidth = 128, toolPaneWidth = 540, styleColumnWidth = 50, wideScale = 1.28;
        int[] variants = [MapSymbolPalette.FollowDefault, MapSymbolPalette.Classic, .. DungeonSprites.Presets];
        double objectTableWidth = objectLabelWidth + variants.Length * styleColumnWidth;
        double sideBySideWidth = toolPaneWidth + objectTableWidth + 26;
        // Allow both tables, panel spacing, the window frame and a vertical scrollbar.
        double fittedWidth = (toolPaneWidth + objectTableWidth) * wideScale + 86;
        // An embedded workshop must not register an invisible WPF window:
        // it has no independent lifetime and is closed with its host.
        var gallery = showDrawer != null ? null : new Window
        {
            Title = title, ShowInTaskbar = false, Icon = Icon,
            Width = fittedWidth, MaxWidth = fittedWidth, MinWidth = 390, MinHeight = 210,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.CanResizeWithGrip,
            FontFamily = FontFamily, FontSize = FontSize, Background = new SolidColorBrush(Color.FromRgb(26,39,47)),
            Foreground = Brushes.WhiteSmoke
        };
        if (gallery != null)
        {
            if (owner != null)
            {
                gallery.Owner = owner;
                gallery.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                FitGalleryToMonitor(gallery, owner, fittedWidth);
            }
            gallery.Resources[typeof(Button)] = Resources[typeof(Button)];
        }
        bool toolsPreviewed = false, objectsPreviewed = false;
        int? sampleTool = null;
        string sampleObject = "door";
        Action refreshSample = () => { };
        var body = new Grid { Margin = new Thickness(19,15,19,14), HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetAutomationId(body, "WorkshopPaletteBody");
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        Grid.SetIsSharedSizeScope(body, true);
        StackPanel AddIntro(StackPanel pane)
        {
            var introGrid = new Grid();
            introGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, SharedSizeGroup = "WorkshopIntro" });
            var intro = new StackPanel();
            introGrid.Children.Add(intro);
            pane.Children.Add(introGrid);
            return intro;
        }
        var toolPane = new StackPanel();
        var objectPane = new StackPanel { Margin = new Thickness(0,16,0,0) };
        AutomationProperties.SetAutomationId(toolPane, "PaletteToolPane");
        AutomationProperties.SetAutomationId(objectPane, "PaletteObjectPane");
        Grid.SetRow(objectPane, 1);
        body.Children.Add(toolPane);
        body.Children.Add(objectPane);
        var toolScale = new ScaleTransform();
        var objectScale = new ScaleTransform();
        void FitPaletteTables(double panelWidth)
        {
            // Derive columns from the outer, constrained panel. If the width
            // comes from the scroll content instead, switching the vertical
            // bar changes the scaling and table height, toggling the bar again.
            // Reserve its gutter even when the bar is not needed.
            double width = Math.Max(1, panelWidth - body.Margin.Left - body.Margin.Right -
                SystemParameters.VerticalScrollBarWidth - 3);
            body.Width = width;
            bool sideBySide = width >= sideBySideWidth * 1.12;
            double combinedScale = Math.Min(wideScale, (width - 26) / (toolPaneWidth + objectTableWidth));
            toolScale.ScaleX = toolScale.ScaleY = sideBySide ? combinedScale : Math.Clamp(width / toolPaneWidth, .4, wideScale);
            objectScale.ScaleX = objectScale.ScaleY = sideBySide ? combinedScale : Math.Clamp(width / objectTableWidth, .4, wideScale);
            body.ColumnDefinitions[0].Width = sideBySide ? new GridLength(toolPaneWidth * combinedScale) : new GridLength(1, GridUnitType.Star);
            body.ColumnDefinitions[1].Width = sideBySide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetRow(objectPane, sideBySide ? 0 : 1);
            Grid.SetColumn(objectPane, sideBySide ? 1 : 0);
            objectPane.Margin = sideBySide ? new Thickness(16,0,0,0) : new Thickness(0,16,0,0);
        }
        var toolIntro = AddIntro(toolPane);
        toolIntro.Children.Add(new TextBlock
        {
            Text = Ui("Meine Werkzeugleiste", "My toolbar"), FontSize = 25, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(242,212,159))
        });
        toolIntro.Children.Add(new TextBlock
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
            0 => Ui("Dunkel · Klassisch", "Dark · Classic"),
            12 => "Obsidian",
            1 => Ui("Pergament", "Parchment"),
            3 => Ui("Silbergravur", "Silver engraving"),
            7 => Ui("Silbergravur · Relief", "Silver engraving · Relief"),
            8 => Ui("Federstein", "Quillstone"),
            DungeonSprites.BrassNotes => Ui("Messingrelief", "Brass relief"),
            11 => Ui("Kalkstein · Meißelrelief", "Limestone · Chiseled relief"),
            9 => Ui("Pergament · Prägung", "Parchment · Embossed"),
            5 => Ui("Kalkstein", "Limestone"),
            6 => Ui("Sandsteingewölbe", "Sandstone vault"),
            _ => Ui("Kartenpreset", "Map preset")
        };
        var draft = settings.MarkerToolStyles == null ? new Dictionary<int, int?>() : new(settings.MarkerToolStyles);
        var mapIcons = new CheckBox
        {
            Content = Ui("Automatische Werkzeuge folgen dem Kartenpreset", "Automatic tools follow the map preset"),
            IsChecked = UseDungeonSprites, Foreground = Brushes.WhiteSmoke, Margin = new Thickness(0,0,0,6)
        };
        AutomationProperties.SetAutomationId(mapIcons, "PaletteAutoTools");
        // Size each column to its localized heading or the minimum icon hit target.
        var matrix = new Grid { HorizontalAlignment = HorizontalAlignment.Left, LayoutTransform = toolScale };
        AutomationProperties.SetAutomationId(matrix, "WorkshopToolChoices");
        matrix.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 131 });
        foreach (var tool in MarkerTools)
            matrix.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 37 });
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
        matrix.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, SharedSizeGroup = "WorkshopColumnHeadings" });
        AddCell(new TextBlock { Text = Ui("Symbolstil", "Icon style"), FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(2,0,0,4) }, 0, 0);
        for (int col = 0; col < MarkerTools.Length; col++)
            AddCell(new TextBlock { Text = ShortName(MarkerTools[col].Id), FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4,0,4,4) }, 0, col + 1);

        var count = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.LightSteelBlue };
        var cells = new List<(int Choice, MarkerTool Tool, Button Button, Grid Artwork, TextBlock Check)>();
        foreach (var choice in new[] { MarkerPalette.FollowMap, MarkerPalette.Classic }.Concat(DungeonSprites.ToolPresets))
        {
            int row = matrix.RowDefinitions.Count;
            matrix.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            if (choice == DungeonSprites.BrassNotes)
            {
                var set = new Button
                {
                    Content = PresetName(choice), Margin = new Thickness(2), Padding = new Thickness(5,2,5,2),
                    ToolTip = Ui("Alle acht Werkzeuge auf Messingrelief setzen.", "Set all eight tools to Brass relief.")
                };
                AutomationProperties.SetAutomationId(set, "PaletteToolsBrass");
                set.Click += (_, _) =>
                {
                    foreach (var marker in MarkerTools)
                        draft[marker.Id] = DungeonSprites.BrassNotes;
                    sampleTool = 1;
                    UpdateSelection();
                    PreviewTools();
                };
                AddCell(set, row, 0);
            }
            else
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
                cell.Click += (_, _) => { sampleTool = tool.Id; MarkerPalette.Toggle(draft, tool.Id, choice); UpdateSelection(); PreviewTools(); };
                AddCell(cell, row, col + 1);
            }
        }

        void PreviewTools()
        {
            toolsPreviewed = true;
            previewMarkerToolStyles = draft;
            previewAutomaticMarkerSprites = mapIcons.IsChecked == true;
            RefreshMarkerToolPalette(cancelHiddenTool: false);
            refreshSample();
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
        toolPane.Children.Add(matrixScroll);
        var summary = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2,7,0,2) };
        summary.Children.Add(count);
        summary.Children.Add(reset);
        toolPane.Children.Add(summary);
        toolPane.Children.Add(mapIcons);
        mapIcons.Margin = new Thickness(2,7,0,1);
        mapIcons.Checked += (_, _) => { UpdateSelection(); PreviewTools(); };
        mapIcons.Unchecked += (_, _) => { UpdateSelection(); PreviewTools(); };
        UpdateSelection();

        var objectIntro = AddIntro(objectPane);
        objectIntro.Children.Add(new TextBlock
        {
            Text = Ui("Kartensymbole aus dem Spiel", "In-game map icons"), FontSize = 25,
            FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(242,212,159)),
            TextWrapping = TextWrapping.Wrap
        });
        objectIntro.Children.Add(new TextBlock
        {
            Text = Ui("Ein Symbol anklicken oder über den Spaltenkopf den ganzen Stil wählen.",
                "Click a symbol or choose the entire style using its column heading."),
            Foreground = Brushes.LightSteelBlue, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,7)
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
        int ChosenSize() => MapSymbolSize.Normalize((int)sizeSlider.Value);
        void UpdateSizeLabel()
        {
            int percent = ChosenSize();
            scaleValue.Text = $"{percent} %";
        }
        sizeSlider.ValueChanged += (_, _) =>
        {
            UpdateSizeLabel();
            Overview.PreviewMapSymbolSize(ChosenSize());
            refreshSample();
        };
        UpdateSizeLabel();
        scaleRow.LastChildFill = false;
        sizeSlider.Width = 160;
        scaleRow.Children.Add(sizeSlider);
        scaleRow.Children.Add(scaleValue);
        var draftObjects = settings.UsePresetMapSymbols || settings.MapObjectStyles == null ? new Dictionary<string, int>(StringComparer.Ordinal)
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
        var baseStyle = new WrapPanel { Margin = new Thickness(2,10,0,8) };
        baseStyle.Children.Add(new TextBlock { Text = Ui("Standardstil:", "Default style:"), VerticalAlignment = VerticalAlignment.Center });
        baseStyle.Children.Add(mapStyle);


        var objects = new Grid { HorizontalAlignment = HorizontalAlignment.Left, LayoutTransform = objectScale };
        AutomationProperties.SetAutomationId(objects, "WorkshopMapChoices");
        objects.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(objectLabelWidth) });
        foreach (int _ in variants)
            objects.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(styleColumnWidth) });
        void AddObjectCell(UIElement cell, int r, int c)
        {
            Grid.SetRow(cell, r);
            Grid.SetColumn(cell, c);
            objects.Children.Add(cell);
        }

        string VariantName(int choice) => choice == MapSymbolPalette.FollowDefault ? Ui("Standard", "Default") : PresetName(choice);
        string CompactVariantName(int choice) => choice switch
        {
            0 => Ui("Dunkel", "Dark"),
            1 => Ui("Pergam.", "Parchm."),
            3 => Ui("Silber", "Silver"),
            5 => Ui("Kalkstein", "Lime-\nstone"),
            6 => Ui("Sand-\nstein", "Sand-\nstone"),
            7 => Ui("Silber\nRelief", "Silver\nRelief"),
            8 => Ui("Feder-\nstein", "Quill-\nstone"),
            9 => Ui("Pergam.\nPrägung", "Parchm.\nEmboss."),
            11 => Ui("Meißel-\nrelief", "Chiseled"),
            _ => VariantName(choice)
        };
        objects.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, SharedSizeGroup = "WorkshopColumnHeadings" });
        AddObjectCell(new TextBlock { Text = Ui("Spielobjekt", "In-game object"), FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2,0,0,0) }, 0, 0);
        var classicCanvas = new MapCanvas { Theme = 0 };
        var classics = MapCanvas.MapSymbolKinds.ToDictionary(o => o.Key, o => classicCanvas.ClassicObjectPreview(o.Key));
        var previews = new List<(string Key, int Variant, Button Cell, Grid Artwork, TextBlock Check)>();
        var columnChoices = new Dictionary<int,Button>();
        for (int col = 0; col < variants.Length; col++)
        {
            int variant = variants[col];
            string name = VariantName(variant);
            var heading = new Button
            {
                Content = new TextBlock { Text = CompactVariantName(variant), FontSize = 10, TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center },
                Padding = new Thickness(0,4,0,4), Margin = new Thickness(2,0,2,3),
                ToolTip = variant == MapSymbolPalette.FollowDefault
                    ? Ui("Alle Kartensymbole folgen dem oben gewählten Standardstil.", "All map symbols use the default style selected above.")
                    : Ui($"Alle Kartensymbole fest auf {name} setzen. Ein Kartenpreset aktiviert wieder seine eigenen Symbole.",
                        $"Set all map symbols to {name}. Applying a map preset activates its own icons again.")
            };
            AutomationProperties.SetAutomationId(heading,$"MapObjectColumn_{variant}");
            AutomationProperties.SetName(heading,(string)heading.ToolTip);
            heading.Click += (_, _) =>
            {
                sampleTool = null;
                foreach(var (key, _, _) in MapCanvas.MapSymbolKinds)
                    MapSymbolPalette.Select(draftObjects,key,variant,DungeonSprites.Presets);
                PreviewMapChoices();
            };
            columnChoices.Add(variant,heading);
            AddObjectCell(heading,0,col+1);
        }

        for (int row = 0; row < MapCanvas.MapSymbolKinds.Length; row++)
        {
            var (key, de, en) = MapCanvas.MapSymbolKinds[row];
            var label = Ui(de, en);
            objects.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            AddObjectCell(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2,0,7,0), FontSize = 12, TextWrapping = TextWrapping.Wrap }, row + 1, 0);
            for (int col = 0; col < variants.Length; col++)
            {
                int variant = variants[col];
                var artwork = new Grid();
                var check = new TextBlock { Text = "✓", Foreground = Brushes.PaleGreen, FontSize = 10,
                    FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0,0,2,0), IsHitTestVisible = false };
                var cell = new Button { Content = artwork, Height = 33, Margin = new Thickness(2), Padding = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                AutomationProperties.SetAutomationId(cell, $"MapObject_{key}_{variant}");
                AutomationProperties.SetName(cell, $"{label}: {VariantName(variant)}");
                cell.ToolTip = AutomationProperties.GetName(cell);
                cell.Click += (_, _) =>
                {
                    sampleTool = null;
                    sampleObject = key;
                    MapSymbolPalette.Select(draftObjects, key, variant, DungeonSprites.Presets);
                    PreviewMapChoices();
                };
                previews.Add((key, variant, cell, artwork, check));
                AddObjectCell(cell, row + 1, col + 1);
            }
        }

        void UpdateMapPreview()
        {
            foreach (var (variant, heading) in columnChoices)
            {
                bool wholeColumn = MapCanvas.MapSymbolKinds.All(o =>
                    MapSymbolPalette.Choice(o.Key,draftObjects,DungeonSprites.Presets) == variant);
                heading.Background = wholeColumn ? Brushes.DarkSlateGray : Brushes.Transparent;
                AutomationProperties.SetItemStatus(heading,wholeColumn ? Ui("Ausgewählt","Selected") : "");
            }
            foreach (var (key, variant, cell, artwork, check) in previews)
            {
                int activeChoice = MapSymbolPalette.Choice(key, draftObjects, DungeonSprites.Presets);
                bool selected = activeChoice == variant;
                cell.ToolTip = AutomationProperties.GetName(cell) + Environment.NewLine +
                    Ui($"Aktuell: {VariantName(activeChoice)}", $"Current: {VariantName(activeChoice)}");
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
        var objectScroll = new ScrollViewer
        {
            Content = objects, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        AutomationProperties.SetAutomationId(objectScroll, "PaletteMapSymbolScroll");
        objectPane.Children.Add(objectScroll);
        objectPane.Children.Add(baseStyle);
        objectPane.Children.Add(scaleLabel);
        objectPane.Children.Add(scaleRow);
        void PreviewMapChoices()
        {
            objectsPreviewed = true;
            UpdateMapPreview();
            Overview.PreviewDungeonSpriteStyle(MapObjectPreset(ChosenMapStyle()), draftObjects);
            refreshSample();
            displayedLegend = null;
            RefreshLegend();
        }

        if (settings.UsePresetMapSymbols &&
            (CustomMapObjectChoice != MarkerPalette.FollowMap || settings.MapObjectStyles is { Count: > 0 }))
        {
            var restoreObjects = new Button
            {
                Content = Ui("Eigene Kartensymbole laden", "Load custom map icons"),
                Margin = new Thickness(9,0,0,0), Padding = new Thickness(8,3,8,3)
            };
            AutomationProperties.SetAutomationId(restoreObjects, "PaletteRestoreMapIcons");
            restoreObjects.Click += (_, _) =>
            {
                draftObjects.Clear();
                if (settings.MapObjectStyles is { } savedChoices)
                    foreach (var (key, value) in savedChoices)
                        draftObjects[key] = value;
                mapStyle.SelectedItem = mapStyle.Items.OfType<ComboBoxItem>().Single(item => (int)item.Tag == CustomMapObjectChoice);
                PreviewMapChoices();
            };
            baseStyle.Children.Add(restoreObjects);
        }
        mapStyle.SelectionChanged += (_, _) => { sampleTool = null; PreviewMapChoices(); };
        UpdateMapPreview();

        // Apply commits settings before closing. Any other close just drops all temporary overrides.
        void ClearPreview()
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
        }
        if (gallery != null) gallery.Closed += (_, _) => ClearPreview();
        void CloseWorkshop()
        {
            if (gallery != null) gallery.Close();
            else DismissWorkshopDrawer();
        }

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
            bool previousUsePresetSymbols = settings.UsePresetMapSymbols;
            settings.MarkerToolStyles = draft.Count == 0 ? null : new(draft);
            settings.UseDungeonSprites = mapIcons.IsChecked == true;
            settings.MapSymbolSizePercent = ChosenSize();
            if (objectsPreviewed)
            {
                settings.MapObjectStyle = ChosenMapStyle();
                settings.MapObjectStyles = draftObjects.Count == 0 ? null : new(draftObjects, StringComparer.Ordinal);
                settings.UsePresetMapSymbols = false;
            }
            if (!TryPersist())
            {
                settings.MarkerToolStyles = previous;
                settings.UseDungeonSprites = previousAutoTools;
                settings.MapObjectStyle = previousMapStyle;
                settings.MapSymbolSizePercent = previousSymbolSize;
                settings.MapObjectStyles = previousObjectStyles;
                settings.UsePresetMapSymbols = previousUsePresetSymbols;
                feedback.Text = Ui("Die Auswahl konnte nicht gespeichert werden.", "Could not save your selection.");
                feedback.Visibility = Visibility.Visible;
                return;
            }
            ApplyDungeonSpriteStyle();
            displayedLegend = null;
            RefreshLegend();
            CloseWorkshop();
        };
        var close = new Button { Content = Ui("Abbrechen", "Cancel"), IsCancel = showDrawer == null, Padding = new Thickness(9,4,9,4) };
        if (showDrawer != null) close.Click += (_, _) => CloseWorkshop();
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
        var sampleCanvas = new MapCanvas
        {
            Height = 118, ShowNotes = false, ClipToBounds = true, IsHitTestVisible = false, Focusable = false, FitInset = 10
        };
        AutomationProperties.SetAutomationId(sampleCanvas, "PaletteSampleMap");
        var sampleCaption = new TextBlock { Foreground = Brushes.LightSteelBlue, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(sampleCaption, "PaletteSampleCaption");
        var sampleBody = new StackPanel();
        sampleBody.Children.Add(sampleCaption);
        sampleBody.Children.Add(sampleCanvas);
        var sample = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 25, 31)),
            BorderBrush = Brushes.DarkSlateGray, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5), Margin = new Thickness(19,3,19,3),
            Padding = new Thickness(8,5,8,2), Child = sampleBody
        };
        DockPanel.SetDock(sample, Dock.Bottom);
        layout.Children.Add(sample);
        sampleCanvas.MarkerPreviewSprite = id =>
            MarkerPalette.ResolvedStyle(id, draft, mapIcons.IsChecked == true, IconTheme) is int style && style != MarkerPalette.Classic
                ? DungeonSprites.Tool(id, style) : null;
        int sampleColumns = 8;
        bool IsToolVisible(int id) =>
            MarkerPalette.ResolvedStyle(id, draft, mapIcons.IsChecked == true, IconTheme).HasValue;
        refreshSample = () =>
        {
            string name;
            if (sampleTool is int id)
            {
                var tool = MarkerTools.First(x => x.Id == id);
                name = ShortName(tool.Id);
                if (!IsToolVisible(id)) name += Ui(" (ausgeblendet)", " (hidden)");
            }
            else
            {
                var kind = MapCanvas.MapSymbolKinds.First(x => x.Key == sampleObject);
                name = Ui(kind.De, kind.En);
            }
            sampleCaption.Text = Ui("Vorschau im Testgang: ", "Corridor preview: ") + name;
            sampleCanvas.CopyWorkshopTerrain(Overview);
            sampleCanvas.SetDungeonSpriteStyle(MapObjectPreset(ChosenMapStyle()), draftObjects, ChosenSize());
            sampleCanvas.Map = WorkshopSampleMap(sampleColumns, IsToolVisible);
            sampleCanvas.Fit();
            sampleCanvas.InvalidateVisual();
        };
        sampleCanvas.SizeChanged += (_, e) =>
        {
            if (!e.WidthChanged) return;
            double width = e.NewSize.Width;
            // Use one wide row at desktop widths and two equal rows below that,
            // so the smaller drawer still displays every symbol without scrolling.
            int columns = width >= 600 ? MapCanvas.MapSymbolKinds.Length : 8;
            int rows = columns == 8 ? 3 : 2;
            sampleCanvas.Height = Math.Clamp((width - 10) / columns * rows + 10, 106, 175);
            if (columns == sampleColumns) return;
            sampleColumns = columns;
            refreshSample();
        };
        refreshSample();
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        AutomationProperties.SetAutomationId(scroll, "PaletteScroll");
        // The horizontal viewers would otherwise consume the vertical wheel.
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
        layout.SizeChanged += (_, e) => { if (e.WidthChanged) FitPaletteTables(e.NewSize.Width); };
        if (gallery != null) gallery.Content = layout;
        else showDrawer!(layout,ClearPreview);
        return gallery;
    }

    private static void FitGalleryToMonitor(Window gallery, Window owner, double fittedWidth)
    {
        void Constrain(MonitorWorkArea work)
        {
            // Reserve a little space for monitor edges and fractional device-pixel rounding.
            double width = Math.Min(fittedWidth, Math.Max(1, work.WidthDip - 12));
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
