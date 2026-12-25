@echo off
cd /d "%~dp0"
if not exist ".venv\Scripts\python.exe" (
 echo Run Setup.bat once before launching the venue.
 pause
 exit /b 1
)
".venv\Scripts\python.exe" launcher.py
if errorlevel 1 pause
