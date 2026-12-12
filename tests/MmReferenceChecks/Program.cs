using System.Xml.Linq;
using WhereAreWe.Wpf;

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static XElement Open(string name)
{
    using var stream = typeof(Program).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"Missing {name} resource.");
    return XElement.Load(stream);
}

static int Field(XElement element, string name) =>
    (int?)element.Attribute(name) ?? throw new InvalidDataException($"Missing map-book attribute {name}.");

var mm3 = Open("Mm3Maps.xml");
var xeen = Open("XeenMaps.xml");
var legend = mm3.Elements("Sheet").Single(sheet => Field(sheet, "gameIndex") == -1);
var names = new Dictionary<MmReferenceEdgeKind, string>
{
    [MmReferenceEdgeKind.OneWay] = "One-Way",
    [MmReferenceEdgeKind.Portcullis] = "Portcullis",
    [MmReferenceEdgeKind.BashableWall] = "Bashable wall"
};
foreach (var entry in legend.Element("Icons")!.Elements("Icon"))
{
    if (MmReferenceEdge.FromIcon(Field(entry, "id")) is not { } kind ||
        Field(entry, "x") != 1)
        continue;
    int row = Field(entry, "y");
    Require(legend.Element("Notes")!.Elements("Note").Any(note =>
        Field(note, "x") == 1 && Field(note, "y") == row &&
        note.Value.StartsWith(names[kind], StringComparison.Ordinal)),
        $"Map-book legend does not corroborate {kind}.");
    names.Remove(kind);
}
Require(names.Count == 0, "One or more reference kinds had no checked-in source evidence.");
foreach (int generic in new[] { -1, 4, 9, 10, 11, 12, 99 })
    Require(MmReferenceEdge.FromIcon(generic) == null, $"Non-edge icon {generic} misclassified.");

foreach (var book in new[] { mm3, xeen })
{
    var locations = book.Elements("Sheet").Where(sheet => Field(sheet, "gameIndex") > 0)
        .SelectMany(sheet => (sheet.Element("Icons")?.Elements("Icon") ?? []).Where(icon =>
            Field(icon, "x") > 0 && Field(icon, "x") < Field(sheet, "width") - 1 &&
            Field(icon, "y") > 0 && Field(icon, "y") < Field(sheet, "height") - 1))
        .Select(icon => (Kind: MmReferenceEdge.FromIcon(Field(icon, "id")), Side: Field(icon, "dir") - 1))
        .Where(entry => entry.Kind != null).ToArray();
    Require(locations.All(entry => entry.Side is >= 0 and < 4), "Invalid direction in a reference icon.");
    foreach (var kind in Enum.GetValues<MmReferenceEdgeKind>())
    {
        Require(locations.Any(entry => entry.Kind == kind), $"Missing {kind} in checked-in reference maps.");
        Console.WriteLine($"{(book == mm3 ? "MM III" : "Xeen")}: {locations.Count(entry => entry.Kind == kind)} {kind} faces.");
    }
}

foreach (int width in new[] { 32, 96 })
{
    int tile = width * 3 + 5;
    for (int side = 0; side < 4; side++)
    {
        var (dx, dy) = MmReferenceEdge.Outward(side);
        Require((dx, dy) == new[] { (0, -1), (1, 0), (0, 1), (-1, 0) }[side],
            "One-way arrow points the wrong way.");
        int adjacent = tile + dx + dy * width;
        Require(MmReferenceEdge.PhysicalEdge(tile, side, width) ==
            MmReferenceEdge.PhysicalEdge(adjacent, (side + 2) % 4, width),
            "Paired two-sided barrier would render twice.");
    }
}
foreach (var kind in Enum.GetValues<MmReferenceEdgeKind>())
    Require(MmReferenceEdge.Label(kind, false).Contains("(Kartenbuch)") &&
        MmReferenceEdge.Label(kind, true).Contains("(map book)"), "Missing reference-only bilingual caption.");

Console.WriteLine("PASS MM III / Xeen reference classification, cardinal arrows, paired barriers, DE/EN captions.");
