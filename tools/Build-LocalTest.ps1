[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Destination,
    [ValidatePattern('^\d+\.\d+\.\d+-test(?:\.[A-Za-z0-9-]+)*$')]
    [string]$Version = ('1.1.0-test.' + [DateTime]::UtcNow.ToString('yyyyMMdd.HHmmss')),
    [string]$DotNet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$Destination = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $Destination) { throw 'Choose a new, empty test publish directory.' }
& $DotNet publish (Join-Path $root 'WhereAreWe-WPF\WhereAreWe.Wpf.csproj') -c Release -r win-x64 --self-contained true '-p:CompanionTargetFramework=net10.0-windows' "-p:Version=$Version" -o $Destination --nologo
if ($LASTEXITCODE) { throw "Local test publish failed ($LASTEXITCODE)." }
$assembly = Get-Item -LiteralPath (Join-Path $Destination 'WhereAreWe.Wpf.dll')
$runtime = Get-Content -LiteralPath (Join-Path $Destination 'WhereAreWe.Wpf.runtimeconfig.json') -Raw | ConvertFrom-Json
if (($assembly.VersionInfo.ProductVersion -split '\+',2)[0] -ne $Version -or $runtime.runtimeOptions.tfm -ne 'net10.0') {
    throw 'The packaged test version or runtime is incorrect.'
}
Write-Output ("Verified " + $Version + " / " + $runtime.runtimeOptions.tfm)
