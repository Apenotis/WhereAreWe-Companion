#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private bool useDungeonSprites;
    internal bool UsesDungeonSprites => useDungeonSprites;

    internal void SetDungeonSpriteStyle(bool useThemedSprites)
    {
        useDungeonSprites = useThemedSprites;
        UpdateMarkerOverlay();
        InvalidateVisual();
    }

    private bool DrawThemedWallSprite(DrawingContext dc, DungeonWallFeature feature,
        Point wall, Vector axis, Vector inward, double tileSize)
    {
        if (!useDungeonSprites || tileSize < 16)
            return false; // The classic geometry remains legible at distant zoom.

        string? sprite = feature switch
        {
            DungeonWallFeature.DoorButton => "button",
            DungeonWallFeature.Lever => "lever-neutral",
            DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff => "lever",
            _ => null
        };
        if (sprite == null)
            return false;

        // The lever's base points toward its host wall, as in the classic glyph.
        // Mirroring only the tangent makes off/on consistently left/right along that wall.
        var tangent = feature == DungeonWallFeature.LeverOff ? -axis : axis;
        var center = wall + inward * (tileSize * .27 + 1);
        dc.PushTransform(new MatrixTransform(tangent.X, tangent.Y, -inward.X, -inward.Y, center.X, center.Y));
        dc.DrawImage(DungeonSprites.Object(sprite, Theme), CenteredSpriteRect(new Point(), Math.Min(tileSize * .54, 25)));
        dc.Pop();
        return true;
    }

    private bool DrawThemedPitSprite(DrawingContext dc, DungeonTileFeature feature, Point center, double tileSize)
    {
        if (!useDungeonSprites || tileSize < 16 || feature != DungeonTileFeature.Pit)
            return false;
        dc.DrawImage(DungeonSprites.Object("pit", Theme), CenteredSpriteRect(center, Math.Min(tileSize * .66, 27)));
        return true;
    }

    private static Rect CenteredSpriteRect(Point p, double size) => new(p.X - size * .5, p.Y - size * .5, size, size);
}
