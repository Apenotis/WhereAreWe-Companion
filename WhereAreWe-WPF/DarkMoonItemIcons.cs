#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// Private, in-memory display of the user's own VGA data. No original sprites are distributed.
internal static class DarkMoonItemIcons
{
    // Byte-identical atlas and Catacombs palette in the checked GOG DE/EN editions.
    private const string AtlasSha = "D8B22F00C1D6B115CEF6F2B1D656C8CD4A7D3DAB672AF6B8F98AD8D5C3FFA879";
    private const string GermanItemsSha = "471917CB7840CF5312C964E01DD4EB7B0C1307E9E2486850BD74FC8E2D41D9C3";
    private const string EnglishItemsSha = "09F52D5DFDE62B8EC8630EFA57734A2F4E45F029E6F58DCC3D4ABF16EEDAAAD1";
    private const string ItemTypesSha = "D3EBE4019A463C18CBB4B8C11D1C724D29C9DC5AD763B99E68E103BE3E184DF9";
    internal sealed record OriginalName(string Name, BitmapSource? Art, string? GermanUse, string? EnglishUse,
        IReadOnlyList<(string German, string English)> Variants);
    private sealed class NameData
    {
        internal readonly HashSet<int> Slots = [];
        internal readonly HashSet<int> Uses = [];
        internal readonly HashSet<(string German, string English)> Variants = [];
    }
    internal sealed record OriginalCatalog(bool English, IReadOnlyList<OriginalName> Names);
    private const string PaletteSha = "491221148555FF4922881C80C1E4AAA7A367A076A85B3974E571312395B99A57";

