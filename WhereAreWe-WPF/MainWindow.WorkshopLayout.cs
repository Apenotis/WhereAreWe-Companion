#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private Window? BuildSpriteGallery(Window? owner, Action<FrameworkElement, Action>? showDrawer,
        bool startOnMap = false, bool firstRun = false)
    {
        const double fittedWidth = 1332;
        var navy = Ink("#15212C");
        var tileFill = Ink("#1C2B37");
        var outline = Ink("#3B4D5C");
        var paper = Ink("#F0E9D8");
        var muted = Ink("#B1C4D3");
        var gold = Ink("#E8BD78");
        var activeFill = Ink("#3A3229");
        var hover = Ink("#273D4C");
        var window = showDrawer != null ? null : new Window
        {
            Title = firstRun ? Ui("Dein erstes Thema", "Your first theme") : Ui("Werkzeugkasten", "Toolbox"),
            Icon = Icon, ShowInTaskbar = false,
            Width = fittedWidth, MaxWidth = fittedWidth, Height = 775, MinWidth = 390, MinHeight = 210,
            ResizeMode = ResizeMode.CanResizeWithGrip, FontFamily = FontFamily, FontSize = FontSize,
            Background = navy, Foreground = paper
        };
        if (window != null && owner != null)
        {
            window.Owner = owner;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FitGalleryToMonitor(window, owner, fittedWidth);
        }

        bool tools = false, mapPageOpen = false, toolChanged = false, mapChanged = false, syncingThemeDraft = false;
        int? selectedTheme = null;
        bool allSets = false, allVariants = false;
        int selectedTool = MarkerTools[0].Id;
        string selectedObject = "door";
        int mapSet = MapObjectChoice;
        var toolDraft = new Dictionary<int, int?>(settings.MarkerToolStyles ?? new());
        var mapDraft = settings.UsePresetMapSymbols
            ? new Dictionary<string, int>(StringComparer.Ordinal)
            : new Dictionary<string, int>(settings.MapObjectStyles ?? new(), StringComparer.Ordinal);
        bool HasSavedCustomMap() => settings.UsePresetMapSymbols &&
            (CustomMapObjectChoice != MarkerPalette.FollowMap || settings.MapObjectStyles is { Count: > 0 });
        var classics = new MapCanvas { Theme = 0 };
        var classicArt = MapCanvas.MapSymbolKinds.ToDictionary(o => o.Key, o => classics.ClassicObjectPreview(o.Key));
        var buttonTemplate = MakeButtonTemplate();

        string StyleName(int style) => style switch
        {
            MarkerPalette.FollowMap => Ui("Wie Kartenthema", "Follow map theme"),
            MarkerPalette.Classic => Ui("Klassisch", "Classic"),
            0 => Ui("Dunkel · Klassisch", "Dark · Classic"),
            1 => Ui("Pergament", "Parchment"),
            3 => Ui("Silbergravur", "Silver engraving"),
            5 => Ui("Kalkstein", "Limestone"),
            6 => Ui("Sandsteingewölbe", "Sandstone vault"),
            7 => Ui("Silberrelief", "Silver relief"),
            8 => Ui("Federstein", "Quillstone"),
            9 => Ui("Pergament · Prägung", "Parchment · Embossed"),
            11 => Ui("Meißelrelief", "Chiseled relief"),
            12 => "Obsidian",
            DungeonSprites.ChiseledBronze => Ui("Meißelbronze", "Chiseled bronze"),
            DungeonSprites.BrassNotes => Ui("Messingrelief", "Brass relief"),
            _ => Ui("Kartenthema", "Map theme")
        };
        string ToolName(int id) => id switch
        {
            0 => Ui("Notiz", "Note"), 1 => Ui("Hinweis", "Hint"), 2 => Ui("Schlüssel", "Key"),
            3 => Ui("Offen", "Open"), 4 => Ui("Erledigt", "Done"), 5 => Ui("Gesperrt", "Blocked"),
            6 => Ui("Unklar", "Unknown"), _ => Ui("Wichtig", "Important")
        };
        string ObjectName(string key)
        {
            var item = MapCanvas.MapSymbolKinds.Single(o => o.Key == key);
            return Ui(item.De, item.En);
        }

        var tabs = new WrapPanel { Margin = new Thickness(0, 3, 0, 10) };
        var appearanceTab = Button("WorkshopAppearanceTab", Ui("Themen", "Themes"));
        var mapTab = Button("WorkshopMapTab", Ui("Kartensymbole", "Map icons"));
        var toolsTab = Button("WorkshopToolsTab", Ui("Werkzeugleiste", "Toolbar"));
        tabs.Children.Add(appearanceTab);
        tabs.Children.Add(mapTab);
        tabs.Children.Add(toolsTab);
        var left = new StackPanel();
        var center = new StackPanel();
        var right = new StackPanel();
        AutomationProperties.SetAutomationId(left, "WorkshopSets");
        AutomationProperties.SetAutomationId(center, "WorkshopPreview");
        AutomationProperties.SetAutomationId(right, "WorkshopDetails");
        var grid = new Grid { Margin = new Thickness(0, 12, 0, 6), VerticalAlignment = VerticalAlignment.Top };
        AutomationProperties.SetAutomationId(grid, "WorkshopPaletteBody");
        foreach (var panel in new[] { left, center, right }) grid.Children.Add(panel);
        var scroll = new ScrollViewer
        {
            Content = grid, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            // Reserve the gutter to avoid reflow when content crosses the viewport height.
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            VerticalContentAlignment = VerticalAlignment.Top
        };
        scroll.Resources[typeof(ScrollBar)] = CreateWorkshopScrollBarStyle();
        AutomationProperties.SetAutomationId(scroll, "PaletteScroll");
        var mapLayout = new StackPanel { Margin = new Thickness(0, 6, 8, 8) };
        var mapScroll = new ScrollViewer
        {
            Content = mapLayout, Visibility = Visibility.Collapsed,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible
        };
        AutomationProperties.SetAutomationId(mapScroll, "WorkshopMapSettingsScroll");
        mapScroll.Resources[typeof(ScrollBar)] = CreateWorkshopScrollBarStyle();
        var themeFeedback = Label("", muted, 12);
        var applyTheme = Button("WorkshopWholeThemeApply", Ui("Thema übernehmen", "Apply theme"));
        var undoTheme = Button("WorkshopWholeThemeUndo", Ui("Letztes Thema zurücknehmen", "Undo last theme"));
        if (firstRun) mapLayout.Children.Add(Label(Ui("2 / 3  ·  DEIN THEMA", "2 / 3  ·  YOUR THEME"), gold, 12, true));
        mapLayout.Children.Add(Heading(firstRun ? Ui("Wähle den Look für deine Karte", "Choose a look for your map")
            : Ui("Ein Thema für alles", "One theme for everything"), "WorkshopWholeThemeHeading"));
        mapLayout.Children.Add(Label(Ui("Ein Thema verbindet Karte, Kartensymbole und Werkzeugleiste. Einzelne Symbole kannst du in den anderen Tabs weiter anpassen.",
            "Each theme combines the map, map icons and toolbar. Customize individual icons on the other tabs."), muted, 13));
        var themeGallery = new UniformGrid { Columns = 1, Margin = new Thickness(0, 7, 0, 4) };
        AutomationProperties.SetAutomationId(themeGallery, "WorkshopThemeGallery");
        mapLayout.Children.Add(themeGallery);
        var moreThemes = new UniformGrid { Columns = 1, Margin = new Thickness(0, 3, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(moreThemes, "WorkshopExtraThemeGallery");
        var moreButton = Button("WorkshopShowMoreThemes", Ui("Weitere Themen (5)", "More themes (5)"));
        moreButton.HorizontalAlignment = HorizontalAlignment.Left;
        mapLayout.Children.Add(moreButton);
        mapLayout.Children.Add(moreThemes);
        bool showMoreThemes = false;
        var themeCards = new List<(int Theme, Button Button, TextBlock Status, Border Field)>();
        var iconDetails = new Border
        {
            Padding = new Thickness(8, 4, 8, 8), Background = Ink("#202C33"),
            CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 5, 8, 6)
        };
        AutomationProperties.SetAutomationId(iconDetails, "WorkshopThemePreview");
        var showDetails = Button("WorkshopThemeShowAll", Ui("Alle Symbole", "All icons"));
        int? displayedDetails = null;
        double galleryOffset = 0;
        bool showingDetails = false;
        int[] featuredThemes = [5, DungeonSprites.ChiseledBronze, 12, 8, 9, 7];
        string[] showcaseOrder = ["door", "chest", "lever", "stoneportal", "stairs", "plate", "teleporter", "crystal",
            "button", "keyhole", "pit", "forcewall", "inscription", "niche", "grate", "switch"];
        moreButton.Click += (_, _) =>
        {
            showMoreThemes = !showMoreThemes;
            moreThemes.Visibility = showMoreThemes ? Visibility.Visible : Visibility.Collapsed;
            UpdateThemeGallery();
        };
        foreach (int theme in featuredThemes.Concat(VisibleMapStyles.Except(featuredThemes)))
        {
            string name = StyleName(theme);
            var card = Button($"WorkshopWholeTheme_{theme}", name);
            card.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            card.Margin = new Thickness(0, 0, 10, 7);
            card.Padding = new Thickness(2);
            card.Background = card.BorderBrush = Brushes.Transparent;

            var content = new StackPanel();
            var heading = new DockPanel { Margin = new Thickness(3, 0, 4, 0) };
            var status = Label("", gold, 11, true);
            status.Margin = new Thickness(5, 4, 0, 0);
            status.Visibility = Visibility.Collapsed;
            DockPanel.SetDock(status, Dock.Right);
            heading.Children.Add(status);
            var nameLabel = Label(name, paper, 15, true);
            AutomationProperties.SetHeadingLevel(nameLabel, AutomationHeadingLevel.Level3);
            heading.Children.Add(nameLabel);
            content.Children.Add(heading);

            var symbols = new UniformGrid { Columns = 8 };
            foreach (string key in showcaseOrder)
            {
                var icon = SpriteImage(DungeonSprites.Object(key == "stairs" ? "stairs-up" : key, theme), 51);
                icon.Margin = new Thickness(4, 3, 4, 3);
                symbols.Children.Add(icon);
            }
            var field = new Border
            {
                Padding = new Thickness(6), Background = tileFill, BorderBrush = outline,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7),
                Child = new Viewbox { Child = symbols, StretchDirection = StretchDirection.DownOnly }
            };
            AutomationProperties.SetAutomationId(field, $"WorkshopThemeField_{theme}");
            field.SizeChanged += (_, e) =>
            {
                if (e.WidthChanged) symbols.Columns = e.NewSize.Width >= 310 ? 8 : 4;
            };
            content.Children.Add(field);
            card.Content = content;
            AutomationProperties.SetHelpText(card, Ui("Vorschau aller 16 Kartensymbole", "Preview of all 16 map icons"));
            card.Click += (_, _) =>
            {
                selectedTheme = theme;
                UpdateThemeGallery();
            };
            themeCards.Add((theme, card, status, field));
            (featuredThemes.Contains(theme) ? themeGallery : moreThemes).Children.Add(card);
        }
        showDetails.Click += (_, _) =>
        {
            if (selectedTheme is not int theme) return;
            if (showingDetails) ReturnToThemeGallery();
            else
            {
                if (displayedDetails != theme)
                {
                    iconDetails.Child = CreateFullThemePreview(theme);
                    displayedDetails = theme;
                }
                galleryOffset = mapScroll.VerticalOffset;
                showingDetails = true;
                mapScroll.Content = iconDetails;
                mapScroll.ScrollToTop();
            }
            UpdateThemeGallery();
        };

        void ReturnToThemeGallery()
        {
            if (!showingDetails) return;
            showingDetails = false;
            mapScroll.Content = mapLayout;
            mapScroll.ScrollToVerticalOffset(galleryOffset);
        }

        FrameworkElement CreateFullThemePreview(int theme)
        {
            var surface = new StackPanel();
            surface.Children.Add(Heading(StyleName(theme)));
            AddGroup("WorkshopThemeMapIcons", Ui("Kartensymbole", "Map icons"),
                MapCanvas.MapSymbolKinds.Select(kind =>
                    (DungeonSprites.Object(kind.Key == "stairs" ? "stairs-up" : kind.Key, theme), Ui(kind.De, kind.En))));
            int toolStyle = WorkshopToolbarStyleForTheme(theme);
            AddGroup("WorkshopThemeToolIcons", Ui("Werkzeugleiste", "Toolbar"),
                MarkerTools.Select(tool => (DungeonSprites.Tool(tool.Id, toolStyle), Ui(tool.De, tool.En))));
            return surface;

            void AddGroup(string id, string name, IEnumerable<(ImageSource Art, string Caption)> entries)
            {
                var label = Label(name, paper, 13, true);
                label.Margin = new Thickness(0, 7, 0, 4);
                AutomationProperties.SetHeadingLevel(label, AutomationHeadingLevel.Level4);
                surface.Children.Add(label);
                var group = new WrapPanel { ItemWidth = 94 };
                AutomationProperties.SetAutomationId(group, id);
                foreach (var (art, caption) in entries)
                {
                    var item = new StackPanel { Margin = new Thickness(3, 2, 3, 7) };
                    item.Children.Add(SpriteImage(art, 60));
                    var text = Label(caption, muted, 11);
                    text.TextAlignment = TextAlignment.Center;
                    item.Children.Add(text);
                    group.Children.Add(item);
                }
                surface.Children.Add(group);
            }
        }
        var liveMapHost = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        mapLayout.Children.Add(liveMapHost);
        ComboBox[] mapPickers = [PalettePicker, WallWidthPicker, WallPatternPicker, FloorPatternPicker, BackgroundTexturePicker];
        mapLayout.SizeChanged += (_, e) =>
        {
            if (!e.WidthChanged || !mapPageOpen) return;
            themeGallery.Columns = moreThemes.Columns = e.NewSize.Width >= 620 ? 2 : 1;
            foreach (var picker in mapPickers)
                picker.MaxWidth = Math.Max(95, e.NewSize.Width - 46);
        };
        var tiles = new UniformGrid();
        AutomationProperties.SetAutomationId(tiles, "WorkshopIconTiles");

        center.Children.Add(Heading(Ui("Symbolvorschau", "Icon preview"), "PaletteSampleCaption"));
        var previewTheme = Label("", muted, 13, true);
        AutomationProperties.SetAutomationId(previewTheme, "WorkshopPreviewTheme");
        center.Children.Add(previewTheme);
        center.Children.Add(Label(Ui("Symbol anklicken, um seine Darstellung einzeln zu ändern.",
            "Select an icon to change its style individually."), muted, 13));
        center.Children.Add(tiles);

        var autoTools = new CheckBox
        {
            Content = Label(Ui("Automatische Werkzeuge folgen dem Kartenthema",
                "Automatic tools follow the map theme"), muted, 13),
            IsChecked = UseDungeonSprites, Foreground = paper, Margin = new Thickness(0, 4, 0, 8)
        };
        AutomationProperties.SetAutomationId(autoTools, "PaletteAutoTools");
        var slider = new Slider
        {
            Minimum = MapSymbolSize.Minimum, Maximum = MapSymbolSize.Maximum,
            TickFrequency = MapSymbolSize.Step, IsSnapToTickEnabled = true, SmallChange = MapSymbolSize.Step,
            LargeChange = 25, Value = MapSymbolSize.Normalize(settings.MapSymbolSizePercent),
            Margin = new Thickness(0, 4, 0, 2)
        };
        AutomationProperties.SetAutomationId(slider, "PaletteMapSymbolSize");
        AutomationProperties.SetName(slider, Ui("Symbolgröße auf der Karte", "Map icon size"));
        var sizeText = Label("", gold, 13);
        AutomationProperties.SetAutomationId(sizeText, "PaletteMapSymbolSizeValue");
        int SizeChoice() => MapSymbolSize.Normalize((int)slider.Value);
        double MapPreviewSize(double standard, double largest)
        {
            double scale = MapSymbolSize.Factor(SizeChoice());
            return scale <= 1 ? scale * standard : standard + (largest - standard) * (scale - 1) / 3;
        }
        var scaleBox = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        var scaleTitle = new DockPanel();
        DockPanel.SetDock(sizeText, Dock.Right);
        scaleTitle.Children.Add(sizeText);
        scaleTitle.Children.Add(Heading(Ui("Symbolgröße", "Icon size")));
        scaleBox.Children.Add(scaleTitle);
        scaleBox.Children.Add(slider);
        var ends = new DockPanel();
        var end = Label("400 %", muted, 11);
        DockPanel.SetDock(end, Dock.Right);
        ends.Children.Add(end);
        ends.Children.Add(Label("50 %", muted, 11));
        scaleBox.Children.Add(ends);
        scaleBox.Children.Add(Label(Ui("Die Größe ändert sich direkt auf der Karte.",
            "The size changes immediately on the map."), muted, 12));

        var detailTitle = Heading("");
        var detailArt = new Grid { Height = 86 };
        AutomationProperties.SetAutomationId(detailArt, "WorkshopLargeIcon");
        var detailStyle = Label("", muted, 12);
        detailStyle.TextAlignment = TextAlignment.Center;
        var detailBody = new StackPanel();
        detailBody.Children.Add(detailArt);
        detailBody.Children.Add(detailStyle);
        var detailCard = new Border
        {
            Child = detailBody, Background = Ink("#111B25"), BorderBrush = outline, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 3, 8, 6), Margin = new Thickness(0, 6, 0, 8)
        };
        var variants = new StackPanel();
        var back = Button("WorkshopBackToPreview", Ui("Zurück zur Vorschau", "Back to preview"));
        back.Click += (_, _) => { tiles.BringIntoView(new Rect(0, 0, 1, 1)); };
        right.Children.Add(detailTitle);
        right.Children.Add(Label(Ui("Stil für dieses Symbol", "Style for this icon"), muted, 13));
        right.Children.Add(detailCard);
        right.Children.Add(variants);
        right.Children.Add(back);

        var tileButtons = new List<(Button Button, Grid Art, string? Key, int Id)>();
        var setButtons = new List<(Button Button, int Choice)>();
        var variantButtons = new List<(Button Button, int? Choice, Grid Art)>();
        bool stacked = false;
        int layoutMode = -1;
        string Hidden() => Ui("Ausgeblendet", "Hidden");
        ImageSource ObjectArt(string key, int? style) => style is int preset
            ? DungeonSprites.Object(key == "stairs" ? "stairs-up" : key, preset) : classicArt[key];
        FrameworkElement ToolArt(int id, int? style, double size)
        {
            if (style is not int shown)
                return new TextBlock { Text = Hidden(), Foreground = muted, FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var piece = CreateMarkerToolContent(MarkerTools.Single(x => x.Id == id), shown, size);
            if (piece is TextBlock glyph)
                glyph.FontSize = size * .82;
            return piece;
        }
        int? ToolResolved(int id) => MarkerPalette.ResolvedStyle(id, toolDraft, autoTools.IsChecked == true, IconTheme);
        int? ObjectResolved(string key) => MapSymbolPalette.Resolve(key, mapDraft, DungeonSprites.Presets, MapObjectPreset(mapSet));
        int? ToolStyleFor(int? choice) => choice == MarkerPalette.FollowMap
            ? (autoTools.IsChecked == true ? IconTheme : MarkerPalette.Classic) : choice;
        int? ObjectStyleFor(int? choice) => choice == MapSymbolPalette.FollowDefault ? MapObjectPreset(mapSet)
            : choice == MapSymbolPalette.Classic ? null : choice;

        void UpdateDraft(bool updateMap = false, bool updateTool = false)
        {
            if (updateMap)
            {
                mapChanged = true;
                Overview.PreviewDungeonSpriteStyle(MapObjectPreset(mapSet), mapDraft);
                displayedLegend = null;
                RefreshLegend();
            }
            if (updateTool)
            {
                toolChanged = true;
                previewMarkerToolStyles = toolDraft;
                previewAutomaticMarkerSprites = autoTools.IsChecked == true;
                RefreshMarkerToolPalette(cancelHiddenTool: false);
                Overview.InvalidateVisual();
            }
            UpdateAppearance();
        }

        void RebuildSets()
        {
            left.Children.Clear();
            setButtons.Clear();
            left.Children.Add(Heading(Ui("Thema wählen", "Choose theme")));
            left.Children.Add(Label(tools ? Ui("Thema für alle acht Werkzeuge", "Theme for all eight tools") :
                Ui("Stil für alle Kartensymbole", "Style for all map icons"), muted, 13));
            int[] all = tools ? [MarkerPalette.FollowMap, MarkerPalette.Classic, .. DungeonSprites.ToolPresets]
                : [MarkerPalette.FollowMap, MarkerPalette.Classic, .. DungeonSprites.Presets];
            int[] common = tools ? [MarkerPalette.FollowMap, MarkerPalette.Classic, 8, DungeonSprites.BrassNotes]
                : [MarkerPalette.FollowMap, MarkerPalette.Classic, 8, 6, DungeonSprites.ChiseledBronze];
            int? active = tools
                ? MarkerTools.Select(x => MarkerPalette.ChoiceFor(x.Id, toolDraft)).Distinct().Take(2).ToArray() is [var only] ? only : null
                : mapSet;
            foreach (int choice in allSets ? all : common.Concat(active.HasValue ? [active.Value] : Array.Empty<int>()).Distinct())
            {
                string id = tools ? $"WorkshopToolSet_{choice}" : $"WorkshopMapSet_{choice}";
                var set = Button(id, StyleName(choice));
                set.HorizontalContentAlignment = HorizontalAlignment.Left;
                set.Margin = new Thickness(0, 2, 0, 3);
                set.Click += (_, _) =>
                {
                    if (tools)
                    {
                        foreach (var tool in MarkerTools)
                        {
                            if (choice == MarkerPalette.FollowMap) toolDraft.Remove(tool.Id);
                            else toolDraft[tool.Id] = choice;
                        }
                    }
                    else
                    {
                        mapSet = choice;
                        mapDraft.Clear();
                    }
                    UpdateDraft(updateMap: !tools, updateTool: tools);
                };
                setButtons.Add((set, choice));
                left.Children.Add(set);
            }
            var more = Button("WorkshopMoreSets", allSets ? Ui("Weniger Themen", "Fewer themes") : Ui("Weitere Themen anzeigen", "Show more themes"));
            more.Click += (_, _) => { allSets = !allSets; RebuildSets(); UpdateAppearance();
                left.Children.OfType<Button>().First(b => AutomationProperties.GetAutomationId(b) == "WorkshopMoreSets").Focus(); };
            left.Children.Add(more);
            if (tools) left.Children.Add(autoTools);
            else
            {
                if (HasSavedCustomMap())
                {
                    var restore = Button("PaletteRestoreMapIcons", Ui("Eigene Kartensymbole laden", "Load custom map icons"));
                    restore.Click += (_, _) =>
                    {
                        mapSet = CustomMapObjectChoice;
                        mapDraft.Clear();
                        if (settings.MapObjectStyles is { } saved)
                            foreach (var pair in saved) mapDraft[pair.Key] = pair.Value;
                        RebuildSets();
                        UpdateDraft(updateMap: true);
                    };
                    left.Children.Add(restore);
                }
                left.Children.Add(scaleBox);
            }
        }

        void RebuildTiles()
        {
            tiles.Children.Clear();
            tileButtons.Clear();
            if (tools)
                foreach (var tool in MarkerTools) AddTile(null, tool.Id, ToolName(tool.Id));
            else
                foreach (var (key, _, _) in MapCanvas.MapSymbolKinds) AddTile(key, 0, ObjectName(key));
        }

        void AddTile(string? key, int id, string name)
        {
            var art = new Grid { Height = 51 };
            var label = Label(name, paper, 14, true);
            label.TextAlignment = TextAlignment.Center;
            var content = new StackPanel();
            content.Children.Add(art);
            content.Children.Add(label);
            var button = Button(key == null ? $"WorkshopTool_{id}" : $"WorkshopObject_{key}", name);
            button.Content = content;
            button.Padding = new Thickness(3, 7, 3, 8);
            button.Margin = new Thickness(0, 3, 8, 5);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.Click += (_, _) =>
            {
                if (key == null) selectedTool = id; else selectedObject = key;
                RebuildVariants();
                UpdateAppearance();
                if (stacked)
                    right.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                    {
                        if (right.IsLoaded && stacked)
                            scroll.ScrollToVerticalOffset(right.TranslatePoint(new Point(), grid).Y - 5);
                    }));
            };
            tileButtons.Add((button, art, key, id));
            tiles.Children.Add(button);
        }

        void RebuildVariants()
        {
            variants.Children.Clear();
            variantButtons.Clear();
            int? selected = tools ? MarkerPalette.ChoiceFor(selectedTool, toolDraft) :
                MapSymbolPalette.Choice(selectedObject, mapDraft, DungeonSprites.Presets);
            int?[] all = tools ? [MarkerPalette.FollowMap, MarkerPalette.Classic, .. DungeonSprites.ToolPresets.Select(x => (int?)x), null]
                : [MapSymbolPalette.FollowDefault, MarkerPalette.Classic, .. DungeonSprites.Presets.Select(x => (int?)x)];
            int?[] common = tools ? [MarkerPalette.FollowMap, MarkerPalette.Classic, DungeonSprites.BrassNotes, null, selected]
                : [MapSymbolPalette.FollowDefault, 0, 8, selected];
            foreach (int? choice in allVariants ? all : common.Distinct())
            {
                string label = !tools && choice == MapSymbolPalette.FollowDefault
                    ? Ui("Standardstil verwenden", "Use default style")
                    : choice is int value ? StyleName(value) : Hidden();
                var art = new Grid { Width = 36, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
                var row = new DockPanel();
                DockPanel.SetDock(art, Dock.Left);
                row.Children.Add(art);
                row.Children.Add(Label(label, paper, 13, true));
                var variant = Button($"WorkshopVariant_{choice?.ToString() ?? "hidden"}", label);
                variant.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                variant.Content = row;
                variant.Margin = new Thickness(0, 2, 0, 3);
                variant.Click += (_, _) =>
                {
                    if (!tools)
                        MapSymbolPalette.Select(mapDraft, selectedObject, choice!.Value, DungeonSprites.Presets);
                    else if (choice == MarkerPalette.FollowMap)
                        toolDraft.Remove(selectedTool);
                    else
                        toolDraft[selectedTool] = choice;
                    UpdateDraft(updateMap: !tools, updateTool: tools);
                };
                variants.Children.Add(variant);
                variantButtons.Add((variant, choice, art));
            }
            var more = Button("WorkshopMoreVariants",
                allVariants ? Ui("Weniger Varianten", "Fewer variants") : Ui("Alle Varianten anzeigen", "Show all variants"));
            more.Click += (_, _) =>
            {
                allVariants = !allVariants;
                RebuildVariants();
                UpdateAppearance();
                variants.Children.OfType<Button>().Last().Focus();
            };
            variants.Children.Add(more);
        }

        void UpdateAppearance()
        {
            Mark(appearanceTab, mapPageOpen);
            Mark(mapTab, !mapPageOpen && !tools);
            Mark(toolsTab, !mapPageOpen && tools);
            var themes = tools
                ? MarkerTools.Select(x => ToolResolved(x.Id)).Distinct().Take(2).ToArray()
                : new int?[] { MapObjectPreset(mapSet) ?? MarkerPalette.Classic };
            previewTheme.Text = Ui("Thema: ", "Theme: ") + (themes.Length == 1
                ? (themes[0] is int theme ? StyleName(theme) : Hidden()) : Ui("Gemischt", "Mixed"));
            sizeText.Text = $"{SizeChoice()} %";
            foreach (var (b, choice) in setButtons)
                Mark(b, tools ? MarkerTools.All(x => MarkerPalette.ChoiceFor(x.Id, toolDraft) == choice)
                    : choice == mapSet);
            foreach (var (b, art, key, id) in tileButtons)
            {
                Mark(b, key == null ? selectedTool == id : selectedObject == key);
                Put(art, key == null ? ToolArt(id, ToolResolved(id), 36) :
                    SpriteImage(ObjectArt(key, ObjectResolved(key)), MapPreviewSize(34, 43)));
                if (key == null)
                    AutomationProperties.SetHelpText(b, ToolResolved(id) is int shown ? StyleName(shown) : Hidden());
            }
            detailTitle.Text = tools ? ToolName(selectedTool) : ObjectName(selectedObject);
            var selected = tools ? ToolResolved(selectedTool) : ObjectResolved(selectedObject) ?? MarkerPalette.Classic;
            detailStyle.Text = selected is int style
                ? StyleName(style) + (tools ? "" : $" · {SizeChoice()} %") : Hidden();
            Put(detailArt, tools ? ToolArt(selectedTool, selected, 66) :
                SpriteImage(ObjectArt(selectedObject, ObjectResolved(selectedObject)), MapPreviewSize(60, 82)));
            foreach (var (b, choice, art) in variantButtons)
            {
                Mark(b, tools ? MarkerPalette.ChoiceFor(selectedTool, toolDraft) == choice
                    : MapSymbolPalette.Choice(selectedObject, mapDraft, DungeonSprites.Presets) == choice);
                Put(art, tools && choice == null ? Label("—", muted, 14) :
                    tools ? ToolArt(selectedTool, ToolStyleFor(choice), 24) : SpriteImage(ObjectArt(selectedObject, ObjectStyleFor(choice)), 24));
            }
        }

        void LoadCategory(bool showTools, bool resetScroll, bool resetChoices = true)
        {
            tools = showTools;
            if (resetChoices) allSets = allVariants = false;
            RebuildSets();
            RebuildTiles();
            RebuildVariants();
            UpdateAppearance();
            if (resetScroll) scroll.ScrollToTop();
        }
        slider.ValueChanged += (_, _) =>
        {
            if (syncingThemeDraft) return;
            Overview.PreviewMapSymbolSize(SizeChoice());
            UpdateAppearance();
        };
        autoTools.Checked += (_, _) => { if (!syncingThemeDraft) UpdateDraft(updateTool: true); };
        autoTools.Unchecked += (_, _) => { if (!syncingThemeDraft) UpdateDraft(updateTool: true); };

        void Fit(double width)
        {
            int mode = width >= 880 ? 2 : width >= 680 ? 1 : 0;
            tiles.Columns = mode >= 1 ? 4 : width >= 500 ? 3 : 2;
            if (mode == layoutMode)
            {
                if (mode == 2) FitSidebars();
                return;
            }
            layoutMode = mode;
            stacked = mode != 2;
            back.Visibility = stacked ? Visibility.Visible : Visibility.Collapsed;
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = mode == 2 ? new GridLength(212) :
                mode == 1 ? new GridLength(181) : new GridLength(1, GridUnitType.Star) });
            if (mode >= 1) grid.ColumnDefinitions.Add(new ColumnDefinition());
            if (mode == 2) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(268) });
            for (int i = 0; i < (mode == 2 ? 1 : mode == 1 ? 2 : 3); i++)
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetColumn(center, mode >= 1 ? 1 : 0);
            Grid.SetRow(center, mode >= 1 ? 0 : 1);
            Grid.SetColumn(right, mode == 2 ? 2 : 0);
            Grid.SetColumnSpan(right, mode == 1 ? 2 : 1);
            Grid.SetRow(right, mode == 2 ? 0 : mode == 1 ? 1 : 2);
            left.Margin = mode >= 1 ? new Thickness(0, 0, 18, 0) : new Thickness(0, 0, 0, 15);
            right.Margin = mode == 2 ? new Thickness(18, 0, 0, 0) : new Thickness(0, 14, 0, 0);
            if (mode == 2) FitSidebars();

            void FitSidebars()
            {
                grid.ColumnDefinitions[0].Width = new GridLength(Math.Clamp(width * .18, 165, 235));
                grid.ColumnDefinitions[2].Width = new GridLength(Math.Clamp(width * .225, 214, 295));
            }
        }

        var layout = new DockPanel { Background = navy, Margin = new Thickness(15, 5, 15, 10) };
        Fit(1250);
        scroll.SizeChanged += (_, e) => { if (e.WidthChanged) Fit(e.NewSize.Width); };
        LoadCategory(false, false);
        DockPanel.SetDock(tabs, Dock.Top);
        if (!firstRun) layout.Children.Add(tabs);
        var footer = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var themeFooter = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 7, 0, 0) };
        AutomationProperties.SetAutomationId(themeFeedback, "WorkshopWholeThemeFeedback");
        themeFooter.Children.Add(themeFeedback);
        var themeActions = new WrapPanel();
        themeFooter.Children.Add(themeActions);
        applyTheme.Background = gold;
        applyTheme.BorderBrush = gold;
        applyTheme.Foreground = NavyInk;
        themeActions.Children.Add(applyTheme);
        themeActions.Children.Add(showDetails);
        if (!firstRun) themeActions.Children.Add(undoTheme);
        var closeMapPage = Button("WorkshopMapSettingsClose", firstRun ? Ui("Ohne Änderung weiter", "Continue without changing")
            : Ui("Schließen", "Close"));
        themeActions.Children.Add(closeMapPage);
        DockPanel.SetDock(themeFooter, Dock.Bottom);
        layout.Children.Add(themeFooter);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(actions, Dock.Right);
        footer.Children.Add(actions);
        var cancel = Button("PaletteCancel", Ui("Abbrechen", "Cancel"));
        cancel.IsCancel = showDrawer == null;
        cancel.Click += (_, _) => Close();
        var apply = Button("PaletteApply", Ui("Übernehmen", "Apply"));
        apply.Background = gold;
        apply.BorderBrush = gold;
        apply.Foreground = NavyInk;
        actions.Children.Add(cancel);
        actions.Children.Add(apply);
        var reset = Button("PaletteReset", Ui("Standard wiederherstellen", "Restore defaults"));
        reset.HorizontalAlignment = HorizontalAlignment.Left;
        reset.Click += (_, _) =>
        {
            if (tools) toolDraft.Clear();
            else
            {
                mapSet = MarkerPalette.FollowMap;
                mapDraft.Clear();
                slider.Value = MapSymbolSize.Default;
            }
            RebuildSets();
            RebuildVariants();
            UpdateDraft(updateMap: !tools, updateTool: tools);
        };
        footer.Children.Add(reset);
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        var feedback = Label("", Brushes.LightSalmon, 13);
        feedback.Visibility = Visibility.Collapsed;
        DockPanel.SetDock(feedback, Dock.Bottom);
        layout.Children.Add(feedback);
        var pages = new Grid();
        pages.Children.Add(scroll);
        pages.Children.Add(mapScroll);
        layout.Children.Add(pages);

        void ReturnMapControls()
        {
            if (!liveMapHost.Children.Contains(MapSettingsContent)) return;
            liveMapHost.Children.Remove(MapSettingsContent);
            MapSettingsParking.Children.Add(MapSettingsContent);
        }

        void ShowSymbols(bool targetTools)
        {
            if (!mapPageOpen && tools == targetTools) return;
            if (mapPageOpen)
            {
                ReturnMapControls();
                mapPageOpen = false;
                mapScroll.Visibility = themeFooter.Visibility = Visibility.Collapsed;
                footer.Visibility = scroll.Visibility = Visibility.Visible;
                // Live theme selection can reset the persisted map style, but
                // explicit unapplied icon edits stay intact across tabs.
                if (!mapChanged)
                {
                    mapSet = MapObjectChoice;
                    mapDraft.Clear();
                    if (!settings.UsePresetMapSymbols && settings.MapObjectStyles is { } saved)
                        foreach (var pair in saved) mapDraft[pair.Key] = pair.Value;
                }
                else
                    Overview.PreviewDungeonSpriteStyle(MapObjectPreset(mapSet), mapDraft);
                Overview.PreviewMapSymbolSize(SizeChoice());
                if (mapChanged)
                {
                    displayedLegend = null;
                    RefreshLegend();
                }
            }
            bool anotherCategory = tools != targetTools;
            LoadCategory(targetTools, resetScroll: anotherCategory, resetChoices: anotherCategory);
        }

        void ShowMapSettings()
        {
            if (mapPageOpen || !MapSettingsParking.Children.Contains(MapSettingsContent)) return;
            mapPageOpen = true;
            // Show the actual applied map while editing its general appearance.
            // Keep the separate icon drafts so returning to either icon tab
            // continues the user's edits rather than silently saving or losing them.
            Overview.PreviewMapSymbolSize(null);
            if (mapChanged)
            {
                Overview.ClearDungeonSpriteStylePreview();
                displayedLegend = null;
                RefreshLegend();
            }
            if (!firstRun)
            {
                MapSettingsParking.Children.Remove(MapSettingsContent);
                liveMapHost.Children.Add(MapSettingsContent);
            }
            mapScroll.Visibility = themeFooter.Visibility = Visibility.Visible;
            footer.Visibility = scroll.Visibility = Visibility.Collapsed;
            mapScroll.ScrollToTop();
            UpdateAppearance();
            UpdateThemeGallery();
        }
        appearanceTab.Click += (_, _) => ShowMapSettings();
        mapTab.Click += (_, _) => ShowSymbols(false);
        toolsTab.Click += (_, _) => ShowSymbols(true);
        closeMapPage.Click += (_, _) => Close();

        void UpdateThemeGallery(string? message = null)
        {
            foreach (var (theme, card, status, field) in themeCards)
            {
                bool pending = selectedTheme == theme, active = IsWholeWorkshopThemeActive(theme);
                field.Background = pending ? Ink("#23333B") : tileFill;
                field.BorderBrush = pending ? gold : outline;
                status.Text = active ? Ui("Aktiv", "Active") : pending ? Ui("Ausgewählt", "Selected") : "";
                status.Visibility = active || pending ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetItemStatus(card, status.Text);
            }
            string moreLabel = showMoreThemes ? Ui("Weitere Themen ausblenden", "Hide extra themes")
                : Ui($"Weitere Themen ({moreThemes.Children.Count})", $"More themes ({moreThemes.Children.Count})");
            if (moreButton.Content is TextBlock moreText) moreText.Text = moreLabel;
            AutomationProperties.SetName(moreButton, moreLabel);
            AutomationProperties.SetItemStatus(moreButton, !showMoreThemes && !featuredThemes.Contains(IconTheme)
                ? Ui($"Aktives Thema: {StyleName(IconTheme)}", $"Active theme: {StyleName(IconTheme)}") : "");
            applyTheme.IsEnabled = showDetails.IsEnabled = selectedTheme.HasValue;
            applyTheme.Opacity = showDetails.Opacity = selectedTheme.HasValue ? 1 : .5;
            string detailLabel = showingDetails
                ? Ui("Zur Themenübersicht", "Back to themes") : Ui("Alle Symbole", "All icons");
            if (showDetails.Content is TextBlock detailText) detailText.Text = detailLabel;
            AutomationProperties.SetName(showDetails, detailLabel);
            themeFeedback.Text = message ?? (selectedTheme is int choice
                ? Ui($"{StyleName(choice)}: Übernehmen ersetzt deine aktuellen Symbolauswahlen.",
                    $"{StyleName(choice)}: applying replaces your current icon selections.")
                : Ui("Wähle ein Thema, um es zu übernehmen oder alle Symbole anzusehen.",
                    "Choose a theme to apply it or see all its icons."));
            undoTheme.Visibility = CanUndoWholeWorkshopTheme ? Visibility.Visible : Visibility.Collapsed;
        }

        void ReloadThemeDraft()
        {
            mapChanged = toolChanged = false;
            mapSet = MapObjectChoice;
            mapDraft.Clear();
            if (!settings.UsePresetMapSymbols && settings.MapObjectStyles is { } storedMap)
                foreach (var pair in storedMap) mapDraft[pair.Key] = pair.Value;
            toolDraft.Clear();
            if (settings.MarkerToolStyles is { } storedTools)
                foreach (var pair in storedTools) toolDraft[pair.Key] = pair.Value;
            Overview.ClearDungeonSpriteStylePreview();
            Overview.PreviewMapSymbolSize(null);
            previewMarkerToolStyles = null;
            syncingThemeDraft = true;
            try
            {
                slider.Value = MapSymbolSize.Normalize(settings.MapSymbolSizePercent);
                autoTools.IsChecked = settings.UseDungeonSprites;
            }
            finally { syncingThemeDraft = false; }
            ApplyDungeonSpriteStyle();
            displayedLegend = null;
            RefreshLegend();
        }

        applyTheme.Click += (_, _) =>
        {
            if (selectedTheme is not int choice) return;
            if (!ApplyWholeWorkshopTheme(choice))
            {
                UpdateThemeGallery(Ui("Das Thema konnte nicht gespeichert werden.", "The theme could not be saved."));
                return;
            }
            ReloadThemeDraft();
            UpdateThemeGallery(Ui($"{StyleName(choice)} ist aktiv.", $"{StyleName(choice)} is active."));
            if (firstRun) Close();
        };
        undoTheme.Click += (_, _) =>
        {
            if (!UndoWholeWorkshopTheme())
            {
                UpdateThemeGallery(Ui("Das letzte Thema kann nicht mehr zurückgenommen werden.",
                    "The last theme can no longer be undone."));
                return;
            }
            selectedTheme = null;
            ReturnToThemeGallery();
            ReloadThemeDraft();
            UpdateThemeGallery(Ui("Vorherige Darstellung wiederhergestellt.", "Previous appearance restored."));
        };
        // Changes to the existing detail controls apply immediately. Refresh
        // the complete-theme badge after their own event handlers have run.
        liveMapHost.AddHandler(Selector.SelectionChangedEvent,
            new SelectionChangedEventHandler((_, _) => UpdateThemeGallery()));
        liveMapHost.AddHandler(ButtonBase.ClickEvent,
            new RoutedEventHandler((_, _) => UpdateThemeGallery()));

        apply.Click += (_, _) =>
        {
            var previousToolStyles = settings.MarkerToolStyles;
            var previousMapStyles = settings.MapObjectStyles;
            int? previousMapStyle = settings.MapObjectStyle;
            bool previousAuto = settings.UseDungeonSprites, previousPreset = settings.UsePresetMapSymbols;
            int previousSize = settings.MapSymbolSizePercent;
            if (toolChanged)
            {
                settings.MarkerToolStyles = toolDraft.Count == 0 ? null : new(toolDraft);
                settings.UseDungeonSprites = autoTools.IsChecked == true;
                // Old profiles derive the default map style from this flag. A
                // toolbar-only edit must not change which map art they use.
                if (!mapChanged && !previousPreset && previousMapStyle == null && settings.UseDungeonSprites != previousAuto)
                    settings.MapObjectStyle = mapSet;
            }
            settings.MapSymbolSizePercent = SizeChoice();
            if (mapChanged)
            {
                settings.MapObjectStyle = mapSet;
                settings.MapObjectStyles = mapDraft.Count == 0 ? null : new(mapDraft, StringComparer.Ordinal);
                settings.UsePresetMapSymbols = false;
            }
            if (!TryPersist())
            {
                settings.MarkerToolStyles = previousToolStyles;
                settings.MapObjectStyles = previousMapStyles;
                settings.MapObjectStyle = previousMapStyle;
                settings.UseDungeonSprites = previousAuto;
                settings.UsePresetMapSymbols = previousPreset;
                settings.MapSymbolSizePercent = previousSize;
                feedback.Text = Ui("Die Auswahl konnte nicht gespeichert werden.", "Could not save your selection.");
                feedback.Visibility = Visibility.Visible;
                return;
            }
            ApplyDungeonSpriteStyle();
            displayedLegend = null;
            RefreshLegend();
            Close();
        };

        if (startOnMap) ShowMapSettings();
        if (window != null) { window.Content = layout; window.Closed += (_, _) => ClearPreview(); }
        else
        {
            showDrawer!(layout, ClearPreview);
        }
        return window;

        void Close()
        {
            if (window != null) window.Close();
            else DismissWorkshopDrawer();
        }

        void ClearPreview()
        {
            ReturnMapControls();
            Overview.PreviewMapSymbolSize(null);
            if (previewMarkerToolStyles != null)
            {
                previewMarkerToolStyles = null;
                RefreshMarkerToolPalette();
                Overview.InvalidateVisual();
            }
            if (mapChanged)
            {
                Overview.ClearDungeonSpriteStylePreview();
                displayedLegend = null;
                RefreshLegend();
            }
        }
        static void Put(Grid art, FrameworkElement child) { art.Children.Clear(); art.Children.Add(child); }

        void Mark(Button b, bool selected)
        {
            b.Background = selected ? activeFill : tileFill;
            b.BorderBrush = selected ? gold : outline;
            b.Foreground = selected ? gold : paper;
            AutomationProperties.SetItemStatus(b, selected ? Ui("Ausgewählt", "Selected") : "");
        }
        Button Button(string id, string label)
        {
            var b = new Button
            {
                Template = buttonTemplate, Background = tileFill, BorderBrush = outline,
                Foreground = paper, Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 2, 7, 2), MinHeight = 32, FontSize = 13
            };
            b.Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetAutomationId(b, id);
            AutomationProperties.SetName(b, label);
            return b;
        }
        ControlTemplate MakeButtonTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border), "Frame");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(HorizontalAlignmentProperty, new TemplateBindingExtension(HorizontalContentAlignmentProperty));
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var over = new Trigger { Property = IsMouseOverProperty, Value = true };
            over.Setters.Add(new Setter(Border.BackgroundProperty, hover, "Frame"));
            template.Triggers.Add(over);
            var focused = new Trigger { Property = IsKeyboardFocusedProperty, Value = true };
            focused.Setters.Add(new Setter(Border.BorderBrushProperty, gold, "Frame"));
            template.Triggers.Add(focused);
            return template;
        }
        TextBlock Heading(string text, string? id = null)
        {
            var label = Label(text, paper, 19, true);
            if (id != null) AutomationProperties.SetAutomationId(label, id);
            return label;
        }
        static TextBlock Label(string text, Brush color, double size, bool bold = false) => new()
        {
            Text = text, Foreground = color, FontSize = size, TextWrapping = TextWrapping.Wrap,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 1, 0, 3)
        };
    }

    private static Style CreateWorkshopScrollBarStyle() => (Style)XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
          <Setter Property="Width" Value="12"/>
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Border x:Name="Rail" Background="#111B25" CornerRadius="5" Margin="2,1">
                  <Track x:Name="PART_Track" IsDirectionReversed="True"
                         Orientation="{TemplateBinding Orientation}">
                    <Track.DecreaseRepeatButton>
                      <RepeatButton Command="ScrollBar.PageUpCommand" Focusable="False">
                        <RepeatButton.Template><ControlTemplate TargetType="RepeatButton">
                          <Border Background="Transparent"/>
                        </ControlTemplate></RepeatButton.Template>
                      </RepeatButton>
                    </Track.DecreaseRepeatButton>
                    <Track.IncreaseRepeatButton>
                      <RepeatButton Command="ScrollBar.PageDownCommand" Focusable="False">
                        <RepeatButton.Template><ControlTemplate TargetType="RepeatButton">
                          <Border Background="Transparent"/>
                        </ControlTemplate></RepeatButton.Template>
                      </RepeatButton>
                    </Track.IncreaseRepeatButton>
                    <Track.Thumb>
                      <Thumb MinHeight="24">
                        <Thumb.Template><ControlTemplate TargetType="Thumb">
                          <Border Background="#687D8B" CornerRadius="4"/>
                        </ControlTemplate></Thumb.Template>
                      </Thumb>
                    </Track.Thumb>
                  </Track>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property="IsEnabled" Value="False">
                    <Setter TargetName="Rail" Property="Opacity" Value="0"/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
        """);
    private static readonly Brush NavyInk = new SolidColorBrush(Color.FromRgb(26, 30, 34));
    private static Brush Ink(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
}
