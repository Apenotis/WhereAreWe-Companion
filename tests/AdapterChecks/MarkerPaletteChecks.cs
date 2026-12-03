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
                TestMapSymbolReplacement();
                TestManualMarkerSize();
                TestClassicMarkerFootprint();
                TestEditor();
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
        Require(sizeSlider.Value == 100 && sizeSlider.Minimum == 50 && sizeSlider.Maximum == 400 &&
            sizeText.Text == "100 %", "Existing settings default to 100%, with a range through 400%.");
        var demoButton = (Button)first.FindName("DemoButton");
        Click(demoButton);
        Require(map.Visibility == Visibility.Visible, "Live size test must display a real map.");
        var beforePreview = PixelSnapshot(map, 340, 280);
        string beforeSettings = File.ReadAllText(path);
        sizeSlider.Value = 135;
        Require(map.MapSymbolScale == 1.35 && sizeText.Text == "135 %", "An intermediate slider position must immediately preview.");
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
        Click(keyAuto);
        Click(blockedClassic);
        var mapStyle = Find<ComboBox>(gallery, "PaletteMapStyle");
        ChooseMapStyle(mapStyle, 1);
        Require(map.ObjectStyle("pit") == 1 && map.DungeonSpritePreset == 5,
            "The default map style previews without changing the saved preset.");
        var preChoiceMap = PixelSnapshot(map, 720, 440);
        var preChoiceLegend = PixelSnapshot(mainLegend, 710, 160);
        var silverPit = Find<Button>(gallery, "MapObject_pit_3");
        var classicDoor = Find<Button>(gallery, "MapObject_door_-1");
        Click(silverPit);
        Require(map.ObjectStyle("pit") == 3 && !preChoiceMap.SequenceEqual(PixelSnapshot(map, 720, 440)) &&
            !preChoiceLegend.SequenceEqual(PixelSnapshot(mainLegend, 710, 160)), "A variant must immediately redraw the actual demo map and legend.");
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
            Preview(gallery, png);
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
        Require(map.DungeonSpritePreset == 1, "Fixed map style must survive a preset change.");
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
        secondPicker.SelectedIndex = 2;
        Require(secondMap.DungeonSpritePreset == 3 && secondMap.ObjectStyle("door") == 3 && secondMap.ObjectStyle("plate") == 6,
            "Reset objects must follow the base preset without discarding other overrides.");
        SourceIs(note, DungeonSprites.Tool(0, 3), "Automatic map style cannot change fixed toolbar style");
        second.Close();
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

    private static void TestManualMarkerSize()
    {
        var level = new LevelMap { Level = 1 };
        level.Tiles.UnionWith([33, 34]);
        level.Categories[33] = "Hinweis";
        level.Notes[34] = "A numbered personal note";
        var sprite = DungeonSprites.Tool(1, 5);
        var map = new MapCanvas
        {
            Map = level, ShowNotes = false, MarkerPreviewSprite = _ => sprite,
            MarkerPreviewStyle = _ => ("!", Brushes.White)
        };
        var original = SymbolBounds();
        Require(original.Width == 25 && original.NoteRadius == 9.5, "Fixture must render a placed tool and a numbered note.");
        map.PreviewMapSymbolSize(400);
        var enlarged = SymbolBounds();
        Require(enlarged.Width == 4 * original.Width && enlarged.NoteRadius == 4 * original.NoteRadius,
            "Thematic placed marker and own note badge must scale up to 400%.");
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

        (double Width, double NoteRadius) SymbolBounds()
        {
            _ = PixelSnapshot(map, 360, 260);
            var drawings = MapVisualDrawings.Read(map).SelectMany(Leaves).ToArray();
            return (drawings.OfType<ImageDrawing>().Single(d => d.ImageSource == sprite).Rect.Width,
                drawings.OfType<GeometryDrawing>().Select(d => d.Geometry).OfType<EllipseGeometry>().Single().RadiusX);
        }
        static IEnumerable<Drawing> Leaves(Drawing drawing) => drawing is DrawingGroup group
            ? group.Children.SelectMany(Leaves) : [drawing];

        Console.WriteLine("PASS symbol scale updates placed markers, personal note badges and placement preview.");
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
        const int west = 33, east = 34, south = 65;
        var level = new LevelMap { Level = 1, Grimrock2 = true };
        level.Tiles.UnionWith([west, east, south]);
        var canvas = new MapCanvas { Map = level };
        var baseline = MapDrawings();
        foreach (var (edge, asset) in new[] { (DungeonEdge.Door, "door"), (DungeonEdge.DoorOpen, "door-open") })
        {
            foreach (var (from, side, to, reverse) in new[] { (west, 1, east, 3), (west, 2, south, 0) })
            {
                level.SavedEdges[from * 4 + side] = level.SavedEdges[to * 4 + reverse] = edge;
                foreach (int preset in DungeonSprites.Presets)
                {
                    canvas.SetDungeonSpriteStyle(null, new Dictionary<string, int> { ["door"] = preset });
                    var rendered = MapDrawings();
                    Require(rendered.OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object(asset, preset)) == 1,
                        $"Door {edge}/{preset} must draw one sprite even when both tiles know about the door.");
                    var extra = rendered.OfType<GeometryDrawing>().Skip(baseline.OfType<GeometryDrawing>().Count()).ToArray();
                    Require(extra.Length == 2 && extra.All(d => d.Geometry is LineGeometry),
                        $"Door {edge}/{preset} must draw wall flanks but no classic door panel.");
                    double standardWidth = rendered.OfType<ImageDrawing>().Single(d => d.ImageSource == DungeonSprites.Object(asset, preset)).Rect.Width;
                    canvas.PreviewMapSymbolSize(400);
                    double enlargedWidth = MapDrawings().OfType<ImageDrawing>().Single(d => d.ImageSource == DungeonSprites.Object(asset, preset)).Rect.Width;
                    Require(Math.Abs(enlargedWidth - standardWidth * 4) < .001, "Map door must reach 400% without zooming the walls.");
                    canvas.PreviewMapSymbolSize(null);
                    Require(canvas.MapSymbolScale == 1, "Dropping the temporary preview restores the saved scale.");
                    Require(extra.Cast<GeometryDrawing>().Select(d => (LineGeometry)d.Geometry)
                        .All(line => side == 1 ? line.StartPoint.X == line.EndPoint.X : line.StartPoint.Y == line.EndPoint.Y),
                        "Wall flanks preserve door orientation.");
                }
                canvas.SetDungeonSpriteStyle(5, new Dictionary<string, int> { ["door"] = MapSymbolPalette.Classic });
                var classic = MapDrawings();
                Require(classic.OfType<GeometryDrawing>().Count() == baseline.OfType<GeometryDrawing>().Count() + 3 &&
                    classic.OfType<ImageDrawing>().Count() == baseline.OfType<ImageDrawing>().Count(),
                    "Classic uses one state-specific panel and no themed image.");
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
            CheckOne(kind, asset);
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
        Require(MapDrawings().OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object("door-open", 6)) == 1,
            "An open door reported from just the east tile must render.");
        level.SavedEdges.Clear();

        var underkeep = new LevelMap { Level = 1, Underkeep = true, CustomWidth = 3, CustomHeight = 3 };
        const int center = 4;
        underkeep.Tiles.Add(center);
        underkeep.UnderkeepDoorDirections[center] = DungeonFacing.East;
        canvas.Map = underkeep;
        foreach (var (marker, asset) in new[] { ("UnderkeepDoorOpen", "door-open"), ("UnderkeepDoorClosed", "door") })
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

        void CheckOne(string kind, string asset)
        {
            foreach (int preset in DungeonSprites.Presets)
            {
                canvas.SetDungeonSpriteStyle(null, new Dictionary<string, int> { [kind] = preset });
                var rendered = MapDrawings();
                Require(rendered.OfType<ImageDrawing>().Count(d => d.ImageSource == DungeonSprites.Object(asset, preset)) == 1 &&
                    rendered.Length == baseline.Length + 1,
                    $"{kind}/{asset}/{preset}: exactly one themed glyph and no legacy drawing underneath.");
                var original = rendered.OfType<ImageDrawing>().Single(d => d.ImageSource == DungeonSprites.Object(asset, preset));
                var legend = new WrapPanel();
                canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(level));
                var legendPixels = PixelSnapshot(legend, 300, 64);
                canvas.PreviewMapSymbolSize(400);
                var largest = MapDrawings().OfType<ImageDrawing>().Single(d => d.ImageSource == DungeonSprites.Object(asset, preset));
                Require(Math.Abs(largest.Rect.Width - original.Rect.Width * 4) < .001, "Map symbol must reach 400%.");
                canvas.PreviewMapSymbolSize(50);
                var resized = MapDrawings().OfType<ImageDrawing>().Single(d => d.ImageSource == DungeonSprites.Object(asset, preset));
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
        int width = 686, height = 1220;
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
