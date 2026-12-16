#nullable enable
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;
using WhereAreWe.EyeOfTheBeholder;

internal static class ParchmentDesignChecks
{
    internal static void Run(string output, bool verifyOptions)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            MainWindow? window = null;
            try
            {
                var prefs = Path.Combine(Path.GetTempPath(), "wa-parchment-check-" + Guid.NewGuid().ToString("N"), "settings.json");
                window = new MainWindow(prefs);
                T Find<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
                var canvas = Find<MapCanvas>("Overview");
                var demo = Find<Button>("DemoButton");
                var presets = Find<ComboBox>("PalettePicker");
                var language = Find<ComboBox>("UiLanguagePicker");
                language.SelectedIndex = 0;
                demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                presets.SelectedIndex = 0;
                // Startup retains the user's icon preferences; explicitly apply the built-in
                // preset so both dark renders use the same icon set and appearance.
                Find<Button>("ApplyDefaultPresetButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                byte[] dark = Render(canvas, null);
                presets.SelectedIndex = 1;
                byte[] parchment = Render(canvas, output);
                if (dark.SequenceEqual(parchment))
                    throw new InvalidOperationException("Parchment did not render distinctly from the dark preset.");
                Console.WriteLine($"Dark image={Convert.ToHexString(dark)}; parchment image={Convert.ToHexString(parchment)}");
                var relief = Find<CheckBox>("ParchmentReliefToggle");
                if (relief.Visibility != Visibility.Visible || relief.IsChecked == true)
                    throw new InvalidOperationException("The optional relief must start unchecked in the parchment preset.");
                relief.IsChecked = true;
                relief.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var withRelief = Render(canvas, Path.ChangeExtension(output, ".relief.png"));
                if (parchment.SequenceEqual(withRelief))
                    throw new InvalidOperationException("Relief did not redraw the parchment immediately.");
                presets.SelectedIndex = 0;
                // Keep the switched theme and its icon overrides fixed when comparing the relief flag.
                byte[] switchedDark = Render(canvas, null);
                canvas.SetParchmentRelief(false);
                bool darkUnchanged = switchedDark.SequenceEqual(Render(canvas, null));
                canvas.SetParchmentRelief(true);
                if (relief.Visibility != Visibility.Collapsed || !darkUnchanged)
                    throw new InvalidOperationException("Relief must not alter other presets.");
                presets.SelectedIndex = 1;
                if (relief.IsChecked != true || !withRelief.SequenceEqual(Render(canvas, null)))
                    throw new InvalidOperationException("Switching styles dropped the selected relief.");
                language.SelectedIndex = 1;
                if (!Equals(relief.Content, "Subtle wall relief"))
                    throw new InvalidOperationException("Relief label is not localized.");
                language.SelectedIndex = 0;
                relief.IsChecked = false;
                relief.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!parchment.SequenceEqual(Render(canvas, null)))
                    throw new InvalidOperationException("Turning relief off did not restore the flat design.");
                Console.WriteLine("PASS WPF: relief applies immediately, stays selected across presets, and leaves other presets unchanged.");
                if (!verifyOptions)
                    return;
                CheckNoteBadges(canvas);

                var background = Find<WrapPanel>("BackgroundOptions");
                var paper = Find<ComboBox>("BackgroundTexturePicker");
                var hint = Find<TextBlock>("BackgroundFogHint");
                var fog = Find<CheckBox>("DungeonFogToggle");
                paper.SelectedIndex = 2;
                byte[] custom = Render(canvas, null);
                if (parchment.SequenceEqual(custom))
                    throw new InvalidOperationException("Paper selection no longer applies.");
                fog.IsChecked = true;
                fog.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (background.Visibility != Visibility.Collapsed || hint.Visibility != Visibility.Visible || paper.SelectedIndex != 2)
                    throw new InvalidOperationException("A fogged dungeon must hide background controls without clearing them.");
                language.SelectedIndex = 1;
                if (hint.Text != "Dungeon fog covers the background.")
                    throw new InvalidOperationException("Fog note is not localized.");
                language.SelectedIndex = 0;
                fog.IsChecked = false;
                fog.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (background.Visibility != Visibility.Visible || hint.Visibility != Visibility.Collapsed || paper.SelectedIndex != 2 ||
                    !custom.SequenceEqual(Render(canvas, null)))
                    throw new InvalidOperationException("Removing fog did not restore the selected background and its controls.");
                var title = Find<TextBlock>("MapHeading");
                var banner = Find<Grid>("MapHeadingBanner");
                var panel = Find<Border>("OverviewPanel");
                if (panel.Background is not ImageBrush { ImageSource: not null } frame ||
                    !ReferenceEquals(frame, window.Background) || !ReferenceEquals(frame, ReferenceMapAssets.MapperShell) ||
                    panel.GetValue(TextBlock.ForegroundProperty) is not SolidColorBrush frameText || frameText.Color.R < 190)
                    throw new InvalidOperationException("The dark frame and menu must use the same background, with legible controls.");
                if (title.Text != "Das alte Gewölbe" || banner.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("The scroll did not display the localized demo map name.");
                RenderHeadingPanel(panel, banner, title, canvas, 920, Path.ChangeExtension(output, ".kartentitel.png"));
                var mapButtons = Find<WrapPanel>("MapButtons");
                var markerRail = Find<StackPanel>("MarkerToolsRail");
                var regionsButton = Find<Button>("RegionsButton");
                RenderHeadingPanel(panel, banner, title, canvas, 1600, Path.ChangeExtension(output, ".einzeilig.png"));
                CheckFloatingHeader(banner, mapButtons, canvas, markerRail);
                var actions = Find<Border>("MapQuickActions");
                var actionButtons = Find<WrapPanel>("MapQuickActionsButtons");
                CheckQuickActions(panel, actions, actionButtons, canvas, regionsButton, compact: false);
                var legend = Find<VerticalDrawer>("LegendDrawer");
                var legendButton = Find<Button>("LegendButton");
                var oldLegend = legend.Expanded;
                legendButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (oldLegend == legend.Expanded) throw new InvalidOperationException("The moved legend button did not toggle.");
                legendButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var notesButton = Find<Button>("NotesButton");
                if (canvas.NotePaneWidth <= 0)
                    throw new InvalidOperationException("The demo must start with the notes pane open.");
                notesButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                RenderHeadingPanel(panel, banner, title, canvas, 920, Path.ChangeExtension(output, ".ohne-notizen.png"));
                if (canvas.NotePaneWidth != 0)
                    throw new InvalidOperationException("Clicking the notes button did not hide the notes pane.");
                notesButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                RenderHeadingPanel(panel, banner, title, canvas, 920, null);
                string demoTitle = title.Text;
                title.Text = "Die lang vergessenen Hallen der Schatten unter dem alten Gewölbe";
                RenderHeadingPanel(panel, banner, title, canvas, 275, Path.ChangeExtension(output, ".schmal.png"));
                CheckFloatingHeader(banner, mapButtons, canvas, markerRail);
                double railWidth = markerRail.Width;
                markerRail.Width = 55;
                RenderHeadingPanel(panel, banner, title, canvas, 370, null);
                CheckFloatingHeader(banner, mapButtons, canvas, markerRail);
                markerRail.Width = railWidth;
                CheckQuickActions(panel, actions, actionButtons, canvas, regionsButton, compact: true);
                title.Text = demoTitle;
                presets.SelectedIndex = 3; // Limestone
                fog.IsChecked = true;
                fog.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!canvas.BackgroundCoveredByFog)
                    throw new InvalidOperationException("The Limestone release preview must show dungeon fog.");
                RenderHeadingPanel(panel, banner, title, canvas, 1600, Path.ChangeExtension(output, ".kalkstein-nebel.png"));
                const BindingFlags get = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(MainWindow).GetField("demo", get)!.SetValue(window, false);
                typeof(MainWindow).GetMethod("Refresh", get)!.Invoke(window, null);
                fog.IsChecked = true;
                fog.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (background.Visibility != Visibility.Visible || hint.Visibility != Visibility.Collapsed)
                    throw new InvalidOperationException("Without a map, fog cannot cover the background.");
                if (banner.Visibility != Visibility.Collapsed)
                    throw new InvalidOperationException("An empty mapper must not show a blank title scroll.");
                VerifyLiveTitles(window,title,banner);
                CheckLiveMapPicker(window,panel,banner,title,canvas,output);
                Console.WriteLine("PASS WPF: selected parchment is distinct, fog hides both background controls, localization works, and switching fog off restores the exact custom background.");
            }
            catch(Exception e) { error = e; }
            finally { window?.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Parchment preview failed.", error);
    }

