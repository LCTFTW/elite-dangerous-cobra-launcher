<img src="https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/logo.png" alt="Cobra Launcher logo" width="128" align="right">

# Cobra Launcher for Elite Dangerous

Cobra Launcher is a Windows launcher for Elite Dangerous with profiles, bindings and graphics sets, and companion apps. It's a graphical front end for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher), the community command-line launcher: you set up your CMDRs and profiles once, then pick a CMDR and a profile and start them with one click.

![The launcher with the profile editor open](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/profile-editor.png)

> **About this project:** much of the code was written with AI assistance (Claude). Everything sensitive (the Frontier login, your credentials, authenticating and starting the game) is done by min-ed-launcher, a well-maintained community project. This launcher never stores your password or login tokens.

## Features
- **CMDRs and profiles, picked separately:** the main window lists your profiles next to your CMDRs, so three CMDRs and three setups are six entries, not nine profiles. A profile combines a game version (Odyssey, Horizons, Horizons legacy), VR or flat, bindings and graphics sets, companion apps and auto-restart, and can name a preferred CMDR that clicking it selects. Clone a profile to make a variant; right-click one in the list to launch, edit or clone it, or a CMDR to launch, edit, log in or delete it.
- **One-click launch** of the selected CMDR and profile, with min-ed-launcher's live output and Cancel at any point. Optionally auto-launch your last CMDR and profile and close when the game closes.
- **Bindings sets:** each profile can use its own controls, for example HOTAS for one CMDR and keyboard for another. **Versions:** when the game changes a set, the version from before is kept; save one yourself with a note, and restore any of them (the current files are kept first, so a restore can be undone). **Main controls:** the selected set's main ship controls at a glance (flight axes, throttle, thrusters, boost, frame shift, fire), so you can tell which set it is, with the ones that aren't bound marked; double-click one to see it in the control viewer. **Edit list** picks which controls it shows, from all of them.
- **Control viewer:** see a bindings set's controls, or the game's current ones, sorted like the in-game Controls tabs, with each control's primary and secondary binding. Search by control name, key or device. Joysticks, HOTAS and gamepads read in plain words ("Button 10", "Hat 1 up", Xbox labels for pads), with device names from Windows or your own (**Devices**). **Filter by button**: press a key, mouse button or controller button to see what it's bound to. **Upload to EDRefCard** makes a printable reference card of a set on [edrefcard.info](https://edrefcard.info/) and opens it.
- **Graphics sets:** the same for graphics settings, including resolution, monitor, and VR or flat, with versions too. **Key settings:** the selected set's resolution, window mode, refresh rate, frame rate limit, preset, supersampling and field of view at a glance. **View settings** shows every value of a set (or of the game's current settings) under readable names, following the set's preset; read-only, change them in game.
- **Companion apps:** start EDMC, VoiceAttack, an ED-UP update and similar with a launch, and close them when the game closes. It finds EDMarketConnector, EDDiscovery, Odyssey Materials Helper, EDHM-UI, Elite Observatory, EDCoPilot, Elite Intel, Exploration Buddy, EDDI and ED-UP on your PC and adds the ones you tick.
- **Several accounts at once:** secondary windows launch another CMDR alongside the first.
- **Setup help:** a first-start setup finds the game (Steam or Frontier), installs min-ed-launcher, adds your first CMDR or the Steam account and ED-UP, and creates your first profile. **Log in...** opens min-ed-launcher's login for a CMDR.
- **Updates:** the installer keeps Cobra Launcher up to date when you click Update, and the launcher tells you when a newer min-ed-launcher is out.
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
From [Releases](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases):
- **`cobra-launcher-…-setup.exe`** (recommended): installs Cobra Launcher for your Windows user (no admin rights) to `%LOCALAPPDATA%\CobraLauncher`, with Start menu and desktop shortcuts. It installs the .NET 10 Desktop Runtime first if it's missing. Updates: Configuration → General → Updates checks once a day (you can turn that off) and **Update** installs the new version and restarts.
- **`…-standalone.zip`**: no install, runs as is. Put the exe in a folder of your own (the game folder works well if you start it from Steam). It tells you when an update is out; to update, replace the exe.
- **`…-needs-dotnet10.zip`**: the same, much smaller, but needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64).

To check a download, compare `Get-FileHash <file>` in PowerShell with `SHA256SUMS.txt` on the release, or run `gh attestation verify <file> --repo LCTFTW/elite-dangerous-cobra-launcher` to confirm it was built by this repo's GitHub workflow.

**Windows SmartScreen:** the installer and the exe aren't signed, so the first start may show "Windows protected your PC". Click **More info**, then **Run anyway**.

