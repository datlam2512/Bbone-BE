@echo off
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\backup.ps1" %*
set "bboneExitCode=%ERRORLEVEL%"
if not "%bboneExitCode%"=="0" pause
exit /b %bboneExitCode%
