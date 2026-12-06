[Setup]
AppId={{4DE5F15F-BEEC-4C44-A189-33B3A460F43F}
AppName=BronxSoft Bronxamp
AppVersion={#AppVersion}
AppPublisher=BronxSoft
VersionInfoVersion={#AppVersion}
VersionInfoCompany=BronxSoft
VersionInfoDescription=Bronxamp Setup
VersionInfoProductName=BronxSoft Bronxamp
AppPublisherURL=https://github.com/BronxSoft-021/Bronxamp
AppSupportURL=https://github.com/BronxSoft-021/Bronxamp/issues
AppUpdatesURL=https://github.com/BronxSoft-021/Bronxamp/releases
DefaultDirName={localappdata}\Programs\BronxSoft Bronxamp
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19041
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\Bronxamp.exe
OutputBaseFilename=Bronxamp-{#AppVersion}-Setup-win-x64
Compression=lzma2
SolidCompression=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\BronxSoft Bronxamp"; Filename: "{app}\Bronxamp.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\BronxSoft Bronxamp"; Filename: "{app}\Bronxamp.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Bronxamp.exe"; Description: "{cm:LaunchProgram,BronxSoft Bronxamp}"; Flags: nowait postinstall skipifsilent unchecked
