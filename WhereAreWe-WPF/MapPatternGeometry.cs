namespace WhereAreWe.Wpf;

internal static class MapPatternGeometry
{
    // Along the wall, then outward, in fractions of a tile.
    private static readonly (double X, double Y)[] Dots =
    [
        (.10, .05), (.30, .12), (.50, .08), (.70, .15), (.90, .03)
    ];

    // Tile-relative coordinates start at the upper left and increase downwards.
    private static readonly (double X, double Y)[] Cobble =
    [
        (.25, .16), (.75, .16), (.87, .28), (.87, .72),
        (.75, .84), (.25, .84), (.13, .72), (.13, .28)
    ];

    private static readonly (double X, double Y)[] Crosses =
    [
        (.50, .50), (.30, .60), (.70, .40)
    ];

    internal static ReadOnlySpan<(double X, double Y)> BorderDots => Dots;
    internal static ReadOnlySpan<(double X, double Y)> CobbleOutline => Cobble;
    internal static ReadOnlySpan<(double X, double Y)> WayCrosses => Crosses;
}
