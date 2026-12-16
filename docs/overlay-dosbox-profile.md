# Spiel-Overlay: DOSBox-Profile

Die Einstellungen zeigen nur für die erkannte, unterstützte Spielsitzung eine Einrichtungsaktion. Unter **Einstellungen → Spiel-Overlay** nennt der Companion das Spiel und erklärt Sicherung, Neustart über dieselbe Verknüpfung und Wiederherstellung. Es wird nichts ohne Bestätigung geändert. Spielstände, Startdateien und die Windows-Auflösung bleiben erhalten. Bei einer geänderten oder nicht sicher lesbaren Konfiguration bleibt die Aktion gesperrt.

Der Kompromiss ist ein großes **randloses Spielfenster**, kein exklusives Vollbild. Die Größe richtet sich nach dem Monitor des Spiels beim Einrichten. Die ursprüngliche Konfiguration lässt sich für den nächsten Start wiederherstellen, solange die vom Companion gespeicherte Konfiguration nicht extern verändert wurde.

## Companion 1.1.0: Karten-Overlay für alle 16 Spiele

Der frei belegbare Hotkey öffnet und schließt die Live-Karte im erkannten Spiel. Er wird nur für die geladene Partie im passenden Spielfenster aktiv. Bei DOSBox führt **Einstellungen → Spiel-Overlay** zur Einrichtung für den erkannten Originalstart; die Änderung ist optional, erfordert einen normalen Neustart des Spiels und ist rückgängig zu machen. ScummVM und native Spiele benötigen keine DOSBox-Einrichtung.

| Laufzeit | Positive Live-Nachweise dieser Erweiterung | Noch offen |
| --- | --- | --- |
| ScummVM | Hotkey, Fenstergröße und Fokus-Rückgabe: Eye of the Beholder I und II DE; Might and Magic I Classic und Enhanced EN; Clouds of Xeen EN; Darkside of Xeen EN; World of Xeen DE und EN-CD. Lands of Lore DE-CD zusätzlich mit Spielneustart, Maus-Zoom und Live-Bewegung wiederholt. | Die vollständige Abnahme 5a für jede Ausgabe separat dokumentieren. |
| DOSBox | Might and Magic II (GOG): Originalstart nach Einrichtung, Hotkey auf der Live-Karte in Middlegate, Fokus-Rückgabe und bytegenaue Wiederherstellung. Eye of the Beholder I und II (GOG DOS DE): Hotkey, Fokus-Rückgabe und bytegenaue Wiederherstellung. Eye of the Beholder III (GOG): Hotkey, exakte Spielfläche und Fokus-Rückgabe im Originalspiel. Might and Magic I (GOG DOS EN, Sorpigal): Hotkey, Fokus-Rückgabe und bytegenaue Wiederherstellung. Might and Magic III (GOG, originale DOSBox 0.74-2.1): Hotkey, Fokus-Rückgabe und bytegenaue Wiederherstellung. Schicksalsklinge (Steam DE): Hotkey auf der Thorwal-Live-Karte, exakte Spielfläche, Fokus-Rückgabe und bytegenaue Wiederherstellung. Sternenschweif (Steam DE, Kvirasim): Hotkey über derselben Spielfläche, Fokus-Rückgabe und bytegenaue Wiederherstellung. Schatten über Riva / Shadows over Riva (Steam DE und EN, Hafenstadt): Hotkey über derselben Spielfläche, Fokus-Rückgabe und bytegenaue Wiederherstellung. Lands of Lore (GOG) hat einen separaten Live-Nachweis aus dem vorherigen Testbuild. | Alle elf zusätzlichen Originalstart-Profile live geprüft. World of Xeen (GOG) mit Hotkey, Fokus-Rückgabe, anschließender Spielaktion und bytegenauer Wiederherstellung im aktualisierten Testbuild 225652 bestätigt. Die frühere automatische Schließung bei einer vorübergehend fehlenden Positionsprobe ist behoben. |
| Natives Windows | Legend of Grimrock I: Hotkey im randlosen 4K-Modus, exakte Spielfläche und Fokus-Rückgabe zweimal über Spielneustart hinweg; fünf Spielstands- und Einstellungsdateien unverändert. Legend of Grimrock II: in der Seemannshöhle ebenfalls Hotkey und Fokus-Rückgabe im randlosen 4K-Modus bestätigt; alle 18 Originaldateien bytegleich und mit unverändertem Zeitstempel. Mehrere späte Testslots liefern keine vom Mapper bestätigte Position, weil das Gruppenfeld nicht als erkundet markiert ist. Underkeep (Steam 1.0.7, DE): in der normal gestarteten, bereits geladenen Partie im Umland von Underkeep zeigte Testbuild 225652 die Live-Karte mit Gruppenmarker. Tab öffnete und schloss dreimal exakt auf der randlosen 4K-Spielfläche und gab den Fokus zurück. Sieben geschützte Dateien blieben unverändert; die Partie blieb geöffnet. | Das frühere Hängen am Logo wurde beim erfolgreichen Start nicht reproduziert. Ein weiterer Spielneustart zur Wiederholungsprobe steht aus. |

