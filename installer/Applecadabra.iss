; Applecadabra installer — Inno Setup script (original).
; Point-and-click: pick components, click Install, done.
; Build on Windows:  ISCC.exe Applecadabra.iss
; Expects published binaries in ..\publish\<App>\ and signed driver
; packages in ..\publish\drivers\<Family>\ (see .github/workflows/build.yml).

#define AppName "Applecadabra"
#define AppVersion "0.1.0"
#define AppPublisher "Applecadabra Project"

[Setup]
AppId={{A91E4C20-3F2B-4D6A-9C1E-7B5A2D8F0E31}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={commonpf64}\Applecadabra
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputBaseFilename=Applecadabra-Setup-{#AppVersion}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
MinVersion=10.0.17763

[Components]
Name: "mouse"; Description: "Magic Mouse support"; Types: full custom
Name: "trackpad"; Description: "Magic Trackpad support"; Types: full custom
Name: "keyboard"; Description: "Magic Keyboard support"; Types: full custom

[Dirs]
Name: "{commonappdata}\Applecadabra"
Name: "{localappdata}\Applecadabra"

[Files]
; Service (always installed)
Source: "..\publish\Service\*"; DestDir: "{app}\Service"; Flags: recursesubdirs ignoreversion
; Tray apps
Source: "..\publish\Mouse\*"; DestDir: "{app}\Mouse"; Components: mouse; Flags: recursesubdirs ignoreversion
Source: "..\publish\Trackpad\*"; DestDir: "{app}\Trackpad"; Components: trackpad; Flags: recursesubdirs ignoreversion
Source: "..\publish\Keyboard\*"; DestDir: "{app}\Keyboard"; Components: keyboard; Flags: recursesubdirs ignoreversion
; Public test-signing certificate (dev builds): trust this in Local
; Machine Trusted Root + Trusted Publishers on the test PC, with
; Secure Boot off and testsigning on, or the drivers will not load.
Source: "..\publish\Applecadabra-TestSigning.cer"; DestDir: "{app}"; Flags: ignoreversion
; One-click setup: trusts the cert, enables test-signing, installs
; drivers, finishes itself after the restart. Double-click the .bat.
Source: "Setup-Applecadabra.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "Setup-Applecadabra.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "Undo-Applecadabra-Setup.bat"; DestDir: "{app}"; Flags: ignoreversion
; Driver packages (INF + SYS + CAT, test-signed in CI)
Source: "..\publish\drivers\Mouse\*"; DestDir: "{app}\drivers\Mouse"; Components: mouse; Flags: recursesubdirs ignoreversion
Source: "..\publish\drivers\Trackpad\*"; DestDir: "{app}\drivers\Trackpad"; Components: trackpad; Flags: recursesubdirs ignoreversion
Source: "..\publish\drivers\Keyboard\*"; DestDir: "{app}\drivers\Keyboard"; Components: keyboard; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{commonprograms}\Applecadabra Setup (run this first)"; Filename: "{app}\Setup-Applecadabra.bat"; WorkingDir: "{app}"
Name: "{autodesktop}\Applecadabra Setup (run this first)"; Filename: "{app}\Setup-Applecadabra.bat"; WorkingDir: "{app}"
Name: "{commonprograms}\Applecadabra Mouse"; Filename: "{app}\Mouse\Applecadabra.Mouse.exe"; Components: mouse
Name: "{commonprograms}\Applecadabra Trackpad"; Filename: "{app}\Trackpad\Applecadabra.Trackpad.exe"; Components: trackpad
Name: "{commonprograms}\Applecadabra Keyboard"; Filename: "{app}\Keyboard\Applecadabra.Keyboard.exe"; Components: keyboard
Name: "{autodesktop}\Applecadabra Mouse"; Filename: "{app}\Mouse\Applecadabra.Mouse.exe"; Components: mouse
Name: "{autodesktop}\Applecadabra Trackpad"; Filename: "{app}\Trackpad\Applecadabra.Trackpad.exe"; Components: trackpad
Name: "{autodesktop}\Applecadabra Keyboard"; Filename: "{app}\Keyboard\Applecadabra.Keyboard.exe"; Components: keyboard

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Applecadabra"; Flags: uninsdeletekeyifempty
Root: HKLM; Subkey: "SOFTWARE\Applecadabra\Driver"; Flags: uninsdeletekeyifempty

[Run]
; Register + start the elevated service, install selected drivers,
; create autostart entries, then launch the apps.
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--install"; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "start ""Applecadabra Service"""; Flags: runhidden waituntilterminated
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--install-driver Mouse"; Components: mouse; Flags: runhidden waituntilterminated
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--install-driver Trackpad"; Components: trackpad; Flags: runhidden waituntilterminated
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--install-driver Keyboard"; Components: keyboard; Flags: runhidden waituntilterminated
Filename: "{app}\Mouse\Applecadabra.Mouse.exe"; Parameters: "-CreateAutoStart"; Components: mouse; Flags: runhidden waituntilterminated
Filename: "{app}\Trackpad\Applecadabra.Trackpad.exe"; Parameters: "-CreateAutoStart"; Components: trackpad; Flags: runhidden waituntilterminated
Filename: "{app}\Keyboard\Applecadabra.Keyboard.exe"; Parameters: "-CreateAutoStart"; Components: keyboard; Flags: runhidden waituntilterminated
Filename: "{app}\Setup-Applecadabra.bat"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent; Description: "Run one-click setup (trust certificate, test-signing, drivers)"
Filename: "{app}\Mouse\Applecadabra.Mouse.exe"; Components: mouse; Flags: nowait postinstall skipifsilent; Description: "Start Applecadabra Mouse"
Filename: "{app}\Trackpad\Applecadabra.Trackpad.exe"; Components: trackpad; Flags: nowait postinstall skipifsilent; Description: "Start Applecadabra Trackpad"
Filename: "{app}\Keyboard\Applecadabra.Keyboard.exe"; Components: keyboard; Flags: nowait postinstall skipifsilent; Description: "Start Applecadabra Keyboard"

[UninstallRun]
Filename: "sc.exe"; Parameters: "stop ""Applecadabra Service"""; Flags: runhidden waituntilterminated; RunOnceId: "StopSvc"
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--uninstall-driver Mouse"; Flags: runhidden waituntilterminated; RunOnceId: "DrvMouse"
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--uninstall-driver Trackpad"; Flags: runhidden waituntilterminated; RunOnceId: "DrvTrackpad"
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--uninstall-driver Keyboard"; Flags: runhidden waituntilterminated; RunOnceId: "DrvKeyboard"
Filename: "{app}\Service\Applecadabra.Service.exe"; Parameters: "--uninstall"; Flags: runhidden waituntilterminated; RunOnceId: "UninstallSvc"
