param(
    [Parameter(Mandatory = $true)][string]$GameFolder,
    [switch]$Regression,
    [switch]$LiveDosBox,
    [string]$NativeSaveA,
    [string]$NativeSaveB,
    [switch]$Desktop4K,
    [string]$ScummRestartExecutable,
    [string]$ScummRestartGameCopy,
    [string]$DosEvidenceReport,
    [switch]$RequireReleaseReady
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$game = (Resolve-Path -LiteralPath $GameFolder).Path
if ([bool]$NativeSaveA -ne [bool]$NativeSaveB) { throw 'Supply both ScummVM samples or neither.' }
if ([bool]$ScummRestartExecutable -ne [bool]$ScummRestartGameCopy -or
    ($ScummRestartExecutable -and (!$NativeSaveA -or $LiveDosBox))) {
    throw 'The ScummVM restart cycle needs both native sample files and an isolated game copy; do not keep another live emulator open.'
}
if ($LiveDosBox -and $DosEvidenceReport) { throw 'Choose live DOSBox or a previous same-build report, not both.' }
if ($NativeSaveA) {
    $NativeSaveA = (Resolve-Path -LiteralPath $NativeSaveA).Path
    $NativeSaveB = (Resolve-Path -LiteralPath $NativeSaveB).Path
}
$project = Join-Path $PSScriptRoot '..\tests\AdapterChecks\AdapterChecks.csproj'
$out = Join-Path ([IO.Path]::GetTempPath()) ('wherearewe-mm1-qa-' + [Guid]::NewGuid().ToString('N'))

dotnet build $project -c Release -o $out --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$checks = Join-Path $out 'AdapterChecks.dll'
$fingerprint = (Get-FileHash -LiteralPath (Join-Path $out 'WhereAreWe.Wpf.dll') -Algorithm SHA256).Hash

# Run independent checks even after a failure, and keep the result of every step.
$runs = [ordered]@{}
function Test-Mapper([string]$Id, [string[]]$Arguments, [string]$Kind = 'automated') {
    $log = Join-Path $out "$Id.log"
    dotnet $checks @Arguments 2>&1 | Tee-Object -FilePath $log | Out-Host
    $code = $LASTEXITCODE
    $runs[$Id] = [ordered]@{ evidence = $Kind; result = if ($code -eq 0) { 'passed' } else { 'failed' }; exitCode = $code; log = "$Id.log" }
}

# Each WPF check gets its own dispatcher/process.
Test-Mapper 'dos-decoder' @('book-one')
Test-Mapper 'guide-and-catalogues' @('book-one-guide')
Test-Mapper 'map-archive-notes-language' @('book-one-run')
Test-Mapper 'original-hint-data' @('book-one-hint-data', $game) 'original-game-data'
Test-Mapper 'render-4k' @('book-one-render-4k', $game)
if ($Desktop4K) { Test-Mapper 'desktop-4k' @('book-one-desktop-4k', $game) 'physical-wpf-composition' }
else { $runs['desktop-4k'] = @{ result = 'not-run'; evidence = 'physical-wpf-composition' } }
if ($NativeSaveA) {
    Test-Mapper 'scummvm-native-pair' @('book-one-scumm-native-pair', $NativeSaveA, $NativeSaveB) 'native-save-files'
} else { $runs['scummvm-native-pair'] = @{ result = 'not-run'; evidence = 'native-save-files' } }
if ($ScummRestartExecutable) {
    $exe = (Resolve-Path -LiteralPath $ScummRestartExecutable).Path
    $copy = (Resolve-Path -LiteralPath $ScummRestartGameCopy).Path
    Test-Mapper 'scummvm-restart-cycle' @('book-one-scumm-restart-cycle', $exe, $copy, $NativeSaveA, $NativeSaveB) 'live-scummvm-restart'
} else { $runs['scummvm-restart-cycle'] = @{ result = 'not-run'; evidence = 'live-scummvm-restart' } }
if ($LiveDosBox) {
    Test-Mapper 'dos-live-guide' @('book-one-guide-live') 'live-gog-dosbox'
    Test-Mapper 'dos-live-reopen' @('book-one-reopen-live') 'live-gog-dosbox'
} elseif ($DosEvidenceReport) {
    $priorPath = (Resolve-Path -LiteralPath $DosEvidenceReport).Path
    $prior = Get-Content -LiteralPath $priorPath -Raw | ConvertFrom-Json
    if ($prior.game -ne 'Might & Magic I' -or $prior.buildSha256 -ne $fingerprint) {
        throw 'Prior DOSBox evidence did not run against this Mapper build.'
    }
    foreach ($id in 'dos-live-guide', 'dos-live-reopen') {
        $copy = $prior.evidence.$id
        if ($copy.result -ne 'passed' -or $copy.evidence -ne 'live-gog-dosbox' -or $copy.origin -or
            !(Test-Path -LiteralPath (Join-Path (Split-Path -Parent $priorPath) "$id.log") -PathType Leaf)) {
            throw "Prior DOSBox evidence does not contain a direct passing $id."
        }
        Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $priorPath) "$id.log") -Destination $out
        $runs[$id] = [ordered]@{ evidence = $copy.evidence; result = $copy.result; log = "$id.log"; origin = $prior.date }
    }
} else {
    foreach ($id in 'dos-live-guide', 'dos-live-reopen') { $runs[$id] = @{ result = 'not-run'; evidence = 'live-gog-dosbox' } }
}
if ($Regression) { Test-Mapper 'eob-regression' @('eob-dos-exploration') }

