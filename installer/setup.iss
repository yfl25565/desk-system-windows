; 用 Inno Setup 編譯：ISCC /DVersion=1.0.0 setup.iss
#ifndef Version
  #define Version "1.0.0"
#endif

[Setup]
AppId={{7C1B6C0E-6B0B-4E55-9C0B-2E6D5F3A9A41}
AppName=系統狀態
AppVersion={#Version}
AppPublisher=yfl25565
AppPublisherURL=https://github.com/yfl25565/desk-system-windows
DefaultDirName={autopf}\DeskSystem
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.17763
OutputDir=..\out
OutputBaseFilename=DeskSystemSetup
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\DeskSystem.exe
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no

[Languages]
Name: "zh"; MessagesFile: "ChineseTraditional.isl"

[Tasks]
Name: "startup"; Description: "開機時自動啟動"

[Files]
Source: "..\src\bin\Release\net48\DeskSystem.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\系統狀態"; Filename: "{app}\DeskSystem.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "DeskSystem"; ValueData: """{app}\DeskSystem.exe"""; Tasks: startup

[Run]
Filename: "{app}\DeskSystem.exe"; Description: "立即啟動"; Flags: nowait postinstall

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM DeskSystem.exe"; Flags: runhidden; RunOnceId: "Stop"

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\DeskSystem"

[Code]
// 更新時先關掉正在執行的舊版，不然檔案換不掉
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM DeskSystem.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(500);
  Result := '';
end;

// 程式自己的選單也能打開自動啟動，所以移除時一律清掉
procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usPostUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DeskSystem');
end;
