; Inno Setup script for Battery Life
; Build Release first: dotnet publish src\BatteryLife\BatteryLife.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:PublishReadyToRun=true

#define MyAppName "Battery Life"
#ifndef MyAppVersion
  #define MyAppVersion "2.0.0"
#endif
#define MyAppPublisher "teraglob"
#define MyAppURL "https://teraglob.com/"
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
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
VersionInfoProductName={#MyAppName}
VersionInfoVersion={#MyAppVersion}.0
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
CloseApplications=yes
RestartApplications=no
OutputDir=..\Output
OutputBaseFilename={#OutputBaseName}
SetupIconFile=..\src\BatteryLife\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "autostart"; Description: "Start {#MyAppName} automatically with Windows"; GroupDescription: "Startup:"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\Battery Life.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\Sound\charged.wav"; DestDir: "{app}\Sound"; Flags: ignoreversion
Source: "{#PublishDir}\Sound\uncharged.wav"; DestDir: "{app}\Sound"; Flags: ignoreversion
Source: "..\License.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"" --startup"; Flags: uninsdeletevalue; Tasks: autostart

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "Lightweight battery charging notifier by {#MyAppPublisher}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; Comment: "Lightweight battery charging notifier by {#MyAppPublisher}"

[InstallDelete]
Type: files; Name: "{app}\Battery Life.exe.config"

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--startup"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CloseRunningBatteryLife();
var
  ResultCode: Integer;
begin
  Exec('taskkill.exe', '/F /IM "Battery Life.exe"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseRunningBatteryLife();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseRunningBatteryLife();
  Result := True;
end;
