@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File Build.ps1
if not errorlevel 1 start "" "dist\Nexus PC Care v1.3.0.exe"
pause
