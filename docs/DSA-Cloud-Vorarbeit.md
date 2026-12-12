# Nordlandtrilogie: Cloud-Vorarbeit und Windows-Abnahme

Geltungsbereich: die bereits angebundenen Steam-Classic-DOSBox-Ausgaben. Deutsch/Englisch pro Edition getrennt belegen; ScummVM, native Neuauflagen und weitere DOSBox-Builds nicht stillschweigend freigeben. Die Entwicklung verwendet nur Mapper-Quellcode und synthetische Adapterdaten. Original-DAT/ALF/PDF/Spielstände bleiben in der lokalen Installation. Keine Änderung der 1.0-Freigabe.

## Arbeit nach Karten- und Spiel-Checkliste

| Spiel | Was der Code bereits anbietet | Cloud-Vorarbeit | Was Windows bestätigen muss |
| --- | --- | --- | --- |
| Schicksalsklinge / Blade of Destiny | Karten mit aufgedeckten Feldern; sichtbare Türen, Schlüsselstellen, Truhen, Treppen, Fallgruben und einzelne echte Hebelzustände. Bilinguale Zauberhilfe, Kapitelhilfe und editionsabhängige Passworthilfe. | Das Kartenbanner und die Bibliothek folgen jetzt der App-Sprache, unabhängig von der Sprache der Kartenhinweise. Ein gemeinsamer DE/EN-Regressionstest prüft Oberfläche plus Suchsynonym für alle drei Titel. | DE/EN jeweils frisches Profil, im Spiel nachladen und zwischen zwei Gebieten wechseln. Bibliothek und Notizen zum selben und zu einem älteren Spielstand kontrollieren. In der Spinnenhöhle einen Hebel wirklich betätigen; zweite Stellung, Legende und Anzeige ohne Animation prüfen. Ungeprüfte Hebel nicht als animiert ausgeben. |
| Sternenschweif / Star Trail | Native Karten-/Sichtdaten und Kompass; ausgewählte Orte in Kvirasim; Ingerimms Schmiede mit sieben geprüften Türpositionen, Schloss und sechs bekannten Truhen; bilinguale Zauber- und Kapitelhilfe. | Dieselbe Titelkorrektur. Neuer synthetischer Schmiedetest trennt Zustandswechsel, Rückkehr zum geschlossenen Zustand und verdeckte Felder. | In der Schmiede Öffnen/Schließen erst im Spiel auslösen, nicht nur einen bereits geöffneten Zustand ansehen. Prüfen, ob ein früherer Spielstand dessen Zustände und das Kartenbild zurücksetzt. Andere Dungeons zunächst inventarisieren, keine Schmiedesymbole aufgrund gleicher Bytes übertragen. |
| Schatten über Riva / Shadows over Riva | Stadtübersicht, Krypta-Türen, ausgewählte Kanalsymbole und Stadtorientierung. Spielabhängige Kapitelhilfe; englische Komplettlösung hängt vom lokalen Übersetzungscache ab. | Riva-Titel erhalten in der Bibliothek keinen fälschlichen Xeen-Präfix mehr. Die Sprache folgt der App auch bei unveränderter Live-Karte. | DE/EN mit Riva-Stadt, Krypta und Kanal prüfen. NATIVEN Nebel, Symbolzustand und tatsächlichen Nutzungsort zusammen zeigen. Der bekannte KA3-Fallgitter-Nachweis mit gezielt eingesetzter Sichtmaske zählt nicht als Nachweis, dass Symbol und Betätigung gleichzeitig im Spiel sichtbar sind. Stadt-/Krypta-Kartenbilder mit normaler Größe und 4K prüfen; Riva-Bildkarten haben keine normale Kachelanimation. |

### Ingame-Abgrenzung und Hilfe

- Kein zweites Menü für Aktionen im Spiel (Zaubern, Ausrüsten, Speichern). Zauberhilfe ist ein Nachschlagewerk, kein behauptetes Live-Zauberbuch oder Inventar. Gegenstandsdaten, eigene Original-Icons, Kapitelabdeckung und optionale Übersetzungen nur mit belegbarer Quelle und Freigabe aufnehmen; sonst Text oder klar gekennzeichnete Lücke.
- Geheimgänge nicht aus verdeckten Daten preisgeben. Die vorhandene manuelle Schicksalsklinge-Spoileroption gesondert testen: Standard aus, keine Auswirkung auf Geometrie, keine Anzeige in unerforschten Feldern. Ein undeutlicher oder widersprüchlicher Zustand gilt nicht als abgeschlossene Rätselstufe.
- Riva-Originaltexte werden lokal geladen; die englische Komplettlösung ist ohne den passenden Cache nicht vollständig. Siehe [Riva-Walkthrough-Languages.md](Riva-Walkthrough-Languages.md).

### Reproduzierbare Abend-Blöcke

Nur Kopien der Spielstände nutzen, je Sprache Testprofil und Laufzeit protokollieren. Vor jedem Teststart ohne geladene Partie prüfen, dass keine fremden Karten oder Optionen erscheinen. Danach erst laden und auf ein stabiles Bild warten. Im Abschlusslauf zwischen den Titeln wechseln und die neu gestartete Partie mit und ohne 4K/aufwendigem Kartenstil prüfen. Für jeden Lauf die positiven und negativen Beobachtungen getrennt protokollieren.

1. **Schicksalsklinge:** `schick-check`, `schick-help`, `schick-options`; danach `schick-live` bzw. `blade-live <Gebiet>`. Thorwal und Alte Zwingfeste als unterschiedliche Karten, Spinnenhöhle für Hebel. Frischer Start, älterer Spielstand im gleichen Gebiet, anderer Kartenbereich, erneut der spätere Stand.
2. **Sternenschweif:** `star-check`, `star-help`, `star-guide`; danach `star-live` und `star-forge-live`. Kvirasim und Schmiede; geschlossene Tür mit Schlüsselstelle bzw. offene Tür; anschließend Stand mit wieder geschlossener Tür laden. Zwei gleich aussehende Speicherstände nicht ohne Beleg automatisch zuordnen.
3. **Riva:** `riva-help`, `riva-sewer-assets <lokale RIVA.ALF>`, `riva-edition-assets <englische RIVA.ALF> <deutsche RIVA.ALF>`; danach `riva-area-live 0`, `riva-area-live 2` oder `riva-area-live 3`, und `riva-area-live 14`. Pro Gebiet Notiz und Neustart kontrollieren; Tür/Gitter und Nebel getrennt protokollieren. Archiv- und Passwortdateien bleiben lokal.

Die Prüfnamen sind Argumente für `dotnet run --project tests/AdapterChecks -- <Prüfname>` auf Windows. Ein erfolgreicher Cloud-Build und synthetische Snapshots ersetzen keinen Live-Nachweis.
