# Plan: v0.4 (release packaging, console log, keybinds)

Owner, 2026-12-08: "Implement 1 and 2. Then plan how the code will work for the controls. When that works we implement the same system for the graphics." Recorded as approval to build items 1 and 2 straight away. Decisions are in `docs/decisions/v0.4.md`.

## Scope
1. **Release packaging:** one script builds the two release exes (standalone and needs-.NET 10) plus a zip each, into `dist/`. The window title shows the version. The README gets a "Download and first run" section (which exe, SmartScreen, logging in).
2. **Console log to a file:** a setting, off by default. Everything the console shows is appended to one file, `launcher_gui_logs\console.log` next to the exe, kept under about 5 MB.
3. **Per-profile keybinds** (section "Keybinds design" below). Owner approved the design on 2026-12-08 ("Go build the first version of the keybind manager"). Graphics follows with the same mechanism once keybinds works.

## Non-scope
- Code signing, GitHub releases, update checks (the repo is private; the owner shares the files themselves).
- A log viewer in the GUI, per-launch log files, timestamps on every line.
- Graphics sets, until keybinds passes the smoke test.

## For the builder
- `AppContext.BaseDirectory` is the exe's folder, also for a single-file publish (`Assembly.Location` is empty there).
- The exe may sit in a folder we can't write (`C:\Program Files (x86)\Steam\steamapps\common\...` is Steam's default library). Then the log falls back to `%LOCALAPPDATA%\ed-min-launcher-gui\launcher_gui_logs` and says so once in the console. Never `%LOCALAPPDATA%\min-ed-launcher` (credential files live there).
- The log gets exactly what the console gets: masked when "Hide login tokens" is on, real tokens when it is off (the checkbox text says so).
- A log write must never break a launch: an IO error disables the log for the rest of the run, with one console line.
- `Application.ProductVersion` carries a `+<git hash>` suffix on .NET 8+; strip it for the title.
- The two publishes produce the same exe name; keep their outputs in separate folders.

## Spec

