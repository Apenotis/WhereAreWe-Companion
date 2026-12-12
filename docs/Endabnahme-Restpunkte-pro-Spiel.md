# 1.0: Restpunkte für die private Sichtung

Stand 12. Dezember 2026. Abgleich der 16 Einzelabnahmen mit dem Quellstand der privaten Windows-Testversion 1, plus Hintergrundprüfungen. Keine neue Gesamtfreigabe. Frühere Zwischenstände in den Einzelprotokollen (beispielsweise 3/7 oder 6/7) sind Verlauf, keine wiedereröffneten Prüfpunkte.

**Aufteilung:** Apenotis startet mit Lands of Lore. MM I und II prüft Minerva; Apenotis muss diese beiden Spiele nicht selbst bedienen. Während seiner Sichtung nur Tests ohne Eingriff in die laufenden Spiele und ohne Änderung an seiner Testinstallation. Keine neue ZIP aus dieser Sichtung.

## Was heute im Hintergrund bestanden hat

- MM I auf dem .NET-10-Quellstand des Sichtungsbuilds: Decoder, zweisprachiger Lösungsweg, Stufenhinweise, Suchfelder, Notizen und Kartenbibliothek in isolierten Testprofilen. 109 öffentliche Kartenobjekte in 41 Gebieten gegen die lokale Originalausgabe geprüft. 4K-Render bei 100 % und 150 %: Zoom, einfache Türanimation, Schilder und Nebel.
- MM II: 255 Gegenstände aus dem Original und 96 Zauber; zweisprachige Hinweisstufen, Kartenmarkierungen und Archivtrennung geprüft. Das zeitgesteuerte Spielende war in der früheren Originalabnahme live bestätigt; heute nicht erneut gespielt.
- Kein neuer Fehler in diesen vier Prüfläufen. Restpunkte unten sind entweder echte Abweichungen zur gemeinsamen Prüfvorgabe oder gezielte Sichtproben, keine Behauptungen über einen wieder aufgetretenen Fehler.

## Sichtprobe pro Eintrag

