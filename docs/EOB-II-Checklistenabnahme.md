# Eye of the Beholder II: Checklistenabnahme


## Aktueller Status: 7/7 für den vereinbarten Darkmoon-Spielumfang

Stand 7. Dezember 2026. Belegt sind: Ingame-Abgrenzung, Live-Karte/Kartenbibliothek, Spielstand/Erkundung/Notizen, Symbole/Legende/Animation, Spielmenü/Lösung/Hinweise, Zauber-/Gegenstandsbibliotheken sowie Editionen/Sprache/Praxistest. Ältere Zwischenstände unten sind als Historie zu lesen.

Letzte offene Punkte: [echtes ScummVM-Menüladen mit getrennten Slot-Notizen in DE/EN](EOB-II-Spielstandsabnahme.md) und [Bibliotheken mit belegten Originalnamen, zulässigen lokalen Symbolen und lesbaren Effekten/Varianten](Darkmoon-Bibliotheken.md). Der [eigene Offline-Hauptweg](EOB-II-Spielhilfe-Abnahme.md) bleibt eigenständig und zweisprachig. Nicht alle optionalen Skriptsonderfälle sind beschrieben. Dieser Spielstatus ersetzt nicht die separate 1.0-Paketfreigabe.


Alle praktischen Prüfschritte und die Ergebnismatrix stehen im [gemeinsamen Live-Prüflauf](EOB-II-Live-Prueflauf.md). Automatisierte Nachweise unten ersetzen ihn nicht.

Vorlage: [Mapper-Checkliste pro Spiel](Mapper-Checkliste-pro-Spiel.md). GOG-DOSBox und verifiziertes ScummVM 2026.4.0, Windows x64, DE/EN soweit im Original vorhanden. Keine native Windows-Fassung im vereinbarten Umfang. Keine Freigabe zur Veröffentlichung.

| Funktion | Stand | Beleg / nächste Prüfung |
| --- | --- | --- |
| Live-Karte, Bewegung und Ebenen | Teilweise live bestätigt | ScummVM DE/EN: natürlicher Treppenwechsel Ebene 5 → 7 mit WPF und dauerhaftem Kartenwechsel. GOG-DOSBox DE/EN: echte Treppe und Tempeleintritt mit korrektem Ziel und erhaltenen Karten ohne falsches Zusatzfeld live nachgetestet. |
| Kartenbibliothek und Spielstände | Teilweise bestätigt | GOG-DOSBox DE/EN: echte Menüwechsel zwischen Ebenen sowie automatische Wiederherstellung zweier Notizstände je Sprache bestanden. ScummVM EN: Laden bei höherer Spielzeit und manuelle Wiederherstellung exakt passender Notizen mit echten Slots nachgewiesen; entsprechende DE-Sonderfälle nicht einzeln wiederholt. |
| Symbole, Legende und Animation | Türen und Wandschalter in GOG-DOSBox DE/EN live bestätigt | Tür und Türknopf auf 3/91 Süd; Schalter auf 2/652 Nord mit Animation in beiden Richtungen. Druckplatte auf 2/150 in DOSBox erkannt; Schalter auch in ScummVM DE/EN animiert, Westnische auf 2/323 in ScummVM EN belegt. Gruben und zerstörbare Hindernisse noch nicht live bestätigt. |
| Zauberbuch und Spielmenü | Automatisiert bestätigt | WPF-Test für bebilderte, zweisprachige EOB-I–III-Zauberlisten, passende Menüeinträge und ausgeblendete Save-Debugwerkzeuge bestanden. Vollständigkeit der Originaldaten und Zuordnung der Icons separat prüfen. |
| Gegenstandsbibliothek | Teilweise bestätigt | 20 belegte Objekte zweisprachig und auf Wunsch sichtbar, Suche in beiden Sprachen. Kein zweites Inventar. Vollständigkeit und freigegebene Originalgrafiken separat prüfen. |
| Komplettlösung, Hinweise, Rätselstatus | Teilweise bestätigt | 17 indexierte Kapitel, 16 Gebiete mit je drei Hinweisen, vier Kartenanker für Wald/Tempel, das Bett und den Zugang zum Gefängnisportal. Automatischer Rätselstatus und weitere geprüfte Kartenanker offen. |
| Paketabnahme | Offen | Frisches Profil Englisch, Deutsch-Persistenz, keine privaten Testdaten, Neustart/Spielwechsel und große Karte mit Animationen. Erst den kombinierten lokalen Kandidaten abnehmen. |

Reihenfolge: erst Live-Übergang und Save-Vergleich, dann Karte/Symbole und fehlende Spielhilfe; am Ende Paketabnahme. Automatisch geprüft ist nicht gleich live bestätigt.

## ScummVM DE: Live-Nachweis und Rückladefehler

