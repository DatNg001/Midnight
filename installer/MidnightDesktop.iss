#define AppName "Midnight Desktop"
#define AppVersion "1.1.0"

[Setup]
AppId=MidnightDesktop.1.0
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Midnight Desktop
DefaultDirName={localappdata}\Programs\Midnight Desktop
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
WizardStyle=modern
OutputDir=..\artifacts\installer
OutputBaseFilename=MidnightDesktop-Setup-x64
SetupIconFile=..\src\MidnightDesktop\Assets\Midnight.ico
UninstallDisplayIcon={app}\MidnightDesktop.exe
Compression=lzma2
SolidCompression=yes
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startup"; Description: "Start Midnight Desktop when I sign in"

[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\Midnight Desktop"; Filename: "{app}\MidnightDesktop.exe"
Name: "{userstartup}\Midnight Desktop"; Filename: "{app}\MidnightDesktop.exe"; Tasks: startup

[Run]
Filename: "{app}\MidnightDesktop.exe"; Description: "Launch Midnight Desktop"; Flags: nowait postinstall skipifsilent
