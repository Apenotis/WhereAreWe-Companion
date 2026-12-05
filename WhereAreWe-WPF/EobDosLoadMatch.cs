#nullable enable
using System.Buffers.Binary;

namespace WhereAreWe.EyeOfTheBeholder;

// The native level cache can narrow the candidates after a separately
// established load event. This resolver cannot itself establish a load.
internal static class EobDosLoadMatch
{
    internal sealed record Slot(string Identity, byte[] Bytes);
    internal enum Status { NoMatch, Unique, Ambiguous }
    internal sealed record Result(Status Status, string? Identity);

    internal static Result Compare(ReadOnlySpan<byte> cache, IReadOnlyList<Slot> slots,
        DungeonPosition observedPosition, bool darkMoon)
    {
        int length = darkMoon ? 36210 : 24480;
        if (cache.Length != length)
            return new(Status.NoMatch, null);

        int payload = darkMoon ? 10582 : 8522;
        int positionOffset = darkMoon ? 2090 : 1458;
        int blockOffset = positionOffset + (darkMoon ? 4 : 2);
        int expectedBytes = darkMoon ? 46891 : 33101;
        // An unreadable/unsupported effective slot must not be silently excluded:
        // it might be precisely the slot the game just opened.
        if (slots.Any(slot => string.IsNullOrEmpty(slot.Identity) || slot.Bytes.Length != expectedBytes))
            return new(Status.NoMatch, null);
        string? match = null;
        foreach (var slot in slots)
        {
            var bytes = slot.Bytes.AsSpan();
            if (BinaryPrimitives.ReadUInt16LittleEndian(bytes[positionOffset..]) != observedPosition.Level
                || BinaryPrimitives.ReadUInt16LittleEndian(bytes[blockOffset..]) != observedPosition.Block
                || BinaryPrimitives.ReadUInt16LittleEndian(bytes[(blockOffset + 2)..]) != (int)observedPosition.Facing
                || !bytes.Slice(payload, length).SequenceEqual(cache))
                continue;
            if (match != null && !string.Equals(match, slot.Identity, StringComparison.Ordinal))
                return new(Status.Ambiguous, null);
            match = slot.Identity;
        }
        return match != null ? new(Status.Unique, match) : new(Status.NoMatch, null);
    }
}