    private static void VerifyLiveTitles(MainWindow window, TextBlock title, Grid banner)
    {
        const BindingFlags get = BindingFlags.Instance | BindingFlags.NonPublic;
        var type=typeof(MainWindow);
        var maps=(Dictionary<int,LevelMap>)type.GetField("maps",get)!.GetValue(window)!;
        var live=type.GetField("live",get)!;
        var position=type.GetField("position",get)!;
        var refresh=type.GetMethod("Refresh",get)!;
        var language=(ComboBox)window.FindName("UiLanguagePicker");
        language.SelectedIndex=0;
        live.SetValue(window,true);
        DungeonPosition.TryDecode(2,33,0,out var atTwo);
        position.SetValue(window,atTwo);
        maps[2]=new LevelMap { Level=2 };
        refresh.Invoke(window,null);
        RequireTitle("");
        maps[2].Tiles.Add(33);
        refresh.Invoke(window,null);
        RequireTitle("Ebene 2");
        language.SelectedIndex=1;
        refresh.Invoke(window,null);
        RequireTitle("Level 2");
        DungeonPosition.TryDecode(3,34,0,out var atThree);
        position.SetValue(window,atThree);
        maps[3]=new LevelMap { Level=3, Title="Native test area" };
        maps[3].Tiles.Add(34);
        refresh.Invoke(window,null);
        RequireTitle("Native test area");
        live.SetValue(window,false);
        position.SetValue(window,null);
        refresh.Invoke(window,null);
        RequireTitle("");
        Console.WriteLine("PASS WPF: live maps show a real title or a localized level fallback; empty maps hide the scroll.");

        void RequireTitle(string expected)
        {
            if ((title.Text ?? "")!=expected ||
                banner.Visibility!=(expected.Length==0 ? Visibility.Collapsed : Visibility.Visible))
                throw new InvalidOperationException($"Live roll: expected '{expected}', got '{title.Text}' ({banner.Visibility}).");
        }
    }

