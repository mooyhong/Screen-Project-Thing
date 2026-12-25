@echo off
cd /d "%~dp0"
python serve.py --pair
if errorlevel 1 pause
