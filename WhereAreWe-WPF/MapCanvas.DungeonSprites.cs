#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal static readonly (string Key, string De, string En)[] MapSymbolKinds =
    [
        ("door", "Tür", "Door"), ("button", "Türknopf", "Door button"), ("lever", "Hebel", "Lever"),
        ("switch", "Wandobjekt", "Wall object"), ("keyhole", "Schlüsselloch", "Keyhole"),
        ("niche", "Nische", "Niche"), ("inscription", "Inschrift", "Inscription"),
        ("grate", "Abflussrost", "Drain grate"), ("stoneportal", "Steinportal", "Stone portal"),
        ("stairs", "Treppe", "Stairs"), ("plate", "Druckplatte", "Pressure plate"),
        ("pit", "Fallgrube", "Pit"), ("teleporter", "Teleporter", "Teleporter"),
        ("forcewall", "Kraftwand", "Wall of force"), ("chest", "Truhe", "Chest"), ("crystal", "Speicherkristall", "Save crystal")
    ];

    private Dictionary<string, int?>? resolvedSymbolStyles;
    // A full snapshot also represents a Classic (null) default, not just fixed themed choices.
    private Dictionary<string, int?>? previewSymbolStyles;
    internal int? DungeonSpritePreset { get; private set; }
    private double savedSymbolScale = 1;
    private double? previewSymbolScale;
    internal double MapSymbolScale => previewSymbolScale ?? savedSymbolScale;

    internal void PreviewMapSymbolSize(int? percent)
    {
        double previous = MapSymbolScale;
        previewSymbolScale = percent is int value ? MapSymbolSize.Factor(value) : null;
        if (MapSymbolScale != previous)
            InvalidateVisual();
    }

    internal void SetDungeonSpriteStyle(int? preset, IReadOnlyDictionary<string, int>? choices = null,
        int sizePercent = MapSymbolSize.Default)
    {
        DungeonSpritePreset = preset;
        savedSymbolScale = MapSymbolSize.Factor(sizePercent);
        // Resolution happens when style settings change, not during tile rendering.
        resolvedSymbolStyles = choices is { Count: > 0 } ? ResolveSymbolStyles(preset, choices) : null;
        UpdateMarkerOverlay();
        InvalidateVisual();
    }

    internal void PreviewDungeonSpriteStyle(int? preset, IReadOnlyDictionary<string, int> choices)
    {
        previewSymbolStyles = ResolveSymbolStyles(preset, choices);
        InvalidateVisual();
    }

    internal void ClearDungeonSpriteStylePreview()
    {
        if (previewSymbolStyles == null)
            return;
        previewSymbolStyles = null;
        InvalidateVisual();
    }

    private static Dictionary<string, int?> ResolveSymbolStyles(int? preset, IReadOnlyDictionary<string, int> choices) =>
        MapSymbolKinds.ToDictionary(kind => kind.Key,
            kind => MapSymbolPalette.Resolve(kind.Key, choices, DungeonSprites.Presets, preset), StringComparer.Ordinal);

    internal int? ObjectStyle(string kind)
    {
        if (previewSymbolStyles != null && previewSymbolStyles.TryGetValue(kind, out int? preview))
            return preview;
        return resolvedSymbolStyles != null && resolvedSymbolStyles.TryGetValue(kind, out int? saved)
            ? saved : DungeonSpritePreset;
    }

    internal ImageSource? ConfiguredObjectSprite(string kind, string symbol) =>
        ObjectStyle(kind) is int preset ? DungeonSprites.Object(symbol, preset) : null;

    private bool DrawConfiguredImage(DrawingContext dc, string kind, string symbol, Point center, double width, double symbolScale = 1)
    {
        if (width < 10 || ConfiguredObjectSprite(kind, symbol) is not { } image)
            return false;
        dc.DrawImage(image, CenteredSpriteRect(center, width * symbolScale));
        return true;
    }

    private static string? WallSymbolKind(DungeonWallFeature feature) => feature switch
    {
        DungeonWallFeature.DoorButton or DungeonWallFeature.WallButton => "button",
        DungeonWallFeature.Lever or DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff => "lever",
        DungeonWallFeature.InteractiveObject => "switch",
        DungeonWallFeature.Inscription => "inscription",
        DungeonWallFeature.StonePortal => "stoneportal",
        DungeonWallFeature.Keyhole => "keyhole",
        DungeonWallFeature.DrainGrate => "grate",
        DungeonWallFeature.Niche => "niche",
        DungeonWallFeature.Chest => "chest",
        _ => null
    };

    private bool DrawThemedWallSprite(DrawingContext dc, DungeonWallFeature feature,
        Point wall, Vector axis, Vector inward, double tileSize, double symbolScale)
    {
        if (tileSize < 16 || WallSymbolKind(feature) is not { } kind ||
            ConfiguredObjectSprite(kind, feature == DungeonWallFeature.Lever ? "lever-neutral" : kind) is not { } image)
            return false;
        // The lever's base still follows the host wall; on/off only mirrors the tangent.
        var tangent = feature == DungeonWallFeature.LeverOff ? -axis : axis;
        int? style = ObjectStyle(kind);
        bool referenceChest=UsesSandstoneIcons && kind=="chest" && style==6;
        var center = wall + inward * (tileSize * (referenceChest ? .46 : .27) + 1);
        double extent = referenceChest ? Math.Min(tileSize*.88,62) : WallControlExtent(kind,style,tileSize);
        dc.PushTransform(new MatrixTransform(tangent.X, tangent.Y, -inward.X, -inward.Y, center.X, center.Y));
        dc.DrawImage(image, CenteredSpriteRect(new Point(), extent * symbolScale));
        dc.Pop();
        return true;
    }

    internal static double WallControlExtent(string kind,int? style,double tileSize) =>
        style==8 && kind is ("lever" or "button") ? Math.Min(tileSize*.59,36) :
        UsesLargerMapSymbols(style) || (kind=="button" && style==6) ? Math.Min(tileSize*.56,47) :
        Math.Min(tileSize*.54,25);

    private bool DrawThemedFloorSprite(DrawingContext dc, DungeonTileFeature feature, Point center, double tileSize, double symbolScale)
    {
        if (tileSize < 16)
            return false;
        var (kind, symbol) = feature switch
        {
            DungeonTileFeature.Pit => ("pit", "pit"),
            DungeonTileFeature.Hint => ("inscription", "inscription"),
            DungeonTileFeature.PressurePlate => ("plate", "plate"),
            DungeonTileFeature.Teleporter => ("teleporter", "teleporter"),
            DungeonTileFeature.WallOfForce => ("forcewall", "forcewall"),
            DungeonTileFeature.StairsUp => ("stairs", "stairs-up"),
            DungeonTileFeature.StairsDown => ("stairs", "stairs-down"),
            _ => ("", "")
        };
        bool referenceStairs=UsesSandstoneIcons && kind=="stairs" && ObjectStyle(kind)==6;
        double extent=referenceStairs? Math.Min(tileSize*.88,62) :
            UsesLargerMapSymbols(ObjectStyle(kind)) ? Math.Min(tileSize*.66,51) : Math.Min(tileSize*.66,27);
        return kind.Length > 0 && DrawConfiguredImage(dc, kind, symbol, center, extent, symbolScale);
    }

    // Called on a separate, classic-only canvas to show the original glyphs.
    internal ImageSource ClassicObjectPreview(string kind)
    {
        var image = new DrawingGroup();
        using (var context = image.Open())
        {
            var center = new Point(12, 12);
            switch (kind)
            {
                case "door": DrawDoor(context, DungeonEdge.Door, new Point(2, 12), new Point(22, 12)); break;
                case "stairs": DrawFloor(context, DungeonTileFeature.StairsUp, center, 24); break;
                case "plate": DrawFloor(context, DungeonTileFeature.PressurePlate, center, 24); break;
                case "pit": DrawFloor(context, DungeonTileFeature.Pit, center, 24); break;
                case "teleporter": DrawFloor(context, DungeonTileFeature.Teleporter, center, 24); break;
                case "forcewall": DrawFloor(context, DungeonTileFeature.WallOfForce, center, 24); break;
                case "chest": case "crystal": DrawGrimrockMarker(context, center, 19, crystal: kind == "crystal"); break;
                default:
                    var wall = kind switch
                    {
                        "button" => DungeonWallFeature.DoorButton, "lever" => DungeonWallFeature.LeverOn,
                        "switch" => DungeonWallFeature.InteractiveObject, "keyhole" => DungeonWallFeature.Keyhole,
                        "niche" => DungeonWallFeature.Niche, "inscription" => DungeonWallFeature.Inscription,
                        "grate" => DungeonWallFeature.DrainGrate, _ => DungeonWallFeature.StonePortal
                    };
                    DrawWallFeature(context, wall, new Point(2, 11), new Point(22, 11), 24);
                    break;
            }
        }
        // Fit the painted bounds, not the original 24-DIP tile. Small Classic
        // glyphs (especially buttons and locks) otherwise look tiny beside sprites.
        Rect ink = image.Bounds;
        const double frame = 24, footprint = 20;
        var normalized = new DrawingGroup();
        using (var context = normalized.Open())
        {
            context.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, frame, frame));
            if (!ink.IsEmpty)
            {
                double scale = footprint / Math.Max(ink.Width, ink.Height);
                context.PushTransform(new MatrixTransform(scale, 0, 0, scale,
                    (frame - ink.Width * scale) / 2 - ink.X * scale,
                    (frame - ink.Height * scale) / 2 - ink.Y * scale));
                context.DrawDrawing(image);
                context.Pop();
            }
        }
        var result = new DrawingImage(normalized);
        result.Freeze();
        return result;
    }

    private static Rect CenteredSpriteRect(Point p, double size) => new(p.X - size * .5, p.Y - size * .5, size, size);
}
