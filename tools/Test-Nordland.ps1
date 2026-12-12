[CmdletBinding()]
param([string]$RivaHintArchive,[string]$RivaArchive)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tests/AdapterChecks/AdapterChecks.csproj'
$assembly = Join-Path $root 'tests/AdapterChecks/bin/Debug/net8.0-windows/AdapterChecks.dll'
$cases = [System.Collections.Generic.List[object]]::new()
foreach ($test in @('blade-checkpoints','schick-check','schick-help','schick-options','star-check','star-guide',
                    'riva-checkpoints','riva-help','arkania-hints','arkania-library','companion-help-theme','map-appearance-layout')) {
    $cases.Add(@($test))
}
if ($RivaHintArchive) {
    $archive = (Resolve-Path -LiteralPath $RivaHintArchive).Path
    $cases.Add(@('riva-walkthrough', $archive))
}
else {
    Write-Host 'Riva walkthrough archive omitted; no chapter-file verification in this run.'
}

if ($RivaArchive) {
    $assets = (Resolve-Path -LiteralPath $RivaArchive).Path
    $cases.Add(@('riva-directory', $assets))
    $cases.Add(@('riva-sewer-assets', $assets))
}
& dotnet build $project -c Debug -v:q
if ($LASTEXITCODE -ne 0) { throw 'AdapterChecks build failed.' }

$failed = [System.Collections.Generic.List[string]]::new()
foreach ($arguments in $cases) {
    $name = $arguments[0]
    Write-Host "`n[$name]"
    & dotnet $assembly @arguments
    if ($LASTEXITCODE -ne 0) { $failed.Add($name) }
}
if ($failed.Count -gt 0) {
    throw ("Nordland regression failures: " + ($failed -join ', '))
}
Write-Host ("`nPassed " + $cases.Count + " adapter/WPF cases. This is not a native playthrough or 7/7 acceptance.")
