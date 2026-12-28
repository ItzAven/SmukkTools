@echo off
setlocal
cd /d "%~dp0"
call BUILD.cmd --no-pause
if errorlevel 1 (
  pause
  exit /b 1
)
if exist "build\self-test.log" del "build\self-test.log"
start "" /wait "%~dp0build\SmukkControllerX.exe" --self-test
set "RESULT=%errorlevel%"
if exist "build\self-test.log" type "build\self-test.log"
if not "%RESULT%"=="0" echo Self tests failed with exit code %RESULT%.
if "%RESULT%"=="0" echo All tests passed.
pause
exit /b %RESULT%