    private static void CheckLiveMapPicker(MainWindow window,Border panel,Grid banner,TextBlock title,MapCanvas canvas,string output)
    {
        ((ComboBox)window.FindName("UiLanguagePicker")).SelectedIndex=0;
        var current=LandsOfLoreSave.CreateMap(1,("Erster Bereich","First area"));
        var next=LandsOfLoreSave.CreateMap(2,("Zweiter Bereich mit längerem Namen","Second area"));
        current.Tiles.Add(33);next.Tiles.Add(34);
        window.ShowLandsOfLore(new(1,33,DungeonFacing.North,new(){{1,current},{2,next}},false));
        var levels=(ComboBox)window.FindName("Levels");
        var buttons=(WrapPanel)window.FindName("MapButtons");
        if(levels.Visibility!=Visibility.Visible || levels.Items.Count!=3)
            throw new InvalidOperationException("The level picker should be available on a map with two areas.");
        RenderHeadingPanel(panel,banner,title,canvas,920,Path.ChangeExtension(output,".floating-picker.png"));
        levels.ApplyTemplate();
        var toggle=(System.Windows.Controls.Primitives.ToggleButton)levels.Template.FindName("PickerToggle",levels);
        toggle.ApplyTemplate();
        var outline=(Border)toggle.Template.FindName("PickerOutline",toggle);
        if(outline.Background is not SolidColorBrush { Color.A:0 } ||
            levels.Template.FindName("PART_Popup",levels) is not System.Windows.Controls.Primitives.Popup)
            throw new InvalidOperationException("The closed picker needs a transparent surface and the actual drop-down.");
        CheckGeometry(shouldShare:true);
        levels.SelectedIndex=2;
        if(canvas.Map!=next || !title.Text.StartsWith("Zweiter Bereich",StringComparison.Ordinal))
            throw new InvalidOperationException($"Selecting an area did not change the map title: {canvas.Map?.Level}, {title.Text}.");
        RenderHeadingPanel(panel,banner,title,canvas,300,null);
        CheckGeometry(shouldShare:false);

        void CheckGeometry(bool shouldShare)
        {
            var roll=banner.TranslatePoint(new Point(),canvas);
            var choices=buttons.TranslatePoint(new Point(),canvas);
            var titleRect=new Rect(roll,new Size(banner.ActualWidth,banner.ActualHeight));
            var buttonsRect=new Rect(choices,new Size(buttons.ActualWidth,buttons.ActualHeight));
            if(Math.Abs(roll.Y)>1 || titleRect.IntersectsWith(buttonsRect) ||
                choices.X<canvas.NotePaneWidth || (shouldShare?choices.Y>=45:choices.Y<45))
                throw new InvalidOperationException($"Floating map choices ({buttonsRect}) must leave the title ({titleRect}) at the top and stay clear of notes.");
        }
        Console.WriteLine("PASS WPF: transparent live level picker changes maps, shares the top row when wide and floats below at narrow widths.");
    }
    private static void CheckNoteBadges(MapCanvas canvas)
    {
        const BindingFlags get = BindingFlags.Instance | BindingFlags.NonPublic;
        var map = canvas.Map!;
        int block = map.Notes.Keys.First();
        var bounds = (Rect)typeof(MapCanvas).GetMethod("Bounds", get)!.Invoke(canvas, [block])!;
        var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var category = map.Categories.GetValueOrDefault(block);
        var oldSprite = canvas.MarkerPreviewSprite;
        var noteSprite = DungeonSprites.Tool(0, 5);
        try
        {
            // Legacy text-only notes render as a centered note icon without modifying the saved note.
            map.Categories.Remove(block);
            canvas.MarkerPreviewSprite = id => id == 0 ? noteSprite : null;
            var art = new DrawingGroup();
            using (var dc = art.Open())
                typeof(MapCanvas).GetMethod("DrawMapNote", get)!.Invoke(canvas, [dc, map, block, bounds]);
            if (art.Children.Single() is not ImageDrawing icon || icon.ImageSource != noteSprite ||
                icon.Rect != MarkerInkFootprint.Fit(noteSprite,center,Math.Min(bounds.Width*.72,32)*canvas.MapSymbolScale*.90))
                throw new InvalidOperationException("The note icon is not rendered at the tile center.");
            var hit = typeof(MapCanvas).GetMethod("HitsNoteMarker", get)!;
            var corner = new Point(bounds.Right - bounds.Width * .1, bounds.Top + bounds.Height * .1);
            if (!(bool)hit.Invoke(canvas, [center, block])! || (bool)hit.Invoke(canvas, [corner, block])!)
                throw new InvalidOperationException("The note icon click area does not match the centered drawing.");
            Console.WriteLine("PASS WPF: a legacy note uses a centered icon with a matching click area, no number.");
        }
        finally
        {
            canvas.MarkerPreviewSprite = oldSprite;
            if (category != null)
                map.Categories[block] = category;
        }
    }

