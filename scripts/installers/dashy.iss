; The setup program for Windows, made with Inno Setup by windows.ps1. For the current user, without administrator rights.
; It uses the folder of scripts\install.ps1, so it also takes over an installation made from the source.

[Setup]
AppId={{6B0E7C52-3C0B-4E0B-9B54-1D9B7C6F2A41}
AppName=Dashy
AppVersion={#Version}
AppVerName=Dashy {#Version}
AppPublisher=Olavo Mello
AppPublisherURL=https://olavomello.github.io/dashy-desktop-notch/
AppSupportURL=https://github.com/olavomello/dashy-desktop-notch/issues
VersionInfoVersion={#Version}
DefaultDirName={localappdata}\Programs\Dashy
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=force
RestartApplications=no
OutputDir={#Output}
OutputBaseFilename=Dashy-Windows-Setup
SetupIconFile={#Root}\src\Dashy.App\Dashy.ico
UninstallDisplayIcon={app}\Dashy.exe
UninstallDisplayName=Dashy
WizardStyle=modern
WizardSmallImageFile={#Root}\src\Dashy.App\Assets\Mascot\01\Neutral.png
Compression=lzma2/max
SolidCompression=yes

[Messages]
ReadyLabel1=Dashy is ready to install, only for you.
ReadyLabel2b=Click Install. If Dashy is open, it closes for a moment. Your settings and tasks are kept.
FinishedLabel=Dashy is at the top of your screen. Point at it to open it. To exit, use its icon near the clock.

[InstallDelete]
; From here on this program looks after the folder, not scripts\install.ps1.
Type: files; Name: "{app}\.dashy-install"

[Files]
Source: "{#App}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\Dashy"; Filename: "{app}\Dashy.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\Dashy.exe"; Description: "Open Dashy"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Takes Dashy out of the settings of the connected agents.
Filename: "{app}\Dashy.exe"; Parameters: "agent-disconnect"; RunOnceId: "Agents"

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

{ Only the copy in this folder, never another program with the same name. }
procedure CloseDashy;
var
  Locator, Service, Found, Process: Variant;
  I: Integer;
  Path: String;
begin
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Path := ExpandConstant('{app}');
    StringChangeEx(Path, '\', '\\', True);
    StringChangeEx(Path, '''', '\''', True);
    Found := Service.ExecQuery('SELECT * FROM Win32_Process WHERE ExecutablePath = ''' + Path + '\\Dashy.exe''');
    for I := 0 to Found.Count - 1 do
    begin
      Process := Found.ItemIndex(I);
      Process.Terminate();
    end;
    if Found.Count > 0 then
      Sleep(1000);
  except
    Log('Could not close Dashy: ' + GetExceptionMessage);
  end;
end;

{ Dashy updates itself with this program and asks for OPEN=1. It also opens again when the update fails. }
procedure DeinitializeSetup;
var
  Code: Integer;
  Dashy: String;
begin
  Dashy := ExpandConstant('{localappdata}\Programs\Dashy\Dashy.exe');
  if (ExpandConstant('{param:OPEN|0}') = '1') and FileExists(Dashy) then
    Exec(Dashy, '', ExtractFileDir(Dashy), SW_SHOWNORMAL, ewNoWait, Code);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command: String;
begin
  if Step <> usUninstall then
    Exit;

  CloseDashy;
  if RegQueryStringValue(HKCU, RunKey, 'Dashy', Command) and (CompareText(Command, ExpandConstant('"{app}\Dashy.exe"')) = 0) then
    RegDeleteValue(HKCU, RunKey, 'Dashy');
end;
