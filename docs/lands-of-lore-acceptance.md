# Lands of Lore: Abnahme des Kartenstands

Geprüfter Umfang: Lands of Lore 1 (GOG-CD), mitgelieferte DOSBox 0.74G und verifizierte ScummVM-Version 2026.4.0 unter Windows x64. Getestet mit separaten Kopien und dem WPF-Live-Updatepfad; der Spielstand des Benutzers blieb unangetastet.

| Lauf | Beobachtung |
| --- | --- |
| ScummVM, Schloss Cimmeria → Spielstart, gleicher Prozess | 26 Bibliothekskarten vor dem Laden, danach nur Startbereich 1 mit einer Kachel. |
| ScummVM, Spielstart → Drarakel, gleicher Prozess | Der Zielbereich wurde geladen und angezeigt. |
| ScummVM, Spielstart, laufen und denselben Slot laden | Vier aufgezeichnete Startkacheln wurden wieder auf eine reduziert; getestet ohne native Automap-Markierungen. |
| GOG-DOSBox, Bergwerk → Spielstart, gleicher Prozess | Vor der Korrektur blieb Bereich 13 bei zwei identischen Slotdateien sichtbar. Danach sprang der Mapper direkt von Bereich 13 mit 71 Kacheln zum Startbereich mit einer Kachel, ohne kurz die alte Bergwerksfläche auf Karte 1 anzuzeigen. |
| GOG-DOSBox, Spielstart → Bergwerk, gleicher Prozess | Der geladene Stand stellte 14 Karteneinträge und 71 Kacheln im aktiven Bergwerk wieder her. |

Bytegleiche DOS-Slots belegen dieselbe Originalkarte. Sie sind kein Beleg dafür, welchem Slot zusätzliche lokale Mapper-Besuche zuzuordnen sind; der Mapper übernimmt in diesem Fall nur den Originalstand. Bei mehreren unterschiedlichen, nicht eindeutig auflösbaren Dateien wird kein Slot geraten. Dateien des Spiels werden vom Mapper nicht geändert.

Nicht Teil der Live-Abnahme: jede denkbare Slotfolge, fremde Emulator-Builds oder das vollständige Durchspielen aller optionalen Rätsel. Das Minentor ist automatisiert geprüft; die Bergwerk-Etappen sind in beiden Emulatoren live belegt.
