using System.Buffers.Binary;
using WhereAreWe.EyeOfTheBeholder;

// No process attachment or game data is needed; these calls use the production rules.
static DungeonPosition At(int level, int block, int facing)
{
    if (!DungeonPosition.TryDecode(level, block, facing, out var value))
        throw new InvalidOperationException("Bad test position.");
    return value;
}
static void Require(bool expected, string message)
{
    if (!expected) throw new InvalidOperationException(message);
}
var party = At(1, 490, 2);
Require(ScummVmLivePosition.SameMapSample(party, At(1, 490, 2), null, null), "Stable EoB I frame rejected.");
Require(!ScummVmLivePosition.SameMapSample(party, At(1, 491, 2), null, null), "EoB I move mixed with prior map.");
Require(!ScummVmLivePosition.SameMapSample(party, At(1, 490, 1), null, null), "EoB I turn mixed with prior map.");
Require(!ScummVmLivePosition.SameMapSample(party, At(2, 490, 2), null, null), "EoB I level change mixed with prior map.");
Require(!ScummVmLivePosition.SameMapSample(party, party, 5, 6), "Darkmoon clock changed across read.");
Require(ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 1500) &&
    !ScummVmLivePosition.CanHoldPreviousMap(true, 1000, 1501) &&
    !ScummVmLivePosition.CanHoldPreviousMap(false, 1000, 1100), "Previous map retained beyond the safe interval.");
Console.WriteLine("PASS ScummVM snapshot stability (EoB I and II).");

const int cacheOffset = 8522, cacheLength = 24480;
static EobDosLoadMatch.Slot Slot(string name, bool extraTile)
{
    byte[] data = new byte[33101];
    BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(1458), 1);
    BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(1460), 490);
    BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(1462), 2);
    if (extraTile) data[cacheOffset + 70] = 2;
    return new(name, data);
}
var a = Slot("A", false);
var b = Slot("B", true);
byte[] Cache(EobDosLoadMatch.Slot slot) => slot.Bytes.AsSpan(cacheOffset, cacheLength).ToArray();
EobDosLoadMatch.Result Compare(EobDosLoadMatch.Slot selected, params EobDosLoadMatch.Slot[] available)
    => EobDosLoadMatch.Compare(Cache(selected), available, party, darkMoon: false);
Require(Compare(a, a, b).Identity == "A" && Compare(b, a, b).Identity == "B",
    "Same-position EoB I slots lost their different exploration.");
Require(Compare(a, a, a with { Identity = "copy" }).Status == EobDosLoadMatch.Status.Ambiguous,
    "Duplicate EoB I DOS slots must not swap notes.");
Require(Compare(a, a, new("unsupported", new byte[15])).Status == EobDosLoadMatch.Status.NoMatch,
    "Unreadable slot must not be silently excluded.");
Console.WriteLine("PASS EoB I DOS slot matching: same-position distinction, ambiguity and unreadable slot.");
