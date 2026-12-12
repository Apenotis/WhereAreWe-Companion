# Endabnahme 1.0: erste Sichtung

Stand: 12. Dezember 2026. **Keine Freigabe und kein öffentlicher 1.0-Download.** Die 7/7-Zeilen dokumentieren Einzelabnahmen, nicht das Bestehen dieser Gesamtprüfung.

## Bestanden
- Alle 16 Zeilen einzeln verglichen: gerenderter GitHub-Entwicklungsstand und lokaler Projektmonitor stimmen überein. Inzwischen stehen alle 16 bei 7/7.
- Automatischer Quercheck: 16 Kartensymbolarten mit eindeutiger Variantenwahl (einschließlich gemeinsamer Türkante), zwei Beispielkarten mit wechselseitigen Wänden/Türen, Größenvergleich der Marker über elf Presets und Sprachwechsel von Notizen und Legende.
- Der klassische EOB-Notiztest scheiterte auch am Stand vor Underkeep. Seine Eingabefolge war veraltet: Der Test schrieb, bevor ein Marker das Notizfeld öffnete. Nach Anlegen des Markers laufen der A/B-Notiztest und der vollständige Adapter-Schnelltest durch. Kein Produktfehler aus diesem Test abgeleitet.
- Eigenständiges lokales Windows-x64-Paket der 0.3.3-Testlinie hat die Update-Prüfungen einschließlich Hash, separater Installation, unvollständigem Archiv und Profilerhalt bestanden. Das ist noch kein 1.0-Paket.

## Offen vor der Sichtung des Freigabekandidaten
1. [Underkeep](Underkeep-Checklistenabnahme.md) abgeschlossen: beide Hauptzweige (Turmzerstörung und Portal nach regulärem Sieg über Torren) im Original bestätigt. Optionale Epilogvarianten sind davon zu unterscheiden.
2. Live-Stichproben nach Spiel/Edition statt automatisierte Tests als Live-Nachweis zu zählen: Stadt/Dungeon, Tür mittig und genau einmal, verständliche Legende, dezente Symbole und unerforschte Felder. Thorwal bleibt Referenz, nicht pauschale Vorlage; Sandstein-Ecken als getrennten Gestaltungspunkt sichten.
3. Je Spiel Hilfe, schrittweise Hinweise und präzise Pings am gemeinten Objekt oder Bereich prüfen. Keine stellvertretenden Pings an unbeteiligten Türen und keine Spoiler-Markierung auf unerkundeten Feldern.
4. Die normale Arbeitskopie zielt noch auf .NET 8. Aus einer separaten Kopie wurde ein selbstenthaltendes .NET-10-Windows-x64-Testpaket erstellt: Start, Karte/Notiz nach Sprach- und Paketwechsel, gebündelte Adapter- und Updatetests bestanden. Im Paket keine privaten Spielstände/Notizen; Debug-Buildflag aus. Vor der finalen Abnahme das 1.0-Paket aus einem reproduzierbar festgelegten Build erstellen, Startreihenfolgen und Live-Spielwechsel prüfen und Apenotis zur Sichtung vorlegen.

Weitere Querchecks: EOB I und III sowie Darkmoon mit getrennten Hinweisen und Karten-Pins in DE/EN; MM III/Xeen mit Richtungen und Sperren; EOB-I/II-ScummVM-Snapshots und DOS-Slot-Abgleich. Der portable EOB-Check kompiliert wieder ohne den MM-III-Adapter; dieselben Türkennungen bleiben unverändert.

[Spielspezifische Restpunkte des privaten Sichtungsbuilds](Endabnahme-Restpunkte-pro-Spiel.md).

## Paketprüfung des privaten Builds 1.0.0-layout.1 (12. Dezember 2026)

