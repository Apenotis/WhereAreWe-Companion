# Might & Magic I: Checklistenabnahme

**Geprüft:** englisches GOG-Original mit dessen DOSBox 0.74-2.1, am 7. Dezember 2026. Nur eine getrennte Spielkopie und frische Mapper-Prüfprofile benutzt. Deutsch und Englisch bezeichnen die Mapper-Oberfläche, keine zusätzliche Spielausgabe.

## Sieben Punkte gemeinsam abgleichen

Bewertung für Mapper 1.0, Stand dieses Prüflaufs: **7/7 für den Companion bestätigt**. Die Hauptquest-Hilfe wurde mit getrennten Live-Prüfständen abgenommen; ein lückenloser DOS-Durchlauf vom Start bis zum Finale ist davon getrennt und nicht bestätigt. Die Angaben aus dem GOG-Original gelten nicht automatisch für ScummVM. Native Windows-Spielausgabe bleibt separat nicht anwendbar.

| Nr. | Prüfpaket | Ergebnis | Was den Haken noch verhindert |
| --- | --- | --- | --- |
| 1 | Abgrenzung zum Spiel | **Bestätigt.** Im GOG-Spiel sind Gruppenmenü, Rucksack, Zauberauswahl und Gasthaus vorhanden und werden nicht nachgebaut. Auch ScummVMs Eigenfunktionen sind getrennt erfasst: Speicherstände in beiden Modi, Automap im erweiterten Modus. | Kein Nachbau dieser Menüs. Die externe Karte und Notizen bleiben ergänzende Mapper-Funktionen; die ScummVM-Verbindung zählt unter Nr. 7. |
| 2 | Live-Karte und Kartenbibliothek | **Bestätigt.** In Original-GOG-DOSBox und in ScummVM 2026.4.0 geprüft. Der Menüwechsel Sorpigal → Höhle → Sorpigal aktualisiert Karte, Bibliothek und Nebel ohne Neustart, klassisch und in Enhanced. | Inaktive Karten haben eine statische Vorschau, keinen erfundenen Live-Türzustand. |
| 3 | Spielstand, Erkundung und Notizen | **Bestätigt.** ScummVM klassisch und Enhanced: native Menü-Speicherung, Überschreiben und Wiederladen, neuer Autosave, Nebel und Kennung des exakten Dateistands live geprüft. DOSBox-Reconnect erhält die laufende Karte und Notiz. | Der DOS-Roster ist kein Weltspielstand. Unklare Schreibvorgänge erhalten keine automatische Notizbindung. |
| 4 | Symbole, Legende und Animation | **Bestätigt für belegte öffentliche Objekte.** 109 Schilder, Ausgänge, Treppen und Portale in 41 Gebieten gegen GOG-Daten geprüft. Türanimation, Treppe und Schild im Original, Höhlenportal bis zum Zielgebiet im laufenden ScummVM-Mapper live bestätigt. | Unbekannte Sonderfelder, versteckte Fallen sowie nicht bestätigte Zustände werden nicht als sichtbare Objekte ausgegeben. |
| 5 | Spielmenü, Lösung und Hinweise | **Bestätigt mit gezielten Live-Prüfständen.** Sieben Hauptkapitel, 21 Nebenaufträge und 45 gestufte Hinweisziele auf DE/EN gegen Originaldaten geprüft. Start- und Höhlenhilfe im GOG-DOS-Lauf; Goldschlüssel, goldene Tür, Auge von Goros, Orango, Vulkan-Schlüsselkarte, Projektoren und Hüter in separaten ScummVM-Livetests. Türannahme und Abschluss erneut im Spiel ausgelöst. | Kein durchgehender DOS-Hauptquest-Lauf. Kein automatischer Abschlussstatus; Hinweis-Markierungen bleiben ausdrücklich und nebelsicher. |
| 6 | Zauber- und Gegenstandsbibliotheken | **Bestätigt für die GOG-Ausgabe.** 94 Zauber, 254 lokal gelesene Gegenstände, Suche und Texte auf DE/EN. Keine Spielassets im Mapperpaket, kein zweites Inventar. | Andere Editionen separat qualifizieren; keine angenommene Live-Inventaranbindung. |
| 7 | Editionen, Sprache und Praxistest | **Bestätigt im vereinbarten Umfang.** Original-GOG-DOSBox und ScummVM 2026.4.0 Windows x64, klassisch und Enhanced mit eigenen Xeen-Daten, live geprüft. Automatischer Emulatorwechsel, EN-Erststart, DE nach Neustart und physische 4K-Karte bei 150 % mit sieben Presets getestet. | Unbekannte ScummVM-Builds werden nicht ungeprüft freigegeben. |

Konsolidierter automatisierter Lauf: `book-one-accept` (Decoder, Nebel, Symbolzuordnung, Hilfemenü, Spoilerstufen, Lexika, Archiv- und Notiztrennung, Sprache und Neustart im Testprofil). Separater Originalnachweis: `book-one-guide-live` und `book-one-ui-watch`. Im Liveprotokoll wechselte dieselbe Mapper-Instanz von C-2 (Bibliothek Sorpigal und C-2) über offline zu Sorpigal (ein Startfeld; nur Sorpigal als Live-Karte). Der Mapper schreibt dabei nichts in die Spielstände.

`book-one-reopen-live` verwendet dieselbe spielbare GOG-DOSBox-Partie vor und nach einem Neustart des Mappers. Die erkannte Prozessidentität (Prozessnummer plus Startzeit), Karten-ID und Position stimmen überein; die separat im Testprofil hinterlegten Felder und die Notiz sind wieder verfügbar. Das Profil allein zeigt keine Live-Karte. Die Originaldaten bleiben unverändert. Stock-GOG startet das Gastprogramm und schließt DOSBox danach; ein manuelles Neustarten eines Gasts in einer fremden DOSBox-Konfiguration ist keine nachgewiesene Wiederherstellung.

