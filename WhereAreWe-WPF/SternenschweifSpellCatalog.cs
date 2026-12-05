#nullable enable
namespace WhereAreWe.Wpf;

internal sealed partial class SchicksalsklingeSpellHelp
{
    // Sternenschweif C1.02 GLOBLTXT.LTX, entries 134..218, confirms the shared
    // 85 spell identities. Separate effects follow the original Star Trail manual
    // and SPELLS.LTX, not the implementation status of Blade of Destiny.
    private static readonly Lazy<Spell[]> StarSpells=new(BuildStarSpells);

    private static Spell[] BuildStarSpells()
    {
        var changes=new Dictionary<string,(string De,string En,Availability Status)>(StringComparer.Ordinal);
        void Set(string key,string de,string en,Availability status=Availability.Situational)
            => changes.Add(key,(de,en,status));
        Set("Flim Flam Funkel","Erzeugt magisches Licht für dunkle Gänge. Kostet 1 Astralpunkt.","Creates magical light for dark passages. Costs 1 astral point.",Availability.Available);
        Set("Foramen Foraminor","Kann geeignete Schlösser öffnen. Probiere den Zauber im Menü einer verschlossenen Tür.","Can open eligible locks. Try this spell from the menu of a locked door.");
        Set("Klarum Purum Kräutersud","Stoppt eine Vergiftung, gibt aber keine verlorenen Lebenspunkte zurück.","Stops poisoning but does not restore lost health.");
        Set("Penetrizzel Holz und Stein","Erleichtert den Blick in den Bereich hinter einem Hindernis. Wirkt außerhalb von Kämpfen.","Lets you look beyond an obstruction. Used outside combat.");
        Set("Destructibo Arcanitas","Versucht einen ausgewählten magischen Gegenstand zu zerstören. Nicht jedes Ziel ist geeignet.","Attempts to destroy a selected magic item. Not every target is eligible.");
        Set("Große Gier","Lenkt einen Gegner durch ein plötzliches Verlangen ab; er kann sich aus dem Kampf zurückziehen.","Distracts an opponent with a sudden craving; they may withdraw from combat.");
        Set("Magischer Raub","Entzieht einem geeigneten Ziel Astralenergie und gibt sie dem Zaubernden.","Steals astral energy from an eligible target and transfers it to the caster.");
        Set("Respondami","Versucht einer Person in einer passenden Gesprächssituation eine ehrliche Antwort zu entlocken.","Attempts to elicit an honest answer in a suitable conversation.");
        Set("Sanftmut","Kann ein wildes Tier beschwichtigen und weitere Angriffe verhindern.","Can soothe a wild animal and prevent further attacks.");
        Set("Somnigravis","Versetzt ein geeignetes Ziel in Schlaf. Ein Angriff kann es wieder wecken.","Puts an eligible target to sleep. An attack can wake it.");
        Set("Furor Blut","Ruft einen niederen Dämon zur Unterstützung im Kampf. Misslingt die Kontrolle, kann er sich gegen die Gruppe wenden.","Summons a lesser demon to help in combat. If control fails, it can turn against the party.");
        Set("Geister bannen","Kann niedere Geister in passenden Situationen vertreiben.","Can banish lesser spirits in certain situations.");
        Set("Geister rufen","Ruft in einer geeigneten Situation einen niederen Geist herbei.","Calls a lesser spirit in an appropriate situation.");
        Set("Heptagon und Krötenei","Versucht einen gehörnten Dämon als Kampfverbündeten zu beschwören. Die Kontrolle ist nicht garantiert.","Attempts to summon a horned demon as an ally in combat. Control is not guaranteed.");
        Set("Elementare beschwören","Kann im Kampf einen Elementargeist als Verbündeten rufen, etwa einen Feuergeist.","Can summon an elemental ally in combat, such as a fire spirit.");
        Set("Nihilatio Gravitas","Erzeugt ein Feld der Schwerelosigkeit mit wählbarer Ausdehnung.","Creates a field of weightlessness with a chosen radius.");
        Set("Solidirid Farbenspiel","Erschafft eine magische Brücke; ihre Länge ist einstellbar.","Creates a magical bridge of a chosen length.");
        Set("Axxeleratus Blitzgeschwind","Beschleunigt einen Verbündeten im Kampf und gibt ihm mehr Bewegungspunkte. Kostet 7 Astralpunkte.","Speeds up an ally in combat and grants extra movement points. Costs 7 astral points.");
        Set("Motoricus Motilitich","Kann kleinere Gegenstände aus der Entfernung bewegen. Funktioniert nur bei passenden Zielen.","Moves small objects at a distance. Only works on eligible targets.");
        Set("Spurlos Trittlos Fährtenlos","Verwischt die Spuren des verzauberten Helden.","Conceals the affected hero's tracks.");
        Set("Transversalis Teleport","Teleportiert die Gruppe zu einer bekannten Stelle, sofern das Ziel zulässig ist. Die Astralkosten hängen von der Entfernung ab.","Teleports the party to a known spot if the destination allows it. Astral cost depends on distance.");
        Set("Über Eis und über Schnee","Erleichtert dem Zaubernden vorübergehend das Gehen über Eis.","Temporarily helps the caster walk safely over ice.");
        Set("Tiere heilen","Kann Lebenspunkte eines geeigneten verletzten Tieres wiederherstellen.","Can restore health to an eligible injured animal.");
        Set("Exposami Creatur","Hilft, Lebewesen in der Umgebung zu entdecken.","Helps detect living creatures nearby.");
        Set("Sensibar wahr und klar","Kann in passenden Situationen Gefühle oder Absichten einer Person erkennen lassen.","Can reveal a person's feelings or intentions in suitable situations.");
        Set("Chamaelioni Mimikri","Tarnt den Zaubernden, solange er sich nicht bewegt.","Camouflages the caster while they remain still.");
        Set("Harmlose Gestalt","Lässt den Zaubernden vorübergehend wie ein Kind aussehen.","Temporarily makes the caster look like a child.");
        Set("Radau","Lässt einen Hexenbesen im Kampf angreifen. Ohne den passenden Besen wirkt der Spruch nicht.","Makes a witch's broom attack in combat. Requires the appropriate broom.");
        Set("Hexenblick","Kann in passenden Situationen helfen, eine Hexe zu erkennen.","Can help identify a witch in appropriate situations.");
        Set("Nekropathia","Erlaubt in bestimmten Situationen, mit einem Toten Kontakt aufzunehmen.","Allows contact with a dead person in certain situations.");
        Set("Adler, Wolf und Hammerhai","Verwandlungsmagie: In Sternenschweif ist vorübergehend eine Hundegestalt möglich.","Transformation magic: Star Trail supports temporarily taking the form of a dog.");
        Set("Feuerbann","Mindert Schaden durch magisches Feuer, etwa von einer Flammenlanze.","Reduces magical fire damage, for example from a lance of flame.");
        Set("Mutabili","Dient laut Handbuch der Erschaffung von Mischwesen.","The manual describes magic to create hybrid creatures.",Availability.Documented);
        Set("See und Fluss","Ermöglicht für eine gewählte Dauer das Atmen unter Wasser.","Allows underwater breathing for a chosen duration.");
        Set("Abvenenum","Reinigt mitgeführten Proviant von Gift oder Verderb. Kein Ersatz für Klarum Purum bei einem vergifteten Helden.","Purifies tainted provisions. Use Pure and Clear to treat a poisoned hero.");
        Set("Aeolitus","Erzeugt einen kräftigen Windstoß.","Creates a strong gust of wind.");
        Set("Claudibus","Versiegelt ein geeignetes Schloss vorübergehend. Wird in passenden Situationen wie dem Türmenü angeboten.","Temporarily seals an eligible lock. Available in contexts such as the door menu.");
        Set("Erstarre","Lässt geeignete Flüssigkeiten erstarren; dazu muss es ein passendes Ziel geben.","Solidifies eligible liquids when there is a suitable target.");
        Set("Hartes Schmelze","Lässt geeignetes hartes Material wie Eis schmelzen. Das funktioniert nicht an jeder Wand.","Melts suitable solid material such as ice. It does not work on every wall.");
        Set("Sturmgebrüll","Beruhigt den Wind in geeigneten Situationen.","Calms the wind in suitable situations.");

        // Do not carry unsupported spell availability forward just because names match.
        return Spells.Select(spell=>changes.TryGetValue(spell.De,out var entry)
            ? spell with { EffectDe=entry.De, EffectEn=entry.En, Status=entry.Status }
            : spell.Status!=Availability.NoStandardEffect ? spell
            : throw new InvalidOperationException("Missing Star Trail description: "+spell.De)).ToArray();
    }
}
