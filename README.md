# WhereAreWe Mapper

[Deutsch](#deutsch) · [English](#english) · [Downloads](https://github.com/Apenotis/WhereAreWe-Mapper/releases)

![Das alte Gewölbe im Kalkstein-Stil mit Dungeon-Nebel, verzweigten Gängen, Türen und Treppe](docs/automap-preview.png)

[Pergamentansicht ansehen · Parchment preview](docs/parchment-preview.png)

## Deutsch

WhereAreWe Mapper ist eine Windows-App für die 2D-Automap klassischer Rollenspiele und Underkeep. Öffne das Spiel und lade eine Partie. Der Mapper erkennt unterstützte Spiele automatisch und zeigt je nach Spiel erkundete Felder, die Gruppe, Wände, Türen und weitere Kartendetails.

Unter **Darstellung** lädt ein Kartenpreset Wände, Boden und Hintergrund gemeinsam. Passe sie darunter einzeln an und übernimm deine Kombination mit **Preset speichern**. Papiertextur und Hintergrundfarbe sind getrennte Einstellungen. In der ein- und ausklappbaren Markerleiste rechts wählst du einen Marker per Klick oder ziehst ihn direkt auf ein erkundetes Feld. **Hilfe** erklärt die Bedienung. Oben rechts wechselst du zwischen Englisch (Standard) und Deutsch.

Mit **Darstellung → Dungeon-Nebel** lässt sich der unerforschte Hintergrund abdunkeln. Der Effekt ist statisch und standardmäßig aus. In der **Symbolwerkstatt** (Türsymbol in der rechten Markerleiste) kannst du zwischen klassischen und zum Kartenpreset passenden Symbolen wechseln. Die Notizsuche kann nach offenen, unklaren und wichtigen Markierungen filtern.

Die automatische Livekarte wartet beim Start auf eine geladene Partie. Für Eye of the Beholder I/II, Might and Magic III und World of Xeen folgt sie dem gemeldeten Erkundungsstand des gerade ausgelesenen Bereichs. Persönliche Notizen und archivierte Karten bleiben getrennt erhalten.

| Spiel | Anbindung |
| --- | --- |
| Eye of the Beholder I | ScummVM 2026.4.0 (Windows x64) oder DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Eye of the Beholder II: The Legend of Darkmoon | ScummVM 2026.4.0 (Windows x64) oder DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Eye of the Beholder III: Assault on Myth Drannor | DOSBox 0.74-3. Englische DOS-Ausgabe. |
| Might and Magic III: Isles of Terra | DOSBox 0.74-3. Deutsche und englische DOS-Ausgaben. |
| Might and Magic IV–V: World of Xeen | ScummVM 2026.4.0 (Windows x64). Deutsche und englische DOS-Ausgaben. |
| Underkeep | Native Windows-Steam-Ausgabe, Build 26770834. Live-Karte, Gebietswechsel und erkundete Kartendetails. Deutsche und englische Kartenbeschriftungen. |
| Legend of Grimrock | Erster Teil, native Windows-Steam-Ausgabe, Build 687244. Live-Karte mit automatischer Nutzung gespeicherter Kartendaten. |
| Legend of Grimrock 2 | Native Windows-Steam-Ausgabe, Build 588981. Live-Karte und Inselübersicht mit automatischer Nutzung gespeicherter Kartendaten. |

1. Entpacke das Windows-x64-ZIP vollständig und starte `WhereAreWe.Wpf.exe`. Der Build benötigt die **.NET 8 Desktop Runtime (x64)**.
2. Starte das Spiel separat. Bei speicherbasierter Erkennung lade oder speichere eine Partie.
3. Mit **Gruppe folgen** bleibt die Gruppe im Blick. Ziehen mit der linken Maustaste verschiebt die Karte, das Mausrad zoomt, und per Rechtsklick kannst du Notizen an ein Feld hängen.

Die Kartenbibliothek zeigt spielabhängig erkundete Karten und vorhandene Referenzkarten. Referenzkarten können Spoiler enthalten. Die Sprachauswahl für Kartenbeschriftungen und unterstützte Hinweise ist im Mapper verfügbar. Unterkeep lädt Kartensymbole und Beschriftungen aus deiner lokalen Installation. Bei abweichenden Programmversionen kann die Live-Erkennung ausfallen.

In Grimrock zeigt die Live-Karte erkundete Felder, Blickrichtung, Türzustände, Treppen, Wandinschriften als Symbol und Schlüssellöcher. Lade den Spielstand wie gewohnt im Spiel.

Grimrock 2 ergänzt Truhen, Speicherkristalle und eine **Inselübersicht**, die erkundete Oberflächengebiete zusammenführt. Der Mapper lädt verfügbare Originalsymbole aus der lokalen Steam-Installation.

Eigene Notizen und Kategoriesymbole sind in allen unterstützten Spielen per Rechtsklick auf ein Kartenfeld verfügbar. Auf der Grimrock-2-Inselübersicht wechselst du zum jeweiligen Gebiet, um einen Marker zu setzen.

## English

WhereAreWe Mapper is a Windows 2D automapper for classic RPGs and Underkeep. Run the game separately and load a save. Depending on the game, the mapper shows explored tiles, the party, walls, doors, and other map details.

Under **Appearance**, a map preset sets the walls, floor, and background together. Adjust each separately and choose **Save preset** to keep your combination. Paper texture and background color have separate controls. Use the collapsible marker toolbar on the right to select a marker or drag it directly onto an explored tile. **Help** explains the controls. Use the top-right menu to switch between English (the default) and German.

Enable **Appearance → Dungeon fog** to darken unexplored areas. It is static and off by default. In the **Icon workshop** (door icon in the right-hand toolbar), choose classic icons or styles that match the map preset. Note search can filter open, unclear, and important markers.

The automatic live map waits for a loaded game at startup. For Eye of the Beholder I/II, Might and Magic III, and World of Xeen, it follows the exploration state reported for the area being read. Personal notes and archived maps are kept separately.

| Game | Connection |
| --- | --- |
| Eye of the Beholder I | ScummVM 2026.4.0 (Windows x64) or DOSBox 0.74-3. German and English DOS editions. |
| Eye of the Beholder II: The Legend of Darkmoon | ScummVM 2026.4.0 (Windows x64) or DOSBox 0.74-3. German and English DOS editions. |
| Eye of the Beholder III: Assault on Myth Drannor | DOSBox 0.74-3. English DOS edition. |
| Might and Magic III: Isles of Terra | DOSBox 0.74-3. German and English DOS editions. |
| Might and Magic IV–V: World of Xeen | ScummVM 2026.4.0 (Windows x64). German and English DOS editions. |
| Underkeep | Native Windows Steam edition, build 26770834. Live mapping, area changes and explored map details. German and English map labels. |
| Legend of Grimrock | First game, native Windows Steam edition, build 687244. Live map with automatic reading of saved map data. |
| Legend of Grimrock 2 | Native Windows Steam edition, build 588981. Live map and island overview with automatic reading of saved map data. |

Extract the entire Windows x64 ZIP and run `WhereAreWe.Wpf.exe`. The build requires the **.NET 8 Desktop Runtime (x64)**. Select **Follow party** to follow the party, drag with the left mouse button to pan, use the scroll wheel to zoom, and right-click to add a tile note. Some game profiles use save data to initialize mapping. The map library contains explored maps and reference maps where available. Reference maps may contain spoilers. Underkeep sprites and labels are read from your local game installation. Game or emulator updates can affect live detection.

Grimrock's live map shows explored tiles, facing, door states, stairs, inscription icons, and keyholes. Load your save in the game as usual.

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
