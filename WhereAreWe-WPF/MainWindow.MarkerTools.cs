
#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    // Keep the original brass geometry for every toolbar palette.
    private const double RailButtonWidth = 45, RailButtonHeight = 42, RailIconSize = 34, RailClassicGlyphSize = 30;

    private sealed record MarkerTool(int Id, string Glyph, string De, string En, string Color);
    private static readonly MarkerTool[] MarkerTools =
    [
        new(0, "✎", "Notiz schreiben", "Write note", "#E4D6B2"),
        new(5, "×", "Gesperrt markieren", "Mark blocked", "#FF7873"),
        new(6, "?", "Unklar markieren", "Mark unknown", "#77C8FF"),
        new(7, "!", "Wichtig markieren", "Mark important", "#FFE073"),
        new(1, "ℹ", "Hinweis markieren", "Mark hint", "#95DAFA"),
        new(2, "⚿", "Schlüssel markieren", "Mark key", "#F8CB72"),
        new(3, "↗", "Offen markieren", "Mark open", "#7DE1C1"),
        new(4, "✓", "Erledigt markieren", "Mark done", "#9AE389")
    ];

    private static readonly Dictionary<int, Brush> MarkerBrushes = MarkerTools.ToDictionary(tool => tool.Id, MarkerBrush);
    private static readonly Brush MarkerToolRelief = MarkerRailPaint("#3A5160","#263641","#19262F");
    private static readonly Brush MarkerToolReliefActive = MarkerRailPaint("#578682","#365B63","#22454C");
    private static readonly Brush MarkerToolFlat = MarkerRailPaint("#263641","#263641","#263641");
    private static readonly Brush MarkerToolFlatActive = MarkerRailPaint("#365B63","#365B63","#365B63");
    private readonly Dictionary<int, Button> markerButtons = new();
    private int? activeMarkerTool;
    private (Button Button, Point Start)? markerDragStart;

    private void InitializeMarkerTools()
    {
        AddSpriteGalleryButton();
        foreach (var tool in MarkerTools)
        {
            var button = new Button
            {
                Width = RailButtonWidth, Height = RailButtonHeight, Margin = new Thickness(0,0,0,3),
                Padding = new Thickness(0), Tag = tool.Id
            };
            button.Click += (_, _) => ActivateMarkerTool(activeMarkerTool == tool.Id ? null : tool.Id);
            button.PreviewMouseLeftButtonDown += (_, e) => markerDragStart = (button, e.GetPosition(button));
            button.PreviewMouseLeftButtonUp += (_, _) => markerDragStart = null;
            button.PreviewMouseMove += StartMarkerDrag;
            MarkerToolList.Children.Add(button);
            markerButtons.Add(tool.Id, button);
        }
        RefreshMarkerToolPalette();
        Overview.MarkerPlaceRequested += PlaceMarkerTool;
        Overview.MarkerPreviewStyle = id =>
        {
            var tool = MarkerTools.FirstOrDefault(t => t.Id == id);
            return tool == null ? null : (tool.Glyph, MarkerBrushes[tool.Id]);
        };
        Overview.SizeChanged += (_, _) => FitMarkerToolsViewport();
        MarkerToolsToggle.SizeChanged += (_, _) => FitMarkerToolsViewport();
        UpdateMarkerToolLabels();
    }

    private void FitMarkerToolsViewport()
    {
        double chrome = MarkerToolsToggle.ActualHeight + MarkerToolsToggle.Margin.Top + MarkerToolsToggle.Margin.Bottom
            + MarkerToolsPanel.Padding.Top + MarkerToolsPanel.Padding.Bottom
            + MarkerToolsPanel.BorderThickness.Top + MarkerToolsPanel.BorderThickness.Bottom;
        MarkerToolsScroll.MaxHeight = Math.Max(0, Overview.ActualHeight - chrome);
    }

    private static Brush MarkerRailPaint(string light,string mid,string dark)
    {
        Color ColorFor(string value)=>(Color)ColorConverter.ConvertFromString(value);
        Brush brush=new LinearGradientBrush
        {
            StartPoint=new Point(.25,0),EndPoint=new Point(.65,1),
            GradientStops=[new(ColorFor(light),0),new(ColorFor(mid),.42),new(ColorFor(dark),1)]
        };
        brush.Freeze();
        return brush;
    }

    private Brush MarkerToolBackground(bool active) => settings.Theme == 5
        ? active ? MarkerToolFlatActive : MarkerToolFlat
        : active ? MarkerToolReliefActive : MarkerToolRelief;

    private static Brush MarkerBrush(MarkerTool tool)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(tool.Color));
        brush.Freeze();
        return brush;
    }

    private void StartMarkerDrag(object sender, MouseEventArgs e)
    {
        if (sender is not Button button || e.LeftButton != MouseButtonState.Pressed ||
            markerDragStart is not { } origin || !ReferenceEquals(origin.Button, button))
            return;
        var delta = e.GetPosition(button) - origin.Start;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        markerDragStart = null;
        e.Handled = true;
        button.ReleaseMouseCapture();
        ActivateMarkerTool(null);
        var data = new DataObject(MapCanvas.MarkerDragFormat, (int)button.Tag);
        DragDrop.DoDragDrop(button, data, DragDropEffects.Copy);
    }

    private void ActivateMarkerTool(int? id)
    {
        activeMarkerTool = id;
        Overview.SetMarkerPlacement(id);
        foreach (var (toolId, button) in markerButtons)
        {
            button.Background = MarkerToolBackground(toolId == id);
            AutomationProperties.SetItemStatus(button, toolId == id ? Ui("Aktiv", "Active") : "");
        }
        MarkerToolsPanel.ToolTip = id.HasValue
            ? Ui("Ein erkundetes Feld anklicken. Esc bricht ab.", "Click an explored tile. Esc cancels.")
            : null;
    }

    private bool PlaceMarkerTool(int id, int block)
    {
        int level = shownLevel;
        if (level == Grimrock2Save.WorldMapLevel || MapForLevel(level) is not { } map || !map.Tiles.Contains(block))
            return false;
        if (id == 0)
        {
            if (!HasPersonalNoteMarker(map, block) && !SetTileCategory(level, block, 0))
                return false;
            SelectTile(level, block);
            Note.Focus();
            Note.CaretIndex = Note.Text.Length;
        }
        else if (!SetTileCategory(level, block, id))
            return false;
        ActivateMarkerTool(null);
        return true;
    }

    internal static bool IsMappedClassicSession(LevelMap map,bool schickLive,bool loreLive)=>
        (schickLive && map.NoteProfile==SchicksalsklingeDosLive.Profile) ||
        (loreLive && map.NoteProfile==LandsOfLoreSave.Profile);

    private void UpdateMarkerToolsVisibility()
    {
        bool show = Overview.Map is { Tiles.Count: > 0 } map
            && (demo || (live && position != null)
                || (underkeepAutomatic && map.Underkeep)
                || (grimrockAutomatic && map.Grimrock)
                || IsMappedClassicSession(map,SchickLiveMode,loreLiveMode)
                || (StarLiveMode && map.NoteProfile==SternenschweifDosLive.Profile)
                || (RivaLiveMode && map.NoteProfile==RivaDosLive.Profile));
        MarkerToolsRail.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show)
        {
            markerDragStart = null;
            if (activeMarkerTool != null)
                ActivateMarkerTool(null);
        }
    }

    private bool markerToolsExpanded=true;
    private long markerSlideRevision;

    private void ToggleMarkerTools(object sender, RoutedEventArgs e)
    {
        bool open=markerToolsExpanded=!markerToolsExpanded;
        long revision=++markerSlideRevision;
        double width=MarkerToolsRail.Width;
        double start=MarkerToolsPanel.Visibility==Visibility.Visible
            ? MarkerToolsPanel.RenderTransform.Value.OffsetX : width;
        MarkerToolsPanel.IsHitTestVisible=open;
        if (!open)
        {
            if (MarkerToolsPanel.IsKeyboardFocusWithin) MarkerToolsToggle.Focus();
            markerDragStart=null;
            ActivateMarkerTool(null);
        }
        double end=open ? 0 : width;
        void Settle()
        {
            if (revision!=markerSlideRevision) return;
            MarkerToolsPanel.Visibility=open ? Visibility.Visible : Visibility.Collapsed;
            MarkerToolsPanel.RenderTransform=Transform.Identity;
        }
        if (!DrawerAnimationsEnabled || Math.Abs(start-end)<.01)
            Settle();
        else
        {
            var transform=new TranslateTransform(start,0);
            MarkerToolsPanel.RenderTransform=transform;
            MarkerToolsPanel.Visibility=Visibility.Visible;
            var motion=DrawerMotion.Slide(start,end,width);
            motion.Completed+=(_,_)=>Settle();
            transform.BeginAnimation(TranslateTransform.XProperty,motion);
        }
        UpdateMarkerToolLabels();
    }

    private void UpdateMarkerToolLabels()
    {
        if (MarkerToolsToggle == null || MarkerToolsPanel == null)
            return;
        bool open = markerToolsExpanded;
        string action = open ? Ui("Markerleiste zuklappen", "Collapse marker tools") :
            Ui("Markerleiste aufklappen", "Expand marker tools");
        MarkerToolsToggle.Content = open ? "›" : "‹";
        MarkerToolsToggle.ToolTip = action;
        AutomationProperties.SetName(MarkerToolsToggle, action);
        UpdateSpriteGalleryLabel();
        foreach (var tool in MarkerTools)
            if (markerButtons.TryGetValue(tool.Id, out var button))
            {
                string name = Ui(tool.De, tool.En);
                AutomationProperties.SetName(button, name);
                button.ToolTip = name + " · " + Ui("Klicken oder auf ein Kartenfeld ziehen", "Click or drag onto a map tile");
            }
    }
}
