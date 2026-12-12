# Freigabe-Checkliste für Mapper-Updates

Diese Checkliste ist **zusätzlich** zur [Checkliste pro Spiel](Mapper-Checkliste-pro-Spiel.md) abzuarbeiten. Eine bestandene Entwicklungsfassung ist keine Freigabe für ein anderes ZIP.

**Version / Git-Commit:** … · **ZIP / SHA-256:** … · **Datum / Prüfer:** … · **Freigabe:** offen / bestanden

## Vor Veröffentlichung

- [ ] Änderungen, betroffene Spiele, bekannte Fehler und Testumfang stehen im Änderungsprotokoll. Changelog in Deutsch und Englisch; Versionsnummer in Programm, Git-Tag und Dateiname stimmt überein.
- [ ] Betroffene Pflichtpunkte der Spiele-Checklisten sind bestanden. Spiel, Edition, Sprache und Laufzeit (GOG-DOSBox, ScummVM, nativ) nennen. Live-Tests und automatisierte Tests getrennt festhalten. Nicht anwendbare Punkte begründen; nicht geprüfte Pflichtpunkte sind kein Häkchen.
- [ ] Gemeldete Fehler mit dem ursprünglichen Ablauf nachtesten. Bei gemeinsamen Änderungen auch andere Spiele bzw. Presets gegentesten. Datenverlust, falsche Spielstände, Abstürze, beschädigte Karten und andere bekannte offene Blocker sperren das Update.
- [ ] Sauberer Windows-x64-Release-Build aus dem vorgesehenen Commit. Automatisierte Tests bestanden. ZIP entpacken und **genau diese Dateien** starten: mit & ohne laufendes Spiel, Spielwechsel, Normal- und 4K-Ansicht.
- [ ] Frisches Profil: Englisch beim Erststart, Deutsch auswählbar und beim Neustart erhalten. Bestehendes Profil (Kopie): Einstellungen, gespeicherte Karten und Notizen bleiben erhalten. Keine Spielstände, privaten Daten, Testbilder oder Entwicklungsdateien im ZIP.
- [ ] Update aus der letzten unterstützten Version auf einer Testkopie installieren. Vor Bestätigung kein Download des Programm-ZIPs und keine Installation. Nach Bestätigung richtige Release-Version, Neustart und erneuter Start aus dem bisherigen Link. Alte Fassung bleibt unverändert.
- [ ] Abbruch, fehlendes Internet, fehlender Freigabenachweis, ältere Version, Vorabversion, defekte Prüfsumme, unvollständiges ZIP und nicht beschreibbarer Update-Ordner geprüft. Die aktive Version bleibt bei Fehlschlägen unverändert. Ohne gültigen Freigabenachweis keine automatische Update-Einladung.
- [ ] Exakte Asset-Prüfsumme, Archivinhalt, Startbild, README und Release-Notizen am Release-Entwurf prüfen. Noch nichts öffentlich stellen.
- [ ] Nach Gegenprüfung (Änderungsumfang, Testergebnisse und exakter ZIP-Hash) Freigabe erfassen. Nur dieses unveränderte ZIP und den dazugehörigen Freigabenachweis veröffentlichen. Ändern sich Bytes oder Umfang, die betroffenen Prüfungen wiederholen.

## Nach Veröffentlichung

- [ ] Öffentlichen Release-Link, ZIP und SHA-256 unabhängig erneut prüfen; die letzte unterstützte Version erkennt die freigegebene Version. Bei einem Fehler Freigabedatei aus dem Release entfernen, damit der Mapper das Update nicht mehr anbietet, und Korrektur dokumentieren.

**Ein Update ist nur freigegeben, wenn alle anwendbaren Pflichtpunkte bestanden und belegt sind.** Optionale, unveränderte Grenzen dürfen benannt bleiben; sie ersetzen keine Prüfung. Maximal ein gebündeltes öffentliches Update pro Woche wie vereinbart.

## Technischer Freigabenachweis für die Update-Funktion

Das Windows-x64-ZIP heißt beispielsweise `WhereAreWe-Mapper-v0.3.4-Windows-x64.zip`. Sobald der **exakte** Build vollständig gegengeprüft und freigegeben ist, zusätzlich folgende kleine Datei als `mapper-update-approved.json` in denselben stabilen GitHub-Release aufnehmen:

