namespace WhereAreWe.Wpf;

internal static class WallOrnaments
{
    // Positions along the edge and depth into the space outside it, in tile units.
    private static readonly (double StartX, double EndX, double Depth)[] EngravingCuts =
    [
        (.04, .18, .16), (.18, .34, .25),
        (.37, .51, .17), (.52, .68, .25),
        (.71, .85, .16), (.82, .98, .24)
    ];

    private static readonly (double StartX, double EndX, double Depth)[] AshlarBlocks =
    [
        (.02, .22, .25), (.27, .47, .23), (.52, .72, .21), (.77, .98, .19)
    ];

    internal static ReadOnlySpan<(double StartX, double EndX, double Depth)> Engraving => EngravingCuts;
    internal static ReadOnlySpan<(double StartX, double EndX, double Depth)> Ashlar => AshlarBlocks;
}