Automatisierte Adaptertests bestätigen die Zuordnung der unterstützten Originalstarts. Für 11 zusätzliche DOSBox-Profile wurden die Einrichtung und bytegenaue Wiederherstellung an Kopien der installierten Konfigurationen geprüft. Beides ersetzt den Spieltest nicht.

## Historischer Prüfstand: nur Lands of Lore angebunden

| Variante | Stand |
| --- | --- |
| Lands of Lore, GOG-DOSBox | Einzige freigeschaltete Config-Einrichtung. Standard-GOG-Start, Auflösung und Wiederherstellung geprüft; Spiel und Overlay live in 4K. |
| Lands of Lore, ScummVM | Bestehendes Overlay; kein DOSBox-Einrichtungsbutton. |
| Eye of the Beholder I–III, GOG-DOSBox | Lokale Dateien haben separate SDL- und Start-Konfigurationen. Aktiver Spieldetektor, Overlay-Hotkey und Live-Abnahme fehlen für diese Einrichtung. |
| Might & Magic I–III, World of Xeen, Swords of Xeen, GOG-DOSBox | Lokale Dateien haben separate SDL- und Start-Konfigurationen. Aktiver Spieldetektor, Overlay-Hotkey und Live-Abnahme fehlen für diese Einrichtung. |
| Nordlandtrilogie, andere DOSBox-Ausgaben, native Windows-Spiele | Kein Profil aus der ähnlichen Konfiguration eines anderen Spiels ableiten. Variante und Overlay separat prüfen. |

Je Ausgabe vor Freigabe: die **tatsächlich gestartete** Installation und Config-Reihenfolge eindeutig erkennen; Auswahl bei fehlender oder mehrdeutiger Sitzung ausblenden; auf einer Kopie über die normale Verknüpfung starten; Neustart, Anzeige, Maus, Hotkey und Rückkehr ins Spiel prüfen; Rückgängig ausführen und Datei bytegenau vergleichen. Erst danach die Profilaktion sichtbar machen.

## Historische Windows-Abnahme der DOSBox-Konfiguration

Neun installierte GOG-Startprofile wurden auf getrennten Kopien mit denselben Startargumenten geprüft: Lands of Lore, Eye of the Beholder I–III, Might & Magic I–III, World of Xeen (gemeinsamer IV/V-Launcher) und Swords of Xeen. Je Startprofil wurden der Originalstart sowie die erzeugten 1920×1080- und 3840×2160-Konfigurationen gestartet. Die Ausgabegröße und das vorhandene DOSBox-Fenster wurden auf dem 4K-System gemessen. 1920×1080 war dabei ein Auflösungstest, kein zusätzlicher Benutzermodus und kein Live-Test eines zweiten Monitors.

- **9/9:** Rendererstart in allen drei Durchläufen; Wiederherstellung bytegleich. Vollbild war beim Originalstart in allen neun Fällen monitorfüllend. Beide erzeugten Konfigurationen lieferten ein großes gerendertes Fenster.
- **Wichtig:** Das DOSBox-Fenster hatte nach dem CFG-Wechsel zunächst noch einen Rahmen und konnte aus dem sichtbaren Bereich ragen. Nur Lands of Lore wird derzeit vom Companion randlos positioniert. Die Konfigurationsprobe schaltet kein anderes Spiel frei und ersetzt dort weder den Spieldetektor noch den Hotkey- oder Ingame-Test.
- **Getrennte Prüfpunkte:** MM III/World of Xeen sowie Beholder wurden für diese Messung bis zu ihrem normalen Startbildschirm bzw. Launcher geprüft, nicht bis zum Live-Kartenoverlay.
- **Freigaberegel:** Nur randloses Fenster-Vollbild, keine frei skalierbaren Overlay-Fenster. Bei Lands of Lore (GOG) muss zusätzlich die bestätigte Einrichtung für genau diese gestartete Sitzung erkannt sein. Abweichende DOSBox-Startargumente werden nicht eingerichtet.

