; Installateur Windows de « Masse salariale EPN ».
; Compilé par la CI : iscc /DMaVersion=1.0.0 /DSource=<dossier publié> MasseSalarialeEpn.iss
; Installation par utilisateur, sans droits administrateur.
; La base (%LOCALAPPDATA%\MasseSalarialeEpn) n'est jamais touchée par l'installation ni la désinstallation.

#ifndef MaVersion
  #define MaVersion "0.0.0"
#endif
#ifndef Source
  #define Source "..\publie"
#endif

[Setup]
AppId={{6C3F2B1E-8D4A-4E57-9B0C-2A7E5D1F9C34}
AppName=Masse salariale EPN
AppVersion={#MaVersion}
AppVerName=Masse salariale EPN {#MaVersion}
AppPublisher=Direction du Contrôle Budgétaire
DefaultDirName={localappdata}\Programs\MasseSalarialeEpn
DefaultGroupName=Masse salariale EPN
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=sortie
OutputBaseFilename=MasseSalarialeEpn-Installation
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\Mse.App\Ressources\MasseSalarialeEpn.ico
UninstallDisplayIcon={app}\MasseSalarialeEpn.exe
UninstallDisplayName=Masse salariale EPN
CloseApplications=yes

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "bureau"; Description: "Créer un raccourci sur le bureau"; GroupDescription: "Raccourcis :"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Masse salariale EPN"; Filename: "{app}\MasseSalarialeEpn.exe"
Name: "{autodesktop}\Masse salariale EPN"; Filename: "{app}\MasseSalarialeEpn.exe"; Tasks: bureau

[Run]
Filename: "{app}\MasseSalarialeEpn.exe"; Description: "Lancer Masse salariale EPN"; Flags: nowait postinstall skipifsilent
