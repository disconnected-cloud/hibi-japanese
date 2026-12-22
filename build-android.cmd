@echo off
rem Hibi для Android: APK (arm64, AOT) в release\Hibi-android.apk
rem Нужны: .NET 10 с workload android (dotnet workload install android), Android SDK и JDK 17+.
rem Пути можно задать переменными ANDROID_SDK и JAVA_SDK; по умолчанию — D:\Android\sdk и D:\Android\jdk.
rem Подпись: по умолчанию ключ %USERPROFILE%\.hibi\hibi-android.keystore — копия того, которым подписаны прежние APK.
rem Только с тем же ключом новый APK встаёт поверх старого; с другим Android велит удалить Hibi вместе с прогрессом.
rem Храни копию ключа вне компьютера (облако, флешка). Свой ключ: set HIBI_SIGN=-p:HibiKeyStore=путь -p:HibiKeyPass=пароль -p:HibiKeyAlias=имя
setlocal
chcp 65001 >nul
if "%HIBI_KEY%"=="" set HIBI_KEY=%USERPROFILE%\.hibi\hibi-android.keystore
if not defined HIBI_SIGN if exist "%HIBI_KEY%" set HIBI_SIGN=-p:HibiKeyStore="%HIBI_KEY%" -p:HibiKeyPass=android -p:HibiKeyAlias=androiddebugkey
if not defined HIBI_SIGN echo ВНИМАНИЕ: нет ключа %HIBI_KEY% — APK подписан отладочным ключом этого компьютера и может не встать поверх прежнего
if "%ANDROID_SDK%"=="" set ANDROID_SDK=D:\Android\sdk
if "%JAVA_SDK%"=="" set JAVA_SDK=D:\Android\jdk
cd /d "%~dp0android"
dotnet publish -c Release -f net10.0-android -p:AndroidSdkDirectory="%ANDROID_SDK%" -p:JavaSdkDirectory="%JAVA_SDK%" %HIBI_SIGN% -o bin\publish || exit /b 1
if not exist "%~dp0release" mkdir "%~dp0release"
for %%f in (bin\publish\*-Signed.apk) do copy /y "%%f" "%~dp0release\Hibi-android.apk" >nul
echo Готово: release\Hibi-android.apk