### Release script: `build-release.ps1` (repo root)
- PowerShell 5.1 compatible. Reads `<Version>` from the csproj. Runs `dotnet test`, then two publishes (`-c Release -r win-x64 -p:PublishSingleFile=true`; one `--self-contained -p:IncludeNativeLibrariesForSelfExtract=true`, one `--no-self-contained`) into `dist\<version>\standalone\` and `dist\<version>\needs-dotnet10\`.
- Result in `dist\<version>\`: `ed-min-launcher-gui-<version>-standalone.exe`, `ed-min-launcher-gui-<version>-needs-dotnet10.exe`, and a zip of each with the exe and `README.md`. Stops on the first failing command. `dist/` is git-ignored.

### Version in the title
`MainForm` title: `ED Launcher v0.4.0` (`AppVersion.Display` of the informational version, `+hash` stripped). The `[DEV: ...]` suffix stays after it.

### Console log
- Setting `logToFile` (bool, default false) in `gui_settings.json`. On Configuration → General → GUI: checkbox "Write the console to a log file", and a button "Open log folder" (creates the folder if needed and opens it in Explorer).
- `ConsoleLog` class: takes candidate folders (the exe folder's `launcher_gui_logs`, then the LocalAppData fallback) and a size limit (5 MB). `Write(string)` appends UTF-8 text, opening the file on first use in the first folder that works. When the file passes the limit it is renamed to `console.old.log` (replacing an older one) and a new `console.log` starts. The file stays open with `FileShare.ReadWrite` so it can be read while the GUI runs, and is flushed after each write. `Close()` on form closing and when the setting is turned off.
- `MainForm.appendConsole` writes to the log when `logToFile` is on. Each launch first writes a header line `==== 2026-12-08 20:15:30 Launch: <profile> ====`. The countdown's in-place updates are not logged (only its first text and the closing line end).

## Steps
~~1. Set version 0.4.0, plan, decisions, devlog.~~
~~2. Release script, version in the title (`AppVersion` + tests), README download/first-run section, `.gitignore` `dist/`.~~
~~3. `ConsoleLog` class + tests (temp folders only): append, rotation, fallback folder, disable after an IO error.~~
~~4. Setting, checkbox, button and MainForm wiring; docs (`data.md`, `architecture.md`, `smoke-test.md`, `human-todo.md`).~~
~~5. Keybinds design written below, for the owner to approve.~~

## Done when
- `build-release.ps1` produces the two exes and zips; the owner starts each once (human-todo).
- The title shows the version.
- With the log setting on, a dry run's output ends up in `launcher_gui_logs\console.log` next to the exe, tokens masked; off by default.
- Smoke test: the new C (log) and I (release exes) items pass.

## Keybinds design (approved 2026-12-08)
Owner's answers of 2026-12-08 are in `docs/decisions/v0.4.md`. Graphics reuses all of it with `Graphics` in place of `Bindings` (see the end).

### Idea in one paragraph
Binding sets are named copies of the game's `Options\Bindings` folder, kept in `%LOCALAPPDATA%\ed-min-launcher-gui\bindings\<set>\`. A profile picks a set (or "don't switch"). On launch, if no Elite game is running, the GUI snapshots the set, renames the game's folder to `Bindings.edgui-original` and puts a directory junction named `Bindings` in its place, pointing at the set. The game reads and saves the set through the junction. When no Elite game is running any more, the GUI compares the set with the snapshot (keeps the snapshot as a backup if the binds changed), removes the junction and renames the original back. The GUI checks for a swap that wasn't undone at startup and before every launch.

### Paths
- Game options: `%LOCALAPPDATA%\Frontier Developments\Elite Dangerous\Options\` (`Bindings`, later `Graphics`). Passed in, so tests use temp folders.
- Ours, under `%LOCALAPPDATA%\ed-min-launcher-gui\` (Debug builds: `...-gui-dev\`, so a dev set never mixes with real ones; the game folder is the real one either way):
  - `bindings\<set>\`: the sets.
  - `backups\bindings\<set>\<yyyyMMdd-HHmmss>\`: snapshots kept because the game changed the set; the 10 newest per set are kept.
  - `backups\original-bindings-<yyyyMMdd-HHmmss>\`: a one-time full copy of the game's own `Bindings` before the very first swap. (Outside `backups\bindings\` so no set name can collide with it.)
  - `swap_state_bindings.json`: `{ "kind": "Bindings", "set": "HOTAS", "snapshot": "<path>", "startedUtc": "..." }` while a swap is active; deleted after the restore. One file per kind, so graphics can be swapped at the same time. The snapshot goes straight into `backups\bindings\<set>\<time>\` and is deleted again if the set didn't change.

### States (read from the disk, never assumed)
`OptionsSwap.GetState()` for one kind:
| `Bindings` | `Bindings.edgui-original` | State | What the GUI does |
|---|---|---|---|
| real folder | absent | **Normal** | Can swap. |
| junction into our `bindings\` | present | **Swapped** | Restore when no game runs (also after a crash). |
| absent | present | **HalfRestored** (crash between the two restore steps) | Rename the original back. |
| junction into our `bindings\` | absent | **OriginalMissing** | Remove the junction, copy the set into a new real `Bindings`, say so. |
| real folder | present | **Conflict** | Touch nothing, no swaps; console says which two folders to sort out. |
| junction elsewhere / anything else | | **Foreign** | Touch nothing, no swaps; console explains. |
| absent | absent | **Missing** (game never ran) | No swaps; console says to start the game once. |

### Launch flow (`runOnceAsync`, profile has a set)
1. If any `EliteDangerous64` process runs: don't swap, say so in the console, launch anyway (the running game's bindings stay: the first account's set, or the game's own). (Owner, 2026-12-08.)
2. Recover a leftover swap (table above). Conflict or Foreign: launch without swapping, with a console warning.
3. Swap: copy the set to a snapshot folder, write `swap_state.json`, rename `Bindings` → `Bindings.edgui-original`, create the junction. Any failure undoes the steps done so far, warns, and launches without swapping. Never fails the launch itself.
4. Run min-ed-launcher as now.
5. Restore, after every run (completed, cancelled, login required, error), in the background, not tied to the launch's cancel token: poll every 5 s until no `EliteDangerous64` runs (console says once that it waits), then:
   - compare `*.binds` and `*.start` in the set with the snapshot (the game writes `*.backup` files and `BindingLoadingErrors.log` on every start, so those don't count). Changed: move the snapshot to `backups\bindings\<set>\<time>\` and say "Bindings set HOTAS was changed in game; the previous version is in ...". Unchanged: delete the snapshot.
   - remove the junction (only after checking it is our junction; never a recursive delete), rename the original back, delete `swap_state.json`.
   If the GUI is closed while it waits, the next start finishes it (step 2, with the snapshot compare from `swap_state.json`).
6. Auto-restart swaps again for the next run. A launch while a restore is waiting sees the game running, so step 1 applies.

### Code
- `Junction` (P/Invoke `DeviceIoControl` with `FSCTL_SET_REPARSE_POINT`, mount-point tag; no admin rights needed, unlike symlinks): `Create(link, target)`, `IsJunction(path)`, `TargetOf(path)` (`DirectoryInfo.LinkTarget`), `Remove(link)` (checks it's a junction, then non-recursive `Directory.Delete`). No `mklink` (that's a started process, which tests can't do).
- `OptionsSwap(kind, optionsFolder, ourFolder, isGameRunning)`: `GetState`, `Recover`, `SwapIn(set)`, `Restore()`, the compare and the backups. `isGameRunning` is a `Func<bool>` (real: `Process.GetProcessesByName("EliteDangerous64")`), so tests fake it. Every result comes back as console lines; nothing throws into the launch.
- `OptionSets(kind, ourFolder)`: list, "save the game's current folder as a new set" (copies `Bindings`, or the original if swapped, without `*.backup` and `*.log`), rename (updates profiles), delete (refused while a profile uses it or it's linked), name check (valid folder name, unique ignoring case).
- Profile field `bindingsSet` (string, `""` = don't switch; `docs/data.md`).
- UI: a **Bindings** sub-tab under Configuration (set list; Save current bindings as..., Rename, Delete, Open sets folder, Open game folder). The profile editor gets a "Bindings" dropdown ("Don't switch" + the sets).

### Steps (one commit each)
~~6. `Junction` + tests (junctions in temp folders).~~
~~7. `OptionsSwap`: states, swap, restore, compare, backups, recovery + tests (temp options folder, fake `isGameRunning`).~~
~~8. `OptionSets` + profile field `bindingsSet` + tests.~~
~~9. UI: Bindings sub-tab, profile editor dropdown.~~
~~10. MainForm: recovery at startup, swap/restore around each run, the wait-for-game restore; docs (`data.md`, `architecture.md`, `launcher.md`, `gotchas.md`), smoke-test section J (keybinds), human-todo.~~
~~10a. After the owner's first test: Open folder opens `bindings\`; new **Load into game...** (copies a set over the game's own folder for good, backup in `backups\game-bindings\<time>` first; see `docs/decisions/v0.4.md`).~~

### Graphics afterwards (once keybinds passes the smoke test)
~~11. `OptionsSwap`/`OptionSets` with kind `Graphics`, profile field `graphicsSet`, a Graphics sub-tab and dropdown. Compared files: `*.xml`, `*.fxcfg`, `*.start`. `DisplaySettings.xml` (resolution, monitor, VR/flat) is part of the set, which is probably the point (a VR profile and a flat one).~~ Built with one `OptionSetsPage` class that fills both the Bindings and the Graphics tab.

### Profile order (owner, 2026-12-08)
~~12. Move profiles up and down: two small buttons on the Profiles tab. The order is the order of `gui_profiles.json`, used by every profile list.~~

### Steam account (owner, 2026-12-09)
~~13. "Steam account" in the profile's CMDR dropdown: logs in with `/steam`, no CMDR needed; refused with a message when the GUI wasn't started by Steam. Profile field `steamAccount`.~~

### Risks to check first
- Does the game follow the junction when it saves (it may write a temp file and rename it)? Smoke test: change a binding in game, quit, the set has the change and the original folder doesn't.
- Antivirus or OneDrive "known folder" redirection of LocalAppData (rare): the junction target must be a local NTFS folder; `SwapIn` checks and refuses otherwise.
