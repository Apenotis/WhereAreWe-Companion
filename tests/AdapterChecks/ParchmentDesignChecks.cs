#nullable enable
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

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
                if (relief.Visibility != Visibility.Collapsed || !dark.SequenceEqual(Render(canvas, null)))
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
                var regionsButton = Find<Button>("RegionsButton");
                RenderHeadingPanel(panel, banner, title, canvas, 1600, Path.ChangeExtension(output, ".einzeilig.png"));
                CheckHeaderRow(banner, mapButtons);
                var actions = Find<Border>("MapQuickActions");
                var actionButtons = Find<WrapPanel>("MapQuickActionsButtons");
                CheckQuickActions(panel, actions, actionButtons, canvas, regionsButton, compact: false);
                var legend = (FrameworkElement)window!.FindName("Legend");
                var legendButton = Find<Button>("LegendButton");
                var oldLegend = legend.Visibility;
                legendButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (oldLegend == legend.Visibility) throw new InvalidOperationException("The moved legend button did not toggle.");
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
                CheckHeaderRow(banner, mapButtons);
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

    private static void CheckNoteBadges(MapCanvas canvas)
    {
        const BindingFlags get = BindingFlags.Instance | BindingFlags.NonPublic;
        var map = canvas.Map!;
        int block = map.Notes.Keys.First();
        var bounds = (Rect)typeof(MapCanvas).GetMethod("Bounds", get)!.Invoke(canvas, [block])!;
        var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var category = map.Categories.GetValueOrDefault(block);
        try
        {
            // A plain note uses the same rendering and click target as a manually added numbered note.
            map.Categories.Remove(block);
            var art = new DrawingGroup();
            using (var dc = art.Open())
                typeof(MapCanvas).GetMethod("DrawMapNote", get)!.Invoke(canvas, [dc, map, block, bounds, 12]);
            if (art.Children[0] is not GeometryDrawing { Geometry: EllipseGeometry badge } ||
                badge.Center != center)
                throw new InvalidOperationException("The numbered badge is not rendered at the tile center.");
            var hit = typeof(MapCanvas).GetMethod("HitsNoteMarker", get)!;
            var corner = new Point(bounds.Right - bounds.Width * .1, bounds.Top + bounds.Height * .1);
            if (!(bool)hit.Invoke(canvas, [center, block])! || (bool)hit.Invoke(canvas, [corner, block])!)
                throw new InvalidOperationException("The numbered badge click area does not match the centered drawing.");
            Console.WriteLine("PASS WPF: the numbered note draws and responds to clicks at the tile center, not the corner.");
        }
        finally
        {
            if (category != null)
                map.Categories[block] = category;
        }
    }

    private static void CheckQuickActions(Border panel, Border actions, WrapPanel buttons, MapCanvas canvas, Button regions, bool compact)
    {
        Point mapOrigin = canvas.TranslatePoint(new Point(),panel);
        Point barOrigin = actions.TranslatePoint(new Point(),panel);
        bool overlaps = canvas.NotePaneDockWidth > 0 &&
            canvas.VisibleNotePaneBottom + 5 > barOrigin.Y - mapOrigin.Y;
        if (actions.ActualWidth <= 0 ||
            Math.Abs(barOrigin.X - (mapOrigin.X + (overlaps ? canvas.NotePaneDockWidth : 0) + 8)) > 1 ||
            Math.Abs(barOrigin.Y + actions.ActualHeight - (mapOrigin.Y + canvas.ActualHeight - 8)) > 1 ||
            barOrigin.X + actions.ActualWidth > mapOrigin.X + canvas.ActualWidth - 7 ||
            buttons.Children.OfType<Button>().Count() != 4 || regions.Visibility != Visibility.Visible ||
            !buttons.Children.Contains(regions) ||
            buttons.Children.OfType<Button>().Any(b => b.ActualHeight < 44 || b.ActualWidth < 44) ||
            !Equals(buttons.Tag, compact ? "Compact" : "Labeled"))
            throw new InvalidOperationException("The four touch targets must fit in the lower left of the map.");
        Console.WriteLine(compact ? "PASS WPF: lower toolbar fits on compact maps." : "PASS WPF: labeled lower toolbar avoids the visible note pane.");
    }

    private static void CheckHeaderRow(Grid banner, WrapPanel buttons)
    {
        var header = VisualTreeHelper.GetParent(banner) as FrameworkElement;
        var visible = buttons.Children.OfType<FrameworkElement>().Where(child => child.Visibility == Visibility.Visible && child.ActualHeight > 1).ToArray();
        if (visible.Length > 0 || header == null || header.ActualHeight > banner.ActualHeight + 6)
            throw new InvalidOperationException($"Unexpected header controls: {string.Join(",",visible.Select(child => child.Name))}; header {header?.ActualHeight}, banner {banner.ActualHeight}.");
        Console.WriteLine("PASS WPF: no spare row or region picker above the demo map.");
    }

    private static void RenderHeadingPanel(Border panel, Grid banner, TextBlock title, MapCanvas canvas, int width, string? output)
    {
        const int height = 530;
        var viewport = new Size(width, height);
        panel.Measure(viewport);
        panel.Arrange(new Rect(viewport));
        panel.UpdateLayout();
        if (banner.ActualWidth > Math.Min(width, 520) || banner.ActualWidth < 90 ||
            Math.Abs(banner.ActualHeight - 45) > 1 || title.ActualWidth > banner.ActualWidth - 67 ||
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
