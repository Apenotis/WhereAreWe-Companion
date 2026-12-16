# WhereAreWe Companion

**Dein Begleiter für klassische Rollenspiele.** Die Live-Karte zeichnet mit, während du erkundest. Markiere später interessante Stellen oder schlag bei Bedarf einen Gegenstand, Zauber oder Hinweis nach. Welche Spielhilfen verfügbar sind, hängt vom Titel ab.

**Your companion for classic RPGs.** The live map keeps track as you explore. Mark places to revisit or look up items, spells, and hints when you need them. Game-specific help varies by title.

[**Windows-Download · Download for Windows**](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) · [Deutsch](#deutsch) · [English](#english) · [Spielkompatibilität / Compatibility](#compatibility)

[![WhereAreWe Companion 1.0 – Karten und Spielhilfe für klassische Rollenspiele](docs/companion-1.0-showcase.jpg)](https://youtu.be/xx5lcUubQ3c)

*„Das alte Gewölbe“: Die eingebaute Beispielkarte lässt sich ohne installiertes Spiel ausprobieren. / Try the built-in sample dungeon without installing a game.*

**Aktueller Download / Current download: v1.1.0.** [Änderungen / Release notes](https://github.com/Apenotis/WhereAreWe-Companion/releases/tag/v1.1.0) · [35-Sekunden-Showcase / 35-second showcase](https://youtu.be/xx5lcUubQ3c)

**Neu in 1.1.0:** Zentraler Werkzeugkasten mit Themenvorschau, neue Symbolgrafiken und ein Karten-Overlay mit frei belegbarem Hotkey. Der Hotkey wurde in allen 16 unterstützten Spielen und Varianten im randlosen Fenster-Vollbild live geprüft. [Overlay und DOSBox-Einrichtung](docs/overlay-dosbox-profile.md).

**New in 1.1.0:** One toolbox for themes and previews, new icon art, and a live-map overlay with a configurable hotkey. The hotkey was checked live across all 16 supported games and variants in borderless fullscreen. [Overlay and DOSBox setup](docs/overlay-dosbox-profile.md).

<details>
<summary><strong>Entwicklungsstand nach Spiel · Development status by game</strong></summary>

**Stand / Snapshot: 12. Dezember 2026.** Alle 16 Spiele und Varianten sind für die angegebenen Ausgaben mit 7/7 geprüft. / All 16 games and variants passed the seven checks for their stated editions.

| Spiel / Game | Bestätigt / Verified |
| --- | ---: |
| Lands of Lore: The Throne of Chaos | 🟢 7/7 |
| Eye of the Beholder I | 🟢 7/7 |
| Eye of the Beholder II: Darkmoon | 🟢 7/7 |
| Eye of the Beholder III | 🟢 7/7 |
| Might & Magic I: Book One | 🟢 7/7 |
| Might & Magic II: Gates to Another World | 🟢 7/7 |
| Might & Magic III: Isles of Terra | 🟢 7/7 |
| Clouds of Xeen | 🟢 7/7 |
| Darkside of Xeen | 🟢 7/7 |
| World of Xeen | 🟢 7/7 |
| Schicksalsklinge / Blade of Destiny | 🟢 7/7 |
| Sternenschweif / Star Trail | 🟢 7/7 |
| Schatten über Riva / Shadows over Riva | 🟢 7/7 |
| Legend of Grimrock | 🟢 7/7 |
| Legend of Grimrock 2 | 🟢 7/7 |
| Underkeep | 🟢 7/7 |

**7/7** steht für bestandene Companion-Prüfpunkte, nicht für eine vollständige Abnahme aller Nebenquests oder jeder Spielausgabe. / **7/7** means the Companion's checklist passed, not that every side quest or edition was tested.

</details>

## Deutsch

Die App läuft neben dem Spiel. Sie zeigt die Position und Blickrichtung deiner Gruppe und hält fest, welche Wege du schon erkundet hast. Du spielst ganz normal weiter.

### Das steckt drin

- **Live-Karte und Kartenbibliothek:** Der Mapper erkennt eine unterstützte laufende Partie. Folge deiner Gruppe, wechsle zwischen Karten und springe mit einem Klick zurück zur aktuellen Ansicht. Türen, Treppen und andere Markierungen hängen vom Spiel ab.
- **Notizen und Marker:** Setze ein Symbol per Rechtsklick oder ziehe es aus der Werkzeugleiste auf die Karte. Klicke es an, um eine Notiz zu schreiben. Du kannst den Text löschen, ohne das Symbol zu entfernen, und Notizen nach Text oder Kategorie durchsuchen.
- **Dein Kartenstil:** Passe Wände, Boden, Papier und Hintergrund an oder wähle ein Kartenpreset. Dungeon-Nebel und Symbolgrößen lassen sich separat einstellen. Der dunkle Fensterrahmen bleibt dabei unverändert.
- **Kartenanimationen:** Unter **Darstellung** kannst du Spielfigur, Wandfackeln sowie Effekte für Türen und Hebel einzeln einschalten. Die Beispielkarte zeigt dir die Effekte auch ohne laufendes Spiel.
- **Spielhilfen:** Lands of Lore hat ein Gegenstandslexikon, die Nordlandtrilogie bietet Zauberlisten und Kapitelhilfen, und Grimrock 2 zeigt eine Inselübersicht. Die Optionen erscheinen dort, wo sie zum Spiel passen.

### In drei Schritten loslegen

1. Lade das [Companion-ZIP für Windows x64](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) und entpacke es vollständig. Die .NET-Laufzeit ist enthalten.
2. Starte `WhereAreWe Companion.exe`. Mit **Beispielkarte** kannst du den Mapper direkt ausprobieren.
3. Starte dein Spiel separat und beginne eine Partie oder lade im Spiel einen Spielstand. Mit **Gruppe folgen** behältst du die Gruppe im Blick. Die Karte lässt sich mit gedrückter linker Maustaste verschieben und mit dem Mausrad zoomen.

**Windows SmartScreen:** 1.0.0 ist nicht digital signiert; Windows kann deshalb vor einer unbekannten App warnen. Nutze den offiziellen GitHub-Download; die SHA-256-Prüfsummen stehen beim Release.

Die Kartenbibliothek unterscheidet zwischen erkundeten Karten und verfügbaren Referenzkarten. Referenzkarten können Spoiler enthalten. Unter **Mehr → Hilfe** findest du die Bedienung im Detail.

## English

The app runs alongside the game. It tracks position, facing and explored areas while you keep playing normally.

### What you can do

- **Follow the party and revisit maps.** The app detects supported sessions and shows game-specific doors, stairs and landmarks where available. Browse the map library and return to the current map in one click.
- **Annotate as you go.** Right-click a tile or drag a marker onto it, then use text or category search to find your notes again.
- **Make the map yours.** Choose presets for walls, floors and backgrounds, or adjust each separately. Optional dungeon fog and icon sizing affect the map, not the dark frame.
- **Animate the map.** Under **Appearance**, you can enable the walking party, wall torches, and door and lever effects separately. Try them in the example map without running a game.
- **Use game-specific extras.** Look up items in Lands of Lore, browse spell lists and chapter guides for Realms of Arkania, or see explored surface areas in Grimrock 2’s island overview.

### Quick start

1. Download the [Companion ZIP for Windows x64](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) and fully extract it. The .NET runtime is included.
2. Run `WhereAreWe Companion.exe` and select **Example map** to try the controls without a game.
3. Run your game separately and start or load a session in the game. Use **Follow party** to track the group, drag with the left mouse button to pan, and scroll to zoom.

**Windows SmartScreen:** 1.0.0 is unsigned, so Windows may warn that it is an unrecognized app. Use the official GitHub download; the release includes SHA-256 checksums.

The library distinguishes explored maps from available reference maps. Reference maps may contain spoilers. Choose **More → Help** for the full controls.

<a id="compatibility"></a>

## Spielkompatibilität / Game compatibility

Die Angaben beziehen sich auf geprüfte Ausgaben. Spiel und Emulator sind nicht enthalten. Die Oberfläche des Mappers ist auf Deutsch und Englisch verfügbar. / These are tested editions. Games and emulators are not bundled. The mapper interface is available in English and German.

| Spiel / Game | Ausgabe / Edition |
| --- | --- |
| **Eye of the Beholder I & II** | GOG DOSBox or ScummVM 2026.4.0 (Windows x64); DE/EN editions |
| **Eye of the Beholder III** | GOG DOSBox; per-save mapper exploration when the mapper is running while saving |
| **Might and Magic I–III** | Tested GOG DOSBox editions |
| **Might and Magic IV–V: World of Xeen** | ScummVM 2026.4.0 (Windows x64), DE/EN; or original DOSBox 0.74-3, GOG DE and GOG English CD |
| **Lands of Lore: The Throne of Chaos** | DOS CD, GOG DOSBox or ScummVM 2026.4.0 (Windows x64); DE/EN editions |
| **Nordlandtrilogie / Realms of Arkania (Classic)** | Schicksalsklinge / Blade of Destiny, Sternenschweif / Star Trail, Schatten über Riva / Shadows over Riva; tested Steam Classic DOSBox editions, DE/EN |
| **Legend of Grimrock 1 & 2** | Native Windows Steam builds 687244 and 588981 |
| **Underkeep** | Native Windows Steam build 26770834 |

Das Verhalten beim Neuladen hängt davon ab, welche Erkundungsdaten das Spiel speichert und ob der Mapper beim Speichern mitlief. Manche Hilfen greifen auf Dateien deiner lokalen Spielinstallation zu. Eine vollständige englische Riva-Komplettlösung erfordert einen [optionalen lokalen Übersetzungscache](docs/Riva-Walkthrough-Languages.md). / Exploration on reload depends on the game’s save data and whether the mapper was running when you saved. Some extras read assets from your local installation. The full English Riva walkthrough requires an [optional local translation cache](docs/Riva-Walkthrough-Languages.md).

## Build & Credits

[Release-Checkliste / Release checklist](docs/Release-Checkliste.md)

- **Minerva 🦉**: KI-Assistentin für die technische Umsetzung, die Spieltests und die Vorbereitung der Veröffentlichung von WhereAreWe Companion. / AI assistant for implementation, game testing, and release preparation for WhereAreWe Companion.
- Windows package / Windows-Paket: [Build instructions](docs/Windows-Paket.md) (.NET 10 SDK and Windows Build Tools).
- [Adapter-Wartung / Adapter maintenance](docs/adapter-wartung.md) · [MIT License](LICENSE)
- **Danke, Eric VanHeest, für das ursprüngliche WhereAreWe und die Inspiration für diesen Mapper.** / **Thank you, Eric VanHeest, for creating WhereAreWe and inspiring this mapper.**
- Based on adapters and map-book data from Eric VanHeest’s [WhereAreWe](https://github.com/ericvanheest/WhereAreWe) and [our fork of WhereAreWe](https://github.com/Apenotis/WhereAreWe), which adds ScummVM support for compatible games. Some map symbol shapes are inspired by John Novak’s [Gridmonger](https://gridmonger.johnnovak.net/).
