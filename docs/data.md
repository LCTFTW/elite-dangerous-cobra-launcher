# Data

Folder (v0.8 on): `%LOCALAPPDATA%\ed-min-launcher-gui` (`AppFolders.Release()`), the launcher's own folder, which also holds the bindings and graphics sets and their backups.

Up to v0.7 the files lived in `%LOCALAPPDATA%\min-ed-launcher` (`AppFolders.MinEdLauncher()`), **min-ed-launcher's own config folder**. Its `settings.json` and credential files live there and are **not ours** (hard invariant: never write or delete them). v0.1 wrongly created `settings.json` with `[]` when it was missing; v0.2 stopped that.

**One-time copy (v0.8, `SettingsMigration`):** a Release main window started without `--data-dir` copies the four files from the old folder when none of them is in the new one. It reads them by name only, copies to `<file>.migrating` and then renames, and never changes the old folder (so v0.7 still starts from it; the old copies just go stale). While a copy is incomplete, a marker file `gui_migration.pending` sits in the new folder (made before the first file, deleted after the last). A failed copy deletes what it wrote and the marker; if it can't, the marker stays and the next start copies again over the leftovers. Either way that run uses the old folder and the next start tries again. The main-window lock is taken before the copy: a second main window doesn't copy, and uses the old folder while the copy is pending. The console says what happened. The login check (`LoginStatus`) still looks in min-ed-launcher's folder.

**Dev folder:** Debug builds (`AppFolders.Ours()`) keep the `gui_*.json` files, sets and fallback log folder in `%LOCALAPPDATA%\ed-min-launcher-gui-dev` instead, and any build takes `--data-dir <folder>` (title bar shows `[DEV: <folder>]`). min-ed-launcher itself still uses its own folder, so logins are shared. Arguments are parsed by `StartupArgs`.

**Read-only store (v0.7):** a secondary window (`--secondary`) opens its `AppStore` read-only. Changes apply in memory only; no `gui_*.json`, `.tmp` or `.bak` file is written, renamed or created, and a missing folder isn't created. An unreadable file is reported but left as it is (defaults for that window).

All files are owned by the GUI, and their field names are fixed (existing user files must load):

### `gui_settings.json`: a single object
| Field | Type | Default |
|---|---|---|
| `dryRun` | bool | false |
| `minEdLauncherExecutable` | string | `""` (file name, relative to `gameDir`) |
| `gameDir` | string | `""` |
| `autoRun` | bool | false |
| `autoClose` | bool | false |
| `lastProfileId` | int? | null |
| `lastCmdrIndex` | int? (v0.10): the CMDR of the last launch; saved with `lastProfileId` when a launch starts | null |
| `lastSteamAccount` | bool (v0.10): the last launch used the Steam account (`lastCmdrIndex` is then null) | false |
| `autoRunDelay` | int (seconds): the auto-launch countdown (at least 5 from v0.8, `LaunchDelay`) and the auto-close countdown (as is) | 5 |
| `colorMode` | string: `system`, `light` or `dark` (v0.3) | `"system"`; case-insensitive, unknown values mean system |
| `hideTokens` | bool (v0.3): mask login tokens, and from v0.14 the account's full name, email and Steam ID, in the console ("Hide sensitive information") | **true** (also when missing) |
| `logToFile` | bool (v0.4): append the console to `launcher_gui_logs\console.log` next to the exe | false |
| `windowZoom` | double (v0.5): main window zoom, 1.0 = the designed layout at the current Windows scale | 1.0; used clamped to 0.75–4.0 and to what fits the screen (fitting wins); the file isn't rewritten on load |
| `windowLeft`, `windowTop` | int? (v0.5): main window position in screen pixels, saved on close | null = Windows' default position; also used when the saved position is no longer on a screen |
| `companionAppsEnabled` | bool (v0.6): the Companion apps tab's global switch | false. Adding an app to an **empty** list switches it on (saved); adding to a non-empty list never changes it |
| `checkForUpdates` | bool (v0.9): check for Cobra Launcher and min-ed-launcher updates at start, at most once a day | **true** (also when missing) |
| `lastUpdateCheck` | DateTimeOffset? (v0.9): when the last Cobra Launcher check worked; only the start-up check reads it | null = never; a time in the future counts as due |
| `primaryControls` | array of strings (v0.12.3): the Main controls tab's list, by action id: a control's `.binds` element name, or for an axis paired with its buttons (`controls.json`, `primary`) the pair's first control. Saved in game order; an empty array shows nothing. Saved as null while the list equals the defaults, so a later change of the defaults reaches it | null = the defaults from `controls.json`; a non-array reads as null, non-string, blank and repeated items are dropped; ids the table no longer has are ignored |
| `deviceNames` | object (v0.12.1): the user's own names for controller devices, `{ "<device>": "<name>" }`, the device as `.binds` files write it (`231D0200`, or the game's name such as `SaitekX52`); keys case-insensitive, saved sorted (`NameMap`) | `{}`; a null, a non-object, non-string values and blank keys or names read as missing |

