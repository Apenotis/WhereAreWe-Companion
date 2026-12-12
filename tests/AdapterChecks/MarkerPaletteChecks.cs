#nullable enable
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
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
        var path = Path.Combine(Path.GetTempPath(), "MapperStableWorkshop-" + Guid.NewGuid(), "settings.json");
        var window = new MainWindow(path,isolatedProfile:true);
        try
        {
            var gallery = window.CreateSpriteGallery();
            var content = (FrameworkElement)gallery.Content;
            var outer = Find<ScrollViewer>(gallery,"PaletteScroll");
            var inner = Find<ScrollViewer>(gallery,"PaletteMapSymbolScroll");
            var body = Find<Grid>(gallery,"WorkshopPaletteBody");
            var objectTable = Find<Grid>(gallery,"WorkshopMapChoices");
            // Heights bracketing the table and scrollbar transition; widths
            // also cover scaled full-HD and wide/maximized Windows layouts.
            foreach (int width in new[] { 1050, 1490, 1615, 1680 })
            {
                double bodyWidth=0, scale=0;
                foreach (int height in new[] { 1380, 860, 950, 1040, 1220, 1380 })
                {
                    content.Measure(new Size(width,height));
                    content.Arrange(new Rect(0,0,width,height));
                    for (int pass=0; pass<6; pass++) content.UpdateLayout();
                    double now=((ScaleTransform)objectTable.LayoutTransform).ScaleX;
                    if (bodyWidth==0) (bodyWidth,scale)=(body.ActualWidth,now);
                    Require(bodyWidth>0 && Math.Abs(bodyWidth-body.ActualWidth)<.1 && Math.Abs(scale-now)<.0001,
                        $"Toggling vertical overflow at {width}x{height} must not move or rescale either palette.");
                    Require(outer.ViewportWidth+.1>=body.ActualWidth+body.Margin.Left+body.Margin.Right,
                        "The entire table must fit beside the reserved scrollbar gutter.");
                    if(width>=1490)
                        Require(inner.ScrollableWidth<=1,"There should be no horizontal scrollbar in a wide workshop.");
                }
            }
            Console.WriteLine("PASS workshop table dimensions stay fixed when the vertical scrollbar appears.");
        }
        finally { window.Close(); }
    }

    private static void TestEditor()
    {
        var path = Path.Combine(Path.GetTempPath(), "WhereAreWe-Palette-Test-" + Guid.NewGuid(), "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{"EnglishUi":false,"Theme":5,"UseDungeonSprites":true}""");
        var first = new MainWindow(path);
        if (Environment.GetEnvironmentVariable("MAPPER_MONITOR_CHECK") == "1")
            MonitorPaletteChecks.Run(first);
        var map = (MapCanvas)first.FindName("Overview");
        var rail = (StackPanel)first.FindName("MarkerToolList");
        Button RailButton(int id) => rail.Children.OfType<Button>().Single(b => b.Tag is int marker && marker == id);
        var gallery = first.CreateSpriteGallery();
        var sizeSlider = Find<Slider>(gallery, "PaletteMapSymbolSize");
        var sizeText = Find<TextBlock>(gallery, "PaletteMapSymbolSizeValue");
        var sample = Find<MapCanvas>(gallery, "PaletteSampleMap");
        var sampleCaption = Find<TextBlock>(gallery, "PaletteSampleCaption");
        Require(sample.Map is { Tiles.Count: 24, Notes.Count: 8 } && sample.Map.Edge(0, 1) == DungeonEdge.Door &&
            sample.Map.SavedWalls.Count == 9 && sample.Map.SavedFloors.Count == 5 && sample.Map.Markers.Count == 1 && !sample.ShowNotes &&
            sampleCaption.Text.Contains("Tür"), "The workshop shows every fixture and marker in its folded corridor.");
        var wideSample = MainWindow.WorkshopSampleMap(16, _ => true);
        Require(wideSample.Tiles.Count == 32 && wideSample.Notes.Count == 8 &&
            wideSample.SavedWalls.Count == 9 && wideSample.SavedFloors.Count == 5 && wideSample.Markers.Count == 1,
            "The wide test corridor keeps all fixture and marker categories visible.");

        Require(sizeSlider.Value == 100 && sizeSlider.Minimum == 50 && sizeSlider.Maximum == 400 &&
            sizeText.Text == "100 %", "Existing settings default to 100%, with a range through 400%.");
        var demoButton = (Button)first.FindName("DemoButton");
        Click(demoButton);
        Require(map.Visibility == Visibility.Visible, "Live size test must display a real map.");
        var beforePreview = PixelSnapshot(map, 340, 280);
        string beforeSettings = File.ReadAllText(path);
        sizeSlider.Value = 135;
        Require(map.MapSymbolScale == 1.35 && sample.MapSymbolScale == 1.35 && sizeText.Text == "135 %", "An intermediate slider position must immediately preview.");
        var toolRail = (FrameworkElement)first.FindName("MarkerToolsRail");
        foreach (int percent in new[] { 50, 100, 400 })
        {
            sizeSlider.Value = percent;
            Require(toolRail.Width == 43 && RailButton(0) is { Width: 33, Height: 32, Content: Image { Width: 23, Height: 23 } },
                $"Map symbol size {percent}% must not resize the right toolbar, button, or tool icon.");
        }
        Require(map.MapSymbolScale == 4 && sizeText.Text == "400 %" &&
            !beforePreview.SequenceEqual(PixelSnapshot(map, 340, 280)) && File.ReadAllText(path) == beforeSettings,
            "The live map must repaint before Apply without writing preferences.");
        var mainLegend = (WrapPanel)first.FindName("Legend");
        var noteAuto = Cell(gallery, 0, MarkerPalette.FollowMap);
        var noteSilver = Cell(gallery, 0, 3);
        var keyAuto = Cell(gallery, 2, MarkerPalette.FollowMap);
        var blockedClassic = Cell(gallery, 5, MarkerPalette.Classic);
        Require(Selected(noteAuto) && Selected(keyAuto), "Missing legacy preferences must keep all tools.");
        Click(noteSilver);
        Require(ReferenceEquals(sample.MarkerPreviewSprite?.Invoke(0), DungeonSprites.Tool(0, 3)),
            "Test corridor must use the selected tool's current sprite.");
        int keyTile = sample.Map!.Categories.Single(p => MainWindow.MarkerCategoryId(p.Value) == 2).Key;
        Click(keyAuto);
        Require(sample.Map!.Notes.Count == 7 && !sample.Map.Notes.ContainsKey(keyTile)
            && sample.Map.Edge(0, 1) == DungeonEdge.Door && sampleCaption.Text.Contains("ausgeblendet"),
            "A deselected tool must leave its own slot empty without removing the other markers or fixtures.");
        Click(blockedClassic);
        var mapStyle = Find<ComboBox>(gallery, "PaletteMapStyle");
        ChooseMapStyle(mapStyle, 1);
        Require(map.ObjectStyle("pit") == 1 && map.DungeonSpritePreset == 5,
            "The default map style previews without changing the saved preset.");
        var sandstoneColumn = Find<Button>(gallery,"MapObjectColumn_6");
        Click(sandstoneColumn);
        Require(Selected(sandstoneColumn) && MapCanvas.MapSymbolKinds.All(o => map.ObjectStyle(o.Key) == 6) &&
            SourceStillUnchanged(), "Clicking a column header must preview every map icon without saving or changing tools.");
        var beforeObject=PixelSnapshot(sample, 510, 175);
        var originalSamples = sample.Map!;
        int pitTile = originalSamples.SavedFloors.Single(p => p.Value == DungeonTileFeature.Pit).Key;
        Click(Find<Button>(gallery,"MapObject_pit_3"));
        Require(sample.Map!.Floor(pitTile) == DungeonTileFeature.Pit && sample.ObjectStyle("pit") == 3 &&
            sample.Map.Tiles.SetEquals(originalSamples.Tiles) && sample.Map.SavedWalls.SequenceEqual(originalSamples.SavedWalls) &&
            sample.Map.SavedFloors.SequenceEqual(originalSamples.SavedFloors) && sample.Map.Notes.SequenceEqual(originalSamples.Notes) &&
            MapCanvas.MapSymbolKinds.Where(o => o.Key != "pit").All(o => sample.ObjectStyle(o.Key) == 6) &&
            !beforeObject.SequenceEqual(PixelSnapshot(sample, 510, 175)) && File.ReadAllText(path) == beforeSettings,
            "An individual variant must visibly redraw its fixed slot without changing other choices or saving.");
        Require(!Selected(sandstoneColumn) && map.ObjectStyle("pit") == 3 && map.ObjectStyle("door") == 6,
            "An individual icon can still override the whole-column choice.");
        Click(Find<Button>(gallery,"MapObjectColumn_-2"));
        Require(map.ObjectStyle("pit") == 1 && map.ObjectStyle("door") == 1,
            "The Default header must clear all per-icon overrides.");
        bool SourceStillUnchanged() => File.ReadAllText(path) == beforeSettings &&
            Selected(noteSilver) && !Selected(keyAuto) && Selected(blockedClassic);
        var preChoiceMap = PixelSnapshot(map, 720, 440);
        // The scroll viewport need not expose the pit row. Snapshot the real
        // rendered glyph directly rather than compare potentially clipped rows.
        FrameworkElement LegendPitGlyph() => (FrameworkElement)mainLegend.Children.OfType<StackPanel>()
            .Single(e => e.Children.OfType<TextBlock>().Any(label => label.Text == "Fallgrube")).Children[0];
        var preChoiceLegend = PixelSnapshot(LegendPitGlyph(), 36, 36);
        var silverPit = Find<Button>(gallery, "MapObject_pit_3");
        var classicDoor = Find<Button>(gallery, "MapObject_door_-1");
        Click(silverPit);
        Require(map.ObjectStyle("pit") == 3, "The selected variant must be active on the demo map.");
        Require(!preChoiceMap.SequenceEqual(PixelSnapshot(map, 720, 440)), "A variant must immediately redraw the actual demo map.");
        Require(!preChoiceLegend.SequenceEqual(PixelSnapshot(LegendPitGlyph(), 36, 36)), "A variant must immediately redraw the actual legend glyph.");
        Click(silverPit);
        Click(classicDoor);
        Click(Find<Button>(gallery, "MapObject_plate_6"));
        Require(Selected(silverPit) && Selected(classicDoor), "Per-object selection must stay on when clicked twice.");
        Require(map.ObjectStyle("pit") == 3 && map.ObjectStyle("door") == null && map.ObjectStyle("plate") == 6 &&
            File.ReadAllText(path) == beforeSettings, "Fixed and classic choices preview together without writing preferences.");
        Require(!Selected(noteAuto) && Selected(noteSilver) && !Selected(keyAuto) && Selected(blockedClassic),
            "Only the clicked style per column is highlighted, and a second click deselects.");
        Require(RailButton(2).Visibility == Visibility.Collapsed, "Tool selection should preview in the actual rail.");
        SourceIs(RailButton(0), DungeonSprites.Tool(0, 3), "Note rail live preview before Apply");
        if (Environment.GetEnvironmentVariable("MAPPER_PALETTE_PREVIEW") is { Length: > 0 } png)
        {
            double previousSize = sizeSlider.Value;
            sizeSlider.Value = 125;
            Preview(gallery, png);
            sizeSlider.Value = previousSize;
        }
        Click(Find<Button>(gallery, "PaletteApply"));
        Require(map.MapSymbolScale == 4, "Apply must retain the previewed map symbol size.");
        Require(RailButton(2).Visibility == Visibility.Collapsed, "Hidden tool must collapse after Apply.");
        Require(RailButton(5).Content is TextBlock, "Classic style must use the classic glyph.");
        SourceIs(RailButton(0), DungeonSprites.Tool(0, 3), "Note rail style");
        Require(ReferenceEquals(map.MarkerPreviewSprite?.Invoke(0), DungeonSprites.Tool(0, 3)), "Cursor must match note rail style.");
        Require(map.MarkerPreviewSprite?.Invoke(5) == null, "Classic cursor must not use a themed sprite.");
        Click(demoButton);
        var picker = (ComboBox)first.FindName("PalettePicker");
        picker.SelectedIndex = 4;
        SourceIs(RailButton(0), DungeonSprites.Tool(0, 3), "Fixed note style after preset change");
        SourceIs(RailButton(1), DungeonSprites.Tool(1, 6), "Automatic hint style after preset change");
        Require(RailButton(2).Visibility == Visibility.Collapsed, "Preset must not make a hidden tool visible.");
        Require(map.DungeonSpritePreset == 6 && MapCanvas.MapSymbolKinds.All(o => map.ObjectStyle(o.Key) == 6),
            "Selecting a stock preset must load its own full family even with fixed overrides.");
        var refreshToolsOnly = first.CreateSpriteGallery();
        Click(Find<Button>(refreshToolsOnly, "PaletteApply"));
        var restoreObjects = first.CreateSpriteGallery();
        Click(Find<Button>(restoreObjects, "PaletteRestoreMapIcons"));
        Click(Find<Button>(restoreObjects, "PaletteApply"));
        Require(map.DungeonSpritePreset == 1, "The previous separate map design must be restorable.");
        Require(map.ObjectStyle("pit") == 3 && map.ObjectStyle("plate") == 6 &&
            map.ObjectStyle("door") == null && map.ObjectStyle("lever") == 1, "Each map object needs its own resolved style.");
        Require(ReferenceEquals(map.ConfiguredObjectSprite("pit", "pit"), DungeonSprites.Object("pit", 3)),
            "The renderer must use the exact frozen symbol for the chosen variant.");
        var observed = new LevelMap { Level = 1 };
        observed.Tiles.UnionWith([33,34]);
        observed.Categories[33] = "Schlüssel";
        observed.Notes[34] = "manual text";
        var legend = new WrapPanel();
        map.PopulateLegend(legend, MapCanvas.ObservedSymbols(observed));
        Require(!Captions(legend).Any(), "Manual notes and categories must not add anything to the legend.");
        observed.SavedFloors[33] = DungeonTileFeature.Pit;
        map.PopulateLegend(legend, MapCanvas.ObservedSymbols(observed));
        Require(Captions(legend).SequenceEqual(new[] { "Fallgrube" }), "The detected pit must remain in the legend.");
        var mapPreview = new MapCanvas { Map = observed };
        mapPreview.SetDungeonSpriteStyle(1, new Dictionary<string,int> { ["pit"] = 3 });
        var themedMap = PixelSnapshot(mapPreview, 300, 240);
        var themedLegend = PixelSnapshot(legend, 150, 40);
        mapPreview.SetDungeonSpriteStyle(1, new Dictionary<string,int> { ["pit"] = 6 });
        var otherMap = PixelSnapshot(mapPreview, 300, 240);
        var otherLegend = new WrapPanel();
        mapPreview.PopulateLegend(otherLegend, MapCanvas.ObservedSymbols(observed));
        Require(!themedMap.SequenceEqual(otherMap) && !themedLegend.SequenceEqual(PixelSnapshot(otherLegend, 150, 40)),
            "Changing a pit variant must visibly change both the map and its legend glyph.");
        var draft = first.CreateSpriteGallery();
        Find<Slider>(draft, "PaletteMapSymbolSize").Value = 65;
        Require(map.MapSymbolScale == .65 && RailButton(5).Content is TextBlock { FontSize: 21 },
            "A new size draft must preview on the map without scaling a Classic toolbar glyph.");
        Click(Find<Button>(draft, "PaletteReset"));
        Click(Find<Button>(draft, "MapObject_pit_0"));
        ChooseMapStyle(Find<ComboBox>(draft, "PaletteMapStyle"), MarkerPalette.Classic);
        Require(map.ObjectStyle("pit") == 0 && map.ObjectStyle("lever") == null && RailButton(2).Visibility == Visibility.Visible,
            "Tool reset, explicit map variant and classic default must all preview.");
        draft.Close();
        Require(RailButton(2).Visibility == Visibility.Collapsed && RailButton(0).Content is Image { Width: 23 } &&
            map.ObjectStyle("pit") == 3 && map.ObjectStyle("lever") == 1,
            "Closing the draft restores the toolbar size and both sets of variants.");
        using (var json = JsonDocument.Parse(File.ReadAllText(path)))
        {
            Require(json.RootElement.GetProperty("MapSymbolSizePercent").GetInt32() == 400 && map.MapSymbolScale == 4,
                "Canceling must keep the applied map symbol size on disk and on the map.");
            Require(json.RootElement.GetProperty("MapObjectStyles").GetProperty("pit").GetInt32() == 3,
                "Canceling a map object draft must retain the saved value.");
            var styles = json.RootElement.GetProperty("MarkerToolStyles");
            Require(styles.GetProperty("0").GetInt32() == 3 && styles.GetProperty("2").ValueKind == JsonValueKind.Null,
                "Fixed style and explicitly hidden must be persisted.");
        }
        first.Close();
        var second = new MainWindow(path);
        var reloaded = second.CreateSpriteGallery();
        Require(Find<Slider>(reloaded, "PaletteMapSymbolSize").Value == 400, "400% map symbol size must survive restart.");
        Require(Selected(Cell(reloaded,0,3)) && !Selected(Cell(reloaded,2,MarkerPalette.FollowMap)),
            "A new window must restore fixed and hidden selections.");
        Require(((MapCanvas)second.FindName("Overview")).DungeonSpritePreset == 1,
            "Map icon style must persist across restart.");
        Require(Selected(Find<Button>(reloaded, "MapObject_pit_3")), "Per-object selection must restore after restart.");
        ChooseMapStyle(Find<ComboBox>(reloaded, "PaletteMapStyle"), MarkerPalette.Classic);
        Click(Find<Button>(reloaded, "PaletteApply"));
        var reloadedRail = (StackPanel)second.FindName("MarkerToolList");
        var note = reloadedRail.Children.OfType<Button>().Single(b => b.Tag is 0);
        SourceIs(note, DungeonSprites.Tool(0, 3), "Fixed toolbar style with map icons off");
        Require(note.Content is Image { Width: 23, Height: 23 } &&
            ((FrameworkElement)second.FindName("MarkerToolsRail")).Width == 43,
            "A saved 400% map setting must not resize the toolbar on restart.");
        var secondMap = (MapCanvas)second.FindName("Overview");
        Require(secondMap.ObjectStyle("lever") == null && secondMap.ObjectStyle("pit") == 3,
            "Classic default must not discard explicit map overrides.");
        var autoGallery = second.CreateSpriteGallery();
        Click(Find<Button>(autoGallery, "MapObject_door_-2"));
        ChooseMapStyle(Find<ComboBox>(autoGallery, "PaletteMapStyle"), MarkerPalette.FollowMap);
        Click(Find<Button>(autoGallery,"PaletteApply"));
        var secondPicker = (ComboBox)second.FindName("PalettePicker");
        secondPicker.SelectedIndex = 5;
        Require(secondMap.DungeonSpritePreset == 7 &&
            ReferenceEquals(secondMap.ConfiguredObjectSprite("door","door"), DungeonSprites.Object("door",7)) &&
            secondMap.ObjectStyle("pit") == 7,
            "Silver Relief must select its own symbol family even after manual overrides.");
        secondPicker.SelectedIndex = 2;
        Require(MapCanvas.MapSymbolKinds.All(o => secondMap.ObjectStyle(o.Key) == 3),
            "A stock preset must load its own full family.");
        SourceIs(note, DungeonSprites.Tool(0, 3), "Automatic map style cannot change fixed toolbar style");
        secondPicker.SelectedIndex = 6;
        second.Close();
        var third = new MainWindow(path);
        var thirdMap = (MapCanvas)third.FindName("Overview");
        Require(MapCanvas.MapSymbolKinds.All(o => thirdMap.ObjectStyle(o.Key) == 8),
            "Reopening must keep the last selected preset and its whole icon family.");
        var restored = third.CreateSpriteGallery();
        Click(Find<Button>(restored, "PaletteRestoreMapIcons"));
        Click(Find<Button>(restored, "PaletteApply"));
        Require(thirdMap.ObjectStyle("plate") == 6 && thirdMap.ObjectStyle("pit") == 3,
            "Switching several presets and restarting must preserve the separate manual choice.");
        var clear = third.CreateSpriteGallery();
        Click(Find<Button>(clear, "MapObjectColumn_-2"));
        Click(Find<Button>(clear, "PaletteApply"));
        using (var json = JsonDocument.Parse(File.ReadAllText(path)))
            Require(json.RootElement.GetProperty("MapObjectStyles").ValueKind == JsonValueKind.Null,
                "Applying Standard must clear every saved per-kind override.");
        var brass = third.CreateSpriteGallery();
        var thirdRail = (StackPanel)third.FindName("MarkerToolList");
        var thirdRailOuter = (StackPanel)third.FindName("MarkerToolsRail");
        double initialScale = thirdMap.MapSymbolScale;
        int? initialMapStyle = thirdMap.DungeonSpritePreset;
        Require(third.Background is ImageBrush { TileMode: TileMode.FlipXY },
            "The main app frame must use the original dark blue texture.");
        Click(Find<Button>(brass, "PaletteToolsBrass"));
        AssertBrass(thirdRail, thirdRailOuter);
        Require(thirdMap.MapSymbolScale == initialScale && thirdMap.DungeonSpritePreset == initialMapStyle,
            "The wider notes rail must not change the actual map icon styles or size.");
        brass.Close();
        Require(thirdRailOuter.Width == 43, "Cancel must restore the original size of the notes rail.");
        var committedBrass = third.CreateSpriteGallery();
        Click(Find<Button>(committedBrass, "PaletteToolsBrass"));
        Click(Find<Button>(committedBrass, "PaletteApply"));
        third.Close();
        var fourth = new MainWindow(path);
        var fourthRail = (StackPanel)fourth.FindName("MarkerToolList");
        var fourthShell = (StackPanel)fourth.FindName("MarkerToolsRail");
        AssertBrass(fourthRail, fourthShell);
        ((ComboBox)fourth.FindName("PalettePicker")).SelectedIndex = 7;
        AssertBrass(fourthRail, fourthShell);
        var fixedChoice = fourth.CreateSpriteGallery();
        Click(Find<Button>(fixedChoice,"MapObject_door_3"));
        Click(Find<Button>(fixedChoice,"PaletteApply"));
        var fourthMap = (MapCanvas)fourth.FindName("Overview");
        Require(fourthMap.ObjectStyle("door") == 3, "The manual door selection must be active.");
        ((ComboBox)fourth.FindName("PalettePicker")).SelectedIndex = 8;
        Require(MapCanvas.MapSymbolKinds.All(o => fourthMap.ObjectStyle(o.Key) == 11) &&
            fourthMap.UsesChalkFloor && fourthMap.UsesChalkWalls, "Meisselrelief must activate all its own art.");
        AssertBrass(fourthRail, fourthShell);
        var savedChoice = fourth.CreateSpriteGallery();
        Click(Find<Button>(savedChoice,"PaletteRestoreMapIcons"));
        Click(Find<Button>(savedChoice,"PaletteApply"));
        Require(fourthMap.ObjectStyle("door") == 3, "Preset must preserve the previous map choice for restoration.");
        AssertBrass(fourthRail, fourthShell);
        ((ComboBox)fourth.FindName("PalettePicker")).SelectedIndex = 7;
        if (Environment.GetEnvironmentVariable("MAPPER_BRASS_PREVIEW") is { Length: > 0 } previewPath)
        {
            var demoSettings = fourth.CreateSpriteGallery();
            Find<Slider>(demoSettings, "PaletteMapSymbolSize").Value = 100;
            Click(Find<Button>(demoSettings, "PaletteApply"));
            Click((Button)fourth.FindName("DemoButton"));
            var root = (FrameworkElement)fourth.Content;
            var surface = new Grid { Background = fourth.Background };
            surface.Resources[typeof(Button)] = fourth.Resources[typeof(Button)];
            surface.Resources["MapperChromeBrush"] = fourth.Background;
            System.Windows.Documents.TextElement.SetForeground(surface, fourth.Foreground);
            System.Windows.Documents.TextElement.SetFontFamily(surface, fourth.FontFamily);
            System.Windows.Documents.TextElement.SetFontSize(surface, fourth.FontSize);
            fourth.Content = null;
            surface.Children.Add(root);
            _ = PixelSnapshot(surface, 1080, 770);
            var shot = new RenderTargetBitmap(1080,770,96,96,PixelFormats.Pbgra32);
            shot.Render(surface);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(shot));
            using var brassPng = File.Create(previewPath);
            encoder.Save(brassPng);
        }
        fourth.Close();
        Console.WriteLine("PASS eight source-art Brass relief tools, larger notes rail, cancel, restart and separate map icons.");

        static void AssertBrass(StackPanel rail, StackPanel shell)
        {
            Require(shell.Width == 55, "Brass must use the wider notes rail.");
            foreach (var b in rail.Children.OfType<Button>().Where(b => b.Tag is int))
                Require(b is { Width: 45, Height: 42, Content: Image { Width: 34, Height: 34, Source: BitmapSource art } } &&
                        art.IsFrozen && ReferenceEquals(art, DungeonSprites.Tool((int)b.Tag, DungeonSprites.BrassNotes)),
                    "Each brass toolbar button must display its matching source bitmap without distortion.");
        }
        File.Delete(path);
        Directory.Delete(Path.GetDirectoryName(path)!);
    }

    private static void ChooseMapStyle(ComboBox selector, int style) =>
        selector.SelectedItem = selector.Items.OfType<ComboBoxItem>().Single(item => item.Tag is int value && value == style);

    private static IEnumerable<string> Captions(WrapPanel panel) =>
        panel.Children.OfType<StackPanel>().SelectMany(stack => stack.Children.OfType<TextBlock>()).Select(label => label.Text);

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
                    canvas.PreviewMapSymbolSize(400);
                    double enlargedWidth=MapCanvas.DoorSpriteExtent(doorwaySpan,canvas.MapSymbolScale,preset);
                    Require(enlargedWidth>standardWidth && enlargedWidth<=doorwaySpan*(preset is 6 or 8 ? .86 : .78)+.001,
                        "Door art grows with the size option but does not leave the tile.");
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
            VerifyFamily(preset => DungeonSprites.Tool(id, preset), $"tool {id}");
        foreach (var key in keys)
            VerifyFamily(preset => DungeonSprites.Object(key, preset), key);
        Require(ReferenceEquals(DungeonSprites.Tool(2, 999), DungeonSprites.Tool(2,5)),
            "An unrecognized theme must fall back to limestone.");

        static void VerifyFamily(Func<int, ImageSource> get, string label)
        {
            foreach (int side in new[] { 18, 23 })
            {
                var shapes = new HashSet<string>();
                foreach (int preset in DungeonSprites.Presets)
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

    private static void SourceIs(Button button, ImageSource expected, string message) =>
        Require(button.Content is Image image && ReferenceEquals(image.Source, expected), message);

    private static Button Cell(Window gallery, int tool, int style) => Find<Button>(gallery, $"PaletteStyle_{tool}_{style}");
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
