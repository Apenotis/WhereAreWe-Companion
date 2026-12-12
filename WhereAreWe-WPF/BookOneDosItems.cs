#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WhereAreWe.Wpf;

internal static class BookOneDosItems
{
    // Stock English GOG MM.EXE. Read only the installed file; no game data is shipped.
    private const int Table = 0x19B2A;
    private const int Size = 24;
    private const string GogSha256 = "1172AA67A0B5975471139AF01ADB640CDEEBC84BC06B95F19EE5D81534161922";

    internal record Entry(int Id, string Name, int Forbidden, int Equip, int EquipBonus, int Use,
        int UseBonus, int Charges, int BaseValue, int DamageOrArmor, int Extra)
    {
        internal BookOneGuide.Text Category => Id switch
        {
            <= 60 => new("Einhändige Nahkampfwaffe", "One-handed melee weapon"),
            <= 85 => new("Fernkampfwaffe", "Ranged weapon"),
            <= 120 => new("Zweihändige Nahkampfwaffe", "Two-handed melee weapon"),
            <= 155 => new("Rüstung", "Armor"),
            <= 170 => new("Schild", "Shield"),
            _ => new("Sonstiges", "Miscellaneous")
        };
    }

    internal static Entry[] Read(string? path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || new FileInfo(path) is not { Exists: true, Length: 119264 }) return [];
            var bytes = File.ReadAllBytes(path);
            if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(GogSha256, StringComparison.Ordinal)) return [];
            var records = new Entry[254]; // ID 255 is the unused-item placeholder.
            for (int i = 0; i < records.Length; i++)
            {
                var raw = bytes.AsSpan(Table + i * Size, Size);
                records[i] = new(i + 1, Encoding.ASCII.GetString(raw[..14]).Trim(), raw[14], raw[15],
                    raw[16], raw[17], raw[18], raw[19], BinaryPrimitives.ReadUInt16BigEndian(raw[20..22]),
                    raw[22], raw[23]);
            }
            return records;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { return []; }
    }

    internal static BookOneGuide.Text? Attribute(int value) => value switch
    {
        0x15 or 0x16 => new("Intellekt", "Intellect"),
        0x17 or 0x18 => new("Stärke", "Might"),
        0x19 or 0x1a => new("Charisma", "Personality"),
        0x1b or 0x1c => new("Ausdauer", "Endurance"),
        0x1d or 0x1e => new("Geschwindigkeit", "Speed"),
        0x1f or 0x20 => new("Genauigkeit", "Accuracy"),
        0x21 or 0x22 => new("Glück", "Luck"),
        0x23 or 0x24 => new("Erfahrungsstufe", "Experience level"),
        0x25 => new("Alter", "Age"),
        0x2b => new("Zauberpunkte", "Spell points"),
        0x30 => new("Zauberstufe", "Spell level"),
        0x31 => new("Edelsteine", "Gems"),
        0x3c => new("Rüstungsklasse", "Armor class"),
        0x3e => new("Nahrung", "Food"),
        0x58 or 0x59 => new("Magieresistenz", "Magic resistance"),
        0x5a or 0x5b => new("Feuerresistenz", "Fire resistance"),
        0x5c or 0x5d => new("Kälteresistenz", "Cold resistance"),
        0x5e or 0x5f => new("Blitzresistenz", "Electricity resistance"),
        0x60 or 0x61 => new("Säureresistenz", "Acid resistance"),
        0x62 or 0x63 => new("Furchtresistenz", "Fear resistance"),
        0x64 or 0x65 => new("Giftresistenz", "Poison resistance"),
        0x66 or 0x67 => new("Schlafresistenz", "Sleep resistance"),
        0x6c => new("Diebeskunst", "Thievery"),
        _ => null
    };
}
