# Eye of the Beholder III: Checklistenabnahme

2026-12-07 · Englisches Originalspiel aus GOG mit mitgeliefertem DOSBox 0.74-2.1, isolierte Spiel- und Spielstandkopie. Mapper-Oberfläche und Nachschlagewerke in DE/EN. Grundlage: [Spiel-Checkliste](Mapper-Checkliste-pro-Spiel.md) und [Vorarbeit](EOB-III-Cloud-Vorarbeit.md).

| Punkt | Status | Nachweis bzw. offene Arbeit |
| --- | --- | --- |
| Ingame-Abgrenzung | Bestätigt | Originales Speicher-/Lademenü im Live-Test verwendet. Der Mapper bietet weder ein zweites Spielmenü noch eine zweite Inventar- oder Zauberbedienung; die Bibliotheken sind Nachschlagewerke. |
| Live-Karte/Kartenbibliothek | Bestätigt im geprüften GOG-Umfang | 14 Original-Geometrien gegen EYE.RES geprüft. Der Mapper zeigte Friedhof und Kriegergrab beim echten Wechsel in beide Richtungen. Bei späterem Laden des früheren Friedhof-Spielstands wurde das noch nicht entdeckte Grab wieder aus der aktiven Bibliothek genommen. |
| Spielstand/Erkundung/Notizen | Bestätigt | Im normalen GOG-Spielmenü innerhalb eines Gebiets und danach über zwei Gebiete gespeichert und geladen. Der bestätigte Kartenstand, die aktive Bibliothek und die dem jeweiligen Spielstand zugeordnete Notiz wurden wiederhergestellt. Ein älterer Stand ohne Mapper-Sicherung erhielt keine fremden Notizen. |
| Symbole/Legende/Animation | Bestätigt im geprüften GOG-Umfang | Tür mit Schalter, Treppen, Ausgang, verschiedene Hebel, Druckplatte, Fallgrube, aktiver Teleporter, Wandnische und Schlüsselloch mit Original und Live-Decoder abgeglichen. Inaktive Teleporter und Dekoration verraten keine zusätzliche Information. Unbekannte Hebelzustände bleiben neutral. |
| Spielmenü/Lösung/Hinweise | Bestätigt | 14 zweisprachige Lösungskapitel und gestufte Hinweise, erst auf Klick. Alle 14 Live-Karten sind über abgeglichene GOG-Geometrie dem richtigen Kapitel zugeordnet. Zwei belegte Zugangskacheln können nach Hinweisstufe 3 auf Wunsch markiert werden, nur wenn sie bereits erkundet sind. Keine geratenen Rätselmarker. |
| Zauber-/Gegenstandsbibliotheken | Bestätigt als Nachschlagewerke | 83 Zauber und Fähigkeiten, 72 belegte Gegenstände, DE/EN. Bezeichnungen und Funktionen nach den mitgelieferten SSI-Hand- und Lösungsbüchern. Kein vorgetäuschtes Live-Inventar. Original-Gegenstandsgrafiken werden ohne verifizierte Zuordnung und Freigabe nicht gebündelt; die Einträge sind als Text nutzbar. |
| Editionen/Sprache/Praxistest | Bestätigt im unterstützten GOG-Umfang | Englisches GOG-Original, Oberfläche EN/DE einschließlich Wechsel und Neustart. Zweigebiets-Rückladen, Kaltstart mit verifiziertem Slot, Wechsel zu Darkmoon ohne Mapper-Neustart und 4K-Rendering der Kriegergrabkarte bestanden. Andere Editionen, ScummVM und native Windows-Ausführung nicht zugesagt. |

