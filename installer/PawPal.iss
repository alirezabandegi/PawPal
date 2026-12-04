; SPDX-License-Identifier: Apache-2.0
#ifndef PawPalVersion
  #error PawPalVersion must be supplied by the packaging script
#endif
#ifndef PawPalSource
  #error PawPalSource must be supplied by the packaging script
#endif

[Setup]
AppId={{1BF9D35A-8DA2-42CF-A240-C6A52A7E42BB}
AppName=PawPal
AppVersion={#PawPalVersion}
AppPublisher=PawPal contributors
AppPublisherURL=https://github.com/alirezabandegi/PawPal
DefaultDirName={localappdata}\Programs\PawPal
DefaultGroupName=PawPal
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
AppMutex=Local\PawPal.Desktop
UninstallDisplayIcon={app}\PawPal.exe
SetupIconFile=..\assets\branding\pawpal.ico
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
OutputBaseFilename=PawPal-v{#PawPalVersion}-win-x64-setup

[Files]
Source: "{#PawPalSource}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\PawPal"; Filename: "{app}\PawPal.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\PawPal.exe"; Description: "Open PawPal"; Flags: nowait postinstall skipifsilent
