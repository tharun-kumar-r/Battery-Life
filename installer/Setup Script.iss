; Inno Setup script for Battery Life
; Build Release first: dotnet publish src\BatteryLife\BatteryLife.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true

#define MyAppName "Battery Life"
#ifndef MyAppVersion
  #define MyAppVersion "2.0.0"
#endif
#define MyAppPublisher "Rajsoft Technologies"
#define MyAppURL "https://www.rajsoft.org.in"
#define MyAppExeName "Battery Life.exe"
#ifndef PublishDir
  #define PublishDir "..\src\BatteryLife\bin\Release\net10.0-windows\win-x64\publish"
#endif
#ifndef OutputBaseName
  #define OutputBaseName "Battery Life Setup"
#endif

[Setup]
AppId={{51938DCC-60AB-4C12-A011-731DB449DC23}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
OutputDir=..\Output
OutputBaseFilename={#OutputBaseName}
SetupIconFile=..\src\BatteryLife\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\Battery Life.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\Sound\charged.wav"; DestDir: "{app}\Sound"; Flags: ignoreversion
Source: "{#PublishDir}\Sound\uncharged.wav"; DestDir: "{app}\Sound"; Flags: ignoreversion
Source: "..\License.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
