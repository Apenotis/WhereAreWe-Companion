#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace WhereAreWe.Wpf;

internal static class EobSpellLibraryData
{
    internal sealed record Spell(string Arcana, int Level, string EnglishName, string GermanName, string EnglishEffect, string GermanEffect);

    private const int I = 1, II = 2, III = 4;
    private const int All = I | II | III, Sequels = II | III, FirstAndThird = I | III;

    // Original SSI PC rule books (effects paraphrased) and the EOB I data card:
    // I: https://www.gamesdatabase.org/Media/SYSTEM/Microsoft_DOS/manual/Formated/Eye_of_the_Beholder.pdf
    // I data card corrections: https://www.mocagh.org/ssi/eobkixx-refcard.pdf
    // II: https://retronik.silicium.org/DOCUMENTS/Info/PC/Jeux/Eye%20Of%20The%20Beholder%20II%20Rule%20Book%20PC%20%28SSI%201991%29.pdf
    // II data card corrections: https://www.mocagh.org/ssi/eob2-refcard.pdf
    // III: https://retro-commodore.eu/files/downloads/Game%20Manuals/PC/Eye%20of%20the%20Beholder%20III/Rule%20Book%20%28en%29.pdf
    // The German DOS menu names for I/II are cross-checked against ScummVM's EOB
    // resources, but expanded rather than copying the game's space-limited labels.
    // https://github.com/scummvm/scummvm/tree/master/devtools/create_kyradat/resources
    // III-only German names are descriptive translations, not verified in-game strings.
    // Catalogued spells are manual-backed with PC data-card corrections; strings alone are not evidence of availability.
    private static readonly (int Parts, Spell Info)[] Entries =
    {
        (FirstAndThird, new("Mage", 1, "Armor", "Rüstung", "Magical armor gives one ally AC 6 if their existing armor is worse. It does not stack with Shield.", "Magische Rüstung verbessert die Rüstungsklasse eines Gefährten auf 6, falls sie schlechter ist. Nicht mit Schild kombinierbar.")),
        (II, new("Mage", 1, "Armor", "Panzer", "Magical armor gives one ally AC 6 if their existing armor is worse. It does not stack with Shield.", "Magische Rüstung verbessert die Rüstungsklasse eines Gefährten auf 6, falls sie schlechter ist. Nicht mit Schild kombinierbar.")),
        // DOS scroll availability for part I: https://ase.zorbus.net/ (Oddities found in EOB 1).
        (I, new("Mage", 1, "Burning Hands", "Brennende Hände", "Sends flames into the space directly in front of the party; damage rises with caster level. The DOS community reference reports no scroll for it.", "Versengt Gegner direkt vor der Gruppe. Der Schaden steigt mit der Stufe des Zaubernden. Laut DOS-Community-Analyse ist keine Spruchrolle dafür auffindbar.")),
        (Sequels, new("Mage", 1, "Burning Hands", "Brennende Hände", "Sends flames into the space directly in front of the party; damage rises with caster level.", "Versengt Gegner direkt vor der Gruppe. Der Schaden steigt mit der Stufe des Zaubernden.")),
        (All, new("Mage", 1, "Detect Magic", "Magie entdecken", "Temporarily highlights enchanted items carried by the party.", "Hebt magische Gegenstände im Gruppeninventar kurz hervor.")),
        (All, new("Mage", 1, "Magic Missile", "Magisches Geschoss", "Fires bolts that home in on one foe. Higher-level mages launch more bolts.", "Feuert zielsuchende Geschosse auf einen Gegner. Mit höherer Magierstufe werden es mehr.")),
        (All, new("Mage", 1, "Shield", "Schild", "Protects the caster from Magic Missile and improves defense against ranged weapons.", "Schützt den Zaubernden vor Magischen Geschossen und verbessert die Abwehr von Fernwaffen.")),
        (All, new("Mage", 1, "Shocking Grasp", "Schockgriff", "Charges a hand for one melee attack that deals electrical damage.", "Lädt eine Hand für einen Nahkampfangriff mit Blitzschaden auf.")),
        (Sequels, new("Mage", 2, "Blur", "Verschwimmen", "Distorts the caster's outline to make attacks against them less likely to hit.", "Lässt die Konturen des Zaubernden verschwimmen, sodass Angriffe ihn schwerer treffen.")),
        (Sequels, new("Mage", 2, "Detect Invisibility", "Unsichtbarkeit entdecken", "Reveals invisible things to the party, but does not dispel illusions.", "Macht Unsichtbares für die Gruppe sichtbar, deckt aber keine Illusionen auf.")),
        (Sequels, new("Mage", 2, "Improved Identify", "Identifizieren+", "Identifies one item held by the mage and reveals its attack or damage bonuses.", "Bestimmt einen Gegenstand in der Hand des Magiers und zeigt seine Angriffs- oder Schadensboni.")),
        (All, new("Mage", 2, "Invisibility", "Unsichtbarkeit", "Conceals one character until they attack. Some monsters can still detect them.", "Tarnt einen Gefährten bis zu seinem ersten Angriff. Manche Gegner können ihn trotzdem wahrnehmen.")),
        (All, new("Mage", 2, "Melf's Acid Arrow", "Melfs Säurepfeil", "Hurls an acid projectile at one foe. The acid can deal additional damage at higher caster levels.", "Schießt Säure auf einen Gegner. Bei höherer Magierstufe kann die Säure wiederholt Schaden verursachen.")),
        (III, new("Mage", 2, "Protection from Paralysis", "Schutz vor Lähmung", "Shields an ally against paralysis and movement-hindering magic, not the physical hit itself.", "Schützt einen Gefährten vor Lähmung und Bewegungszaubern, nicht vor dem eigentlichen Treffer.")),
        (All, new("Mage", 3, "Dispel Magic", "Magie bannen", "Removes ongoing magic from the party, including beneficial effects; does not undo healing.", "Entfernt laufende Zaubereffekte von der Gruppe, auch nützliche. Bereits geheilte Wunden bleiben geheilt.")),
        (All, new("Mage", 3, "Fireball", "Feuerball", "Explodes for fire damage across the target square. Damage grows with caster level up to level 10.", "Verursacht Feuerschaden auf dem Zielfeld. Der Schaden steigt bis Magierstufe 10.")),
        (I, new("Mage", 3, "Flame Arrow", "Flammenpfeil", "Fires a flaming arrow at one enemy for 3–30 damage; the manual gives double damage at caster level 10.", "Feuert einen Flammenpfeil für 3–30 Schaden auf einen Gegner. Laut Handbuch verdoppelt sich der Schaden auf Magierstufe 10.")),
        (All, new("Mage", 3, "Haste", "Hast", "Makes affected allies move and attack faster without speeding up spellcasting.", "Betroffene Gefährten bewegen sich und greifen schneller an, wirken Zauber aber nicht schneller.")),
        (All, new("Mage", 3, "Hold Person", "Person festhalten", "Temporarily immobilizes susceptible humanoids on the target square.", "Lähmt anfällige menschenähnliche Gegner auf dem Zielfeld vorübergehend.")),
        (III, new("Mage", 3, "Hold Undead", "Untote festhalten", "Immobilizes susceptible undead, including skeletons and zombies.", "Lähmt anfällige Untote, darunter Skelette und Zombies.")),
        (All, new("Mage", 3, "Invisibility, 10' Radius", "Unsichtbarkeit, 3 m", "Conceals the whole party; attacking breaks the concealment for the attacker.", "Tarnt die ganze Gruppe. Greift ein Gefährte an, wird er wieder sichtbar.")),
        (FirstAndThird, new("Mage", 3, "Lightning Bolt", "Blitzstrahl", "Sends a bolt through the first occupied square into the next, dealing electrical damage.", "Ein Blitz durchschlägt das erste getroffene Feld und wirkt noch auf dem nächsten.")),
        (II, new("Mage", 3, "Lightning Bolt", "Blitzstrahl", "An electrical bolt hits the first occupied square and continues onward. A wall behind the target can bounce the bolt back for another hit.", "Ein Blitz trifft das erste besetzte Feld und fliegt weiter. Eine Wand hinter dem Ziel kann ihn zurückwerfen und einen weiteren Treffer auslösen.")),
        (III, new("Mage", 3, "Slow", "Verlangsamen", "Slows enemy movement and attacks and worsens their defense.", "Verlangsamt Bewegung und Angriffe der Gegner und verschlechtert ihre Abwehr.")),
        (All, new("Mage", 3, "Vampiric Touch", "Vampirgriff", "A melee hit damages a living foe and gives the caster temporary hit points.", "Ein Nahkampftreffer schädigt einen lebenden Gegner und gibt dem Magier vorübergehend Lebenspunkte.")),
        (III, new("Mage", 3, "Water Breathing", "Wasseratmung", "Lets the party breathe underwater temporarily.", "Lässt die Gruppe vorübergehend unter Wasser atmen.")),
        (All, new("Mage", 4, "Fear", "Furcht", "Panics susceptible enemies ahead of the party and makes them flee.", "Versetzt anfällige Gegner vor der Gruppe in Panik und schlägt sie in die Flucht.")),
        (All, new("Mage", 4, "Ice Storm", "Eissturm", "Bombards the target area with hail for 3–30 damage.", "Deckt das Zielgebiet mit Hagel ein und verursacht 3–30 Schaden.")),
        (Sequels, new("Mage", 4, "Improved Invisibility", "Unsichtbarkeit+", "Lets an ally keep some concealment in combat even after attacking.", "Ein Gefährte bleibt im Kampf selbst nach einem Angriff teilweise getarnt.")),
        (Sequels, new("Mage", 4, "Remove Curse", "Fluch brechen", "Lets the target remove cursed equipment; the item itself stays cursed.", "Erlaubt es, verfluchte Ausrüstung abzulegen. Der Fluch bleibt am Gegenstand haften.")),
        (I, new("Mage", 4, "Stoneskin", "Steinhaut", "Absorbs a limited number of physical attacks; it does not stop magical damage.", "Fängt eine begrenzte Anzahl körperlicher Angriffe ab, nicht aber magischen Schaden.")),
        (All, new("Mage", 5, "Cone of Cold", "Kältekegel", "Projects cold across three squares, dealing 2–5 damage per caster level.", "Sendet Kälte über drei Felder und verursacht 2–5 Schaden pro Magierstufe.")),
        (All, new("Mage", 5, "Hold Monster", "Monster festhalten", "Immobilizes more creature types than Hold Person, but not undead.", "Lähmt mehr Kreaturenarten als Person festhalten, jedoch keine Untoten.")),
        (Sequels, new("Mage", 5, "Wall of Force", "Kraftfeld", "Creates a temporary barrier to monsters and spells; Disintegrate can remove it.", "Erzeugt eine zeitweilige Barriere gegen Monster und Zauber. Auflösung kann sie beseitigen.")),
        (III, new("Mage", 6, "Death Spell", "Todeszauber", "Can kill several weaker enemies at once; undead are unaffected.", "Kann mehrere schwache Gegner auf einmal töten. Untote bleiben unbeeinflusst.")),
        (Sequels, new("Mage", 6, "Disintegrate", "Auflösung", "Can destroy a creature outright or dispel a Wall of Force.", "Kann eine Kreatur sofort vernichten oder ein Kraftfeld auflösen.")),
        (Sequels, new("Mage", 6, "Flesh to Stone", "Fleisch zu Stein", "Petrifies one target. Stone to Flesh reverses it.", "Versteinert ein Ziel. Stein zu Fleisch hebt den Effekt auf.")),
        (Sequels, new("Mage", 6, "Stone to Flesh", "Stein zu Fleisch", "Reverses petrification caused by a spell or creature.", "Hebt die Versteinerung durch einen Zauber oder eine Kreatur auf.")),
        (Sequels, new("Mage", 6, "True Seeing", "Wahrer Blick", "Reveals illusions and invisible things to the party.", "Deckt Illusionen und Unsichtbares für die Gruppe auf.")),
        (III, new("Mage", 7, "Acid Storm", "Säuresturm", "Pours acid across several squares, with damage based on caster level.", "Lässt Säure über mehrere Felder regnen. Der Schaden richtet sich nach der Magierstufe.")),
        (III, new("Mage", 7, "Finger of Death", "Todesfinger", "Attempts to kill one creature; a survivor still takes damage.", "Versucht, eine Kreatur sofort zu töten. Überlebt sie, erleidet sie trotzdem Schaden.")),
        (III, new("Mage", 7, "Mordenkainen's Sword", "Mordenkainens Schwert", "Conjures a sword the mage can wield from the rear ranks.", "Beschwört ein Schwert, das der Magier aus den hinteren Reihen führen kann.")),
        (III, new("Mage", 7, "Power Word, Stun", "Machtwort: Betäubung", "Stuns a creature; weakened targets remain stunned longer.", "Betäubt eine Kreatur. Geschwächte Ziele bleiben länger betäubt.")),
        (III, new("Mage", 8, "Abi-Dalzim's Horrid Wilting", "Abi-Dalzims schreckliches Verdorren", "Drains moisture from creatures on one square. Especially effective against plant creatures and water elementals.", "Entzieht Kreaturen auf einem Feld Feuchtigkeit. Besonders wirksam gegen Pflanzenwesen und Wasserelementare.")),
        (III, new("Mage", 8, "Bigby's Clenched Fist", "Bigbys geballte Faust", "Conjures a fist the mage can use to strike one enemy from the rear ranks.", "Beschwört eine Faust, mit der der Magier aus den hinteren Reihen einen Gegner angreifen kann.")),
        (III, new("Mage", 9, "Energy Drain", "Energieentzug", "A successful touch drains levels or hit points and weakens the enemy's attacks.", "Ein erfolgreicher Berührungsangriff entzieht Stufen oder Lebenspunkte und schwächt Angriffe des Gegners.")),
        (III, new("Mage", 9, "Meteor Swarm", "Meteorschwarm", "Sends four blasts down the corridor. A target at their intersection can be hit by all four.", "Schickt vier Feuerexplosionen den Gang hinunter. In der Mitte können alle vier dasselbe Ziel treffen.")),
        (III, new("Mage", 9, "Power Word, Kill", "Machtwort: Tod", "Kills a sufficiently weakened foe or a group of very weak creatures.", "Tötet einen ausreichend geschwächten Gegner oder mehrere sehr schwache Kreaturen.")),
        (III, new("Mage", 9, "Time Stop", "Zeitstopp", "Briefly freezes most creatures while the party continues to act.", "Hält die meisten Kreaturen kurz an, während die Gruppe weiter handeln kann.")),
        (All, new("Cleric", 1, "Bless", "Segen", "Temporarily improves the party's attacks. Multiple blessings do not stack.", "Verbessert vorübergehend die Angriffe der Gruppe. Mehrere Segen addieren sich nicht.")),
        (All, new("Cleric", 1, "Cause Light Wounds", "Leicht verwunden", "Deals 1–8 damage to one enemy in melee.", "Verursacht bei einem Gegner im Nahkampf 1–8 Schaden.")),
        (All, new("Cleric", 1, "Cure Light Wounds", "Leichte Wunden heilen", "Restores 1–8 hit points to one ally.", "Heilt bei einem Gefährten 1–8 Lebenspunkte.")),
        (All, new("Cleric", 1, "Detect Magic", "Magie entdecken", "Temporarily highlights enchanted items carried by the party.", "Hebt magische Gegenstände im Gruppeninventar kurz hervor.")),
        (All, new("Cleric", 1, "Protection from Evil", "Schutz vor Bösem", "Protects one ally against attacks by evil creatures.", "Schützt einen Gefährten vor Angriffen böser Kreaturen.")),
        (II, new("Ability", 0, "Turn Undead", "Untote abwenden",
            "A cleric can repel susceptible undead without spending a prepared spell. Paladins gain this ability at level 3 and turn as a cleric two levels lower.",
            "Kleriker können anfällige Untote vertreiben, ohne einen vorbereiteten Zauber zu verbrauchen. Paladine erhalten die Fähigkeit ab Stufe 3 und wenden sie wie ein zwei Stufen niedrigerer Kleriker an.")),
        (All, new("Ability", 0, "Lay on Hands", "Handauflegen", "Paladin ability: once per day, heals an ally for 2 hit points per paladin level.", "Paladinfähigkeit: Heilt einmal täglich einen Gefährten um 2 Lebenspunkte pro Paladinstufe.")),
        (All, new("Cleric", 2, "Aid", "Stärkung", "Grants one ally an attack bonus like Bless and 1–8 temporary hit points.", "Gibt einem Gefährten einen Angriffsbonus wie Segen und 1–8 vorübergehende Lebenspunkte.")),
        (All, new("Cleric", 2, "Flame Blade", "Flammenklinge", "Creates a temporary flaming melee weapon. Fire-resistant enemies take less damage.", "Erschafft eine vorübergehende Feuerklinge für den Nahkampf. Feuerresistente Gegner erleiden weniger Schaden.")),
        (All, new("Cleric", 2, "Hold Person", "Person festhalten", "Temporarily immobilizes susceptible humanoids on the target square.", "Lähmt anfällige menschenähnliche Gegner auf dem Zielfeld vorübergehend.")),
        (III, new("Cleric", 2, "Resist Cold", "Kälteresistenz", "Reduces cold damage taken by one ally.", "Verringert den Kälteschaden, den ein Gefährte erleidet.")),
        (III, new("Cleric", 2, "Resist Fire", "Feuerresistenz", "Reduces fire damage taken by one ally.", "Verringert den Feuerschaden, den ein Gefährte erleidet.")),
        (All, new("Cleric", 2, "Slow Poison", "Gift verlangsamen", "Delays the effects of poison without removing it.", "Verzögert die Wirkung von Gift, entfernt es aber nicht.")),
        (III, new("Cleric", 2, "Spiritual Hammer", "Geisterhammer", "Conjures a returning hammer for repeated ranged attacks.", "Beschwört einen Hammer, der nach jedem Wurf zurückkehrt.")),
        (All, new("Cleric", 3, "Create Food & Water", "Nahrung erschaffen", "Restores the party's food supply. Useful before resting when the party is hungry.", "Versorgt die Gruppe mit Nahrung. Nützlich vor dem Rasten, wenn die Gruppe hungrig ist.")),
        (All, new("Cleric", 3, "Dispel Magic", "Magie bannen", "Removes ongoing magic from the party, including beneficial effects; does not undo healing.", "Entfernt laufende Zaubereffekte von der Gruppe, auch nützliche. Bereits geheilte Wunden bleiben geheilt.")),
        (All, new("Cleric", 3, "Magical Vestment", "Schutzgewand", "Gives the cleric magical armor; protection improves at higher cleric levels.", "Verleiht dem Kleriker magische Rüstung. Höhere Klerikerstufen verbessern den Schutz.")),
        (III, new("Cleric", 3, "Negative Plane Protection", "Schutz vor negativer Energie", "Helps ward off level drain and hurts attacking undead; physical damage still gets through.", "Hilft gegen Stufenentzug und schädigt angreifende Untote. Körperlicher Schaden kommt weiterhin durch.")),
        (All, new("Cleric", 3, "Prayer", "Gebet", "Temporarily improves the party's combat ability and weakens its enemies.", "Stärkt die Gruppe und schwächt Gegner vorübergehend im Kampf.")),
        (III, new("Cleric", 3, "Protection from Fire", "Schutz vor Feuer", "Absorbs a finite amount of fire damage before expiring.", "Fängt eine begrenzte Menge Feuerschaden ab und erlischt dann.")),
        (All, new("Cleric", 3, "Remove Paralysis", "Lähmung aufheben", "Frees allies from paralysis and related magic such as Hold.", "Befreit Gefährten von Lähmung und ähnlichen Zaubereffekten.")),
        (III, new("Cleric", 4, "Blessed Warmth", "Gesegnete Wärme", "Protects the party from natural cold and improves resistance to magical cold.", "Schützt die Gruppe vor natürlicher Kälte und erhöht die Resistenz gegen magische Kälte.")),
        (All, new("Cleric", 4, "Cause Serious Wounds", "Schwer verwunden", "Deals 3–17 damage to one enemy in melee.", "Verursacht bei einem Gegner im Nahkampf 3–17 Schaden.")),
        (All, new("Cleric", 4, "Cure Serious Wounds", "Schwere Wunden heilen", "Restores 3–17 hit points to one ally.", "Heilt bei einem Gefährten 3–17 Lebenspunkte.")),
        (III, new("Cleric", 4, "Free Action", "Bewegungsfreiheit", "Prevents movement-hindering effects and restores normal underwater attacks. Does not grant water breathing.", "Schützt vor Bewegungshemmung und ermöglicht normale Angriffe unter Wasser. Erlaubt keine Wasseratmung.")),
        (All, new("Cleric", 4, "Neutralize Poison", "Gift neutralisieren", "Removes poison from a living ally. It cannot revive a victim who has already died.", "Entgiftet einen lebenden Gefährten, belebt aber keine bereits an Gift gestorbenen Figuren wieder.")),
        (III, new("Cleric", 4, "Poison", "Vergiften", "A successful touch can fatally poison an enemy.", "Ein erfolgreicher Berührungsangriff kann einen Gegner tödlich vergiften.")),
        (All, new("Cleric", 4, "Protection from Evil, 10' Radius", "Schutz vor Bösem, 3 m", "Extends Protection from Evil to the entire party.", "Dehnt Schutz vor Bösem auf die gesamte Gruppe aus.")),
        (All, new("Cleric", 5, "Cause Critical Wounds", "Kritisch verwunden", "Deals 6–27 damage to one enemy in melee.", "Verursacht bei einem Gegner im Nahkampf 6–27 Schaden.")),
        (All, new("Cleric", 5, "Cure Critical Wounds", "Kritische Wunden heilen", "Restores 6–27 hit points to one ally.", "Heilt bei einem Gefährten 6–27 Lebenspunkte.")),
        (All, new("Cleric", 5, "Flame Strike", "Flammenschlag", "Calls down a column of fire onto one square, dealing up to 48 damage.", "Lässt eine Feuersäule auf ein Feld niedergehen und verursacht bis zu 48 Schaden.")),
        (All, new("Cleric", 5, "Raise Dead", "Tote erwecken", "Attempts to revive a fallen ally. It does not work on elves.", "Versucht, einen gefallenen Gefährten wiederzubeleben. Wirkt nicht bei Elfen.")),
        (Sequels, new("Cleric", 5, "Slay Living", "Schneller Tod", "Can kill a living enemy immediately; otherwise it deals damage.", "Kann einen lebenden Gegner sofort töten. Andernfalls verursacht der Zauber Schaden.")),
        (Sequels, new("Cleric", 5, "True Seeing", "Wahrer Blick", "Reveals illusions and invisible things to the party.", "Deckt Illusionen und Unsichtbares für die Gruppe auf.")),
        (Sequels, new("Cleric", 6, "Harm", "Leid", "A successful melee attack leaves the victim with very few hit points.", "Ein erfolgreicher Nahkampfangriff lässt dem Ziel nur sehr wenige Lebenspunkte.")),
        (Sequels, new("Cleric", 6, "Heal", "Heilung", "Fully heals one ally and cures poison, blindness and paralysis.", "Heilt einen Gefährten vollständig und beseitigt Vergiftung, Blindheit und Lähmung.")),
        (III, new("Cleric", 6, "Heroes' Feast", "Heldenmahl", "Feeds and heals the party, cures illness and provides a blessing with temporary protections.", "Sättigt und heilt die Gruppe, beseitigt Krankheiten und gewährt einen Segen mit zeitweiligem Schutz.")),
        (III, new("Cleric", 6, "Sol's Searing Orb", "Sols Glutkugel", "Turns a gem into a throwing weapon that burns and blinds; especially effective against undead.", "Macht einen Edelstein zur Wurfwaffe, die verbrennt und blendet. Besonders wirksam gegen Untote.")),
        (III, new("Cleric", 7, "Fire Storm", "Feuersturm", "Engulfs a wide area in fire. Damage increases with the caster's level.", "Setzt ein größeres Gebiet in Brand. Der Schaden steigt mit der Klerikerstufe.")),
        (III, new("Cleric", 7, "Resurrection", "Auferstehung", "Revives one ally at full health, including elves.", "Belebt einen Gefährten mit vollen Lebenspunkten wieder, auch Elfen.")),
    };

    private static readonly IReadOnlyList<Spell> PartOne = Select(I);
    private static readonly IReadOnlyList<Spell> PartTwo = Select(II);
    private static readonly IReadOnlyList<Spell> PartThree = Select(III);

    internal static IReadOnlyList<Spell> ForGame(int part) => part switch
    {
        1 => PartOne,
        2 => PartTwo,
        3 => PartThree,
        _ => Array.Empty<Spell>()
    };

    private static IReadOnlyList<Spell> Select(int part) =>
        Array.AsReadOnly(Entries.Where(entry => (entry.Parts & part) != 0).Select(entry => entry.Info).ToArray());
}
