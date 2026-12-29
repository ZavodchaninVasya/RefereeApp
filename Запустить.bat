@echo off
setlocal
set "EXE_DIR=C:\AI\Hermes Workspace\RefereeApp\publish"
if not exist "%EXE_DIR%\RefereeApp.exe" (
    echo RefereeApp.exe not found in %EXE_DIR%
    echo Run dotnet publish first.
    pause
    exit /b 1
)
start "" "%EXE_DIR%\RefereeApp.exe"
