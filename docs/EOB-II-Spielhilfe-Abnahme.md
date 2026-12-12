# Darkmoon: Abnahme von Spielmenü, Lösungsbuch und Hinweisen

## Abdeckung

- Das spielabhängige Menü öffnet einen zweisprachigen Index der 17 Kapitel des vollständigen SSI-Lösungsbuchs (16 Kartenebenen; Katakomben IV als Unterbereich von Ebene 3). Das Original ist eine englische PDF. Der Mapper bietet deutschsprachige Kapitelbezeichnungen und Hinweise, keine unzutreffend als vollständig bezeichnete PDF-Übersetzung. Externes Original und Spoiler werden vor dem Öffnen benannt.
- Auf allen 16 Kartenebenen sind deutsch/englische Hinweise vorhanden. In Katakomben I gibt es zwei Themen, insgesamt also 17 dreistufige Themen. Jedes Thema beginnt verdeckt und zeigt seine Lösung erst nach dem dritten Klick. Nach Gebiets- oder Themenwechsel werden die bisherigen Texte und Markierungen gelöscht.
- Es gibt sechs belegte Kartenanker. Die neuen Quellen sind die echten öffentlichen Spielaktionen aus [dem Live-Prüflauf](EOB-II-Live-Prueflauf.md): Katakomben I, Ostwandhebel an Feld 526 (Grube 558 und Druckplatte 559); Katakomben II, Westwandhebel an Feld 355 (Nische auf 323). Der Mapper markiert ausschließlich das erkundete Ausgangsfeld im aktiven Gebiet, erst auf separaten Klick und nach Stufe 3. Gebietsfremde Zielkarten und Nebel bleiben unverändert. Orte ohne belegbare Koordinaten bleiben Text-Hinweise.
- **Automatischer Rätselabschluss ist für diese Hinweise nicht als zuverlässig nachgewiesen.** Die Katakomben-I-Grube öffnet sich nach der Druckplatte erneut: „Grube geschlossen“ ist kein dauerhafter Lösungszustand. Beim Hebel in Katakomben II wurde die Falle beobachtet, aber kein belastbarer und über alte Spielstände validierter Abschlussmarker. Für beide bleiben Text und Kartenhinweis ohne automatisches Häkchen verfügbar. Ein gelesener Hinweis oder eine besuchte Kachel gelten nicht als erledigtes Rätsel.

## Prüfung

    dotnet run --project tests/DarkMoonHelpChecks -c Release
    dotnet run --project tests/AdapterChecks -c Release -- eob-dos-exploration

Die spezielle WPF-Prüfung deckt beide UI-Sprachen, die gestufte Anzeige, die richtigen Quellkoordinaten, Ablehnung direkter Klicks vor Freigabe und im Nebel, Rücknahme der Anzeige nach zurückgesetzter Erkundung sowie Themen- und Gebietswechsel ab. Sie startet kein Spiel und schreibt keine Original-Spielstände. Die physischen Koordinaten entstammen dem bestehenden Live-Prüflauf, nicht einer neuen Live-Runde.

## Zweisprachiger Offline-Hauptweg

Das Lösungsbuchfenster enthält zusätzlich 17 eigenständig formulierte lokale Kapitel für den Hauptweg vom Wald bis zum Finale. Jedes Kapitel beginnt verborgen und wird erst auf „Lösung zeigen (Spoiler)“ geöffnet. Ein Gebietswechsel in der Kapitelliste versteckt den vorherigen Text. Der getrennte englische SSI-Link ist nur eine freiwillige Ergänzung; die lokalen Kapitel benötigen keine Internetverbindung und keine Dateien aus der Spielinstallation. Sie erklären wichtige Sperren und Gegenstände, sind aber kein Feld-für-Feld-Atlantenersatz und kein Verzeichnis aller Nebenwege.

Faktenabgleich: [SSI Clue Book](https://www.mocagh.org/ssi/eob2-cluebook.pdf#page=10) für Gegenstände, Tore und Weiterwege; [aufgezeichneter Spiellauf](https://www.youtube.com/watch?v=OhFBQC_rtvo) zur Reihenfolge der Hauptgebiete und zum Finale; [Live-Protokoll des Mappers](EOB-II-Live-Prueflauf.md) für die beobachteten Kartenaktionen. Keine PDF, Bilder, Karten oder Übersetzungen aus dem SSI-Werk werden mitgeliefert. Zusatztest öffnet jedes der 17 lokalen Kapitel in beiden Sprachen und prüft das erneute Verbergen; er öffnet keinen externen Link.

Wer bereits ein originales Clue Book als lokale PDF besitzt, kann es auf ausdrücklichen Klick aus der eigenen Installation öffnen. Der Mapper lädt es nicht herunter, legt keine Kopie ab und verteilt oder übersetzt die Originaldatei nicht.
