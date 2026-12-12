# Spielhilfe: Lands of Lore als Pilot

49 gestufte Hinweise decken die 29 nativen Kartenbereiche der GOG-CD ab. Nicht jedes Nebenrätsel hat einen eigenen Eintrag. Der Inhalt ist auf Deutsch und Englisch verfügbar und folgt der aktuellen Partie, nicht der Bibliothekskarte.

- Erst auf Klick: vager Hinweis, genauerer Tipp, Lösung. Positionsmarken zeigen nur native Interaktions-, Ausgangs- oder Zielblöcke des aktuellen Gebiets. Die Markierung im Nebel deckt keine Kartenkacheln auf.
- Bereichswechsel: den örtlichen Übergang zeigen; nie die noch nicht entdeckte Zielkarte öffnen. Der Drarakel-Hinweis verfolgt seinen mehrstufigen Weg, weitere Übergänge nennen die Fortsetzung im Zielgebiet.
- Erledigt: ausschließlich eindeutig nachgewiesene Original-Spielzustände. Beim Laden wird der Status neu gelesen. Ein Status darf keine nachfolgende Handlung (z.B. Aufheben eines Gegenstands) vortäuschen.
- Geprüft: lokalisierte UI, Daten für alle 29 Karten, 7 eindeutige Statusbits, sowie Live-Abgleich zweier echter Save-Kopien im selben GOG-DOSBox-Prozess (v0.74G). Späte Rätsel anhand der Originalskripte geprüft, nicht alle live durchgespielt.

## Notiz für spätere Übertragung

Erst Lands of Lore erproben, dann bei Bedarf auf andere unterstützte Spiele übertragen. Wiederverwendbar: gestufte Kartenhinweise, Übergangs-Hinweise ohne Karten-Spoiler und eine eingeklappte Erledigt-Liste. Inhalte, Koordinaten und Abschlussnachweise bleiben spielspezifisch. Fehlt ein belastbarer Zustand, bleibt der Hinweis verfügbar statt ein falsches Häkchen zu setzen. Keine anderen Spiele in diesem Schritt erweitern.
## Live-Stichprobe: Hebel im Bergwerk

GOG-CD (Deutsch), mitgelieferte DOSBox 0.74G, echte kopierte Partie. In Bereich 13 von der Startkachel 52 nach Süden auf Kachel 84, nach Westen drehen und den Hebel an der Ostseite von Block 83 anklicken. Live-Leser: Hebelwand 27 → 28, Grube auf Block 52 an allen vier Seiten 0 → 38. Erneut klicken stellt beide Werte zurück. Die gelesenen Abschlussflags blieben unverändert: korrekterweise kein Erledigt-Häkchen für einen umkehrbaren Hebel.

Anschließend ein zweites Mal aktiviert und den unveränderten Slot im selben Prozess neu geladen. Die Position war zuerst wiederhergestellt, während die Geometrie kurzfristig noch alte Werte zeigte. Nach Abschluss des Ladevorgangs waren Hebel und Grube wieder im gespeicherten Zustand. Beide Slot-Hashes blieben identisch. Für weitere Live-Abnahmen Position, Geometrie und Abschlusszustand erst nach stabilem Spielbild vergleichen.

Positiver Ablauf für die Abnahme weiterer Abschlussflags: Spielstand vor der Aktion, falsche/fehlende Zutat ohne Häkchen, richtige Aktion mit Häkchen, älteren Zustand neu laden und Häkchen zurücknehmen. Direkte Aktionen wie das Einsetzen eines Gegenstands nur als Abschluss behandeln, wenn der veränderte Originalzustand eindeutig und dauerhaft auf Erfolg hinweist.
## Erledigt durch geöffneten Durchgang: Nischenrätsel

