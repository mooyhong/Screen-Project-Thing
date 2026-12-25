@echo off
cd /d "%~dp0"
python -m venv .venv
if errorlevel 1 goto fail
".venv\Scripts\python.exe" -m pip install "pywebview>=5.4,<7"
if errorlevel 1 goto fail
echo Setup complete. Open Start.bat.
pause
exit /b 0
:fail
echo Setup failed. Check Python and the internet connection.
pause
exit /b 1
