
#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal const string MarkerDragFormat = "WhereAreWe.MarkerTool.v1";
    internal event Func<int,int,bool>? MarkerPlaceRequested;
    internal Func<int, (string Glyph, Brush Color)?>? MarkerPreviewStyle;
    internal Func<int, ImageSource?>? MarkerPreviewSprite;
    private sealed class MarkerOverlayVisual : DrawingVisual
    {
        protected override HitTestResult? HitTestCore(PointHitTestParameters parameters) => null;
    }

    private readonly DrawingVisual markerOverlay = new MarkerOverlayVisual();
    private bool markerOverlayVisible;

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => index switch
    {
        0 => markerOverlay,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    private int? markerPlacement;
    private int? draggedMarker;
    private Point? markerPointer;

    internal void SetMarkerPlacement(int? id)
    {
        markerPlacement = id;
        markerPointer = id.HasValue && IsMouseOver ? Mouse.GetPosition(this) : null;
        if (id.HasValue)
        {
            hoveredNote = null;
            Cursor = Cursors.Cross;
        }
        else
            Cursor = null;
        UpdateMarkerOverlay();
    }

    private int? MarkerTile(Point point) => point.X >= noteWidth && Map?.Level != Grimrock2Save.WorldMapLevel
        ? EditableTileAt(point) : null;

    internal bool TryPlaceMarkerAt(int id, Point point) =>
        MarkerPreviewStyle?.Invoke(id) != null && MarkerTile(point) is int tile &&
        MarkerPlaceRequested?.Invoke(id, tile) == true;

    private void UpdateMarkerPointer(Point point)
    {
        markerPointer = point;
        Cursor = MarkerTile(point).HasValue ? Cursors.Cross : Cursors.No;
        UpdateMarkerOverlay();
    }

    private static int? DraggedMarker(DragEventArgs e) =>
        e.Data.GetDataPresent(MarkerDragFormat, false) && e.Data.GetData(MarkerDragFormat, false) is int id
            ? id : null;

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (DraggedMarker(e) is not int id)
            return;
        draggedMarker = id;
        markerPointer = e.GetPosition(this);
        e.Effects = MarkerPreviewStyle?.Invoke(id) != null && MarkerTile(markerPointer.Value).HasValue
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        UpdateMarkerOverlay();
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        if (draggedMarker.HasValue)
            ClearDragMarker();
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (DraggedMarker(e) is not int id)
            return;
        bool placed = TryPlaceMarkerAt(id, e.GetPosition(this));
        ClearDragMarker();
        e.Effects = placed ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void ClearDragMarker()
    {
        draggedMarker = null;
        markerPointer = null;
        UpdateMarkerOverlay();
    }

    private void UpdateMarkerOverlay()
    {
        bool draw = size > 0 && markerPointer.HasValue && (draggedMarker ?? markerPlacement).HasValue;
        if (!draw && !markerOverlayVisible)
            return;

        using var dc = markerOverlay.RenderOpen();
        markerOverlayVisible = draw;
        if (!draw)
            return;
        dc.PushClip(new RectangleGeometry(mapInkArea));
        DrawMarkerPlacementPreview(dc);
        dc.Pop();
    }

    private void DrawMarkerPlacementPreview(DrawingContext dc)
    {
        if ((draggedMarker ?? markerPlacement) is not int id || markerPointer is not Point pointer ||
            MarkerPreviewStyle?.Invoke(id) is not { } style || !mapInkArea.Contains(pointer))
            return;

        if (MarkerTile(pointer) is int block)
        {
            var bounds = Bounds(block);
            dc.DrawRectangle(Tint(46,111,225,199), Stroke(Ink(59,163,138), 1.4), bounds);
        }

        Point badge = new(Math.Min(pointer.X + 15, mapInkArea.Right - 12),
            Math.Min(pointer.Y + 15, mapInkArea.Bottom - 12));
        dc.DrawEllipse(Ink(27,41,49), Stroke(Ink(148,185,196), 1), badge, 11, 11);
        if (MarkerPreviewSprite?.Invoke(id) is ImageSource sprite)
        {
            dc.DrawImage(sprite, new Rect(badge.X - 9, badge.Y - 9, 18, 18));
            return;
        }
        var text = new FormattedText(style.Glyph, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Symbol"), 15, style.Color, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(text, badge - new Vector(text.Width / 2, text.Height / 2));
    }
}
