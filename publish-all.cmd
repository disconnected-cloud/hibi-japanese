@echo off
chcp 65001 >nul
cd /d "%~dp0"
rem Сборка всех файлов релиза (xplat): портативная версия (она же архив автообновления), установщик,
rem и архивы под старыми именами Kotodama-*.zip — по ним обновляются копии до 1.2.1 (в них ещё и Kotodama.exe: его запускает старый обновлятор).
set OUT=release
for %%d in (Hibi Hibi-portable Kotodama Kotodama-portable) do if exist %OUT%\%%d rmdir /s /q %OUT%\%%d
del /q %OUT%\*.zip %OUT%\*.exe 2>nul
dotnet publish xplat -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o %OUT%\Hibi || goto :err
robocopy %OUT%\Hibi %OUT%\Hibi-portable /E /NFL /NDL /NJH /NJS /NP >nul
type nul > %OUT%\Hibi-portable\portable
copy /y "packaging\windows\ПРОЧТИ.txt" %OUT%\Hibi-portable\ >nul
rem для старых копий: та же сборка + Kotodama.exe (передаёт запуск Hibi.exe)
robocopy %OUT%\Hibi %OUT%\Kotodama /E /NFL /NDL /NJH /NJS /NP >nul
copy /y %OUT%\Hibi\Hibi.exe %OUT%\Kotodama\Kotodama.exe >nul
robocopy %OUT%\Hibi-portable %OUT%\Kotodama-portable /E /NFL /NDL /NJH /NJS /NP >nul
copy /y %OUT%\Hibi\Hibi.exe %OUT%\Kotodama-portable\Kotodama.exe >nul
powershell -NoProfile -Command "Compress-Archive -Force '%OUT%\Hibi-portable\*' '%OUT%\Hibi-win-x64.zip'; Compress-Archive -Force '%OUT%\Kotodama\*' '%OUT%\Kotodama-win-x64.zip'; Compress-Archive -Force '%OUT%\Kotodama-portable\*' '%OUT%\Kotodama-portable-win-x64.zip'" || goto :err
call "%~dp0build-installer.cmd"
rem Контрольные суммы для автообновления (формат sha256sum, переводы строк LF): программа сверяет архив перед установкой.
powershell -NoProfile -Command "Set-Location '%OUT%'; $l = Get-ChildItem *.zip,*.exe | ForEach-Object { (Get-FileHash $_.Name -Algorithm SHA256).Hash.ToLower() + '  ' + $_.Name }; [IO.File]::WriteAllText((Join-Path (Get-Location) 'SHA256SUMS'), (($l -join [char]10) + [char]10))"
echo.
echo Готово: файлы релиза в папке %OUT%
pause
exit /b 0
:err
echo Ошибка сборки
pause
exit /b 1
