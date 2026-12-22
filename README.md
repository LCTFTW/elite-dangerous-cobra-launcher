<h1><img src="https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/logo.png" alt="Cobra Launcher logo" width="80" align="absmiddle"> Cobra Launcher for Elite Dangerous</h1>

Cobra Launcher is a Windows launcher for Elite Dangerous with profiles, bindings and graphics sets, and companion apps. It's a graphical front end for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher), the community command-line launcher: you set up your CMDRs and profiles once, then pick a CMDR and a profile and start them with one click.

![The launcher with the profile editor open](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/profile-editor.png)

> **About this project:** much of the code was written with AI assistance (Claude). Everything sensitive (the Frontier login, your credentials, authenticating and starting the game) is done by min-ed-launcher, a well-maintained community project. Cobra Launcher never stores your password or login tokens.

## Features
| | |
|---|---|
| **Profiles** | Game version, VR or flat, bindings, graphics, companion apps and auto-restart in one pick. |
| **CMDRs** | Listed next to the profiles, so any CMDR can launch any profile. |
| **One-click launch** | Live output and Cancel at any point. Can launch your last pick by itself, and close when the game closes. |
| **Bindings sets** | Different controls per profile, such as HOTAS or gamepad. Old versions are kept, and you can restore them. |
| **Control viewer** | Search a set's controls, or press a button to see what it does. Can make a reference card on [EDRefCard](https://edrefcard.info/). |
| **Graphics sets** | Different graphics settings per profile, with versions and a viewer too. |
| **Companion apps** | Start and close with the game. Finds EDMC, EDDiscovery, Odyssey Materials Helper, EDHM-UI, Elite Observatory, EDCoPilot, Elite Intel, Exploration Buddy, EDDI and ED-UP, or add your own. |
| **Several accounts at once** | A secondary window launches another CMDR alongside the first. |
| **Updates** | Updates itself when you click Update, and tells you when a new min-ed-launcher is out. |

## Screenshots
Click one to see it full size.

| Bindings sets and the control viewer | Companion apps |
|---|---|
| ![The Bindings tab with the control viewer open](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/bindings-sets.png) | ![The Companion apps tab](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/companion-apps.png) |
| **Settings** | **Live output of a launch** |
| ![The General tab](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/general-settings.png) | ![The Console tab after a dry run](https://raw.githubusercontent.com/LCTFTW/elite-dangerous-cobra-launcher/main/docs/images/console.png) |

## Requirements
- Windows 10 or 11 (64-bit).
- Elite Dangerous from Steam or Frontier.
- min-ed-launcher, which the launcher installs for you. Tested with min-ed-launcher 0.14.0.

## Download
From [Releases](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases):

| File | For |
|---|---|
| **`cobra-launcher-…-setup.exe`** (recommended) | Installs for your Windows user, no admin rights needed. Adds shortcuts, updates with one click, and installs the .NET 10 Desktop Runtime if it's missing. |
| **`…-standalone.zip`** | No install: put the exe in a folder of your own. To update, replace the exe. |
| **`…-needs-dotnet10.zip`** | The same but much smaller. Needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64). |

To check a download, compare `Get-FileHash <file>` in PowerShell with `SHA256SUMS.txt` on the release, or run `gh attestation verify <file> --repo LCTFTW/elite-dangerous-cobra-launcher` to confirm it was built by this repo's GitHub workflow.

**Windows SmartScreen:** the installer and the exe aren't signed, so the first start may show "Windows protected your PC". Click **More info**, then **Run anyway**.

**Upgrading from v0.8 or older, or from a zip:** run Setup, then copy the Steam launch option again and update your shortcuts. Your settings and sets carry over.

## Setup
The first start walks you through it: it finds the game (Steam or Frontier), installs min-ed-launcher, adds your first CMDR or the Steam account, and creates your first profile. To run it again, start the launcher with `--setup`.

**To add more accounts:**
1. **Configuration → Profiles → Add CMDR...**, once per Frontier account. The *alias* is min-ed-launcher's name for that account's login.
2. Select the CMDR and press **Log in...**. min-ed-launcher opens in its own window: enter your email, password and the code Frontier sends you, then close it. It remembers the login; Cobra Launcher never sees it.

**To play:** pick a profile and a CMDR in the main window and press **LAUNCH**. Add more profiles under **Configuration → Profiles**.

## Starting from Steam
Needed for the Steam overlay, or if you log in with your Steam account.
1. In Cobra Launcher: **Configuration → General → Steam launch option → Copy**.
2. In Steam: Elite Dangerous → Properties → Launch Options, and paste it.
3. Start the game from Steam. Cobra Launcher opens, with **Steam account** at the top of the CMDR list.

## What it changes on your PC
| What | Where |
|---|---|
| Your settings, sets, backups and crash log | `%LOCALAPPDATA%\ed-min-launcher-gui` |
| The program, if you used Setup | `%LOCALAPPDATA%\CobraLauncher`, plus shortcuts |
| min-ed-launcher, when you install it from here | The game folder |
| Bindings or graphics, while a profile with a set runs | The game's `Options` folder links to the set; your own files come back when the game closes |
| Internet | GitHub (updates and downloads), Frontier's server status, and edrefcard.info only when you upload a card |
| min-ed-launcher's settings and logins | Never changed |

**To uninstall:** Windows Settings → Apps → Cobra Launcher, or delete the exe if you used a zip. Delete the settings folder too if you want those gone.

## Troubleshooting
| Problem | What to do |
|---|---|
| "CMDR ... isn't logged in" | **Configuration → Profiles**, select the CMDR, **Log in...** |
| The game doesn't start | If the button says **LAUNCH (DRY RUN)**, untick **Dry run** under Configuration → General. Otherwise the Console tab shows what min-ed-launcher said. |
| No **Steam account** in the CMDR list | Start the game from Steam, see above. |
| No Steam overlay | It only works with the Steam account. The game doesn't load it for Frontier logins. |
| Steam says the game's exe is missing | Copy the Steam launch option again. The one from v0.9 and v0.9.1 was wrong, and a moved exe needs a new one. |
| Windows or an antivirus warns about the download | It isn't signed. Check it as described under [Download](#download). |

**Reporting a bug:** tick **Write the console to a log file** under Configuration → General, make it happen again, then press **Open log folder** and attach `console.log`. Login tokens, your name, email and Steam ID are hidden in it, but folder paths can show your Windows user name.

## Limitations
- **Steam overlay:** only with the Steam account, started from Steam.
- **Epic Games:** no Epic login, and the game folder isn't found automatically.

## Building
Needs the .NET 10 SDK or newer: `dotnet build ed-min-launcher-gui.sln -c Release`. Developer notes are in [CONTRIBUTING.md](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/CONTRIBUTING.md).

## Bugs and ideas
Use the [issue forms](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/issues/new/choose). Problems with logging in or starting the game itself are usually for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher/issues).

## Credits and license
min-ed-launcher is made by [rfvgyhn](https://github.com/rfvgyhn). The control names come from [EDRefCard](https://github.com/brammmers/edrefcard2) (MIT, see `THIRD-PARTY-NOTICES.md`). This launcher is released under the [MIT license](https://github.com/LCTFTW/elite-dangerous-cobra-launcher/blob/main/LICENSE).

Elite Dangerous is a trademark of Frontier Developments plc. This project is not affiliated with or endorsed by Frontier.
