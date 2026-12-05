#nullable enable
using System.Numerics;

namespace WhereAreWe.EyeOfTheBeholder;

// The filename buffer identifies a slot, not the operation. In particular, a save
// also updates both filenames, and reloading the same slot can leave them unchanged.
internal static class AesopGogSlotSignal
{
    internal const int PairSpacing = 44;
    internal const int LevelCount = 14;
    private const int AllLevels = (1 << LevelCount) - 1;

    // Call once on a settled stream of observations and only for the verified GOG
    // installation's SAVEGAME folder. Masks describe complete, nonempty writes.
    internal static bool IsRestore(int temporaryLevels, int writtenSlots, int activeLevel) =>
        activeLevel is >= 1 and <= LevelCount && writtenSlots == 0 &&
        temporaryLevels == (AllLevels ^ (1 << (activeLevel - 1)));

    internal static bool IsSave(int temporaryLevels, int writtenSlots, int numberedLevels,
        int slot, bool completeItemsWrite, bool directoryWrite) =>
        slot is >= 1 and <= 12 && temporaryLevels == 0 &&
        writtenSlots == (1 << (slot - 1)) && numberedLevels == AllLevels &&
        completeItemsWrite && directoryWrite;

    // -1: no candidate; -2: multiple matching addresses, even if the same slot.
    // Addresses are never persisted across processes.
    internal static int FindSlotPair(ReadOnlySpan<byte> region, out int slot)
    {
        slot = 0;
        int found = -1;
        for (int cursor = 0; cursor <= region.Length - PairSpacing - 12;)
        {
            int relative = region[cursor..].IndexOf("ITEMS_"u8);
            if (relative < 0)
                break;
            int at = cursor + relative;
            cursor = at + 1;
            if (at > region.Length - PairSpacing - 12)
                break;
            if (TryReadSlotPair(region[at..], out int candidate))
            {
                if (found >= 0)
                {
                    slot = 0;
                    return -2;
                }
                found = at;
                slot = candidate;
            }
        }
        return found;
    }

    internal static bool TryReadSlotPair(ReadOnlySpan<byte> bytes, out int slot)
    {
        slot = 0;
        if (bytes.Length < PairSpacing + 12 || !bytes.StartsWith("ITEMS_"u8))
            return false;
        var level = bytes[PairSpacing..];
        if (!level.StartsWith("LVL14_"u8) || !bytes.Slice(6, 2).SequenceEqual(level.Slice(6, 2)) ||
            !bytes.Slice(8, 4).SequenceEqual(".BIN"u8) || !level.Slice(8, 4).SequenceEqual(".BIN"u8))
            return false;
        int tens = bytes[6] - '0', ones = bytes[7] - '0';
        if (tens is < 0 or > 1 || ones is < 0 or > 9 || tens * 10 + ones is < 1 or > 12)
            return false;
        slot = tens * 10 + ones;
        return true;
    }
}
