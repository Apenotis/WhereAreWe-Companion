#nullable enable

namespace WhereAreWe.Wpf;

// Original Companion notes; no text, numbered maps or artwork from the publisher.
internal static class RivaCampaignGuide
{
    private static readonly Dictionary<string,(string De,string En)> Routes=new()
    {
        ["RIVA01H"]=("Beginne beim Firun-Tempel und frage nach den Unruhen am Friedhof. Besorg vorher eine Schaufel und Licht. Verfolge Hinweise aus Gesprächen in der Stadt, statt jede Tür auf Verdacht anzulaufen.",
            "Begin at the Temple of Firun and ask about trouble in the cemetery. Take a shovel and light source. Use leads from conversations in town rather than trying every door."),
        ["BORON01"]=("Untersuche auf dem Boronsacker das mittlere der drei Gräber gegenüber dem Eingang. Lege die Planken frei und steige hinab. Stell den falschen Totengräber erst nach deinem Fund in der Gruft.",
            "Investigate the middle of the three graves opposite the entrance. Dig down to the boards and descend. Confront the impostor only after making the discovery in the crypt."),
        ["BORON02"]=("Untersuche nach dem Golem die Leichen in seiner Kammer. Optional: Mit Zange und schwarzem Schlüssel aus der Truhe des Druiden kommst du in die Seitengruft. Nimm die Schutzamulette mit, ohne den Sarg zu öffnen. Die Leiter bringt dich zurück.",
            "Examine the bodies in the golem's chamber after the fight. Optional: the druid's chest contains pliers and the black key for the side crypt. Take the protective amulets without opening the coffin. Leave by the ladder."),
        ["ENVI02"]=("Suche im Umland nach Stipen und nach der Spur der überfallenen Zwerge. Der verwundete Zwerg weist zur Binge. Nimm Licht und Heilmittel mit, bevor du den Eingang benutzt.",
            "Look for Stipen in the outskirts and pick up the trail of the attacked dwarves. The wounded dwarf points towards the mine. Take light and healing supplies before heading inside."),
        ["MINE01"]=("Suche den Zwergenfürsten, aber kehre nach der Begegnung nicht sofort um. Erkunde die Gänge dahinter, bis du den Abstieg in die zweite Ebene findest.",
            "Find the dwarven prince, but do not turn back after meeting him. Explore the passages beyond until you find the way down to the second level."),
        ["MINE02"]=("Halte für die Untoten geeignete Waffen oder Zauber bereit. Bewahre gefundene magische Waffen für den Kampf auf der nächsten Ebene auf. Untersuche die Stellen mit den fünf Fragen und suche danach weiter nach dem Abstieg.",
            "Prepare weapons or spells for the undead. Keep any magical weapons you find for the fight on the next level. Investigate the five questions, then keep looking for a way down."),
        ["MINE03"]=("Sammle die Schriftzeichen im Fallengang; zusammen ergeben sie VERGEBUNG. In der Halle zuerst den beschworenen Dämon mit Magie oder geeigneten Waffen, dann Manresh besiegen. Nimm das Dämonenbuch mit.",
            "Collect the letters in the trapped passage; together they spell VERGEBUNG in the German edition. In the hall, deal with the summoned demon using magic or suitable weapons, then defeat Manresh and take the demon book."),
        ["SEWER01"]=("Geh nach dem Vorfall bei Ariana in die Kanalisation und suche nach Mandara. Die Praiosamulette aus der Gruft können helfen. Lass Mandara mitkommen, damit sie den verborgenen Zugang der Gilde öffnen kann.",
            "After the incident at Ariana's house, look for Mandara in the sewers. The Praios amulets from the crypt can help. Let Mandara join you so she can open the hidden guild entrance."),
        ["SEWER02"]=("Finde das neue Quartier der Gilde. Merke dir den unterirdischen Weg zur Feste und höre dir die Aufträge der Magier an. Für die spätere Jagd auf die Feylamia Mondlaterne und Antihypnotikum bereithalten.",
            "Find the guild's new headquarters. Note the underground approach to the fortress and hear out the mages. Keep the Moon Lantern and an antihypnotic for the later hunt for the Feylamia."),
        ["ENVI01"]=("Der Weg durch den Sumpf führt nicht direkt durch das Haupttor des Turms. Suche den Schuppen beim Garten und nutze diesen Zugang. Merke dir den Rückweg zum Steg.",
            "The path through the swamp does not lead straight through the tower's main door. Look for the shed by the garden and use that entrance. Note the way back to the jetty."),
        ["MAGT01"]=("Untersuche im Garten zuerst die Käfige. Befreie die Tiere, suche nach den vermissten Personen und verfolge Pergors Spur in den Turm.",
            "Check the cages in the garden first. Free the animals, look for the missing people and follow Pergor's trail into the tower."),
        ["MAGT02"]=("Lass dich vom Gestaltwandler nicht vom Weg abbringen. Durchsuche die Räume der Banditen nach nützlichen Gegenständen und erreiche den Aufzug.",
            "Do not let the shape-shifter distract you from finding a way up. Search the bandits' rooms for useful items and reach the lift."),
        ["MAGT03"]=("Sammle die Diamanten auf dieser Etage und behalte sie für die Hindernisse weiter oben. Merke dir die erreichbaren Aufzugshalte, bevor du weitergehst.",
            "Collect the diamonds on this floor and keep them for the obstacles farther up. Note which lift stops you can reach before moving on."),
        ["MAGT04"]=("Rechne in Toranors Gemächern mit Fallen. Durchsuche auch die Bibliothek, bevor du zum nächsten Aufzug und zu Pergors oberster Etage weitergehst.",
            "Expect traps in Toranor's rooms. Search the library as well before continuing to the next lift and Pergor's upper floor."),
        ["MAGT05"]=("Orientiere dich am sechseckigen Raum. Erkunde die Abzweige zu Pergors Privatgemächern und löse dort das Mosaik, bevor du ihn stellst.",
            "Use the hexagonal room as your landmark. Follow the branches to Pergor's private rooms and solve the mosaic before confronting him."),
        ["SHIP01"]=("Suche nach Yann und lass ihn mitkommen, wenn du Hilfe bei der Orientierung brauchst. Beschaffe zuerst die eigene Ausrüstung zurück. Merke dir den Fluchtweg zum Beiboot.",
            "Look for Yann and let him join if you need help finding your way. Recover your own equipment first. Note the escape route to the dinghy."),
        ["SHIP02"]=("Nimm den Schlüssel aus der Kombüse und gelange zur Ruderanlage. Kappe die Steuerseile, bevor du Richtung Beiboot fliehst. Der Klabautermann kann bei richtigen Antworten Zeit verschaffen; ein Kampf hilft hier nicht.",
            "Take the key from the galley and reach the steering gear. Cut the steering ropes before escaping to the dinghy. The ship spirit can buy you time for correct answers; fighting it does not help."),
        ["SHIP03"]=("Hab die Fluchtzeit im Blick. Wenn der Kapitän aus seiner Kajüte flieht, geh zuerst selbst hinaus, statt ihm nachzuklettern oder den Raum sofort abzusuchen.",
            "Watch the escape timer. If the captain flees his cabin, leave immediately rather than climbing after him or searching the room right away."),
        ["SEWER03"]=("Benutze das Antihypnotikum vor der Truhe mit dem Mondkristall. Setze den Kristall in die Mondlaterne und geh damit in den Spiegelsaal zur Feylamia.",
            "Use the antihypnotic before opening the Moon Crystal chest. Fit the crystal into the Moon Lantern and take it to the hall of mirrors to confront the Feylamia."),
        ["FESTE01"]=("Nimm den Schlüssel an der Garderobe und befreie Rohezal. Das Amulett des Offiziers öffnet die Zelle der übrigen Magier. Rede danach mit dem Koch. In Bospers Zimmer die Truhe verschieben und die Urnen mit dem Schreibtischschlüssel holen.",
            "Take the key at the coat rack and free Rohezal. The officer's amulet opens the other mages' cell. Speak to the cook afterwards. Move the chest in Bosper's rooms and retrieve the urns with the desk key."),
        ["STAR01"]=("Sprich mit dem Neckerkönig und nimm Zorka mit. Verfolge die Abtrünnigen zum Fischhändler und löse zuerst das Problem im Keller. Für das Wrack brauchst du den Leuchtstab als Belohnung.",
            "Speak with the king of the neckers and take Zorka along. Track the rebels to the fishmonger's and deal with the cellar first. You need the glow rod he awards for exploring the wreck."),
        ["STAR03"]=("Folge der beobachteten Spur in den Keller des Fischhändlers. Zerschlage die Weinflaschen, dann geh mit Zorka zurück zum König und hol den Leuchtstab.",
            "Follow the trail into the fishmonger's cellar. Break the wine bottles, then bring Zorka back to the king and collect the glow rod."),
        ["STAR02"]=("Benutze den Leuchtstab an den verschlossenen Türen und öffne die Truhe im Bug, auch wenn sie leer ist. Geh mit Zorka lebend zum Neckerkönig zurück. Er gibt dir den Borbaradstab.",
            "Use the glow rod on locked doors and open the chest in the bow even though it is empty. Return to the king with Zorka alive. He gives you Borbarad's staff."),
        ["FINAL01"]=("Bring Stab und Übersetzung der Schriftzeichen zu den Magiern im Gildenquartier. Nach dem Verkleinern im Bau Waffen und Hilfsmittel sammeln. Nimm nach dem ersten Wurmkampf das Ei für den Teleporter mit.",
            "Bring the staff and the translated runes to the mages at the guild headquarters. Once shrunk and inside the lair, gather weapons and supplies. Take the egg after the first worm fight for the teleporter."),
        ["FINAL02"]=("Passiere den Teleporter mit dem Ei. Benutze nach dem Kampf gegen die falsche Königin das Amulett noch nicht; geh durch den versteckten Durchgang weiter. Erst nach dem Sieg über die echte Königin mit dem Amulett die Gruppe wieder vergrößern.",
            "Pass the teleporter with the egg. After fighting the decoy queen, do not use the amulet yet: go on through the hidden passage. Use the amulet to restore the party's size only after defeating the true queen."),
        ["FINAL03"]=("Nutze die Live-Karte, um im Labyrinth Abzweigungen und Sackgassen zu unterscheiden. Markiere geprüfte Wege. Der Ausgang liegt im Südwesten; der Sieg über die falsche Königin ist noch nicht das Ende.",
            "Use the live map to distinguish junctions from dead ends in the maze. Mark routes you have checked. The exit is in the southwest; defeating the decoy queen did not finish the quest.")
    };

    internal static RivaWalkthrough.Section[] Read(RivaWalkthrough.Chapter chapter,bool english)
    {
        if(!Routes.TryGetValue(chapter.Id,out var route))return [];
        return [new(chapter.Name(english),[(null,english?route.En:route.De)])];
    }
}
