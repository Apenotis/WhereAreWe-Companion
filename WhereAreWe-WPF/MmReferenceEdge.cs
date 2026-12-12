#nullable enable
namespace WhereAreWe.Wpf;

internal enum MmReferenceEdgeKind { OneWay, Portcullis, BashableWall }

internal static class MmReferenceEdge
{
    // MM III's map-book legend explicitly describes all three IDs. Xeen uses
    // the same format, including matching pairs of entries for physical barriers.
    internal static MmReferenceEdgeKind? FromIcon(int id) => id switch
    {
        2 => MmReferenceEdgeKind.OneWay,
        6 => MmReferenceEdgeKind.Portcullis,
        7 => MmReferenceEdgeKind.BashableWall,
        _ => null
    };

    internal static string Label(MmReferenceEdgeKind kind, bool english) => kind switch
    {
        MmReferenceEdgeKind.OneWay => english ? "One-way passage (map book)" : "Einwegpassage (Kartenbuch)",
        MmReferenceEdgeKind.Portcullis => english ? "Portcullis (map book)" : "Fallgitter (Kartenbuch)",
        _ => english ? "Bashable wall (map book)" : "Aufbrechbare Wand (Kartenbuch)"
    };

    internal static (int X, int Y, bool Vertical) PhysicalEdge(int block, int side, int width) =>
        (block % width + (side == 1 ? 1 : 0), block / width + (side == 2 ? 1 : 0), (side & 1) != 0);

    internal static (int X, int Y) Outward(int side) => side switch
    {
        0 => (0, -1),
        1 => (1, 0),
        2 => (0, 1),
        3 => (-1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(side))
    };
}
