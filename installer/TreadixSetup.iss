; Treadix ERP — Inno Setup 6 Gerçek Windows Kurulum Betiği
; Derleme: ISCC.exe installer\TreadixSetup.iss
; Not: Yalnızca izin verilen uygulama bileşenlerini paketler. .NET 10 Desktop Runtime (x64)
;      ve opsiyonel Ollama/PostgreSQL 16 yerel önkoşul olarak belgelenmiştir.

[Setup]
AppId={{8D4F2E9B-7C12-4A89-9E5A-3F6C2B1A0D9E}
AppName=Treadix ERP
AppVersion=1.0.0
AppVerName=Treadix ERP 1.0.0 (Akademik Sürüm)
AppPublisher=Cihan Akalın — Fırat Üniversitesi YMH219
AppPublisherURL=https://github.com/Cihanak1/Treadix-Desktop
DefaultDirName={localappdata}\TreadixApp
DefaultGroupName=Treadix ERP
DisableProgramGroupPage=yes
OutputDir=output
OutputBaseFilename=TreadixSetup-1.0.0
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
WizardStyle=modern
UninstallDisplayIcon={app}\Treadix.Desktop.DevExpress.exe
UninstallDisplayName=Treadix ERP 1.0.0

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek kısayollar:"

[Files]
Source: "..\src\Treadix.Desktop.DevExpress\bin\Release\net10.0-windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb,*.xml"

[Icons]
Name: "{group}\Treadix ERP"; Filename: "{app}\Treadix.Desktop.DevExpress.exe"
Name: "{group}\Treadix ERP Kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Treadix ERP"; Filename: "{app}\Treadix.Desktop.DevExpress.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Treadix.Desktop.DevExpress.exe"; Description: "Treadix ERP uygulamasını şimdi başlat"; Flags: nowait postinstall skipifsilent
