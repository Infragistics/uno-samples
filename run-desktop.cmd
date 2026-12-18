@echo off
rem Double-click to build and run the Samples Browser as a Windows desktop app.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-browser.ps1" -Platform Desktop %*
pause