```json
{
  "version": "v0.3.4",
  "digest": "sha256:<SHA-256 des endgültigen ZIP>",
  "checklistPassed": true
}
```

Der Mapper akzeptiert nur den neuesten stabilen Release aus dem Projekt-Repository, wenn dieser Nachweis zur Version und zum von GitHub gemeldeten ZIP-Hash passt. Ohne Nachweis wird der Release nicht im Mapper angeboten. Diese Datei ist kein Ersatz für das abhakte Prüfprotokoll. Zum Ermitteln des Hashs lokal `Get-FileHash -Algorithm SHA256 <ZIP>` verwenden.

Die Installation erfolgt nach Bestätigung in einem eigenen Versionsordner ohne Administratorrechte. Das bisherige ZIP, der Desktop-Link, Einstellungen, Karten und Notizen werden nicht überschrieben. Der alte Link leitet erst nach einem erfolgreichen Fensterstart auf die neue Version weiter. Für eine lokale Diagnose kann der ursprüngliche Mapper mit `--skip-installed-update` gestartet werden. Ein zurückgezogener Freigabenachweis stoppt neue Angebote, deinstalliert aber keine bereits installierte Version.

## Verhalten und lokaler Nachweis

- Die installierte Version steht unten rechts. Beim ersten aktiven Start mit einem Angebot erscheint der Mapper-eigene Dialog mit dem Änderungsprotokoll genau dieser Version. „Später“ lässt nur den kleinen Hinweis an der Versionsnummer stehen. Für dieselbe Version frühestens nach fünf Tagen beim nächsten Start erneut erinnern; ein neues Angebot hat seine eigene Frist.
- Unter **Mapper-Info → Versionsverlauf** stehen die stabil veröffentlichten Versionen. Vorabversionen und Entwürfe erscheinen nicht dort. Ohne Änderungsprotokoll wird kein automatisches Update angeboten.
- Die erste Version mit dieser Funktion muss einmal manuell installiert werden. Eine ältere Fassung ohne Update-Code erkennt sie nicht von selbst.
- Lokaler WPF-Test mit zwei separaten, nicht veröffentlichten Builds und simulierten GitHub-Antworten: 0.3.3 → 0.3.4 per Klick, alte Version beendet, neue gestartet. Der vorhandene Test-Link öffnet danach die neue Version; die alte Programmdatei behält ihre Prüfsumme. Deutsch, Schriftgröße, gespeicherte Karte und Notiz blieben erhalten. „Später“ lud kein ZIP. Manipuliertes Paket abgelehnt. Zweiter Start ohne Popup, nach im Test um sechs Tage zurückgesetztem Zeitstempel erneuter Hinweis. Der Versionsverlauf zeigte beide stabilen Einträge und blendete den Vorab-Eintrag aus. Die echten GitHub-Release- und Download-Prüfungen des endgültigen Pakets bleiben Teil der Freigabe.

## Zielrelease 1.0

**Festgehaltener 1.0-Umfang (6. Dezember 2026):** Mapper-Updater, Lands of Lore: The Throne of Chaos und Eye of the Beholder II: The Legend of Darkmoon. Das ist der vorgesehene Umfang, keine Aussage über weitere Spiele und keine Veröffentlichungsfreigabe. Ein Spiel ist erst bei **7/7 belegten Prüfkategorien** für 1.0 abgenommen. Der lokale Ende-zu-Ende-Test ist für den unveränderten 1.0.0-Kandidaten vom 7. Dezember belegt (siehe unten). Die übrige Paketfreigabe und der öffentliche Updateweg bleiben separat.

Die getestete Update-Funktion wird erstmals mit **1.0** ausgeliefert, nicht in einem Zwischenrelease. Versionsnummer und Tag erst für den freigegebenen 1.0-Kandidaten setzen. Bis dahin bleibt die Funktion lokal; keine öffentliche Vorabfreigabe des Updaters.

