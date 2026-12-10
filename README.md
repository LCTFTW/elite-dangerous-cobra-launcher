# ed-min-launcher-gui

A small Windows GUI for [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher), the minimal command-line launcher for Elite Dangerous.

You set up your **CMDRs** (Frontier accounts) and **profiles** (a CMDR plus game version and options) once, then start any of them with one click. The GUI runs `MinEdLauncher.exe` for you and shows its output.

## Features
- CMDRs and profiles: game version (Odyssey, Horizons, Horizons legacy), VR, auto-restart with a delay.
- One-click launch with live min-ed-launcher output in the Console tab, and Cancel at any point.
- Auto-launch the last used profile on startup, and auto-close after the game exits.
- Finds the game folder automatically (Steam libraries, Epic, Frontier launcher), or browse for it.
- Installs min-ed-launcher from its GitHub releases: pick the latest or a specific version.
- Shows the Elite Dangerous server status.
- Bindings sets per profile: each profile can use its own saved controls (for example HOTAS for one CMDR, keyboard for another).
- Graphics sets per profile: the same for graphics settings, including resolution, monitor and VR or flat.
- Companion apps: start EDMC, VoiceAttack, an ED-UP update and similar with a launch, per profile, and close them again when the game quits.
- Several accounts at once: secondary windows launch another CMDR alongside the first.
- Dry run mode for testing (min-ed-launcher logs in but doesn't start the game).
- Resizable window: drag an edge or corner and everything zooms with it, keeping its shape (75% up to the size of the screen). Size and position are remembered.

## Requirements
- Windows 10 or 11 (x64).
- The [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), only for the small `needs-dotnet10` exe.
- Elite Dangerous from Steam, Epic or Frontier.

## Download and first run
Each release comes as two zips, each with `ed-min-launcher-gui.exe` and this README. Pick one:
- **`ed-min-launcher-gui-<version>-standalone.zip`** (exe about 110 MB): runs as is. Take this one if unsure.
- **`ed-min-launcher-gui-<version>-needs-dotnet10.zip`** (exe under 1 MB): needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64, "Desktop Runtime"). Without it, Windows offers to download it on the first start.

Put the exe in a folder of its own, or in the game folder if you want to start it from Steam (see below). It's a single file: no installer, to update replace it with the new `ed-min-launcher-gui.exe`, and deleting it removes the program (your settings stay, see "Where settings live").

**Windows SmartScreen:** the exe isn't signed, so the first start may show "Windows protected your PC". Click **More info**, then **Run anyway**. Only do this for an exe you got from someone you trust.

Then follow the first-time setup below. The one step the GUI can't do for you is logging in: once per Frontier account, run min-ed-launcher by hand (step 4).

## First-time setup
1. **Game folder.** Open Configuration → General. The Elite Dangerous folder is usually filled in already; otherwise use **Browse...** and pick the folder that contains `EDLaunch.exe`.
2. **min-ed-launcher.** Pick a version in the dropdown (the first entry is the recommended one) and press **Install selected version**. It goes into the game folder. You can also install it yourself and type its file name.
3. **CMDRs.** On Configuration → CMDR's, add one per Frontier account. The *alias* is min-ed-launcher's name for that account's stored login; the username is only shown in the list.
4. **Log in once per CMDR, outside the GUI.** The GUI never asks for or stores passwords. Open a command prompt in the game folder and run:
   ```
   MinEdLauncher.exe /frontier <alias> /dryrun
   ```
   Enter your email, password and the verification code Frontier emails you. min-ed-launcher remembers the login for that alias. If you skip this, launching that CMDR stops with an "isn't logged in" message.
5. **Profiles.** On Configuration → Profiles, add a profile: name, CMDR, game version and options. ▲ and ▼ next to Edit change the order of the list.
6. **Launch.** Select the profile in the list above the tabs and press **LAUNCH**. Output appears on the Console tab.

## Bindings sets
Elite keeps one set of controls per Windows account. The GUI can switch them per profile:
1. Set up the controls in game the way you want them, and quit the game.
2. Configuration → Bindings → **Save current bindings as...** and give the set a name (for example HOTAS).
3. In the profile editor, pick that set under **Bindings**. "Don't switch" leaves the game's own bindings alone.

When you launch that profile, the GUI links the set in place of the game's `Options\Bindings` folder, and puts the game's own folder back once Elite has closed. Changes you make in game are saved into the set; the version before them is kept in `%LOCALAPPDATA%\ed-min-launcher-gui\backups`. Before the first switch the GUI also copies the game's own bindings there once.

**Load into game...** on the Bindings tab does it the other way round: it copies the selected set over the game's own bindings for good, also for profiles set to "Don't switch" and for launches without this GUI. The game's bindings from before are backed up to `%LOCALAPPDATA%\ed-min-launcher-gui\backups\game-bindings` first. Close Elite before you use it.

