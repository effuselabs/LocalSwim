; Built by build.ps1, which puts every file in "stage" first. Needs an administrator, for two reasons: only one can change
; the installed programs afterwards, and only one can add the firewall rules.
#ifndef Version
  #define Version "0.0.0"
#endif

[Setup]
AppId={{7B0C1F62-5C2B-4C4E-9B7B-2E6E5F0E6D11}
AppName=LocalSwim
AppVersion={#Version}
AppPublisher=Jeremy of Effuse Labs and Denny Muljadi
AppPublisherURL=https://github.com/effuselabs/LocalSwim
DefaultDirName={autopf}\LocalSwim
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
LicenseFile=stage\LICENSE.txt
OutputDir=out
OutputBaseFilename=LocalSwim-setup
SetupIconFile=..\src\LocalSwim.App\Assets\LocalSwim.ico
UninstallDisplayIcon={app}\LocalSwim.exe
WizardStyle=modern
CloseApplications=yes
Compression=lzma2
SolidCompression=yes

[Messages]
WelcomeLabel2=This installs LocalSwim {#Version}, an early test version.%n%nIt works without the internet. Setup adds Windows Firewall rules that keep it that way. Only the model download uses the internet, and only when you start it.

[InstallDelete]
; So a file that a new version no longer has does not stay behind.
Type: files; Name: "{app}\*.dll"
Type: files; Name: "{app}\*.json"
Type: filesandordirs; Name: "{app}\engine"
Type: filesandordirs; Name: "{app}\licenses"

[Files]
Source: "stage\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\LocalSwim"; Filename: "{app}\LocalSwim.exe"

[Run]
Filename: "{app}\LocalSwim.exe"; Description: "Open LocalSwim"; Flags: postinstall nowait skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{app}\localswim-setup.exe"; Parameters: "remove"; Flags: runhidden waituntilterminated; RunOnceId: "FirewallRules"

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if CurStep = ssPostInstall then
    if not Exec(ExpandConstant('{app}\localswim-setup.exe'), 'block-internet', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
      SuppressibleMsgBox('Setup could not block LocalSwim''s internet access. LocalSwim will ask you to try again before it does anything.', mbError, MB_OK, IDOK);
end;

{ The model is in the folder of the person who downloaded it, and another administrator may be uninstalling. }
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Models: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Models := ExpandConstant('{localappdata}\LocalSwim');
  if DirExists(Models) then
    if SuppressibleMsgBox('Delete the downloaded model as well? It takes up about 2.5 GB.', mbConfirmation, MB_YESNO, IDNO) = IDYES then
      DelTree(Models, True, True, True);
end;