    private static void CheckQuickActions(Border panel, Border actions, WrapPanel buttons, MapCanvas canvas, Button regions, bool compact)
    {
        Point mapOrigin = canvas.TranslatePoint(new Point(),panel);
        Point barOrigin = actions.TranslatePoint(new Point(),panel);
        var visibleButtons = buttons.Children.OfType<Button>().Where(b => b.Visibility == Visibility.Visible).ToArray();
        bool overlaps = canvas.NotePaneDockWidth > 0 &&
            canvas.VisibleNotePaneBottom + 5 > barOrigin.Y - mapOrigin.Y;
        if (actions.ActualWidth <= 0 ||
            Math.Abs(barOrigin.X - (mapOrigin.X + (overlaps ? canvas.NotePaneDockWidth : 0) + 8)) > 1 ||
            Math.Abs(barOrigin.Y + actions.ActualHeight - (mapOrigin.Y + canvas.ActualHeight - 8)) > 1 ||
            barOrigin.X + actions.ActualWidth > mapOrigin.X + canvas.ActualWidth - 7 ||
            visibleButtons.Length != 4 || regions.Visibility != Visibility.Visible ||
            !buttons.Children.Contains(regions) ||
            visibleButtons.Any(b => b.ActualHeight < 44 || b.ActualWidth < 44) ||
            !Equals(buttons.Tag, compact ? "Compact" : "Labeled"))
            throw new InvalidOperationException("The four touch targets must fit in the lower left of the map.");
        Console.WriteLine(compact ? "PASS WPF: lower toolbar fits on compact maps." : "PASS WPF: labeled lower toolbar avoids the visible note pane.");
    }

