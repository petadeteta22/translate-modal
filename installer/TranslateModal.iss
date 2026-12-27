; Instalador oficial do Translate Modal (Inno Setup 7.1.1 — tema azul-obsidiana).
; Mesmo AppId entre versões: instala por cima da instalação anterior sem duplicar em Programas.
; Compilar:
;   "E:\Legend Online By Peta\Projeto\ferramentas\InnoSetup7\ISCC.exe" TranslateModal.iss /DAppFolder="..\publish_release" /DAppVer="1.2.1"

#ifndef AppVer
  #define AppVer "1.2.1"
#endif
#define AppExe "TranslateModal.exe"
#ifndef AppFolder
  #define AppFolder "..\publish_release"
#endif
#if !FileExists(AppFolder + "\" + AppExe)
  #error A pasta AppFolder não contém TranslateModal.exe
#endif

[Setup]
AppId={{9F4D2A17-3B8E-4C65-A2D1-7E6B8F41C309}
AppName=Translate Modal
AppVersion={#AppVer}
AppVerName=Translate Modal {#AppVer}
AppPublisher=Peta Legend
AppCopyright=© 2026 Peta Legend (MIT License)
AppPublisherURL=https://translate.legendclient.com.br
AppSupportURL=https://discord.gg/4gJs4uvGmK
AppUpdatesURL=https://github.com/petadeteta22/translate-modal/releases/latest
VersionInfoVersion={#AppVer}.0
VersionInfoCompany=Peta Legend
VersionInfoProductName=Translate Modal
VersionInfoProductVersion={#AppVer}
VersionInfoDescription=Instalador do Translate Modal
VersionInfoCopyright=© 2026 Peta Legend
DefaultDirName={localappdata}\Programs\TranslateModal
DefaultGroupName=Translate Modal
DisableProgramGroupPage=yes
DisableWelcomePage=no
DisableDirPage=no
UsePreviousAppDir=yes
UsePreviousTasks=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=out
OutputBaseFilename=TranslateModal-Setup-{#AppVer}
SetupIconFile=..\Assets\chibi-translate.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName=Translate Modal
WizardStyle=modern dark hidebevels includetitlebar
WizardBackColor=#090c12
WizardBackImageFile=artes\fundo-596.png,artes\fundo-994.png,artes\fundo-1272.png,artes\fundo-1630.png
WizardImageFile=artes\lateral-202.png,artes\lateral-336.png,artes\lateral-430.png,artes\lateral-534.png
WizardSmallImageFile=artes\selo-58.png,artes\selo-97.png,artes\selo-124.png,artes\selo-159.png
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
ShowLanguageDialog=auto
LanguageDetectionMethod=uilanguage

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Messages]
ptbr.WelcomeLabel1=Translate Modal {#AppVer}
en.WelcomeLabel1=Translate Modal {#AppVer}
es.WelcomeLabel1=Translate Modal {#AppVer}
tr.WelcomeLabel1=Translate Modal {#AppVer}
ptbr.WelcomeLabel2=Tradutor leve para Discord, WhatsApp e Facebook / Messenger.%n%nEscreva no seu idioma e aperte Enter para enviar traduzido. Para ler respostas, selecione o texto ou aperte F4.%n%nGrátis, sem conta e sem precisar de chave de API. Se já estiver instalado, ele será atualizado mantendo suas preferências.
en.WelcomeLabel2=Lightweight translator for Discord, WhatsApp, and Facebook / Messenger.%n%nWrite in your language and press Enter to send translated. Select text or press F4 to read replies.%n%nFree, no account, and no API key required. Existing installs are updated while keeping your preferences.
es.WelcomeLabel2=Traductor ligero para Discord, WhatsApp y Facebook / Messenger.%n%nEscribe en tu idioma y pulsa Enter para enviar traducido. Selecciona texto o pulsa F4 para leer respuestas.%n%nGratis, sin cuenta y sin clave API. Si ya está instalado, se actualizará manteniendo tus preferencias.
tr.WelcomeLabel2=Discord, WhatsApp ve Facebook / Messenger için hafif çevirmen.%n%nKendi dilinde yaz ve Enter'a basarak çevrilmiş gönder. Okumak için metni seç veya F4'e bas.%n%nÜcretsiz, hesapsız ve API anahtarsız. Kurulu sürüm varsa ayarların korunarak güncellenir.
ptbr.FinishedHeadingLabel=Tudo pronto
en.FinishedHeadingLabel=All set
es.FinishedHeadingLabel=Todo listo
tr.FinishedHeadingLabel=Her şey hazır
ptbr.FinishedLabel=O Translate Modal {#AppVer} foi instalado. Ele fica discretamente na bandeja do Windows e mostra o selo no canto do chat quando você abre Discord, WhatsApp ou Facebook.
en.FinishedLabel=Translate Modal {#AppVer} has been installed. It runs quietly in the Windows tray and shows a corner badge whenever Discord, WhatsApp, or Facebook is open.
es.FinishedLabel=Translate Modal {#AppVer} se ha instalado. Queda en la bandeja de Windows y muestra el icono en la esquina al abrir Discord, WhatsApp o Facebook.
tr.FinishedLabel=Translate Modal {#AppVer} kuruldu. Windows sistem tepsisinde sessizce bekler; Discord, WhatsApp veya Facebook açınca köşede görünür.
ptbr.FinishedLabelNoIcons=O Translate Modal {#AppVer} foi instalado.
en.FinishedLabelNoIcons=Translate Modal {#AppVer} has been installed.
es.FinishedLabelNoIcons=Translate Modal {#AppVer} se ha instalado.
tr.FinishedLabelNoIcons=Translate Modal {#AppVer} kuruldu.
es.ClickNext=Haz clic en Siguiente para continuar o en Cancelar para salir.
tr.ClickNext=Devam etmek için Sonraki'ye, çıkmak için İptal'e tıkla.

[CustomMessages]
ptbr.TaskStartup=Iniciar junto com o Windows (widget silencioso na bandeja)
en.TaskStartup=Start with Windows (quiet tray widget)
es.TaskStartup=Iniciar con Windows (widget silencioso en la bandeja)
tr.TaskStartup=Windows açılınca başlat (tepside sessiz widget)
ptbr.TaskStartupGroup=Comportamento:
en.TaskStartupGroup=Behavior:
es.TaskStartupGroup=Comportamiento:
tr.TaskStartupGroup=Davranış:
ptbr.Upgrade=O Translate Modal já está nesta pasta e será atualizado para a versão {#AppVer}.
en.Upgrade=Translate Modal is already here and will be updated to version {#AppVer}.
es.Upgrade=Translate Modal ya está aquí y se actualizará a la versión {#AppVer}.
tr.Upgrade=Translate Modal bu klasörde zaten var ve {#AppVer} sürümüne güncellenecek.
ptbr.LaunchNow=Abrir o Translate Modal agora
en.LaunchNow=Open Translate Modal now
es.LaunchNow=Abrir Translate Modal ahora
tr.LaunchNow=Translate Modal'ı şimdi aç

[Tasks]
Name: "startup"; Description: "{cm:TaskStartup}"; GroupDescription: "{cm:TaskStartupGroup}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#AppFolder}\TranslateModal.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppFolder}\README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppFolder}\NASIL-KULLANILIR.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Translate Modal"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\Translate Modal"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "TranslateModalApp"; ValueData: """{app}\{#AppExe}"" --background"; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchNow}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DirLabelDefault: String;

procedure UpdateDirLabel;
begin
  if FileExists(AddBackslash(WizardForm.DirEdit.Text) + '{#AppExe}') then
    WizardForm.SelectDirLabel.Caption := CustomMessage('Upgrade')
  else
    WizardForm.SelectDirLabel.Caption := DirLabelDefault;
end;

procedure DirEditChanged(Sender: TObject);
begin
  UpdateDirLabel;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectDir then
  begin
    if DirLabelDefault = '' then
    begin
      DirLabelDefault := WizardForm.SelectDirLabel.Caption;
      WizardForm.DirEdit.OnChange := @DirEditChanged;
    end;
    UpdateDirLabel;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  SettingsPath: String;
begin
  if (CurStep = ssPostInstall) and (not WizardIsTaskSelected('startup')) then
  begin
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'TranslateModalApp');
    SettingsPath := ExpandConstant('{app}\settings.json');
    if not FileExists(SettingsPath) then
      SaveStringToFile(SettingsPath, '{' + #13#10 + '  "StartWithWindows": false' + #13#10 + '}' + #13#10, False);
  end;
end;