# The matrix limits what this run may claim. A green test is not a green
# category while any additional acceptance evidence is still required.
$rows = @(
    @{ id = 1; name = 'Ingame-Abgrenzung'; checks = @('guide-and-catalogues'); remaining = @() },
    @{ id = 2; name = 'Live-Karte und Kartenbibliothek'; checks = @('dos-decoder','map-archive-notes-language','dos-live-reopen','scummvm-restart-cycle'); remaining = @('ScummVM-Kartenbibliothek nach dem Laden eines anderen Gebiets ohne Emulatorneustart') },
    @{ id = 3; name = 'Spielstand, Erkundung und Notizen'; checks = @('map-archive-notes-language','dos-live-reopen','scummvm-native-pair','scummvm-restart-cycle'); remaining = @('ScummVM-Menüladen und Bindung an einen neuen Schreibvorgang in derselben Partie live prüfen') },
    @{ id = 4; name = 'Symbole, Legende und Animation'; checks = @('dos-decoder','original-hint-data','render-4k','dos-live-guide'); remaining = @('Weitere Sonderobjekte und Live-Portalprüfung') },
    @{ id = 5; name = 'Spielmenü, Lösung und Hinweise'; checks = @('guide-and-catalogues','original-hint-data','dos-live-guide'); remaining = @('Durchgehender Live-Hauptquestlauf; Abschlussstatus nur bei belastbarem Spielsignal') },
    @{ id = 6; name = 'Zauber- und Gegenstandsbibliotheken (GOG)'; checks = @('guide-and-catalogues','dos-live-guide'); remaining = @() },
    @{ id = 7; name = 'Editionen, Sprache und Praxistest'; checks = @('map-archive-notes-language','scummvm-native-pair','scummvm-restart-cycle','dos-live-reopen','render-4k','desktop-4k'); remaining = @('Native Menüladefälle und ScummVM-Enhanced-Modus separat') }
)
foreach ($row in $rows) {
    $results = @($row.checks | ForEach-Object { $runs[$_].result })
    $row.status = if ('failed' -in $results) { 'failed' }
        elseif ($row.remaining.Count -gt 0 -or 'not-run' -in $results) { 'partial' }
        else { 'verified' }
}
$confirmed = @($rows | Where-Object status -eq 'verified').Count
$failed = @($runs.Values | Where-Object { $_.result -eq 'failed' }).Count
$report = [ordered]@{
    game = 'Might & Magic I'; date = (Get-Date).ToString('o'); buildSha256 = $fingerprint
    confirmed = $confirmed; total = $rows.Count; releaseReady = ($confirmed -eq $rows.Count -and $failed -eq 0)
    evidence = $runs; checklist = $rows
    notApplicable = @('Keine native Windows-Ausgabe im vereinbarten Umfang', 'GOG-DOS-Original: Roster im Gasthaus ist kein gespeicherter Weltzustand')
}
$path = Join-Path $out 'checklist.json'
$report | ConvertTo-Json -Depth 9 | Set-Content -LiteralPath $path -Encoding utf8
$rows | ForEach-Object { '{0}. {1}: {2}' -f $_.id, $_.name, $_.status }
Write-Host "MM1: $confirmed/$($rows.Count) confirmed; report: $path"
if ($failed) { exit 1 }
if ($RequireReleaseReady -and -not $report.releaseReady) { exit 2 }