## Quick start
On the first start a setup walks you through it: the game folder, min-ed-launcher, your first account and profile. To run it again later, start the launcher with `--setup`. By hand, or for more accounts:
1. **Configuration → General:** check the game folder (usually found for you) and install min-ed-launcher with **Install selected version**.
2. **Configuration → Profiles**, right list: add one CMDR per Frontier account (**Add CMDR**). The *alias* is min-ed-launcher's name for that account's login; if you change it later (**Edit...**), log in again.
3. **Log in once per CMDR:** select it and press **Log in...**. min-ed-launcher opens in its own window; enter your email, password and the code Frontier sends you there, then close it. min-ed-launcher remembers the login; this launcher never sees it.
4. **Configuration → Profiles**, left list: add a profile (**Add profile**: game version, options). Then pick a profile and a CMDR in the main window and press **LAUNCH**.

## Starting from Steam
In Steam: Elite Dangerous → Properties → Launch Options. With the game in a Steam library, Configuration → General shows the line to paste, with a Copy button. It looks like this, with your path:
```
"C:\Users\<you>\AppData\Local\CobraLauncher\current\cobra-launcher.exe" %command%
```
(installed with Setup; with a zip it's wherever you put the exe). The installed path stays the same across updates. If you installed v0.9 or v0.9.1 with Setup, copy the line again: theirs pointed at a file that doesn't exist.
Started from Steam, the CMDR list shows **Steam account** at the top: pick it to log in with your Steam account (and get the Steam overlay). Every other CMDR logs in with its Frontier account. Only the window Steam started has it; secondary windows don't. (Up to v0.9 this was a "Use Steam login when started from Steam" tick in each profile; select Steam account instead.)

**Upgrading from an older version** (a zip, or `elite-dangerous-advanced-launcher.exe` or `ed-min-launcher-gui.exe`, the old names): run Setup, or replace the exe with `cobra-launcher.exe`, and update the path in the launch option and any shortcuts. Your settings and sets carry over.

## What it changes on your PC
- Its settings (`gui_*.json`), bindings and graphics sets, their backups and versions (a deleted set's versions go to `backups\deleted-bindings`, which you can tidy by hand), and `gui_crash.log` (details of unexpected errors, for bug reports), all in `%LOCALAPPDATA%\ed-min-launcher-gui`. Settings from earlier versions (in min-ed-launcher's folder) are copied over on the first start and left in place there. It never changes min-ed-launcher's own files.
- While a profile with a set is running, the game's `Options\Bindings` or `Options\Graphics` folder is a link to that set; the game's own folder comes back after the game closes.
- The installer puts the program in `%LOCALAPPDATA%\CobraLauncher` (its own folder; updates replace what's inside), with shortcuts. The zips change nothing until you start the exe.
- Network: only GitHub (to list and download min-ed-launcher releases, to check for updates once a day, and to download a Cobra Launcher update when you click Update) `ed-server-status.orerve.net` (server status, every 5 minutes while the window is open), and `edrefcard.info` (only when you click **Upload to EDRefCard**: it sends that bindings file, and anyone with the card's link can see it). Downloaded min-ed-launcher releases are checked against GitHub's checksum. Logins go through min-ed-launcher to Frontier, not through this launcher.
- The control viewer reads the game's bindings files and the controller names Windows keeps in the registry, without changing either; your own device names are saved in its settings. Controllers are read only while **Filter by button** is on.
- Companion apps it can find are listed in `known-apps.json` next to the exe. It only looks for those: at the paths listed there and in Windows' list of installed programs, which it reads but never changes.

To uninstall: Windows Settings → Apps → Cobra Launcher (installed), or delete the exe (zip). Your settings stay in `%LOCALAPPDATA%\ed-min-launcher-gui`; delete that folder too if you want them gone.

## Limitations
- **Steam overlay:** only launches with the Steam account, started from Steam, get it. Profiles that log in with a Frontier account (alt accounts) have no overlay: the game loads it only with a Steam login.
- **Logging in** to a Frontier account happens in min-ed-launcher's own window, once per CMDR (**Log in...**, see Quick start).
- **Epic Games:** no Epic login, and the game folder isn't found automatically.

## Building
Needs the .NET 10 SDK or newer: `dotnet build ed-min-launcher-gui.sln -c Release`. Developer notes are in [CONTRIBUTING.md](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/CONTRIBUTING.md).

## Bugs and ideas
Use the [issue forms](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/issues/new/choose). Problems with logging in or starting the game itself are usually for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher/issues).

## Credits and license
min-ed-launcher is made by [rfvgyhn](https://github.com/rfvgyhn). The control names come from [EDRefCard](https://github.com/brammmers/edrefcard2) (MIT, see `THIRD-PARTY-NOTICES.md`). This launcher is released under the [MIT license](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/LICENSE).

Elite Dangerous is a trademark of Frontier Developments plc. This project is not affiliated with or endorsed by Frontier.
