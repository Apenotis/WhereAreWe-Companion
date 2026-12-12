using System.Security.Cryptography;

namespace WhereAreWe.EyeOfTheBeholder;

// The GOG build uses AESOP/32. The probe never treats static geometry as exploration.
internal static class AesopGogLiveMap
{
    internal const int MapFromPosition = 0x69DF;
    internal const int RelocatedMapFromPosition = 0x6523;
    internal const int MapSize = 32 * 32;
    internal static ReadOnlySpan<byte> Anchor => [
        0xff, 0x00, 0x00, 0x01, 0x20, 0x00, 0x21, 0x00, 0x22, 0x00, 0x23, 0x00,
        0xff, 0xff, 0xff, 0xff, 0xff, 0xff
    ];
    internal static int SnapshotSize => Anchor.Length + MapFromPosition + MapSize;

    // SHA-256 of each 1 KiB map in the verified GOG EYE.RES, not embedded game data.
    private static readonly string[] MapHashes = [
        "F60D3E1D5BE01F36DAB7D2BB22EA29A01BB9E4B54D462AE4EB888839416F38A3",
        "9340B52BB6BB4EB6922A3EDBBFD06DBFE354733A6BC2625E9D349FA8AD07A919",
        "6557B4026E3B36FE30F1250047BD7A17F300680EC58D923831323206E3B607EA",
        "C6B9D36CD876A5F76DC6C236BCA5CC87D77A54462176887E7B5AFAF3F43D14C9",
        "CA2237DCF81B35984E1778C78C1DFB8FC3F6393845A9D4D4CF5AAD27FF5CCAFD",
        "36101580DB182E849F3F77A4A0F33AD33B43BDB0F324F6CF2CAF4E49DE140912",
        "38E7FAE62A901D7CF75F1F8D7194780B404134631E298030812C5E0D1970A5DB",
        "5EB56C8509F349797A4AC1CE1E0B39EA5FE241CB184FA9D98C9E5E5EB3308D59",
        "0B6838CEB5A562A0D1A7042D147B94C151BFB1447854EEE249B7D572F0161A1E",
        "9A7C04D9915224706E598727ED287BA38DC03CC660394F990F3B112C3BA9662B",
        "8E3A504330B0CB807F4B3A0DDC39669DF300246847C295B1F0400A4D9EEA955C",
        "E8469C76682D11D3F89A80F5865BDEABAF0E9241CF6B83A0E994D8D550A03610",
        "13BBD7852D37D6952D83FA6BBC229C1BBE026959E934DA702BBD625D2F6B78BA",
        "23C83A454461100F8CC34CBFAA8C6303ECBD0A38C9291665590948688A1938D0",
    ];

    internal static bool MatchesMap(int level, ReadOnlySpan<byte> cells) =>
        level >= 1 && level <= MapHashes.Length && cells.Length == MapSize &&
        Convert.ToHexString(SHA256.HashData(cells)).Equals(MapHashes[level - 1], StringComparison.Ordinal);

    internal static bool TryRead(ReadOnlySpan<byte> snapshot, out DungeonPosition position) =>
        TryRead(snapshot, out position, out _);

    internal static bool TryRead(ReadOnlySpan<byte> snapshot, out DungeonPosition position, out int mapOffset)
    {
        position = null;
        mapOffset = -1;
        if (snapshot.Length < SnapshotSize || !snapshot.StartsWith(Anchor))
            return false;
        int i = Anchor.Length;
        int x = snapshot[i], y = snapshot[i+1], direction = snapshot[i+2], level = snapshot[i+3];
        if (x >= 32 || y >= 32 || direction >= 4 || level < 1 || level > MapHashes.Length)
            return false;
        int block = y * 32 + x;
        int standard = i + MapFromPosition;
        int relocated = i + RelocatedMapFromPosition;
        bool standardMatch = HasPositionOnMap(snapshot, standard, level, block);
        // After a native area transition, both the graveyard and tomb have been
        // observed with the relocated layout. Keep exact map and position checks.
        bool relocatedMatch = HasPositionOnMap(snapshot, relocated, level, block);
        if (standardMatch == relocatedMatch ||
            !DungeonPosition.TryDecode(level, block, direction, out position, MapHashes.Length))
            return false;
        mapOffset = standardMatch ? standard : relocated;
        return true;
    }

    private static bool HasPositionOnMap(ReadOnlySpan<byte> snapshot, int offset, int level, int block)
    {
        var cells = snapshot.Slice(offset, MapSize);
        return cells[block] == 0xff && MatchesMap(level, cells);
    }

    // -1: no candidate; -2: ambiguous. Never select one of several live candidates.
    internal static int FindSnapshot(ReadOnlySpan<byte> region)
    {
        int found = -1;
        for (int cursor = 0; cursor <= region.Length - SnapshotSize;)
        {
            int relative = region[cursor..].IndexOf(Anchor);
            if (relative < 0 || relative > region.Length - cursor - SnapshotSize)
                break;
            int at = cursor + relative;
            if (TryRead(region[at..], out _))
            {
                if (found >= 0)
                    return -2;
                found = at;
            }
            cursor = at + 1;
        }
        return found;
    }
}