### Lands of Lore: vollständiger GOG-Praxistest

Der Testbuild wurde über die normale GOG-Argumentfolge in einer isolierten Spielkopie geprüft. Ohne Spiel und beim absichtlich abweichenden Start blieb die Konfigurationsaktion verborgen. Nach Bestätigung waren Sicherung und Neustarthinweis da; am 4K-Hauptmonitor maß die Spielfläche (192, 7, 3456 × 2146). Beim Laden konnte DOSBox den Fensterrahmen wieder einsetzen. Der Companion positioniert das bestätigte Fenster in diesem Fall erneut. Mit dem geladenen Testspiel öffnete Tab das Overlay exakt auf der Spielfläche; beim Schließen ging der Fokus an DOSBox zurück. Wiederherstellung und Originaldatei wurden per SHA-256 geprüft. Keine Veröffentlichung.


## Historische Prüfmatrix vom 16.12.2026

Testbuild `1.0.0-test.20261216.215416`, 4K-Hauptmonitor, isolierte Testprofile und Kopien der Spielstände. Der Spielstart und eine sichtbare Live-Karte sind getrennte Nachweise, keine Overlay-Abnahme.

| Edition / Laufzeit | Verifizierter Stand |
| --- | --- |
| Lands of Lore (GOG/DOSBox) | Konfiguration gesichert und bytegleich zurückgesetzt. Geladener Spielstand, Overlay per Hotkey geöffnet und Fokus beim Schließen an DOSBox zurückgegeben. |
| Lands of Lore (ScummVM 2026.4.0, deutsche CD) | Kopierten Spielstand geladen; Overlay auf der gesamten sichtbaren 4K-Spielfläche geöffnet und Fokus beim Schließen an ScummVM zurückgegeben. |
| Eye of the Beholder I–III, Might & Magic I–III, World of Xeen (GOG/DOSBox) | Originalstart und Auflösungsproben in Spielkopien. Programme der drei Beholder-Teile und von World of Xeen separat über den normalen Launcher gestartet; noch kein Overlay. |
| Nordlandtrilogie (Steam/DOSBox) | Schicksalsklinge, Sternenschweif und Schatten über Riva DE sowie Shadows over Riva EN gestartet; noch kein Overlay. |
| Eye of the Beholder I und II DE; Might & Magic I Classic und Enhanced EN (ScummVM) | Kartenposition aus einer geladenen Partie im Companion gesehen; noch kein Overlay. |
| World of Xeen DE und EN-CD; Clouds und Darkside of Xeen separat EN (ScummVM) | Kartenposition aus einer geladenen Partie im Companion gesehen. Bei der deutschen Ausgabe musste ScummVMs Warnung zur unvollständigen Engine-Unterstützung bestätigt werden; noch kein Overlay. |
| Swords of Xeen (zusätzlicher Kompatibilitätscheck) | Start in DOSBox und ScummVM bestätigt. Gehört nicht zu den unterstützten Xeen-Live-Adaptern des Companion. |

**MM3-Umstellung:** Die unveränderte GOG-Verknüpfung startet jetzt die geprüfte GOG-DOSBox 0.74-2.1 mit den zugehörigen SDL-Bibliotheken statt ECE. Der Start bis zum Gastprogramm `MM3` und die CFG-Rücknahme wurden in einer Kopie geprüft. Die drei ersetzten Dateien liegen zur Rücknahme unter `DOSBOX/Backup-vor-Standard-DOSBox`. Konfiguration, Startverknüpfung und geprüfte Spielstände blieben unverändert.

