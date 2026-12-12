#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static class BeholderItemCatalog
{
    internal sealed record Entry(string Name, BitmapSource? Art, string? De, string? En, IReadOnlyList<(string De, string En)> Variants);
    internal sealed record Data(bool English, IReadOnlyList<Entry> Entries);
    private sealed class Group
    {
        public readonly HashSet<int> Slots = [];
        public readonly HashSet<(string?, string?)> Uses = [];
        public readonly HashSet<(string De, string En)> Variants = [];
    }

    internal static Data? Read(string path)
    {
        try
        {
            const string deHash = "D5A33C6216803F88A93DB7DD9611E3528054FE92CB8189975139666B7A306FFD";
            const string enHash = "ADB77409C00EF8EEA38A6866070D06108949708101A8E97132CA591722584715";
            const string typeHash = "2093B4760278E38141BEB8E4343527AF1754A68077BF82CF247FE3271208975B";
            var data = BeholderItemIcons.ReadLocalResource(path, "ITEM.DAT", 9601);
            bool english = BeholderItemIcons.Matches(data, 9601, enHash);
            if (!english && !BeholderItemIcons.Matches(data, 9601, deHash)) return null;
            var typeFile = BeholderItemIcons.ReadLocalResource(path, "ITEMTYPE.DAT", 914);
            var types = BeholderItemIcons.Matches(typeFile, 914, typeHash) ? typeFile : null;
            var atlas = BeholderItemIcons.ReadAtlas(path); // names remain useful without a matching VGA image.
            const int itemCount = 448, nameCount = 95, itemSize = 14, nameSize = 35, typeCount = 57, typeSize = 16;
            int namesAt = 2 + itemCount * itemSize;
            if (U16(data!, 0) != itemCount || U16(data!, namesAt) != nameCount) return null;
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var cp = Encoding.GetEncoding(437);
            var names = Enumerable.Range(0, nameCount).Select(index =>
            {
                var chunk = data!.AsSpan(namesAt + 2 + index * nameSize, nameSize);
                int terminator = chunk.IndexOf((byte)0);
                return cp.GetString(terminator < 0 ? chunk : chunk[..terminator]).Trim();
            }).ToArray();
            static bool IsName(string s) => s.Length > 0 && !s.Equals("NULL", StringComparison.OrdinalIgnoreCase);
            var groups = new Dictionary<string, Group>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < itemCount; i++)
            {
                var row = data!.AsSpan(2 + i * itemSize, itemSize);
                if (row[0] >= names.Length || row[1] >= names.Length) continue;
                string name = IsName(names[row[1]]) ? names[row[1]] : names[row[0]];
                if (!IsName(name)) continue;
                if (!groups.TryGetValue(name, out var group)) groups[name] = group = new Group();
                group.Slots.Add(row[3]);
                if (types is null || row[4] >= typeCount) { group.Uses.Add(default); continue; }
                var type = types.AsSpan(2 + row[4] * typeSize, typeSize);
                int use = type[14] & 127;
                group.Uses.Add(Use(use));
                int value = (sbyte)row[13];
                if (Variant(type, use, value, row[3]) is { } variant) group.Variants.Add(variant);
            }
            var sprites = new Dictionary<int, BitmapSource?>();
            var result = new List<Entry>();
            foreach (var (name, group) in groups)
            {
                BitmapSource? art = null;
                if (atlas is { } images && group.Slots.Count == 1 && group.Slots.Single() is >= 0 and < 89)
                {
                    int slot = group.Slots.Single();
                    if (!sprites.TryGetValue(slot, out art)) sprites[slot] = art = DarkMoonItemIcons.DecodeTile(images.Pixels, images.Palette, slot);
                }
                var (de, en) = group.Uses.Count == 1 ? group.Uses.Single() : default;
                result.Add(new Entry(name, art, de, en, group.Variants.OrderBy(x => x.En, StringComparer.Ordinal).ToArray()));
            }
            return new Data(english, result);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        { return null; }
    }

    private static int U16(byte[] data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));

    private static (string?, string?) Use(int code) => code switch
    {
        0 or 16 => ("Ausrüstung: wird getragen.", "Equipment: worn."),
        1 => ("Nahkampf-Kategorie der Spieldaten.", "Melee category in the game data."),
        2 => ("Wurfwaffen-/Munitionskategorie.", "Thrown weapon / ammunition category."),
        3 => ("Fernwaffe, verwendet passende Munition.", "Ranged weapon, uses matching ammunition."),
        5 => ("Für die Zauberauswahl eines Magiers.", "Accesses a mage's spell selection."),
        6 => ("Für die Zauberauswahl eines Klerikers.", "Accesses a cleric's spell selection."),
        7 => ("Verpflegung. Wirkung hängt vom Zustand ab.", "Food. The effect depends on its condition."),
        9 or 10 => ("Zauberrolle: Wirkung hängt vom Exemplar ab.", "Spell scroll: effect depends on the instance."),
        11 => ("Lesedokument: zeigt Text oder eine Karte.", "Readable document: displays text or a map."),
        12 => ("Steinerner Portalschlüssel. Ziel hängt vom Portal ab.", "Stone portal key. The destination depends on the portal."),
        14 => ("Trank: Wirkung hängt von der Variante ab.", "Potion: effect depends on the variant."),
        18 => ("Zauberstab: Wirkung hängt von der Variante ab.", "Wand: effect depends on the variant."),
        _ => default
    };

    private static (string De, string En)? Variant(ReadOnlySpan<byte> type, int use, int value, int icon)
    {
        static string Sign(int n) => n >= 0 ? $"+{n}" : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (use is 1 or 2 && type[7] is >= 1 and <= 6 && type[8] is >= 2 and <= 20 &&
            type[10] is >= 1 and <= 6 && type[11] is >= 2 and <= 20)
        {
            // These are the original dice, not optional ScummVM rules fixes or character bonuses.
            int inc = (sbyte)type[9];
            string Extra() => inc == 0 ? "" : Sign(inc);
            return ($"Schadensbasis: {type[7]}W{type[8]}{Extra()} / {type[10]}W{type[11]} gegen große Gegner; Gegenstandswert {Sign(value)}.",
                $"Damage data: {type[7]}d{type[8]}{Extra()} / {type[10]}d{type[11]} against large foes; item modifier {Sign(value)}.");
        }
        int armor = (sbyte)type[4];
        if (use == 0 && armor is >= -10 and <= -1 && value is >= -10 and <= 10)
            return ($"Rüstungsklassen-Daten: Basis {armor}; Gegenstandswert {Sign(value)} (niedrigere RK ist besser).",
                $"Armor class data: base {armor}; item modifier {Sign(value)} (lower AC is better).");
        if (use == 14)
        {
            // EOB I potion values are one-based; the special king's potion shares an
            // engine use code with antidote, but is a different item and quest purpose.
            if (value == 8 && icon == 42)
                return ("Besonderer Trank für den Zwergenkönig.", "Special quest potion for the dwarven king.");
            return value switch
            {
                1 => ("Stärketrank: setzt Stärke vorübergehend auf 22.", "Strength potion: temporarily sets Strength to 22."),
                2 => ("Heiltrank: stellt 2W4+2 Trefferpunkte wieder her.", "Healing potion: restores 2d4+2 hit points."),
                3 => ("Starker Heiltrank: stellt 3W8+3 Trefferpunkte wieder her.", "Greater healing potion: restores 3d8+3 hit points."),
                5 => ("Nahrungstrank: füllt den Nahrungsvorrat.", "Nourishment potion: fills the food meter."),
                6 => ("Trank der Schnelligkeit: macht die Figur vorübergehend schneller.", "Speed potion: makes the character faster for a limited time."),
                7 => ("Unsichtbarkeitstrank: macht die Figur unsichtbar.", "Invisibility potion: makes the character invisible."),
                8 => ("Gegengift: neutralisiert Gift.", "Antidote: neutralizes poison."),
                _ => null
            };
        }
        if (use == 15 && icon is 46 or 47)
            return icon == 46
                ? ("Roter Edelstein: für passende Wandfassungen.", "Red gem: fits matching wall sockets.")
                : ("Blauer Edelstein: vier gehören in die Wandgesichter der unteren Kanalisation.", "Blue gem: four stones belong in the wall faces of the lower sewers.");
        if (use == 16 && value == 3 && icon == 80)
            return ("Ring des Federfalls: schützt die tragende Figur vor Sturzschaden.", "Ring of Feather Fall: protects the wearer from falling damage.");
        if (use == 18 && value == 0) return ("Leere Variante: kein Zauber.", "Empty variant: casts no spell.");
        if (use == 18 && value == 5) return ("Stab von Silvias: stößt ein nahes Ziel zurück.", "Wand of Silvias: pushes a nearby target back.");
        if (use is not (9 or 10 or 18)) return null;
        int id = use switch { 10 => 26 + value, 18 => value switch { 1 => 18, 2 => 24, 4 => 13, 6 => 4, _ => -1 }, _ => value };
        // DOS magic-list gap IDs are not references; clerical scroll IDs have offset 26.
        string? spellName = id switch
        {
            1 => "Armor", 3 => "Detect Magic", 4 => "Magic Missile", 6 => "Shield", 8 => "Invisibility",
            12 => "Dispel Magic", 13 => "Fireball", 14 => "Flame Arrow", 15 => "Haste", 16 => "Hold Person",
            17 => "Invisibility, 10' Radius", 18 => "Lightning Bolt", 19 => "Vampiric Touch", 20 => "Fear",
            21 => "Ice Storm", 22 => "Stoneskin", 24 => "Cone of Cold", 25 => "Hold Monster",
            27 => "Cure Light Wounds", 28 => "Cause Light Wounds", 29 => "Detect Magic", 30 => "Protection from Evil",
            31 => "Aid", 32 => "Flame Blade", 33 => "Hold Person", 34 => "Slow Poison", 35 => "Create Food & Water",
            36 => "Dispel Magic", 37 => "Magical Vestment", 39 => "Remove Paralysis", 40 => "Cure Serious Wounds",
            41 => "Cause Serious Wounds", 43 => "Protection from Evil, 10' Radius", 45 => "Cure Critical Wounds",
            46 => "Cause Critical Wounds", 49 => "Lay on Hands", _ => null
        };
        if (spellName is null || EobSpellLibraryData.ForGame(1).FirstOrDefault(x =>
                x.EnglishName == spellName && (x.Arcana == (id < 26 ? "Mage" : "Cleric") || id == 49)) is not { } spell)
            return null;
        return ($"Zaubervariante: {spell.GermanName}. {spell.GermanEffect}",
            $"Spell variant: {spell.EnglishName}. {spell.EnglishEffect}");
    }
}
