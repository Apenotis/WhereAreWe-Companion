#nullable enable
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;
using WhereAreWe.EyeOfTheBeholder;

internal static class MarkerPaletteChecks
{
    internal static void Run()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (Environment.GetEnvironmentVariable("MAPPER_PAN_CHECK") == "1") PanChecks.Run();
                if (Environment.GetEnvironmentVariable("MAPPER_PAN4K_CHECK") == "1") PanChecks.Run4K();
                TestSpriteFamilies();
                PaletteContrastChecks.Run();
                TestMapSymbolReplacement();
                TestManualMarkerSize();
                TestClassicMarkerFootprint();
                TestAllMarkerPresetFootprints();
                TestEditor();
                TestStableWorkshopViewport();
                TestToolSetsInDrawer();
                NoteLanguageChecks.Run();
                DemoMapChecks.Run();
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        Console.WriteLine("PASS separate tool and map palettes, independent variants, rendered legend, cancellation and reload.");
    }

    private static void TestStableWorkshopViewport()
    {
        WithWorkshop(false, (window, _) =>
        {
            var gallery = window.CreateSpriteGallery();
            try
            {
                var layout = (FrameworkElement)gallery.Content;
                var scroll = Find<ScrollViewer>(gallery, "PaletteScroll");
                var body = Find<Grid>(gallery, "WorkshopPaletteBody");
                var sets = Find<StackPanel>(gallery, "WorkshopSets");
                var center = Find<StackPanel>(gallery, "WorkshopPreview");
                var detail = Find<StackPanel>(gallery, "WorkshopDetails");
                var apply = Find<Button>(gallery, "PaletteApply");
                foreach (int width in new[] { 275, 370, 570, 740, 920, 1050, 1330, 1615 })
                {
                    double previous = 0;
                    foreach (int height in new[] { 280, 410, 775, 1120, 410 })
                    {
                        PixelSnapshot(layout, width, height);
                        layout.UpdateLayout();
                        var end = apply.TranslatePoint(new Point(apply.ActualWidth, apply.ActualHeight), layout);
                        var origin = apply.TranslatePoint(new Point(), layout);
                        Require(end.X <= width + 1 && end.Y <= height + 1 && origin.X >= 0 && origin.Y >= 0 &&
                            apply.ActualWidth > 65 && apply.ActualHeight >= 25,
                            $"Apply stays accessible at {width}×{height}.");
                        Require(scroll.ScrollableWidth <= 1 && center.ActualWidth > 80 && detail.ActualWidth > 80,
                            $"No horizontal overflow in workshop at {width}×{height}.");
                        if (previous != 0)
                            Require(Math.Abs(previous - center.ActualWidth) < .1, "The preview width does not jump when it scrolls.");
                        previous = center.ActualWidth;
                        if (body.ColumnDefinitions.Count == 3)
                            Require(Grid.GetColumn(sets) == 0 && Grid.GetColumn(center) == 1 && Grid.GetColumn(detail) == 2,
                                "Wide view uses sets, preview and details side by side.");
                        else
                            Require(Grid.GetRow(detail) > Grid.GetRow(center),
                                "Narrow view keeps the detail panel reachable below its tile grid.");
                    }
                }
            }
            finally { gallery.Close(); }
        });
        Console.WriteLine("PASS responsive workshop grid and fixed actions at eight widths and five heights.");
    }

    private static void TestToolSetsInDrawer()
    {
        WithWorkshop(true, (window, path) =>
        {
            Click((Button)window.FindName("DemoButton"));
            var rail = (StackPanel)window.FindName("MarkerToolList");
            var launcher = rail.Children.OfType<Button>()
                .Single(button => AutomationProperties.GetName(button) == "Open toolbox");
            var root = (FrameworkElement)window.Content;
            var windowSize = new Size(1080, 720);
            root.Measure(windowSize);
            root.Arrange(new Rect(windowSize));
            root.UpdateLayout();
            int beforeTheme = ((MapCanvas)window.FindName("Overview")).Theme;
            Click(launcher);
            var drawer = Find<Border>(window, "WorkshopDrawer");
            Require(Find<ScrollViewer>(drawer, "WorkshopMapSettingsScroll").Visibility == Visibility.Visible,
                "The installed right rail entry starts on Themes.");
            var themeGallery = Find<UniformGrid>(drawer, "WorkshopThemeGallery");
            var extras = Find<UniformGrid>(drawer, "WorkshopExtraThemeGallery");
            var more = Find<Button>(drawer, "WorkshopShowMoreThemes");
            Require(themeGallery.Children.OfType<Button>().Select(b => AutomationProperties.GetAutomationId(b)).SequenceEqual(
                new[] { 5, 13, 12, 8, 9, 7 }.Select(theme => $"WorkshopWholeTheme_{theme}"))
                && extras.Children.Count == 5 && extras.Visibility == Visibility.Collapsed,
                "The six approved themes appear first; the other five are hidden on entry.");
            Click(more);
            Require(extras.Visibility == Visibility.Visible, "The five additional themes remain available.");
            var applyTheme = Find<Button>(drawer, "WorkshopWholeThemeApply");
            var allIcons = Find<Button>(drawer, "WorkshopThemeShowAll");
            var themesScroll = Find<ScrollViewer>(drawer, "WorkshopMapSettingsScroll");
            var cardsPage = themesScroll.Content;
            Require(!applyTheme.IsEnabled && !allIcons.IsEnabled, "Nothing can be applied before choosing a theme.");
            string beforePreview = File.ReadAllText(path);
            foreach (int theme in DungeonSprites.Presets)
            {
                var card = Find<Button>(drawer, $"WorkshopWholeTheme_{theme}");
                var field = Find<Border>(card, $"WorkshopThemeField_{theme}");
                var symbols = (UniformGrid)((Viewbox)field.Child).Child;
                var icons = symbols.Children.OfType<Image>().ToArray();
                Require(((StackPanel)card.Content).Children[0] is DockPanel && icons.Length == 16 &&
                    icons.Select(icon => icon.Source).ToHashSet().SetEquals(MapCanvas.MapSymbolKinds.Select(kind =>
                        DungeonSprites.Object(kind.Key == "stairs" ? "stairs-up" : kind.Key, theme))) &&
                    icons.All(icon => icon.Width == 51 && icon.Height == 51),
                    "Every card has a separate heading and all 16 original map symbols.");
                Click(card);
                Require(ReferenceEquals(cardsPage, themesScroll.Content) && applyTheme.IsEnabled && allIcons.IsEnabled &&
                    ((MapCanvas)window.FindName("Overview")).Theme == beforeTheme &&
                    File.ReadAllText(path) == beforePreview, "Selecting does not rearrange the gallery or apply the theme.");
                Click(allIcons);
                var preview = Find<Border>(drawer, "WorkshopThemePreview");
                Require(ReferenceEquals(themesScroll.Content, preview) &&
                    AutomationProperties.GetName(allIcons) == "Back to themes",
                    "All icons opens its own page instead of stretching the cards.");
                var maps = Find<WrapPanel>(preview, "WorkshopThemeMapIcons").Children.OfType<StackPanel>().ToArray();
                var tools = Find<WrapPanel>(preview, "WorkshopThemeToolIcons").Children.OfType<StackPanel>().ToArray();
                Require(maps.Length == 16 && tools.Length == 8, "Each expanded theme has 16 map icons and eight tools.");
                Require(maps.Zip(MapCanvas.MapSymbolKinds).All(pair =>
                    pair.First.Children[0] is Image { Width: 60, Height: 60 } image &&
                    ReferenceEquals(image.Source, DungeonSprites.Object(pair.Second.Key == "stairs" ? "stairs-up" : pair.Second.Key, theme)) &&
                    pair.First.Children[1] is TextBlock caption && caption.Text == pair.Second.En),
                    "The larger map icons have the selected theme's artwork and a caption.");
                Require(tools.All(item => item.Children[0] is Image { Width: 60, Height: 60 } &&
                    item.Children[1] is TextBlock { Text.Length: > 0 }), "All eight larger tool icons are labelled.");
                int toolStyle = MainWindow.WorkshopToolbarStyleForTheme(theme);
                Require(tools[0].Children[0] is Image note && ReferenceEquals(note.Source, DungeonSprites.Tool(0, toolStyle)),
                    "The note sample uses the toolbar theme actually applied.");
                Click(allIcons);
                Require(ReferenceEquals(themesScroll.Content, cardsPage) && Selected(card),
                    "Returning restores the compact overview and keeps its selection.");
            }
            Click(more);
            Require(extras.Visibility == Visibility.Collapsed, "Extra themes may be hidden again.");
            ClickId(drawer, $"WorkshopWholeTheme_{DungeonSprites.ChiseledBronze}");
            ClickId(drawer, "WorkshopWholeThemeApply");
            Require(((MapCanvas)window.FindName("Overview")).Theme == DungeonSprites.ChiseledBronze &&
                ((MapCanvas)window.FindName("Overview")).ObjectStyle("door") == DungeonSprites.ChiseledBronze,
                "A theme applies the map and its map symbols together.");
            ClickId(drawer, "WorkshopWholeThemeUndo");
            Require(((MapCanvas)window.FindName("Overview")).Theme == beforeTheme,
                "Undo restores the appearance that preceded the full theme.");
            ClickId(drawer, "WorkshopMapTab");
            Require(Find<TextBlock>(drawer, "PaletteSampleCaption").Text == "Icon preview" && Find<TextBlock>(drawer, "WorkshopPreviewTheme").Text.StartsWith("Theme: ") &&
                Find<UniformGrid>(drawer, "WorkshopIconTiles").Children.Count == 16 &&
                AutomationProperties.GetName(Find<Button>(drawer, "WorkshopObject_chest")) == "Chest",
                "The installed drawer entry opens the English map preview.");
            ClickId(drawer, "WorkshopToolsTab");
            Require(Find<UniformGrid>(drawer, "WorkshopIconTiles").Children.Count == 8,
                "The toolbar tab shows only the eight tool categories.");
            ClickId(drawer, "WorkshopMoreSets");
            var map = (MapCanvas)window.FindName("Overview");
            var doorStyle = map.ObjectStyle("door");
            string before = File.ReadAllText(path);
            var railHost = (FrameworkElement)window.FindName("MarkerToolsRail");
            double? brassHeight = null;
            foreach (int choice in DungeonSprites.ToolPresets.Where(style => style != DungeonSprites.BrassNotes)
                .Prepend(MarkerPalette.Classic).Prepend(DungeonSprites.BrassNotes).Append(MarkerPalette.FollowMap))
            {
                var set = Find<Button>(drawer, $"WorkshopToolSet_{choice}");
                Click(set);
                root.Measure(windowSize);
                root.Arrange(new Rect(windowSize));
                root.UpdateLayout();
                brassHeight ??= railHost.ActualHeight;
                Require(railHost.Width == 55 && Math.Abs(railHost.ActualWidth - 55) <= .5 && railHost.ActualHeight == brassHeight &&
                    Math.Abs(launcher.ActualWidth - 45) <= .5 && Math.Abs(launcher.ActualHeight - 42) <= .5 &&
                    launcher.Content is Image { Width: 34, Height: 34 },
                    $"Set {choice}: rail {railHost.ActualWidth} x {railHost.ActualHeight}, launcher {launcher.ActualWidth} x {launcher.ActualHeight} must match brass.");
                int resolved = choice == MarkerPalette.FollowMap ? 5 : choice;
                foreach (int id in Enumerable.Range(0, 8))
                {
                    var live = rail.Children.OfType<Button>().Single(button => button.Tag is int marker && marker == id);
                    Require(live.Visibility == Visibility.Visible && Math.Abs(live.ActualWidth - 45) <= .5 && Math.Abs(live.ActualHeight - 42) <= .5 &&
                        (resolved == MarkerPalette.Classic ? live.Content is TextBlock { FontSize: 30 } :
                            live.Content is Image { Width: 34, Height: 34 } art && ReferenceEquals(art.Source, DungeonSprites.Tool(id, resolved))),
                        $"Set {choice} must apply to tool {id}.");
                }
                Require(Selected(set) && map.ObjectStyle("door") == doorStyle && File.ReadAllText(path) == before,
                    "Whole toolbar sets don't change map objects or persist the draft.");
            }
            ClickId(drawer, "WorkshopTool_2");
            ClickId(drawer, "WorkshopVariant_hidden");
            Require(rail.Children.OfType<Button>().Single(b => b.Tag is 2).Visibility == Visibility.Collapsed,
                "The explicit hide option previews immediately.");
            // The offscreen test has no compositor frames; settle the slide at its closed position.
            if (drawer.RenderTransform is TranslateTransform slide) slide.X = drawer.Width;
            ClickId(drawer, "PaletteCancel");
            Require(rail.Children.OfType<Button>().Single(b => b.Tag is 2).Visibility == Visibility.Visible,
                "The real drawer restores hidden tools when cancelled.");
        });
        Console.WriteLine("PASS real drawer launcher, English labels, all tool sets and cancellation.");
    }

    private static void TestEditor()
    {
        WithWorkshop(false, (window, path) =>
        {
            if (Environment.GetEnvironmentVariable("MAPPER_MONITOR_CHECK") == "1")
                MonitorPaletteChecks.Run(window);
            Click((Button)window.FindName("DemoButton"));
            var map = (MapCanvas)window.FindName("Overview");
            var rail = (StackPanel)window.FindName("MarkerToolList");
            var mainLegend = (WrapPanel)window.FindName("Legend");
            Button Rail(int id) => rail.Children.OfType<Button>().Single(b => b.Tag is int marker && marker == id);
            var gallery = window.CreateSpriteGallery();
            string before = File.ReadAllText(path);
            byte[] baseline = PixelSnapshot(map, 480, 330);
            Require(Find<TextBlock>(gallery, "PaletteSampleCaption").Text == "Symbolvorschau",
                "The German workshop shows a neutral labelled preview.");
            foreach (var (key, de, _) in MapCanvas.MapSymbolKinds)
            {
                var tile = Find<Button>(gallery, $"WorkshopObject_{key}");
                Require(tile.Content is StackPanel content && content.Children[1] is TextBlock caption && caption.Text == de,
                    $"{key} needs a permanent caption.");
            }
            var classic = new MapCanvas();
            foreach (var (key, _, _) in MapCanvas.MapSymbolKinds)
            {
                var ink = ((DrawingGroup)((DrawingImage)classic.ClassicObjectPreview(key)).Drawing).Children[1].Bounds;
                Require(Math.Abs(Math.Max(ink.Width, ink.Height) - 20) < .001 &&
                    Math.Abs(ink.X + ink.Width / 2 - 12) < .001 && Math.Abs(ink.Y + ink.Height / 2 - 12) < .001,
                    $"Classic {key} remains centered and normalized.");
            }
            var scale = Find<Slider>(gallery, "PaletteMapSymbolSize");
            var large = Find<Grid>(gallery, "WorkshopLargeIcon");
            double originalSize = large.Children.OfType<Image>().Single().Width;
            Require(scale.Value == 100 && scale.Minimum == 50 && scale.Maximum == 400, "The complete size range remains available.");
            scale.Value = 135;
            Require(map.MapSymbolScale == 1.35 && large.Children.OfType<Image>().Single().Width > originalSize &&
                Find<TextBlock>(gallery, "PaletteMapSymbolSizeValue").Text == "135 %", "The slider updates preview and live map.");
            scale.Value = 400;
            Require(!baseline.SequenceEqual(PixelSnapshot(map, 480, 330)) && File.ReadAllText(path) == before &&
                Rail(0).Content is Image { Width: 34 }, "Size previews without persisting or resizing the toolbar.");

            ClickId(gallery, $"WorkshopMapSet_{DungeonSprites.ChiseledBronze}");
            Require(MapCanvas.MapSymbolKinds.All(o => map.ObjectStyle(o.Key) == DungeonSprites.ChiseledBronze) &&
                Find<TextBlock>(gallery, "WorkshopPreviewTheme").Text == "Thema: Meißelbronze",
                "Chiseled bronze is a complete map-only symbol theme with a visible title.");
            ClickId(gallery, "WorkshopMapSet_6");
            Require(MapCanvas.MapSymbolKinds.All(o => map.ObjectStyle(o.Key) == 6), "A map set applies to all objects.");
            var pitLegend = mainLegend.Children.OfType<StackPanel>().FirstOrDefault(e =>
                e.Children.OfType<TextBlock>().Any(label => label.Text == "Fallgrube"));
            byte[]? legendBefore = pitLegend == null ? null : PixelSnapshot((FrameworkElement)pitLegend.Children[0], 38, 38);
            ClickId(gallery, "WorkshopObject_pit");
            ClickId(gallery, "WorkshopMoreVariants");
            ClickId(gallery, "WorkshopVariant_3");
            Require(ReferenceEquals(large.Children.OfType<Image>().Single().Source, DungeonSprites.Object("pit", 3)) &&
                map.ObjectStyle("pit") == 3 && map.ObjectStyle("door") == 6, "An individual variant changes only its map object.");
            ClickId(gallery, "WorkshopAppearanceTab");
            ClickId(gallery, "WorkshopMapTab");
            Require(map.ObjectStyle("pit") == 3 && map.ObjectStyle("door") == 6 &&
                File.ReadAllText(path) == before, "Opening the live Map page does not erase or save an icon draft.");
            if (legendBefore != null)
            {
                var now = mainLegend.Children.OfType<StackPanel>().Single(e =>
                    e.Children.OfType<TextBlock>().Any(label => label.Text == "Fallgrube"));
                Require(!legendBefore.SequenceEqual(PixelSnapshot((FrameworkElement)now.Children[0], 38, 38)),
                    "Changing a map symbol also updates its live legend.");
            }
            ClickId(gallery, "WorkshopObject_door");
            ClickId(gallery, "WorkshopVariant_-1");
            Require(map.ObjectStyle("door") == null, "Classic can override a single symbol.");
            ClickId(gallery, "WorkshopToolsTab");
            ClickId(gallery, $"WorkshopToolSet_{DungeonSprites.BrassNotes}");
            ClickId(gallery, "WorkshopTool_2");
            ClickId(gallery, "WorkshopVariant_hidden");
            var shell = (FrameworkElement)window.FindName("MarkerToolsRail");
            Require(shell.Width == 55 && Rail(2).Visibility == Visibility.Collapsed &&
                Rail(0).Content is Image { Width: 34 }, "Brass and hiding retain their real toolbar behavior.");
            ClickId(gallery, "WorkshopTool_0");
            ClickId(gallery, "WorkshopMoreVariants");
            ClickId(gallery, "WorkshopVariant_3");
            Require(ReferenceEquals(Rail(0).Content is Image image ? image.Source : null, DungeonSprites.Tool(0, 3)),
                "One toolbar icon can override the set.");
            ClickId(gallery, "WorkshopMapTab");
            Require(map.ObjectStyle("door") == null && map.ObjectStyle("pit") == 3 && Rail(2).Visibility == Visibility.Collapsed &&
                File.ReadAllText(path) == before, "Switching tabs preserves both drafts without saving.");
            if (Environment.GetEnvironmentVariable("MAPPER_PALETTE_PREVIEW") is { Length: > 0 } png)
                Preview(gallery, png);
            ClickId(gallery, "PaletteApply");
            using (var json = JsonDocument.Parse(File.ReadAllText(path)))
                Require(json.RootElement.GetProperty("MapSymbolSizePercent").GetInt32() == 400 &&
                    json.RootElement.GetProperty("MapObjectStyles").GetProperty("pit").GetInt32() == 3,
                    "Apply persists the size and individual choice.");
            var draft = window.CreateSpriteGallery();
            ClickId(draft, "PaletteReset");
            ClickId(draft, "WorkshopToolsTab");
            ClickId(draft, "PaletteReset");
            ClickId(draft, "PaletteCancel");
            Require(map.MapSymbolScale == 4 && map.ObjectStyle("door") == null &&
                map.ObjectStyle("pit") == 3 && Rail(2).Visibility == Visibility.Collapsed,
                "Cancel restores both categories and the size.");
            var picker = (ComboBox)window.FindName("PalettePicker");
            picker.SelectedIndex = 0;
            var saved = window.CreateSpriteGallery();
            ClickId(saved, "PaletteRestoreMapIcons");
            Require(map.ObjectStyle("door") == null && map.ObjectStyle("pit") == 3, "The previous custom icon choices can still be restored.");
            ClickId(saved, "PaletteApply");

            var next = new MainWindow(path, isolatedProfile: true);
            try
            {
                var nextMap = (MapCanvas)next.FindName("Overview");
                var nextRail = (StackPanel)next.FindName("MarkerToolList");
                Require(nextMap.MapSymbolScale == 4 && nextMap.ObjectStyle("pit") == 3 &&
                    nextRail.Children.OfType<Button>().Single(b => b.Tag is 2).Visibility == Visibility.Collapsed,
                    "An actual reload keeps both categories, including hidden tools.");
                var nextGallery = next.CreateSpriteGallery();
                ClickId(nextGallery, "WorkshopToolsTab");
                var checkbox = Find<CheckBox>(nextGallery, "PaletteAutoTools");
                checkbox.IsChecked = false;
                ClickId(nextGallery, "WorkshopToolSet_-2");
                ClickId(nextGallery, "PaletteApply");
                Require(nextMap.ObjectStyle("pit") == 3 &&
                    nextRail.Children.OfType<Button>().Single(b => b.Tag is 2).Content is TextBlock,
                    "Changing toolbar fallback does not change the map style.");
            }
            finally { next.Close(); }
        });
        Console.WriteLine("PASS German captions, map and tool sets, individual variants, sizing, restore, cancel and reload.");
    }

    private static void WithWorkshop(bool english, Action<MainWindow, string> run)
    {
        var path = Path.Combine(Path.GetTempPath(), "MapperWorkshop-" + Guid.NewGuid(), "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $$"""{"EnglishUi":{{(english ? "true" : "false")}},"Theme":5,"UseDungeonSprites":true}""");
        var window = new MainWindow(path, isolatedProfile: true);
        try { run(window, path); }
        finally
        {
            window.Close();
            File.Delete(path);
            Directory.Delete(Path.GetDirectoryName(path)!);
        }
    }

    private static void ClickId(DependencyObject root, string id) => Click(Find<Button>(root, id));

    private static void TestClassicMarkerFootprint()
    {
        const int area = 400, block = 33;
        string[] categories = ["Hinweis", "Schlüssel", "Offen", "Erledigt", "× Gesperrt", "? Unklar", "! Wichtig"];
        var level = new LevelMap { Level = 1 };
        level.Tiles.Add(block);
        var map = new MapCanvas { Map = level, ShowNotes = false };
        var baseline = PixelSnapshot(map, area, area);
        foreach (var category in categories)
        {
            level.Categories[block] = category;
            foreach (int percent in new[] { 50, 100, 400 })
            {
                map.PreviewMapSymbolSize(percent);
                map.MarkerPreviewSprite = id => DungeonSprites.Tool(id, 5);
                var themed = InkSpan();
                map.MarkerPreviewSprite = null;
                var classic = InkSpan();
                Require(classic > 0 && Math.Abs(classic - themed) <= Math.Max(2, themed * .15),
                    $"{category} at {percent}%: classic ({classic}px) and themed ({themed}px) marker footprints must be comparable.");
            }
        }

        int InkSpan()
        {
            map.InvalidateVisual();
            var pixels = PixelSnapshot(map, area, area);
            int minX = area, minY = area, maxX = -1, maxY = -1;
            for (int y = 0; y < area; y++)
            for (int x = 0; x < area; x++)
            {
                int offset = (y * area + x) * 4;
                if (Math.Abs(baseline[offset] - pixels[offset]) < 8 &&
                    Math.Abs(baseline[offset + 1] - pixels[offset + 1]) < 8 &&
                    Math.Abs(baseline[offset + 2] - pixels[offset + 2]) < 8)
                    continue;
                minX = Math.Min(x, minX);
                minY = Math.Min(y, minY);
                maxX = Math.Max(x, maxX);
                maxY = Math.Max(y, maxY);
            }
            return Math.Max(0, Math.Max(maxX - minX + 1, maxY - minY + 1));
        }
        Console.WriteLine("PASS classic and themed manual marker footprints stay comparable from 50% to 400%.");
    }

    private static void TestAllMarkerPresetFootprints()
    {
        const int area=128;
        var center=new Point(area/2,area/2);
        foreach (int id in Enumerable.Range(0,8))
        {
            var results=new List<double>();
            foreach(int preset in DungeonSprites.ToolPresets)
            {
                var image=DungeonSprites.Tool(id,preset);
                var result=MarkerInkFootprint.Fit(image,center,28.8);
                var visual=new DrawingVisual();
                using(var dc=visual.RenderOpen()) dc.DrawImage(image,result);
                var bitmap=new RenderTargetBitmap(area,area,96,96,PixelFormats.Pbgra32);
                bitmap.Render(visual);
                var pixels=new byte[area*area*4]; bitmap.CopyPixels(pixels,area*4,0);
                int x0=area,y0=area,x1=-1,y1=-1;
                for(int y=0;y<area;y++) for(int x=0;x<area;x++)
                {
                    if(pixels[(y*area+x)*4+3]<64) continue;
                    x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);
                }
                double ink=Math.Max(x1-x0+1,y1-y0+1);
                Require(Math.Abs(ink-28.8)<3 && Math.Abs((x0+x1+1)/2.0-center.X)<2 &&
                    Math.Abs((y0+y1+1)/2.0-center.Y)<2,$"Tool {id}, preset {preset}: actual ink {ink}px must be centered at the intended size.");
                results.Add(ink);
            }
            Console.WriteLine($"PASS marker {id}, {results.Count} preset styles: {results.Min()}–{results.Max()} visible px.");
        }
    }
    private static void TestManualMarkerSize()
    {
        var level = new LevelMap { Level = 1 };
        level.Tiles.UnionWith([33, 34]);
        level.Categories[33] = "Hinweis";
        level.Notes[34] = "A legacy note with no saved category";
        var sprite = DungeonSprites.Tool(1, 5);
        var noteSprite = DungeonSprites.Tool(0, 5);
        var map = new MapCanvas
        {
            Map = level, ShowNotes = false, MarkerPreviewSprite = id => id == 0 ? noteSprite : sprite,
            MarkerPreviewStyle = _ => ("!", Brushes.White)
        };
        var original = SymbolBounds();
        Require(original.Width >= 28.8 && original.NoteWidth >= 28.8, "The placed tool and legacy note render as their respective sprites.");
        map.PreviewMapSymbolSize(400);
        var enlarged = SymbolBounds();
        Require(Math.Abs(enlarged.Width - 4 * original.Width) < .001 && Math.Abs(enlarged.NoteWidth - 4 * original.NoteWidth) < .001,
            "The themed marker and note icon must scale up to 400%.");
        map.PreviewMapSymbolSize(null);
        Require(SymbolBounds() == original, "Cancel must restore sizes for both personal marker kinds.");

        map.SetMarkerPlacement(1);
        var update = typeof(MapCanvas).GetMethod("UpdateMarkerPointer",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        update.Invoke(map, [new Point(150, 100)]);
        var layer = (DrawingVisual)VisualTreeHelper.GetChild(map, VisualTreeHelper.GetChildrenCount(map) - 1);
        double cursorWidth = Leaves(layer.Drawing).OfType<ImageDrawing>().Single().Rect.Width;
        map.PreviewMapSymbolSize(400);
        _ = PixelSnapshot(map, 360, 260);
        Require(Leaves(layer.Drawing).OfType<ImageDrawing>().Single().Rect.Width == cursorWidth * 4,
            "The placement preview must scale with the map markers.");

        (double Width, double NoteWidth) SymbolBounds()
        {
            _ = PixelSnapshot(map, 360, 260);
            var drawings = MapVisualDrawings.Read(map).SelectMany(Leaves).ToArray();
            return (drawings.OfType<ImageDrawing>().Single(d => d.ImageSource == sprite).Rect.Width,
                drawings.OfType<ImageDrawing>().Single(d => d.ImageSource == noteSprite).Rect.Width);
        }
        static IEnumerable<Drawing> Leaves(Drawing drawing) => drawing is DrawingGroup group
            ? group.Children.SelectMany(Leaves) : [drawing];

        Console.WriteLine("PASS symbol scale updates placed markers, personal note icons and placement preview.");
    }

    private static void TestMapSymbolReplacement()
    {
        var stops = Enumerable.Range(0, 71).Select(n => 50 + n * 5).ToArray();
        foreach (int value in Enumerable.Range(-1000, 2001).Concat([int.MinValue, int.MaxValue]))
        {
            int expected = stops.MinBy(stop => Math.Abs((long)value - stop));
            Require(MapSymbolSize.Normalize(value) == expected && MapSymbolSize.Factor(value) == expected / 100.0,
                $"Map symbol size rounding and bounds: {value} should use {expected}%.");
        }
        foreach (int? preset in DungeonSprites.Presets.Select(value => (int?)value).Prepend(null))
            foreach (double span in new[] { 5, 12, 20, 48, 94 })
            {
                double previous = 0;
                foreach (int percent in stops)
                {
                    double current = MapCanvas.DoorSpriteExtent(span, MapSymbolSize.Factor(percent), preset);
                    double limit = span * (preset is 6 or 8 ? .86 : .78);
                    Require(current > previous && current <= limit + .001,
                        $"Door {preset} at span {span} must grow at {percent}% and stay inside its cell.");
                    previous = current;
                }
            }
        foreach (int relief in new[] { 3, 5, 7, 9, 11, 12 })
        {
            double at100 = MapCanvas.DoorSpriteExtent(94,1,relief);
            double at200 = MapCanvas.DoorSpriteExtent(94,2,relief);
            Require(at100 >= 46 && at200 > at100 && at200 < 94*.80 &&
                MapCanvas.DoorSpriteExtent(94,1,1) == 38 && MapCanvas.DoorSpriteExtent(94,1,0) == 38 && MapCanvas.DoorSpriteExtent(94,1,null) == 38,
                "At high zoom, fine relief doors must grow with the tile and leave room for their jamb.");
        }
        const int west = 33, east = 34, south = 65;
        var level = new LevelMap { Level = 1, Grimrock2 = true };
        level.Tiles.UnionWith([west, east, south]);
        var canvas = new MapCanvas { Map = level };
        var baseline = MapDrawings();
        // A projected door always uses the selected leaf; the open state changes its pose.
        const string projectedDoorAsset = "door";
        foreach (var edge in new[] { DungeonEdge.Door, DungeonEdge.DoorOpen })
        {
            foreach (var (from, side, to, reverse) in new[] { (west, 1, east, 3), (west, 2, south, 0) })
            {
                level.SavedEdges[from * 4 + side] = level.SavedEdges[to * 4 + reverse] = edge;
                foreach (int preset in DungeonSprites.Presets)
                {
                    canvas.SetDungeonSpriteStyle(null, new Dictionary<string, int> { ["door"] = preset });
                    var rendered = MapDrawings();
                    Require(rendered.OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object(projectedDoorAsset, preset)) == 1,
                        $"Door {edge}/{preset} must draw one sprite even when both tiles know about the door.");
                    var extra = rendered.OfType<GeometryDrawing>().Skip(baseline.OfType<GeometryDrawing>().Count()).ToArray();
                    Require(extra.Length==0,$"Door {edge}/{preset} must not draw detached side strokes.");
                    double doorwaySpan=(double)typeof(MapCanvas).GetField("size",
                        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(canvas)!;
                    double standardWidth=MapCanvas.DoorSpriteExtent(doorwaySpan,1,preset);
                    canvas.PreviewMapSymbolSize(300);
                    var at300 = RenderedDoorBounds(preset);
                    canvas.PreviewMapSymbolSize(400);
                    var at400 = RenderedDoorBounds(preset);
                    double enlargedWidth=MapCanvas.DoorSpriteExtent(doorwaySpan,canvas.MapSymbolScale,preset);
                    Require(at400.Width > at300.Width && at400.Height > at300.Height && enlargedWidth > standardWidth &&
                        enlargedWidth <= doorwaySpan * (preset is 6 or 8 ? .86 : .78) + .001,
                        "The actual door art still grows near the end of the slider without leaving the tile.");
                    canvas.PreviewMapSymbolSize(null);
                    Require(canvas.MapSymbolScale == 1, "Dropping the temporary preview restores the saved scale.");
                }
                canvas.SetDungeonSpriteStyle(5, new Dictionary<string, int> { ["door"] = MapSymbolPalette.Classic });
                foreach (bool motion in new[] { false, true })
                {
                    canvas.SetFixtureEffects(motion,false);
                    var classic = MapDrawings();
                    Require(classic.OfType<GeometryDrawing>().Count() == baseline.OfType<GeometryDrawing>().Count() + (edge==DungeonEdge.Door ? 2 : 1) &&
                        classic.OfType<ImageDrawing>().Count() == baseline.OfType<ImageDrawing>().Count(),
                        "Classic uses one state-specific panel and no themed image, with or without motion.");
                }
                canvas.SetFixtureEffects(false,false);
                level.SavedEdges.Clear();
            }
        }

        foreach (var (feature, kind, asset) in new[]
        {
            (DungeonTileFeature.StairsUp, "stairs", "stairs-up"), (DungeonTileFeature.StairsDown, "stairs", "stairs-down"),
            (DungeonTileFeature.PressurePlate, "plate", "plate"), (DungeonTileFeature.Pit, "pit", "pit"),
            (DungeonTileFeature.Teleporter, "teleporter", "teleporter"), (DungeonTileFeature.WallOfForce, "forcewall", "forcewall")
        })
        {
            level.SavedFloors[west] = feature;
            CheckOne(kind, asset);
            level.SavedFloors.Clear();
        }
        foreach (var (feature, kind, asset) in new[]
        {
            (DungeonWallFeature.DoorButton, "button", "button"), (DungeonWallFeature.Lever, "lever", "lever-neutral"),
            (DungeonWallFeature.LeverOff, "lever", "lever"), (DungeonWallFeature.LeverOn, "lever", "lever"),
            (DungeonWallFeature.InteractiveObject, "switch", "switch"), (DungeonWallFeature.Keyhole, "keyhole", "keyhole"),
            (DungeonWallFeature.Niche, "niche", "niche"), (DungeonWallFeature.Inscription, "inscription", "inscription"),
            (DungeonWallFeature.DrainGrate, "grate", "grate"), (DungeonWallFeature.StonePortal, "stoneportal", "stoneportal")
        })
        {
            level.SavedWalls[west * 4] = feature;
            // A stateful lever uses the same sprite in two non-overlapping clips:
            // the stationary base and the handle pointing to the reported side.
            CheckOne(kind, asset, feature is DungeonWallFeature.LeverOff or DungeonWallFeature.LeverOn ? 2 : 1);
            level.SavedWalls.Clear();
        }
        foreach (var (marker, kind) in new[] { ("GrimrockChest", "chest"), ("GrimrockCrystal", "crystal") })
        {
            level.Markers[west] = marker;
            CheckOne(kind, kind);
            level.Markers.Clear();
        }

        // A door reported by just one explored tile must not be lost to edge deduplication.
        level.SavedEdges[east * 4 + 3] = DungeonEdge.DoorOpen;
        canvas.SetDungeonSpriteStyle(6);
        Require(MapDrawings().OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object("door", 6)) == 1,
            "An open door reported from just the east tile must render.");
        level.SavedEdges.Clear();

        var underkeep = new LevelMap { Level = 1, Underkeep = true, CustomWidth = 3, CustomHeight = 3 };
        const int center = 4;
        underkeep.Tiles.Add(center);
        underkeep.UnderkeepDoorDirections[center] = DungeonFacing.East;
        canvas.Map = underkeep;
        foreach (var (marker, asset) in new[] { ("UnderkeepDoorOpen", "door"), ("UnderkeepDoorClosed", "door") })
        {
            underkeep.Markers[center] = marker;
            canvas.SetDungeonSpriteStyle(3);
            Require(MapDrawings().OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object(asset, 3)) == 1,
                "Known Underkeep door states must use just one matching icon.");
        }
        underkeep.Markers[center] = "T";
        canvas.SetDungeonSpriteStyle(3);
        Require(!MapDrawings().OfType<ImageDrawing>().Any(d =>
                d.ImageSource == DungeonSprites.Object("door", 3) || d.ImageSource == DungeonSprites.Object("door-open", 3)),
            "A door with unknown state must not acquire an open or closed sprite.");

        void CheckOne(string kind, string asset, int spriteLayers = 1)
        {
            foreach (int preset in DungeonSprites.Presets)
            {
                canvas.SetDungeonSpriteStyle(null, new Dictionary<string, int> { [kind] = preset });
                var rendered = MapDrawings();
                Require(rendered.OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object(asset, preset)) == spriteLayers &&
                    rendered.Length == baseline.Length + spriteLayers,
                    $"{kind}/{asset}/{preset}: expected themed layers and no legacy drawing underneath.");
                var original = rendered.OfType<ImageDrawing>().First(d => d.ImageSource == DungeonSprites.Object(asset, preset));
                var legend = new WrapPanel();
                canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(level));
                var legendPixels = PixelSnapshot(legend, 300, 64);
                canvas.PreviewMapSymbolSize(400);
                var largest = MapDrawings().OfType<ImageDrawing>().First(d => d.ImageSource == DungeonSprites.Object(asset, preset));
                Require(Math.Abs(largest.Rect.Width - original.Rect.Width * 4) < .001, "Map symbol must reach 400%.");
                canvas.PreviewMapSymbolSize(50);
                var resized = MapDrawings().OfType<ImageDrawing>().First(d => d.ImageSource == DungeonSprites.Object(asset, preset));
                Require(Math.Abs(resized.Rect.Width - original.Rect.Width / 2) < .001 && Math.Abs(resized.Rect.X + resized.Rect.Width / 2 - original.Rect.X - original.Rect.Width / 2) < .001,
                    "Map symbol must shrink in place, without changing its orientation.");
                legend.Children.Clear();
                canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(level));
                Require(legendPixels.SequenceEqual(PixelSnapshot(legend, 300, 64)), "Map symbol size must not change its legend entry.");
                canvas.PreviewMapSymbolSize(null);
            }
        }

        Rect RenderedDoorBounds(int preset)
        {
            _ = PixelSnapshot(canvas, 320, 280);
            var art = DungeonSprites.Object(projectedDoorAsset, preset);
            return MapVisualDrawings.Read(canvas).SelectMany(FindArt).Single();

            IEnumerable<Rect> FindArt(Drawing drawing)
            {
                if (drawing is ImageDrawing image && image.ImageSource == art)
                    yield return image.Rect;
                if (drawing is DrawingGroup group)
                    foreach (var box in group.Children.SelectMany(FindArt))
                        yield return group.Transform?.TransformBounds(box) ?? box;
            }
        }

        Drawing[] MapDrawings()
        {
            _ = PixelSnapshot(canvas, 320, 280);
            return MapVisualDrawings.Read(canvas).SelectMany(Flatten).ToArray();
        }
        static IEnumerable<Drawing> Flatten(Drawing drawing)
        {
            if (drawing is DrawingGroup group)
            {
                foreach (var child in group.Children)
                    foreach (var leaf in Flatten(child))
                        yield return leaf;
            }
            else yield return drawing;
        }
        Console.WriteLine("PASS all 16 map symbol kinds render a single selected variant, including shared door edges.");
    }

    private static void TestSpriteFamilies()
    {
        var keys = MapCanvas.MapSymbolKinds.Select(kind => kind.Key == "stairs" ? "stairs-up" : kind.Key)
            .Concat(["lever-neutral", "door-open", "stairs-down"]);
        for (int id = 0; id < 8; id++)
            VerifyFamily(preset => DungeonSprites.Tool(id, preset), $"tool {id}",
                DungeonSprites.ToolPresets.Where(preset => preset != DungeonSprites.BrassNotes));
        foreach (var key in keys)
            VerifyFamily(preset => DungeonSprites.Object(key, preset), key,
                DungeonSprites.Presets.Where(preset => key != "door-open" || preset != DungeonSprites.ChiseledBronze));
        Require(ReferenceEquals(DungeonSprites.Tool(2, 999), DungeonSprites.Tool(2,5)),
            "An unrecognized theme must fall back to limestone.");

        static void VerifyFamily(Func<int, ImageSource> get, string label, IEnumerable<int> presets)
        {
            foreach (int side in new[] { 18, 23 })
            {
                var shapes = new HashSet<string>();
                foreach (int preset in presets)
                {
                    var image = get(preset);
                    Require(image.IsFrozen && ReferenceEquals(image, get(preset)), $"{label}: drawings must be frozen and cached.");
                    var visual = new DrawingVisual();
                    using (var ctx = visual.RenderOpen())
                        ctx.DrawImage(image, new Rect(0, 0, side, side));
                    var render = new RenderTargetBitmap(side,side,96,96,PixelFormats.Pbgra32);
                    render.Render(visual);
                    var pixels = new byte[side * side * 4];
                    render.CopyPixels(pixels, side * 4, 0);
                    var silhouette = new string(pixels.Where((_, i) => i % 4 == 3)
                        .Select(alpha => alpha >= 128 ? '1' : '0').ToArray());
                    Require(silhouette.Count(pixel => pixel == '1') >= side, $"{label}/{preset}: missing render at {side}px.");
                    Require(shapes.Add(silhouette), $"{label}/{preset}: duplicate silhouette at {side}px.");
                }
            }
        }
        Console.WriteLine("PASS cached tool and map shapes render distinctly at 18 and 23 pixels.");
    }

    private static bool Selected(Button button) => AutomationProperties.GetItemStatus(button).Length > 0;
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static T Find<T>(DependencyObject root, string id) where T : UIElement =>
        Walk(root).OfType<T>().Single(x => AutomationProperties.GetAutomationId(x) == id);
    private static IEnumerable<DependencyObject> Walk(DependencyObject root)
    {
        yield return root;
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            foreach (var item in Walk(child))
                yield return item;
    }

    private static byte[] PixelSnapshot(FrameworkElement element, int width, int height)
    {
        element.Measure(new Size(width,height));
        element.Arrange(new Rect(0,0,width,height));
        element.UpdateLayout();
        var target = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        target.Render(element);
        var result = new byte[width * height * 4];
        target.CopyPixels(result,width * 4,0);
        return result;
    }

    private static void Preview(Window gallery, string png)
    {
        var source = (FrameworkElement)gallery.Content;
        int width = 1340, height = 950;
        gallery.Content = null;
        var surface = new Border { Background = gallery.Background, Child = source };
        gallery.Content = surface;
        surface.Measure(new Size(width,height));
        surface.Arrange(new Rect(0,0,width,height));
        surface.UpdateLayout();
        var target = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        target.Render(surface);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(target));
        using var output = File.Create(png);
        encoder.Save(output);
    }

    private static void Require(bool expected, string message)
    {
        if (!expected) throw new InvalidOperationException(message);
    }
}
