@echo off
title Onyx
rem Installs Onyx for you only, into %LOCALAPPDATA%\Programs\Onyx. No administrator rights, nothing is downloaded.
rem What it does can be read in Onyx\setup.ps1. To take it away again: Settings, Apps, Onyx, Uninstall.
if not exist "%~dp0Onyx\setup.ps1" (
  echo.
  echo   Please extract the whole folder first, then start this file again.
  echo.
  pause
  exit /b 1
)
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Onyx\setup.ps1"
if errorlevel 1 pause