Für „Nische und Wandknopf“ gilt die vierte Aufgabe allein noch nicht als Erfolg. Das originale LEVEL7.INF ORDR[237] öffnet danach beim Knopfdruck das komplette Durchgangsfeld, statt wie in den Zwischenstufen nur die Ostwand für die nächste Aufgabe auszutauschen. Der Mapper verlangt deshalb alle vier nativen Aufgabenzustände (142–145) und dieses freie Feld im aktuellen Bereich 7. Geprüft für Live-Daten und importierte Zustände über dieselbe Regel. Der Dolch ist kein zusätzliches Muss und der Mapper behauptet nicht, dass er eingesammelt wurde. Automatisierte Vorher/Nachher- und Rückladeprüfung bestanden; das vollständige Rätsel wurde noch nicht live durchgespielt.
## Abgleich aller 49 bestehenden Hinweiskarten

Stand beim ursprünglichen Abgleich: 27 Karten mit belegbarer Abschlussbedingung, 22 bewusst ohne Häkchen. Die Liste erfasst die vorhandenen Hinweiskarten, nicht jedes optionale Rätsel im Original. Faktenbasis: die GOG-CD-Programmskripte LEVELn.INF/INI, die unveränderten CMZ-Kacheln und die ONETIME.INF-Gegenstandsdefinitionen. Ein beobachteter Klick allein genügt nicht.

| Bereich | Häkchen / konkrete Evidenz | Bleibt als Hinweis ohne Häkchen |
| --- | --- | --- |
| 1 | Auftrag: Passierschein 244, alternativ bestätigte Hinfahrt (25) | |
| 2 | Über den See: erfolgreiche Hinfahrt (25) | Weiter nach Opinwald: Wegweiser; bloßes Ankommen kein Rätselabschluss |
| 3 | | Rolands Landsitz: Wegweiser; das Gespräch wird separat erfasst |
| 4 | Roland: Gesprächsabschluss (29) | |
| 5 | | Zurück in den Wald: Rückweg |
| 6 | | Farbknöpfe: verstellbare Gruben; beschwerte Tür: Gegenstand kann entfernt werden; Abstieg: alternative Wege |
| 7 | Schotenraum (56); Drachenreliefs: einer der nativen Augen-Durchgänge freigegeben, Gegenrelief nicht offen; Nische: vier Schritte und Durchgang 268 frei; Silberkelch: Gegenstand 246 | Nordwestlicher Abschnitt: mehrere verschiedene Aufgaben; beide Grubenhinweise: Schalter umkehrbar; Drehfeld: wiederholbare Mechanik |
| 8 | Altargabe (60), nicht Besitz der Schriftrolle | Rotes Schloss: Schlüsselfund allein öffnet nichts, kein zusätzlich nachgewiesener Abschluss |
| 9 | | Weg zur Audienz: Navigation, kein eigener Abschluss |
| 10 | Rezept: bestätigte Entzifferung (316), auch über alternative Gespräche | Weg in den Sumpf: Übergang |
| 11 | Rubin: 220 oder daraus vereinte Wahrheit 280; Sumpfwasser: 212 oder fertiges Elixier bereits entnommen | |
| 12 | Spitzhacke: 28; Wasserpumpe: tatsächlich laufender Zustand mit Komponenten und Brennstoff (208–211) | |
| 13 | | Bodenplatte: wirkt in zwei Richtungen und lässt sich zurückstellen |
| 14 | | Minentor: Schlüsselbesitz reicht nicht; kein zusätzlich nachgewiesener eindeutiger Abschluss |
| 15 | | Lore: Flag 217 ist ein temporärer Ablaufzustand, nicht Nachweis der abgeschlossenen Fahrt |
| 16 | Paulson: Beitritt (230); Pyramidenschlüssel: 200 oder Richard bereits geheilt | |
| 17 | Barriere: 325 bestätigt Auftauchen, erst die vollständig freie Kachel 240 bestätigt den Erfolg; Honig: 213 oder fertiges Elixier bereits entnommen | |
| 18 | Elixier: fertig gefüllten Tiegel entnommen (310), nicht bloß leeren Tiegel platziert (347) | |
| 19 | Tiegel: Ausgabe (359) | |
| 20 | | Mystische Schlüssel: mehrere Schlüssel und unterschiedliche Türen, ein Schlüssel belegt keinen Gesamtabschluss |
| 21 | | Zurück zum mittleren Turm: Navigation |
| 22 | Erdpulver: 214 oder fertiges Elixier bereits entnommen | Gerons Nachricht: mehrere Schritte, Gespräch oder Brief allein beweist nicht den Weg durch den Geheimgang |
| 23 | | Knowles/Xeobs: mehrere mögliche Ausgänge; Eintritt, Seitenwahl und Sieg nicht gleichsetzen |
| 24 | Dawns Spur: Originalbegegnung auf der Spur (312), nicht Befreiung aus der Kugel | |
| 25 | | Aus dem Nebenbereich: Navigation |
| 26 | Diamant: 221 oder Dawn bereits befreit | |
| 27 | Kristallkugel: Dawn frei (451); Figuren: Kobra 20 **und** Drache 21, oder Richard bereits geheilt | |
| 28 | Einhorn: 23 oder Richard bereits geheilt; Sarg: Richard hat das fertige Elixier erhalten (452) | |
| 29 | Menschenfigur: 22 oder Richard bereits geheilt | Scotias Maske: fertige Wahrheit im Inventar bzw. gestartete Begegnung belegt keinen Sieg |

