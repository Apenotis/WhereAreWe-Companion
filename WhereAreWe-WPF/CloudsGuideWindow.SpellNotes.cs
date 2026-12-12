#nullable enable

namespace WhereAreWe.Wpf;

internal sealed partial class CloudsGuideWindow
{
    // Bilingual gameplay summaries, independently worded from the original
    // Xeen spell data. Contextual costs come from the game, not this catalog.
    private static FieldReference SpellNote(string en,string de,string enEffect,string deEffect) =>
        new(new($"{de} ({en})",en),new(deEffect,enEffect));

    private static readonly FieldReference[] ExtraXeenSpells =
    [
        SpellNote("Acid Spray","Säurespray","Deals 15 poison damage to each enemy directly ahead.","Verursacht bei jedem Gegner direkt vor der Gruppe 15 Giftschaden."),
        SpellNote("Beast Master","Bestienmeister","Temporarily immobilizes a group of animals.","Hält eine Gruppe von Tieren vorübergehend fest."),
        SpellNote("Bless","Segen","Raises one character's armor class by the caster's level.","Erhöht die Rüstungsklasse einer Figur um die Stufe des Zaubernden."),
        SpellNote("Clairvoyance","Hellsehen","The gargoyle heads offer a clue for some decisions, such as opening a chest.","Die Gargoyle-Köpfe geben bei manchen Entscheidungen einen Hinweis, etwa vor dem Öffnen einer Truhe."),
        SpellNote("Cold Ray","Kältestrahl","Hits visible foes for 2–4 cold damage per caster level.","Trifft sichtbare Gegner mit 2–4 Kälteschaden pro Zauberstufe."),
        SpellNote("Create Food","Nahrung erschaffen","Adds one ration for each living party member.","Erzeugt eine Ration für jedes lebende Gruppenmitglied."),
        SpellNote("Cure Disease","Krankheit heilen","Cures disease on one character.","Heilt die Krankheit einer Figur."),
        SpellNote("Cure Paralysis","Paralyse aufheben","Frees one paralyzed character.","Befreit eine Figur von ihrer Lähmung."),
        SpellNote("Cure Poison","Entgiften","Removes poison from one character.","Entgiftet eine Figur vollständig."),
        SpellNote("Cure Wounds","Wunden heilen","Restores 15 hit points to one character.","Stellt bei einer Figur 15 Trefferpunkte wieder her."),
        SpellNote("Dancing Sword","Tanzendes Schwert","Deals physical damage that scales with the caster's level.","Verursacht physischen Schaden, der mit der Stufe des Zaubernden steigt."),
        SpellNote("Day of Sorcery","Tag der Zauberei","Combines Light, Levitate, Wizard Eye, Clairvoyance and Power Shield.","Kombiniert Licht, Schweben, Zauberauge, Hellsehen und Kraftschild."),
        SpellNote("Deadly Swarm","Tödlicher Schwarm","Deals 25 physical damage to each foe in a group.","Verursacht bei allen Gegnern einer Gruppe jeweils 25 physischen Schaden."),
        SpellNote("Detect Monster","Monster finden","Shows nearby monsters on the game map.","Zeigt die Position naher Monster auf der Spielkarte."),
        SpellNote("Divine Intervention","Göttlicher Eingriff","Heals the whole party; eradication is not reversed.","Heilt die ganze Gruppe. Vollständig vernichtete Figuren holt der Zauber nicht zurück."),
        SpellNote("Dragon Sleep","Drachenschlaf","Puts a dragon to sleep temporarily.","Versetzt einen Drachen vorübergehend in Schlaf."),
        SpellNote("Elemental Storm","Elementarsturm","Hits each enemy ahead for 150 damage of a random type.","Trifft jeden Gegner voraus mit 150 Schaden eines zufälligen Typs."),
        SpellNote("Enchant Item","Gegenstand verzaubern","Enchants a mundane item. A stronger caster can produce better enchantments.","Verzaubert einen gewöhnlichen Gegenstand. Stärkere Zaubernde können bessere Verzauberungen erzielen."),
        SpellNote("Energy Blast","Energieschlag","Deals 2–6 energy damage for each caster level.","Verursacht 2–6 Energieschaden pro Zauberstufe."),
        SpellNote("Etherealize","Ätherisieren","Moves the party one square forward through barriers where the spell is allowed.","Versetzt die Gruppe ein Feld nach vorn, auch durch Hindernisse, sofern der Ort es zulässt."),
        SpellNote("Fantastic Freeze","Eiseskälte","Deals 40 cold damage to each enemy in a group.","Verursacht bei jedem Gegner einer Gruppe 40 Kälteschaden."),
        SpellNote("Fiery Flail","Feuerprügel","Deals 100 fire damage to one foe.","Verursacht bei einem Gegner 100 Feuerschaden."),
        SpellNote("Finger of Death","Todesfinger","Attempts to kill the targeted foe outright.","Versucht, den anvisierten Gegner sofort zu töten."),
        SpellNote("Fire Ball","Feuerball","Deals 3–7 fire damage per caster level to an enemy group.","Verursacht bei einer Gegnergruppe 3–7 Feuerschaden pro Zauberstufe."),
        SpellNote("Flying Fist","Fliegende Faust","Deals 6 physical damage to one enemy.","Verursacht bei einem Gegner 6 physischen Schaden."),
        SpellNote("Frost Bite","Frostbiss","Deals 35 cold damage to one enemy.","Verursacht bei einem Gegner 35 Kälteschaden."),
        SpellNote("Golem Stopper","Golemstopper","Deals 100 damage to a golem.","Fügt einem Golem 100 Schaden zu."),
        SpellNote("Heroism","Heldentum","Temporarily raises one character's level by the caster's level.","Hebt die Stufe einer Figur vorübergehend um die Stufe des Zaubernden an."),
        SpellNote("Holy Bonus","Heiliger Bonus","Boosts one character's attack damage by the caster's level.","Erhöht den Angriffsschaden einer Figur um die Stufe des Zaubernden."),
        SpellNote("Holy Word","Heiliges Wort","Destroys susceptible undead outright.","Vernichtet dafür anfällige Untote sofort."),
        SpellNote("Hypnotize","Hypnose","Temporarily immobilizes a group of non-animal opponents.","Hält eine Gruppe nichttierischer Gegner vorübergehend fest."),
        SpellNote("Identify Monster","Monster erkennen","Reveals the condition of enemies in the current fight.","Zeigt im Kampf den Zustand der Gegner."),
        SpellNote("Implosion","Implosion","Deals 1,000 energy damage to the targeted enemy.","Fügt dem anvisierten Gegner 1.000 Energieschaden zu."),
        SpellNote("Incinerate","Einäschern","Deals 250 fire damage to one target.","Fügt einem Ziel 250 Feuerschaden zu."),
        SpellNote("Inferno","Inferno","Deals 250 fire damage to one enemy group.","Fügt einer Gegnergruppe 250 Feuerschaden zu."),
        SpellNote("Insect Spray","Insektenspray","Poisons a group of insect enemies.","Vergiftet eine Gruppe von Insektengegnern."),
        SpellNote("Item to Gold","Gegenstand zu Gold","Destroys the item and grants its value in gold, without merchant bonuses.","Wandelt den Gegenstand in seinen Goldwert um. Händlerboni zählen nicht."),
        SpellNote("Lightning Bolt","Blitz","Deals 4–6 electrical damage per caster level.","Verursacht pro Zauberstufe 4–6 Elektrizitätsschaden."),
        SpellNote("Magic Arrow","Magischer Pfeil","Deals 8 magic damage to one enemy.","Fügt einem Gegner 8 Magieschaden zu."),
        SpellNote("Mass Distortion","Masse verzerren","Can cut the affected opponent's hit points in half.","Kann die Trefferpunkte eines betroffenen Gegners halbieren."),
        SpellNote("Mega Volts","Hochspannung","Deals 150 electrical damage to one enemy group.","Verursacht bei einer Gegnergruppe 150 Elektrizitätsschaden."),
        SpellNote("Moon Ray","Mondstrahl","Deals 30 energy damage to visible foes and heals each party member for 30.","Trifft sichtbare Gegner mit 30 Energieschaden und heilt jedes Gruppenmitglied um 30 TP."),
        SpellNote("Nature's Cure","Naturheilung","Restores 25 hit points to one character.","Heilt bei einer Figur 25 Trefferpunkte."),
        SpellNote("Pain","Schmerz","Deals 8 physical damage to one enemy.","Verursacht bei einem Gegner 8 physischen Schaden."),
        SpellNote("Poison Volley","Giftsalve","Fires six poisoned projectiles into each square ahead. Each deals 10 poison damage.","Schickt sechs Giftgeschosse auf jedes Feld voraus. Jedes verursacht 10 Giftschaden."),
        SpellNote("Power Cure","Extraheilung","Heals one character for 2–12 hit points per caster level.","Heilt bei einer Figur 2–12 Trefferpunkte pro Zauberstufe."),
        SpellNote("Power Shield","Kraftschild","Reduces incoming damage by the caster's level.","Verringert den erlittenen Schaden um die Stufe des Zaubernden."),
        SpellNote("Prismatic Light","Prismalicht","Deals 80 damage of an unpredictable type.","Verursacht 80 Schaden eines nicht vorhersehbaren Typs."),
        SpellNote("Prot. from Elements","Schutz vor Elementen","Reduces incoming damage from the chosen element.","Verringert den Schaden des beim Wirken ausgewählten Elements."),
        SpellNote("Raise Dead","Tote erwecken","Revives a dead character. It does not reverse eradication.","Erweckt eine tote Figur. Eine vollständig vernichtete Figur braucht einen anderen Zauber."),
        SpellNote("Recharge Item","Gegenstand erneuern","Adds up to six charges to an item with at least one charge left. It may break.","Füllt bei einem Gegenstand mit Restladung bis zu sechs Ladungen auf. Der Gegenstand kann dabei zerbrechen."),
        SpellNote("Resurrect","Wiederbeleben","Restores a character who was eradicated.","Holt eine vollständig vernichtete Figur zurück."),
        SpellNote("Revitalize","Erfrischen","Removes weakness from one character.","Beseitigt Schwäche bei einer Figur."),
        SpellNote("Shrapmetal","Schrapnell","Deals 2 physical damage per caster level to an enemy group.","Verursacht bei einer Gegnergruppe 2 physischen Schaden pro Zauberstufe."),
        SpellNote("Sleep","Schlaf","Puts a group of foes to sleep until they recover or take damage.","Schläfert eine Gegnergruppe ein. Sie erwacht mit der Zeit oder durch Schaden."),
        SpellNote("Sparks","Funken","Deals 2 electrical damage per caster level.","Verursacht 2 Elektrizitätsschaden pro Zauberstufe."),
        SpellNote("Star Burst","Sternenstaub","Deals 500 physical damage to each enemy directly ahead.","Verursacht bei jedem Gegner direkt voraus 500 physischen Schaden."),
        SpellNote("Stone to Flesh","Stein zu Fleisch","Reverses petrification on one character.","Hebt die Versteinerung einer Figur auf."),
        SpellNote("Sun Ray","Sonnenstrahl","Deals 200 energy damage to each enemy ahead.","Fügt jedem Gegner voraus 200 Energieschaden zu."),
        SpellNote("Super Shelter","Superschutz","Hides the party so it can rest in otherwise unsafe areas.","Verbirgt die Gruppe, damit sie auch an unsicheren Orten rasten kann."),
        SpellNote("Suppress Disease","Krankheit unterdrücken","Slows disease without curing it.","Verlangsamt die Krankheit, heilt sie aber nicht."),
        SpellNote("Suppress Poison","Gift unterdrücken","Slows poisoning without removing it.","Verlangsamt die Vergiftung, entfernt das Gift aber nicht."),
        SpellNote("Teleport","Teleport","Moves the party up to nine squares in the direction it is facing.","Versetzt die Gruppe bis zu neun Felder in Blickrichtung."),
        SpellNote("Town Portal","Stadtportal","Teleports the party to a selected town.","Bringt die Gruppe in eine ausgewählte Stadt."),
        SpellNote("Toxic Cloud","Giftwolke","Deals 10 poison damage to an enemy group.","Verursacht bei einer Gegnergruppe 10 Giftschaden."),
        SpellNote("Turn Undead","Untote abwenden","Deals 25 damage to undead enemies.","Verursacht bei Untoten 25 Schaden."),
        SpellNote("Walk on Water","Auf Wasser wandeln","Lets the party cross shallow and deep water.","Lässt die Gruppe flaches und tiefes Wasser überqueren.")
    ];
}
