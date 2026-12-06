; PadNav installer (Inno Setup 6). Built by build/package.ps1 and the release workflow:
;   ISCC /DAppVersion=0.1.0 /DNumericVersion=0.1.0.0 /DSourceDir=<publish folder> /DOutputDir=<folder> installer\PadNav.iss

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif
#ifndef NumericVersion
  #define NumericVersion "0.0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish\PadNav"
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts"
#endif

[Setup]
AppId={{6F0D4C2B-8B1E-4E5A-9C3D-7A2F1B6E4D90}
AppName=PadNav
AppVersion={#AppVersion}
AppVerName=PadNav {#AppVersion}
AppPublisher=PadNav contributors
AppPublisherURL=https://github.com/aaditya420/PadNav
AppSupportURL=https://github.com/aaditya420/PadNav/issues
AppUpdatesURL=https://github.com/aaditya420/PadNav/releases
VersionInfoVersion={#NumericVersion}
VersionInfoProductName=PadNav
VersionInfoDescription=PadNav setup
DefaultDirName={autopf}\PadNav
DisableProgramGroupPage=yes
; The logon task runs PadNav with highest privileges, which needs admin to register.
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir={#OutputDir}
OutputBaseFilename=PadNav-{#AppVersion}-setup
SetupIconFile=..\src\PadNav\Assets\padnav.ico
UninstallDisplayIcon={app}\PadNav.exe
UninstallDisplayName=PadNav
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; PadNav is stopped by [Code] below, so the Restart Manager isn't needed.
CloseApplications=no

[Tasks]
Name: "autostart"; Description: "Start PadNav when I sign in (with admin rights, so it can also control admin windows)"; GroupDescription: "Startup:"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\PadNav"; Filename: "{app}\PadNav.exe"
Name: "{autodesktop}\PadNav"; Filename: "{app}\PadNav.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\PadNav.exe"; Parameters: "--install-autostart"; StatusMsg: "Setting up autostart..."; Flags: runhidden waituntilterminated; Tasks: autostart
Filename: "{app}\PadNav.exe"; Parameters: "--uninstall-autostart"; Flags: runhidden waituntilterminated; Tasks: not autostart
Filename: "{app}\PadNav.exe"; Description: "Start PadNav now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\PadNav.exe"; Parameters: "--exit"; Flags: runhidden waituntilterminated; RunOnceId: "StopPadNav"
Filename: "{app}\PadNav.exe"; Parameters: "--uninstall-autostart"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveAutostart"

[Code]
// Stop a running copy before files are replaced (upgrades).
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\PadNav.exe')) then
    Exec(ExpandConstant('{app}\PadNav.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;
