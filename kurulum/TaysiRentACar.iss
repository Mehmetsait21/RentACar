; TAYŞİ Rent a Car kurulum betiği (Inno Setup 6)
; Önce uygulama yayınlanır, sonra bu betik derlenir (adımlar README.md içinde).
; Başka klasör için: ISCC /DYayinKlasoru="D:\..." /DCiktiKlasoru="D:\..." kurulum\TaysiRentACar.iss

#define UygulamaAdi "TAYŞİ Rent a Car"
#define Surum "1.0.0"
#define ExeAdi "RentACar.exe"

#ifndef YayinKlasoru
  #define YayinKlasoru "C:\Yayin\RentACar-x64"
#endif
#ifndef CiktiKlasoru
  #define CiktiKlasoru "C:\Yayin\Kurulum"
#endif

[Setup]
; AppId değişmemeli: yeni sürüm, eski kurulumu bu kimlikle tanıyıp üzerine kurar
AppId={{7C1E5B0A-3D64-4F2B-9A58-6E0D2B7F41C3}
AppName={#UygulamaAdi}
AppVersion={#Surum}
AppVerName={#UygulamaAdi} {#Surum}
AppPublisher={#UygulamaAdi}
VersionInfoVersion={#Surum}
; Yönetici izni istenmez; program kullanıcının kendi klasörüne kurulur
; ({autopf} burada %LocalAppData%\Programs demektir)
PrivilegesRequired=lowest
DefaultDirName={autopf}\TaysiRentACar
DisableProgramGroupPage=yes
; 64 bit Windows 10 (1607) ve sonrası; .NET 9'un desteklediği en eski sürüm
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.14393
SetupIconFile=..\RentACar\uygulama.ico
UninstallDisplayIcon={app}\{#ExeAdi}
UninstallDisplayName={#UygulamaAdi}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir={#CiktiKlasoru}
OutputBaseFilename=TaysiRentACar-Kurulum

[Languages]
Name: "turkce"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Veritabanı ve hata ayıklama dosyaları yanlışlıkla yayında kalsa bile pakete girmez
Source: "{#YayinKlasoru}\*"; DestDir: "{app}"; Excludes: "*.db,*.db-wal,*.db-shm,*.pdb,NOTLARIM.*"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#UygulamaAdi}"; Filename: "{app}\{#ExeAdi}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#UygulamaAdi}"; Filename: "{app}\{#ExeAdi}"; WorkingDir: "{app}"; Tasks: masaustu

[Run]
Filename: "{app}\{#ExeAdi}"; Description: "{cm:LaunchProgram,{#UygulamaAdi}}"; Flags: nowait postinstall skipifsilent

; [UninstallDelete] bölümü bilerek yok: kaldırma yalnızca kurulan dosyaları siler.
; Kullanıcının kayıtları (%LocalAppData%\TaysiRentACar) bilgisayarda kalır.
