#nullable enable
namespace WhereAreWe.Wpf;

internal sealed partial class SchicksalsklingeSpellHelp
{
    // IDs 1–85 in the German Riva GLOBAL.LXT spell list. Reuse shared spell
    // identities, but show the actual menu abbreviations and Riva-specific notes.
    private static readonly Lazy<Spell[]> RivaSpells=new(BuildRivaSpells);
    private static Spell[] BuildRivaSpells()
    {
        var order=StarSpells.Value.Skip(5).ToList();
        void InsertAfter(string previous,int index)=>
            order.Insert(order.FindIndex(s=>s.De==previous)+1,StarSpells.Value[index]);
        InsertAfter("Axxeleratus Blitzgeschwind",1);
        InsertAfter("Über Eis und über Schnee",2);
        InsertAfter("Hexenspeichel",3);
        InsertAfter("Odem Arcanum",4);
        InsertAfter("Erstarre",0);

        string[] aliases=("Beherrschung|Destructibo|Gardianum|Illusionen|Verwandlung|Band und Fessel|Bannbaladin|Böser Blick|Große Gier|Gr. Verwirrung|Herr der Tiere|Horriphobus|Magischer Raub|Respondami|Sanftmut|Somnigravis|Zwingtanz|Furor Blut|Geister bannen|Geister rufen|Heptagon|Krähenruf|Skelettarius|Elementare|Nihilatio|Solidirid|Axxeleratus|Foramen|Motoricus|Spurlos|Transversalis|Über Eis|Balsam|Hexenspeichel|Klarum Purum|Ruhe Körper|Tiere heilen|Adleraug|Analüs|Eigenschaften|Exposami|Odem Arcanum|Penetrizzel|Sensibar|Chamaelioni|Duplicatus|Harmlos|Hexenknoten|Blitz|Ecliptifactus|Eisenrost|Fulminictus|Ignifaxius|Plumbumbarum|Radau|Saft Kraft|Scharfes Auge|Hexenblick|Nekropathia|Adler, Wolf|Arcano|Armatrutz|CH steigern|Feuerbann|FF steigern|GE steigern|IN steigern|KK steigern|KL steigern|MU steigern|Mutabili|Paralü|Salander|See und Fluß|Visibili|Abvenenum|Aeolitus|Brenne|Claudibus|Dunkelheit|Erstarre|Flim Flam|Schmelze|Silentium|Sturmgebrüll").Split('|');
        if(order.Count!=aliases.Length)throw new InvalidOperationException("Riva spell slots do not match.");
        return order.Select((spell,i)=>
        {
            var common=spell with {Terms=spell.Terms+" "+aliases[i],Status=Availability.Documented};
            Spell Note(string de,string en,Availability status=Availability.Documented)=>common with
                { EffectDe=de,EffectEn=en,Status=status };
            return aliases[i] switch
            {
                "Flim Flam"=>Note("Erzeugt Licht wie eine Fackel und kostet 1 Astralpunkt.","Creates torch-like light for 1 astral point.",Availability.Available),
                "Foramen"=>Note("Kann normale Tür- und Truhenschlösser öffnen. Kostet 6 Astralpunkte. Manche Rätseltüren verlangen einen bestimmten Schlüssel.","Can open ordinary locks on doors and chests for 6 astral points. Certain puzzle doors require their specific key.",Availability.Situational),
                "Balsam"=>Note("Heilt einen verwundeten Helden, auch im Kampf. Die Astralkosten sind einstellbar, mindestens 7.","Heals a wounded hero, including in combat. Adjustable cost, at least 7 astral points.",Availability.Available),
                "Hexenspeichel"=>Note("Heilzauber für einen anderen Helden, nicht für die Hexe selbst. Die Kosten richten sich nach den geheilten Lebenspunkten.","Heals another hero, but not the caster. Cost scales with health restored.",Availability.Available),
                "Penetrizzel"=>Note("Lässt die Gruppe hinter Wände schauen. Kostet 5 Astralpunkte.","Lets the party see beyond walls. Costs 5 astral points.",Availability.Situational),
                "Transversalis"=>Note("Teleportiert die Gruppe an eine bekannte Stelle, sofern das Gebiet es zulässt. Je nach Entfernung 10 bis 50 Astralpunkte laut Spielhilfe.","Teleports the party to a known spot where allowed. The game guide lists 10 to 50 astral points, depending on distance.",Availability.Situational),
                "Mutabili"=>Note("Zur Erschaffung von Chimären beschrieben. Laut Rivas Spielhilfe fehlen die nötigen Zutaten.","Described as creating chimeras, but Riva's help says the required ingredients are unavailable.",Availability.NoStandardEffect),
                "Adler, Wolf"=>Note("Verwandlung in eine Tiergestalt. Welche Gestalt möglich ist, hängt vom jeweiligen Spielkontext ab.","Animal transformation. The forms available depend on the gameplay context."),
                "Destructibo"=>Note("Für die Zerstörung geeigneter magischer Artefakte. Kann in Riva als situationsabhängiger Zauber angeboten werden.","Destroys eligible magical artifacts. May be offered as a contextual spell in Riva."),
                "Geister bannen"=>Note("Bannspruch gegen geeignete Geister, kein allgemeiner Schadenszauber gegen alle Untoten.","Banishes eligible spirits; not a general damage spell against all undead."),
                "Ignifaxius"=>Note("Zielt im Kampf mit einem Feuerstrahl auf einen Gegner; die eingesetzte Zauberkraft bestimmt den Schaden.","Targets an enemy with a lance of fire in combat; power invested determines damage.",Availability.Available),
                "Visibili"=>Note("Macht einen Helden vorübergehend unsichtbar und kann Erkundung erleichtern.","Temporarily makes one hero invisible, which can help with exploration."),
                "Brenne"=>Note("Entzündet brennbares Material. Das Spiel kann den Spruch bei passenden Objekten anbieten.","Ignites flammable material. The game may offer it when interacting with suitable objects."),
                "Sanftmut"=>Note("Kann ein wildes Tier beschwichtigen.","Can calm a wild animal."),
                _=>common
            };
        }).ToArray();
    }
}

