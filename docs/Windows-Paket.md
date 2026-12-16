# Windows-Paket für WhereAreWe Companion

```text
WhereAreWe-Companion/
├── WhereAreWe Companion.exe
└── Programm/
    ├── WhereAreWe.Wpf.exe
    ├── Anwendung und enthaltene .NET-Desktop-Laufzeit
    └── Dokumentation/
```

Der Starter findet die eigentliche Anwendung relativ zu seiner eigenen EXE, auch nach Umbenennen oder Verschieben des Gesamtordners. Das Starten aus einer unvollständig entpackten Kopie zeigt eine Fehlermeldung. Spielesuche, Einstellungen und Kartennotizen bleiben beim bisherigen Verhalten; sie werden nicht mit ausgeliefert oder durch ein Paket überschrieben.

## Bauen und prüfen

Auf dem Build-PC: .NET-10-SDK, Visual Studio Build Tools (C++ x64 und Windows SDK). Auf dem Nutzer-PC ist keine zusätzliche .NET-Installation erforderlich.

```powershell
.\tools\Build-WindowsPackage.ps1 -Destination C:\Ausgabe\WhereAreWe-Companion -Version 1.0.0
```

Nur einen noch nicht vorhandenen Zielordner verwenden. Den Starter und `Programm` gemeinsam verteilen.

Der aktualisierte Companion-Installer akzeptiert den neuen Aufbau und alte flache Updatearchive. Er startet bei Updates direkt die geprüfte WPF-Datei, damit der bisherige Warte-/Neustartmechanismus gleich bleibt. Ältere Versionen, die nur flache Archive akzeptieren, erkennen das verschachtelte Paket noch nicht. Für deren automatischen Umstieg vor dem Release eine flache Übergangsausgabe unter dem bisherigen Update-Assetnamen testen oder den manuellen Wechsel dokumentieren. Mit diesem Skript wird nichts veröffentlicht.

## Archive für die Veröffentlichung

Für den vollständigen Ablauf vom Build bis zum Update aus der Vorgängerversion gilt die [Release-Checkliste](Release-Checkliste.md).

Der manuelle Download heißt `WhereAreWe-Companion-v1.0.0-Windows-x64.zip` und enthält genau den obersten Ordner `WhereAreWe-Companion`. Damit kann der Nutzer die ZIP direkt in einen vorhandenen Zielordner entpacken; der Programmordner entsteht von selbst. Beim Packen mit .NET ZipFile den Parameter includeBaseDirectory auf true setzen und den Paketordner `WhereAreWe-Companion` nennen.

Das getrennte Alt-Update-Archiv `WhereAreWe-Mapper-v1.0.0-Windows-x64.zip` bleibt flach: Es enthält den Inhalt von `Programm` direkt im Archivstamm, ohne den neuen äußeren Ordner. Nicht aus dem manuellen Download kopieren.

Nachprüfung: Der manuelle Download enthält nach dem Entpacken 403 unveränderte Dateien unter dem neuen Ordner. Die Prüfsumme des Alt-Update-Archivs wurde durch die Umpackung nicht geändert. Der vorherige MediaFire-Testlink enthält weiterhin die ältere, flache manuelle ZIP mit denselben Programmdateien.

## Signierte Releases und Updates

Stand: Noch kein vertrauenswürdiges Herausgeberzertifikat eingerichtet. Der unsignierte Stand 1.0 löste nach einem verifizierten MediaFire-Download die SmartScreen-Warnung „unbekannte App“ aus. Eine Signatur kann weiterhin eine anfängliche Reputationswarnung zulassen.

- Für jede veröffentlichte Version erst bauen, dann den sichtbaren Starter und die eigenen WPF-Programmdateien mit einer öffentlich vertrauenswürdigen Authenticode-Signatur (SHA-256 und vertrauenswürdiger Zeitstempel) versehen. Keine Drittanbieterdateien eigenmächtig nachsignieren.
- Beide Archive erst danach aus demselben signierten Build erzeugen. Das Hauptarchiv enthält den Starter und Programm im App-Ordner, das Alt-Update-Archiv den flachen Inhalt von Programm. SHA-256 und Freigabeinformationen erst aus den endgültigen ZIP-Dateien erzeugen.
- Vor der Freigabe Test-WindowsReleaseSignatures.ps1 mit beiden ZIPs und dem vollständigen, zuvor bestätigten Zertifikatssubjekt aufrufen. Das Werkzeug verlangt gültige Signaturen und Zeitstempel und prüft, dass EXE und DLL in beiden Paketen bytegleich sind. Gilt als lokales Freigabekriterium, nicht als Behauptung über eine neue Prüfung im bereits ausgelieferten Updater.
- Dieselbe Herausgeberidentität für Folgereleases beibehalten, auch bei regulärer Zertifikatserneuerung. Bei einem tatsächlich anderen Herausgeber zuerst einen dokumentierten Übergang prüfen. Der Release- und SmartScreen-Test wird nach der ersten Signierung wiederholt.

## Freigabe 1.0.0

1.0.0 wird mit Zustimmung des Maintainers ohne Signatur und mit SmartScreen-Hinweis veröffentlicht. Die obigen Signaturprüfungen gelten für eine spätere signierte Ausgabe, nicht für dieses Paket.
