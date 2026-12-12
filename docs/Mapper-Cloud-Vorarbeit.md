# Weitere Mapper-Spiele: Vorbereitung und Abend-Tests

Auftrag: EOB I und III, Might and Magic I–V (IV/V gemeinsam als World of Xeen) und die drei Classic-Spiele der Nordlandtrilogie. Lands of Lore, Darkmoon und Updater bleiben die bisher bestätigten 1.0-Bausteine. Diese Arbeit ist separat; kein Release und keine neuen Termine.

## Trennung der Arbeit

- **Cloud:** aktueller abgeglichener Quellstand, vorhandene Dokumentation und Tests, synthetische Szenarien und plattformunabhängige Auswertung. Windows-Code kann gebaut werden; sichtbares WPF, echte Eingaben und native Windows-Spielzustände brauchen die installierten Ausgaben. Keine Originalspielstände, Profile oder Spielinstallation mitnehmen. Benötigte lokale Spielausgaben und unveränderte Quell-Spielstände für die Abendrunde getrennt lassen.
- **Abends, ungefähr ab 17 Uhr deutscher Zeit, sobald der Rechner frei ist:** Tests mit den tatsächlichen Ausgaben, keine fixen automatischen Starts. Pro Block isoliertes Mapper-Profil und Spielstandkopien. Deutsch/Englisch getrennt protokollieren. Pfade mit Sonderzeichen mitprüfen, keine Spracheinstellungen des normalen Spielprofils ändern.
- **Status:** Cloud-Code, Cloud-Build, synthetische Tests und Windows-Livebeobachtungen getrennt ausweisen. Maßgeblich ist die [Spiele-Checkliste](Mapper-Checkliste-pro-Spiel.md); schon im Spiel vorhandene Funktionen nicht nachbauen. Bei unklarer Symbolbedeutung oder Spielzustand keine automatische Anzeige ergänzen.

## Abnahmeblätter pro Reihe

- [Eye of the Beholder I](EOB-I-Cloud-Vorarbeit.md)
- [Eye of the Beholder III](EOB-III-Cloud-Vorarbeit.md)
- [Might and Magic I–V und World of Xeen](MM-Cloud-Vorarbeit.md)
- [Nordlandtrilogie / Realms of Arkania I–III](DSA-Cloud-Vorarbeit.md)

## Bündelung der Live-Runden

| Spiel | Vorbereitung | Entscheidende Windows-Probe |
| --- | --- | --- |
| EOB I | [Abend-Prüfblock und Trace-Prüfer](EOB-I-Cloud-Vorarbeit.md) | Zwei Save-Slots in gleicher Position mit unterschiedlicher Karte; zweiter Versuch über Ebenengrenze. Eine Tür im Spiel mit Effekten an/aus, Nische, Schlüsselstelle und reine Deko. GOG-DOSBox und ScummVM getrennt. |
| EOB III | AESOP-Profil und vorhandene Slot-/Checkpoint-Tests | Im laufenden GOG-DOSBox bei zwei Ständen speichern und zwischen ihnen wechseln; Mapper läuft beim Speichern. Keine Erkundung aus einer reinen statischen Geometrie erfinden. |
| MM I | Bestehende Erkundungs-/Kartentests | GOG-DOSBox: ein Stadt-/Dungeonübergang und ein älterer Stand. Türzustand und vorhandene Markierungen prüfen. |
| MM II | GOG-Karten- und Rewind-Prüfung | Stadt/Schloss und Dungeon separat; beobachtete Marker nicht mit einer statischen Kartenbuchansicht verwechseln. |
| MM III | Kartenbuchdaten und Live-Adapter getrennt vergleichen | GOG-DOSBox: Bewegung, Übergang und Slot-Wechsel; Symbolstichprobe gegen Kartenbuch (Gitter, brüchige Wand, Einbahnpassage). |
| MM IV/V / World of Xeen | [DOSBox-Abnahme](Xeen-DOSBox-Abnahme.md) und Referenzdaten | Je eine repräsentative Karte aus Clouds und Darkside, eine Tür in Vertigo und Übergang; Original-GOG-DOSBox und unterstütztes ScummVM getrennt in DE/EN. |
| Schicksalsklinge | Steam-Classic-Karten, Zauberansicht und zweisprachige Menüs | Spielstand und Karte in DE/EN wechseln; echte Tür/Tor, Hebel in Dungeon 3 und Stadtkarte; andere Hebel nur als statisch ausweisen, falls kein Zustandsnachweis. |
| Sternenschweif | Zauber, Kapitelhilfe und Schmiedemarker getrennt prüfen | DE/EN; Ingerimms Schmiede: Truhe und Tür einmal tatsächlich bedienen. Weitere Dungeons ohne ausreichende Fixtures kennzeichnen. |
| Schatten über Riva | [Englische Kapitelhilfe](Riva-Walkthrough-Languages.md), Stadtverzeichnis und Kanaldaten | DE/EN; Stadt → Kanal und echte Tür in der Krypta. Keine Tile-Animation für statische Kartenbilder behaupten. |

Für jeden Block zuerst eine reproduzierbare REPRO-Route, dann Sonderfälle. Ohne nachgewiesenen Stand keine Serien von Kästchen abhaken. Änderungen für die nächsten Spielabnahmen werden erst nach dem Windows-Gegentest in den jeweiligen Freigabestand übernommen.
