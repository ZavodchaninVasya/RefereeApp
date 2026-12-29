@echo off
REM Optimize RefereeITF_Sparring.exe performance
setlocal enabledelayedexpansion

set EXE=C:\TKD-System\Referee\RefereeITF_Sparring.exe
set DLLDIR=C:\TKD-System\Referee
set BAKDIR=C:\TKD-System\Referee_backup_optimized

echo === Creating backup ===
if not exist "%BAKDIR%" mkdir "%BAKDIR%"
copy /Y "%DLLDIR%\RefereeITF_Sparring.exe" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\RefereeITF_Sparring.exe.config" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\ClosedXML.dll" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\DocumentFormat.OpenXml.dll" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\FastMember.dll" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\ExcelNumberFormat.dll" "%BAKDIR%\" 2>NUL
copy /Y "%DLLDIR%\CHOWFUN.TTF" "%BAKDIR%\" 2>NUL
echo Backup at %BAKDIR%

echo === Checking for running process ===
tasklist /FI "IMAGENAME eq RefereeITF_Sparring.exe" 2>NUL | find /I /N "RefereeITF_Sparring" >NUL
if not errorlevel 1 (
    echo Process running. Please close it first.
    pause
    exit /b 1
)

echo === Stopping process if found ===
taskkill /F /IM RefereeITF_Sparring.exe 2>NUL

echo === Backup config ===
copy /Y "%DLLDIR%\RefereeITF_Sparring.exe.config" "%BAKDIR%\RefereeITF_Sparring.exe.config.bak" 2>NUL

echo Done. Backup in %BAKDIR%
pause
