#nullable enable
namespace WhereAreWe.Wpf;

internal sealed partial class CloudsGuideWindow
{
    internal static bool IsDarkside(int area) => area is > 256 and < 512 or XeenSession.DarksideSurface;

    private static readonly Hint[] DarkHints =
    [
        new([285], new("Wer braucht Zeldas Kugel?", "Who needs Zelda’s orb?"),
            new("Zelda kennt einen Zauberer in der Stadt, der den Fund deuten kann.",
                "Zelda knows a wizard in town who can identify her find."),
            new("Bring den Orb des Drachenpharaos zu Ellinger. Den Turmschlüssel erhältst du von Nadia, wenn du ihr die Onyxkette aus dem Kanal zurückbringst.",
                "Bring the Dragon Pharaoh’s Orb to Ellinger. Nadia will give you the tower key after you return her Onyx Necklace from the sewer.")),
        new([286], new("Was soll ich im Kanal suchen?", "What should I look for in the sewer?"),
            new("Nadia vermisst Schmuck, den die Ratten gestohlen haben.",
                "Nadia is missing jewellery stolen by the rats."),
            new("Hol Nadias Onyxkette und bring sie ihr in Schlossblick zurück. Hebe auch gefundene Energiescheiben für Ellinger auf.",
                "Recover Nadia’s Onyx Necklace and return it to her in Castleview. Keep any Energy Disks you find for Ellinger.")),
        new([309,310,311,312,297,298,299], new("Wie öffne ich mehr von Kalindras Schloss?", "How do I open more of Kalindra’s castle?"),
            new("Ellinger braucht Energiescheiben, nicht Gold.", "Ellinger needs Energy Disks, not gold."),
            new("Je fünf Scheiben öffnen eine weitere Ebene. Erste Quellen sind die Gremlins und die Sprites beim Tempel von Bark. Später liefern auch Türme und Dimitris Tresore Scheiben.",
                "Each set of five disks restores another level. Start with the gremlins and the sprites near the Temple of Bark. Towers and Dimitri’s safes are later sources.")),
        new([334,335,336,337,338], new("Wofür lohnt sich dieses Verlies?", "What is worth finding in this dungeon?"),
            new("Dimitri braucht etwas, das ihm Trost bringt.", "Dimitri needs something to lift his spirits."),
            new("Hol den Singvogel der Heiterkeit aus dem Verlies der verlorenen Seelen und bring ihn zu Dimitri. Halte 250.000 Gold und Schutzzauber bereit.",
                "Recover the Songbird of Serenity from the Dungeon of Lost Souls and return it to Dimitri. Bring 250,000 gold and defensive spells.")),
        new([304], new("Wie befreie ich die Königin?", "How do I free the queen?"),
            new("Kalindra braucht ihr königliches Erkennungszeichen. Sprich zweimal mit ihr.",
                "Kalindra needs her royal emblem. Speak to her twice."),
            new("Die Königin nennt beim zweiten Gespräch die Kombination. Hole ihre Krone aus dem Tresor auf Ebene 3 von Schloss Kalindra und bring sie zurück.",
                "The queen gives the combination when you speak again. Collect her crown from the safe on level three of Castle Kalindra and bring it back.")),
        new([339,340,341,342], new("Wer wartet oben in der Pyramide?", "Who waits at the top of the pyramid?"),
            new("Der Besitzer des Orbs kann die Suche nach dem seltsamen Fluggerät einordnen.",
                "The orb’s owner can point you towards a mysterious craft."),
            new("Sprich mit dem Drachenpharao auf der obersten Ebene. Sichere dir einen Rückweg, denn nach der Befreiung von Corak musst du erneut zu ihm.",
                "Speak to the Dragon Pharaoh on the top level. Keep a way back; you will need to revisit him after freeing Corak.")),
        new([293,294,305,306,307,308], new("Was braucht Corak vor Alamar?", "What does Corak need before Alamar?"),
            new("Ein Gegenstand in Olympus ermöglicht es Corak, unbemerkt mitzukommen.",
                "An item in Olympus lets Corak travel with you unseen."),
            new("Geh durch die Kanalisation von Olympus zur Seelenbox. Bring sie zu Corak im Raumschiff, bevor du zu Alamar gehst.",
                "Use the Olympus sewers to reach the Soul Box. Take it back to Corak at the ship before confronting Alamar."))
    ];

