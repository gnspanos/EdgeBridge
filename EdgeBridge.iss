#define Version "1.1.1"
#define Repo "https://github.com/gnspanos/EdgeBridge"
[Setup]
AppId={{9D36CCB4-6516-45A1-9F32-E9A525F70F8F}
AppName=EdgeBridge
AppVersion={#Version}
AppPublisher=gnspanos
AppPublisherURL={#Repo}
AppSupportURL={#Repo}/issues
AppUpdatesURL={#Repo}/releases/latest
VersionInfoVersion={#Version}.0
VersionInfoDescription=EdgeBridge Setup
SetupIconFile=EdgeBridge.ico
UninstallDisplayIcon={app}\EdgeBridge.exe
DefaultDirName={localappdata}\Programs\EdgeBridge
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
SetupArchitecture=x64
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
WizardStyle=modern dynamic
Compression=lzma2
SolidCompression=yes
OutputDir=dist
OutputBaseFilename=EdgeBridge-{#Version}-Setup-x64
CloseApplications=no
RestartApplications=no
AlwaysRestart=no
SetupMutex=Local\EdgeBridge.Install.9D5982
UninstallDisplayName=EdgeBridge

[Tasks]
Name: "desktop"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "EdgeBridge.exe"; DestDir: "{app}"
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "NOTICE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "dashboard.png"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\EdgeBridge"; Filename: "{app}\EdgeBridge.exe"
Name: "{userdesktop}\EdgeBridge"; Filename: "{app}\EdgeBridge.exe"; Tasks: desktop

[Run]
Filename: "{app}\EdgeBridge.exe"; Description: "Open EdgeBridge"; Flags: nowait postinstall skipifsilent; Check: CanOpen

[Code]
const
  DriverKey = 'SYSTEM\CurrentControlSet\Services\ViGEmBus';
  DriverFile = 'ViGEmBus_1.22.0_x64_x86_arm64.exe';
  DriverURL = 'https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/' + DriverFile;
  DriverHash = '89220a7865076b342892f98865f3499fb7c4cfd673159e89d352c360fd014c6a';
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunName = 'EdgeBridge.SilverPalace';
  DashboardMutex = 'Local\EdgeBridge.USB.9D5982';
  WatchMutex = 'Local\EdgeBridge.Watch.1';
var
  DriverPage: TDownloadWizardPage;
  DriverRestart, ResumeWatcher, WasWatching: Boolean;
  OriginalRun: String;

function HasDriver: Boolean;
begin
  Result := RegKeyExists(HKLM64, DriverKey);
end;

function CanOpen: Boolean;
begin
  Result := not DriverRestart;
end;

function GetCustomSetupExitCode: Integer;
begin
  Result := 0;
  if DriverRestart then Result := 3010;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and DriverRestart then
    WizardForm.FinishedLabel.Caption := 'EdgeBridge is installed. Windows requested a restart to finish setting up ViGEmBus. Restart when convenient before using Xbox output.';
end;

function InitializeSetup: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= 528040);
  if not Result then
    SuppressibleMsgBox('Install .NET Framework 4.8 or newer and run Setup again.', mbError, MB_OK, IDOK);
end;

procedure InitializeWizard;
begin
  DriverPage := CreateDownloadPage('Setting up Xbox controller support',
    'Downloading ViGEmBus 1.22.0 from the developer and checking its SHA-256 hash.', nil);
  DriverPage.ShowBaseNameInsteadOfUrl := True;
end;

function UpdateReadyMemo(Space, NL, UserInfo, DirInfo, TypeInfo, ComponentsInfo,
                         GroupInfo, TasksInfo: String): String;
begin
  Result := 'EdgeBridge {#Version} for Windows x64' + NL + Space + ExpandConstant('{app}') + NL + NL;
  if HasDriver then
    Result := Result + 'ViGEmBus is already installed. Setup will keep your existing driver.'
  else
    Result := Result + 'Xbox output requires ViGEmBus. Setup will download and verify the final release (1.22.0) from GitHub.' +
      NL + NL + 'Windows will ask for administrator approval for Nefarius Software Solutions e.U. This system driver is retired and no longer maintained.';
  Result := Result + NL + NL + 'Removing EdgeBridge later will keep the driver for other apps.';
  if TasksInfo <> '' then Result := Result + NL + NL + TasksInfo;
end;

function CheckDriver: String;
var
  StartMode: Cardinal;
begin
  Result := '';
  if not HasDriver then
    Result := 'Windows has not registered ViGEmBus. Restart Windows and retry Setup.'
  else if RegQueryDWordValue(HKLM64, DriverKey, 'Start', StartMode) and (StartMode = 4) then
    Result := 'The existing ViGEmBus driver is disabled. Enable or repair it before continuing.'
  else if not FileExists(ExpandConstant('{sys}\drivers\ViGEmBus.sys')) then
    Result := 'Windows registered ViGEmBus but its driver file is missing. Repair ViGEmBus and retry Setup.';
end;

function EnsureDriver: String;
var
  Code: Integer;
  Path: String;
begin
  Result := '';
  if HasDriver then begin
    Log('ViGEmBus present. Skipping download and driver setup.');
    Result := CheckDriver;
    exit;
  end;
  DriverPage.Clear;
  DriverPage.Add(DriverURL, DriverFile, DriverHash);
  DriverPage.Show;
  try
    try
      DriverPage.Download;
    except
      Result := 'Could not download or verify ViGEmBus. Check your connection and retry, or install the official driver separately.' + #13#10 + GetExceptionMessage;
      exit;
    end;
  finally
    DriverPage.Hide;
  end;
  if HasDriver then begin
    Result := CheckDriver;
    exit;
  end;
  Path := ExpandConstant('{tmp}\') + DriverFile;
  if CompareText(GetSHA256OfFile(Path), DriverHash) <> 0 then begin
    Result := 'Driver verification failed. Setup did not run the downloaded file.';
    exit;
  end;
  Log('Verified ViGEmBus 1.22.0. Requesting administrator approval.');
  WizardForm.PreparingLabel.Caption := 'Installing ViGEmBus. Approve the Windows prompt to continue.';
  if not ShellExec('runas', Path, '/exenoui /qn /norestart', ExpandConstant('{tmp}'),
                   SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then begin
    Result := 'Driver setup did not start. ' + SysErrorMessage(Code) + ' Retry Setup to enable Xbox output.';
    exit;
  end;
  Log(Format('ViGEmBus installer exit code %d', [Code]));
  if Code = 3010 then
    DriverRestart := True
  else if Code <> 0 then
    Result := Format('ViGEmBus setup returned code %d. Restart Windows or repair the driver, then try again.', [Code])
  else
    Result := CheckDriver;
end;

{ Only pause a watcher registered to this exact installation. The watcher checks
  its own Run value every 1.5 seconds and exits when the value is removed. }
function PauseWatcher: Boolean;
var
  I: Integer;
begin
  Result := True;
  if not RegQueryStringValue(HKCU, RunKey, RunName, OriginalRun) then exit;
  if CompareText(OriginalRun, '"' + ExpandConstant('{app}\EdgeBridge.exe') + '" --watch') <> 0 then exit;
  WasWatching := CheckForMutexes(WatchMutex);
  Result := RegDeleteValue(HKCU, RunKey, RunName);
  if not Result then exit;
  ResumeWatcher := True;
  for I := 1 to 60 do begin
    if not CheckForMutexes(WatchMutex) then exit;
    Sleep(100);
  end;
  Result := not CheckForMutexes(WatchMutex);
end;

procedure RestoreWatcher;
var
  Code: Integer;
begin
  if not ResumeWatcher then exit;
  if RegValueExists(HKCU, RunKey, RunName) then exit;
  if RegWriteStringValue(HKCU, RunKey, RunName, OriginalRun) then begin
    ResumeWatcher := False;
    if WasWatching and not CheckForMutexes(WatchMutex) then
      if not Exec(ExpandConstant('{app}\EdgeBridge.exe'), '--watch', ExpandConstant('{app}'),
                  SW_HIDE, ewNoWait, Code) then Log('Watcher will resume at next sign-in.');
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if CheckForMutexes(DashboardMutex) then begin
    Result := 'Close the EdgeBridge dashboard and finish any active game session, then retry.';
    exit;
  end;
  Result := EnsureDriver;
  if Result <> '' then exit;
  if not PauseWatcher then begin
    RestoreWatcher;
    Result := 'Exit the EdgeBridge tray watcher and retry Setup.';
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then RestoreWatcher;
end;

procedure DeinitializeSetup;
begin
  RestoreWatcher;
end;

function InitializeUninstall: Boolean;
begin
  Result := not CheckForMutexes(DashboardMutex);
  if not Result then
    SuppressibleMsgBox('Close the EdgeBridge dashboard before uninstalling.', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then begin
    if not PauseWatcher then begin
      RestoreWatcher;
      RaiseException('Exit the EdgeBridge tray watcher and retry uninstalling.');
    end;
  end;
end;
