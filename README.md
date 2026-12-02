# WhereAreWe Mapper

[Deutsch](#deutsch) · [English](#english) · [Downloads](https://github.com/Apenotis/WhereAreWe-Mapper/releases)

![Beispielkarte im dunklen Kartenstil mit Notizen und Legende](docs/automap-preview.png)

[Pergamentansicht ansehen · Parchment preview](docs/parchment-preview.png)

## Deutsch

WhereAreWe Mapper ist eine Windows-App für die 2D-Automap klassischer Rollenspiele und Underkeep. Öffne das Spiel und lade eine Partie. Der Mapper erkennt unterstützte Spiele automatisch und zeigt je nach Spiel erkundete Felder, die Gruppe, Wände, Türen und weitere Kartendetails.

Unter **Kartenstil** findest du auch Silbergravur, Alter Schrein, Federzeichnung und Kalksteinhöhle. Für Wand- und Bodendarstellung gibt es eigene Menüs. Im Stil Pergament hebt ein leichtes Relief erkundete Innenbereiche vom Papier ab.

| Spiel | Anbindung |
| --- | --- |
| Eye of the Beholder I | ScummVM 2026.4.0 (Windows x64) oder DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Eye of the Beholder II: The Legend of Darkmoon | ScummVM 2026.4.0 (Windows x64) oder DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Eye of the Beholder III: Assault on Myth Drannor | DOSBox 0.74-3. Englische DOS-Ausgabe. |
| Might and Magic III: Isles of Terra | DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Might and Magic IV–V: World of Xeen | ScummVM 2026.4.0 (Windows x64). Deutsche und englische DOS-Ausgaben. |
| Underkeep | Native Windows-Steam-Ausgabe, Build 26770834. Live-Karte, Gebietswechsel und erkundete Kartendetails. Deutsche und englische Kartenbeschriftungen. |
| Legend of Grimrock | Erster Teil, native Windows-Steam-Ausgabe, Build 687244. Live-Karte und manueller Import von Spielständen im Format 6. |
| Legend of Grimrock 2 | Native Windows-Steam-Ausgabe, Build 588981. Live-Karte, Inselübersicht und manueller Import von Spielständen in den Formaten 15 und 17. |

1. Entpacke das Windows-x64-ZIP vollständig und starte `WhereAreWe.Wpf.exe`. Der Build benötigt die **.NET 8 Desktop Runtime (x64)**.
2. Starte das Spiel separat. Bei speicherbasierter Erkennung lade oder speichere eine Partie.
3. Mit **Gruppe folgen** bleibt die Gruppe im Blick. Ziehen mit der linken Maustaste verschiebt die Karte, das Mausrad zoomt, und per Rechtsklick kannst du Notizen an ein Feld hängen.

Die Kartenbibliothek zeigt spielabhängig erkundete Karten und vorhandene Referenzkarten. Referenzkarten können Spoiler enthalten. Die Sprachauswahl für Kartenbeschriftungen und unterstützte Hinweise ist im Mapper verfügbar. Unterkeep lädt Kartensymbole und Beschriftungen aus deiner lokalen Installation. Bei abweichenden Programmversionen kann die Live-Erkennung ausfallen.

In Grimrock zeigt die Live-Karte erkundete Felder, Blickrichtung, Türzustände, Treppen, Wandinschriften als Symbol und Schlüssellöcher. Über **Grimrock-Spielstand…** lässt sich ein gespeicherter Kartenstand öffnen.

Grimrock 2 ergänzt Truhen, Speicherkristalle und eine **Inselübersicht**, die erkundete Oberflächengebiete zusammenführt. Der Mapper lädt verfügbare Originalsymbole aus der lokalen Steam-Installation.

Eigene Notizen und Kategoriesymbole sind in allen unterstützten Spielen per Rechtsklick auf ein Kartenfeld verfügbar. Auf der Grimrock-2-Inselübersicht wechselst du zum jeweiligen Gebiet, um einen Marker zu setzen.

## English

WhereAreWe Mapper is a Windows 2D automapper for classic RPGs and Underkeep. Run the game separately and load a save. Depending on the game, the mapper shows explored tiles, the party, walls, doors, and other map details.

The **Kartenstil** (map style) menu includes Silver Engraving, Old Shrine, Pen Drawing, and Limestone Cave. Walls and floors have their own appearance menus. The Parchment style adds subtle relief to explored indoor areas.

| Game | Connection |
| --- | --- |
| Eye of the Beholder I | ScummVM 2026.4.0 (Windows x64) or DOSBox 0.74-3. German and English DOS editions. |
| Eye of the Beholder II: The Legend of Darkmoon | ScummVM 2026.4.0 (Windows x64) or DOSBox 0.74-3. German and English DOS editions. |
| Eye of the Beholder III: Assault on Myth Drannor | DOSBox 0.74-3. English DOS edition. |
| Might and Magic III: Isles of Terra | DOSBox 0.74-3. German and English DOS editions. |
| Might and Magic IV–V: World of Xeen | ScummVM 2026.4.0 (Windows x64). German and English DOS editions. |
| Underkeep | Native Windows Steam edition, build 26770834. Live mapping, area changes and explored map details. German and English map labels. |
| Legend of Grimrock | First game, native Windows Steam edition, build 687244. Live map and manual import of version 6 saves. |
| Legend of Grimrock 2 | Native Windows Steam edition, build 588981. Live map, island overview, and manual import of version 15 and 17 saves. |

Extract the entire Windows x64 ZIP and run `WhereAreWe.Wpf.exe`. The build requires the **.NET 8 Desktop Runtime (x64)**. Select **Gruppe folgen** to follow the party, drag with the left mouse button to pan, use the scroll wheel to zoom, and right-click to add a tile note. Some game profiles use save data to initialize mapping. The map library contains explored maps and reference maps where available. Reference maps may contain spoilers. Underkeep sprites and labels are read from your local game installation. Game or emulator updates can affect live detection.

Grimrock's live map shows explored tiles, facing, door states, stairs, inscription icons, and keyholes. Use **Grimrock-Spielstand…** to view a saved map.

Grimrock 2 adds chests, save crystals, and an **Island overview** that joins explored surface areas. The mapper loads available original icons from the local Steam installation.

Personal notes and category markers are available in every supported game via the tile context menu. From the Grimrock 2 island overview, open the individual area map to place a marker.

## Build

[Adapter-Wartung bei Spiel- und Emulatorupdates](docs/adapter-wartung.md)

Build on Windows with the .NET 8 SDK.

```powershell
dotnet publish WhereAreWe-WPF/WhereAreWe.Wpf.csproj -c Release -r win-x64 --self-contained false
```

## Credits

The mapper incorporates adapters and map-book data from Eric VanHeest’s [WhereAreWe](https://github.com/ericvanheest/WhereAreWe) and its [ScummVM fork](https://github.com/Apenotis/WhereAreWe). See [LICENSE](LICENSE). Several map symbol shapes were inspired by [Gridmonger](https://gridmonger.johnnovak.net/) by John Novak. Games and emulators are obtained separately.