    private static readonly (Localized Name, Localized Text)[] DarkChapters =
    [
        (new("1. Schlossblick und der Orb", "1. Castleview and the orb"),
         new("Nimm Zeldas Orb an. Suche im Kanal Nadias Onyxkette, tausche sie gegen den Turmschlüssel und gehe zu Ellinger hinauf. Danach erreichst du auch die sonst flüchtende Truhe in Schlossblick.",
             "Accept Zelda’s orb. Retrieve Nadia’s necklace from the sewers, trade it for the tower key and take the orb to Ellinger upstairs. This also lets you catch the chest that flees from you in Castleview.")),
        (new("2. Kalindras Schloss wiederherstellen", "2. Restoring Castle Kalindra"),
         new("Ellinger öffnet die Burg in vier Etappen zu je fünf Scheiben. Drei frühe Scheiben kommen von Gettlewaithe; zwei weitere von den Sprites, wenn du ihren Gefangenen im Bark-Tempel befreist. Für den Tempelschlüssel Nibbler in B-3 zweimal mit Monga-Melonen aus A-3/A-4 besuchen, dazwischen den Tempel aufsuchen.",
             "Ellinger restores four stages at five Energy Disks each. Gettlewaithe can yield three early disks, and the sprites give two when you rescue their captive at the Temple of Bark. To get the temple key, visit Nibbler in B-3 twice with Monga Melons from A-3/A-4, visiting the temple between trips.")),
        (new("3. Sandstadt und das Lied für Dimitri", "3. Sandcaster and Dimitri’s songbird"),
         new("Bring Vespar seinen Smaragdgriff für den Sandstadt-Pass. Weitere Scheiben findest du in den Türmen und bei Riesen oder Ogern. Auf der zweiten Ebene von Schloss Kalindra gibt Megan den Schlüssel zum Verlies der verlorenen Seelen. Halte 250.000 Gold bereit, hole dort den Singvogel und bring ihn zu Dimitri. Seine Tresore helfen, die zwanzig Scheiben vollzumachen.",
             "Return Vespar’s emerald handle for a pass to Sandcaster. Find more disks in towers or from giants and ogres. On Castle Kalindra’s second level Megan can give you the Lost Souls key. Bring 250,000 gold, recover the songbird and take it to Dimitri. His safes help you reach twenty disks.")),
        (new("4. Kalindras Krone", "4. Kalindra’s crown"),
         new("Ambrose beim Greifenpass in B-1 braucht sein Zaumzeug. Lass es bei Natasha in Sandstadt für 50.000 Gold verzaubern und bring es zurück. Ambrose hilft beim Zugang zu Schloss Giftzahn. Sprich im Verlies zweimal mit Kalindra, hole danach ihre Krone aus ihrem Tresor und bring sie zurück. So bekommst du den Schlüssel zur Großen Pyramide.",
             "Help Ambrose at Griffin Pass in B-1: pay Natasha in Sandcaster 50,000 gold to enchant his bridle and return it. Ambrose grants access to Castle Blackfang. Speak to Kalindra twice in the dungeon, retrieve her crown from her safe, and bring it back for the Great Pyramid key.")),
        (new("5. Drachenpharao und Corak", "5. The Dragon Pharaoh and Corak"),
         new("Steige in der Großen Pyramide zum Pharao. Folge seinem Hinweis zum Raumschiff in der Lava südwestlich von Nekropolis und löse Coraks Stasis-Rätsel. Kehre zum Pharao zurück, um den Pass nach Olympus zu erhalten.",
             "Climb the Great Pyramid to the Pharaoh. Follow his lead to the ship in the lava southwest of Necropolis and solve Corak’s stasis puzzle. Return to the Pharaoh for a pass to Olympus.")),
        (new("6. Seelenbox und Alamar", "6. The Soul Box and Alamar"),
         new("Finde über den Kanal von Olympus die Seelenbox. Bring sie zurück zu Corak, bevor du durch Alamar zu Sheltem vordringst. Lass Corak dort seine Aufgabe ausführen. Die Darkside-Schlussquest ist nicht dasselbe wie das gemeinsame Finale beider Kampagnen.",
             "Reach the Soul Box through the Olympus sewers. Bring it to Corak before proceeding through Castle Alamar to Sheltem. Let Corak carry out his task there. Darkside’s finale is separate from the combined ending of both campaigns."))
    ];
}
