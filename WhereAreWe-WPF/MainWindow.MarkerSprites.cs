#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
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
            Width = RailButtonWidth, Height = RailButtonHeight, Margin = new Thickness(0,0,0,5), Padding = new Thickness(0),
            Content = SpriteImage(ReferenceMapAssets.Original("workshop-settings"),RailIconSize)
        };
        spriteGalleryButton.Click += (_, _) => OpenSpriteGallery();
        MarkerToolList.Children.Add(spriteGalleryButton);
        Overview.MarkerPreviewSprite = id => MarkerToolStyle(id) is int style && style != MarkerPalette.Classic
            ? DungeonSprites.Tool(id, style) : null;
    }

    private int? MarkerToolStyle(int id) => previewMarkerToolStyles is { } preview
        ? MarkerPalette.ResolvedStyle(id, preview, previewAutomaticMarkerSprites, IconTheme)
        : MarkerPalette.ResolvedStyle(id, settings.MarkerToolStyles, UseDungeonSprites, IconTheme);

    private static FrameworkElement CreateMarkerToolContent(MarkerTool tool, int style, double size) =>
        style == MarkerPalette.Classic ? ClassicMarkerGlyph(tool) : SpriteImage(DungeonSprites.Tool(tool.Id, style), size);

    private void RefreshMarkerToolPalette(bool cancelHiddenTool = true)
    {
        foreach (var tool in MarkerTools)
            if (markerButtons.TryGetValue(tool.Id, out var button))
            {
                button.Background = MarkerToolBackground(activeMarkerTool == tool.Id);
                int? style = MarkerToolStyle(tool.Id);
                button.Visibility = style.HasValue ? Visibility.Visible : Visibility.Collapsed;
                if (style is int visibleStyle)
                    button.Content = CreateMarkerToolContent(tool, visibleStyle, RailIconSize);
            }
        UpdateNoteSearchButton();
        if (cancelHiddenTool && activeMarkerTool is int id && MarkerToolStyle(id) == null)
            ActivateMarkerTool(null);
    }

    private static FrameworkElement ClassicMarkerGlyph(MarkerTool tool) => new TextBlock
        {
            Text = tool.Glyph, FontSize = RailClassicGlyphSize, FontWeight = FontWeights.SemiBold,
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
        var title = Ui("Werkzeugkasten öffnen", "Open toolbox");
        spriteGalleryButton.ToolTip = title;
        AutomationProperties.SetName(spriteGalleryButton, title);
    }

    private static bool DrawerAnimationsEnabled => DrawerMotion.Enabled;

    private void OpenSpriteGallery()
    {
        if (WorkshopHost.Visibility != Visibility.Visible)
        {
            if (MapAppearanceDrawer.Expanded)
            {
                MapAppearanceDrawer.SetExpanded(false, animate: false);
                UpdateAppearanceButton();
            }
            BuildSpriteGallery(owner: null, showDrawer: PresentWorkshopDrawer, startOnMap: true);
        }
    }

    internal Window CreateSpriteGallery(Window? owner = null) => BuildSpriteGallery(owner,showDrawer:null)!;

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

}
