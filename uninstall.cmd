@echo off
rem Double-click to remove everything setup.cmd installed.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\uninstall.ps1"
echo.
pause