Automatisierte Prüfungen: `aesop-gog-slot-signal`, `aesop-gog-profile <lokale EYE.RES>`, `eob-spell-ui`, `workshop-palette` (mit 4K-Prüfung). Als Quellenhinweis dient das [SSI-Lösungsbuch](https://www.mocagh.org/ssi/eob3-cluebook.pdf); der Offline-Hauptweg ist eigenständig formuliert und enthält weder den Buchscan noch originale Spielgrafiken.

**1.0-Abnahme: 7/7 für die unterstützte englische GOG-DOSBox-Ausgabe.** Die Abnahme verwendet repräsentative Originalfälle und ist kein vollständiger Rundgang durch jede Rätsel- oder Objektvariante.

## Nachtest in der installierten GOG-Fassung

Vom unveränderten Quick-Start-Spielstand in Burial Glen zu Fuß ins Kriegergrab: Das Original lädt nach Entering und die Gruppe kann sich im Grab bewegen. Der Adapter erkannte dieselbe Sitzung vor dem Übergang (Ebene 3), danach meldete er wiederholt keine gültige EOB-III-Sitzung. Zielkartenerkennung und gebietsübergreifendes Rückladen bleiben offen. Kein Spielstand gespeichert.

## Korrektur der Zielkartenerkennung

In der unveränderten GOG-Konfiguration verschieben sich beim Gebietswechsel sowohl der Positionsdatensatz als auch der Abstand zur geprüften Originalgeometrie. Der Mapper sucht die aktive Position im selben Prozess neu, behält die bisherige Karte während der kurzen Neusuche und übernimmt nur eine eindeutig zum Gebiet passende Geometrie.

Isolierter Windows-Livetest in einer GOG-Kopie: Burial Glen (3/494) → Warriors' Tomb (1/526, dann 1/527) → Burial Glen (3/494). Die Mapper-Bibliothek enthielt danach beide Karten. Kein Offline-Zustand zwischen den Gebietsmessungen, keine unbesuchten Felder übernommen. Gebietsübergreifendes Rückladen, andere physisch nicht durchlaufene Übergänge und Objektzustände bleiben getrennte Prüfungen.

## Spielstand-Rückladen über zwei Gebiete

GOG DOSBox 0.74-2.1, isolierte Kopie mit Fensterausgabe und Original-Spielmenü, Build 42c07ab. A = Burial Glen 3/743 mit zwei Feldern und Notiz QA-Friedhof. B = Warriors' Tomb 1/526 mit einer Grabkachel, beiden Karten in der Bibliothek und Notiz QA-Kriegergrab. A → B → A → B im laufenden Spiel geladen. Nach A verschwanden die später entdeckte Grabkarte und die zusätzlichen Friedhoffelder; B stellte beide Karten und die Grabnotiz wieder her. Ein nach B zusätzlich erkundetes Feld (1/527) war beim erneuten Laden von B nicht enthalten. Die Anzeige gleicht sich nach der Erkennung des abgeschlossenen Ladevorgangs an; für einen kurzen Zwischenzustand kann die alte Erkundung noch sichtbar sein. Die genauen Versionen beider Test-Slots wurden getrennt gespeichert. Originalspielstände wurden nicht verändert.

## Nachweise zu Spielhilfe und Startverhalten

Kapitelfolge und interne Kartenindizes wurden anhand der GOG-Geometrie und der Kartenbilder im mitgelieferten SSI-Lösungsbuch abgeglichen. Der Mapper wählt das Kapitel der Live-Karte ohne Spoiler automatisch; nur die zwei zuvor live bestätigten Zugangskacheln erhalten Marker. Der Gegenstandskatalog enthält belegte Namen und Wirkungen; möglicherweise vorhandene weitere Varianten und Originalgrafiken werden nicht behauptet.

Kaltstart in der GOG-Kopie: Der ältere Build erkannte Kriegergrab, aber nicht Notizen oder die zu B gehörende Bibliothek, wenn das Wiederherstellen vor dem ersten Mapper-Sample abgeschlossen war. Die korrigierte Fassung prüft Schreibzeit und Form des nativen Ladevorgangs, eindeutigen Slot, native Startposition und exakten Spielstand-Fingerabdruck. Live-Nachtest aus dem Original-Hauptmenü stellt B mit Grabnotiz und beiden Bibliothekskarten wieder her. Alte, unvollständige und mehrdeutige Signale sind keine Nachweise. Deutsch blieb nach Mapper-Neustart erhalten; die frische Oberfläche begann auf Englisch. Original-Kriegergrabgeometrie mit 558 begehbaren Kacheln in 4K/150 Prozent mit Zoom und Schieben bei an- und ausgeschalteten Effekten gerendert.

## Native Symbole und Wechsel zu einem anderen Spiel

Originale blaue Taste an Tür 398 im Kriegergrab: Tür visuell geschlossen → offen → geschlossen. Der Mapper-Decoder bestätigte beide Endzustände im lebenden GOG-Prozess. Die beiden gegenüberliegenden Türseiten ergeben ein einziges mittiges Türsymbol. Über die originale Abwärtstreppe gelang der Schritt nach Feld 399. Ein falscher Markierungskandidat war eine Dekotafel; sie bleibt unsichtbar. Ungeprüfte Hebelstellungen werden nicht als ein/aus dargestellt, versteckte Türflächen bleiben Wände. Grundlage sind die Original-Klassen aus EYE.RES und die veröffentlichten [AESOP-Engine-Header von John Miles](https://www.vogons.org/download/file.php?id=5714). Die Klasse und das Objekt müssen zum bestätigten Karten- und Positionsbefund passen; kein Decoder schreibt in den Spielprozess.

Beim Schließen der isolierten EOB-III-Kopie wurde der Mapper zunächst offline und erkannte danach die separate GOG-Darkmoon-Kopie auf Ebene 4, Feld 171. Der Mapper lief dabei weiter.

## Letzte Symbolabnahme

Testdaten: separate GOG-Kopie, Positionsvarianten nur in geklonten Testslots; die Originalinteraktionen wurden im Spiel ausgelöst, nicht in der Emulation erzwungen. Keine Änderungen an der Benutzerinstallation oder deren Spielständen.

- Kriegergrab I: Wandhebel 2247 sichtbar oben → unten → oben. Der Mapper liest die live belegten Zustände 1 und 16 als obere/untere Stellung. Beim Dreistellungshebel 2259 wurden Mitte, oben und unten im Original gesehen; Mitte bleibt neutral, oben/unten folgen den belegten Werten. Unbekannte Varianten erhalten keine geratenen Zustände.
- Weitere echte Hebel: Marmorhebel 2250 (Gebiet 8) und goldener Tempelhebel 2244 (Gebiet 12) sichtbar hin- und zurückgeschaltet. Native 0 und 16 bezeichnen die unten gesehene Stellung, 1 die oben gesehene Stellung.
- Druckplatte am Feld 970 betreten: bestätigter Stellungswechsel des Originals und Druckplattenmarker. Die Fallgrube am Feld 133 führte mit sichtbarem Schaden zu Feld 481. Aktiver Teleporter am Feld 990 versetzte die Gruppe nach Feld 561; der deaktivierte Vergleichsteleporter erschien nicht im Decoder.
- Gebiet 5: eine Schriftrolle aus einer Wandnische aufgenommen, Nische vom Mapper erkannt. Gebiet 9: sichtbares Schlüsselloch am Feld 675, Original fordert beim Klicken einen Schlüssel; Mapper meldet Schlüsselloch. Kein Öffnen ohne passenden Gegenstand behauptet.
- Wiederholbare Prüfungen: aesop-gog-live-symbol, aesop-gog-fixture-profile, aesop-gog-slot-signal und wall-fixture-art bestanden. Die Kategorien Spielhilfe und Nachschlagewerke bleiben getrennt von Spoiler-Markern und nicht verifizierten Originalgrafiken.
