<img src="https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/logo.png" alt="Cobra Launcher logo" width="128" align="right">

# Cobra Launcher for Elite Dangerous

Cobra Launcher is a Windows launcher for Elite Dangerous with profiles, bindings and graphics sets, and companion apps. It's a graphical front end for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher), the community command-line launcher: you set up your CMDRs and profiles once, then start any of them with one click.

![The launcher with the profile editor open](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/profile-editor.png)

> **About this project:** much of the code was written with AI assistance (Claude). Everything sensitive (the Frontier login, your credentials, authenticating and starting the game) is done by min-ed-launcher, a well-maintained community project. This launcher never stores your password or login tokens.

## Features
- **Flexible profiles:** as many as you like, each combining a CMDR with a game version (Odyssey, Horizons, Horizons legacy), VR or flat, bindings and graphics sets, companion apps and auto-restart. Clone a profile to make a variant; right-click one in the list to launch, edit or clone it.
- **One-click launch** with min-ed-launcher's live output and Cancel at any point. Optionally auto-launch your last profile and close when the game exits.
- **Bindings sets:** each profile can use its own controls, for example HOTAS for one CMDR and keyboard for another.
- **Graphics sets:** the same for graphics settings, including resolution, monitor, and VR or flat.
- **Companion apps:** start EDMC, VoiceAttack, an ED-UP update and similar with a launch, and close them when the game quits.
- **Several accounts at once:** secondary windows launch another CMDR alongside the first.
- **Setup help:** a first-start setup finds the game (Steam or Frontier), installs min-ed-launcher, adds your first CMDR or the Steam account and ED-UP, and creates your first profile. **Log in...** opens min-ed-launcher's login for a CMDR.
- **Resizable window** that zooms its whole layout, and a dry-run mode for testing.

## Screenshots
**Bindings sets**, and which profiles use each one:

![Bindings sets](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/bindings-sets.png)

**Companion apps**, started and closed with a launch:

![Companion apps](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/companion-apps.png)

**General settings:** game folder, min-ed-launcher install, auto launch and close:

![General settings](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/general-settings.png)

## Requirements
- Windows 10 or 11 (64-bit).
- Elite Dangerous from Steam or Frontier.
- min-ed-launcher, which the launcher installs for you. Tested with min-ed-launcher 0.14.0.

## Download
Get the latest zip from [Releases](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases):
- **`…-standalone.zip`**: runs as is. Take this one if unsure.
- **`…-needs-dotnet10.zip`**: much smaller, but needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64).

It's a single exe with no installer: put it in a folder of your own (the game folder works well if you start it from Steam). To update, replace the exe.

To check a download, compare `Get-FileHash <zip>` in PowerShell with `SHA256SUMS.txt` on the release, or run `gh attestation verify <zip> --repo LCTFTW/elite-dangerous-cobra-launcher` to confirm it was built by this repo's GitHub workflow.

**Windows SmartScreen:** the exe isn't signed, so the first start may show "Windows protected your PC". Click **More info**, then **Run anyway**.

## Quick start
On the first start a setup walks you through it: the game folder, min-ed-launcher, your first account and profile. To run it again later, start the launcher with `--setup`. By hand, or for more accounts:
1. **Configuration → General:** check the game folder (usually found for you) and install min-ed-launcher with **Install selected version**.
2. **Configuration → CMDRs:** add one CMDR per Frontier account. The *alias* is min-ed-launcher's name for that account's login.
3. **Log in once per CMDR:** select it and press **Log in...**. min-ed-launcher opens in its own window; enter your email, password and the code Frontier sends you there, then close it. min-ed-launcher remembers the login; this launcher never sees it.
4. **Configuration → Profiles:** add a profile (CMDR, game version, options), select it and press **LAUNCH**.

## Starting from Steam
In Steam: Elite Dangerous → Properties → Launch Options. With the game in a Steam library, Configuration → General shows the line to paste, with a Copy button. It looks like this, with your path:
```
"E:\SteamLibrary\steamapps\common\Elite Dangerous\cobra-launcher.exe" %command%
```
Tick "Use Steam login when started from Steam" in a profile to log in with your Steam account (and get the Steam overlay). Only the window Steam started uses it; secondary windows use the profile's CMDR.

**Upgrading from an older version** (`elite-dangerous-advanced-launcher.exe` or `ed-min-launcher-gui.exe`, the old names): replace the exe with `cobra-launcher.exe` and update the path in the launch option and any shortcuts. Your settings and sets carry over.

## What it changes on your PC
- Its settings (`gui_*.json`), bindings and graphics sets, and their backups, all in `%LOCALAPPDATA%\ed-min-launcher-gui`. Settings from earlier versions (in min-ed-launcher's folder) are copied over on the first start and left in place there. It never changes min-ed-launcher's own files.
- While a profile with a set is running, the game's `Options\Bindings` or `Options\Graphics` folder is a link to that set; the game's own folder comes back after the game closes.
- Network: only GitHub's API (to list and download min-ed-launcher releases) and `ed-server-status.orerve.net` (server status, every 5 minutes while the window is open). Logins go through min-ed-launcher to Frontier, not through this launcher.

To uninstall, delete the exe, and those folders if you want your settings gone too.

## Limitations
- **Steam overlay:** only profiles that use the Steam login, started from Steam, get it. Profiles that log in with a Frontier account (alt accounts) have no overlay: the game loads it only with a Steam login.
- **Logging in** to a Frontier account happens in min-ed-launcher's own window, once per CMDR (**Log in...**, see Quick start).
- **Epic Games:** no Epic login, and the game folder isn't found automatically.

## Building
Needs the .NET 10 SDK or newer: `dotnet build ed-min-launcher-gui.sln -c Release`. Developer notes are in [CONTRIBUTING.md](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/CONTRIBUTING.md).

## Bugs and ideas
Use the [issue forms](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/issues/new/choose). Problems with logging in or starting the game itself are usually for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher/issues).

## Credits and license
min-ed-launcher is made by [rfvgyhn](https://github.com/rfvgyhn). This launcher is released under the [MIT license](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/LICENSE).

Elite Dangerous is a trademark of Frontier Developments plc. This project is not affiliated with or endorsed by Frontier.