- Ein durchgehend laufender WPF-Mapper und dieselbe ScummVM-Instanz mit isolierten Kopien. Ebene 5: Bewegung 174 → 205; beim Laden des alten Slots gingen die angezeigten Felder von drei auf eines zurück. Damit ist dieser Rückladefall auf derselben Ebene bestätigt, nicht die Notizbindung.
- Das Laden eines Spielstands auf Ebene 6 und danach auf Ebene 4 schaltete die Live-Karte jeweils richtig um. Die aktive Bibliothek blieb beim älteren Stand jedoch auf **4 und 6**, statt nur Ebene 4 zu zeigen. Reproduktion mit einem frischen Mapper-Profil: Start auf Ebene 6 (Kachel 917), dann ScummVM-Lademenü → Slot 0 → Ebene 4 (Kachel 171). Die Mapper-Abfrage der sichtbaren Karten liefert erst 6, danach 4 und 6. Ein echter Treppenwechsel ohne Laden ist noch nicht bestätigt.
- Ein anderer gleichstufiger Ladevorgang (Ebene 5, Kachel 35 → 174) mit leerer nativer Besuchsmaske ließ die alte Eintrittskachel 35 stehen. Eine Positionsänderung oder der Wechsel einer Ebenennummer allein ist deshalb kein sicheres Ladesignal. ScummVM setzt beim Laden die Playtime zurück; Spielzeit und weitere Signale gegen echte Treppenwechsel und sehr nahe Spielstände prüfen. [ScummVM-Quelle](https://github.com/scummvm/scummvm/blob/master/engines/kyra/gui/saveload_eob.cpp).
- Für die Spielhilfe ist das [SSI Clue Book](https://www.mocagh.org/ssi/eob2-cluebook.pdf) eine Originalreferenz (Karten, Kapitel, Hauptgegenstände); eigene Beschreibungen formulieren. Original-GOG-Dateien ITEM.DAT, ITEMTYPE.DAT und ITEMICN.CPS sind vorhanden. ScummVM und GOG-DOSBox liefern bereits Live-Gruppeninventar über die Adapter. Die Zuordnung von Gegenständen zu Originalgrafiken und die Anzeige als eigener Katalog sind offen.

### Lokale Korrektur: bestätigtes Zurückladen

ScummVM 2026.4.0 DE, gleicher Prozess und frisches WPF-Profil: Ebene 6 (917) → Slot 0 → Ebene 4 (171). Quittierte Spielzeit fiel von 8 auf 1 Sekunde. Nach Abschluss des Ladevorgangs enthält die aktive Bibliothek nur 4 (vorher dauerhaft 4 und 6). Beim Laden kann die Zielposition vor dem Zurücksetzen der Spielzeit eintreffen; die Bibliothek bereinigt sich mit der bestätigten Rücksetzung. Die Archivkarten bleiben getrennt. Auch EOB-Zauberbuch und DOSBox-Speicherregressionen erneut grün.

Nicht abgehakt: Rückladen bei gleicher oder höherer Spielzeit, exakte Wiederherstellung der anderen Ebenen und gespeicherter Notizen aus dem gewählten ScummVM-Slot, echter Treppenwechsel, EN-Live und echte DOSBox-Spielstand-Runde. Das Quellsignal für gespeicherte andere Ebenen ist ScummVMs separates `_hasTempDataFlags`/`_hasTempDataMapFlags`; Layout und Bedeutung noch verifizieren, bevor darauf Mapper-Logik aufgebaut wird.

### Natürlicher Treppenwechsel: ScummVM Deutsch und Englisch

Mit echtem Spielstand als Ausgangspunkt und anschließend ohne Lademenü: Ebene 5, Kachel 174, Blick nach Süden → vorwärts auf 205 → nach Osten drehen → vorwärts die Treppe hoch. ScummVM und ein durchgehend laufender WPF-Mapper melden Ebene 7, Kachel 207, Blick nach Osten. Die Bibliothek führt danach genau Ebene 5 und 7. Bestätigt für die deutsche Installation und die vollständig extrahierte englische GOG-1.1-Fassung in ScummVM 2026.4.0. Eine unvollständige englische Testkopie scheiterte zuvor an fehlenden Grafikdateien; sie ist kein Beleg für einen Fehler der vollständigen Fassung.

### GOG-DOSBox 1.1 Englisch: Teilabnahme

Vollständige englische GOG-Fassung isoliert aus dem vorhandenen Original-Installer extrahiert, mit mitgelieferter DOSBox und separatem Overlay. Den mitgelieferten Schnellstart-Spielstand im originalen Menü geöffnet. Der Live-Adapter bestätigte Ebene 4/Kachel 171/Süden sowie die englische Gruppe und Gegenstände (Short sword, Iron Rations); WPF zeigte die Ebene 4 als einzige aktive Karte. Keine Originalspielstände verwendet oder geändert. Neuer Save samt Notiz, Rückladen und Treppenwechsel in DOSBox bleiben offen; das Eingabefeld für den Namen des neuen Slots nahm in der Hintergrundsteuerung keine Tasten an. Die getrennten ScummVM-Tests und automatisierten DOSBox-Tests bleiben gültig.

### Kartennamen, Inventar und Symbolabgleich

- 16 Darkmoon-Gebiete mit deutschen und englischen Namen hinterlegt. Die Sprache folgt der Mapper-Oberfläche und nicht der Notizsprache. Kartentitel und Bibliothek verwenden dieselben Namen, ohne zusätzliche Gebiete aufzudecken. WPF-Test: Silberturm I / Silver Tower I, nur die tatsächlich bereitgestellte Ebene 7 in der aktiven Bibliothek.
- **Ausrüstungsbildschirm: nicht anwendbar (im Spiel vorhanden).** Die gleichwertige Mapper-Ansicht und ihr Menübutton sind entfernt. Das Spiel zeigt pro Figur Ausrüstung und Gegenstände bereits selbst. Ein ergänzendes Lexikon mit belegten Wirkungen und Werten ist eine andere Funktion und bleibt separat offen.
- [Automap in ScummVM 2026.4](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp) abgeglichen: bestehende Mapper-Klassen für Treppen, Teleporter, Gruben, Platten, Kraftwände, gewöhnliche Schalter und Nischen entsprechen den Hauptkategorien. Noch gesondert prüfen: zentrierte Schalter, zerbrechliche Hindernisse, drei besondere Exits, absichtlich nicht aufgedeckte Geheimelemente und tatsächliche Zustandsanimation. Keine Vollständigkeitsfreigabe daraus ableiten.

### Abgrenzung zum Spiel und Lösungsbuch

| Ingame-Funktion | Edition / Beleg | Entscheidung |
| --- | --- | --- |
| Ausrüstung betrachten, anlegen und benutzen | Original-PC-Version: [SSI-Regelbuch](https://retronik.silicium.org/DOCUMENTS/Info/PC/Jeux/Eye%20Of%20The%20Beholder%20II%20Rule%20Book%20PC%20%28SSI%201991%29.pdf#page=7), englische GOG-Partie | Nicht doppeln. Kein Inventarfenster im Mapper. |
| Zauber aus dem Buch wählen, einprägen und wirken | Original-PC-Version: [SSI-Regelbuch, Zaubern und Nachschlageteil](https://retronik.silicium.org/DOCUMENTS/Info/PC/Jeux/Eye%20Of%20The%20Beholder%20II%20Rule%20Book%20PC%20%28SSI%201991%29.pdf#page=8) | Nicht doppeln. Mapper-Zauberbibliothek bleibt als Nachschlagewerk zu Wirkungen, keine Zauberauswahl. |
| Spiel speichern und laden | GOG DOSBox und ScummVM, echte Spielstandkopien | Nicht doppeln. Die Zuordnung von Mapper-Notizen und Karten ist eigener Zweck. |
| Ingame-Automap in ScummVM | Optionale Emulatorfunktion, nicht gleichwertig mit externer Karte plus persönlichem Archiv und Notizen | Kein Nachbau des Ingame-Menüs. Externe Mapper-Funktionen editionsbezogen prüfen. |
| Kapitel-Lösungsbuch | Separates [SSI-Clue-Book](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=2), kein gleichwertiger Ingame-Bereich | Spielmenü zeigt einen zweisprachigen Index der 17 Kapitel zu 16 Gebieten. Das aktuelle Gebiet ist vorgewählt; das englische Original öffnet erst auf ausdrücklichen Klick. Das Buch wird nicht mitgeliefert. WPF-Auswahl und Stichproben der PDF-Seiten geprüft; Downloadadresse liefert PDF. |

Offen bleiben insbesondere gestufte Hinweise ohne Lösungsspoiler, restliche Tests zu Save-Fällen und Animationen sowie die endgültige ZIP-Abnahme. Kein grünes Häkchen ohne Beleg.

### Gestufte Gebietshinweise: Wald und Tempel

- Separater Menüpunkt in den Spieloptionen, nur für unterstützte Darkmoon-Gebiete. Je drei deutsche oder englische Hinweise, vom ersten Fingerzeig bis zur konkreten Hilfestellung. Quelle: [SSI Clue Book, S. 14–15](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=10).
- Jeder Klick zeigt genau eine Stufe. Bei einem Gebietswechsel verschwinden zuvor geöffnete Hinweise. Das Fenster ändert weder Kartendaten noch Notizen und setzt keine unbestätigten Rätsel-Häkchen.
- WPF-Interaktion und Menüeintrag für beide Sprachen geprüft, Build ohne Warnungen, Save- und Zauber-Regressionsprüfungen grün. Weitere Gebiete, optionale Kartenmarkierung und echte Save-/Notiz-Runden bleiben offen.

### Freistehende Schalter

Abgleich mit [ScummVM 2026.4: isCenteredSwitch](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L1333-L1343): Zwei begehbare Schalterseiten desselben Blocks ergeben genau ein mittiges Symbol, keine doppelten Wandhebel. Die Karte und Legende zeigen es erst für ein entdecktes Feld. Kein unbestätigter An/Aus-Zustand. EOB I und einseitige Wandhebel bleiben unverändert. Geprüft mit gezieltem Emulator-Datenmodell und WPF-Legende, nicht im laufenden Spiel. Build ohne Warnungen, Save-/Kartenregressionen bestanden. Besondere Ausgänge, zerbrechliche Hindernisse und Live-Zustandswechsel bleiben getrennte Prüffälle.

### ScummVM-Spieldateien und Notiztrennung

Optionaler Windows-Test mit drei zusätzlichen Kopien echter deutscher ScummVM-Spielstände in einem frischen Mapper-Profil. Zwei bytegleiche Slots auf Ebene 4/Kachel 171 behalten durch ihre getrennte Dateiidentität jeweils ihre eigenen Notizen. Nach dem Mapper-Neustart kommen Text und Symbol der gewählten Datei zurück. Der dritte Slot ohne Mapper-Notizen bleibt auch nach erneutem Ebenenwechsel frei davon. Die Dateiinhalte sind unverändert. Der Test benutzt die aufgezeichneten Live-Positionen und dieselbe interne Notizablage wie die manuelle Dateiauswahl, öffnet aber im Test nicht das ScummVM-Lademenü; automatische Slot-Erkennung bleibt ungeprüft.

Bereits vorhandene isolierte GOG-DOSBox-Protokolle erneut abgeglichen: Katakombentür auf Ebene 3, Kachel 91, DE und EN: genau je ein Animationsimpuls für Öffnen und Schließen im aktiven Mapper. Nach dem Laden schrumpfte der aktuelle Kartenstand im deutschen Lauf von vier auf zwei und im englischen von drei auf zwei Felder. Diese Fallnachweise ersetzen weder einen Test anderer Ebenen noch eine vollständige Live-Notizrunde.

### Gebietshinweise: Katakomben I und II

Je drei Stufen auf Deutsch und Englisch: Druckplattenmechanik auf Ebene I und ein Hebelrätsel auf Ebene II, nach [SSI Clue Book, Katakomben I](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=12) und [Katakomben II](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=13). Kartennebel und Spielstände bleiben unverändert. Isolierter WPF-Test: Inhalte bleiben bis zum Klick verborgen, alle drei Stufen erscheinen einzeln, die genaue Lösung erst am Ende. Karten-, Spielstand-, Notiz- und Zauber-Regressionen bestanden.

### ScummVM: konsistente Kartenabfrage rund ums Laden

EOB II verwirft Kartenabfragen, bei denen Kachel, Richtung, Ebene oder gelesene Spielzeit während der Abfrage wechseln. Ein Wechsel der Engine-Instanz setzt den Vergleichswert zurück. Synthetischer Regressionstest für stabile und gemischte Abfragen, reguläre Karten-/Save-/Notiz- und Zauberprüfungen bestanden.

ScummVM 2026.4.0 mit Softwaregrafik ohne Vordergrundinteraktion und drei separaten echten deutschen Slotkopien gestartet. Slot 0 und 2: Ebene 4/Kachel 171/Süd; Slot 4: Ebene 6/Kachel 917/Süd. Alle drei vom Mapper-Adapter erkannt. Kopien bleiben unverändert. Das bestätigt je einen echten Start aus dem Slot, keinen Wechsel im selben Prozess. Die Testslots sind im Header mit derselben Spielzeit gespeichert; ein reiner Zeitvergleich kann gleichzeitige bzw. gleich alte Spielstände daher nicht zuverlässig auseinanderhalten. [ScummVM-Ladepfad](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/saveload_eob.cpp) aktualisiert die Spielzeit am Ende des Ladevorgangs. Die automatische Abgrenzung aller Ladefälle (gleich/höher) bleibt offen; ohne bestätigtes Ladesignal keine Karten oder Notizen auf Verdacht zurücksetzen.

### ScummVM: manueller Rückweg, wenn kein eindeutiges Ladesignal vorliegt

Annahme: Eine ausdrücklich gewählte Spielstanddatei ist sicherer als ein aus ähnlicher Spielzeit oder einer Positionsänderung geratener Reset. Die vorhandene Mapper-Notizverwaltung kann für Darkmoon in ScummVM jetzt Karte und Notizen zusammen zum Slot ablegen und wiederherstellen. Der Mapper akzeptiert dafür nur den Darkmoon-Dateikopf aus ScummVM. Ein nicht gespeicherter Kartenstand verändert die Live-Karte nicht; ein gespeicherter Kartenstand an einer anderen Position wird abgelehnt. Die Funktion lädt nicht das Spiel selbst und schreibt nicht in die Save-Datei.

Windows-Prüfkette mit echten dauerhaften ScummVM-Slotkopien und nachgestellten Positions-/Besuchsabfragen: zwei bytegleiche, getrennt benannte Slots behalten eigene Karten und Notizen nach Neustart; unpassende Position abgewiesen; fremder Kyra-Dateikopf abgewiesen; unbekannter Slot erhält Live-Karte; keine der Kopien geändert. WPF-Build und Karten-, DOSBox-Speicher- und Zauber-Regressionen bestanden. Getrennter Updater-Test mit vorhandenem v0.3.3-ZIP bestanden (Freigabedatei, SHA-256, Archivpfadprüfung, Abbruch, Installation neben Bestand); keine Abnahme eines finalen 1.0-ZIPs.

**Gesamtfreigabe bleibt offen:** Die manuelle Rückkehr ersetzt nicht den automatischen ScummVM-Wechsel innerhalb derselben Partie bei gleicher oder höherer Spielzeit. Weitere relevante Symbole und Live-Zustände, Gebietshinweise außerhalb der vier abgedeckten Gebiete, Gegenstands-Nachschlagewerk und endgültiges Paket sind unabhängig davon offen. Kein Release, keine neue Terminierung.

### Gebietshinweise: Tempelquartiere, Silberturm I und Purpurturm I/II

Vier weitere Karten mit je drei Stufen auf Deutsch und Englisch: Kupferschlüssel in den [Tempelquartieren](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=17), Lichtplatten in [Silberturm I](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=18), Teleporterhebel in [Purpurturm I](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=33) und Nischen in [Purpurturm II](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=35). Der Mapper bietet nun für acht der 16 Kartenebenen gestufte Hinweise; der Lösungsbuchindex deckt weiterhin alle Kapitel ab. Pro Klick erscheint eine Stufe; bei Gebietswechsel wird die alte Lösung ausgeblendet. Keine Markierung, keine Änderung des Nebels, kein unbelegter Rätselstatus. WPF-Menü und Hinweisklicks DE/EN sowie Karten-, Save-, Notiz- und Zauber-Regressionsprüfungen bestanden.

### Hinweisabdeckung: alle 16 Kartenebenen

Die restlichen acht Karten haben je ein eigenes dreistufiges Thema auf Deutsch und Englisch. Originalreferenzen: [Katakomben III: Drehgang](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=14), [Silberturm II: sprechender Mund](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=20), [Silberturm III: vier Schlüssel](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=22), [Azurturm I: Druckplatte](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=24), [Azurturm II: Auge von Talon](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=26), [Azurturm III: Doppelschloss](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=30), [Azurturm IV: Schilde](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=30), [Frostriesen-Gefängnis: Portal](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=32).

**Geprüft:** 16 von 16 Karten mit eigenem Thema, drei einzeln sichtbare Stufen, Deutsch/Englisch, alte Hinweise verschwinden beim Kartenwechsel. Keine Aufdeckung des Nebels und keine behaupteten Rätselzustände. Automatisierte Windows-Prüfkette einschließlich vorhandener Spielstandkopien bestanden. Die Kapitel-Komplettlösung deckt darüber hinaus mehrere Unterbereiche ab. Offener eigener Punkt: Kartenmarkierung und Übergangsbezug nur dort ergänzen, wo laufender Kartenkontext und Koordinaten verifiziert sind; nicht mit Textabdeckung gleichsetzen.

### Kartenmarkierung: Tempeleingang im Wald

Der deutsche und englische Gebietshinweis bietet nach Stufe 3 einen eigenen Knopf für den Tempeleingang, sobald dessen Kachel auf der aktuellen Live-Karte bereits entdeckt ist. Die Position (Ebene 4, Feld 335) stimmt im GOG-Originalskript LEVEL4.INF und in [ScummVMs Darkmoon-Sondermarkern](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L201-L205) überein. Das Originalskript verbindet das Feld mit Ebene 5/Feld 302. Der Knopf zeigt den Eingang, nicht den Standort der Frau oder den versteckten Treppenweg. Er lädt keine Zielkarte und deckt keinen Nebel auf.

**Geprüft:** WPF-Menü und drei Stufen auf Deutsch und Englisch, kein Knopf für die unentdeckte Kachel, erst ein zusätzlicher Klick markiert sie, keine Veränderung an Karte oder Notizen. Kartenrücklauf, Gebietswechsel und Schließen entfernen die Markierung. Die Tests speisen kontrollierte Kartenstände ein; kein Live-Durchlauf dieser Stelle. Build, EOB-Karten/Spielstände (auch echte ScummVM-Slotkopien), EOB-Zauber und Lands-of-Lore-Spielhilfe bestanden. Weitere EOB-II-Kartenanker und Rätselzustände noch nicht verifiziert.

### Gegenstandslexikon: erster geprüfter Bestand

Neun Einträge auf Deutsch und Englisch: Kupferschlüssel, Retropelet-Samen, Kristallhammer, drei Teile von Talon, poliertes Schild und die beiden Amulette. Originalnamen mit den deutschen und englischen GOG-ITEM.DAT-Dateien abgeglichen; Schreibvarianten wie der Bindestrich im Samennamen sind redaktionell. Herkunft der Wirkungen: [SSI-Lösungsbuch: Tempel](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=17), [Talons Siegel](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=18), [Kristallhammer und Azursiegel](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=17), [poliertes Schild](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=29) und [Amulette](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=35).

Bewusst ein Nachschlagewerk, kein zweites Inventar. Keine Live-Zuordnung, keine Originalgrafiken ohne belegte Nutzungsfreigabe. Die Übersicht startet ohne Einträge; eine Suche oder der ausdrückliche Klick auf „Alle Einträge zeigen“ zeigt Beschreibungen, die auch Rätselhinweise enthalten können. Suche funktioniert unabhängig von der gewählten Oberflächensprache in beiden Sprachen. Im WPF-Test geprüft: Start ohne Spoiler, passender und unbekannter Suchbegriff, neun Einträge auf Anforderung, Sprachwechsel, kein Eintrag im EOB-I-Menü. Build und EOB-Karten-, Spielstand- und Zauberprüfungen bestanden. Noch kein kompletter Gegenstandskatalog.

### Eigenes Kartensymbol für den Übergang Wald / Tempel

Zwei öffentliche Übergänge bekommen ein eigenes Symbol und den Legendeneintrag „Gebietsübergang“ / „Area exit“. Die Positionen wurden unabhängig von den Hinweisen im deutschen und englischen GOG-Spielskript geprüft: Wald 4/335 führt zum Tempel 5/302; Tempel 5/303 führt zurück in den Wald (Zielkachel 367 oder 336, abhängig vom Spielzustand). Die englischen LEVEL-INF-Dateien sind in der geprüften GOG-1.1-Kopie komprimiert und wurden für den Vergleich nur lesend dekodiert. Beide Ausgangskacheln stehen auch in [ScummVMs Sondermarkern](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L201-L205).

Das Symbol erscheint nur auf einer aufgedeckten Ausgangskachel; es deckt weder die Zielkarte noch die versteckte Waldtreppe auf. Kein Ersatz für Treppen, Teleporter oder Kraftwände. Geprüft: beide Übergänge, korrekte Legende, kein Eintrag im Nebel, Entfernung nach Rücklauf und keine Übernahme nach EOB I. Die Mapper-Prüfung verwendete kontrollierte Kartenstände; ein tatsächliches Durchqueren beider Kacheln in beiden Emulatoren ist nicht Teil dieses Nachweises. Vollständige Symbolabnahme, insbesondere zerbrechliche Hindernisse, bleibt offen.

### Zerbrechliche Bodenobjekte in ScummVM

Auf der Karte bekommen erkundete zerbrechliche Bodenobjekte (beispielsweise Fässer und Eier) ein eigenes mittiges Symbol, statt denselben Gegenstand an mehreren Wandseiten einzuzeichnen. Der Adapter nutzt in der bereits unterstützten Windows-x64-Binärdatei die native Objektmarkierung und verlangt zusätzlich zwei passende interaktive Seiten. Die Unterscheidung zu gangfüllenden Barrieren richtet sich nach [ScummVMs Automap-Erkennung](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L1281-L1331). Unveränderte Wände, nicht erkundete Kacheln und DOSBox ohne belegtes Objektkennzeichen erhalten kein neues Symbol.

Die Mapper-Tests decken Erkennung, Seiten-Duplikate, unerkundete Felder, ein allein durch das Spielkennzeichen geändertes Kartenbild und den Ausschluss einer schmalen Gangbarriere ab. Build sowie EOB-Karten-, Save- und Zauberprüfungen bestanden. Noch kein Live-Test des Zerschlagens. Gangbarrieren (einschließlich Spinnweben und Glas) sind ein gesonderter offener Symbolpunkt; keine automatische Übernahme nach DOSBox ohne Nachweis.

### Zerbrechliche Gangbarrieren in ScummVM

Ergänzt die Erkennung für zerbrechliche Bodenobjekte um gerichtete Barrieren in Gängen. Skriptgesteuerte Barrieren (z. B. Glas) und nicht skriptgesteuerte Spinnweben bleiben sichtbare Hindernisse; das eigene Symbol zeigt quer zur Bewegungsrichtung. Keine Neuberechnung der Begehbarkeit und keine Freigabe unerkundeter Felder. Regel nach [ScummVMs Automap-Erkennung](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L1281-L1331). Ungeprüfte Adapter übernehmen die Kennzeichnung nicht.

Automatisiert geprüft: beide Orientierungen, ein Spinnennetz ohne Skriptmarkierung, kein Symbol bei einem geöffneten Gang mit zurückgebliebener Skriptmarkierung, Erhalt der Objekt- und Nebelregeln. Build und EOB-Karten-, Save- und Zauberprüfungen bestanden. Kein Live-Durchgang; DOSBox-Kennzeichen und tatsächliches Zerschlagen im Spiel bleiben offen.

### Live-Legende an die dargestellte Karte gebunden

Die Live-Legende der EOB-Reihe zeigte bisher angesammelte Symbolarten, selbst wenn der aktuelle Stand sie nicht mehr enthielt. Sie bezieht ihre Einträge jetzt nur aus der sichtbaren Karte. Im WPF-Fenster geprüft: Der Gebietsübergang erscheint in EOB II nach Entdeckung, verschwindet nach Rückkehr zum früheren Mapper-Kartenstand und taucht nicht als veralteter Eintrag auf der nächsten Ebene auf. Beide UI-Sprachen geprüft. Ein simulierter Objektzustandswechsel an unveränderter Partyposition entfernt auch das Hindernis aus der Live-Legende. Keine Änderung an Spielständen, Entdeckungslogik, Archivansichten oder anderen Spielreihen. Tests mit vorhandenen ScummVM-Slotkopien und EOB-Regressionen bestanden; automatische Erkennung weiterer ScummVM-Ladefälle bleibt getrennt offen.

### Gegenstandslexikon: 18 zweisprachige Einträge

Ergänzt sind die grauen Schlüssel, Totenkopf-, Darkmoon-, Kristall- und Muschelschlüssel, die drei roten Edelsteine und Jhonas’ Umhang. Die Namen wurden mit beiden GOG-ITEM.DAT-Dateien verglichen. Quellen für die Wirkungen: [Katakomben II](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=13), [Silberturm III](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=22), [Azurturm II](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=25), [Azurturm III](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=29) und [Doppelschloss](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=30). Beim Auge von Talon ergänzt, dass es nach dem Einsetzen im Azurturm wieder mitgenommen werden kann. Redaktionell modernisierte Apostrophe und Bindestriche ändern den Bezug zu den Originalnamen nicht.

Mapper-Test auf DE und EN: anfangs keine Spoiler; Suche auch mit dem Namen der jeweils anderen Sprache und ohne Umlaute; alle 18 Einträge erscheinen nur auf Wunsch. Build und Spielstand-/Karten-/Zauber-Regressionsprüfungen inklusive echter ScummVM-Slotkopien bestanden. Das ist weiterhin ein kuratiertes Nachschlagewerk und kein vollständiges Inventar oder ein Live-Test der Gegenstandswirkungen.

### ScummVM: zehn echte Spielstandstarts in DE und EN

Offizielles ScummVM 2026.4.0 mit GOG DE und vollständiger GOG EN 1.1, ohne Maus- oder Fenstereingriff. Pro Sprache fünf echte, separat kopierte Slots. Das Spiel startete pro Slot in einem eigenen Emulatorprozess mit frischer Testkonfiguration, abgeschaltetem Autosave und isoliertem Speicherordner. Der Mapper-Adapter bestätigte in beiden Sprachen exakt diese Startpositionen:

| Slot | Ebene | Kachel | Ausrichtung |
|---|---:|---:|---|
| 0 | 4 | 171 | Süd |
| 1 | 5 | 35 | Süd |
| 2 | 4 | 171 | Süd (inhaltlich identische Kopie von Slot 0) |
| 3 | 5 | 174 | Süd |
| 4 | 6 | 917 | Süd |

10/10 Positionen bestätigt und alle Slotdateien vor/nach den Starts per SHA-256 unverändert. Alle zehn liefern eine leere native Besuchsmaske; deshalb kein Nachweis für das Zurücksetzen zuvor aufgedeckter Kacheln. Ein Vorlauf mit wiederverwendeter Emulator-Testkonfiguration zeigte beim dritten englischen Start einen SDL-Bildfehler und lieferte keinen gültigen Kartenstand. Die vollständige Matrix mit frischen Konfigurationen pro Start bestand. Keine Aussage über die Ursache des SDL-Vorlauffehlers oder die automatische Erkennung eines Ladewechsels im selben Prozess.

### ScummVM: stabile Karte bei einer kurzzeitig widersprüchlichen Abfrage

Wenn zwei direkt aufeinanderfolgende Messungen im selben Darkmoon-Prozess Position, Richtung oder Spielzeit unterschiedlich melden, bleibt der letzte gültige Kartenstand sichtbar. Das gilt höchstens 500 ms seit dem letzten gültigen Stand. Der Mapper übernimmt keine gemischten Daten und startet während dieses kurzen Fensters keine Suche nach einem anderen Spiel. Wenn die Spielinstanz nicht mehr bestätigt wird oder der letzte Stand zu alt ist, greift die normale Trennung. Kein neues Signal für automatisches Laden bei gleicher oder höherer Spielzeit.

Automatisiert geprüft: gemischte Messungen ablehnen, Frist einschließlich Grenze, keine Übernahme bei anderer Spielinstanz oder ohne gültigen Altstand. Build und alle EOB-Regressionsprüfungen bestanden. Vier zusätzliche echte ScummVM-Starts (Slots 0 und 4 in GOG DE/EN) bestätigten mit diesem Build die erwartete Startposition und unveränderte Save-Kopien. Das Sichtverhalten während einer tatsächlichen gemischten Messung wurde damit nicht live provoziert.

### Kartenstände bewahren auch den Zustand anderer Ebenen

Neue manuelle EOB-Kartensicherungen und neue automatisch angelegte DOSBox-Sicherungen speichern zu den entdeckten Feldern auch Türen, Wand- und Bodensymbole dieser Felder. Beim Wiederherstellen eines Slots wird in anderen Ebenen keine Geometrie aus der späteren Partie weiterverwendet. Auf der gerade laufenden Ebene hat das vom Emulator gelesene Kartenbild Vorrang. Alte Mapper-Sicherungen ohne diese Daten behalten ihre erkundeten Felder, zeigen aber keine übernommenen Türzustände. Die historische Kartenbibliothek wird nicht mit diesem unvollständigen Kartenbild überschrieben.

Mapper-Test mit zwei bewusst vorbereiteten Kartenständen an derselben Gruppenposition: Die Tür in einer anderen Ebene wurde geschlossen beziehungsweise offen gesichert; nach Neustart wurden beide Zustände und das erneute Zurückwechseln korrekt dargestellt. Ein Sicherungsformat ohne gespeicherte Symbole wurde ebenfalls geladen, ohne den späteren Türstand zu übernehmen. Build und vollständiger EOB-Regressionslauf mit echten ScummVM-Slotkopien bestanden. Die neue Zustandsprüfung speist kontrollierte Emulatorbilder ein und ergänzt nicht die automatische Erkennung eines ScummVM-Ladevorgangs.

### Kartenverknüpfungen bleiben beim gewählten Spielstand

Live-Karten von EOB verwenden für Sprungziele jetzt nur Übergänge der aktuellen Partie und der jeweils wiederhergestellten Mapper-Sicherung. Ein Kartenziel muss zusammen mit dem Ausgang erkundet sein und in genau dieser Sicherung als beobachtete Verbindung stehen. Ältere Sicherungen ohne Verbindungsdaten funktionieren weiterhin, übernehmen aber keine aus einer späteren Partie bekannten Routen. Neue Mapper-Sicherungen behalten beobachtete Übergänge über den Neustart hinweg. Für Wald und Tempel in Darkmoon sind nur die zuvor in GOG DE/EN belegten Zielkacheln akzeptiert; ein Sprung in eine fremde Ebene gilt nicht als Übergang.

Geprüft mit kontrollierten Kartenständen: zwei Sicherungen an derselben Gruppenposition mit bereits bekanntem Zielgebiet, aber nur eine mit beobachtetem Übergang. Der Kartensprung erscheint nach Neustart und Wechsel ausschließlich im passenden Slot. EOB-Karten-, Save- und Zauberprüfungen einschließlich ScummVM-Slotkopien bestanden. Das ist keine neue automatische ScummVM-Ladeerkennung.

### Gleiche Symbolnamen in Feldinfo und Legende

Beim Anklicken eines Feldes wurden öffentlich sichtbare Übergänge, freistehende Schalter und zerbrechliche Hindernisse fälschlich als Kraftwand bezeichnet. Auch Truhen konnten in der Feldinfo als Hebel erscheinen. Legende und Feldinfo nutzen jetzt dieselben deutschen und englischen Namen; unbekannte Merkmale bekommen keine irreführende Ersatzbezeichnung. Kartensymbole, Erkennung und Nebelregeln bleiben unverändert.

Der WPF-Test prüft beide Sprachen, die Zuordnung für Übergang, Schalter, beide Barrierenrichtungen, Bodenobjekt, Hinweis, Kraftwand und Truhe sowie ein unerkundetes Feld. Build, EOB-Karten-/Spielstand-/Zauberprüfungen einschließlich ScummVM-Slotkopien und Lands-of-Lore-Spielhilfe bestanden. Keine zusätzliche Live-Emulatorprüfung.

### GOG-DOSBox: eindeutig geladener Slot ohne Mapper-Sicherung

Wenn die vorhandene Ladeerkennung den Slot eindeutig zuordnet, aber dafür noch keine Mapper-Sicherung existiert, übernimmt die Live-Karte nur die vom geladenen Spiel gemeldeten Felder der aktuellen Ebene. Karten und Übergänge der vorherigen Partie verschwinden aus der aktiven Ansicht. Historische Karten bleiben im Archiv; bisherige Notizen bleiben als Entwurf wiederherstellbar und werden nicht an den anderen Slot gebunden.

Mit kontrollierten Zuständen für EOB I und II geprüft: exakter Slot mit Sicherung, bestätigter Slot ohne Sicherung, falsche Position und fehlende verbindliche Besuchsdaten. Im sicheren Rückfall bleiben die tatsächlich gemeldeten Felder erhalten und die vorher besuchte Ebene ist nur noch im Archiv. Die bestehende Erkennung für GOG-DOSBox bleibt auf ihre verifizierten Builds und Ladefälle beschränkt; keine neue Live-Abnahme im Emulator und keine Änderung für ScummVM.

### GOG-DOSBox: DE/EN-Rückfall mit Originaldateien nachgestellt

Der lokale Windows-Test nutzt Kopien echter Save- und LEVELS.TMP-Dateien aus beiden GOG-Ausgaben, plus einen nachgestellten Dateiaustausch. In Deutsch wurde Slot 5 (Ebene 3, Feld 91) eindeutig erkannt, in Englisch Slot 3 (Ebene 3, Feld 123). Der echte Windows-Dateiwächter und der WPF-Mapper liefen zusammen: Ohne Mapper-Sicherung blieb nur Ebene 3 live; die vorherige Ebene 4 war nur noch im Archiv. Die kopierten Bytes blieben unverändert. Zwei vollständige Testläufe bestanden. Optionale Fixtures: WA_EOB2_DOS_REPLAY_DE und WA_EOB2_DOS_REPLAY_EN; keine Originaldaten im Repository. Kein Ersatz für das Auslösen desselben Falls im Spielmenü: Der separat gestartete, isolierte DOSBox-Versuch hat keinen auswertbaren Menü-Screenshot bzw. keine bestätigte Bedienung geliefert und wurde beendet.

### Unlesbare Mapper-Sicherung nicht als fehlend behandeln

Eine beschädigte oder gerade gesperrte Mapper-Sicherung löst keinen stillen Kartenwechsel aus. Beim manuellen Laden meldet der Mapper ausdrücklich, dass die Sicherung nicht gelesen werden konnte, statt den Kartenstand oder die Notizen zu ersetzen. Der DOSBox-Rückfall ohne Sicherung greift weiterhin, wenn die Datei wirklich fehlt. Original-Spielstände werden dabei nicht verändert.

Automatisiert geprüft: abgeschnittenes JSON und exklusiv gesperrte Datei für EOB I und II, manuelle EOB-II-Sicherung ohne Besuchsdaten sowie anschließendes Laden ohne Mapper-Sicherung. Der übrige Testlauf einschließlich der realen DE/EN-Dateikopien, ScummVM-Slots und Zauberbibliotheken war grün. Keine neue Live-Emulatorprüfung.

### Gebietshinweise: Rückweg vom Tempel zum Wald

Der Gebietshinweis im Tempel kann jetzt den Ausgang zum Wald (Ebene 5, Feld 303) auf der Karte markieren. Die Position war bereits in den DE/EN-GOG-Skripten und ist auch in [ScummVMs Automap](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/gui/automap_eob.cpp#L193-L195) belegt. Karten-Symbol, Übergang und Hinweis verwenden dieselben bestätigten Koordinaten.

Geprüft im WPF-Fenster auf Deutsch und Englisch: erst nach drei Hinweisen und nur bei einem erkundeten Ausgang erscheint die Schaltfläche. Die Markierung erfordert einen zusätzlichen Klick, verändert keine Erkundung und verschwindet nach Rücklauf oder Gebietswechsel. Der Wald-Hinweis und die EOB-Regressionen bleiben grün. Kein neuer Live-Spielnachweis.

### Gebietshinweise: Bett mit Kupferschlüssel in den Tempelquartieren

Das [SSI-Lösungsbuch, Punkt 9](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=17) beschreibt den Kupferschlüssel aus dem Bett. Das deutsche und englische GOG-Originalskript LEVEL6.INF ordnet die Erzeugung des Kupferschlüssels (Gegenstand 18) jeweils Feld 211 zu. Die englische Datei wurde dafür nur lesend dekomprimiert. [ScummVM-Quellcode zum Einlesen der Abschnittszeiger und Skripte](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/kyra/engine/scene_eob.cpp#L145-L154).

Der Mapper markiert ausschließlich das bereits erkundete Feld, auf ausdrücklichen Klick nach drei Hinweisen. Build, WPF-Test Deutsch/Englisch und EOB-Regressionen mit GOG- und ScummVM-Kopien bestanden. Keine Aussage über den Inventarzustand oder ob das Bett im Live-Spiel schon durchsucht wurde.

### Zauberbibliothek: Klassenfähigkeiten von Zaubern getrennt

Der Darkmoon-Katalog unterscheidet 29 Magierzauber, 26 Klerikerzauber und zwei Klassenfähigkeiten. Handauflegen bleibt im Nachschlagewerk und steht jetzt ohne Zaubergrad unter „Klassenfähigkeiten“, nicht unter den Klerikerzaubern. Neu für EOB II ist „Untote abwenden“: Das [SSI-Regelbuch](https://retronik.silicium.org/DOCUMENTS/Info/PC/Jeux/Eye%20Of%20The%20Beholder%20II%20Rule%20Book%20PC%20%28SSI%201991%29.pdf#page=15) beschreibt es als verbrauchsfreie Fähigkeit der Kleriker, die Paladine ab Stufe 3 ebenfalls erhalten. Namen mit den ScummVM-PC-Ressourcen [DE](https://github.com/scummvm/scummvm/blob/v2026.4.0/devtools/create_kyradat/resources/eob2_dos_german.h#L608-L609) und [EN](https://github.com/scummvm/scummvm/blob/v2026.4.0/devtools/create_kyradat/resources/eob2_dos_english.h#L605-L607) abgeglichen. Nicht normal auswählbare Einträge höherer Grade sind weiterhin nicht als spielbare Zauber gelistet.

Windows-Test: eigener Filter, illustrierte Einträge, Suche in DE/EN, Sprachwechsel ohne Verlust des Filters, Handauflegen in allen drei Katalogen und neuer Eintrag nur in EOB II. Die EOB-Regressionsprüfungen sind grün. Keine Aussage zu tatsächlich gewirkten Zaubern in einer Live-Partie.

### Gefängnisportal: Karte und Gegenstandslexikon

Steinjuwel und Steindolch sind jetzt einzeln zweisprachig nachschlagbar (Namen aus DE/EN-GOG-ITEM.DAT). Die Zielbeschreibung unterscheidet den Startort, wie im [SSI-Lösungsbuch für die Tempelquartiere](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=17) und [für das Frostriesengefängnis](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=32) beschrieben. Die Übergangsdaten der beiden GOG-Ausgaben wurden in LEVEL6.INF und LEVEL14.INF gegeneinander abgeglichen. Der Kartenhinweis im Gefängnis markiert das begehbare Zugangsfeld 462, nicht das Feld des Wandportals 494 und keine unbekannte Zielkarte.

WPF-Test DE/EN: Suche in beiden Sprachen und korrekte Zielbeschreibungen, 20 Einträge auf Wunsch, Kartenmarkierung erst nach drei Hinweisen und Erkundung. Die übrigen EOB-Tests einschließlich Spielstandkopien und Zauberbibliothek bestanden. Keine neue Live-Portalprüfung.

### ScummVM: direktes Ladesignal statt alleiniger Spielzeitvergleich

Der Mapper beobachtet bei der verifizierten Windows-x64-Ausgabe von ScummVM 2026.4.0 das eigene [Ladesignal der Spiel-Engine](https://raw.githubusercontent.com/scummvm/scummvm/v2026.4.0/engines/kyra/gui/saveload_eob.cpp). Solange ScummVM einen Spielstand einliest, bleibt der letzte gültige Kartenstand sichtbar (höchstens fünf Sekunden im selben Prozess und derselben Spielinstanz). Das erste konsistente Bild danach trennt die aktive Karte und Notizen von der vorherigen Partie; Archiv und Notizentwurf bleiben erhalten. Die Erkennung hängt bei beobachtetem Ladesignal nicht von einer sinkenden Spielzeit ab. Der bisherige Zeitvergleich bleibt als Rückfall erhalten. Nicht auf andere ScummVM-Versionen übertragen.

Vier echte Starts von isolierten GOG-DE/EN-Spielstandkopien (Slot 0 auf Ebene 4/Feld 171 und Slot 4 auf Ebene 6/Feld 917) zeigten den nativen Wechsel 0 → 1 → 0. Das Ladesignal blieb jeweils etwa eine Sekunde gesetzt; der neue Adapter bestätigte anschließend in allen vier Fällen die korrekte Position. Automatisiert geprüft: Verbrauch des Signals genau einmal, kein Wechsel über Engine-Grenzen oder nach Ablauf, weiterhin nur die geladene Ebene aktiv und vorherige Ebene im Archiv. Vollständige EOB-Prüfkette einschließlich deutscher/englischer DOS-Kopien grün. Echtes Laden zweier gleich alter bzw. neuerer Spielstände innerhalb derselben laufenden Instanz und der DOSBox-Menütest bleiben separat offen.

### ScummVM: gleiche Position, andere Erkundung und Notizen

Der WPF-Regressionstest simuliert das bestätigte Ladesignal bei unveränderter Spielerposition. Die aktive Karte wechselt von zwei erkundeten Feldern auf eines; die vorige Notiz samt Markierung verschwindet. Die Wiederherstellung des Entwurfs bringt nur Notiz und Markierung zurück, nicht das zusätzlich erkundete Feld. Die frühere Ebene bleibt ausschließlich im Archiv. Die vollständige EOB-Prüfkette ist grün.

Eine isolierte deutsche ScummVM-Testkopie wurde sichtbar auf Ebene 6 gestartet. Der Fernzugriff konnte das Fenster sehen, aber keine Eingaben zustellen. Das echte Laden im laufenden Spiel zählt daher weiterhin nicht als geprüft.

### Türen: Live-Stichprobe und Regression beim Zurückladen

Vorhandene originale DOSBox-Livetests in Deutsch und Englisch belegen die Tür an der Südseite von Feld 91 in den Katakomben III: Die Tür wechselte in beide Richtungen mit genau einer Animation. Der Türknopf blieb in beiden Zuständen separat erkannt. Die Tests haben auch Hebel erkannt, jedoch keinen Zustandswechsel der Hebel belegt.

Der neue WPF-Test stellt dieselbe Kante aus beiden Nachbarfeldern nach. Er reproduzierte eine falsche Türanimation, wenn die native Erkundungsmaske einen Rücklauf meldete, ohne dass bereits ein ausdrückliches Ladesignal vorlag. Jetzt setzt jeder erkannte EOB-Kartenrücklauf die Animationshistorie zurück. Geprüft: richtige Endzustände und genau eine Animation beim Öffnen und Schließen, keine Animation beim Laden oder bei ausgeschalteten Effekten. Die komplette EOB-Prüfkette ist grün; kein neuer Live-Menütest.
