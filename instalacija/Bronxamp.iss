[Setup]
#ifdef Probna
#define IdApp "{0786526E-3818-4D4C-B321-813FC53E4E09}"
AppId={{0786526E-3818-4D4C-B321-813FC53E4E09}
#define Ime "BronxSoft Bronxamp Proba"
#define Oznaka "-Proba"
#else
#define IdApp "{4DE5F15F-BEEC-4C44-A189-33B3A460F43F}"
AppId={{4DE5F15F-BEEC-4C44-A189-33B3A460F43F}
#define Ime "BronxSoft Bronxamp"
#define Oznaka ""
#endif
AppName={#Ime}
AppVersion={#AppVersion}
AppPublisher=BronxSoft
VersionInfoVersion={#AppVersionInfo}
VersionInfoProductVersion={#AppVersionInfo}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoCompany=BronxSoft
VersionInfoDescription=Bronxamp Setup
VersionInfoProductName=BronxSoft Bronxamp
AppPublisherURL=https://github.com/BronxSoft-021/Bronxamp
AppSupportURL=https://github.com/BronxSoft-021/Bronxamp/issues
AppUpdatesURL=https://github.com/BronxSoft-021/Bronxamp/releases
DefaultDirName={localappdata}\Programs\{#Ime}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19041
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\Bronxamp.exe
OutputBaseFilename=Bronxamp-{#AppVersion}{#Oznaka}-Setup-win-x64
Compression=lzma2
SolidCompression=yes
RestartApplications=no
DisableProgramGroupPage=yes

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\{#Ime}"; Filename: "{app}\Bronxamp.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\{#Ime}"; Filename: "{app}\Bronxamp.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Bronxamp.exe"; Description: "{cm:LaunchProgram,{#Ime}}"; Flags: nowait postinstall skipifsilent unchecked; Check: not IsAdmin
; Setup that asked for admin rights would start the player as administrator too, and then a click on its
; shortcut could not reach it. Explorer starts it as the ordinary user.
Filename: "{win}\explorer.exe"; Parameters: """{app}\Bronxamp.exe"""; Description: "{cm:LaunchProgram,{#Ime}}"; Flags: nowait postinstall skipifsilent unchecked; Check: IsAdmin

[Code]
{ Setup runs without admin rights and installs per user. An older install put in Program Files by hand
  cannot be overwritten that way, so then Setup starts itself again asking for the rights (UAC). }

function PrethodniFolder(): string;
var
  Putanja: string;
begin
  Result := '';
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + '{#IdApp}' + '_is1',
    'InstallLocation', Putanja) then
    Result := RemoveBackslashUnlessRoot(Putanja);
end;

function MozeDaPise(Folder: string): Boolean;
var
  Proba: string;
begin
  Proba := AddBackslash(Folder) + '_bronxamp_proba.tmp';
  Result := SaveStringToFile(Proba, 'x', False);
  if Result then DeleteFile(Proba);
end;

function InitializeSetup(): Boolean;
var
  Folder, Parametri: string;
  I, Kod: Integer;
begin
  Result := True;
  Folder := PrethodniFolder();
  if IsAdmin or (Folder = '') or not DirExists(Folder) or MozeDaPise(Folder) then Exit;

  Parametri := '';
  for I := 1 to ParamCount do
    Parametri := Parametri + ' "' + ParamStr(I) + '"';
  { This copy stops either way: the elevated one does the install, or the user declined. }
  if not ShellExec('runas', ExpandConstant('{srcexe}'), Parametri, '', SW_SHOWNORMAL, ewNoWait, Kod) then
    MsgBox('Bronxamp je instaliran u ' + Folder + ', a za taj folder trebaju administratorska prava.' + #13#10 +
      'Pokreni instalaciju ponovo i dozvoli izmene (Da / Yes).' + #13#10#13#10 +
      'Bronxamp is installed in ' + Folder + ', which needs administrator rights.' + #13#10 +
      'Run Setup again and allow the changes (Yes).', mbError, MB_OK);
  Result := False;
end;
