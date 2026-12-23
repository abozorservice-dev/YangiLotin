; Official Inno Setup 6 installer script for YangiLotin

#define MyAppName "YangiLotin"
#define MyAppVersion "1.0.1"
#define MyAppPublisher "YangiLotin"
#define MyAppURL "https://github.com/abozorservice-dev/YangiLotin"
#define MyAppExeName "YangiLotin.exe"

[Setup]
AppId={{8F9D4C2A-61E4-4B73-9C45-7A2E3F9812D0}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\..\dist
OutputBaseFilename=YangiLotin-Setup
SetupIconFile=..\..\assets\windows\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
WizardStyle=modern
WizardImageFile=..\..\assets\windows\wizard_sidebar.bmp
WizardSmallImageFile=..\..\assets\windows\wizard_small.bmp
Compression=lzma2
SolidCompression=yes
AppMutex=Local\YangiLotinSingleInstance
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
SetupWindowTitle=YangiLotin o‘rnatish
WelcomeLabel1=YangiLotin
WelcomeLabel2=Yangi o‘zbek lotin alifbosi (o' -> ö, g' -> ğ, sh -> ş, ch -> ç).%n%nDavom etish uchun «Keyingi» tugmasini bosing.
ButtonNext=&Keyingi >
ButtonBack=< &Orqaga
ButtonInstall=&O‘rnatish
ButtonFinish=&Tugatish
ButtonCancel=Bekor qilish
SelectTasksLabel2=Qo‘shimcha sozlamalarni tanlang:
ReadyLabel1=O‘rnatishga tayyor
ReadyLabel2a=YangiLotin kompyuteringizga o‘rnatiladi. Boshlash uchun «O‘rnatish» tugmasini bosing.
FinishedHeadingLabel=Tayyor!
FinishedLabel=YangiLotin kompyuteringizga muvaffaqiyatli o‘rnatildi.

[Tasks]
Name: "desktopicon"; Description: "Ish stolida (Desktop) yorliq yaratish"; Flags: checkedonce
Name: "autostart"; Description: "Windows bilan birga ishga tushsin"; Flags: checkedonce

[Files]
Source: "..\..\dist\YangiLotin.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "YangiLotin"; ValueData: """{app}\{#MyAppExeName}"" /tray"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "YangiLotin ni hozir ishga tushirish"; Flags: nowait postinstall skipifsilent
