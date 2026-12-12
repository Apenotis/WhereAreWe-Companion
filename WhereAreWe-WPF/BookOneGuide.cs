#nullable enable
namespace WhereAreWe.Wpf;

internal enum SpellUse { AnywhereAnytime, CombatAnywhere, NonCombatAnywhere, OutdoorCombat, OutdoorNonCombat }

internal static class BookOneGuide
{
    internal const string Manual = "https://www.mocagh.org/nwc/mm1-manual.pdf#page=18";
    internal const string ClueBook = "https://www.mocagh.org/nwc/mm1-hintbook.pdf";
    internal record Text(string De, string En)
    {
        internal string For(bool english) => english ? En : De;
    }
    internal record Spell(bool Cleric, int Number, string Name, bool VariableCost, Text Effect,
        int Level = 1, int Points = 1, int Gems = 0, SpellUse When = SpellUse.AnywhereAnytime);
    internal record Hint(int Area, Text Name, Text[] Steps,
        int? Tile = null, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature Feature = default);

    internal static bool IsHintAnchor(int area, int tile, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature feature) =>
        Hints.Any(h => h.Area == area && h.Tile == tile && h.Feature == feature);
    internal record Item(string Name, Text Use);
    internal static readonly (Text Title, Text Body)[] MainQuest =
    [
        (new("Der Bote von Sorpigal", "Sorpigal’s courier"), new("Nimm in der Höhle unter Sorpigal den Auftrag des Mannes in der Robe an. Die Schriftrolle führt zu Agar in Erliquin und danach zu Telgoran in Dusk. Gib sie nicht vorher weg.", "Accept the robed man's task in the cavern below Sorpigal. Take his scroll to Agar in Erliquin and then to Telgoran in Dusk. Keep it until both have seen it.")),
        (new("Die beiden Brüder", "The two brothers"), new("Suche auf Telgorans Hinweis hin die Brüder in Portsmith und Algary auf. Folge ihrer Spur zur Ruby Whistle. Die Pfeife führt zum Goldschlüssel, den du für Castle Doom brauchst.", "Follow Telgoran's lead to the brothers in Portsmith and Algary. Their clues lead to the Ruby Whistle, which in turn points to the gold key for Castle Doom.")),
        (new("Der wahre König", "The true king"), new("Erkunde Castle Doom bis zum Zentrum der Spirale. Halte den Goldschlüssel im Gepäck und lass einen Gauner die goldene Tür entriegeln. Geh hindurch, sprich mit dem gefangenen Alamar und nimm das Eye of Goros aus der Beute. Den Auftrag erledigst du in einer anderen Burg.", "Explore Castle Doom to the center of the spiral. Keep the gold key in your inventory and have a robber unlock the golden door. Step through, speak to the imprisoned Alamar, and collect the Eye of Goros from the loot. You will need it in a different castle.")),
        (new("Der falsche König", "The impostor"), new("Besorge dir den Händlerpass bei den verlassenen Wagen in C-1 und den Königspass bei Percella in A-2. Horatio Harper gibt dir in E-3 einen Hinweis für Castle Alamar. Tritt mit dem Eye of Goros im Gepäck vor den falschen Alamar. Antworte Orango im anschließenden Seelenlabyrinth SHELTEM.", "Get the Merchants Pass from the deserted wagons in C-1 and the King's Pass from Percella in A-2. Horatio Harper in E-3 provides an entry clue for Castle Alamar. Approach the impostor while carrying the Eye of Goros. In the Soul Maze that follows, answer Orango with SHELTEM.")),
        (new("Die Schlüsselkarte", "The key card"), new("Im Vulkan wartet das Rätsel des Volcano God. Nimm die Schlüsselkarte mit; sie öffnet das Heiligtum erst, wenn du auch die Anforderungen auf der Astralebene erfüllt hast.", "The Volcano God has a riddle for you. Bring its key card to the Astral Plane. The card alone is not enough to enter the sanctum.")),
        (new("Die fünf Projektoren", "The five projectors"), new("Benutze außerhalb eines Kampfs das Eye of Goros oder den Magierzauber Astral Spell (7/1), um auf die Astralebene zu gelangen. Benutze alle fünf Projektoren. Jeder schickt dich zum Gasthaus in Sorpigal zurück; kehre für den nächsten zur Astralebene zurück. Geh erst danach mit der Schlüsselkarte zum Inner Sanctum.", "Outside combat, use the Eye of Goros or cast the sorcerer's Astral Spell (7/1) to reach the Astral Plane. Use all five projectors. Each sends you back to the inn in Sorpigal; return to the Astral Plane for the next one. Then take the key card to the Inner Sanctum.")),
        (new("Der Hüter des Heiligtums", "The guardian of the sanctum"), new("Schau am Eingang bei (7, 10) nach Süden. Wenn die Karte akzeptiert wurde, öffne die Tür mit Aufbrechen. Geh insgesamt drei Felder nach Süden und ein Feld nach Westen. Bei (6, 7) blickst du nach Westen zum Hüter. Für den Abschluss zählt auch Orangos Anerkennung aus dem Seelenlabyrinth.", "Face south at the entrance at (7, 10). Once the card is accepted, use Bash on the door. Move three tiles south in total and one west. At (6, 7), face west to meet the guardian. Orango's recognition from the Soul Maze also matters for completion."))
    ];

