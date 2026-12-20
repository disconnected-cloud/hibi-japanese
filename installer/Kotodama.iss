; Установщик Hibi (Inno Setup 6; до 1.2 программа называлась Kotodama). Собирается скриптом build-installer.cmd из папки release\Hibi (её делает publish-all.cmd).
; Установка для текущего пользователя, без прав администратора; данные хранятся в %AppData%\Matsubakira.

#define AppName "Hibi"
#define AppVersion "1.3.0"
#define AppExe "Hibi.exe"

[Setup]
AppId={{6E2B4C1A-3F7D-4B8E-9A51-7C0D2E4F6A13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Hibi
AppPublisherURL=https://github.com/disconnected-cloud/hibi-japanese
AppSupportURL=https://github.com/disconnected-cloud/hibi-japanese/issues
AppUpdatesURL=https://github.com/disconnected-cloud/hibi-japanese/releases
; прошлую папку выбирает GetAppDir: установка поверх Kotodama переезжает из ...\Kotodama в ...\Hibi
DefaultDirName={code:GetAppDir}
UsePreviousAppDir=no
DefaultGroupName=Hibi
UsePreviousGroup=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\release
OutputBaseFilename=Hibi-Setup-{#AppVersion}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Types]
Name: "full"; Description: "Всё сразу: программа, голоса и распознавание речи"
Name: "compact"; Description: "Только программа (голоса и модель можно скачать потом из программы)"
Name: "custom"; Description: "Выбрать самому"; Flags: iscustom

[Components]
Name: "main"; Description: "Hibi"; Types: full compact custom; Flags: fixed
; Голоса VOICEVOX: у каждого персонажа свои условия, распространять файлы голосов в установщике нельзя без проверки
; лицензии — поэтому они скачиваются с официального GitHub VOICEVOX при первом запуске программы (с проверкой SHA-256)
Name: "voices"; Description: "Голоса VOICEVOX — японская озвучка без интернета (~330 МБ, скачаются при первом запуске)"; Types: full
Name: "asr"; Description: "Модель распознавания речи Whisper small (190 МБ) — проверка произношения сразу"; Types: full; ExtraDiskSpaceRequired: 190085487

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Ярлыки:"
Name: "autostart"; Description: "Запускать вместе с Windows (напоминания и слово дня)"; GroupDescription: "Дополнительно:"; Flags: unchecked

[Files]
; Сборка без файла-метки portable (данные — в профиле пользователя)
Source: "..\release\Hibi\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; ярлыки времён Kotodama
Type: filesandordirs; Name: "{userprograms}\Kotodama"
Type: files; Name: "{userdesktop}\Kotodama.lnk"
; до 1.2.1 программа была Kotodama.exe
Type: files; Name: "{app}\Kotodama.exe"
Type: files; Name: "{app}\Kotodama.dll"
Type: files; Name: "{app}\Kotodama.pdb"
Type: files; Name: "{app}\Kotodama.deps.json"
Type: files; Name: "{app}\Kotodama.runtimeconfig.json"

[Icons]
Name: "{group}\Hibi"; Filename: "{app}\{#AppExe}"
Name: "{group}\Удалить Hibi"; Filename: "{uninstallexe}"
Name: "{userdesktop}\Hibi"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Hibi"; ValueData: """{app}\{#AppExe}"""; Tasks: autostart; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Kotodama"; Flags: deletevalue

[Dirs]
Name: "{userappdata}\Matsubakira\models"; Components: asr

[Run]
Filename: "{app}\{#AppExe}"; Description: "Запустить Hibi"; Flags: nowait postinstall skipifsilent

[Code]
var
  DownloadPage: TDownloadWizardPage;
  OldDir: String;

// Папка прошлой установки (тот же AppId); называлась Kotodama — ставим в соседнюю Hibi, старую удаляем после установки
function GetAppDir(Param: String): String;
var
  Prev: String;
begin
  Result := ExpandConstant('{localappdata}\Programs\Hibi');
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{6E2B4C1A-3F7D-4B8E-9A51-7C0D2E4F6A13}_is1', 'Inno Setup: App Path', Prev) and (Prev <> '') then
  begin
    Prev := RemoveBackslash(Prev);
    if CompareText(ExtractFileName(Prev), 'Kotodama') = 0 then
    begin
      OldDir := Prev;
      Result := AddBackslash(ExtractFileDir(Prev)) + 'Hibi';
    end
    else
      Result := Prev;
  end;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage('Загрузка', 'Скачиваю модель распознавания речи…', nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Model: String;
begin
  Result := True;
  if (CurPageID = wpReady) and WizardIsComponentSelected('asr') then
  begin
    Model := ExpandConstant('{userappdata}\Matsubakira\models\ggml-small-q5_1.bin');
    if not FileExists(Model) then
    begin
      DownloadPage.Clear;
      // SHA-256 из таблицы программы (Downloader.Sha256): подменённый файл не установится
      DownloadPage.Add('https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin', 'ggml-small-q5_1.bin', 'ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb');
      DownloadPage.Show;
      try
        try
          DownloadPage.Download;
          ForceDirectories(ExtractFileDir(Model));
          if not FileCopy(ExpandConstant('{tmp}\ggml-small-q5_1.bin'), Model, False) then
            MsgBox('Не удалось сохранить модель. Её можно скачать позже в программе.', mbInformation, MB_OK);
        except
          MsgBox('Модель не скачалась (' + GetExceptionMessage + '). Её можно скачать позже в программе: Настройки → Микрофон.', mbInformation, MB_OK);
        end;
      finally
        DownloadPage.Hide;
      end;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  // старая папка Kotodama: программа уже в новой; папку с данными портативной версии не трогаем
  if (CurStep = ssPostInstall) and (OldDir <> '') and DirExists(OldDir)
     and (CompareText(OldDir, RemoveBackslash(ExpandConstant('{app}'))) <> 0)
     and not FileExists(OldDir + '\portable') and not DirExists(OldDir + '\data') then
    DelTree(OldDir, True, True, True);
  // метка для программы: при первом запуске она сама поставит рекомендуемые голоса VOICEVOX в фоне
  if (CurStep = ssPostInstall) and WizardIsComponentSelected('voices') then
  begin
    ForceDirectories(ExpandConstant('{userappdata}\Matsubakira'));
    SaveStringToFile(ExpandConstant('{userappdata}\Matsubakira\install-voicevox'), 'recommended', False);
  end;
end;
