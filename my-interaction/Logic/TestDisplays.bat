@echo off
cd /d "%~dp0"
python open_displays.py
if errorlevel 1 pause