    internal static readonly Hint[] Hints =
    [
        new(1, new("Nach draußen", "Finding the town exit"),
        [
            new("Du musst Sorpigal nicht erst von Monstern befreien, um die Stadt zu verlassen.", "You do not have to clear Sorpigal of monsters before leaving town."),
            new("Such am südlichen Kartenrand nach einem Durchgang statt nach einem sichtbaren Stadttor.", "Look for a passage along the southern edge, rather than a visible town gate."),
            new("Der Durchgang liegt auf (12, 0), Blick nach Süden. Bestätige mit Y. Er führt nach C-2.", "At (12, 0), face south and press Y when prompted. The passage leads to C-2.")
        ], 492, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.AreaExit),
        new(1, new("Unter die Stadt", "Below the town"),
        [
            new("Unter Sorpigal wartet ein eigener Abschnitt mit einem frühen Auftrag.", "A separate area below Sorpigal contains an early quest."),
            new("Die Treppe liegt weiter östlich als der Weg ins Freie, ebenfalls am südlichen Rand.", "The stairs are east of the outdoor passage, also along the southern edge."),
            new("Bei (14, 0) nach Westen schauen und die Frage nach der Treppe mit Y beantworten.", "Face west at (14, 0) and answer Y at the stair prompt.")
        ], 494, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.StairsDown),
        new(6, new("Ein erster Auftrag", "An early quest"),
        [
            new("Ein Gespräch ist hier nützlicher als ein Abstecher in die Arena.", "A conversation is more useful here than a detour to the arena."),
            new("Such nach dem Mann in der Robe. Sein Auftrag führt dich aus der Höhle hinaus.", "Look for the robed man. His task takes you beyond this cavern."),
            new("Frag den Mann nach seiner Aufgabe und bewahre die Schriftrolle auf, bis du Agar in Erliquin erreichst.", "Accept the robed man's task and keep the scroll until you reach Agar in Erliquin.")
        ]),
        new(24, new("Zurück nach Sorpigal", "Returning to Sorpigal"),
        [
            new("Der Rückweg liegt direkt bei der Stelle, an der du aus der Stadt kommst.", "The return passage is right at the spot where you emerge from the city."),
            new("Falls nichts angezeigt wird, dreh dich an Ort und Stelle nach Norden.", "If no prompt appears, turn north without leaving the square."),
            new("Bei (10, 10) nach Norden schauen und den Rückweg mit Y bestätigen.", "At (10, 10), face north and confirm with Y.")
        ], 170, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.AreaExit),
        new(6, new("Wieder hinauf", "Back to the surface"),
        [
            new("Du musst die Höhle nicht durchqueren, um zurück in die Stadt zu kommen.", "You do not have to cross the cavern to get back into town."),
            new("Die Treppe endet auf beiden Karten an der gleichen Stelle. Dreh dich dort nach Süden.", "Both ends of the stairway share a square. Face south there."),
            new("Bei (14, 0) nach Süden schauen und die Frage nach der Treppe mit Y bestätigen.", "At (14, 0), face south and confirm the stairs with Y.")
        ], 494, WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.StairsUp)
    ];
    internal static readonly Spell[] StarterSpells =
    [
        new(true, 1, "Awaken", false, new("Weckt im Kampf schlafende Gruppenmitglieder.", "Wakes sleeping party members in combat."), When: SpellUse.CombatAnywhere),
        new(true, 2, "Bless", false, new("Verbessert die Trefferchance der Gruppe für den Kampf.", "Improves the party’s accuracy for the battle."), When: SpellUse.CombatAnywhere),
        new(true, 3, "Blind", false, new("Blendet einen Gegner und erschwert ihm Treffer.", "Blinds one enemy, reducing its chance to hit."), When: SpellUse.CombatAnywhere),
        new(true, 4, "First Aid", false, new("Gibt einer Figur 8 Trefferpunkte zurück, auch im Kampf.", "Restores 8 hit points to one character, including in combat."), When: SpellUse.AnywhereAnytime),
        new(true, 5, "Light", false, new("Erzeugt außerhalb des Kampfs eine Einheit Licht für die Gruppe.", "Adds one unit of party light outside combat."), When: SpellUse.NonCombatAnywhere),
        new(true, 6, "Power Cure", true, new("Heilt eine Figur stärker mit steigender Erfahrungsstufe.", "Restores more health to one character as the caster levels up."), Gems: 1, When: SpellUse.AnywhereAnytime),
        new(true, 7, "Protection From Fear", false, new("Erhöht den Schutz der Gruppe gegen Furcht.", "Improves the party’s resistance to fear."), When: SpellUse.AnywhereAnytime),
        new(true, 8, "Turn Undead", false, new("Wirkt im Kampf gegen Untote.", "Use against undead enemies in combat."), When: SpellUse.CombatAnywhere),
        new(false, 1, "Awaken", false, new("Weckt im Kampf schlafende Gruppenmitglieder.", "Wakes sleeping party members in combat."), When: SpellUse.CombatAnywhere),
        new(false, 2, "Detect Magic", false, new("Prüft Rucksack und Behälter auf Magie; zeigt verbleibende magische Ladungen.", "Checks for magic in the caster’s pack or a container and reports remaining charges."), When: SpellUse.NonCombatAnywhere),
        new(false, 3, "Energy Blast", true, new("Verursacht 1–4 Schaden pro Erfahrungsstufe bei einem Ziel.", "Deals 1–4 damage per caster experience level to one enemy."), Gems: 1, When: SpellUse.CombatAnywhere),
        new(false, 4, "Flame Arrow", false, new("Verursacht 1–6 Feuerschaden bei einem nicht immunen Ziel.", "Deals 1–6 fire damage to one enemy unless it is immune."), When: SpellUse.CombatAnywhere),
        new(false, 5, "Leather Skin", false, new("Verbessert den Schutz der gesamten Gruppe gegen Treffer.", "Helps protect the entire party from hits."), When: SpellUse.AnywhereAnytime),
        new(false, 6, "Light", false, new("Erzeugt außerhalb des Kampfs eine Einheit Licht für die Gruppe.", "Adds one unit of party light outside combat."), When: SpellUse.NonCombatAnywhere),
        new(false, 7, "Location", false, new("Zeigt außerhalb des Kampfs die genaue Position der Gruppe.", "Reports the party’s location outside combat."), When: SpellUse.NonCombatAnywhere),
        new(false, 8, "Sleep", false, new("Kann bis zu fünf Gegner einschläfern. Ein Treffer kann sie wecken.", "Can put up to five enemies to sleep. Damage can wake them."), When: SpellUse.CombatAnywhere)
    ];
    internal static IReadOnlyList<Spell> Spells { get; } = StarterSpells.Concat(BookOneAdvancedSpells.Entries)
        .OrderByDescending(spell => spell.Cleric).ThenBy(spell => spell.Level).ThenBy(spell => spell.Number).ToArray();
    internal static readonly Item[] Items =
    [
        new("Magic Herbs", new("Anwenden statt ausrüsten: löst Erste Hilfe aus. Drei Anwendungen laut Lösungsbuch.", "Use rather than equip: casts First Aid. Three charges in the clue book.")),
        new("Might Potion", new("Anwenden statt ausrüsten: erhöht Stärke vorübergehend um 5.", "Use rather than equip: temporarily increases Might by 5.")),
        new("Club", new("Einfache Nahkampfwaffe. Die Startgruppe führt bereits welche.", "Basic melee weapon; already carried by members of the starting party.")),
        new("Crossbow", new("Fernkampfwaffe. Vor einem Kauf prüfen, ob die Figur sie benutzen kann.", "Ranged weapon. Check that the character can equip it before buying.")),
        new("Ring Mail", new("Rüstung. Prüfe die Klassenbeschränkung vor dem Kauf.", "Armor. Check class restrictions before buying."))
    ];
}