- Die entpackte Windows-x64-Ausgabe enthält auf der obersten Ebene nur den Starter und den Ordner `Programm`. Alle 403 Dateien entsprachen dem lokalen Testpaket bytegenau. Keine privaten Spielstände, Profile oder Notizen mitverpackt. Starter aus einem anderen Arbeitsverzeichnis aufgerufen; das eigentliche Programm erschien und beendete sich beim normalen Schließen vollständig.
- Mit der zum Paket gehörenden WPF-DLL: Adapter-Quertest (23 PASS-Meldungen), separater Shutdown-Test, MM-I-/MM-II-Karten-, Hinweis- und Notiztests bestanden. Für MM I zusätzlich zwei echte ScummVM-Spielstände in der Reihenfolge A → B → A geladen: Liveposition, erkundete Felder, Kartenbibliothek und getrennte Notizen bestätigt. Das erneute nativ gespielte MM-II-Gebietswechsel-Szenario in der originalen GOG-DOSBox ist noch offen; der Emulator startete, aber der automatisierte Test kam nicht über den Titelbildschirm hinaus. Das ist kein nachgewiesener Companion-Fehler.
- Der ältere Updater (Stand 891a3d4) lehnt das korrekt gepackte verschachtelte Archiv ab. Das flache Archiv aus demselben `Programm`-Ordner bestand den Test des älteren Updaters einschließlich Hash und Installation neben der alten Version. Für 1.0: getrenntes Hauptpaket zur manuellen Installation und flaches Update-Archiv unter dem bekannten Assetnamen verwenden; das Hauptpaket nicht als Legacy-Update anbieten. ZIPs ohne künstlichen `./`-Wurzeleintrag erstellen; dieser wird vom Updater als unsicherer Pfad abgelehnt. Die tatsächlichen Release-Dateien und der Freigabemarker wurden nicht veröffentlicht.
- Vor Freigabe den MM-I-Spoilerpunkt abschließen: Nach bewusstem Klick in Tippstufe 3 kann ein Ziel im Nebel markiert werden, obwohl die Karte verdeckt bleibt. Außerdem den tatsächlichen Download auf einem frischen Windows-System prüfen: Der Starter ist derzeit nicht signiert; ein lokaler Start prüft keinen SmartScreen-Hinweis eines Internet-Downloads.

## Nachprüfung: exakter 1.0.0-Kandidat

- Quellstand 1ecd883, privates Hauptpaket und flaches Legacy-Update-Archiv mit lokalen SHA-256-Prüfsummen. Kein GitHub-Release, kein Tag und kein öffentlicher Download angelegt.
- MM I: Kein Karten-Pin oder Kamerasprung mehr auf ein unerkundetes Zielfeld. Der Text der dritten Stufe bleibt verfügbar; ein erkundetes Ziel wird nach Klick wie bisher markiert. Geprüft mit der DLL aus dem exakten Paket.
- MM II: In der originalen GOG-DOSBox 0.74-2.1 mit separatem Testspielstand bewusst Middlegate → C-2 → Middlegate gespielt. Beide Kartenwechsel in der heruntergeladenen 1.0.0-EXE gesehen; Kartenbibliothek und wechselseitige Torverbindung zusätzlich im Live-Protokoll. Zweisprachige Original-Spielhilfe ebenfalls live geprüft. Persönliche Spielstände unverändert.
- Derselbe Hauptkandidat wurde über einen privaten lokalen HTTP-Endpunkt geladen, SHA-256 verglichen, neu entpackt und mit frischem Profil gestartet. Geladenes coreclr.dll stammt direkt aus Programm. Normales Schließen am Fenstersymbol beendet den Prozess. Der ältere Updater nimmt das separate flache Archiv an.
- Noch nicht geprüft: SmartScreen bzw. Download-Reputation auf einem zweiten, frischen Windows nach echtem Internet-Download. Hier gibt es keinen getrennten Windows-Testrechner; der unsigned Starter bleibt unverändert. Veröffentlichung erst nach ausdrücklicher Freigabe.
