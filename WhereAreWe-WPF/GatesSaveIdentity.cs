#nullable enable
using System.Security.Cryptography;

namespace WhereAreWe.Wpf;

// Original GOG DOS ROSTER.DAT layout, cross-checked against native inn
// saves and DOSBox memory. MM2 does not have a general location save slot.
internal static class GatesSaveIdentity
{
    internal const int FileSize = 8293;
    internal const int CharacterBytes = 6240;
    internal const int CartographyFileOffset = 6308;
    internal const int CartographyMemoryOffset = 6252;
    internal const int CartographyBytes = 60 * 32;
    internal const int MemorySize = CartographyMemoryOffset + CartographyBytes;
    internal const int PartyFileOffset = 6280;

    internal static string? Match(ReadOnlySpan<byte> file, ReadOnlySpan<byte> memory,
        ReadOnlySpan<byte> selection, ReadOnlySpan<byte> rescued = default)
    {
        if (file.Length != FileSize || memory.Length != MemorySize || selection.Length != 17 ||
            !file[..CharacterBytes].SequenceEqual(memory[..CharacterBytes]) ||
            !file.Slice(CartographyFileOffset, CartographyBytes)
                .SequenceEqual(memory.Slice(CartographyMemoryOffset, CartographyBytes)))
            return null;

        int count = selection[16];
        if (count is < 1 or > 8 || file[PartyFileOffset + 16] != count || file[PartyFileOffset + 17] != 0)
            return null;
        ulong seen = 0;
        for (int i = 0; i < count; i++)
        {
            int id = selection[i * 2];
            if (id >= 48 || (seen & (1UL << id)) != 0 ||
                (id >= 24 && (rescued.Length != 24 || rescued[id - 24] != 1)) ||
                file[PartyFileOffset + i * 2] != id || file[PartyFileOffset + i * 2 + 1] != 0)
                return null;
            seen |= 1UL << id;
        }
        for (int i = count; i < 8; i++)
            if (file[PartyFileOffset + i * 2] != 0xff || file[PartyFileOffset + i * 2 + 1] != 0xff)
                return null;
        return Convert.ToHexString(SHA256.HashData(file));
    }
}
