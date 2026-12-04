@echo off
setlocal

set "TARGET=%LOCALAPPDATA%\Programs\Mercury Survey Programming V2"
set "START_MENU=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Mercury Survey Programming V2"
set "DESKTOP_LINK=%USERPROFILE%\Desktop\Mercury Survey Programming V2.lnk"
set "QUIET="

if /I "%~1"=="/quiet" set "QUIET=1"

reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Mercury Survey Programming V2" /f >nul 2>nul

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$target=Join-Path $env:LOCALAPPDATA 'Programs\Mercury Survey Programming V2\Mercury Survey Programming V2.exe'; Get-Process -Name 'Mercury Survey Programming V2' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and ([string]::Equals($_.Path, $target, [System.StringComparison]::OrdinalIgnoreCase)) } | Stop-Process -Force -ErrorAction SilentlyContinue" >nul 2>nul

if exist "%DESKTOP_LINK%" del "%DESKTOP_LINK%"
if exist "%START_MENU%" rmdir /S /Q "%START_MENU%"
pushd "%TEMP%" >nul 2>nul
if exist "%TARGET%" rmdir /S /Q "%TARGET%"
popd >nul 2>nul

if not defined QUIET (
    echo Mercury Survey Programming V2 has been removed from this Windows user profile.
    pause
)

