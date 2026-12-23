param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'TreadixApp'),
    [switch]$SkipShortcut
)
$ErrorActionPreference = 'Stop'

if (-not $SkipShortcut) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    $lnkPath = Join-Path $desktop 'Treadix ERP.lnk'
    if (Test-Path $lnkPath) { Remove-Item $lnkPath -Force }
}

if (Test-Path $InstallDir) {
    Remove-Item $InstallDir -Recurse -Force
    Write-Host "Treadix ERP kaldırıldı: $InstallDir" -ForegroundColor Green
} else {
    Write-Host "Kurulum klasörü zaten mevcut değil: $InstallDir" -ForegroundColor Yellow
}
