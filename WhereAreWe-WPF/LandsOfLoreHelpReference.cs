#nullable enable
namespace WhereAreWe.Wpf;

/// <summary>The seven learnable spellbook entries in the original DOS/CD game.</summary>
internal static class LandsOfLoreHelpReference
{
    internal sealed record Entry(int Id,string Name,string Description);

    // Westwood CD manual, Character screen; ScummVM LoLEngine::inflictDamage and
    // LoLEngine::clickedMagicSubmenu for damage XP and zero-based spell-tier XP.
    internal static IReadOnlyList<Entry> Skills(bool en) => en
        ? [
            new(0,"Fighter","Train with successful melee hits. A finishing blow earns additional experience. Example: strike an adjacent enemy with a sword."),
            new(1,"Rogue","Practice with bows, crossbows and thrown weapons, or pick locks. For locks, select the portrait of the character whose Rogue skill you want to use, then use the lockpicks."),
            new(2,"Mage","Train by damaging enemies with an offensive spell such as Spark. Hits count, and a finishing blow generally gives bonus experience. Healing itself does not award experience. In ScummVM, casting Heal I gives 0 XP; casting II, III or IV gives only 1, 4 or 9 XP, regardless of combat. Check the bar beside the skill to see progress toward the next level.")
        ]
        : [
            new(0,"Kämpfer","Erfolgreiche Nahkampftreffer trainieren diese Fähigkeit. Ein Todesstoß bringt zusätzliche Erfahrung. Beispiel: Einen Gegner direkt vor dir mit dem Schwert treffen."),
            new(1,"Gauner","Mit Bögen, Armbrüsten und Wurfwaffen üben oder Schlösser knacken. Beim Schlossknacken zuerst das Porträt der Figur auswählen, deren Gauner-Fähigkeit du nutzen möchtest, und dann den Dietrich verwenden."),
            new(2,"Magier","Angriffszauber wie Stromschlag trainieren diese Fähigkeit, wenn sie einen Gegner verletzen. Treffer zählen; ein Todesstoß bringt meist zusätzliche Erfahrung. Die Heilwirkung selbst gibt keine Erfahrung. In ScummVM gibt Heilen I 0 EP; das Wirken von II, III oder IV gibt nur 1, 4 oder 9 EP, im Kampf wie außerhalb. Der Balken neben der Fähigkeit zeigt den Fortschritt zur nächsten Stufe.")
        ];

    // Names match the original German/English DOS game. Costs are the DOS/CD
    // kLoLSpellProperties table; damage is nominal and may vary by target.
    // Effects cross-checked against Westwood's Clue Book, pp. 101–104, and the
    // ScummVM LoLEngine. Runtime effects take precedence on discrepant ranks.
    internal static IReadOnlyList<Entry> Spells(bool en)
    {
        if(en) return [
            Spell(0,"Spark",[5,10,15,25],"7 lightning damage to one enemy.",
                "15 lightning damage to one enemy.","25 lightning damage to one enemy.","60 lightning damage to one enemy."),
            Spell(1,"Heal",[5,10,25,60],"Restores up to 25 health to one character.",
                "Restores up to 45 health to one character.","Fully heals one character and cures poison.","Fully heals the party and cures poison."),
            Spell(2,"Freeze",[8,15,30,80],"10 cold damage to nearby enemies; can freeze quicksand.",
                "20 cold damage to nearby enemies; keeps quicksand frozen longer.",
                "30 cold damage to nearby enemies; freezes quicksand for longer still.",
                "Can encase nearby enemies in ice and create a temporary ice barrier; damage varies."),
            Spell(3,"Fireball",[20,35,65,100],"One small fireball (base damage 20).",
                "Two small fireballs (base damage 40); can ignite trapped gas.",
                "Three small fireballs (base damage 80).","Two large fireballs (base damage 100)."),
            Spell(4,"Hand of Fate",[30,60,90,120],"Pushes enemies back if there is space.",
                "Also pushes enemies back; no damage.","Crushes enemies in front of you (base damage 75).",
                "More powerful crush (base damage 125)."),
            Spell(5,"Mists of Doom",[30,60,90,150],"30 base damage to enemies immediately ahead.",
                "70 base damage.","110 base damage.","200 base damage."),
            Spell(6,"Lightning",[25,30,50,100],"18 base lightning damage in front of the party.",
                "35 base lightning damage.","50 base lightning damage.","72 base lightning damage.")
        ];
        return [
            Spell(0,"Stromschlag",[5,10,15,25],"7 Blitzschaden bei einem Gegner.",
                "15 Blitzschaden bei einem Gegner.","25 Blitzschaden bei einem Gegner.","60 Blitzschaden bei einem Gegner."),
            Spell(1,"Heilen",[5,10,25,60],"Stellt bis zu 25 LP einer Figur wieder her.",
                "Stellt bis zu 45 LP einer Figur wieder her.","Heilt eine Figur vollständig und beseitigt Gift.",
                "Heilt die ganze Gruppe vollständig und beseitigt Gift."),
            Spell(2,"Einfrieren",[8,15,30,80],"10 Kälteschaden bei Gegnern in der Nähe; kann Treibsand einfrieren.",
                "20 Kälteschaden bei Gegnern in der Nähe; hält Treibsand länger gefroren.",
                "30 Kälteschaden bei Gegnern in der Nähe; hält Treibsand noch länger gefroren.",
                "Kann Gegner in Eis einschließen und eine vorübergehende Eisbarriere erzeugen; der Schaden variiert."),
            Spell(3,"Feuerball",[20,35,65,100],"Ein kleiner Feuerball (Grundschaden 20).",
                "Zwei kleine Feuerbälle (Grundschaden 40); kann eingeschlossenes Gas entzünden.",
                "Drei kleine Feuerbälle (Grundschaden 80).","Zwei große Feuerbälle (Grundschaden 100)."),
            Spell(4,"Schicksal",[30,60,90,120],"Schiebt Gegner zurück, wenn Platz ist.",
                "Schiebt Gegner ebenfalls zurück; kein Schaden.","Zerquetscht Gegner vor dir (Grundschaden 75).",
                "Kräftigerer Angriff (Grundschaden 125)."),
            Spell(5,"Todesnebel",[30,60,90,150],"30 Grundschaden bei Gegnern direkt vor der Gruppe.",
                "70 Grundschaden.","110 Grundschaden.","200 Grundschaden."),
            Spell(6,"Blitzschlag",[25,30,50,100],"18 Grundschaden durch Blitz vor der Gruppe.",
                "35 Grundschaden durch Blitz.","50 Grundschaden durch Blitz.","72 Grundschaden durch Blitz.")
        ];
    }

    private static Entry Spell(int id,string name,int[] mana,string i,string ii,string iii,string iv) =>
        new(id,name,$"I · {mana[0]} MP: {i}\nII · {mana[1]} MP: {ii}\nIII · {mana[2]} MP: {iii}\nIV · {mana[3]} MP: {iv}");
}