[ScummVM: die zwei Spielmodi und ihre eigene Speicherfunktion](https://www.scummvm.org/en/news/20230608/).

## Fehlerbehebung am Gebietswechsel

Im ersten WPF-Liveprotokoll wechselte die Spielposition von Sorpigal 1/492 kurz auf 1/170, bevor die Karten-ID auf C-2 24/170 nachzog. Dadurch wurde im Mapper eine fremde Kachel auf der Stadtkartenmaske aufgedeckt. Der Book-One-Übergangsschutz hält solche Positionssprünge kurz zurück. Im Wiederholungslauf wechselte WPF direkt von 1/492 auf 24/170 und zurück auf 1/492; die alte Karte erhielt die fremde Kachel nicht. Ein stabiler Sprung innerhalb derselben Ebene wird nach kurzer Frist akzeptiert. Das Originalspiel wurde nicht verändert.

Die Reihenfolge der 55 Karten stammt aus der Overlay-Tabelle der originalen GOG-MM.EXE und dem Index in MAZEDATA.DTA. Bezeichnungen sind Mapper-Labels und keine Übersetzung des Spiels. Die Abnahmeroute lässt sich mit `book-one-ui-watch` und der regulären Sorpigal-Gruppe (Ausgang am südlichen Rand, in C-2 am Eintrittsfeld nach Norden drehen) nachvollziehen. Automatisierte Decoder-/Übergangstests: `dotnet run --project tests/AdapterChecks -c Release -- book-one`.

Quellen: [New World Computing: Originalhandbuch](https://www.mocagh.org/nwc/mm1-manual.pdf), [Originales Lösungsbuch](https://www.mocagh.org/nwc/mm1-hintbook.pdf), [ScummVM-Kompatibilität](https://www.scummvm.org/en/compatibility/), [ScummVM: Ankündigung und erweiterter Modus](https://www.scummvm.org/en/news/archive/). Die ScummVM-Kartenimplementierung diente zum Gegenabgleich einzelner Kartennamen, nicht als Ersatz für das DOS-Original.


WPF-Prüfung: `book-one-guide` testet Sichtbarkeit, DE/EN, Suche und das gestufte Einblenden der Koordinaten. `book-one-guide-live` öffnet die Hilfe aus den Spieloptionen einer echten englischen GOG-DOSBox-Partie.


Die Treppe führt im echten DOS-Spiel von (Karte 1, Block 494) nach (Karte 6, Block 494) und zurück. Beide Karten blieben im WPF-Test verfügbar; die Höhle zeigte beim Eintritt nur das eine betretene Feld. Die Symbole folgen dem nativen Spezialfeld-Merkmal. Der lexikalische Originaltest verlangt 254 Einträge aus der Spielkopie und prüft das jeweils geöffnete Gebiet. Die Besonderheit der Charakter-Sicherung im Gasthaus beschreibt auch das [Originalhandbuch I+II](https://www.mocagh.org/nwc/mm1-2-manual.pdf#page=15); ein Gasthaus-Schreibsignal ist kein zuverlässiges Laden einer Weltkarte.


**Kartenmarkierungen:** Erst die letzte Hinweisstufe bietet den Knopf an. Er markiert einen bestätigten Ausgang, eine Treppe oder eine belegte Hauptquest-Stelle. Im Nebel erscheint nur ein Punkt; der Erkundungsstand bleibt unverändert. Unbelegte Ziele, alte Hinweisfenster und andere Gebiete dürfen keine Markierung setzen. `book-one-hint-data` prüft 4 Passagen und 25 Queststellen anhand der Original-GOG-Kartendaten. Bei Queststellen werden Ereignisposition, Blickrichtung und Spezialfeld aus lokalen Originaldaten abgeglichen; keine Originaldateien werden ausgeliefert. Im Seelenlabyrinth ist das eindeutige Spezialfeld der Anker.

**Gebündelter Nachweis:** `book-one-accept` klickt die Stufen jedes neuen Ziels auf Deutsch und Englisch durch und prüft Nebel, erkundetes Ziel und Gebietswechsel. `book-one-guide-live` prüft an einer laufenden Original-GOG-Partie den Stadtausgang in Sorpigal und nach dem Treppenübergang den Auftraggeber in der Höhle. Das ist kein Live-Durchspiel aller späteren Quests. Rätselzustände werden nicht aus einer gesetzten Markierung abgeleitet.

Ereignisabgleich: [ScummVM-Implementierung der MM1-Karten](https://github.com/scummvm/scummvm/tree/master/engines/mm/mm1/maps) und [Original-Lösungsbuch](https://www.mocagh.org/nwc/mm1-hintbook.pdf). Die Markerpositionen stammen aus der lokalen DOS-Ausgabe.

## Tür und öffentliche Schilder

Im originalen GOG-DOSBox-Spiel war die Tür zwischen (9, 9) und (10, 9) in Sorpigal verschlossen. Beim Aufstoßen löste sich zuerst eine Falle; nach der tatsächlichen Öffnung und dem Schritt auf (10, 9) meldete der Mapper auf beiden Seiten eine offene Tür. Die unveränderten Kartendaten und eine frische Originalpartie bestätigen den geschlossenen Ausgangszustand. Das Original setzt den Sperrzustand teilweise nur auf einer Seite. Der Mapper behandelt deshalb zwei Türseiten als eine offene Tür erst dann, wenn beide freigegeben sind. Einseitige Kanten und Kartenränder bleiben unverändert.

Sieben öffentliche Schilder (fünf in Sorpigal, zwei in der Höhle) werden anhand des eigenen GOG-Originals verifiziert. `book-one-hint-data` prüft ihre Ereignispositionen, die Legende und den unveränderten Nebel; `book-one-guide-live` protokolliert den Türzustand und das erkundete Ladenschild. Ereignisse wurden mit [Sorpigals öffentlicher Ereignistabelle](https://github.com/scummvm/scummvm/blob/master/engines/mm/mm1/maps/map00.cpp) und den [Höhlenereignissen](https://github.com/scummvm/scummvm/blob/master/engines/mm/mm1/maps/map05.cpp) abgeglichen. Die Falltür bleibt unverraten; weder Kampfereignisse noch andere Spezialfelder gelten pauschal als Schilder.

## Gebündelte Restabnahme

Ein Start deckt alle sieben Kategorien ab. Für den vollständigen Nachweislauf zuerst eine **isolierte** Original-GOG-DOSBox-Partie bis Sorpigal laden und während des Laufs stehen lassen:

```powershell
pwsh -File tools/Test-BookOne.ps1 -GameFolder "<GOG-Spielordner>" -LiveDosBox -NativeSaveA "<MM1-ScummVM-Autosave A>" -NativeSaveB "<MM1-ScummVM-Autosave B>" -Regression -RequireReleaseReady
```

Der Lauf schreibt `checklist.json` und Einzelprotokolle in den ausgegebenen Testordner und prüft alle unabhängigen Schritte auch bei einem Fehlschlag. Ohne `-LiveDosBox` oder ohne das native Save-Paar werden die entsprechenden Teiltests als nicht ausgeführt vermerkt. Exitcode 1 bedeutet Testfehler; Exitcode 2 bei `-RequireReleaseReady` bedeutet, dass weiterhin Abnahmen fehlen. Der Renderlauf benutzt originale Sorpigal-Türgeometrie mit nachgebildetem Öffnungszustand und ist kein Desktop-Dauertest. Der ScummVM-Dateitest ist kein Mapper-Livetest.

Im gebündelten Windows-Lauf vom 7. Dezember 2026 bestanden alle neun ausgeführten Schritte: Decoder, Spielhilfe/Lexika, Kartenarchiv/Notizen/Sprache, Originaldaten, Renderprüfung, natives ScummVM-Autosave-Paar, die beiden GOG-Livetests in Sorpigal und EOB-I/II-Regression. Die Mapper-Spielhilfe zeigte 254 Originalobjekte; die erkundete Kachel mit Ladenschild und ihre Notiz waren nach einem Neustart des Mappers in derselben DOSBox-Partie erhalten. Der damalige Lauf blieb bei **2/7**. Die späteren manuellen Liveprüfungen stehen unten und in der obigen Tabelle; der Runner zählt sie nicht automatisch mit.

Mit `-Desktop4K` kommt der Test der physischen 4K-WPF-Kartenfläche hinzu. Für `-ScummRestartExecutable "<ScummVM.exe>" -ScummRestartGameCopy "<isolierte GOG-Spielkopie>"` muss die DOSBox geschlossen sein. Die vorherige GOG-Liveprüfung kann mit `-DosEvidenceReport "<checklist.json>"` übernommen werden; das akzeptiert nur einen direkt ausgeführten GOG-Lauf mit dem gleichen Mapper-Build-Hash. `book-one-emulator-switch` und `book-one-door-live` sind separate interaktive Prüfschritte; sie beobachten den echten Mapper, senden aber selbst keine Spieleingaben.

### ScummVM-Liveanbindung und Offenlegung der Grenzen

ScummVM 2026.4.0 Windows x64 ist auf die geprüfte Executable-Prüfsumme begrenzt. Die Karten-/Positionsdaten kommen direkt aus dem laufenden Spiel; die 55 Karten des DOS-Originals behalten ihre Mapper-IDs. Ein zusätzliches ScummVM-internes Gebiet wird nicht als DOS-Karte ausgegeben. Der Nebel wird aus der nativen Erkundungsmaske aufgebaut. Die nicht aktive Karte bekommt, sofern die GOG-Daten aus dem abgeglichenen Profil verfügbar sind, eine statische Vorschau, keinen Live-Türzustand. Beim tatsächlichen Wechsel von Original-DOSBox zu ScummVM blieb der Mapper offen und übernahm keine aktive Notiz der vorherigen Partie.

Beim Start in einem expliziten nativen Slot verifiziert der Mapper die Erkundungsmaske, Karte, Position und Blickrichtung gegen dessen unveränderten Dateistand. Der A/B/A-Test lud die beiden echten ScummVM-Autosaves in getrennten Emulatorstarts und kontrollierte im selben Mapper 1/2/1 erkundete Felder sowie getrennte, im Mapper-Prüfprofil vorbereitete Notizen. Der produktive Pfad berücksichtigt außerdem geänderte Menü-Slots und beobachtete Autosave-Schreibvorgänge; der spätere Live-Menütest bestätigt beide Pfade im klassischen und im Enhanced-Modus. Ein bloßer Zeitstempel oder ein nicht eindeutig zuordenbarer Stand darf keine Notizen zurückholen. Grundlage: [ScummVM Engine, Menüladen und Save-Header](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/engine.cpp).

Nebenhinweise: [Lord Archer](https://github.com/scummvm/scummvm/blob/master/engines/mm/mm1/maps/map40.cpp) ist eine optionale Begegnung, [Lord Ironfist](https://github.com/scummvm/scummvm/blob/master/engines/mm/mm1/views/interactions/lord_ironfist.cpp) vergibt Aufträge. Der Mapper markiert nur die nachgewiesenen Orte, setzt ohne beobachteten Spielzustand aber kein Abschluss-Häkchen.

ScummVM 2026.4.0: Der isolierte `--detect`-Aufruf wurde mit `0xc0000374` beendet. Ein explizit konfiguriertes MM1-Testziel startete dieselben GOG-Dateien bis zum klassischen Titel und Vorspann unter ScummVM. Das ist ein Startnachweis, kein Nachweis für eine Spielstandzuordnung. Eine neue ScummVM-Version gilt für den Mapper erst nach erneuten Karten- und Spielstandtests als geprüft.

## ScummVM-Spielstandvorbereitung

Der Vergleich mit der portablen [ScummVM-Version 2.9.1](https://downloads.scummvm.org/frs/scummvm/2.9.1/) änderte den klassischen Titelstart im isolierten Profil nicht. Um den Vorspann als Fehlerquelle auszuklammern, wurden aus der unveränderten DOS-Startgruppe zwei ausdrücklich künstliche QA-Startstände angelegt. ScummVM 2026.4.0 lud mit `--save-slot` beide Zustände sichtbar: Sorpigal am Gasthaus (8, 3, Norden) sowie die darunterliegende Höhle (14, 0, Westen). Bewegung in Sorpigal und die Treppenabfrage nach einer Drehung in der Höhle funktionierten. Weder das Speichermenü noch ein neuer vom Emulator geschriebener Slot wurde in diesem Lauf bestätigt. Kein Save/Load-Livetest bestanden.

`book-one-scumm-make-fixtures <ROSTER.DTA>` erstellt bei der englischen Startgruppe beide isolierten Prüfdateien in einem neuen temporären Ordner. `book-one-scumm-save-probe <090> <091>` prüft Version, Kartenkennung, Koordinaten, Blickrichtung, getrennte Erkundungsdaten und verweigert beschädigte Eingaben. Das ist nur Diagnose, kein Import in den Mapper. Der [MM1-Serializer](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/mm1.cpp) und die [Kartenserialisierung](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/maps.cpp#L194-L225) unterscheiden sich vom DOS-Roster. Ein späterer nativer Save/Load-Test muss Erkundung und Position statt flüchtiger Türzustände vergleichen.

## Nativer ScummVM-Speicher- und Startladetest

In einem isolierten ScummVM-2026.4.0-Profil mit englischen GOG-Daten schrieb ScummVM selbst zwei Autosave-Zustände in Sorpigal. A enthält (8, 3) mit Blick nach Osten, B nach einer Drehung und einem Schritt (8, 4) mit Blick nach Norden. B enthält genau ein zusätzlich erkundetes Feld; A enthält dieses Feld nicht. Beide Originalschreibstände wurden für den isolierten Test unverändert auf zwei Test-Slots kopiert. In getrennten ScummVM-Starts lud zunächst B und danach wieder A. Der unterschiedliche Blick im Spiel bestätigte beide Ladezustände; die Erkundungsdifferenz ist über den Dateitest belegt. Das ist kein In-Session-Menütest und kein Nachweis einer Rücksetzung im Mapper.

Der native Schreiber verwendet **56** Erkundungsmasken, eine mehr als die konstruierten QA-Startdateien mit 55. Die gespeicherte Position steht daher 256 Bytes später. `book-one-scumm-native-pair <A> <B>` prüft die beiden nativen Zustände, die Zusatzkachel und den Zeiger auf ScummVMs erweiterten Save-Header. Der Test verweigert einen falschen Maskenzähler und beschädigte oder fehlende Footer. Keine Spieldateien oder Spielstände werden mitgeliefert. Die zuletzt geänderte Datei ist kein Ladesignal: Für Mapper-Notizen und Rewind zählt erst ein nachgewiesener, eindeutig geladener Slot.


## Nativer ScummVM-Menütest in derselben Partie

Im isolierten Profil öffnete die mittlere Maustaste das native Menü. Zwei echte Autosave-Dateistände in Sorpigal und ein von ScummVM regulär geschriebener manueller Testslot in der Höhle dienten als Ausgangspunkte. Ohne Neustart wurden Slots 2, 1, 3 und erneut 3 geladen. WPF prüfte ursprüngliche Verbindung, genaue Position, Nebelmaske, sichtbare Bibliothek und die dem exakten Dateistand zugeordneten Testnotizen. Beim Wiederladen von Slot 3 verschwand eine ungespeicherte Notizänderung. Die vier Menüprüfungen bestanden sowohl klassisch als auch Enhanced.

Beide Modi schrieben außerdem einen neuen Autosave mit passender Mapper-Notiz. Die bytegleiche Kopie in einem freien Prüfslot stellte diese Notiz nach einer weiteren ungespeicherten Bearbeitung wieder her. Der freie Slot war nötig, weil ScummVM vor dem Laden den Autosave-Slot überschreiben kann. Der Mapper ordnet in einem gleichzeitigen Lade- und Autosave-Sample nicht die neu geladenen Notizen dem vorher gespeicherten Spielzustand zu. Manuelle Schreibvorgänge wurden im folgenden Prüflauf ergänzt und separat nachgewiesen.

Enhanced startete im getrennten Prüfprofil mit der eigenen XEEN.CC im isolierten Spielordner. Die Zuordnung zum Mapper verlangt weiterhin dieselbe ScummVM-Executable-Prüfsumme und geprüfte Live-Kartendaten. Live-Karte, Blickrichtung, Nebelmaske und aktive Bibliothek wurden auch direkt in WPF bestätigt.

Reproduktion: book-one-scumm-menu-live <isolierter Saveordner> <ScummVM-PID>. Das Testprofil erwartet Sorpigal (8,4) beim Start, Sorpigal (8,3) in Slot 2, Höhle (14,0) in Slot 1, Sorpigal (8,4) in Slot 3 und einen freien Slot 4. Keine produktiven Profile oder Spielstände verwenden. Der Prüfer beobachtet, die Ladeeingaben erfolgen im echten ScummVM-Fenster.


## Manuelles Speichern, Höhlenportal und Finale (8. Dezember)

Im nativen Speichermenü von ScummVM wurde bei deaktiviertem Autosave ein freier Slot geschrieben und überschrieben, klassisch und Enhanced. Der Mapper behielt beide Notizversionen zur jeweiligen Datei-Revision. Er stellte beim anschließenden Laden die zweite Version wieder her und verwarf die danach absichtlich geänderte Entwurfsnotiz. Die Bindung verlangt ein beobachtetes Menü, eine neue vollständige Dateirevision, eindeutige Herkunft im einzigen ScummVM-Prozess und Übereinstimmung von Position, Richtung und Erkundungsmaske. Bei gleichzeitig erkanntem Ladeereignis wird nicht geschrieben. Reproduktion: book-one-scumm-manual-live <isolierter Saveordner> <ScummVM-PID>, Sorpigal (8,4) und freier Slot 5.

Der Portaltest startet auf einer getrennten, positionspräparierten Testkopie eines nativen Saves. Das Originalereignis wird durch die Drehung an Feld (15,0) ausgelöst und im Enhanced-Spiel bestätigt. WPF markiert das erkundete Portal in Gebiet 6, Kachel 495, und folgt in derselben Verbindung bis Gebiet 7, Kachel 232, samt Bibliothekseintrag. Ein kurzes Zwischenbild mit nicht konsistenten nativen Daten unterbricht die Verbindung nicht mehr; der Mapper hält die letzte gültige Karte höchstens 750 ms. Reproduktion: book-one-scumm-portal-live <ScummVM-PID>.

Am Finale wurde der echte Hüterdialog mit und ohne vorbereitete Questvoraussetzungen getestet. Die Gruppe ohne Voraussetzung wurde abgewiesen, die Gruppe mit vorbereiteten Fortschrittsflags erhielt die Abschlussmeldung. Die WPF-Spielhilfe am echten Live-Punkt zeigt die Markierung erst nach drei Hinweisen und deckt dabei kein weiteres Feld auf. Die Gruppe wurde für diese Einzelprüfung direkt auf dem Finale-Feld gestartet; das ersetzt keinen durchgehenden Hauptquest-Test.

## Zusammenhängender Hauptquestlauf: Beginn am 8. Dezember

Frisches isoliertes ScummVM-Enhanced-Profil mit unverändertem GOG-Original und eigenem XEEN.CC. Kein vorbereiteter Save geladen: Sorpigal im Startmenü gewählt, sechs Figuren aus dem originalen Roster ins Team genommen, Gasthaus verlassen. WPF sah Sorpigal auf Mapper-Kachel 392 mit genau einem erkundeten Feld. Von dort über die reguläre Treppe zur Höhle, die Südpassage geöffnet und im Seitengang bis (7,2) gespielt; hier begann die feste Flesh-Eater-Begegnung. Der Standardkader ist auf Stufe 1, und der unmittelbare Rückzug wurde vom Spiel abgelehnt. Die Schriftrolle wurde noch nicht aufgenommen. Der vorherige nativ geschriebene Zwischenstand in Slot 1 liegt bei (13,0); SHA-256: 8CE9720680C285344C94B5716AD19FF662A5D342DE6FFC02EBCFC166E736C20D. Keine Änderung an den Nutzer-Spielständen oder Questdaten. Weiterhin 6/7.

### Fortsetzung: Training an der Oberfläche

Die erste feste Höhlenbegegnung setzte schon in Runde 1 beide Frontkämpfer außer Gefecht. Der eigene native Zwischenstand wurde geladen; die unversehrte Gruppe kehrte über die Treppe nach Sorpigal zurück und verließ die Stadt regulär nach C-2. In C-2 wurden Brunnen und regulärer Kampf gegen sechs Bottle Rats gespielt; nach Sieg, Beute und erfolgreicher Rast steht die Gruppe bei (4,9), Karte 24/Kachel 196. WPF bestätigte die Live-Karte mit 22 erkundeten Feldern und Bibliothekseintrag. Nativer Slot 5 (SHA-256 EC4550E441A34842172F5AB769D095495BF0298A7BA08DE6596C479F8CB57874), keine Änderung an produktiven Saves. Die erste Schriftrolle ist weiterhin offen, daher 6/7.


### Fortsetzung: Sorpigal

Im selben echten Lauf den zweiten Brunnen in C-2 erreicht und über den regulären Stadteingang nach Sorpigal zurückgekehrt. Dort den Kampf gegen fünf Slither Beasts gewonnen (104 EP pro Überlebendem), beim Schmied Kettenhemd und kleinen Schild gekauft und die Stadt-Rast beendet. Die Gegenstände liegen in Crags Rucksack; das Anlegen über die Ziffernauswahl in Enhanced ist noch nicht bestätigt. Anschließend nativ in Slot 6 gespeichert (SHA-256 820ECCC867985F5016C9641430A2D26135DF0B209BC4975044EBD1989ACB784E). Erste Schriftrolle und durchgehender Questabschluss nicht bestätigt; weiterhin 6/7.

### Fortsetzung: Zurück in der Höhle unter Sorpigal

Im selben nativen Spielverlauf über die Südosttreppe von Sorpigal wieder zur Höhle gewechselt. Fünf Bottle Rats besiegt, den bewusstlosen Sir Galand mit First Aid wieder auf 8 LP gebracht, den Seitengang erreicht und dort Light gewirkt. Nativer Slot 8 bei (8,2), Blickrichtung West (SHA-256 02B31FED7297C7922EF40E69EC88A1D33589321BE9C158D0FD793180E6D19E84), ohne veränderte Questflags oder Nutzer-Spielstände. Der Live-Test bestätigte im Mapper Gebiet 6, Kachel 424, West, neun erkundete Felder, Geometrie und Kartenbibliothek. Die erste Schriftrolle ist noch offen.

Für gezielte Einzeltests echte, unveränderte Spielstände vor Questschritten verwenden, soweit sie vorliegen. Jeweils die Aktion im Spiel auslösen und Mapper-Zustand davor/danach vergleichen. Einzeltests bleiben getrennt vom durchgehenden Hauptquestlauf; der offene Nachweis bleibt bei 6/7.

## Separater Botenauftrag-Stichprobentest (8. Dezember, abends)

Vom unveränderten nativen Slot 8 eine separate Prüfreihe erstellt. Nur Kartenkennung, Position und Blickrichtung auf Kopien vorbereitet, weder Figuren noch Inventar oder Questfortschritt verändert. Im Spiel den Auftrag des Einsiedlers angenommen und die Vellum Scroll im Rucksack gesehen. Nativer Slot 9 (SHA-256 02B7A7F707EDCB7242674EB102D265195E584ADABBF50AEFA55280128A0AE359); WPF bestätigte Gebiet 6, Kachel 417, West, zehn erkundete Felder und die Live-Bibliothek.

Agar nahm die echte Schriftrolle in Erliquin an, vergab 1.000 EP und verwies auf Telgoran. Nativer Slot 12 (SHA-256 B452F7A5F247BAD72303815F26CD927DDCDF0C4109E00CCEC74E193A55AF706E). Telgoran verweigerte in Dusk danach die Annahme. Der native Vergleich der Figurendaten zeigt nach Agar die EP-Gutschrift, aber keine Änderung am Botenstatus. ScummVM 2026.4.0 [aktualisiert den Botenstatus bei Agar nicht wie für den nächsten Schritt nötig](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map04.cpp#L60-L85); [Telgoran prüft außer der Schriftrolle einen späteren Botenstatus](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map03.cpp#L55-L69). Der Befund gilt für diesen Live-Prüflauf in Enhanced, nicht als Nachweis über die Original-DOSBox. Der unveränderte Kampagnenstand blieb erhalten; keine Korrektur an den Spielständen vorgenommen.

Aktueller Gegencheck book-one-accept bestanden (Live-Adapter-Eingabedaten, Hilfefenster DE/EN, Spoilerstufen sowie Wiederanbindung, Nebel, Notizen und Bibliothek in Testprofilen). Die Boten-Stichprobe ersetzt keinen durchgehenden Hauptquestlauf; Status weiterhin 6/7.

## Gegenprobe: Botenauftrag in der originalen GOG-DOSBox

Unveränderte GOG-MM.EXE in der mitgelieferten DOSBox 0.74-2.1, isolierte Spielkopie. Dieselbe Gruppe und die im Spiel erhaltene Schriftrolle aus dem ScummVM-Prüfstand als DOS-Testroster übernommen, nur den Startort auf Erliquin gesetzt. Beim Verlassen des Gasthauses zu Agar gegangen; er gab 1.000 EP und verwies auf Telgoran. Die im DOS-Gasthaus nativ geschriebene Roster-Kopie (SHA-256 CDB041DAAA55AF3DDD50CD537716F584581280BF1EAFD8A623435F1D36C27C17) belegt, dass die sechs aktualisierten Einträge den Botenstatus 2 statt 1 und Crag weiterhin die Schriftrolle besitzen.

Die sechs unveränderten aktualisierten Figurendatensätze mit Dusk als Startort geladen, durch die Stadt zu (8,0) gelaufen und nach Süden geschaut. Telgoran nahm die Schriftrolle an und zeigte +2.500 EP und 1.500 Gold als Belohnung. Der Live-Adapter bestätigte Gebiet 4/Kachel 488, Blickrichtung Süd. Der Botenauftrag scheitert an dieser Stelle also nur in der getesteten ScummVM-Variante, nicht im GOG-Original. Die Stichprobe bestätigt den betreffenden Hinweis, ersetzt aber weder den weiteren Hauptquesttest noch eine durchgehende Kampagne. Originalspielstände sind unverändert; Abnahme weiterhin 6/7.

## Hauptquest-Stichprobe: Brüder und Rubinpfeife

In der originalen GOG-DOSBox Telgorans Folgedialog bis zum Verweis auf Portsmith und Algary bestätigt. Im nativen Dusk-Gasthaus gespeichert: Der Roster-Beleg (C687BC402519F11E1B10270B94728277D11AA7F6C3B3A31360384420DEE0C4E9) enthält fünf eindeutig zuordenbare aktualisierte Figuren mit Botenstatus 4; der ältere Datensatz der sechsten blieb bei 2. In Portsmith unterbrach ein Kampf den direkten DOS-Weg zu Zam vor dem Ziel, daher kein DOS-Live-Nachweis für die Brüder.

Für eine separate ScummVM-Stichprobe die tatsächlich nativ erspielten Figurendatensätze übernommen; die Reisewege wurden durch vorbereitete Positionen ersetzt. In Portsmith und Algary lösten die Originaldialoge Zams und Zoms Hinweise aus. Die nativen ScummVM-Saves zeigen, dass erst die Dialoge die jeweiligen Hinweisbits hinzufügen. Danach bei (15,15) in C-1 mit beiden echten Hinweisen die Truhe ausgelöst und Ruby Whistle im Inventar bestätigt. Die Notiz zur Festung in B-3 wurde angezeigt. Nativer Slot 6 (D4C35FE220C3D939F95EA36942F22AD1294FB5DC8ECD64409AD06B6E43AFB87C). Am Festungseingang wurde die Eingabe der Anzahl Pfiffe angezeigt; der eigentliche Übergang und Goldschlüssel sind nicht bestätigt. Weiter 6/7; die Hauptquest ist nicht durchgespielt.

## Festungsübergang und Korrektur des Goldschlüssel-Hinweises

Die Pfeifenabfrage war im isolierten ScummVM-Test mit Classic und Enhanced per Testeingabe nicht zu bestätigen. Deshalb das in der Brüder-Stichprobe tatsächlich erspielte Inventar in einen separaten DOS-Prüfroster übernommen. In der unveränderten GOG-DOSBox von Portsmith bis B-3 gelaufen, bei (14,2) nach Osten geschaut, zweimal gepfiffen und den Treppendialog bestätigt. Der Live-Adapter zeigte danach Gebiet 42, Kachel 232, Ost, entsprechend (8,8). Ein Kampf gegen Ranken unterbrach den Weg zur unteren Ebene.

Der Gegencheck der Belohnungslogik an der [Hundestatue](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map42.cpp) zeigte einen falschen Hinweis: Die zwei Truhen im Norden enthalten Gold, keinen Goldschlüssel. Die DE/EN-Hilfe zeigt jetzt auf die Hundestatue in Gebiet 43 bei (3,4), Blickrichtung Ost. Native OVR-Daten und der ScummVM-Dialog am positionspräparierten Prüfpunkt bestätigen den Ort. In diesem Prüfstand fehlte der im DOS-Lauf durch die Treppe erspielte Eintrittsstatus; die Statue gab deshalb keinen Schlüssel. Der echte Schlüsselerhalt bleibt offen, weiterhin 6/7.

## Goldschlüssel: positive und negative Stichprobe

In der originalen GOG-DOSBox endete die Testgruppe auf dem Weg zur unteren Festungsebene im Ranken-Kampf. Kein neuer DOS-Live-Nachweis für die Statue. Für eine separate ScummVM-Enhanced-Stichprobe im bestehenden isolierten Stand an der Statue nur die zwei beim bestätigten Treppendialog erwarteten Eintrittsbits gesetzt. Der Botenstatus war bereits aus dem früheren Test vorhanden; es wurde kein Goldschlüssel vorab eingetragen. Das Spiel zeigte nun die Bestätigung über 10.000 EP, gegenüber der Frage nach Entweihung ohne Eintrittsstatus. Danach im Spiel **Suchen → Beutel öffnen → Figur wählen**: Crag The Hack found Gold key. Nativer Slot 9, SHA-256 026F3EE722C4DB1B6582EE87AB086FC767A1F4DC0B33099394867B664E6BAAB2. DE/EN-Hilfe um das manuelle Aufnehmen ergänzt.

Burg Doom, zweiter positionspräparierter Gegencheck bei (7,7), Blick Nord: ohne Schlüssel landete die Gruppe bei (7,6), mit dem an der Statue aufgenommenen Schlüssel blieb sie vor der sichtbaren Tür. Das bestätigt die Zugangsprüfung, noch nicht das Öffnen des Türblatts oder den Dialog hinter der Tür. Der echte durchgehende Lauf bleibt offen, weiterhin 6/7.

## Weitere Live-Stichproben: Alamar, Seelenlabyrinth und Astralprojektoren

In ScummVM Enhanced den nativen Slot 9 mit tatsächlich aufgenommenem Goldschlüssel verwendet und nur die Position hinter der goldenen Tür vorbereitet. Der echte Alamar sprach bei (7,8), Nord. Den Beutel geöffnet, die Aufnahme des Eye of Goros gesehen und in Slot 14 nativ gespeichert (SHA-256 7725750F30D773148F5BDF28E976CEA65F5103A24AF97439FDC5FC6586020F0B). Die Öffnung der goldenen Tür selbst wurde damit nicht nachgewiesen.

Slot 14 nur zur Zielposition in Burg Alamar kopiert. Mit dem im Spiel erhaltenen Auge entlarvte sich der falsche Alamar im nativen Dialog, ohne einen separaten Benutzen-Befehl. Enhanced und Classic bestätigten den echten Übergang zu Orango in Gebiet 49 bei (6,0). In Enhanced erschien SHELTEM im Eingabefeld, ließ sich über die Testeingabe aber nicht abschicken; keine bestätigte Rückkehr und kein neuer Nachweis für Orangos Fortschrittsbit. Kein positiver Nachweis für die Vulkan-Schlüsselkarte in diesem Lauf.

Fünf getrennte, positionspräparierte ScummVM-Prüfstarts aktivierten die Astralprojektoren 1 bis 5 jeweils über das native Spielereignis. Jeder zeigte seine eigene Nummer und setzte die Gruppe bei (8,5) in Sorpigal ab; die Position nach dem Reset wurde live gegengeprüft. Ein Projektor wurde zusätzlich nativ gespeichert. Damit ist das Rückkehrverhalten live bestätigt, nicht die gesamte Abfolge mit fünf angesammelten Projektorbits und anschließendem Heiligtum. DE/EN-Fassung von Anleitung und Hinweisen entsprechend korrigiert. Die durchgehende Hauptquest bleibt unbestätigt: 6/7.

## Orango mit physischer Eingabetaste bestätigt

Die vorbereitete Antwort im bestehenden ScummVM-2026.4.0-Enhanced-Test wurde mit der physischen Eingabetaste angenommen. Live-Rückkehr in Gebiet 1, Sorpigal (8,5), Nord. Der native Slot 17 (SHA-256 58BFCC5F9A67E0E1BAD3DA8B174E3EF831D75D45640BCBB3251E40E3FE4CFC90) enthält bei allen sechs Figuren den bestätigten Fortschrittswert 0x40 statt 0x00. Die zuvor fehlgeschlagene Ferneingabe war kein Ablehnen der Lösung durch das Spiel. Für den nächsten Einzeltest nur Position und Blickrichtung in Slot 18 auf den Vulkan gesetzt. Der Gott zeigt die Frage nach Auswahl des Rätsels; die Kartenbelohnung ist noch nicht bestätigt.

## Vulkan-Schlüsselkarte im Spiel erhalten

Im ScummVM-Enhanced-Test Slot 18 beim Vulkan-Gott das Rätsel gewählt. Die physisch bestätigte Antwort GALA führte zum Beutebeutel. Mit Open It geöffnet; das Spiel meldete den Erhalt der Key card bei Crag. Der native Slot 19 (SHA-256 E9CE3E5CC8F0A1BB55CDBF0722499910D5722CF4678F5D35F065E3E53AE4664B) enthält die zuvor nicht vorhandene Key card (ID 253); der bei Orango erworbene Fortschritt aller sechs Figuren blieb erhalten. Ab hier steht ein Spielstand mit beiden tatsächlich ausgelösten Questschritten für die Astralprüfung bereit. Damit ist noch kein durchgehender Hauptquestlauf belegt.

## Zusammenhängende Astralprüfung bis zum echten Finale

Die Gruppe aus Vulkan-Slot 19 (Orango erledigt, tatsächlich aufgenommene Key card) löste alle fünf Projektor-Ereignisse der Reihe nach in derselben ScummVM-Enhanced-Testkette aus. Nach jeder Rückkehr nach Sorpigal nativ gespeichert und nur die Position für den nächsten Prüfpunkt vorbereitet. Kein Questbit und kein Gegenstand wurde in der Astral-Testkette gesetzt. Bei allen sechs Figuren wuchs der Fortschritt von 0x40 über 0x41, 0x43, 0x47 und 0x4F auf 0x5F. Der Nachweis mit allen fünf Projektoren ist Slot 10 (SHA-256 82D52B1E6B4C1B6E5F7114513F1854400ED689E1D907A9CA49F6DE88F663E60F).

Gegenprobe am Heiligtum (7,10), Süd: dieselbe Karte wurde mit vier Projektoren abgelehnt und mit fünf angenommen. Danach die Tür im Spiel mit Bash geöffnet, südlich in den Raum hineingegangen, nach Westen zum Hüter bei (6,7) gelaufen und den vollständigen Abschlussdialog einschließlich Wertung (402479), Abschlussbelohnung und Verweis auf Gates to Another World ausgelöst. Nativer Slot 13 (SHA-256 78FB80D3A879A7C260D79D69D9D848C229120F43F05C54F843C789B8E272E3CA) zeigt bei allen sechs Figuren den vom Spiel gesetzten Wert 0xFF statt 0x5F. Türaktion und Route in DE/EN ergänzt.

Das Finale ist im zusammenhängenden Prüflauf bestanden. Nicht damit abgenommen ist ein ununterbrochener Hauptquestlauf ab Sorpigal: Der belegte DOS-Botenablauf, die Festung und die ScummVM-Prüfstände wurden separat ausgeführt, und der echte Durchgang an der goldenen Tür in Burg Doom blieb bislang offen. Der Projektmonitor bleibt daher bei 6/7.

## Goldene Tür und der wahre Alamar live bestätigt

ScummVM Enhanced 2026.4.0: Isolierten Slot 14 mit im Spiel erhaltenem Goldschlüssel vor der verschlossenen Tür geladen, (7,7), Nord. Versuche mit Aufbrechen lösten tödliche Fallen aus; den Prüfstand neu geladen. Nach zwei Fehlversuchen meldete Entriegeln mit dem Gauner Erfolg. Ein Schritt nach Norden erreichte (7,8), Nord, und löste Alamars Dialog ohne Positionsänderung außerhalb des Spiels aus. Beutel im Spiel geöffnet und die Inventarmeldung für das Auge von Goros bestätigt. Nativer Slot 15, SHA-256 EDD6C4D2530D1E53C45F9B24A6AE359EE4D48D4AAEA62F841B4BE1CCA19FB699. Der Goldschlüssel allein entriegelt die Tür nicht; DE/EN-Hilfe und genauer Hinweis entsprechend ergänzt.

Diese Stichprobe belegt den zuvor offenen Türdurchgang samt Belohnung. Die getrennten Prüfstände ersetzen keinen ununterbrochenen Hauptquestlauf ab Sorpigal. Dieser bleibt unbestätigt (6/7).

## Durchgehende DOS-Partie: Botenrolle ohne vorbereiteten Spielstand erhalten

Nach dem ersten gescheiterten Versuch aus dem regulären Sorpigal-Gasthaus erneut mit demselben Originalkader aufgebrochen. Beim Schmied gekauft und angelegt: Ringpanzer und Kurzschwert für Crag, Schuppenpanzer und Kurzschwert für Sir Galand. Ausrüstung im DOS-Gasthaus gespeichert. Mit normalem Treppenübergang in die Höhle, die vier aufeinanderfolgenden Kämpfe gegen Flesh Eaters, Mutant Larvae, Skeletons und Fire Ants gewonnen, zwischendurch gerastet. Swifty hat die letzte Tür zur (1,2) geöffnet; trotz der Pfeilfalle blieb die Gruppe handlungsfähig. Auftrag angenommen, Vellum Scroll im Rucksack von Crag sichtbar (325 EP). Zu Fuß zurück über dieselbe Treppe, im Gasthaus nativ gespeichert: ROSTER.DTA SHA-256 095895E56F9B119E332FC00C273099D4135ACC3FC3D41021BCFD1082396F0A5E.

Original-GOG-DOSBox, isolierte Kopie, keine editierten Spielstände, Questflags oder Positionen. Agar in Erliquin ist der nächste Schritt im selben Lauf. Der durchgehende Endnachweis bleibt offen: 6/7.

## Durchgehende DOS-Partie: Agar in Erliquin

Den nativen Sorpigal-Spielstand mit der Botenrolle nach dem Neustart im Original-GOG-DOSBox geladen, dieselben sechs Figuren gewählt. Das Stadtportal probiert; ohne Edelstein führte die Wahl nach Sorpigal zurück. Zu Fuß über C-2, C-1 und B-1 zu Erliquin, regulärer Eingang bei (13,1). Der Mapper meldete beim Betreten Gebiet 5, (0,7), Ost. Im südlichen Gang bei (4,3) nahm Agar die mitgebrachte Rolle an, meldete +1000 EP und schickte die Gruppe zu Telgoran nach Dusk. Danach im Gasthaus von Erliquin nativ gespeichert: ROSTER.DTA SHA-256 310CE1E02DBC566950910657997F085FC6B7CD9C9CE7C234411437DDDA35155D. Keine Änderungen an Spielstand, Questflags oder Position außerhalb des Spiels; die originale GOG-Installation blieb unverändert.

Der erste Wegversuch nach Dusk wurde in D-1 durch den nativen Wüstenwirbel versetzt. Der bestätigte Agar-Spielstand bleibt erhalten. Nächster Schritt: sicherer Weg nach Dusk, gegebenenfalls mit Kilburns Wüstenkarte aus C-3. Der durchgehende Endnachweis bleibt offen: 6/7.

## Ein zusammenhängender Abnahmelauf ab Erliquin

**Startbeleg:** Original-GOG-DOSBox, Gasthaus Nr. 5, unveränderter Agar-Spielstand mit der ursprünglichen Sechsergruppe. SHA-256 `310CE1E02DBC566950910657997F085FC6B7CD9C9CE7C234411437DDDA35155D`. Die Wüstenposition aus dem ersten, ungespeicherten Versuch gehört nicht zum Startbeleg. Nur im Spiel erzeugte Gasthaus-Checkpoints derselben Gruppe verwenden. Keine anderen Prüfslots, keine bearbeiteten Zustände oder Positionssprünge außerhalb des Spiels.

| Reihenfolge | Route und Voraussetzungen | Erst dann abhaken |
| --- | --- | --- |
| 1. Reise vorbereiten | Erliquin bei (0,7) nach Westen verlassen, B-1 bei (13,1). Auf dem Weg zurück durch C-1 den **Händlerpass bei (5,7)** mitnehmen. In C-2 bei **(9,11)** die Farbe jeder Figur bei der Seherin festhalten; wir brauchen sie später in A-4. Von C-2 nach C-3 zu **Kilburn (6,14)**, Karte annehmen, Inventar prüfen. Vor längeren Strecken Nahrung, Trefferpunkte und Taschenplätze prüfen; verfügbare Stufen in der Stadt trainieren. Nicht ohne Karte durch die Wüste laufen. | Händlerpass, sechs Farbzuordnungen und Wüstenkarte belegt. Falls ohnehin genug Edelsteine vorhanden sind, kann das native Stadtportal einzelne Wege statt einer zweiten Wüstenquerung abkürzen. |
| 2. Botenauftrag vervollständigen | C-3 → C-2 → C-1 → D-1 → E-1. **Dusk (9,11) West** betreten, **Telgoran (8,0) Süd** mit derselben Schriftrolle ansprechen. Danach **Zam (12,2) Ost** in Portsmith (Außenzugang B-3 (3,3)) und **Zom (1,1) Ost** in Algary (Außenzugang D-4 (7,7) Süd). Bei den Town- und Richtungswechseln den Status live prüfen; eine stille Ankunft ist kein Questnachweis. | Telgoran akzeptiert die Rolle; beide Brüder liefern ihre Hinweise. |
| 3. Pfeife und Goldschlüssel | Die Truhe **C-1 (15,15)** nach beiden Brüdern öffnen und die Rubin-Pfeife im Gepäck sehen. In **B-3 (14,2) Ost** die Pfeife zweimal blasen und die Treppe mit Y nehmen. Ab ENF1 (8,8) die östliche Abstiegstreppe **(14,12), Ost** als nächsten Wegkandidaten prüfen: O4, N4, O2. Auf dem Westweg löste (4,12) im DOS-Lauf einen Ranken-Kampf aus. Nordtruhen und unnötige Kämpfe auslassen. Auf Ebene 2 bei **(3,4) Ost** die Hundestatue nicht entweihen, mit S suchen und die Belohnung öffnen. Für die spätere Audienz beim Wechsel in den Nordwesten den **Königspass bei Percella in A-2 (0,15) West** holen, solange die Route dort vorbeiführt. | Rubin-Pfeife, Goldschlüssel und Königspass im Inventar; Kennung, Blickrichtung und echter Ebenenwechsel mit Companion abgeglichen. |
| 4. Auge und Orango | **A-1 (15,7)** als Beginn für Castle Doom nutzen. Den vom Spiel angebotenen regulären Zugang nehmen; den alternativen Geheimgang bei (7,14) nicht ohne den Spielauslöser an (15,7) voraussetzen. In Doom **(7,7) Nord** Goldschlüssel behalten, Tür durch Swifty entriegeln, **ein Feld nordwärts** zu Alamar und den Beutel mit dem **Eye of Goros** öffnen. Danach in **E-3 (9,2)** Harpers aktuelles Passwort hören und auf der Route zum regulären Burgeingang **(14,7) Ost** die passenden Passagen benutzen. Mit Händlerpass, Königspass und Auge zu **(12,7)** in Burg Alamar. Im Seelenlabyrinth **SHELTEM** eingeben und bestätigen. | Goldtür und Augenfund nativ; der falsche Alamar löst den Übergang aus; Orango schickt dieselbe Gruppe nach Sorpigal zurück. |
| 5. Vulkan und Zugangskarte | Mit den in C-2 ermittelten individuellen Farben in **A-4 (4,6)** die Brückenprüfung bestehen; **Korallenschlüssel bei (4,2)** per S aufnehmen. In **C-4 (7,2) Süd** damit Cave 7 betreten. Im Vulkan die Regler **(6,3) = B** und **(8,3) = J** einstellen, danach den Teleport zu **(7,11)** auslösen. Dem Volcano God **GALA** antworten, den Beutel öffnen und die Schlüsselkarte im Gepäck prüfen. Nicht mit einem vorbereiteten Vulkan-Spielstand fortfahren. | Eigener Korallenschlüssel führt in Cave 7; die Schlüsselkarte stammt aus dem nativen Rätsel dieser Partie. |
| 6. Projektoren und Finale | Das **Eye of Goros** als Gegenstand nach Orango und mit fertiger Schlüsselkarte benutzen. Der Original-DOS-Gegenstandsdatensatz enthält den Effekt Astral Spell und 20 Maximal-Ladungen; vor Ort die tatsächlich verfügbaren Ladungen und den Einstieg bei **(7,0)** prüfen. Das erspart voraussichtlich das Hochtrainieren für den Zauber; die Gegenstandsnutzung ist im zusammenhängenden DOS-Lauf noch zu bestätigen. Je einen Projektor **(4,6), (4,10), (7,14), (10,10), (10,6)** aktivieren. Nach jedem Rücksprung zum Gasthaus geht es mit derselben Gruppe wieder hinein; Karte und Auge bleiben bei der Gruppe. Falls nötig ist die **Diamanttür bei E-3 (1,4)** mit dem Diamantschlüssel aus **B-2 (4,4)** der reguläre Reservestart. Nach fünf bestätigten Rücksprüngen ein sechstes Mal hinein: **(7,10) Süd**, Kartenannahme beobachten, Tür aufbrechen, drei Felder Süd, ein Feld West zum Hüter bei **(6,7)**. | Fünf verschiedene Projektor-Nummern und Rücksprünge, erfolgreicher Enddialog einschließlich angezeigter Wertung und finaler nativer Speicherbeleg. Erst jetzt 7/7 und GitHub-Entwicklungsstand. |

**Nicht raten:** Bei jeder Karte die Ankunft vom Companion gegen die laufende Spielansicht halten. Bei einem blockierten Feld, Dialog, Kampf oder unfreiwilligen Teleport keine geplante Tastenfolge abspulen. Von der tatsächlich gemeldeten Position neu routen; ein Reload ist nur der letzte nativ gespeicherte Stand genau dieser Partie. Die früheren Einzelbelege helfen bei der Vorbereitung, ersetzen aber keinen der Übergänge in diesem Lauf.

### Erste Reiseetappe: Erliquin → C-1 → C-2 → C-3 → Dusk

Gezählt wird pro Abschnitt in absoluten Richtungen, nicht relativ zur Figur. An Kartenwechseln, beim Ansprechen und nach jeder Störung anhalten und den Mapper abgleichen. Diese Strecken sind in den unveränderten Kartendaten geprüft, aber noch nicht am Stück gelaufen.

| Strecke | Wegkandidat |
| --- | --- |
| B-1 (13,1) → C-1 Händlerpass (5,7) | W1 S1 W3 N3 W2 N3 O1 N4 O4 N2 O3 N1 O1 S1 O4 S1 O1 S4 |
| C-1 (5,7) → C-2 Seherin (9,11) | O1 S1 O5 S14 W1 N1 W1 N2 |
| C-2 (9,11) → C-3 Kilburn (6,14) | S2 O1 S1 O2 S12 W4 N1 W1 N2 W2 S1 W1 S1 O1 S2 O1 N3 |
| C-3 (6,14) → E-1 Dusk-Eingang (9,11) | S3 W1 N2 W1 N1 O1 N1 O2 S2 O1 S1 O4 N18 W1 N2 O1 N9 O27 S1 O3 N2 O2 N1 W3 |

### Astral-Laufwege ab (7,0)

Aus den Originalkarten berechnete Wegkandidaten; noch nicht als Lauf bestätigt. N/O/S/W sind absolute Richtungen, keine Tasten. `!` heißt: vor dem nächsten Schritt Türauslöser prüfen. Die fünf Ziele werden jeweils aus Sorpigal neu angesteuert; die Wege gehen nicht über die übrigen Projektorfelder.

| Ziel | Kandidat |
| --- | --- |
| 1 (4,6) | `NNNNNNWWNWWWWSOSOO!N` |
| 2 (4,10) | `NNNNNNWWNWWWWNOOOOONWWWWWNOONWWNOOOS!S` |
| 3 (7,14) | `NOOOOOOONNNNNNNNNNNNWWWWWNONWWW!S` |
| 4 (10,10) | `NOONOOOONNNNWWNWNOOSONNWWNNOSONNWWWS!S` |
| 5 (10,6) | `NONNNNNNNNOSSSSSSOOONNWSWN!N` |
| Tür (7,10) | `NOOOOOOONNNNNNNNNNNNWWWWWSSSWNWS` |

Grundlage: unveränderte GOG-Karten/Overlays und DOS-Gegenstandsdaten; ergänzender Abgleich mit dem [Original-Lösungsbuch](https://www.mocagh.org/nwc/mm1-hintbook.pdf#page=37) sowie den ScummVM-2026.4.0-Referenzen zur [Farbprüfung](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map17.cpp), [Vulkanhöhle](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map11.cpp) und [Astralebene](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/mm1/maps/map54.cpp). ScummVM dient als Vergleich; Annahmen über normales DOS-Verhalten werden erst nach dem Live-Nachweis als bestanden gezählt.

### Durchgehender DOS-Beleg: Telgoran nach Agar erreicht

Den bestätigten nativen Stand in Erliquin mit derselben Gruppe geladen. Den Händlerpass bei den Wagen in C-1 (5,7) aus dem Beutel genommen; das Originalspiel meldete den Pass bei Crag. In C-2 (9,11) die sechs Zeichen nativ erfragt: **Crag violett (Sagran), Sir Galand rot (Thorac), Zenon grün (Bagar), Swifty orange (Oolak), Serena rot (Thorac), Wizz Bane grün (Bagar)**. Händlerpass und Zeichen im Gasthaus Sorpigal nativ gespeichert.

In C-3 drei Sprites besiegt, nach dem Kampf Swifty die Eisenkiste auf Fallen prüfen und öffnen lassen. Crag erhielt **neun Edelsteine**. Ohne Kilburns Karte mit der Gruppe nach Sorpigal zurück, bei X12 regulär von C-3 nach C-2 gewechselt. Edelsteine und Reisebeute in Sorpigal nativ gesichert (SHA-256 B12569FD80F740117AB8CAF39769256D3585221253B3256B2125D40960CA9B53). Abkürzung aus dem Routenplan live bestätigt: Leprechaun in Sorpigal (11,3), Stadt 4 für einen Edelstein. Kein zweiter Wüstendurchlauf; Kilburns Karte wurde nicht aufgenommen.

Companion maß in Dusk Gebiet 4, (12,8), West. Bei **Telgoran (8,0), Süd** dieselbe Schriftrolle aus Agars Auftrag im Originalspiel vorgezeigt. Der Spieltext bestätigte Annahme der Rolle, Belohnung und die Spur zu den Brüdern in Portsmith und Algary. Danach im Gasthaus von Dusk (11,8), West, nativ gespeichert: ROSTER.DTA SHA-256 782B5A52941A4367394852BBEA7679BD49D958BCD94DFD45BF443E5E660E8E47. Fortsetzung ab Gasthaus Nr. 4, **Zam und Zom**. Keine vorbereiteten Fremdstände und keine Änderungen an Spielzuständen außerhalb des Spiels. Die eigentliche GOG-Installation blieb unverändert. Endnachweis weiterhin offen: 6/7.


### Durchgehender DOS-Beleg: Zam, Zom und Rubin-Pfeife

Mit derselben Sechsergruppe in der Original-GOG-DOSBox von Dusk über Portsmith und Algary weitergespielt. Die separat im Spiel gespeicherten Roster-Belege für Zam und Zom sind SHA-256 `8417116C5CF2B531B788E92A02DEB18B95A337C76F5C0FC8F663AF385C729AD3` bzw. `B5209316C96A34A133AF74871482F68AE1651BE84F5D0548CAE69EE547FC04A1`. Crags Fortschrittsbyte 112 wechselte vom Zam-Beleg 0x14 über Zom 0x1C auf 0x24 im Beleg mit der Pfeife.

Companion bestätigte C-1 (15,15); im DOS-Inventar lag die Ruby Whistle bei Crag. Über die reguläre Passage aus C-2 nach Sorpigal zurückgelaufen und am Gasthaus nativ gespeichert: ROSTER.DTA SHA-256 `5D66681242679932DAD3F9411C1948FCC74F76E521EA658DCA608D08AB68FB68`. Der Festungszugang in B-3 und der Goldschlüssel folgen in derselben Partie. Abnahme weiterhin 6/7.


Der Eintritt in die Festung wurde im selben DOS-Lauf bestätigt: Stadtportal nach Portsmith, dort Nordausgang bei (1,15) nach B-3; am Tempel bei (14,2), Ost, nach der Textmeldung genau zweimal gepfiffen und das Treppenangebot bestätigt. Companion meldete ENF1 (Gebiet 42), (8,8). Der westliche Ansatz löste bei (4,12) einen festen Kampf gegen zehn Strangling Vines aus; der Rückzug scheiterte. Deshalb ist die westliche Abstiegstreppe nicht der bevorzugte Weg für diese Gruppe. Der östliche Wegkandidat ab (8,8), Ost, ist **O4, N4, O2** zur Treppe bei (14,12), Ost. Die Felder (12,8) und (12,12) können Ereignisse auslösen: einzeln prüfen, keine automatischen Folgeeingaben. Dieser östliche Weg ist aus den Originalkartendaten und Ereignisfeldern ermittelt, noch nicht live bestätigt.

Der native Rubin-Pfeifen-Spielstand in Sorpigal blieb nach dem Festungsversuch bytegleich erhalten. Der isolierte Neustart steht am Titelbild; Goldschlüssel und Abschluss sind offen.


### Gegenprobe: Auch der Ostweg führt in einen Ranken-Kampf

Vom nativen Rubin-Pfeifen-Spielstand dieselbe Sechsergruppe erneut geladen. Stadtportal, Weg nach B-3 und Zugang mit zwei Pfiffen wie zuvor. Der östliche Weg erreichte ENF1 (12,12), Nord (Companion Gebiet 42, Kachel 108), und löste ebenfalls einen festen Kampf gegen zehn Strangling Vines aus. Bestechung vor dem Kampf blieb ohne Antwort; Wizz Banes Schlafzauber (1/8) wirkte auf die ausgewählte Ranke nicht. Kein Sieg und kein Goldschlüssel nachgewiesen. Die Originaldaten ergeben keinen gewöhnlichen Weg zu einer der beiden Treppen, der alle erfassten Kampf-Felder meidet; das allein schließt andere Spielmechaniken nicht aus.

Der native Rubin-Pfeifen-Stand ist unverändert. Nächster Versuch: In Sorpigal vorhandene Erfahrung beim Training bei (13,11), Nord, nutzen und die Gruppe für den Kampf vorbereiten. Neustart des isolierten Prüfstands steht bei ARE YOU READY? THEN PRESS ENTER!; Ferneingabe für Enter wurde beim erneuten Binden des Fensters nicht angenommen. Abnahme weiterhin 6/7.


### Stufe 3 und Sieg über die Würgranken

Vom Rubin-Pfeifen-Stand dieselbe Original-DOS-Gruppe geladen. In Sorpigal alle sechs Figuren beim Trainer bei (13,11) von Stufe 1 auf 3 gebracht, gerastet und Crag und Sir Galand beim Schmied je ein Kettenhemd gekauft und angelegt. Nativer Gasthausstand (Stufe und Ausrüstung bestätigt), SHA-256 $hash. Die Rubin-Pfeife ist weiterhin bei Crag.

In der Festung bei (12,12) alle zehn Würgranken in sechs Kampfrunden besiegt. Wizz Banes Blitzpfeil (Zauber 2/1), Serenas Segen und die Nahkampfangriffe wirkten; die Siegesmeldung vergab 166 EP pro Überlebendem. Nach dem Kampf begann bei (13,12), Ost (Companion Gebiet 42, Kachel 109), eine zweite Begegnung mit Gnomes und Rotting Corpses. Sie ist noch offen; die östliche Treppe und der Goldschlüssel sind noch nicht erreicht. Der Ranken-Sieg ist im laufenden Spiel bestätigt, aber nicht separat gespeichert. Abnahme weiterhin 6/7.


### Nächster Versuch nach dem Ende der laufenden DOSBox-Sitzung

Die laufende Begegnung bei (13,12) war beim Wiederanbinden nicht mehr offen: Es lief keine DOSBox. Der native Gasthausstand mit Stufe 3, Kettenhemden und Rubin-Pfeife ist unverändert. Die isolierte DOSBox wurde mit diesem Stand neu gestartet; die Fensteraktivierung am Titelbild scheiterte auch nach erneutem Binden. Kein neuer Live-Fortschritt bestätigt.

Kandidat für den erneuten Ostweg: Nach dem Würgranken-Sieg an (12,12) nach Osten drehen und vor jedem normalen Schritt Wizz Banes Sprung (2/4, 2 Zauberpunkte) nach (14,12) testen. Beide Ostkanten sind laut Originalkarte offen; der native Speicherstand bestätigt Zauberstufe 2 und 15 Zauberpunkte vor dem Kampf. Ziel ist, die Begegnung an (13,12) nicht auszulösen; Auslösung der östlichen Treppe nach einem Sprung nicht voraussetzen. Noch nicht live bestätigt.


### Wiederaufnahme am zweiten Monitor

Nach manueller Fokussierung nahm DOSBox per Fernsteuerung Enter an. Der Sorpigal-Stand mit allen sechs Figuren wurde geladen. Einem Stadtkampf konnte die Gruppe per Rückzug entkommen, dann regulärer Portalwechsel nach Portsmith und nach B-3. Bei (4,12), Ost (Gebiet 21, Kachel 100), unterbrachen zwei Mutant Larvae und vier Killer Bees die Reise vor dem Festungseingang. Rückzug scheiterte; eine Biene wurde besiegt, aber der Kampf nicht gewonnen. Die Festung und der Sprung zur Osttreppe waren in diesem Anlauf nicht erreicht. Beim Neustart blieb der native Stufe-3-Stand unverändert; die Fernsteuerung verlor im OPTIONS-Menü erneut den Fensterfokus.


### Osttreppe und untere Ebene im Original-DOS-Lauf bestätigt

Der Eingabetest blieb im Gasthaus und über mehrere Pausen stabil. Dieselben sechs Figuren aus dem nativen Stufe-3-Stand geladen. Wizz Banes Sprung 2/4 über (4,12) in B-3 umging die Bienenbegegnung. In ENF1 bei (12,12) erneut alle zehn Würgranken besiegt (166 EP). Anschließend nach Osten gedreht, über (13,12) gesprungen und das Angebot der Osttreppe bei (14,12) bestätigt. Companion meldete ENF2, Gebiet 43, Kachel 110, (14,12), Ost. Die zweite Begegnung auf der oberen Ebene wurde dabei nicht ausgelöst.

Die Route auf der unteren Ebene führte zur südlichen Tür. Entriegeln löste eine Gasfalle aus; die nativ bestätigte Rast stellte danach alle sechs Figuren und Zauberpunkte vollständig wieder her. Ein Sprung an der noch gesperrten Südtür misslang. Aufbrechen eröffnete bei (15,6), Süd (Companion Kachel 303), eine zweite Begegnung: acht Werewolves und zwei Werebears. Rückzug wurde abgelehnt; der laufende Kampf ist nicht abgeschlossen. Der Goldschlüssel ist noch nicht aufgenommen. Der letzte nativ gespeicherte Stand ist weiter Sorpigal mit Stufe 3, Kettenhemden und Rubin-Pfeife. Status 6/7; die untere Ebene ist live erreicht, aber nicht separat gespeichert.

### Rückzug, Westgang und stummer Neustart

Serenas Rückzugsversuch aus der Werwolfbegegnung gelang im Original-DOS-Spiel. Companion bestätigte den Rückzugspunkt auf derselben Ebene: Gebiet 43, Kachel 97 (1,12), Süd. Die Rast gelang; über den Westgang ging es bis zur Tür bei (0,7). Die Feuerfalle blendete fünf Figuren; eine weitere Rast stellte Gesundheit, Zauberpunkte und Zustand wieder her. Sprung durch die Westtür scheiterte. Hinter der Tür bei (0,6) folgten zwölf Deadly Spores. Bestechung scheiterte, und die Kettenexplosionen besiegten die Gruppe trotz aktivem Giftschutz. Der Goldschlüssel wurde nicht erreicht.

Der native Sorpigal-Spielstand mit Rubin-Pfeife und Ausrüstung blieb bitgenau erhalten. DOSBox wurde mit stummem Mixer nur für diese Testkopie neu gestartet. Alle sechs Figuren wurden aus Sorpigal erneut geladen und in der Schnellübersicht mit vollen Trefferpunkten und gutem Zustand bestätigt. Nächster Versuch: erst die Gruppe verstärken, dann den stabil reproduzierten Ostweg erneut angehen. Abnahme weiterhin 6/7.

### Training und Portsmith-Zwischenstand

Die originale, stumme GOG-DOS-Sitzung lief nach dem Neustart bis zur Trainingshalle in Sorpigal. Der native Trainer meldete 1.780 fehlende EP bei Crag und 3.780 bei Wizz Bane für Stufe 4 (je 4.220 vorhandene EP). In C-2 an (4,9), Ost, mehrfach den originalen Brunnen benutzt: Crags sichtbare Attribute wurden auf 30 erhöht. Bonus blieb auf dem Weg C-2 → C-3 → B-3 erhalten. Eine Rast setzt ihn zurück; das wurde in B-3 nach dem Kampf bestätigt. Den Brunnen deshalb nicht als dauerhaftes Training zählen.

Im B-3-Zufallskampf gegen Feuerkäfer, Gnolle und eine Schlange brachte Crag einen 17-TP-Treffer an. Wizz' Schlaf wirkte auf zwei sichtbare Gnolle; Sir Galand wurde während des Kampfs durch Serena wieder handlungsfähig. Sieg nach vier Runden, **220 EP pro Überlebendem**, alle sechs lebend. Eine Eisenkiste lieferte 8 Gold pro Figur und einen Stab; nach der Gasfalle beendete die Rast den Schlaf und heilte die Gruppe. 4.440 EP bei Crag und Wizz live abgelesen. In Portsmith bei (3,12), Ost, im Originalspiel nativ gespeichert: ROSTER.DTA SHA-256 62C8EE81CF784DD7081B04989B2FC954472FDFBBDC1A6FF889FC212191E9594C. 6/7 bleibt unverändert; kein Goldschlüssel, kein Hüter und noch kein Stufenaufstieg. Für permanente EP sind abgeschlossene Nebenaufträge aussichtsreicher als weitere ähnlich kleine Zufallskämpfe.

### Ausrüstung, Südtür und alternativer Zugang

Erster B-3-Versuch am Feld (7,12), Ost: Zufallskampf mit Sprites, Kobolden und Untoten; Serena vertrieb mit 1/8 drei Gegner, die Gruppe verlor trotzdem. Der native Portsmith-Spielstand mit 4.440 EP pro Figur wurde unverändert geladen. In Portsmith gruppenintern Gold und Edelsteine verteilt; nach Ausrüstung im Originalspiel bestätigt: Krummschwerter bei Crag und Sir Galand, Handaxt und Kurzbogen bei Zenon, Ringhemden/Schild bei Swifty und Serena, wattierte Rüstung bei Wizz sowie Fackel, Riechsalz und Heiltrank als Reserve. Nach Rast kurzzeitig volle TP aller sechs. Der Ausrüstungsstand wurde in Portsmith nativ gespeichert (SHA-256 670739C5C949588D7100FB5CE774C5A91949A2966394F0D68D31DE93F2C88D99). Nach Verlassen des Gasthauses waren TP wieder niedriger; unmittelbar vor dem Auszug erneut erfolgreich gerastet. Nicht behauptet, dass das Gasthaus volle TP wiederherstellt.

Von Portsmith aus (4,12) und (7,12) in B-3 mit zwei Sprüngen umgangen. Gereiste Route Ost/Süd zum nativen Festungseingang bestätigt; die zehn Würgeranken erneut besiegt und Osttreppe genommen. Swifty entriegelte auf ENF2 die Südtür bei (15,7), Süd, beim ersten Versuch ohne Gasfalle. Der anschließende Sprung scheiterte auch nach bestätigtem Entriegeln. Ein normaler Schritt löste bei (15,6) den Werwolf-/Werbärenkampf aus; Bestechung ohne Reaktion. Mit neuer Ausrüstung, Segen und Heilung einzelne Gegner verwundet und einen besiegt, aber der Kampf war nicht tragfähig. Wizz' Rückzug in Runde sechs gelang; nativ an der Westtreppe gerastet. Die Westtreppe nach oben wurde erstmalig live bestätigt: Companion meldete ENF1 (1,12), Ost. Die Festungs-EP sind seit dem Portsmith-Stand ungespeichert.

Vor einem erneuten gleichen Kampf den Diamantschlüssel als reguläre Spielmechanik prüfen: Die Eisprinzessin in B-2 (4,4), Ost, gibt ihn bei gelöstem Rätsel. Originales NWC-Hintbook: S5/5 Teleport als Gegenstandswirkung; Original-GOG-Itemtabelle: 20 Ladungen für ID 240. ScummVM-Referenz und originale ENF2-Overlay-Flagge 0x01 sprechen dafür, dass Teleport an diesem Ort erlaubt ist; noch nicht im DOS-Lauf getestet. Kandidat: von (15,7) zwei Felder nach Süden auf (15,5), danach zum Hund. Goldschlüssel und Hüter offen, 6/7 bleibt.

## Companion-Abnahme mit gezielten Quest-Spielständen (9. Dezember)

Der durchgehende GOG-DOS-Spieltest bleibt als eigener, unvollständiger Lauf dokumentiert. Für den Companion-Prüfpunkt 5 zählt die auf gezielte Prüfszenen umgestellte Abnahme: nativ gespielte frühe Hauptquest und Festungszugang in GOG-DOSBox, danach separate ScummVM-Enhanced-Prüfszenen mit nativ ausgelösten Questereignissen. Belohnung, Inventarwechsel, Türen und Dialoge sind beobachtet, nicht durch einen gesetzten Mapper-Haken ersetzt. Die Herkunft der vorbereiteten Positionen und der anfänglich gesetzten Eintrittsbits an der Hundestatue ist oben ausdrücklich dokumentiert.

Frischer, isolierter ScummVM-2026.4.0-Enhanced-Gegencheck: bytegeprüfte Startkopien der vier/fünf-Projektoren-Stände 11 und 12, identischer Ort (7,10), dieselbe Karte im Gepäck; bei allen sechs Figuren unterscheidet sich im Vergleich genau das Projektorbit (Charakterbyte 125: 0x4F/0x5F). Mit vier Projektoren lehnte das Spiel ab; mit fünf akzeptierte es nach Laden im nativen Menü im selben Prozess. Im Spiel durch die Tür gegangen, den Hüter erreicht und alle Abschlussseiten bis zur sichtbaren Belohnung (+50.000 EP) und zum Verweis auf Gates to Another World ausgelöst.

Zusätzlicher Start über den nativen Slot 19: Crag benutzte das im Spiel aufgenommene Auge von Goros direkt aus dem Rucksack. Der aktuelle WPF-Companion bestätigte Eintreffen auf der Astralebene (Gebiet 55, Kachel 487 = 7/0, Nord), echte Live-Geometrie und genau ein erkundetes Feld in der aktiven Kartenbibliothek. Die DE/EN-Hilfe nennt nun beide Wege (Auge oder Zauber). Der nach der Textänderung neu gebaute Companion bestand erneut die ausführbaren MM1-Hilfe-, Originaldaten-, Render- und EOB-I/II-Regressionsprüfungen, dazu denselben ScummVM-Live-Abgleich. Der Stand 7/7 ist die kombinierte manuelle und automatisierte Companion-Abnahme; der automatische Teilrunner für sich vergibt bewusst keine Freigabe und bleibt unverändert. Kein 1.0-Release und kein Nachweis eines vollständigen DOS-Durchspiels.
