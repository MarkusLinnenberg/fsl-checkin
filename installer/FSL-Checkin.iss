; Inno Setup 6 - Installer fuer FSL-Checkin
; Wird von scripts\build-installer.ps1 gebaut (legt vorher die Dateien in artifacts\publish ab).
; Diese Datei bewusst nur mit ASCII-Zeichen schreiben (keine Umlaute).

#define AppName      "FSL-Checkin"
#define AppPublisher "Freizeit-Sportverein Lehen e.V."
#define AppExeName   "FSL-Checkin.exe"
#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

[Setup]
; Feste Kennung der Anwendung - nie aendern, sonst erkennt ein Update die alte Installation nicht
AppId={{8A4F6C21-3D7B-4E95-B0A8-5C12F9E7D643}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; Installation nur fuer den angemeldeten Benutzer (kein Administrator noetig).
; Die Daten liegen ohnehin im Benutzerprofil: %LOCALAPPDATA%\FSL-Checkin
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=FSL-Checkin-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExeName}

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "demodesktopicon"; Description: "Verknuepfung FSL-Checkin Demo (mit Beispieldaten) auf dem Desktop anlegen"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autoprograms}\{#AppName} Demo"; Filename: "{app}\{#AppExeName}"; Parameters: "--demo"; Comment: "Mit Beispieldaten, getrennt von den echten Daten"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon
Name: "{autodesktop}\{#AppName} Demo"; Filename: "{app}\{#AppExeName}"; Parameters: "--demo"; Comment: "Mit Beispieldaten, getrennt von den echten Daten"; Tasks: demodesktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "FSL-Checkin starten"; Flags: nowait postinstall skipifsilent