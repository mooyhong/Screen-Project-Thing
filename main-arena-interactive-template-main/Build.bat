@echo off
rem Builds the game for Windows without opening the Editor: Builds\(product name)\
rem Close the project in Unity first. If Unity is somewhere else on this PC, set UNITY_EXE before running this.
setlocal
if not defined UNITY_EXE set "UNITY_EXE=D:\Unity Editor\6000.0.58f2\Editor\Unity.exe"
if not exist "%UNITY_EXE%" (
  echo Unity was not found at "%UNITY_EXE%". Set UNITY_EXE to your Unity 6000.0.58f2 Unity.exe.
  pause
  exit /b 1
)
echo Building, this takes a few minutes...
"%UNITY_EXE%" -batchmode -quit -projectPath "%~dp0." -executeMethod LedVenue.EditorTools.VenueBuild.Build -logFile "%~dp0build.log"
if errorlevel 1 (echo Build FAILED - see build.log) else (echo Done - see the Builds folder.)
pause
