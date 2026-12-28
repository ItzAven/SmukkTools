@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo ERROR: Windows .NET Framework 4.x C# compiler was not found.
  echo Install or enable .NET Framework 4.8 from official Microsoft sources.
  goto failed
)
if not exist "build" mkdir "build"
if not exist "build" goto failed
echo Building Smukk ControllerX...
"%CSC%" /nologo /target:winexe /platform:x64 /resource:vendor\SDL3.dll,vendor.SDL3.dll /resource:vendor\Nefarius.ViGEm.Client.dll,vendor.Nefarius.ViGEm.Client.dll /resource:vendor\LICENSE.txt,vendor.LICENSE.txt /resource:vendor\THIRD-PARTY.txt,vendor.THIRD-PARTY.txt /optimize+ /codepage:65001 /langversion:4 /win32icon:Icon.ico /win32manifest:"app.manifest" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Runtime.Serialization.dll /reference:System.Xml.dll /reference:System.IO.Compression.dll /out:"build\ControllerX.new.exe" src\*.cs >"build\build.log" 2>&1
if errorlevel 1 (
  type "build\build.log"
  goto failed
)
move /y "build\ControllerX.new.exe" "build\SmukkControllerX.exe" >nul
if errorlevel 1 (
  echo ERROR: Could not replace the executable. Close ControllerX and try again.
  goto failed
)
>"build\version.txt" echo 0.6.0-offline
echo Build complete: build\SmukkControllerX.exe
if /i not "%~1"=="--no-pause" pause
exit /b 0
:failed
echo Build failed. If present, send build\build.log to the developer.
if /i not "%~1"=="--no-pause" pause
exit /b 1
