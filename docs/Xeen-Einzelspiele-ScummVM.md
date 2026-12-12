# Clouds und Darkside: native Einzelstarts

Stand: 11. Dezember 2026. **Je 7/7** für die englischen DOS-Einzelausgaben unter ScummVM 2026.4.0 (Windows x64). World of Xeen bleibt separat bei 7/7. Kein öffentlicher Testbuild oder Release.

Die beiden englischen Diskettenarchive liegen im vorhandenen GOG-Paket unter `__support/save`. Für die Einzeltests wurden sie in getrennte Verzeichnisse kopiert, jeweils ohne das Archiv der anderen Welt, mit getrennter Konfiguration und getrenntem Save-Ordner. Die exakten Treffer der [ScummVM-Erkennung](https://github.com/scummvm/scummvm/blob/v2026.4.0/engines/mm/detection_tables.h) sind:

| Einzelausgabe | Archiv | Bytes | MD5 der ersten 5.000 Bytes |
|---|---|---:|---|
| [Clouds](https://www.scummvm.org/compatibility/2026.4.0/mm:cloudsofxeen/) | XEEN.CC | 13.435.646 | 0cffbab533d9afe140e69ec93096f43e |
| [Darkside](https://www.scummvm.org/compatibility/2026.4.0/mm:darksideofxeen/) | DARK.CC | 11.217.676 | df194483ecea6abc0511637d712ced7c |

Die deutsche Einzeldetektion ist als instabil gekennzeichnet und wurde nicht als unterstützte Variante aktiviert. Die Original-GOG-DOSBox-Starts bleiben unter World of Xeen. Keine Spieldaten ins Repository kopiert.

| Kategorie | Stand | Nachweis oder Rest |
|---|---|---|
| Abgrenzung | Bestanden | Eigene Fenstertitel und getrennte Archive von Clouds, Darkside und World; kein Weltenwechsel-Reiter im Einzelstart. Native Spielfunktionen bleiben im Spiel. |
| Live-Karte und Bibliothek | Bestanden | Echtes Vertigo (28) und Schlossblick (285); Bewegung und korrekte Bibliothek in beiden. Auch die Referenzvorschau enthält keine Karten der anderen Kampagne. |
| Spielstände, Erkundung und Notizen | Bestanden | Je zwei native Slots (3 und 6) in getrennten Testprofilen gespeichert und A → B → A → B geladen. Eigene Companion-Notizen und Marker folgen dem Slot; beim Wechsel zu einem ungebundenen Slot werden sie nicht übernommen. Ein nicht eindeutig identifizierbarer Slot wird absichtlich nicht zugeordnet. |
| Symbole, Legende und Animation | Bestanden | Echte Holztür in Vertigo (882/883) und Schlossblick (347/348): Legende, Durchgang und je genau eine Animation; kein fälschlich dauerhaft geöffneter Zustand. Nur diese belegten Kanten erweitert. |
| Lösung und Hinweise | Bestanden | DE/EN, eigene Hauptquest und gestufte Gebietshinweise. Beide Einzelfinale separat im unveränderten ScummVM erreicht: Lord Xeen, Zepter und sechster Spiegel (2.302.900.007); Coraks Seelenbox, Konfrontation mit Sheltem und Darkside-Abspann (50.100.006). Keine Verbund-Ergebnisse übertragen. |
| Zauber und Gegenstände | Bestanden | 76 Zauberwirkungen in DE/EN, englische Namen gegen beide Einzelstarts abgeglichen. Kontext erkennt den bereiten Zauber, die markierte Zeile und den einzelnen bestätigungsbereiten Gildenkauf mit Goldpreis. Vertigo (Deutsch) und Schlossblick (Englisch) im Companion live geprüft: Richtige Hilfe vor dem Wirken oder Kauf, keine Hilfe bei unmarkierter Liste und kein Fokuswechsel. |
| Editionen, Sprache und Praxistest | Bestanden im obigen Umfang | Beide eigenständigen Original-Intros, Start, Bewegung, Laden im Spiel und nach Neustart geprüft. Beide Companion-Sprachen in den echten Einzelpartien; Original-Spieltext Englisch. |

Checks: `xeen-standalone-live`, je ein `xeen-door-live`, `xeen-dos`, `clouds-guide`, `xeen-context`, `xeen-save-fixtures` und `companion-help-theme`.

Für die Finaltests wurden zwei separate Testspielstände vor dem jeweiligen Endkampf vorbereitet. Die Gegner, Skripte und Abspann-Auslöser liefen nativ; es wurden keine Siegflags gesetzt und keine Originalspielstände überschrieben. Zusätzlich geprüft: xeen-scumm-save-live in beiden Editionen.

Zauber-Kontext auf unverändertem ScummVM 2026.4.0: Der Companion liest nur den aktuell sichtbaren Spieldialog und seine Schrift; keine Eingaben, keine Spielstandsänderung durch den Companion, kein Eingriff in ScummVM. Bei unklarer Markierung, geschlossenem Dialog oder inaktivem Spiel wird keine automatische Hilfe angezeigt. Das direkte Nachschlagen bleibt verfügbar. Die QA-Gildenmitgliedschaft wurde in vorbereiteten Testkopien gesetzt; Originalprofile, Archive und Spielstände blieben unverändert.