    // English guide key → original ITEM.DAT icon slot (both DE and EN).
    // Soul/Heart/Body gems and the two amulets also share icons in the game.
    private static readonly IReadOnlyDictionary<string, int> Slots = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["Grey Key"] = 48, ["Skull Key"] = 89, ["Dark Moon Key"] = 90, ["Crystal Key"] = 60,
        ["Shell Key"] = 47, ["Soul Gem"] = 95, ["Heart Gem"] = 95, ["Body Gem"] = 95,
        ["Jhonas' Cloak"] = 17, ["Copper Key"] = 49, ["Tropelet Seed"] = 98,
        ["Eye of Talon"] = 69, ["Hilt of Talon"] = 70, ["Talon's Tongue"] = 100,
        ["Stone Gem"] = 59, ["Stone Dagger"] = 62, ["Crystal Hammer"] = 101,
        ["Polished Shield"] = 24, ["Amulet of Life"] = 110, ["Amulet of Death"] = 110
    };

    internal static IReadOnlyDictionary<string, BitmapSource> Load(string atlasPath)
    {
        var result = new Dictionary<string, BitmapSource>(StringComparer.Ordinal);
        try
        {
            if (ReadAtlas(atlasPath) is not { } assets) return result;
            var (pixels, palette) = assets;
            var decoded = new Dictionary<int, BitmapSource>();
            foreach (var (name, slot) in Slots)
            {
                if (!decoded.TryGetValue(slot, out var icon))
                {
                    if (DecodeTile(pixels, palette, slot) is not { } tile) continue;
                    icon = tile;
                    decoded.Add(slot, icon);
                }
                result.Add(name, icon);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            // Unsupported or unavailable local assets never break the text catalogue.
        }
        return result;
    }

    internal static OriginalCatalog? LoadOriginalCatalog(string atlasPath)
    {
        try
        {
            if (ReadAtlas(atlasPath) is not { } assets ||
                Path.GetDirectoryName(atlasPath) is not { Length: > 0 } dir)
                return null;
            var itemPath = Path.Combine(dir, "ITEM.DAT");
            var data = ReadKnown(itemPath, 10385, GermanItemsSha);
            bool english = data is null;
            data ??= ReadKnown(itemPath, 10385, EnglishItemsSha);
            if (data is null) return null;
            const int recordSize = 14, nameSize = 35, iconSlots = 112;
            int itemCount = BinaryPrimitives.ReadUInt16LittleEndian(data);
            if (itemCount != 434) return null;
            int namesAt = 2 + itemCount * recordSize;
            int nameCount = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(namesAt));
            if (nameCount != 123 || namesAt + 2 + nameCount * nameSize != data.Length) return null;
            var names = new string[nameCount];
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var dos = Encoding.GetEncoding(437);
            for (int i = 0; i < nameCount; i++)
            {
                var chunk = data.AsSpan(namesAt + 2 + i * nameSize, nameSize);
                int terminator = chunk.IndexOf((byte)0);
                names[i] = dos.GetString(terminator < 0 ? chunk : chunk[..terminator]).Trim();
            }
            byte[]? types = null;
            // Keep the names and sprites even if this optional file is absent.
            var typePath = Path.Combine(dir, "ITEMTYPE.DAT");
            if (File.Exists(typePath)) types = ReadKnown(typePath, 1026, ItemTypesSha);
            const int typeCount = 64, typeSize = 16, useOffset = 14;
            var nameSlots = new Dictionary<string, NameData>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < itemCount; i++)
            {
                int offset = 2 + i * recordSize;
                int unid = data[offset], identified = data[offset + 1], slot = data[offset + 3];
                if (unid >= nameCount || identified >= nameCount || slot >= iconSlots) continue;
                string name = names[identified];
                if (string.IsNullOrEmpty(name) || name.Equals("NULL", StringComparison.OrdinalIgnoreCase))
                    name = names[unid];
                if (string.IsNullOrEmpty(name) || name.Equals("NULL", StringComparison.OrdinalIgnoreCase)) continue;
                if (!nameSlots.TryGetValue(name, out var seen))
                    nameSlots[name] = seen = new NameData();
                seen.Slots.Add(slot);
                int type = data[offset + 4];
                int typeOffset = 2 + type * typeSize;
                int useCode = types is not null && type < typeCount ? types[typeOffset + useOffset] & 0x7f : -1;
                seen.Uses.Add(useCode);
                if (useCode >= 0 && Variant(types!.AsSpan(typeOffset, typeSize), useCode, (sbyte)data[offset + 13]) is { } variant)
                    seen.Variants.Add(variant);
            }
            var decoded = new Dictionary<int, BitmapSource?>();
            var (pixels, palette) = assets;
            var result = new List<OriginalName>();
            foreach (var (name, info) in nameSlots)
            {
                BitmapSource? image = null;
                if (info.Slots.Count == 1)
                {
                    int slot = info.Slots.Single();
                    if (!decoded.TryGetValue(slot, out image)) decoded[slot] = image = DecodeTile(pixels, palette, slot);
                }
                var use = info.Uses.Select(CommonUsage).Distinct().ToArray();
                var (de, en) = use.Length == 1 ? use[0] : default;
                result.Add(new OriginalName(name, image, de, en, info.Variants.OrderBy(x => x.English, StringComparer.Ordinal).ToArray()));
            }
            return new OriginalCatalog(english, result);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            return null;
        }
    }

    // Conservative grouping based on original type data and the engine's use dispatch.
    // Codes that defer to scripts or do not establish the item's function remain text-only.
    private static (string? German, string? English) CommonUsage(int code) => code switch
    {
        0 or 16 => ("Ausrüstung: wird getragen.", "Equipment: worn."),
        1 => ("Nahkampf-Kategorie der Spieldaten.", "Melee category in the game data."),
        2 => ("Wurfwaffen-/Munitionskategorie der Spieldaten.", "Thrown weapon / ammunition category in the game data."),
        3 => ("Fernwaffe: benötigt passende Munition.", "Ranged weapon: requires matching ammunition."),
        5 => ("Öffnet die Zauberauswahl für Magier.", "Opens the mage spell selection."),
        6 => ("Öffnet die Zauberauswahl eines göttlichen Zauberwirkers.", "Opens a divine caster's spell selection."),
        7 => ("Verpflegung. Die genaue Wirkung hängt vom Zustand ab.", "Food. The exact effect depends on its condition."),
        9 or 10 => ("Gehört zur Zauberrollen-Kategorie; der Inhalt hängt vom Exemplar ab.", "Uses the spell-scroll category; contents depend on the instance."),
        11 => ("Lesedokument: zeigt beim Benutzen Text oder eine Karte.", "Readable document: displays text or a map when used."),
        14 => ("Trank: Wirkung abhängig von der Variante.", "Potion: effect depends on the variant."),
        18 => ("Zauberstab: Wirkung abhängig von der Variante.", "Wand: effect depends on the variant."),
        19 => ("Horn: kann im Spiel geblasen werden.", "Horn: can be blown in the game."),
        20 => ("Anwendbares Amulett: Wirkung abhängig von der Variante.", "Usable amulet: effect depends on the variant."),
        _ => default
    };

    private static (string German, string English)? Variant(ReadOnlySpan<byte> type, int use, int value)
    {
        static string Sign(int n) => n >= 0 ? $"+{n}" : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (use is 1 or 2 && type[7] is >= 1 and <= 6 && type[8] is >= 2 and <= 20 &&
            type[10] is >= 1 and <= 6 && type[11] is >= 2 and <= 20)
        {
            // Use the dataset's two damage dice and label their record modifier separately:
            // engine options, character bonuses, ammunition and critical effects are not included.
            int inc = (sbyte)type[9];
            string Add(int n) => n == 0 ? "" : Sign(n);
            return ($"Schadensbasis: {type[7]}W{type[8]}{Add(inc)} / {type[10]}W{type[11]} gegen große Gegner; Gegenstandswert {Sign(value)}.",
                $"Damage data: {type[7]}d{type[8]}{Add(inc)} / {type[10]}d{type[11]} against large foes; item modifier {Sign(value)}.");
        }
        int armor = (sbyte)type[4];
        if (use == 0 && armor is >= -10 and <= -1 && value is >= -10 and <= 10)
            return ($"Rüstungsklassen-Daten: Basis {armor}; Gegenstandswert {Sign(value)} (niedrigere RK ist besser).",
                $"Armor class data: base {armor}; item modifier {Sign(value)} (lower AC is better).");
        if (use == 14)
            return value switch
            {
                0 => ("Stärketrank: setzt Stärke vorübergehend auf 22.", "Strength potion: temporarily sets Strength to 22."),
                1 => ("Heiltrank: stellt 2W4+2 Trefferpunkte wieder her.", "Healing potion: restores 2d4+2 hit points."),
                2 => ("Starker Heiltrank: stellt 3W8+3 Trefferpunkte wieder her.", "Greater healing potion: restores 3d8+3 hit points."),
                4 => ("Nahrungstrank: füllt den Nahrungsvorrat der Figur.", "Nourishment potion: fills the character's food meter."),
                5 => ("Trank der Schnelligkeit: macht die Figur vorübergehend schneller.", "Speed potion: makes the character faster for a limited time."),
                6 => ("Unsichtbarkeitstrank: macht die Figur unsichtbar.", "Invisibility potion: makes the character invisible."),
                7 => ("Gegengift: neutralisiert Gift.", "Antidote: neutralizes poison."),
                _ => null
            };
        if (use == 18 && value == 0)
            return ("Leere Variante: löst keinen Zauber aus.", "Empty variant: casts no spell.");
        if (use is 9 or 10 or 18)
        {
            // Darkmoon DOS dispatch uses global spell IDs for both scroll classes. A wand
            // maps its own value through the original wand type table before casting.
            // Zero is a sentinel; unknown/unused IDs are intentionally not guessed.
            int spellId = use == 18 ? value switch { 1 => 17, 6 => 4, 7 => 12, _ => -1 } : value;
            string? name = spellId switch
            {
                3 => "Detect Magic", 4 => "Magic Missile", 6 => "Shocking Grasp",
                7 => "Blur", 9 => "Improved Identify", 10 => "Invisibility", 12 => "Dispel Magic",
                13 => "Fireball", 14 => "Haste", 16 => "Invisibility, 10' Radius",
                17 => "Lightning Bolt", 19 => "Fear", 20 => "Ice Storm", 21 => "Improved Invisibility",
                22 => "Remove Curse", 23 => "Cone of Cold", 24 => "Hold Monster", 25 => "Wall of Force",
                26 => "Disintegrate", 27 => "Flesh to Stone", 28 => "Stone to Flesh", 29 => "True Seeing",
                43 => "Create Food & Water", 49 => "Cure Serious Wounds", 50 => "Neutralize Poison", 55 => "Raise Dead",
                _ => null
            };
            string arcana = spellId < 33 ? "Mage" : "Cleric";
            if (name is not null && EobSpellLibraryData.ForGame(2).SingleOrDefault(x => x.EnglishName == name && x.Arcana == arcana) is { } spell)
                return ($"Zaubervariante: {spell.GermanName}. {spell.GermanEffect}",
                    $"Spell variant: {spell.EnglishName}. {spell.EnglishEffect}");
        }
        return null;
    }

    private static (byte[] Pixels, byte[] Palette)? ReadAtlas(string atlasPath)
    {
        if (!string.Equals(Path.GetFileName(atlasPath), "ITEMICN.CPS", StringComparison.OrdinalIgnoreCase) ||
            Path.GetDirectoryName(atlasPath) is not { Length: > 0 } dir)
            return null;
        var atlas = ReadKnown(atlasPath, 11056, AtlasSha);
        var palette = ReadKnown(Path.Combine(dir, "DUNG.PAL"), 768, PaletteSha);
        if (atlas is null || palette is null ||
            BinaryPrimitives.ReadUInt16LittleEndian(atlas) != atlas.Length - 2 ||
            BinaryPrimitives.ReadUInt16LittleEndian(atlas.AsSpan(2)) != 4 ||
            BinaryPrimitives.ReadUInt32LittleEndian(atlas.AsSpan(4)) != 64000 ||
            BinaryPrimitives.ReadUInt16LittleEndian(atlas.AsSpan(8)) != 0)
            return null;
        return (LandsOfLoreSave.Expand(atlas.AsSpan(10), 64000), palette);
    }

    private static byte[]? ReadKnown(string path, int size, string expectedHash)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length != size) return null;
        var data = new byte[size];
        stream.ReadExactly(data);
        return Convert.ToHexString(SHA256.HashData(data)) == expectedHash ? data : null;
    }

    internal static BitmapSource? DecodeTile(ReadOnlySpan<byte> pixels, ReadOnlySpan<byte> palette, int slot)
    {
        const int size = 16, columns = 20, width = size * columns;
        var bgra = new byte[size * size * 4];
        bool visible = false;
        int offset = slot / columns * size * width + slot % columns * size;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            byte index = pixels[offset + y * width + x];
            if (index == 0) continue;
            int dest = (y * size + x) * 4;
            int rgb = index * 3;
            bgra[dest] = ExpandVga(palette[rgb + 2]);
            bgra[dest + 1] = ExpandVga(palette[rgb + 1]);
            bgra[dest + 2] = ExpandVga(palette[rgb]);
            bgra[dest + 3] = 255;
            visible = true;
        }
        if (!visible) return null;
        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, bgra, size * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static byte ExpandVga(byte value) => (byte)(((value & 63) * 255 + 31) / 63);
}