- [ ] **1.0 ohne separate .NET-Installation:** .NET 10 LTS für Companion und relevante Hilfsprogramme prüfen und die Windows-x64-Desktop-Laufzeit im Paket mitliefern. Exaktes Freigabepaket auf einem unterstützten Windows ohne separat installierte .NET-10-Desktop-Laufzeit entpacken und starten; anschließend den vollständigen Updateweg sowie den möglichen Rücksprung mit separaten Testprofilen prüfen. Downloadgröße dokumentieren. Sicherheitsupdates der eingebetteten Laufzeit mit aktualisierten Companion-Paketen ausliefern. Kein Wechsel am veröffentlichten 0.3.3-Paket.

Freigabe erst, wenn die vereinbarten Spiele- und Update-Checklisten abgearbeitet sind, alle Pflichtprüfungen Belege haben und keine bekannten Blocker mehr offen sind. Bewusst nicht anwendbare Punkte als solche begründen, unerledigte Punkte nicht als bestanden markieren. Die Freigabe gilt ausschließlich für das unveränderte endgültige Windows-ZIP.

### Lokaler Windows-x64-Pakettest (Mapper-Stand 59d3676)

Separat aus dem unveränderten Quellstand 59d3676 gebaut, als .NET-8-abhängiges Windows-x64-ZIP verpackt. Exakt fünf Dateien: Lizenz und die vier Mapper-Programmdateien. Keine Testdaten, Spielstände, Profile oder Logs. Lokales Test-ZIP: 3.323.919 Bytes, SHA-256 `F8DAFE72631B7589ACC6B19D1791C30EC40D4AA4422B36AAA7BFA46522251468`.

Mit genau diesen Bytes geprüft: gültige Testfreigabe, Größe und Hash, Erfolg in separatem Versionsordner und Schutz des vorhandenen Testprofils. Mit angepasster Prüfsumme geprüft und trotzdem abgelehnt: Kopie ohne .NET-Laufzeitkonfiguration. Ein durch eine bestehende Datei blockiertes Installationsziel wurde ebenfalls abgelehnt; Datei und Testprofil blieben unverändert. Kein Nachweis für das spätere 1.0-Paket.

### Start aus genau diesem lokalen ZIP

Der SHA-256-Wert des Test-ZIPs wurde vor dem Entpacken erneut bestätigt. Die entpackte Windows-EXE öffnete zweimal ein antwortendes Hauptfenster auf einem separaten Testdesktop und beendete sich jeweils mit Exitcode 0. Der erste Start ohne Mapper-Profil speicherte Englisch als Standard. Der zweite Start mit einem separat vorbereiteten deutschen Testprofil behielt Deutsch, Schriftgröße, eine Beispielkarte und eine Beispielnotiz unverändert. Kein Eingriff in das normale Profil oder die laufende Desktop-Sitzung. Kein Live-Spielwechsel, kein 4K-Nachweis und keine 1.0-Abnahme.

### Updater-Generalprobe für 1.0.0 (6. Dezember 2026)

- Unveränderten Quellstand 9431bcf getrennt aus Git exportiert und mit Version 1.0.0 als Windows-x64-Release gebaut. Lokales Kandidaten-ZIP mit Lizenz und genau vier Programmdateien: 3324726 Bytes, SHA-256 8929624438215365EDEC1B5D0A86A01424A6C37D8CFDDD9BAFCCA472C7606583. Automatisiert mit genau diesen Bytes bestanden: Angebots- und Freigabeprüfung, Prüfsummenfehler, abgebrochene Installation, unvollständiges Archiv, blockiertes Ziel und Installation in eigenem Versionsordner ohne Überschreiben des bisherigen Ordners.
- Separater WPF-Durchlauf 0.3.3-Testbuild → 1.0.0-Testbuild mit simuliertem Release-Feed, eigenem Versionsordner und kopiertem Testprofil. Der deutsche Änderungsdialog erschien; nach „Später“ blieb nur der Hinweis und das ZIP blieb unangetastet. Erst der Installationsklick löste die ZIP-Anfrage aus. 1.0.0 startete und derselbe alte Testlink öffnete sie erneut. Alte EXE/DLL und die installierten Paketdateien per Hash abgeglichen. Deutsch, Schriftgröße, eine archivierte Karte und ihre Notiz blieben erhalten. Diese getrennte UI-Probe verwendete kein öffentlich herunterladbares 1.0.0.
- Das unveränderte HTTP-Modul des Updaters hat das echte öffentliche GitHub-ZIP von v0.3.3 über die Weiterleitungen heruntergeladen und den veröffentlichten SHA-256 bestätigt. Ohne Freigabedatei wurde es, auch mit niedrigerer Test-Versionsnummer, nicht angeboten. Kein 1.0.0-Upload und keine Änderung am öffentlichen Release.
- Der Test ist wiederholbar mit dotnet run --project tests/MapperUpdateChecks -c Release -- <ZIP> v1.0.0. Die öffentliche 1.0.0-Strecke und die Freigabe des endgültigen unveränderten Veröffentlichungspakets bleiben eine eigene Prüfung.

