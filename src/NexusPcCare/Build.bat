@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File Build.ps1
if not errorlevel 1 start "" "dist\Clean v1.6.0.exe"
pause