Für neue Freigaben gilt die vollständige [Overlay-Abnahme 5a](Mapper-Checkliste-pro-Spiel.md#5a-overlay-abnahme-pflicht-für-alle-spiele), einschließlich direkter Spielaktion nach dem Schließen und Wiederholung nach Neustart. Diese Matrix belegt nur die jeweils ausdrücklich genannten Schritte. Der Companion-Testbuild und die öffentliche Version wurden in diesem Durchlauf nicht ersetzt.


### Nachtest: Bedienung und Rückkehr ins Spiel

- **Lands of Lore, ScummVM 2026.4.0, deutsche CD:** Zwei vollständige Starts von Spiel und Companion im isolierten Profil. Tab öffnete die Karte auf 3840 × 2160, das Mausrad änderte die Kartenansicht, Tab gab den Fokus zurück. Danach bewegte die Pfeiltaste die Gruppe; erneutes Öffnen zeigte in beiden Durchläufen den Wechsel von Feld 651 auf 650 in Gebiet 27. Die kopierten Ausgangsspielstände blieben unverändert.
- **Lands of Lore, GOG/DOSBox 0.74G:** Opt-in, Sicherung und Wiederherstellung per SHA-256 bestätigt. Zwei Spielstarts über dieselbe GOG-Argumentfolge bei weiterlaufendem Companion. Overlay 3456 × 2146 exakt auf der Spielfläche, Zoom per Mausrad, Fokus per Tab zurück. Pfeil hoch bewegte die Gruppe in beiden Durchläufen von Feld 557 auf 525 in Gebiet 1. Ursprüngliche Startkonfiguration wiederhergestellt.
- **Eye of the Beholder I, ScummVM 2026.4.0, DE:** Kontrolltest im Vollbild mit geladener Partie. Companion zeigte Ebene 2, Feld 21/20. Tab öffnete kein Companion-Overlay und nahm dem Spiel nicht den Fokus. Das bestätigt nur das erwartete Verhalten einer Edition ohne Overlay-Anbindung.


## Historischer Overlay-Status im Build 215416

Build `1.0.0-test.20261216.215416`. **Live** = die Karte öffnet im randlosen Spielfenster, ist bedienbar und gibt den Fokus zurück. **Blockiert** = im Build nicht ans Overlay angeschlossen; ein Emulatorstart oder eine separat sichtbare Live-Karte ersetzt die Freigabe nicht. **Außerhalb 5a** = native Windows-Ausgabe, nicht DOSBox/ScummVM. Bestehende 7/7-Basisabnahmen werden dadurch nicht verändert.

| Spiel | DOSBox | ScummVM | Ergebnis für 5a |
| --- | --- | --- | --- |
| Lands of Lore | GOG: Overlay geöffnet, Zoom, Fokus, Bewegung und erneuter Spielstart | Deutsche CD: gleicher Ablauf nach Neustart | Live in beiden Emulatoren |
| Eye of the Beholder I | GOG-Start | DE: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| Eye of the Beholder II | GOG-Start | DE: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| Eye of the Beholder III | GOG-Start | Nicht unterstützt | Blockiert |
| Might & Magic I | GOG-Start | Classic und Enhanced EN: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| Might & Magic II | GOG-Start | Nicht unterstützt | Blockiert |
| Might & Magic III | GOG-Start mit DOSBox 0.74-2.1 | Nicht unterstützt | Blockiert |
| Clouds of Xeen | Teil des gemeinsamen GOG-IV/V-Starts; keine separate DOS-Abnahme | Einzelspiel EN: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| Darkside of Xeen | Teil des gemeinsamen GOG-IV/V-Starts; keine separate DOS-Abnahme | Einzelspiel EN: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| World of Xeen | Gemeinsamer GOG-IV/V-Start | DE und EN-CD: Live-Karte, Tab löst kein Overlay aus | Blockiert |
| Schicksalsklinge | Steam DE | Nicht unterstützt | Blockiert |
| Sternenschweif | Steam DE | Nicht unterstützt | Blockiert |
| Schatten über Riva | Steam DE und EN | Nicht unterstützt | Blockiert |
| Legend of Grimrock I | Native Windows-Ausgabe | – | Außerhalb 5a |
| Legend of Grimrock II | Native Windows-Ausgabe | – | Außerhalb 5a |
| Underkeep | Native Windows-Ausgabe | – | Außerhalb 5a |

Die elf DOSBox-Gegenproben liefen im normalen Startmodus bis zum Gastprogramm bzw. dessen Startbildschirm. Tab öffnete kein Overlay; der Spielfokus blieb erhalten. Diese Checks sind keine randlose Overlay-Abnahme. In den acht ScummVM-Kontrollfällen mit fehlender Anbindung blieb der Fokus beim Spiel. Die Registrierung des Hotkeys setzt im aktuellen Companion eine erkannte Lands-of-Lore-Sitzung voraus. Für die anderen Titel kann die vorhandene Karte weiterhin parallel genutzt werden. Die Windows-Spiele brauchen eine separate Entscheidung zum Overlay-Umfang. Swords of Xeen gehört nicht zu den 16 unterstützten Einträgen.
