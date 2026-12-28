#define MyAppName "Tesselware PathPilot"
#define MyAppVersion "0.2.0"
#define MyAppPublisher "Tesselware Labs"
#define MyAppExeName "PathPilot.exe"

[Setup]
AppId={{B1A28D84-8AE7-4C6C-A992-3C2A635F0B10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\Tesselware\PathPilot
DefaultGroupName=Tesselware\PathPilot
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\release\installer
OutputBaseFilename=PathPilot-0.2.0-win-x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayName={#MyAppName}
VersionInfoVersion=0.2.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=Local Windows file manager with confirmed operations
LicenseFile=..\LICENSE

[Files]
Source: "..\release\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\PathPilot"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\PathPilot"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить PathPilot"; Flags: nowait postinstall skipifsilent