Inventar zählt als aktueller Besitz, wenn keine dauerhaftere Folge belegt ist. Liegt ein Gegenstand nur auf dem Boden, reicht sein bloßes Vorhandensein im Gebiet nicht. Ist ein Gegenstand bereits nachweislich verbraucht (z. B. die Zutaten im fertigen Elixier), zählt das Folgeereignis, ohne ein eigenes dauerhaftes Mapper-Häkchen zu speichern. Frühere Spielstände werden frisch bewertet. Automatisierte Nachweise belegen die Regeln und Rückladung; kein vollständiger Live-Durchlauf aller Rätsel.
## Etappenpilot im Urbish-Bergwerk

Drei optionale Kartenansichten unter „Hinweise → Etappen anzeigen“, DE/EN. Sie zeigen bestätigte Teilzustände und verändern weder den Nebel noch die expliziten Stufen, die erst auf Klick mehr von der Lösung verraten. Die Etappen schließen nicht selbst bei einem Statuswechsel.

- **Minentor, Ebene 2:** Schlüssel 5 (Typ 177) im Inventar, und unabhängig davon aktuell passierbares Tor. LEVEL14.INF ORDR[292] benutzt diesen Schlüssel am exakten Torblock 291. Die Endzustände 12/22 auf beiden Torseiten sind im originalen MINE1.WLL passierbar; geschlossene und animierende Zustände zählen nicht. Kein dauerhaftes „entriegelt“ ohne separaten Beleg.
- **Drei Hebel, Ebene 1:** Fallgrube als eigener, umkehrbarer Nebenweg (Block 52, Typ 38). Der Übergang zum Ziel verlangt Block 116 auf Typ 44 und genau die von LEVEL13.INF ORDR[116] abgefragte Kombination (Block 21 Süd=31, Block 85 Nord=32). Dieselbe sichtbare Grube genügt ausdrücklich nicht.
- **Ankunft, Ebene 2:** Position oder native Sichtmarkierung belegt das Zielfeld 332. Ein geladener Spielstand belegt nur den erreichten Ort, nicht den gewählten Weg. Keine klebenden Mapper-Merker; ältere Stände werden neu bewertet.

**Live geprüft im GOG-Original:** echte kopierte Partie in DOSBox 0.74G, Start Bereich 13/52 ohne Etappen; nördlichen Hebel ausgeschaltet, westlichen betätigt, beide aktiven Etappen auf 13/84 gelesen. Den Übergang betreten und im laufenden Spiel nach 14/332 gewechselt; Ziel erreicht, Fallgrubenstatus nicht übertragen. Älteren Slot im selben Prozess neu geladen: 13/52 ohne beide Etappen. Beide Slotdateien behielten ihre ursprünglichen SHA-256-Hashes. Das Minentor ist im automatisierten Test mit geschlossenem, animierendem und offenem Zustand sowie Schlüsselbesitz geprüft, nicht in diesem Lauf live aufgeschlossen.