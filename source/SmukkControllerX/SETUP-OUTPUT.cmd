@echo off
setlocal
cd /d "%~dp0"
echo Opening the ControllerX offline SDK settings...
echo Close the old ControllerX first if it is running.
call START.cmd --setup-output
exit /b %errorlevel%
