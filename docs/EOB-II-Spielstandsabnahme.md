# Darkmoon: Spielstandsprüfung für die 1.0-Abnahme

GOG DE/EN, native GOG-DOSBox und ScummVM 2026.4.0. Testdateien ausschließlich als isolierte Kopien. Die Originaldateien und das laufende Benutzerprofil blieben unangetastet.

| Fall | Nachweis | Grenze |
| --- | --- | --- |
| GOG-DOSBox: zwei unterschiedliche Notizstände, echte Menüs | Die bereits protokollierten Läufe belegen A und B in beiden Sprachen. Die passenden originalen Slot-/LEVELS.TMP-Kopien zusätzlich auf diesem Entwicklungsstand über den echten Windows-Dateiwächter und WPF nachgespielt. | Der neue Dateiwächter-Test ist kein weiterer Lauf im Spielmenü. |
| ScummVM DE/EN: echter Kartenwechsel beim Laden | Bestehender durchgehender Live-Test: 6/917 → 4/171 → 6/917 in beiden Sprachen, jeweils nur die geladene Ebene aktiv; der EN-Lauf enthält zusätzlich einen echten Fall mit höherer statt zurückgesetzter Spielzeit. | Die vorhandenen Kartenwechsel belegen nicht gleichzeitig die Notizauswahl. |
| ScummVM DE/EN: native Spielstandkopien und Notizen | Originalkopien mit absichtlich identischen Bytes in zwei Slot-Dateien; Dateiidentitäten und Notizen bleiben nach Mapper-Neustart getrennt. Falsche Position abgewiesen, unbekannter Slot erhält Live-Karte ohne geerbte Notiz. Beide Sprachen erstmals in derselben WPF-Testkette belegt. | Die Testkette verwendet für diese Notizfälle kontrollierte Positionszustände und ruft die normale Wiederherstellung auf. |
| ScummVM DE/EN: vier isolierte native Starts | Pro Sprache Slot 0 / 4 aus Originalkopien gestartet; nativer Ladepuls abgeschlossen, erwartete Positionen 4/171 bzw. 6/917 vom unveränderten Adapter gelesen. | Kaltstarts, keine Menüladevorgänge. |
| ScummVM: abschließender gemeinsamer Menülauf | EN manuelle Wiederherstellung A/B mit laufendem Spiel und echten Slots vorliegend. Für die strengere Regel vollständige DE/EN-Folge aus dem Originalmenü bis zur Mapper-Dateiauswahl separat protokollieren; DE auch ohne sinkende Spielzeit. | Die derzeitige ScummVM-Schnittstelle bestätigt das Laden, aber nicht die exakte Slot-Datei. Deshalb keine automatische Notizzuordnung behaupten. |

Für den verbleibenden Test: Originale nur kopieren; ein Mapper-Testprofil je Sprache. Auf Slot A in der reduzierten Karte eine Notiz setzen und Mapper-Zuordnung speichern. Nach Bewegung für Slot B andere Notiz und Kartenstand sichern. A → B → A über das Ingame-Menü laden und jeweils dieselbe Datei im Mapper auswählen. Karte, Bibliothek und Notiz überprüfen; zwischendurch falsche oder unbekannte Kopie getrennt prüfen. Nennt das Spiel den konkreten Slot nicht, bleibt die manuelle Wahl die sichere Variante und wird im Ergebnis ausdrücklich benannt.

## Abschlussnachweis vom 7. Dezember 2026

Isolierte ScummVM-2026.4.0-Instanzen mit GOG DE und EN auf separaten Windows-Testdesktops; Ausgangsspielsicherungen und laufendes Benutzerprofil unverändert. Zwei neue Testslots (6 und 7) je Sprache tatsächlich über das ScummVM-Spielmenü gespeichert. Beide beginnen auf Ebene 4/Kachel 171 mit Blick nach Süden. Zwischen A und B auf 203 gelaufen und zurück: A enthält ein erkundetes Feld, B zwei. Im Mapper-Testprofil erhielt jeder Slot seinen eigenen Notiztext und Marker.

- **Deutsch:** Im selben laufenden Spiel A, B und A über die Ladeoberfläche gewählt. Der Adapter meldete echtes Laden trotz identischer Ausgangs- und Zielposition. Der isolierte Mapper stellte A mit Feld 171 und der Notiz QA-A, B mit 171/203 und QA-B und erneut A mit seiner eigenen Notiz und nur 171 wieder her. Beim Wechsel zu B verlief die gelesene Spielzeit im beobachteten Übergang von 12 auf 13 Sekunden: Das native Ladesignal wurde auch ohne sinkende Spielzeit verarbeitet.
- **Englisch:** Die Folge im selben laufenden Spiel und derselben abschließenden WPF-Testinstanz wiederholt: Nach A/B/A stimmten jeweils Bibliothek (nur Ebene 4), Kartenmaske und zugehörige Notiz. Zwischen native bestätigtem Laden und Wiederherstellung war keine alte Slot-Notiz aktiv. Separater früherer EN-Lauf enthält auch den nicht sinkenden Zeitfall.
- Die Teststeuerung wählte den Namen der tatsächlich im Spiel geladenen Datei und benutzte die reguläre Identitätsprüfung und Wiederherstellung. **Der Windows-Dateidialog selbst wurde nicht automatisiert angeklickt.** ScummVM führt zur Karte selbst zurück, zur exakten Notizsicherung wählt man die passende Datei im Mapper. Keine automatische Slot-Erkennung behauptet. Falsche Position und fehlende bzw. gleich positionierte getrennte Sicherungen zusätzlich mit kopierten Originalslots geprüft.

Beobachtete Wiederherstellung, gekürzt:

    DE  6  QA-A  171
    DE  7  QA-B  171,203
    DE  6  QA-A  171
    EN  6  QA-A  171
    EN  7  QA-B  171,203
    EN  6  QA-A  171
