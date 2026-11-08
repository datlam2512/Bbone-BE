@echo off
setlocal
rem Always invoke PowerShell explicitly instead of using the .ps1 file association.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\dev.ps1" %*
set "bboneExitCode=%ERRORLEVEL%"
if not "%bboneExitCode%"=="0" (
    echo.
    echo BBONE could not start. Review the error above.
    pause
)
exit /b %bboneExitCode%