If Elite is already running, nothing is switched: a second account started at the same time (see below) shares the first one's bindings. If the GUI is closed while the game runs, the game's own bindings come back the next time you start the GUI.

## Graphics sets
Configuration → Graphics works the same way for the game's `Options\Graphics` folder: graphics quality, and also resolution, monitor and VR or flat (`DisplaySettings.xml`). Save a set from the settings you use in VR and one from flat, and pick one under **Graphics** in each profile. Bindings and graphics are switched separately, so a profile can use both, one or neither.

## Companion apps
The **Companion apps** tab lists programs (`.exe` only) to start with a launch. **Add...** picks the program; give it arguments if it needs them. Two modes:
- **Pre-launch:** runs before each start of the game (also each auto-restart), and the launch waits until it exits. Its output appears in the console. For updaters such as ED-UP. If it fails, the launch carries on.
- **Parallel:** starts alongside the game and keeps running. **Close it when the game quits** (on by default) closes it once Elite has exited.

In arguments, `{gameDir}` is the game folder and `{productDir}` the profile's product folder (the one with `EliteDangerous64.exe`), for example `--dir "{productDir}"`. The product folder is found under `<game folder>\Products`; if that doesn't work for your install, set it in the profile.

In the profile editor, tick **Start companion apps** and the apps for that profile. Apps marked **Default on** are ticked for you. The **Start companion apps with launches** switch on the tab turns all of it off at once (it switches on when you add your first app).

A program that is already running is left alone: it isn't started twice, and it's never closed by the launch. Closing the GUI while the game runs leaves the companion apps running. **Start** and **Kill** on the tab work at any time; **Kill** closes every running copy of that program. **Start for this launch** (during a launch) starts an app as if the profile had it ticked.

**ED-UP:** if ED-UP's launcher is installed, the tab offers **Add ED-UP**: a pre-launch app that runs ED-UP's update (`--update --install --dir "{productDir}"`) before the game, without starting anything else. ED-UP can't update a game installed under Program Files this way (it needs administrator rights there); the console shows its exit code.

Don't also list a program in min-ed-launcher's own `processes` setting, or it starts twice.

## More than one account at once
Configuration → General → **Open secondary window** opens a second window, marked `[Secondary]` in its title. Launch another CMDR's profile from it while the first one plays. Open more for more accounts.

A secondary window only launches: it has no Configuration or Companion apps tab, it doesn't switch bindings or graphics sets (the game uses the ones already in place), starts no companion apps, writes no log file and changes no settings. Make changes in the main window; a secondary window picks them up when you open it again.

Starting the GUI a second time the normal way also works, but it warns you: two normal windows each save their own settings, so a change in one can overwrite a change in the other.

## Starting it from Steam
In Steam, open Elite Dangerous → Properties → Launch Options and enter (with your path):
```
"E:\SteamLibrary\steamapps\common\Elite Dangerous\ed-min-launcher-gui.exe" %command%
```
The GUI ignores the arguments Steam adds. To log in with your Steam account (and get the Steam overlay), tick "Use Steam login when started from Steam" in the profile. That profile then uses `/steam` when the GUI was started from Steam, and its CMDR's Frontier login otherwise (for example from a desktop shortcut). If you have no Frontier account set up at all, pick "Steam account" as the profile's CMDR instead: no CMDR needed, but the launcher must then be started from Steam. Known limitation: profiles that log in with a Frontier account (`/frontier`) don't get the Steam overlay.

## Where settings live
The GUI keeps its own files, `gui_settings.json`, `gui_cmdrs.json`, `gui_profiles.json` and `gui_companions.json`, in `%LOCALAPPDATA%\min-ed-launcher`, next to min-ed-launcher's own settings. It never changes min-ed-launcher's files.

- **Debug builds** use `%LOCALAPPDATA%\ed-min-launcher-gui-dev` instead, so testing doesn't touch your real setup. The title bar then shows `[DEV: ...]`.
- Any build accepts `--data-dir <folder>` to use another folder. `--secondary` opens a secondary window (see above).
- Logins are always shared, because min-ed-launcher keeps them in its own folder.

If a settings file can't be read, the GUI renames it to a timestamped `.bak` and tells you at startup.

## Building
Needs the .NET 10 SDK or newer.
```
dotnet build ed-min-launcher-gui.sln -c Release
```
Release exes (runs the tests, then builds both exes and a zip of each into `dist\<version>\`):
```
powershell -ExecutionPolicy Bypass -File build-release.ps1
```
Or just the self-contained single-file exe (no .NET runtime needed on the target machine), which ends up in `ed-min-launcher-gui\bin\Release\net10.0-windows\win-x64\publish\`:
```
dotnet publish ed-min-launcher-gui -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

Developer notes (architecture, decisions, manual test checklist) are in `docs/`, starting with `CLAUDE.md`.

## Credits
min-ed-launcher is made by [rfvgyhn](https://github.com/rfvgyhn). This GUI is an unofficial front end and is not affiliated with Frontier Developments.
