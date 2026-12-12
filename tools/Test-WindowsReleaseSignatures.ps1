[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ManualZip,
    [Parameter(Mandatory=$true)][string]$UpdateZip,
    [Parameter(Mandatory=$true)][ValidateNotNullOrEmpty()][string]$ExpectedPublisher
)
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('wherearewe-signature-check-'+[guid]::NewGuid().ToString('N'))
$manual = Join-Path $root 'manual'
$update = Join-Path $root 'update'
New-Item -ItemType Directory -Path $root | Out-Null
try {
    Expand-Archive -LiteralPath $ManualZip -DestinationPath $manual
    Expand-Archive -LiteralPath $UpdateZip -DestinationPath $update
    $app = Join-Path $manual 'WhereAreWe-Companion'
    $program = Join-Path $app 'Programm'
    $pairs = @('WhereAreWe.Wpf.exe', 'WhereAreWe.Wpf.dll')
    $signedFiles = @((Join-Path $app 'WhereAreWe Companion.exe'))
    foreach ($name in $pairs) {
        $fromManual = Join-Path $program $name
        $fromUpdate = Join-Path $update $name
        if ((Get-FileHash -LiteralPath $fromManual -Algorithm SHA256).Hash -ne
            (Get-FileHash -LiteralPath $fromUpdate -Algorithm SHA256).Hash) {
            throw "Manual and update archives contain different copies of $name."
        }
        $signedFiles += $fromManual
    }
    foreach ($file in $signedFiles) {
        $signature = Get-AuthenticodeSignature -LiteralPath $file
        if ($signature.Status -ne 'Valid') {
            throw "Invalid Authenticode signature on $(Split-Path -Leaf $file): $($signature.Status)."
        }
        if ($signature.SignerCertificate.Subject -cne $ExpectedPublisher) {
            throw "Unexpected publisher for $(Split-Path -Leaf $file)."
        }
        if (!$signature.TimeStamperCertificate) {
            throw "Missing trusted timestamp on $(Split-Path -Leaf $file)."
        }
    }
    Write-Output 'PASS: trusted publisher and timestamps; same signed program in manual and legacy update archives.'
}
finally {
    if ((Test-Path -LiteralPath $root) -and (Resolve-Path -LiteralPath $root).Path -eq $root -and
        (Split-Path -Parent $root) -eq (Resolve-Path ([IO.Path]::GetTempPath())).Path) {
        Remove-Item -LiteralPath $root -Force -Recurse
    }
}
