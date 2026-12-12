# Might and Magic I–V: Cloud-Vorarbeit und Windows-Abnahme

Stand 6. Dezember 2026. Nur vorhandene Mapper-Ziele; keine zusätzliche DOSBox-Variante und keine Spielinstallation in die Cloud kopiert. „Cloud bestanden“ bedeutet Quell-/Referenztest oder Build, nie Emulator- oder Spielabnahme.

| Spiel | Cloud-Vorarbeit / belegter Ausgangspunkt | Als eigener Live-Fall offen |
| --- | --- | --- |
| **I – Secret of the Inner Sanctum** | `BookOneChecks`: Kartenstruktur und Positions-/Richtungsdecoder. Vorhandene Türen nicht mit Hebeln oder einseitigen Durchgängen gleichsetzen. | GOG-DOSBox: Erkundung vor/nach Laden, gleiche Koordinate in zwei Spielständen, Türen in beiden Zuständen, Hebel/Einweg nur bei sichtbarer Gegenprobe. DE-Ausgabe nicht als unterstützt voraussetzen. |
| **II – Gates to Another World** | `GatesChecks`: Position, Kartenstruktur und kontrollierter Rücklauf. Stadt-/Schlossmarker nicht aus MM III ableiten. | GOG-DOSBox: ältere Speicherung laden, anschließend neueren Stand laden. Stadt und Schloss exemplarisch prüfen; fehlen Marker schon im Originalsignal, offen dokumentieren. |
| **III – Isles of Terra** | Kartenbuch-Legende unterscheidet Einwegpassage (2), Fallgitter (6), aufbrechbare Wand (7). Mapper zeigt sie positions- und richtungsgebunden getrennt von normalen Türen, auch bei zusammengesetzter Oberwelt. DE/EN-Legende kennzeichnet Kartenbuchdaten. | GOG-DOSBox DE/EN nach vorhandener Edition: Referenz gegen Schloss Weißschild, Verlies und Oberwelt prüfen. Im Live-Modus Bewegung/Erkundung und Kartenwechsel separat nachstellen; keine Gitteröffnung oder Zerstörung als erkannt abhaken, solange der Adapter keinen belegten Zustand liefert. |
| **IV – Clouds of Xeen** | Kartenbuchsymbole wie MM III; `XeenDosChecks` prüft Sektoren, Quadranten, Tagesseite/IDs und Rücklauf mit/ohne Spiel-Automap. | GOG-DOSBox und vorhandenes ScummVM-Profil: Vertigo-Tür, Stadt→Oberwelt und ältere/neue Speicherung prüfen. Spieledition und Sprache protokollieren. |
| **V – Darkside of Xeen** | Über denselben Adapter, aber eigene Weltseite und Karten-IDs; Referenzsymbole und Richtung als Kartenbuchdaten behandelt. | GOG-DOSBox und vorhandenes ScummVM-Profil: Darkside-Dungeon separat laden, Karten- und Notiztrennung beim Rücklauf; EN CD live nachprüfen, keine Ersatzannahme aus Cloudside. |
| **World of Xeen (IV+V)** | `XeenDosChecks` prüft getrennte IDs und die GOG-CD-Modusbits; [bisherige DOSBox-Abnahme](Xeen-DOSBox-Abnahme.md) unterscheidet die getesteten Varianten. | GOGs mitgelieferte Original-DOSBox und vorhandenes ScummVM-Profil getrennt starten; Wechsel zwischen Cloudside/Darkside, Blickrichtung und zweite Bibliothek prüfen. Danach im selben Prozess einen älteren Spielstand laden. |

### Trennung von Kartenbuch und Spielstand

Referenz-Einträge sitzen auf der Kartenkante, nicht auf einem generischen Pfeil in der Feldmitte. Die Gegenfaces eines Fallgitters bzw. einer aufbrechbaren Wand ergeben ein einziges Kantenzeichen; eine Einwegpassage bleibt richtungsgebunden. Normale Türen behalten ihren vorhandenen Codepfad. Eine im Live-Mapper zugeordnete Referenz liefert nicht automatisch diese Sonderzeichen oder einen Zustand. Die Originaldaten werden nicht geschrieben.

Offline nachstellbar:

```text
dotnet run --project tests/MmReferenceChecks -c Release
dotnet run --project tests/AdapterChecks -c Release -- xeen-dos
```

Der erste Test läuft in der Cloud und prüft die eingecheckten Kartenbuchdaten und ihre Geometrie, ohne ein Spiel anzufassen. Der zweite deckt zusätzlich den echten WPF-Import ab, benötigt Windows und läuft erst dort; ein Cloud-Cross-Build prüft nur die Kompilierung.

### Ablauf je Live-Sitzung

1. Kopiertes Testprofil und getrennte Spielstandkopien nutzen. Aufgezeichnet werden genauer Mapper-Build, Launcher, Spielversion, Sprache, Spielstand und Kartenausschnitt.
2. Start ohne Spiel und aktuelle Karten-/Spielkennung prüfen, dann mindestens einen echten Übergang gehen. Auf anderer Karte abweichende Testnotiz anlegen, ältere und darauf neuere Speicherung laden. Bibliothek, Masken und Notiz getrennt protokollieren.
3. Je Spiel relevanten Symbolzustand im Spiel auslösen und im Mapper dagegenhalten; zuerst in Klassik, dann in einem detailreichen Preset. Spielinterne Automap, Inventar und Bedienmenüs nicht nachbauen. Hilfe, Karte und gegebenenfalls Nachschlagewerke nur ankreuzen, wenn Quelle, Edition, Text/Icons und Mehrwert belegt sind.
4. Nicht geladene Varianten, nur statische Referenzdaten und fehlende native Signale ausdrücklich getrennt lassen. Keine Aussage über die vollständige Spielabnahme vor den lokalen Nachweisen.
