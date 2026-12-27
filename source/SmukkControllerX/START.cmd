@echo off
setlocal
cd /d "%~dp0"
if not exist "build\SmukkControllerX.exe" goto build
if not exist "build\version.txt" goto build
findstr /x /c:"0.5.0-offline" "build\version.txt" >nul
if errorlevel 1 goto build
goto run
:build
call BUILD.cmd --no-pause
if errorlevel 1 (
  pause
  exit /b 1
)
:run
if /i "%~1"=="--setup-output" (
  start "" "%~dp0build\SmukkControllerX.exe" --setup-output
) else (
  start "" "%~dp0build\SmukkControllerX.exe"
)
