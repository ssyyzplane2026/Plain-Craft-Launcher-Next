@echo off
setlocal
set "ROOT=%~dp0"

powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%Install-Environment.ps1"
if errorlevel 1 (
    echo Environment setup failed.
    exit /b 1
)

start "" "%ROOT%Plain Craft Launcher 2\bin\Release\Plain Craft Launcher Next.exe"
endlocal
