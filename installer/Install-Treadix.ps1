param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'TreadixApp'),
    [switch]$SkipShortcut
)
$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceDir = Join-Path (Split-Path -Parent $scriptDir) '01_Uygulama'

if (-not (Test-Path $sourceDir)) {
    throw "Uygulama kaynak klasörü bulunamadı: $sourceDir"
}

Write-Host "Treadix ERP kuruluyor -> $InstallDir" -ForegroundColor Cyan
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Copy-Item -Path (Join-Path $sourceDir '*') -Destination $InstallDir -Recurse -Force

if (-not $SkipShortcut) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    $lnkPath = Join-Path $desktop 'Treadix ERP.lnk'
    $ws = New-Object -ComObject WScript.Shell
    $sc = $ws.CreateShortcut($lnkPath)
    $sc.TargetPath = Join-Path $InstallDir 'Treadix.Desktop.DevExpress.exe'
    $sc.WorkingDirectory = $InstallDir
    $sc.Description = 'Treadix — Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi'
    $sc.Save()
    Write-Host "Masaüstü kısayolu oluşturuldu: $lnkPath" -ForegroundColor Green
}

Write-Host "Kurulum tamamlandı. Uygulamayı başlatmak için: $(Join-Path $InstallDir 'Treadix.Desktop.DevExpress.exe')" -ForegroundColor Green
