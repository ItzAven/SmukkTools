> Under vendor review. Do not run or distribute the executable pending investigation.

# Smukk ControllerX 0.5.0 Beta • Offline
Windows 10/11, .NET Framework 4.8

HU
Zárd be a régi verziót. A ZIP-et új mappába bontsd ki, majd indítsd a SmukkControllerX.exe fájlt. A forrásból a BUILD.cmd fordít. A helyi beállítások és profilok megmaradnak. Az F1 megnyitja az útmutatót.
Az Offline / SDK panelen ellenőrizd a drivert. A korábbi telepítő eredeti 1.21.256 DLL-je és a ViGEmBus meglétekor nincs szükség új telepítésre. A virtuális kimenethez XInput kontroller kell. Az SDK hiányakor a hivatalos Nefarius.ViGEm.Client 1.21.256 helyi .nupkg fájlt importálhatod. Eltérő DLL-t a program elutasít. A ViGEmBus fejlesztése lezárult. HidHide használatakor ha az EXE helye változott, frissítsd az Applications listát. A virtuális Xbox eszközt hagyd láthatóan.

EN
Close the old version, extract to a fresh folder and run SmukkControllerX.exe. Use BUILD.cmd for source builds. Local profiles are preserved. Press F1 for the guide.
Open Offline / SDK and check the driver. Existing installations with the original 1.21.256 DLL and ViGEmBus require no reinstall. Virtual output requires an XInput controller. If missing, import the official local Nefarius.ViGEm.Client 1.21.256 .nupkg. The app rejects mismatched DLLs. ViGEmBus is retired. Update the HidHide Applications entry if the EXE moves. Leave the virtual Xbox device visible.

SDK path
%LOCALAPPDATA%\SmukkTools\ControllerX\sdk\Nefarius.ViGEm.Client.dll

SDK DLL SHA-256
4458301000b732d115521e99f9936f4edb70d6ceb3036ef158715e0e6b8902e0
