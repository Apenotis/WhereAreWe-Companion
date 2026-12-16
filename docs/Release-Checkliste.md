# Release-Checkliste: neue Companion-Version veröffentlichen

Diese Liste gilt für jede reguläre Veröffentlichung. Hauptzweig, Versionsnummer, Änderungsnotizen, Windows-Download und In-App-Update gehören zusammen. Bei einer ausdrücklich gewünschten Vorschau bleibt der Hauptdownload unverändert und der Updater wird nicht freigeschaltet.

## Vor dem Upload

- [ ] **Stand festlegen:** Versionsnummer in Projekt und Programm prüfen. Quellcode, Grafiken und Dokumentation im Release-Commit bündeln. Keine lokalen Profile, Spielstände, Zugangsdaten oder privaten Testdateien übernehmen.
- [ ] **Funktionen abnehmen:** Betroffene Spiele und Funktionen anhand der [Spiel-Checkliste](Mapper-Checkliste-pro-Spiel.md) prüfen. Beim Overlay die getesteten Laufzeiten und den unterstützten Fenstermodus festhalten. Testergebnisse und Einschränkungen in den Release-Notizen benennen.
- [ ] **Ein Build, zwei ZIPs:** Aus demselben geprüften Programmstand das manuelle `WhereAreWe-Companion-vX.Y.Z-Windows-x64.zip` mit Starter und `Programm` sowie das flache `WhereAreWe-Mapper-vX.Y.Z-Windows-x64.zip` für den bestehenden Updater erstellen. Die Programmdateien in beiden Archiven per SHA-256 vergleichen. Die [Paket-Anleitung](Windows-Paket.md) beschreibt den Aufbau.
- [ ] **Paket starten:** Das manuelle ZIP vollständig entpacken und über die oberste Start-EXE in einem frischen Testprofil öffnen. Versionsanzeige, normales Schließen und bei Bedarf den SmartScreen-Hinweis prüfen. Alte Downloads und Spielstände nicht überschreiben.
- [ ] **Updater vorab prüfen:** Das vorherige öffentliche ZIP verwenden, nicht nur den neuen Quellcode. In einer getrennten Testumgebung prüfen, dass der alte Updater die Versionsmetadaten, den flachen Archivaufbau und die Prüfsumme annimmt. Profil und Karten vor und nach dem Test vergleichen.

## Auf GitHub veröffentlichen

- [ ] **Quellstand und Release abgleichen:** Hauptzweig und Release-Tag zeigen auf den vorgesehenen Commit. README, Changelog und zweisprachige Release-Notizen nennen die neue Version und den Hauptdownload. Alte Versionslinks bleiben im Archiv.
- [ ] **Dateien im Entwurf prüfen:** Manuelles ZIP, Update-ZIP und Prüfsummen bereitstellen. Exakte Dateinamen, GitHub-Status `uploaded`, Größe und SHA-256 mit den geprüften ZIPs vergleichen. Nur wenn das Updatepaket geprüft und freigegeben ist, die `mapper-update-approved.json` mit passender Version, `sha256:`-Digest des Update-ZIPs und `checklistPassed: true` bereitstellen. Ist absichtlich nur ein manueller Download vorgesehen, das ausdrücklich dokumentieren.
- [ ] **Öffentlichen Stand kontrollieren:** GitHub zeigt die neue stabile Version als „Latest“. Hauptdownload, Quellarchiv, Release-Notizen und Dateilinks sind ohne Anmeldung sichtbar.

## Letzter Pflichtpunkt: Update aus der Vorgängerversion

- [ ] Die **vorherige öffentliche Version** aus einer getrennten Testinstallation starten, **Updates** anklicken und prüfen, dass die neue Versionsnummer samt Änderungen erscheint. Das Update aus GitHub herunterladen, installieren und neu starten. Die angezeigte neue Versionsnummer, den erneuten Start und die Übernahme des Testprofils mit Karten und Notizen kontrollieren. Kann der vollständige Klick- und Neustarttest nicht ausgeführt werden, den geprüften Teil und die Lücke ausdrücklich dokumentieren.
- [ ] Erst danach den Release als vollständig melden. Findet die Vorgängerversion kein Update, zuerst `Latest`, beide Assetnamen, Digest und Freigabe prüfen, statt das Windows-ZIP neu zu veröffentlichen.
