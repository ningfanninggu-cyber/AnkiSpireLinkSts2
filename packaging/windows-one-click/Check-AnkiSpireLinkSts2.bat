@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-AnkiSpireLinkSts2.ps1"
exit /b %errorlevel%
