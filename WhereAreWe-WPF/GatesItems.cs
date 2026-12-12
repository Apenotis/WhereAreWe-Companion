#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WhereAreWe.Wpf;

internal static class GatesItems
{
    // DOS layout corroborated by the MIT WhereAreWe MM2ItemList. Only supported
    // GOG data is read, and only from the user's installation. Do not copy it.
    private const string GogHash = "74E596B45654540F751D1A384ED721F7BB4D399CACF9F900FC332F8BD4E8DDF2";
    internal record Entry(int Id, string Name, int Forbidden, int Equip, int Use, int Rating, int Gold);
    internal static Entry[] Read(string? folder)
    {
        if (folder == null) return [];
        try
        {
            string path = Path.Combine(folder, "ITEMS.DAT");
            if (new FileInfo(path).Length != 256 * 20) return [];
            return Decode(File.ReadAllBytes(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { return []; }
    }

    internal static Entry[] Decode(ReadOnlySpan<byte> table)
    {
        if (table.Length != 256 * 20 || Convert.ToHexString(SHA256.HashData(table)) != GogHash) return [];
        var result = new List<Entry>(255);
        for (int id = 1; id <= 255; id++)
        {
            var row = table.Slice(id * 20, 20);
            string name = Encoding.ASCII.GetString(row[..12]).TrimEnd(' ', '\0');
            if (name.Length == 0 || name.Equals("BLANK", StringComparison.OrdinalIgnoreCase)) continue;
            result.Add(new(id, name, row[13], row[14], row[15], row[16],
                BinaryPrimitives.ReadUInt16LittleEndian(row[18..])));
        }
        return result.ToArray();
    }

    internal static string Describe(Entry item, bool en)
    {
        string L(string de, string english) => en ? english : de;
        bool weapon = item.Id is >= 1 and <= 110;
        bool armor = item.Id is >= 115 and <= 159;
        string type = item.Id switch
        {
            <= 65 => L("Einhändige Nahkampfwaffe", "One-handed melee weapon"),
            <= 91 => L("Zweihändige Nahkampfwaffe", "Two-handed melee weapon"),
            <= 110 => L("Fernkampfwaffe", "Ranged weapon"),
            <= 114 or 213 => L("Schlüssel", "Key"),
            <= 126 => L("Schild", "Shield"),
            <= 154 => L("Rüstung", "Armor"),
            <= 159 => L("Helm", "Helmet"),
            _ => L("Sonstiges", "Miscellaneous")
        };
        var parts = new List<string> { type, L($"Grundwert: {item.Gold} Gold", $"Base value: {item.Gold} gold") };
        if (weapon && item.Rating > 0) parts.Add(L($"Grundschaden: 1–{item.Rating}", $"Base damage: 1–{item.Rating}"));
        if (armor) parts.Add(L($"Rüstungswert: {item.Rating}", $"Armor rating: {item.Rating}"));
        if (item.Equip == 0xf0) parts.Add(L("Nicht ausrüstbar", "Cannot be equipped"));
        else if ((item.Equip & 15) > 0)
        {
            var names = en ? EquipEn : EquipDe;
            parts.Add(L("Anlegen:", "Equip:") + $" +{item.Equip & 15} {names[item.Equip >> 4]}");
        }
        var allowed = (en ? ClassEn : ClassDe).Where((_, i) => (item.Forbidden & (1 << i)) == 0).ToArray();
        if (allowed.Length > 0 && allowed.Length < 8)
            parts.Add(L("Klassen: ", "Classes: ") + string.Join(", ", allowed));
        if (item.Id == 213)
            parts.Add(L("Passierschlüssel für Burgen; in Woodhaven im Original bestätigt.",
                "Castle pass; confirmed at Woodhaven in the original game."));
        if ((item.Use & 128) != 0)
        {
            int spell = (item.Use & 127) - 1;
            if (spell >= 0 && spell < GatesSpells.All.Length)
            {
                var s = GatesSpells.All[spell];
                parts.Add(L("Anwenden: ", "Use: ") + s.Name + $" ({s.Level}/{s.Number}). " + (en ? s.En : s.De));
            }
        }
        else if (item.Use != 0)
        {
            int stat = item.Use >> 4;
            var names = en ? UseEn : UseDe;
            if (stat < names.Length && names[stat] != null)
                parts.Add(L("Anwenden:", "Use:") + $" +{(item.Use & 15) * (stat == 0 ? 256 : 1)} {names[stat]}");
        }
        return string.Join(" · ", parts);
    }

    private static readonly string[] ClassDe = ["Barbar", "Ninja", "Dieb", "Magier", "Kleriker", "Bogenschütze", "Paladin", "Ritter"];
    private static readonly string[] ClassEn = ["Barbarian", "Ninja", "Robber", "Sorcerer", "Cleric", "Archer", "Paladin", "Knight"];
    private static readonly string[] EquipDe = ["Stärke", "Intellekt", "Persönlichkeit", "Tempo", "Genauigkeit", "Glück",
        "Magiewiderstand", "Feuerwiderstand", "Blitzwiderstand", "Kältewiderstand", "Energiewiderstand", "Schlafwiderstand",
        "Giftwiderstand", "Säurewiderstand", "Diebeskunst", "Rüstung"];
    private static readonly string[] EquipEn = ["Might", "Intellect", "Personality", "Speed", "Accuracy", "Luck",
        "Magic resistance", "Fire resistance", "Electricity resistance", "Cold resistance", "Energy resistance", "Sleep resistance",
        "Poison resistance", "Acid resistance", "Thievery", "Armor"];
    private static readonly string?[] UseDe = ["maximale TP", "Stärke", "Tempo", "Genauigkeit", null, "Stufe", "Zauberstufe"];
    private static readonly string?[] UseEn = ["maximum HP", "Might", "Speed", "Accuracy", null, "level", "spell level"];
}
