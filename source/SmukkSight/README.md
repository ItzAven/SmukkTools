# Smukk Sight 3.0

A standalone Windows crosshair editor for 64-bit Windows 10 and 11. The bundled build includes .NET 8 and needs the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The executable is unsigned. The editor uses a local WebView2 page and a transparent Windows overlay. It does not inject code into a game.

## Use

1. Open `SmukkSight.exe`. Select **EN** or **HU** to switch languages.
2. Pick a shape or load a preset. Adjust the color, size, thickness, outline, center dot and individual arms where available. Drag inside the preview to change the position. Zoom affects the preview only.
3. Pick a display and press **Show overlay**. **Ctrl + Shift + X** toggles the overlay while the editor is running. Use the button if another application has reserved that shortcut. Close the editor to remove the overlay.
4. Save a named profile locally. Use **JSON** to move an editable profile between the web and Windows editions. Use **PNG** to save an image with transparency.
5. The **SmukkTools** button opens [the original website](https://itzaven.github.io/SmukkTools/index.html) in your default browser.

The overlay may be hidden in exclusive fullscreen mode. Check each game's rules before use. The browser edition has a preview and export tools. Only the desktop application can show a crosshair over other windows.

## Local data

WebView2 stores drafts, profiles and settings under `%LOCALAPPDATA%\SmukkTools\Sight\Browser`. Export important profiles before deleting app data. A previous `%LOCALAPPDATA%\NEXUS\CrosshairStudio\current-profile.json` can be loaded on request. The importer validates the shape, color, size, position, field types and profile schema (1 or 2). The old file is left intact. Profile imports are limited to 64 KiB.

## Build from source

Install the .NET 8 SDK. From this directory run

```sh
dotnet restore
dotnet publish -c Release --no-restore -o publish
```

The project targets `win-x64` and embeds the UI files and licenses. The first restore downloads the WebView2 SDK and the Windows runtime packs from NuGet. Keep the notices in `Licenses` with redistributed builds. When replacing the executable on the website, also update the size and SHA-256 fields in `programs.json`.

## Release checks

The Windows build was cross-compiled on Linux. Browser tests exercised the UI with a simulated WebView2 host. Before general release on Windows, check startup, the external website button, JSON/PNG file dialogs, click-through and hotkey behavior, then switch between screens with different DPI settings. Confirm the overlay disappears when the editor closes.
