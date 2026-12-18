@echo off
rem Double-click to build and open the Samples Browser in your web browser (WebAssembly).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-browser.ps1" -Platform Web %*
pause
