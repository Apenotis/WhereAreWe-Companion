# Mapper-Adapter nach Spiel- und Emulatorupdates

Diese Übersicht gehört zum eigenständigen WPF-Mapper `WhereAreWe-Mapper`. Stand 29. November 2026. Die Versionsangaben dokumentieren die bisher geprüften Profile.

| Spiel | Geprüfte Basis | Anbindung und Schwerpunkt beim Nachtest |
| --- | --- | --- |
| Eye of the Beholder I | ScummVM 2026.4.0 Windows x64 oder DOSBox 0.74-3, DE/EN | `ScummVmLivePosition.cs` sowie `DosBoxEobSession.cs` und `DosEobLayout.cs`. Erkennung beider Sprachen, Gruppenpfeil, Ebenenwechsel, Türen und Wandobjekte prüfen. |
| Eye of the Beholder II | ScummVM 2026.4.0 Windows x64 oder DOSBox 0.74-3, DE/EN | Dieselben Reader mit separaten Darkmoon-Profilen. Ebenenwechsel, Türzustand, Treppen und Sonderfelder prüfen. |
| Eye of the Beholder III | DOSBox 0.74-3, EN | `DosBoxEobSession.cs` und `AesopLiveMap.cs`. AESOP-Erkennung, Gruppenpfeil und Kartenmerkmale auf zwei Ebenen prüfen. |
| Might and Magic III | DOSBox 0.74-3, DE/EN | `DosBoxEobSession.cs` und `Mm3DosMap.cs`. Sprache, Innenkarten und Übergang in die zusammengesetzte Oberwelt prüfen. Das Kartenbuch und die deutschen Hinweise lädt `MapBookImport.cs` separat. |
| World of Xeen | ScummVM 2026.4.0 Windows x64, DE/EN | `XeenSession.cs`. Einstieg in Vertigo, Wechsel zwischen Innenkarte und Oberwelt sowie Nebel und Blickrichtung prüfen. Die Bibliothek stammt aus `XeenMaps.xml`. |
| Underkeep | Windows Steam Build 26770834 | `UnderkeepLive.cs` für Position, Richtung, Gebiet und Nebel. `UnderkeepSave.cs` liest Spielstände und Layouts. `UnderkeepMapSprites.cs` liest Symbole aus der lokalen Installation. Turm, Umland und Dorf sowie Wiederverbindung, Beschriftungen und Symbole prüfen. |
| Legend of Grimrock | Erster Teil, Windows Steam Build 687244 | `GrimrockLive.cs` liest die aktuelle Gruppe und Karte aus LuaJIT-Tabellen. `GrimrockSave.cs` liest Spielstände im Format 6 separat. Bewegung und Drehung ohne Speichern, Ebenenwechsel, offene und geschlossene Türen, Treppen, Inschriften und Schlüssellöcher sowie Neustart prüfen. |
| Legend of Grimrock 2 | Windows Steam Build 588981 | `GrimrockLive.cs` liest zusätzlich regionale Koordinaten und Türzustände aus den Türkomponenten. `Grimrock2Save.cs` liest Spielstände in den Formaten 15 und 17. `Grimrock2Sprites.cs` lädt Symbole aus der lokalen Installation. Bewegung ohne Speichern, Türwechsel, Gebietswechsel, Inselübersicht und Wiederverbindung prüfen. |

Die Versionsprüfung im Code ist maßgeblich. ScummVM verwendet denselben geprüften EXE-Fingerabdruck für EOB I, EOB II und Xeen in zwei Readern. Underkeep und Grimrock prüfen je ihre eigene EXE. Die DOSBox-Profile erkennen das DOS-Spiel über die Layouts und Signaturen im Adapter.

## Ablauf nach einem Update

Bei laufendem Underkeep sucht der Mapper etwa alle zwei Sekunden nach dem jüngsten Steam-Spielstand und liest ihn bei einer Änderung automatisch ein. Im Spiel speichern reicht daher aus, um gespeicherte Türzustände zu aktualisieren. Die Live-Verbindung liefert Position, Blickrichtung und Erkundung. Der manuelle Import ist für eine Vorschau ohne laufendes Spiel gedacht. Die Schaltfläche wird im automatischen Betrieb ausgeblendet.

Der lokale Underkeep-Regressionstest läuft ohne Spielinstallation mit `dotnet run --project tests/AdapterChecks -c Release`.

Für Underkeep stehen Steam-Build-ID, EXE-SHA-256, Speicherpositionen und die Größe eines Nebeleintrags in `UnderkeepBuildProfile.cs`. Der Live-Reader wählt das Profil anhand der EXE-Prüfsumme und prüft, ob dessen Lesezugriffe in das geladene Modul passen. Bei einer unbekannten Prüfsumme bleibt der automatische Spielstandimport verfügbar, sofern das Format noch unterstützt wird.

Für einen neuen Build die alte und neue EXE lokal vergleichen und die drei Speicherpositionen gezielt prüfen. Wenn das Datenlayout weiterhin dem Reader entspricht, einen neuen Profileintrag neben den vorhandenen setzen. Danach den Regressionstest ausführen und im Spiel Bewegung, Drehung, Erkundung, Gebietswechsel und Wiederverbindung prüfen. Hat sich der Aufbau der Daten geändert, muss auch der Reader angepasst werden.

1. Spiel- oder Emulatorversion, Steam-Build-ID und gegebenenfalls EXE-SHA-256 erfassen. Mit dem letzten Eintrag und der Prüfung im betroffenen Reader vergleichen.
2. Einen vorhandenen Spielstand laden. Automatische Erkennung, Bewegung und Drehung ohne Speichern, sichtbare Erkundung und Ebenenwechsel prüfen. Danach das Spiel bei geöffnetem Mapper neu starten.
3. Bei geänderter EXE die neuen Datenstrukturen anhand der Vergleichswerte bestätigen, bevor der Fingerabdruck freigegeben wird. Bei geändertem Spielstandformat den Import separat prüfen. Kartenbibliothek und Darstellung unabhängig vom Reader gegenprüfen.
4. Die bestätigte Version, den Fingerabdruck im Adapter, die geprüften Sprachen und verbleibende Einschränkungen zusammen mit der Änderung in dieser Übersicht und in der README nachtragen.
