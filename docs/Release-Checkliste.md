# Release-Checkliste: neue Companion-Version veröffentlichen

Bei jeder regulären Veröffentlichung diese Liste neu abarbeiten. Hauptzweig, Release, Projektseite, Download und In-App-Update sind **ein Freigabeschritt**. Eine ausdrücklich gewünschte Vorschau ersetzt weder den Hauptdownload noch das In-App-Update.

## 1. Version vorbereiten und prüfen

- [ ] **Stand festlegen:** Versionsnummer im Projekt, in der Programm-/Infoanzeige, im Changelog und in den Paketnamen abgleichen. Nur vorgesehene Quellen, Grafiken und Dokumentation übernehmen. Keine lokalen Profile, Spielstände, Zugangsdaten oder privaten Testdateien veröffentlichen.
- [ ] **Änderungen abnehmen:** Betroffene Spiele, Ausgaben und Funktionen anhand der [Spiel-Checkliste](Mapper-Checkliste-pro-Spiel.md) prüfen. Funktionstest und Release-Test getrennt dokumentieren. Beim Overlay die getesteten Laufzeiten und den unterstützten Fenstermodus nennen.
- [ ] **Ein Build, zwei ZIPs:** Aus demselben geprüften Programmstand das manuelle `WhereAreWe-Companion-vX.Y.Z-Windows-x64.zip` mit Starter und `Programm` sowie das flache `WhereAreWe-Mapper-vX.Y.Z-Windows-x64.zip` für den bestehenden Updater erstellen. Die Laufzeitdateien beider Pakete per SHA-256 vergleichen. Die [Paket-Anleitung](Windows-Paket.md) beschreibt den Aufbau.
- [ ] **Sauberer Start:** Das manuelle ZIP vollständig entpacken und über die oberste Start-EXE in einem frischen Testprofil öffnen. Versionsanzeige, normales Schließen und bei Bedarf den SmartScreen-Hinweis prüfen. Alte Installationen und eigene Spielstände nicht überschreiben.

## 2. Alle betroffenen Angaben auf GitHub abgleichen

| Stelle | Vor der Freigabe prüfen und bei Änderungen aktualisieren |
| --- | --- |
| [Hauptzweig](https://github.com/Apenotis/WhereAreWe-Companion/tree/main) und Release-Tag | Quellcode, Grafiken und Dokumentation sind im richtigen Commit; der neue Tag zeigt auf genau diesen Stand. Versionsnummer und Zuordnung zum Projektkonto stimmen. Keine alten Tags oder Release-Dateien überschreiben. |
| [README und Projektseite](../README.md) | Aktuelle Version, Hauptdownload (dauerhaft über `releases/latest`), Start-/Update-Anleitung, Menü- und Funktionsbeschreibung sowie bei Bedarf Screenshots, Showcase-Verweis und SmartScreen-Hinweis in Deutsch und Englisch abgleichen. Geänderte Credits oder Lizenzhinweise nur mit bestätigtem Stand übernehmen. |
| Entwicklungsstand und Kompatibilität | Betroffene Spielzeilen im Projektmonitor und im README abgleichen. Getestete Edition, Plattform oder Emulator, ggf. Spiel-Build, 7/7-Stand, Overlay-Abnahme, Einschränkungen und Prüfdatum korrekt angeben. Ungeprüfte Ausgaben oder Funktionen nicht als bestätigt markieren. Unveränderte Zeilen nicht pauschal hochzählen. |
| [Changelog](../CHANGELOG.md) und Release-Seite | Dieselbe Version und dasselbe Datum, zweisprachige Änderungen, bekannte Einschränkungen, Installations- und Updateweg. Auslieferungsdateien eindeutig benennen. Alte Versionen bleiben als Archiv erreichbar. |
| Release-Dateien und Updatefreigabe | Haupt-ZIP, Update-ZIP und `SHA256.txt` mit den Prüfsummen **beider endgültigen ZIPs**. Exakte Dateinamen, Größe, GitHub-Status `uploaded` und GitHub-Digest vergleichen. Die `mapper-update-approved.json` muss exakt zur Version und zum `sha256:`-Digest des Update-ZIPs passen. `checklistPassed: true` erst nach erfolgreicher Vorabprüfung setzen; bei einem bewusst rein manuellen Release darf kein Update angeboten werden und der Grund steht in den Notizen. |

## 3. Gemeinsam veröffentlichen und aus Spielersicht prüfen

- [ ] **Vorabtest mit echten öffentlichen ZIPs:** [Version 1.0.0](https://github.com/Apenotis/WhereAreWe-Companion/releases/tag/v1.0.0) ist die älteste unterstützte Ausgangsversion. Zusätzlich die unmittelbar vorherige stabile Version und weitere öffentliche Zwischenversionen mit eigenem Updater- oder Profilformat prüfen. Für jede Ausgangsversion ein getrenntes Testprofil mit Testnotiz, Karteneintrag und abweichender Einstellung anlegen. Prüfen, dass der jeweilige Updater Versionsmetadaten, Archivaufbau und Prüfsumme annimmt.
- [ ] **Entwurf kontrollieren, dann veröffentlichen:** Quellstand und Angaben aus Abschnitt 2 abgleichen. Nach dem Veröffentlichen ohne Anmeldung prüfen: GitHub zeigt die richtige stabile Version als „Latest“, der Hauptlink führt dorthin, beide ZIPs und Prüfsummen sind sichtbar und das Quellarchiv verweist auf den richtigen Tag.
- [ ] **Pflicht: Direktupdate ab 1.0.0 wirklich durchlaufen.** Jede zuvor festgelegte Ausgangsversion aus ihrer getrennten Installation starten, **Updates** anklicken und prüfen, dass die neue stabile Version direkt angeboten wird, ohne Zwischenversion oder manuelles ZIP. Angebot und Änderungsnotizen prüfen, herunterladen, installieren und neu starten. Neue Versionsnummer, erhaltene Testnotiz, Karte und Einstellung kontrollieren. Danach erneut über den bisherigen Starter öffnen und prüfen, dass kein neueres Update mehr angeboten wird.
- [ ] **Erst dann als vollständig melden:** Link zum Release, veröffentlichte Version und Ergebnis pro getesteter Ausgangsversion festhalten. Wenn ein Schritt hängt oder nicht überprüft werden kann, genau diesen Punkt offenlassen. Bei „kein Update verfügbar“ zuerst „Latest“, Assetnamen, Digest und Freigabe prüfen, statt neue ZIPs zu veröffentlichen.
