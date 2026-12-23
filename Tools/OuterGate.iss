[Setup]
AppId=Sunspire.SDWizard.CampaignV2
AppName=SD Wizard - The Shattered Courtyard
AppVersion=0.2.1
AppVerName=SD Wizard - The Shattered Courtyard (Campaign V2)
AppPublisher=Sunspire
DefaultDirName={localappdata}\Programs\SD Wizard - The Shattered Courtyard
DefaultGroupName=SD Wizard - The Shattered Courtyard
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
DisableProgramGroupPage=yes
AllowNoIcons=yes
DisableWelcomePage=no
SetupIconFile=Wizard.ico
UninstallDisplayIcon={app}\SD wizard.exe
OutputDir=..\Build
OutputBaseFilename=SD-Wizard-Emberwing-Setup
Compression=lzma2/normal
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts"; Flags: unchecked

[Files]
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\SD Wizard - The Shattered Courtyard"; Filename: "{app}\SD wizard.exe"; WorkingDir: "{app}"
Name: "{group}\Start LAN Server"; Filename: "{app}\Server\Start LAN.cmd"; WorkingDir: "{app}\Server"; IconFilename: "{app}\SD wizard.exe"
Name: "{group}\How to play"; Filename: "{app}\How to play.txt"
Name: "{autodesktop}\SD Wizard - The Shattered Courtyard"; Filename: "{app}\SD wizard.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\SD wizard.exe"; WorkingDir: "{app}"; Description: "Play SD Wizard - The Shattered Courtyard"; Flags: nowait postinstall skipifsilent