**The last pair (v0.10, `LaunchAccount.Remembered`):** the main window starts on `lastProfileId` and the remembered account: `lastSteamAccount`, else `lastCmdrIndex`. A file from before v0.10 has neither; then the account is the one that version launched the last profile with: the Steam account for `steamAccount`, or for `steamCompatible` when Steam started the window, else `CmdrIndex`. The file isn't rewritten until the next launch. Deleting the CMDR `lastCmdrIndex` names keeps the field (auto-run then finds it missing instead of launching another account), and a new CMDR never gets that index.

v0.1 resets the whole file to defaults if it doesn't have exactly 7 keys (so v0.1 can't read a v0.3 file; v0.2 ignores `colorMode` and `hideTokens`). v0.2 must tolerate extra and missing keys.

**Console log (v0.4):** not in this folder. `launcher_gui_logs\console.log` sits next to the exe (an installed copy, v0.9: always the fallback, as updates replace the exe's folder; fallback `AppFolders.LogsFallback()`: `%LOCALAPPDATA%\ed-min-launcher-gui\launcher_gui_logs`, `-dev` in Debug builds from v0.8, when that can't be written), rolled over to `console.old.log` at 5 MB. It holds what the console showed, except that min-ed-launcher's login tokens, and from v0.14 the account's name, email and Steam ID, are always masked (v0.8, whatever `hideTokens` says).

### `gui_cmdrs.json`: array
`{ "index": int?, "username": string, "alias": string }`. `alias` is the min-ed-launcher `/frontier` profile name, and `username` is only shown in the UI and can be renamed (v0.14). `index` and `alias` never change. The array order is the display order (v0.14: Move up / Move down).

