@echo off
rem Double-click to build the Samples Browser and open it on a USB-connected Android phone or an emulator.
rem To make an .apk file to send to a phone instead: run-android.cmd -Apk
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-browser.ps1" -Platform Android %*
pause
