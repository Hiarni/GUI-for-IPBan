; GUI for IPBan - Setup (Inno Setup 6), nach dem Setup von Gimbo Covery
; Gebaut im GitHub-Workflow nach "dotnet publish":
;   iscc /DAppVersion=1.1.1 /DSourceDir=..\publish-setup installer\GuiForIPBan.iss
; (publish-setup braucht GuiForIPBan.exe, die DLLs daneben und LICENSE.txt, siehe build.yml)
; Ergebnis: setup-out\GUI-for-IPBan-Setup.exe (der Workflow benennt sie mit Version um).
; Die AppId ist fest (für Updates); dieselbe steht in app\src\GuiForIPBan.App\Services\InstallInfo.cs.
;
; Installiert nach "Programme" mit Administratorrechten, die nativen DLLs (WPF, SQLite) liegen neben der EXE statt im
; Temp-Ordner entpackt: nur dort ist der Autostart mit höchsten Rechten sicher. Updates aus dem Programm laden dieses
; Setup (signiert) und spielen es still ein (/VERYSILENT, /AppArgs=--minimized), siehe AppUpdate.RunSetup.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish-setup"
#endif
#define AppName "GUI for IPBan"
#define AppExe "GuiForIPBan.exe"
#define RepoUrl "https://github.com/Hiarni/GUI-for-IPBan"
#if Pos("-", AppVersion) > 0
  #define NumVersion Copy(AppVersion, 1, Pos("-", AppVersion) - 1)
#else
  #define NumVersion AppVersion
#endif

[Setup]
AppId={{5AE82F8B-DAE6-41E4-90FA-8D6E76E370C4}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Hiarni
AppPublisherURL=https://github.com/Hiarni
AppSupportURL={#RepoUrl}/issues
AppUpdatesURL={#RepoUrl}/releases
AppCopyright=Copyright (c) 2026 Hiarni
VersionInfoVersion={#NumVersion}
VersionInfoProductVersion={#NumVersion}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} Setup
VersionInfoCompany=Hiarni
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
WizardImageFile=installerWizard.bmp
WizardSmallImageFile=installerWizardSmall.bmp
SetupIconFile=..\app\src\GuiForIPBan.App\Assets\GuiForIPBan.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
OutputDir=..\setup-out
OutputBaseFilename=GUI-for-IPBan-Setup
Compression=lzma2/max
SolidCompression=yes
; Läuft das Programm noch, schließt Setup es über den Restart Manager (es speichert dabei seine Einstellungen)
CloseApplications=force
RestartApplications=no
ShowLanguageDialog=auto
LanguageDetectionMethod=uilanguage

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; Update aus dem Programm (AppUpdate.RunSetup, still): danach die neue Fassung wieder starten, auf Wunsch nur im Infobereich
Filename: "{app}\{#AppExe}"; Parameters: "--nach-update {param:AppArgs|}"; Flags: nowait; Check: WizardSilent

[UninstallRun]
; Autostart-Aufgabe aus den Einstellungen des Programms (Services\Autostart.cs) mit entfernen
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""GUI for IPBan"" /F"; Flags: runhidden; RunOnceId: "DelAutostart"

[UninstallDelete]
; Reste eines Updates aus dem Programm heraus (AppUpdate.cs: .exe.old/.exe.new, Download im Programmordner)
Type: files; Name: "{app}\{#AppExe}.old"
Type: files; Name: "{app}\{#AppExe}.new"
Type: files; Name: "{app}\.update-*"
Type: files; Name: "{app}\*.dll.old"
Type: files; Name: "{app}\*.dll.new"
