# SmukkTools

[Open SmukkTools](https://itzaven.github.io/SmukkTools/) · [Design a crosshair](https://itzaven.github.io/SmukkTools/sight/) · [Verify a Windows download](https://itzaven.github.io/SmukkTools/#verify) · [Magyar útmutató](GUIDE-HU.md)

Try five free browser tools in English or Hungarian. Start with **Smukk Sight** to design a crosshair, fine-tune its outline against a preview and export a transparent PNG. Save the JSON profile to edit the same design later.

[![SmukkTools home page and purple mechanical keypad](assets/smukktools-social.jpg)](https://itzaven.github.io/SmukkTools/)

## In your browser

| Tool | What you can do |
| --- | --- |
| [Smukk Sight](https://itzaven.github.io/SmukkTools/sight/) | Choose from ten shapes, adjust the center dot and gap, then export a PNG or JSON. |
| [Color picker](https://itzaven.github.io/SmukkTools/#online) | Convert a HEX code to RGB values and back. |
| [Keyboard test](https://itzaven.github.io/SmukkTools/#online) | Check which key presses reach your browser. Avoid entering sensitive text. |
| [Reaction and click test](https://itzaven.github.io/SmukkTools/#online) | Click when the pad turns green or count clicks over five seconds. |
| [Image converter](https://itzaven.github.io/SmukkTools/#online) | Resize images and convert PNG, JPEG or WebP files on your device. |

Each tool has a 30-second English demo. The site stores preferences and saved items in your browser. The image converter and file checker read files locally. The library requests public release information from the GitHub API.

## Windows downloads

Use [GitHub Releases](https://github.com/ItzAven/SmukkTools/releases/tag/SMUKKTOOLS) for the published files. Compare a local file with the [SHA-256 list](SHA256SUMS.txt) before running it.

- **Smukk Sight 3.0** displays a crosshair over other windows on 64-bit Windows 10 or 11 with the Microsoft Edge WebView2 Runtime. Check your game's overlay rules first. Exclusive fullscreen may hide the overlay. The [C# reference source](source/SmukkSight-3.0-reference.zip) builds a different binary from the published EXE. An exact source-to-release match has not been established.
- **Brave Password Fix 2.0** checks or changes Brave’s machine-wide password manager policy. Read the [exact batch file as plain text](source/Brave.fix.bat.txt) before use. It asks for administrator rights. Changing the policy force-closes Brave, so save your work first. It cannot recover passwords.

To calculate both hashes in PowerShell, open the folder containing the two files and run the following command.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\SmukkSight.exe, .\Brave.fix.bat
```

If a hash differs, stop and check the release. A match establishes file identity. It does not establish safety. The [verification section](https://itzaven.github.io/SmukkTools/#verify) links to VirusTotal by hash. A report might be unavailable for a new file.

## Run locally

The site uses static HTML, CSS and JavaScript. From the repository directory, start a local server with Python 3 and visit [localhost](http://127.0.0.1:8120/).

```sh
python -m http.server 8120 --bind 127.0.0.1
```

The hosted catalog reads `programs.json`. Directly opening `index.html` without a server uses the snapshot in `assets/offline.js`. See [the maintainer guide](GUIDE-HU.md) for catalog editing, release updates and third-party notices.

## Source and feedback

The website and browser tool code are visible in this repository. No project-wide open-source license is declared. Third-party notices are in [assets](assets/) and [downloads/Licenses](downloads/Licenses/).

[Report a problem](https://github.com/ItzAven/SmukkTools/issues) with your browser or Windows version, the tool name, and a short sequence of steps to reproduce it. Please leave out passwords, tokens and personal files.