| Eintrag | Noch sinnvoller konkreter Check | Wer / Umfang |
| --- | --- | --- |
| Lands of Lore | Im selben Testprofil Notiz in Slot A speichern, Slot B laden und zurück. Zusätzlich Kaltstart mit bereits geladenem DOSBox-Spiel oder ScummVM-Slots mit identischer Spielzeit. | Apenotis: Alltagseindruck, Karte und Hilfe. Minerva: Sonderfälle später separat nachstellen. |
| Eye of the Beholder I | Druckplatte und betroffene Tür: Ping am genannten Ziel, ein Türsymbol in Nah- und Fernansicht, keine Anzeigen hinter dem Nebel. | Stichprobe für die Endabnahme; frühere Originalnachweise vorhanden. |
| Eye of the Beholder II | Spinnennetz in geöffnetem und blockiertem Gang vergleichen, damit ein alter Skriptmarker kein Netz vortäuscht. Danach prüfen, dass die Legende nur aktuelle Einträge anzeigt. | Der genaue Netzfall ist automatisiert belegt; native Sichtprobe ergänzen. |
| Eye of the Beholder III | Dreistellungshebel im Kriegergrab: neutrale Mitte muss anders behandelt werden als oben/unten, ohne erfundenen Zustand. | Nativ bereits beobachtet, kurze Regression im Sichtungsbuild. |
| Might & Magic I | Sorpigal → Höhle → zurück; bei einer bekannten Queststelle letzte Hinweisstufe öffnen und erst dann „Auf Karte zeigen“. | Minerva. Konkrete Abweichung: expliziter Stufe-3-Ping darf in MM I einen Punkt im Nebel zeigen, ohne ihn zu öffnen. Die aktuelle Endabnahmevorgabe sieht keine Spoiler-Markierung im Nebel vor. Vereinheitlichung auf „erst entdeckt“ prüfen, nicht stillschweigend den Nutzerbuild ändern. |
| Might & Magic II | Middlegate: Tür aus beiden Richtungen und ein Gasthaus-Wechsel mit Spielstandnotiz. Das variable Schlussrätsel bleibt Text-Hilfe ohne Karten-Ping. | Minerva, Original-GOG-DOSBox. Automatisierter Nachtest bestanden. |
| Might & Magic III | Terra-Symbole priorisiert sichten: Fallgitter, aufbrechbare Wand und Stadtschilder in Deutsch/Englisch; keine ungeprüften Tür-/Wandvarianten dazuerfinden. | Bereits vorgemerkter Symbol-Feinschliff. Optionale Kristallkiste nicht als Freigabehindernis behandeln. |
| Clouds of Xeen | Englischen Einzelstart in Vertigo prüfen: eigener Titel, eigene Kartenbibliothek, kein Darkside-Eintrag. | Besonders nützlich nach einem World-of-Xeen-Start. |
| Darkside of Xeen | Englischen Einzelstart in Castleview prüfen: eigener Titel, eigene Bibliothek und direkter Zauberhinweis beim Gildenkauf. | Die deutsche Einzeldetektion ist nicht Teil dieser Abnahme. |
| World of Xeen | Zwischen beiden Welten wechseln; Hinweise in der richtigen Welt belassen. Gilden-Kaufhilfe DE/EN prüfen. | Hauptweg und gemeinsames Finale bestätigt. Karten-Pings für Xeen nicht als vorhanden ausgeben; Nebenquests nur teilweise abgedeckt. |
| Schicksalsklinge | Thorwal-Stadtplan mit klassischer Ansicht vergleichen, dann Alte Zwingfeste: keine Stadtfärbung im Dungeon, keine Dungeon-Mauern in Thorwals Straßen. | Visueller Vergleich; Thorwal nicht ungeprüft auf andere Städte übertragen. |
| Sternenschweif | Ingerimms Schmiede: Doppelschloss nur an der belegten Tür, lesbar in Übersicht und Nahansicht. | Frühere Native Probe vorhanden; Sandstein-Ecken als getrennten Gestaltungspunkt sichten. |
| Schatten über Riva | In Gruft oder Kanal Originalgrafik ↔ klare Companion-Karte umschalten; Gänge, Türen, Treppen und Gruppenposition sollen dabei gleich bleiben. | Stadtansicht soll von der Dungeon-Umschaltung unberührt bleiben. |
| Legend of Grimrock I | Fackelhinweis auf Ebene 3 muss auf den Halter am Mittelpfeiler zeigen, nicht auf die Ausgangstür; vorher keinen Spoiler anzeigen. | Gezielte Sichtprobe, schon im Original bestätigt. |
| Legend of Grimrock II | Zugketten-Ping und Legende in der Höhle: Kette statt Tür markieren; Treppe, Inschrift und Zugkette sollen visuell gleichwertig lesbar sein. | Reguläres und geheimes Ende belegt; frühere Essenzschritte wurden im Geheimtest teilweise vorbereitet. |
| Underkeep | Turm/Dorf-Spielstandwechsel: wenn zwei Slots zur beobachteten Position und Erkundung passen, keine fremden Notizen anzeigen. Türstand nur nach erkanntem Speichern zusagen. | Die zwei Hauptzweige sind bestätigt. Weitere Epilogvarianten sind kein neuer Release-Blocker. |

## Für die gemeinsame Freigabesichtung

1. MM I/II im nächsten freien Live-Block, ohne Apenotis' Sitzung zu übernehmen. Erst danach den neuen Build als „live nachgetestet“ bezeichnen.
2. Spoiler- und Zielregeln vergleichen: Textstufen, expliziter Klick, benanntes Objekt, kein fremder Ort. MM-I-Sonderfall zuerst; in Xeen lieber keinen Pin als einen unbewiesenen Ersatz.
3. Rückmeldungen aus Lands of Lore sammeln und von belegten Grenzen unterscheiden. Keine Veröffentlichung und kein Austausch des laufenden Testbuilds ohne Abstimmung.
