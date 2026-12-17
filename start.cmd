@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1"
if errorlevel 1 (
    echo Inventory service failed to start. See the messages above.
    pause
    exit /b 1
)
