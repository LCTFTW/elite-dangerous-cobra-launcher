<!-- Keep in step with ed-min-launcher-gui/known-apps.json: update this page whenever an app there is added, changed or removed. -->
# Companion apps found automatically
If one of these is installed, Cobra Launcher offers to add it, in the first-start setup and on the **Companion apps** tab. It comes with the settings below, and you can change them with **Edit...**.

| App | Default location | Type | Arguments |
|---|---|---|---|
| ED-UP | `%LOCALAPPDATA%\EDUP\launcher\ed-up-launcher.exe`<br>`%LOCALAPPDATA%\EDVR\launcher\ed-up-launcher.exe` | Pre-launch | `--update --install --dir "{productDir}"` |
| EDCoPilot | `%SystemDrive%\EDCoPilot\LaunchEDCoPilot.exe` | Parallel | None |
| EDDI | `%LOCALAPPDATA%\EDDI\Application\EDDI.exe`<br>`%ProgramFiles%\EDDI\EDDI.exe` | Parallel | None |
| EDDiscovery | `%ProgramFiles%\EDDiscovery\EDDiscovery.exe` | Parallel | None |
| EDHM-UI | `%LOCALAPPDATA%\EDHM-UI-V3\EDHM-UI-V3.exe` | Parallel | None |
| EDMarketConnector (EDMC) | `%ProgramFiles(x86)%\EDMarketConnector\EDMarketConnector.exe`<br>`%ProgramFiles%\EDMarketConnector\EDMarketConnector.exe` | Parallel | None |
| Elite Intel | `%LOCALAPPDATA%\Programs\elite-intel\elite-intel.exe` | Parallel | None |
| Elite Observatory | `%LOCALAPPDATA%\Programs\Elite Observatory\ObservatoryCore.exe` | Parallel | None |
| Exploration Buddy | `%LOCALAPPDATA%\Programs\Elite Dangerous Exploration Buddy\Elite Dangerous Exploration Buddy.exe` | Parallel | None |
| Odyssey Materials Helper | `%LOCALAPPDATA%\Elite Dangerous Odyssey Materials Helper Launcher\Elite Dangerous Odyssey Materials Helper Launcher.exe`<br>`%LOCALAPPDATA%\Elite Dangerous Odyssey Materials Helper Launcher\program\Elite Dangerous Odyssey Materials Helper.exe` | Parallel | None |

**Where it looks:** first in Windows' list of installed programs, so an app in a folder you chose yourself is found too. Then in the default locations, from top to bottom. ED-UP is only looked for in its default locations.

**Type:** *Pre-launch* apps run and finish before the game starts. *Parallel* apps run alongside it, and close when the game closes if Cobra Launcher started them.

**Arguments:** `{productDir}` becomes the folder of the game version you launch.

**Profiles:** ED-UP is ticked by default in profiles that use companion apps. The others you tick yourself.

**Not in the list, or not found?** Any other program works too: **Companion apps → Add...**.
