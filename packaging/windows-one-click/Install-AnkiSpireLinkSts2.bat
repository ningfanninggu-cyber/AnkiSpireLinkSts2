@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-AnkiSpireLinkSts2.ps1"
if errorlevel 1 (
  echo.
  echo Installer failed. See the message above.
  pause
  exit /b %errorlevel%
)
exit /b 0