### Lokale Update-Abnahme des 1.0.0-Kandidaten (7. Dezember 2026)

- Quellstand `8e22ac8`: sauberer Release-Build für Windows x64, ohne mitgelieferte .NET-Laufzeit. ZIP `WhereAreWe-Mapper-v1.0.0-Windows-x64.zip` (3.341.616 Bytes), SHA-256 `CD3F7774F7815CECC0590136158A059C51EB92E08F0D7B76A6A7510DC66C4CC1`. Enthält ausschließlich LICENSE und die vier Programmdateien.
- In einer eigenen Windows-Testumgebung mit separatem Profil lief der unveränderte Kandidat aus dem ZIP an. Beim frischen Profil war Englisch Standard. Die 0.3.3-Testinstallation verwendete denselben Stand und simulierte GitHub ausschließlich am Netztransport über einen lokalen HTTP-Feed; der Kandidat selbst ist unverändert. Der öffentliche 0.3.3-Build enthält noch keinen Updater.
- Im Mapper erschien das deutsche Änderungsprotokoll. „Später“ lud kein ZIP und löste beim nächsten Start keine erneute Aufforderung aus. Nach Bestätigung genau ein ZIP-Download; das neue Fenster zeigte v1.0.0. Derselbe ursprüngliche EXE-Einstieg leitete danach auf v1.0.0 weiter. Alte Dateien und neue installierte Dateien wurden gegen ihre Ausgangshashes geprüft. Deutsch, Schriftgröße, eine archivierte Karte und ihre Notiz blieben erhalten. Gleichstand, ältere Versionen, Vorabversionen, fehlender Freigabenachweis, Abbruch, falsche Prüfsumme, unvollständiges Archiv und blockiertes Ziel wurden zusätzlich automatisiert geprüft.
- Der Nachweis gilt nur für die oben gehashte Datei. Keine Gesamtfreigabe: Der öffentliche Downloadweg, das Release-Paket als Ganzes und die übrigen Checklistenzeilen sind getrennt zu bestätigen. Bei Änderung der ZIP-Bytes ist der Pakettest zu wiederholen.


### Wechsel auf WhereAreWe-Companion (9. Dezember 2026)

- GitHub-Repository und lokaler Git-Remote verwenden nun `Apenotis/WhereAreWe-Companion`. Alte Repository-, Git- und Download-Adressen leiten auf den neuen Namen weiter. Der direkte öffentliche v0.3.3-ZIP-Download unter dem neuen Namen stimmt mit der veröffentlichten SHA-256 überein. Release und Dateinamen wurden nicht geändert.
- Der Updater verwendet die neue Adresse sowohl für die GitHub-API als auch für Paket und Freigabe. Die exakten URL-, Größen-, Prüfsummen- und Freigabeprüfungen bleiben aktiv. `dotnet run --project tests/MapperUpdateChecks -c Release -- --live-release-check` las 14 öffentliche Releases und meldete korrekt kein freigegebenes Update.
- Neues lokales Windows-x64-Test-ZIP für 1.0.0: 3.428.121 Bytes, SHA-256 `34B9EAC8D82924EE265BA59B9B75E5BC9E51936FD661670C60C1E701D617EA5F`. Die automatisierte Installationsprüfung lief mit genau diesem ZIP in einem isolierten Ordner. Der interaktive Neustarttest für das endgültige Release-Paket und die öffentliche 1.0-Update-Strecke bleiben getrennt offen.
