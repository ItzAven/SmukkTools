# Brave Fix 4.0.2 Beta
Independent Windows x64 utility by SmukkTools. The desktop bridge uses WebView2 with a local embedded UI. The web panel reads policy values only. The site button opens the SmukkTools page externally. The copy button places brave://policy on the clipboard.

## Build
.NET 8 SDK and NuGet access. Run from this directory.

    dotnet publish -c Release -o publish

For the larger package with .NET included use

    dotnet publish -c Release -p:SelfContained=true -p:EnableCompressionInSingleFile=true -o full

The HTML interface requires Microsoft Edge WebView2. Native.cmd starts the fallback directly. F8 switches to native controls. The fallback runs automatically after 8 seconds without a ready message. Third-party notices are in Licenses.
https://dotnet.microsoft.com/en-us/download/dotnet/8.0
https://developer.microsoft.com/microsoft-edge/webview2/
https://support.brave.app/hc/en-us/articles/360039248271-Group-Policy

## Scope and testing
Use on a personal test PC. Do not remove organization policies. The displayed values are local registry policies, not effective browser preferences. Check brave://policy after a manual restart. Cloud, domain and version differences can override or invalidate settings.

When an existing machine policy is present, edits apply to that HKLM value across all users. Otherwise the app edits HKCU. Only the ten listed DWORD values under SOFTWARE\Policies\BraveSoftware\Brave are supported. Machine edits require UAC and a separate confirmation. Default removes one policy, potentially revealing another value. Do not edit organization or third-party policies.

Undo uses the last batch in %LOCALAPPDATA%\SmukkTools\BraveFix4\last.json and checks for external changes. Removing the app does not undo changes. Verify settings in brave://policy after restarting Brave. The included video uses simulated policy values. Windows desktop verification is still pending.
