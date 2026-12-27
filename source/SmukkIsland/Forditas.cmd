@echo off
cd /d "%~dp0"
dotnet publish SmukkIsland.csproj -c Release -o publish
if errorlevel 1 goto failed
start "" explorer.exe "%CD%\publish"
exit /b 0
:failed
echo A forditashoz .NET 8 SDK es internetkapcsolat kell.
pause
exit /b 1
