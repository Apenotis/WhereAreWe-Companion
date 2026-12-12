# WhereAreWe Companion

**Dein Begleiter für klassische Rollenspiele.** Die Live-Karte zeichnet mit, während du erkundest. Markiere später interessante Stellen oder schlag bei Bedarf einen Gegenstand, Zauber oder Hinweis nach. Welche Spielhilfen verfügbar sind, hängt vom Titel ab.

**Your companion for classic RPGs.** The live map keeps track as you explore. Mark places to revisit or look up items, spells, and hints when you need them. Game-specific help varies by title.

[**Windows-Download · Download for Windows**](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) · [Deutsch](#deutsch) · [English](#english) · [Spielkompatibilität / Compatibility](#compatibility)

![Obsidian-Beispielkarte mit Wandfackeln, Spielfigur, Notizleiste und Messingrelief-Markern / Obsidian sample dungeon with wall torches, party, notes and brass relief markers](docs/animations-preview-brass.png)

*„Das alte Gewölbe“: Die eingebaute Beispielkarte lässt sich ohne installiertes Spiel ausprobieren. / Try the built-in sample dungeon without installing a game.*

**Aktueller Download / Current download: v0.3.3.** [Änderungen / Release notes](https://github.com/Apenotis/WhereAreWe-Companion/releases/tag/v0.3.3)

*Die aktuelle öffentliche Version kann noch den bisherigen Namen „WhereAreWe Mapper“ anzeigen. / The current public build may still display the previous name “WhereAreWe Mapper”.*

<a id="entwicklungsstand"></a>
<details>
<summary><strong>Entwicklungsstand nach Spiel · Development status by game</strong></summary>

**Stand / Snapshot: 11. Dezember 2026.** Die Tabelle zeigt den Prüfstand für kommende Builds, nicht den Funktionsumfang des aktuellen [Downloads](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest). / This table tracks verification for upcoming builds, not the features of the current [download](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest).

| Spiel / Game | Bestätigt / Verified | Teilgeprüft / Partial | Prüfumfang / Scope |
| --- | ---: | ---: | --- |
| Lands of Lore: The Throne of Chaos | 🟢 7/7 | – | Original-GOG-DOSBox und ScummVM, DE/EN / both tested |
| Eye of the Beholder I | 🟢 7/7 | – | Original-GOG-DOSBox und ScummVM, DE/EN / both tested |
| Eye of the Beholder II: Darkmoon | 🟢 7/7 | – | Original-GOG-DOSBox und ScummVM, DE/EN / both tested |
| Eye of the Beholder III | 🟢 7/7 | – | Original-GOG-DOSBox, EN / verified |
| Might & Magic I | 🟢 7/7 | – | Original-GOG-DOSBox (EN) und ScummVM 2026.4.0; Hauptquest-Hilfe mit getrennten Live-Prüfständen bestätigt, kein durchgehender DOS-Lauf / quest guide verified with separate live checkpoints, not a continuous DOS run |
| Might & Magic II | 🟢 7/7 | 0 | Original-GOG-DOSBox EN, Companion DE/EN; Spielstände, Türen, Ortsmarken, 4K-Desktop und natives Schlussrätsel geprüft. / Original GOG DOSBox EN, Companion DE/EN; save restore, doors, landmarks, 4K desktop and the native final riddle verified. |
| Might & Magic III: Isles of Terra | 🟢 7/7 | 0 | Companion-Abnahme in Original-GOG-DOSBox 0.74-2.1 DE/EN: Live-Karte, Spielstand-Notizen, geprüfte Symbole, Komplettlösung, Hinweise und Zauberhilfe auch im Kampf. Native Schlusssequenz bis zum Finalscore mit isoliertem Prüfstand bestätigt; kein kompletter Spieldurchlauf und keine neue Downloadfreigabe. / Companion acceptance in stock GOG DOSBox 0.74-2.1 DE/EN: live map, save-bound notes, verified symbols, walkthrough, hints and contextual spells including combat. Native finale verified through its final score with isolated test saves; not a full playthrough or a new downloadable release. |
| Might & Magic IV: Clouds of Xeen | 🟢 7/7 | 0 | EN-Einzelstart in ScummVM 2026.4.0: Karte in Vertigo, Slot-Notizen, eigenes Finale und Zauberhilfe auch beim Gildenkauf bestätigt (Companion DE/EN). / EN standalone in ScummVM 2026.4.0: map in Vertigo, save-bound notes, standalone ending and contextual spell help including guild purchases verified (DE/EN Companion). |
| Might & Magic V: Darkside of Xeen | 🟢 7/7 | 0 | EN-Einzelstart in ScummVM 2026.4.0: Karte in Castleview, Slot-Notizen, eigenes Finale und Zauberhilfe auch beim Gildenkauf bestätigt (Companion DE/EN). / EN standalone in ScummVM 2026.4.0: map in Castleview, save-bound notes, standalone ending and contextual spell help including guild purchases verified (DE/EN Companion). |
| World of Xeen (IV + V) | 🟢 7/7 | 0 | GOG-DOSBox DE-Disk/EN-CD: Live-Karte, Bibliothek, Weltenwechsel, Spielstand-Notizen und Türen bestätigt. ScummVM 2026.4.0: EN-CD mit Hin-/Rückreise und passender Spielhilfe geprüft. Zauber-Kontexthilfe in beiden GOG-Ausgaben belegt. Gemeinsames Finale mit unverändertem deutschem DOS-Spielstand nativ bestätigt. / Bundled GOG DOSBox DE disk/EN CD: live maps, library, world travel, save-bound notes and doors verified. English CD round trip and guide verified in ScummVM 2026.4.0. Contextual spell help verified in both GOG editions. Combined ending triggered natively from an unchanged German DOS save. |
| Schicksalsklinge / Blade of Destiny | 🟢 7/7 | 0 | Original-DOSBox 0.74: Grimring, Endduell und Thorwal-Epilog im deutschen Original bestätigt (separater Prüfstand); DE/EN-Praxistest bestanden / Grimring, final duel and Thorwal epilogue verified in German (separate test save); DE/EN practical checks passed (2026-12-11) |
| Sternenschweif / Star Trail | 🟢 7/7 | 0 | Original-DOSBox: DE-Finale mit separater Prüfgruppe bestätigt, Arkandor gab auf und der Epilog startete; DE/EN-Companion-Hilfe geprüft / German finale validated with a separate test party, Arkandor yielded and the epilogue played; DE/EN Companion help verified (2026-12-11) |
| Schatten über Riva / Shadows over Riva | 🟢 7/7 | 0 | Original-DOSBox 0.74: Lösung am Finalstand geprüft und Original-Abspann ausgelöst / finale guide verified and original ending triggered (2026-12-11) |
| Legend of Grimrock I | 🟢 7/7 | - | Steam Windows nativ: Live-Karte, spielstandgebundene Notizen, DE/EN-Lösungsweg mit gestuften Kartenhinweisen und Originalfinale geprüft / native live map, save-bound notes, DE/EN guide with staged map hints and original finale verified (2026-12-12) |
| Legend of Grimrock II | 🟢 7/7 | 0 | Steam Windows nativ: Live-Karte, Notizen, Ketten-Ping und gestufte Hilfe; reguläres und geheimes Nexus-Ende bestätigt / native maps, notes, chain hint and staged help; escape and secret Nexus endings verified (2026-12-12) |
| Underkeep | 🟢 7/7 | 0 | Steam Windows 1.0.7: Live-Karte DE/EN, Spielstandnotizen, Steintür und Windows-Testpaket geprüft; Turmzerstörung und Portal-Epilog im Original mit separaten Prüfständen bestätigt / DE/EN live map, save notes, stone door and Windows package verified; tower destruction and portal endings confirmed natively with isolated test saves (2026-12-12) |

**Grün erst bei 7/7.** Teilgeprüfte Kategorien zählen nicht als bestätigt. **0/7** heißt, dass noch keine der sieben Kategorien vollständig bestätigt wurde, nicht dass das Spiel unspielbar ist. / **Green only at 7/7.** Partial checks do not count as verified. **0/7** means no full category has passed this checklist yet, not that the game is unsupported.

</details>

## Deutsch

Die App läuft neben dem Spiel. Sie zeigt die Position und Blickrichtung deiner Gruppe und hält fest, welche Wege du schon erkundet hast. Du spielst ganz normal weiter.

### Das steckt drin

- **Live-Karte und Kartenbibliothek:** Der Mapper erkennt eine unterstützte laufende Partie. Folge deiner Gruppe, wechsle zwischen Karten und springe mit einem Klick zurück zur aktuellen Ansicht. Türen, Treppen und andere Markierungen hängen vom Spiel ab.
- **Notizen und Marker:** Setze Markierungen per Rechtsklick oder ziehe Symbole aus der Werkzeugleiste auf die Karte. Durchsuche deine Notizen nach Text und Kategorie.
- **Dein Kartenstil:** Passe Wände, Boden, Papier und Hintergrund an oder wähle ein Kartenpreset. Dungeon-Nebel und Symbolgrößen lassen sich separat einstellen. Der dunkle Fensterrahmen bleibt dabei unverändert.
- **Kartenanimationen:** Unter **Darstellung** kannst du Spielfigur, Wandfackeln sowie Effekte für Türen und Hebel einzeln einschalten. Die Beispielkarte zeigt dir die Effekte auch ohne laufendes Spiel.
- **Spielhilfen:** Lands of Lore hat ein Gegenstandslexikon, die Nordlandtrilogie bietet Zauberlisten und Kapitelhilfen, und Grimrock 2 zeigt eine Inselübersicht. Die Optionen erscheinen dort, wo sie zum Spiel passen.

### In drei Schritten loslegen

1. Lade das [aktuelle Windows-x64-ZIP](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) herunter und entpacke es vollständig. Voraussetzung ist die **.NET 8 Desktop Runtime (x64)**.
2. Starte `WhereAreWe.Wpf.exe`. Mit **Beispielkarte** kannst du den Mapper direkt ausprobieren.
3. Starte dein Spiel separat und beginne eine Partie oder lade im Spiel einen Spielstand. Mit **Gruppe folgen** behältst du die Gruppe im Blick. Die Karte lässt sich mit gedrückter linker Maustaste verschieben und mit dem Mausrad zoomen.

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

1. Download the [latest Windows x64 ZIP](https://github.com/Apenotis/WhereAreWe-Companion/releases/latest) and fully extract it. The app requires the **.NET 8 Desktop Runtime (x64)**.
2. Run `WhereAreWe.Wpf.exe` and select **Example map** to try the controls without a game.
3. Run your game separately and start or load a session in the game. Use **Follow party** to track the group, drag with the left mouse button to pan, and scroll to zoom.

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
| **Underkeep** | Native Windows Steam builds 26770834 and 27294428 |

Das Verhalten beim Neuladen hängt davon ab, welche Erkundungsdaten das Spiel speichert und ob der Mapper beim Speichern mitlief. Manche Hilfen greifen auf Dateien deiner lokalen Spielinstallation zu. Eine vollständige englische Riva-Komplettlösung erfordert einen [optionalen lokalen Übersetzungscache](docs/Riva-Walkthrough-Languages.md). / Exploration on reload depends on the game’s save data and whether the mapper was running when you saved. Some extras read assets from your local installation. The full English Riva walkthrough requires an [optional local translation cache](docs/Riva-Walkthrough-Languages.md).

## Build & Credits

- Windows source build: `dotnet publish WhereAreWe-WPF/WhereAreWe.Wpf.csproj -c Release` with the .NET 8 SDK.
- [Adapter-Wartung / Adapter maintenance](docs/adapter-wartung.md) · [MIT License](LICENSE)
- **Danke, Eric VanHeest, für das ursprüngliche WhereAreWe und die Inspiration für diesen Mapper.** / **Thank you, Eric VanHeest, for creating WhereAreWe and inspiring this mapper.**
- Based on adapters and map-book data from Eric VanHeest’s [WhereAreWe](https://github.com/ericvanheest/WhereAreWe) and its [ScummVM fork](https://github.com/Apenotis/WhereAreWe). Some map symbol shapes are inspired by John Novak’s [Gridmonger](https://gridmonger.johnnovak.net/).
