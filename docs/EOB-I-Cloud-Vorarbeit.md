# Eye of the Beholder I: Cloud-Vorarbeit und Windows-Abnahme

Basis: vorgesehene GOG-DOSBox- und ScummVM-Ausgaben aus der [Spiele-Checkliste](Mapper-Checkliste-pro-Spiel.md); Deutsch und Englisch dort, wo die Edition beides unterstützt. Die Cloud-Arbeit ist kein Nachweis einer laufenden Partie.

| Bereich | Cloud-Stand | Offen im Spiel |
| --- | --- | --- |
| Karte und Erkundung | Bestehende DOS-Replays und Checkpoint-Tests wiederverwendet; ScummVM veröffentlicht keine neue Position mit zuvor gelesener Geometrie, wenn in derselben Ebene gelaufen oder gedreht wurde. Eine gültige Karte darf bei einem kurzen Mischbild derselben Instanz stehenbleiben. | Echte Starts, schnelle Schritte/Drehen und eine Treppe je Ausgabe. Keine kurz eingeblendete Herkunftskachel nach einem Übergang. |
| Kartenbibliothek und Spielstände | Separater EOB-I-Beobachter protokolliert jetzt die aktive Bibliothek. Der Offline-Prüfer vergleicht exakte Kacheln, Richtung und Bibliothek in der beobachteten Reihenfolge. | Älteren und neueren Slot im Originalmenü wechseln: gleiche Position mit anderer Erkundung sowie anderes Gebiet. Notizen zusätzlich im Mapper-Testprofil verifizieren. EOB-II-Ladesignal nicht ungeprüft auf EOB I übernehmen. |
| Symbole, Deko, Animation | Quellstand unterscheidet u. a. Steinportale, Abflussgitter, Inschriften und drei Schlüsselstellen im dritten Gebiet; explizit identifizierte leere Rohr-Deko wird ausgeblendet. Gezielte Bodensymbol-Abfrage kann protokolliert werden. | Tatsächlich sichtbare Originalsymbole, Kante und Blickrichtung bestätigen. Tür je einmal öffnen und schließen; Effekte aus muss das Symbol erhalten. Hebelzustände nur abhaken, wenn nachweisbar. |
| Spielhilfe und Bibliotheken | Die bestehende Zauberansicht und zweisprachige Oberfläche mit dem gemeinsamen WPF-Test prüfen. Kein zweites Zauber-, Inventar- oder Speichermenü. | Bezeichnungen und Original-Icons nur übernehmen, wenn sie in der jeweiligen Ausgabe belegt und zur Verwendung freigegeben sind. Zusätzliche Hilfe nicht mit vorhandenen Ingame-Funktionen verwechseln. |
| Lokaler Abschluss | Cloud-Build und Offline-Prüfer sind getrennt von Windows-Tests. | Start ohne Spiel, nach Beenden und bei Wechsel des Spiels; repräsentatives Preset und 4K. |

## Abend-Prüfblock

1. Testprofil und Spielstände in getrennten lokalen Ordnern; nur eine Emulator-Instanz für diesen Prüfblock. Die unveränderten Originalspielstände bleiben außerhalb des Testordners. DE/EN und die genaue Ausgabe protokollieren.
2. Den WPF-Beobachter mit dem Spiel starten. Dateipfade unter einem neu angelegten Testordner wählen:

   ```powershell
   dotnet run --project tests/AdapterChecks -c Release -- beholder-ui-save-watch "$qa/eob1.csv" 600 "$qa/prefs.json"
   ```

3. In Slot A eine Ausgangsposition sichern. Ein weiteres Feld erkunden, zur gleichen Position zurückgehen und Slot B sichern. B → A → B im Originalmenü laden. Für die zweite Probe einen späteren Slot auf einer anderen Ebene verwenden. Notizen A/B unterscheidbar wählen; auf der aktiven Karte und im Archiv kontrollieren.
4. Eine JSON-Liste mit den **vorher bestätigten**, editionseigenen Erwartungen anlegen. Jeder Eintrag enthält `label`, `level`, `block`, `facing` (0=N, 1=O, 2=S, 3=W), `tiles` (alle erwarteten erkundeten Felder der aktiven Ebene) und `library` (alle aktiven, nicht archivierten Ebenen). Nicht aus demselben zu bewertenden Ladevorgang abschreiben. Die Liste an `python tools/check-eob-live-trace.py <eob1.csv> <erwartungen.json>` übergeben. Er kontrolliert geordnete Endzustände; das Spielmenü und Notizen sind absichtlich separate Nachweise. Mit `WA_EOB_WATCH_BLOCKS` lassen sich ausgewählte Bodensymbole zusätzlich aufzeichnen.
5. In der Ergebnisliste Originaledition, Build, Profilweg, Abweichungen und echte Beobachtungen getrennt festhalten. Erst nach echter Live-Bestätigung abhaken.

## Bereits in der Cloud ausgeführt

`dotnet run --project tests/EobPortableChecks -c Release` verwendet dieselben Reader- und Slot-Zuordnungsregeln wie der Mapper, aber nur synthetische Zustände. Bestanden: stabile Aufnahme; Bewegungs-, Dreh- und Ebenenwechsel nicht mit einer älteren Geometrie mischen; vorige Karte nur kurz in derselben Instanz behalten; zwei DOS-Slots mit identischer Position sauber trennen; Duplikat und unlesbaren Slot nicht automatisch zuordnen.

`python -m unittest discover -s tools -p 'test_check_eob_live_trace.py'` prüft das Offline-Testwerkzeug. Bestanden: B → A → B, hängen gebliebene Ebene, falsche Reihenfolge und unplausible Kachelanzahl. Keine dieser Proben ersetzt die Prüfung mit einem laufenden Spiel.