    private static void CheckFloatingHeader(Grid banner, WrapPanel buttons, MapCanvas canvas, StackPanel markerRail)
    {
        var header = VisualTreeHelper.GetParent(banner) as Panel;
        var visible = buttons.Children.OfType<FrameworkElement>().Where(child => child.Visibility == Visibility.Visible && child.ActualHeight > 1).ToArray();
        var title = banner.TranslatePoint(new Point(),canvas);
        var rail = markerRail.TranslatePoint(new Point(),canvas);
        if (visible.Length > 0 || header == null || header.Background != null ||
            Math.Abs(title.Y) > 1 || Math.Abs(rail.Y) > 1 ||
            title.X < canvas.NotePaneWidth || title.X + banner.ActualWidth > rail.X)
            throw new InvalidOperationException($"The scroll must float beside the notes and marker rail: title {title} ({banner.ActualWidth}), rail {rail}, notes width {canvas.NotePaneWidth}.");
        Console.WriteLine("PASS WPF: scroll, notes and marker rail start at the canvas top without a background strip.");
    }

    private static void RenderHeadingPanel(Border panel, Grid banner, TextBlock title, MapCanvas canvas, int width, string? output)
    {
        const int height = 530;
        var viewport = new Size(width, height);
        panel.Measure(viewport);
        panel.Arrange(new Rect(viewport));
        panel.UpdateLayout();
        if (banner.ActualWidth > Math.Min(width, 520) || banner.ActualWidth < 67 ||
            Math.Abs(banner.ActualHeight - 45) > 1 || title.ActualWidth > banner.ActualWidth - 42 ||
            !Equals(title.ToolTip, title.Text) || title.TextTrimming != TextTrimming.CharacterEllipsis)
            throw new InvalidOperationException($"Banner {banner.ActualWidth} x {banner.ActualHeight}; panel {panel.ActualWidth}; text width {title.ActualWidth}, title {title.Text}, tip {title.ToolTip}, trimming {title.TextTrimming}.");
        double bannerCenter = banner.TranslatePoint(new Point(banner.ActualWidth / 2, 0), panel).X;
        double mapCenter = canvas.TranslatePoint(new Point((canvas.ActualWidth + canvas.NotePaneWidth) / 2, 0), panel).X;
        if (Math.Abs(bannerCenter - mapCenter) > 1)
            throw new InvalidOperationException($"Title center {bannerCenter} must match visible map center {mapCenter}.");
        Console.WriteLine($"PASS WPF: title centered at {width}px, notes pane {canvas.NotePaneWidth:0.0}px, complete title in tooltip.");
        if (output == null)
            return;
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(panel);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(output);
        encoder.Save(stream);
    }

    private static byte[] Render(MapCanvas canvas, string? output)
    {
        const int width = 1260, height = 850;
        var size = new Size(width, height);
        canvas.Measure(size);
        canvas.Arrange(new Rect(size));
        canvas.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        if (output != null)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(output);
            encoder.Save(stream);
        }
        var pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);
        return SHA256.HashData(pixels);
    }
}
