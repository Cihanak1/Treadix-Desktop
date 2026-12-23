; Treadix ERP — Inno Setup Kurulum Betiği (Inno Setup 6 ile derlenir)
; Not: Ticari dağıtım için geçerli DevExpress lisans koşullarına uyulmalıdır.

[Setup]
AppName=Treadix ERP
AppVersion=1.0.0
AppPublisher=Cihan Akalın — Fırat Üniversitesi YMH219
DefaultDirName={localappdata}\TreadixApp
DefaultGroupName=Treadix ERP
OutputDir=output
OutputBaseFilename=TreadixSetup-1.0.0
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Files]
Source: "..\01_Uygulama\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Treadix ERP"; Filename: "{app}\Treadix.Desktop.DevExpress.exe"
Name: "{autodesktop}\Treadix ERP"; Filename: "{app}\Treadix.Desktop.DevExpress.exe"

[Run]
Filename: "{app}\Treadix.Desktop.DevExpress.exe"; Description: "Treadix ERP uygulamasını şimdi başlat"; Flags: nowait postinstall skipifsilent