### `gui_profiles.json`: array, in the order the lists show
`{ "id": int?, "name": string, "CmdrIndex": int?, "product": string, "vr": bool, "AutoRestart": bool, "RestartDelay": int?, "steamCompatible": bool, "steamAccount": bool, "extraArgs": string, "bindingsSet": string, "graphicsSet": string, "companionApps": bool, "companionAppIds": int[], "productDir": string }`
- The array order is the display order (v0.4: Move up / Move down on the Profiles tab, in the right-click menu since v0.14). v0.2 and v0.3 sorted by `id` on load and saved in that order, so their files load unchanged; those versions show a moved list in `id` order.
- `CmdrIndex` refers to `Cmdr.index`. null for a Steam account profile. **v0.10:** the preferred CMDR; clicking the profile pre-selects it in the CMDR list, and the selected CMDR launches. null = none (v0.10 profiles often have none; older versions then show "no CMDR" and won't launch them).
- `product` is one of `edo` (Odyssey), `edh4` (Horizons), `edh` (Horizons legacy), or null.
- `steamCompatible` (v0.3, default false): launch with `/steam` when the GUI was started by Steam (`docs/launcher.md`, "Steam login"). v0.2 ignores it. **v0.10 ignores it too** (the Steam account is its own CMDR entry) and keeps the value when it saves the profile, except that moving the preferred CMDR away from the Steam account clears it. An old file's last launched profile with it still starts a Steam-started window on the Steam account (see "The last pair").
- `steamAccount` (v0.4, default false): the profile logs in with the Steam account, not a CMDR ("Steam account" in the CMDR dropdown). `CmdrIndex` is null and `steamCompatible` is saved true too, so v0.3 uses `/steam` for it when started by Steam (and says "no CMDR" otherwise). v0.2 shows it without a CMDR. **v0.10:** the preferred CMDR is the Steam account (pre-selects it, when it's listed).
- `extraArgs` (v0.3, default ""): extra min-ed-launcher arguments, appended after the GUI's own (`docs/launcher.md`, "Invocation"). v0.2 ignores it.
- `bindingsSet` (v0.4, default ""): name of the bindings set linked in for this profile's launches; "" = don't switch. A name that no longer exists launches with the game's own bindings and a console line. Older versions ignore it.
- `graphicsSet` (v0.4, default ""): the same for graphics sets.
- `companionApps` (v0.6, default false): start this profile's ticked companion apps (only while `companionAppsEnabled` is on).
- `companionAppIds` (v0.6, default `[]`): the ticked `gui_companions.json` ids. Ids that don't exist are ignored. Removing an app removes its id from every profile (profiles are saved first). In code it's an `IdList` so `Profile` keeps value equality.
- `productDir` (v0.6, default ""): the product folder for the `{productDir}` token; "" = detect it under `<gameDir>\Products` (`ProductFolder`, `docs/launcher.md`). Used as set even if the folder is missing.
- **Mixed casing is real**: keep `CmdrIndex`, `AutoRestart`, `RestartDelay` as-is when writing.

### `gui_companions.json` (v0.6): array, in the order the tab shows and the apps start
`{ "id": int?, "name": string, "path": string, "args": string, "mode": string, "killOnQuit": bool, "defaultOn": bool }`. Missing file = no apps.
- `path`: full path to the `.exe`. `name` defaults (in the dialog) to the exe's file description, else its file name.
- `args`: split like `extraArgs`; `{gameDir}` and `{productDir}` are filled in per launch (`docs/launcher.md`, "Companion apps").
- `mode`: `preLaunch` (run and wait before every run) or `parallel` (start alongside the game). Case-insensitive; missing or unknown means parallel.
- `killOnQuit` (default true): close it at the end of the launch if the launch started it. Ignored for pre-launch apps.
- `defaultOn` (default false): pre-ticked in profiles that switch companion apps on.
- Older versions don't read this file and ignore the new profile and settings fields.

### `known-apps.json` (v0.9): next to the exe, not in this folder
Shipped with the launcher (install folder, both zips; `CopyToPublishDirectory`, kept out of the single-file bundle). Read once per run by `KnownApps`; the launcher never writes it. Used by the setup and the Companion apps tab to offer installed apps.
`{ "version": 1, "apps": [ { "id": string, "name": string, "uninstall": { "name": string, "exe": string }, "program": string, "paths": [string], "args": string, "mode": string, "defaultOn": bool, "killOnQuit": bool } ] }`
- `uninstall` (v0.9.1, optional): the app's entry in Windows' uninstall list (`HKCU`/`HKLM` `...\CurrentVersion\Uninstall`, 64- and 32-bit). `name` is the entry's display name, or its start before a space (`EDDiscovery` matches "EDDiscovery 19.1.2"; `EDDI` doesn't match `EDDiscovery`); `exe` is the exe inside its install folder (`InstallLocation`, else the folder of `DisplayIcon`), maybe in a subfolder, never outside it. Tried before `paths`, so a folder the user chose is found. A rule without a name or exe is ignored. v0.9 ignores the field.
- `paths`: tried in order, the first that exists wins. Tokens (case-insensitive): `{localAppData}`, `{appData}`, `{programFiles}`, `{programFilesX86}`, `{systemDrive}` (v0.9.1, `C:\`), `{steamLibraries}` (each Steam library's `steamapps\common`). Unknown tokens and relative paths are skipped.
- `program` (v0.14, optional): for an app that starts through a launcher which exits, the exe that keeps running, relative to the launcher's folder and never outside it. A companion app whose exe has the file name of the `uninstall` exe or of a path counts as that launcher, in any folder; the program then counts as the app for the running check, Kill and the close at the end. Older versions ignore the field.
- `args`, `mode`, `defaultOn`, `killOnQuit`: copied into the new `gui_companions.json` entry, with the same defaults (`parallel`, false, true).
- The user-facing list is `docs/supported-apps.md` (v0.14, linked from the README), with each app's locations, type and arguments: update it in the same commit whenever an app here is added, changed or removed.
- Comments and trailing commas are allowed. Entries without an id, a name, or a path or `uninstall` rule are skipped. A missing or broken file, or a `version` above 1, gives no apps and one console line at start.
- v0.9 lists ED-UP only (EDUP, else EDVR, under `%LOCALAPPDATA%`). v0.9.1 adds EDMarketConnector, EDDiscovery, Odyssey Materials Helper (its program exe; since v0.14 its launcher, which updates it, with the program exe as the second path), EDHM-UI, Elite Observatory, EDCoPilot (`LaunchEDCoPilot.exe`), Elite Intel, Exploration Buddy and EDDI (`docs/decisions/v0.9.1.md`).
- A detected app counts as already added when a companion app's path is any of its candidates (every uninstall-entry and `paths` location, and the `program` of each), not only the one found.

### `gui_crash.log` (v0.12)
Plain text, appended, never read by the launcher. Each unexpected error (`Program`'s handlers) adds an entry: a `==== <time> | Cobra Launcher <version> | <Windows version>` line, the exception (`Exception.ToString()`: type, message, stack trace, inner exceptions) and the last 50 console lines as the log file has them (masked). Written to the data folder in use (`--data-dir` included; not by a secondary window, which writes nothing there); the error dialog says where. Nothing trims it; users can delete it.

### `controls.json` (v0.12): next to the exe, not in this folder
Shipped like `known-apps.json` (install folder, both zips, kept out of the single-file bundle). Read once per run by `ControlNames`; never written. The control viewer's table: the in-game Controls tabs, their sections in menu order, and each control's readable name. Names come from EDRefCard2's `controlsData.py` (MIT, `THIRD-PARTY-NOTICES.md`) in sentence case; tabs and sections were drafted from the game's menus.
`{ "version": 1, "tabs": [ { "id", "name", "preset": 0-3, "sections": [ { "id", "name" } ] } ], "controls": { "<.binds element>": { "section": "<section id>", "name": string } } }`
- `preset`: which `StartPreset.4.start` line the tab follows (assumed: 0 General, 1 Ship, 2 SRV, 3 On foot; checked in the smoke test). Clamped to 0-3.
- Section ids are unique across tabs; a control names one. Entries without an id or name, a section listed twice, or a control with an unknown section are skipped, and the viewer's status line says how many. A missing or broken file, or a `version` above 1, gives an empty table: every control then shows under "Other" with its element name.
- Controls a `.binds` file has that the table doesn't know go to an "Other" tab, by element name.
- `"primary": [ { "tab": "<tab id>", "name": string, "controls": ["<.binds element>", ...], "default": bool } ]` (v0.12.3, optional): pairs and defaults for the Bindings page's **Main controls** list. An entry is one action; its controls are the ways to do it (an axis and its two buttons, or one control), and it counts as bound when any of them is. In the **Edit list** window an entry is one toggle under its name, at its first control; every other control in `controls` is a toggle of its own. Entries without `"default": false` make the default list (shipped: 10 ship actions); the others only pair an axis with its buttons (SRV and on-foot axes). The first entry that names a control wins it, and controls the table doesn't know are dropped from an entry. Entries without a name or controls, or with a tab id not in `tabs`, are skipped and counted with the others. Still `"version": 1`: the fields are new and optional, and the file ships with the exe.
- The viewer reads the game's files read-only: `StartPreset.4.start`, `<preset>.<major>.<minor>.binds` in the set or `Options\Bindings` folder, else `<game>\Products\<product>\ControlSchemes\<preset>.binds` and `DeviceMappings.xml` there. It never writes a `.binds` file. **Upload to EDRefCard** sends one of those files to `https://edrefcard.info/api/v1/generate` (`docs/decisions/v0.12.md`).

### `devices.json` (v0.12.1): next to the exe, not in this folder
Shipped like `controls.json`. Read once per run by `DeviceTable`; never written. Names for controller devices the game's `DeviceMappings.xml` doesn't know.
`{ "version": 1, "vendors": { "<4-digit vendor id>": "<brand>" }, "devices": { "<vendor id><product id>": "<model>" } }`
- A device id is 8 hex digits, vendor then product, as `.binds` files write it. A listed model wins; else a known vendor gives "<brand> device <product id>". Ids of the wrong length and blank names are skipped. A missing or broken file, or a `version` above 1, gives no names.
- Models are added only once checked against a real device (the name Windows shows).
- The viewer names a device in this order: `deviceNames` in `gui_settings.json`, the game's `DeviceMappings.xml`, Windows' name (the registry's `MediaProperties\PrivateProperties\Joystick\OEM\VID_xxxx&PID_xxxx\OEMName`, read only), this table, else "Device <id>". Key names can come from the game's `DeviceButtonMaps\<device>.buttonMap` files (in `ControlSchemes` and in the bindings folder, the latter winning), read only.

### `graphics.json` (v0.13): next to the exe, not in this folder
Shipped like `controls.json`. Read once per run by `GraphicsNames`; never written. The graphics viewer's and the Key settings tab's names.
`{ "version": 1, "sections": [ { "id", "name" } ], "settings": [ { "id": "<file>:<element>", "name": string, "section": "<section id>", "values": { "<raw>": "<label>" }, "flag": bool } ], "key": [ { "name": string, "settings": ["<file>:<element>", ...], "format": string, "compute": "hz" | "fpscap" | "hud" } ] }`
- `<file>`: `display` (`DisplaySettings.xml`), `settings` (`Settings.xml`), `quality` (the active preset's `.fxcfg`: the set's newest `Custom.<major>.<minor>.fxcfg`, or the game's `Products\<product>\OptionDefaults\<preset>.fxcfg`).
- `values` (optional) labels raw values; `flag` shows 0/1 as No/Yes; `true`/`false` always show as Yes/No. A raw value without a label shows as it is (decimals trimmed). Labels are a draft until checked against the game's menu.
- Sections in viewer order; a setting names one, and settings show in table order within it. Elements the table doesn't know go to the `other` section (or a last "Other" section) by element name.
- `key`: the Key settings rows. `format` is a `string.Format` over the shown values (default: joined with spaces); `compute` derives the value: `hz` (numerator / denominator as Hz), `fpscap` (the limit, or "off"), `hud` (whether `GraphicsConfigurationOverride.xml` has a `GUIColour` element; needs no settings).
- Entries without an id or name, a bad id, an unknown section or compute, or listed twice are skipped and counted in the status text. A missing or broken file, or a `version` above 1, gives an empty table: every value shows under "Other" by element name.

### Bindings and graphics sets (v0.4): not in this folder
`%LOCALAPPDATA%\ed-min-launcher-gui\` (Debug builds: `ed-min-launcher-gui-dev\`):
- `bindings\<set>\`: one folder per set, a copy of the game's `Options\Bindings` (without `*.backup` and `*.log`).
- `backups\bindings\<set>\<yyyyMMdd-HHmmss>\`: the set's **versions** (v0.12.2: listed on the Bindings tab, `SetVersions`). A copy of the set before a launch in which the game changed it, one saved by hand (**Save version**), or the set's files just before a restore. A second one in the same second gets `-2`, `-3`. The 10 newest automatic ones per set (changed in game, before restore) are kept; ones saved by hand stay until deleted. While a set is linked in, the launch's snapshot sits here too (named in the state file below): not a version, not listed, never pruned.
- `version.json` in a version's folder (v0.12.2, optional): `{ "kind": "manual" | "beforeRestore", "note": string }`. Missing = changed in game (every backup from before v0.12.2). Unreadable or an unknown kind = shown as Unknown and never pruned (v0.13.2; changed in game before). `note` only for `manual`, trimmed, at most 80 characters. A restore copies back only `*.binds` and `*.start`, never this file. v0.12.1 and earlier ignore it and prune the 10 newest folders of any kind, so they can delete versions saved by hand. A restore never prunes the version it restored, and restoring a version that matches the set copies nothing.
- `backups\deleted-bindings\<set> <yyyyMMdd-HHmmss>\` (v0.12.2): a deleted set's versions, moved there so a new set of that name starts without them. Saving a new set or renaming one onto a name that still has versions (from a set deleted before v0.12.2) moves those aside the same way. Never pruned (the README tells users they can tidy it). Restore refuses a version without `*.binds`/`*.start` files; Save and Restore are refused while the set is linked in.
- `backups\original-bindings-<yyyyMMdd-HHmmss>\`: one full copy of the game's own `Bindings`, made before the first swap.
- `backups\game-bindings\<yyyyMMdd-HHmmss>\`: the game's own `Bindings` before **Load into game** copied a set over it; the 10 newest are kept.
- `swap_state_bindings.json`: `{ "kind", "set", "snapshot", "startedUtc" }`, only while a set is linked in.

Graphics sets work the same way with `graphics` in place of `bindings` (`graphics\<set>\`, `backups\graphics\...`, `backups\original-graphics-<time>\`, `backups\game-graphics\<time>\`, `swap_state_graphics.json`). A graphics set is a copy of `Options\Graphics`; a run counts as a change when a `*.xml`, `*.fxcfg` or `*.start` file differs.

While a set is linked in, the game's `Options\Bindings` is a junction to the set and the game's own folder is `Options\Bindings.edgui-original`. See `docs/architecture.md`.

### IDs
v0.1 assigns `Count` as the new id/index, which collides after a delete. v0.2 uses `max+1`. From v0.7, deleting the profile `lastProfileId` points at clears it, and a new profile never gets the id `lastProfileId` still holds (older files can name a deleted profile), so a new profile can't become the auto-launch target by accident. From v0.8, deleting a CMDR that profiles use sets their `CmdrIndex` to null (profiles saved first, then CMDRs), and a new CMDR never gets an index a profile still points at (from v0.10, nor `lastCmdrIndex`).

Saves write `<file>.<process id>.tmp` and then replace the file (v0.7; before, `<file>.tmp`), so two windows on the same folder never share a temp file.
