[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Destination,
    [ValidatePattern('^\d+\.\d+\.\d+(-[A-Za-z0-9.-]+)?$')][string]$Version = '1.0.0-local',
    [string]$DotNet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$Destination = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $Destination) { throw 'Choose a new, empty package destination.' }
$vswhere = Join-Path "${env:ProgramFiles(x86)}" 'Microsoft Visual Studio\Installer\vswhere.exe'
if (!(Test-Path -LiteralPath $vswhere)) { throw 'Visual Studio Build Tools with Desktop development with C++ are needed on the build PC.' }
$vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) { throw 'No x64 MSVC toolchain found.' }
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('wherearewe-package-'+[Guid]::NewGuid().ToString('N'))
$native = Join-Path $scratch 'native'
$stage = Join-Path $scratch 'WhereAreWe-Companion'
$program = Join-Path $stage 'Programm'
New-Item -ItemType Directory -Path $native,$program | Out-Null
& $DotNet publish (Join-Path $root 'WhereAreWe-WPF\WhereAreWe.Wpf.csproj') -c Release -r win-x64 --self-contained true "-p:CompanionTargetFramework=net10.0-windows" "-p:Version=$Version" -p:DebugType=none -o $program --nologo
if ($LASTEXITCODE) { throw "Companion publish failed ($LASTEXITCODE)." }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WindowsLauncher.c') -Destination $native
Copy-Item -LiteralPath (Join-Path $root 'WhereAreWe-WPF\Assets\WhereAreWe.ico') -Destination $native
[IO.File]::WriteAllText((Join-Path $native 'Launcher.rc'),'101 ICON "WhereAreWe.ico"',[Text.Encoding]::ASCII)
$compiler = Join-Path $native 'BuildLauncher.cmd'
@"
@echo off
call "$vcvars" >nul
if errorlevel 1 exit /b 1
rc /nologo /fo Launcher.res Launcher.rc
if errorlevel 1 exit /b 1
cl /nologo /std:c17 /O2 /MT /W4 /WX /utf-8 /DUNICODE /D_UNICODE WindowsLauncher.c Launcher.res /link /SUBSYSTEM:WINDOWS /MACHINE:X64 /OUT:Launcher.exe user32.lib
exit /b %errorlevel%
"@ | Set-Content -LiteralPath $compiler -Encoding ascii
Push-Location -LiteralPath $native
try {
    & $env:ComSpec /d /c BuildLauncher.cmd
    if ($LASTEXITCODE) { throw "Launcher build failed ($LASTEXITCODE)." }
}
finally { Pop-Location }

Copy-Item -LiteralPath (Join-Path $native 'Launcher.exe') -Destination (Join-Path $stage 'WhereAreWe Companion.exe')
$docs=Join-Path $program 'Dokumentation'
New-Item -ItemType Directory -Path $docs | Out-Null
foreach($name in 'LICENSE','README.md','CHANGELOG.md'){
    $source=Join-Path $root $name
    if(Test-Path -LiteralPath $source){Copy-Item -LiteralPath $source -Destination $docs}
}
@'
WHEREAREWE COMPANION / WINDOWS X64

Deutsch: Das Paket komplett entpacken und oben "WhereAreWe Companion.exe" starten.
Den Ordner "Programm" neben der EXE liegen lassen. Keine separate .NET-Installation.

English: Extract the complete package and launch "WhereAreWe Companion.exe" from the top level.
Keep the "Programm" folder next to the EXE. No separate .NET installation is needed.
'@ | Set-Content -LiteralPath (Join-Path $docs 'Start.txt') -Encoding UTF8
if ((Get-ChildItem -LiteralPath $stage -Force).Count -ne 2) { throw 'Unexpected root contents.' }
Copy-Item -LiteralPath $stage -Destination $Destination -Recurse
Get-Item -LiteralPath $Destination
