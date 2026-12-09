# Plan: v0.6 companion apps

Branch `v0.6-companion-apps`. Decisions: `docs/decisions/v0.6.md`. Devlog: `docs/devlog/v0.6.md`.

**Status: building. Next: step 4 (`CompanionProcesses`).**

## Scope
- A **Companion apps** tab (top level: Console | Companion apps | Configuration) with a global "Start companion apps with launches" switch and a list of apps: icon, name, mode, status. Buttons: Add, Edit, Remove, Move up, Move down, Start, Start for this launch, Kill.
- Each app: name, exe path, arguments (with `{gameDir}` / `{productDir}` tokens), mode (**pre-launch**: run and wait for it to exit; **parallel**: start and leave running), **kill when the game quits** (parallel only), **default on**.
- Profiles: a "Start companion apps" switch and a ticked list of apps in the profile dialog. "Default on" apps are pre-ticked.
- Launch: pre-launch apps run (in list order, one at a time) before every run, then parallel apps start, then min-ed-launcher. Apps that are already running are skipped and never killed automatically. At the end of the launch, apps the GUI started with "kill when the game quits" are closed.
- ED-UP: when its launcher is found and isn't in the list, the tab offers "Add ED-UP", pre-filled as a pre-launch, default-on app with its update hook arguments.

## Non-scope
- The news tab (backlog).
- Shortcuts (`.lnk`), scripts (`.bat`/`.cmd`), `steam://` URLs as companion apps.
- Reading or changing min-ed-launcher's own `processes` / `shutdownProcesses` (`settings.json` is not ours). The README warns about running an app from both places.
- Installing ED-UP, managing its settings (rest of the backlog's "ED-UP support").
- Apps started after the game is up, or after it shuts down (`shutdownProcesses`-style).
- The two known bugs in `docs/known-bugs.md`.

## For the builder
- **You can't run the app or any companion app.** Starting, killing, elevation, icons and status are smoke items. Put matching, token filling, detection and data handling in classes without UI, with unit tests that only use temp folders and injected values. Tests must not enumerate or start real processes: inject the process list.
- **Verify first:**
  - ~~Product folder names.~~ Checked 2026-12-09: they come from Frontier's product list, not fixed names. Owner chose detection on disk plus a per-profile override (decisions file, "Product folder: detect, with an override").
  - ED-UP's hook: read its source (`github.com/characterecho-sean/ed-unofficial-patch`, the launcher's argument handling) for `--update --install --dir`: does it exit by itself without starting the game, its exit codes, whether it can prompt for input, and how it elevates for a game under Program Files (a separate elevated helper, or does the exe itself require admin?). Its wiki only documents the command. Record the findings in `docs/launcher.md`.
  - Whether `ProcessStartInfo.ArgumentList` is honoured with `UseShellExecute = true` on .NET 10 (needed for the elevation fallback). If not, build the string with the same quoting rules and say so in the decisions file.
- **Steam environment:** when Steam started the GUI, the environment has `SteamAppId`/`SteamGameId` = 359320 (`SteamLaunch`). Companion apps must not inherit them (a Steam-aware app would think it's Elite). Remove both from `ProcessStartInfo.Environment`. The shell-execute fallback can't do that; log a line when it's used.
- **Elevation:** an exe that requires admin fails `Process.Start` with `UseShellExecute = false` (Win32 error 740). Retry once with `UseShellExecute = true` (UAC prompt). A process started that way has no redirected output, and a non-elevated GUI may not be able to read its path or kill it (access denied → console line, treat as "running, not ours").
- **Running detection** uses the full image path (`QueryFullProcessImageName` with `PROCESS_QUERY_LIMITED_INFORMATION`, which also works on elevated processes; `Process.MainModule` throws on them). Compare full paths case-insensitively after `Path.GetFullPath`. When a process's path can't be read, fall back to comparing the process name with the exe's file name without extension. When unsure, count it as running: a skipped start is better than a second instance or a wrong kill.
- **Many apps are stubs** that start the real process and exit, or restart themselves. So "the GUI started it" is recorded per app (exe path), not per PID: at the end of the launch every instance of that exe path is closed, as long as none was running before the GUI started it.
- **Don't block the UI:** process enumeration, waiting and killing run on worker threads; the status refresh too.
- **Zoom (`docs/gotchas.md`):** controls added after `OnLoad` aren't zoomed, and anchors are frozen to top-left. Build the new tab in the designer or in the `MainForm` constructor (like `OptionSetsPage`), at fixed positions in the 819x754 layout. The `ListView`'s small icons (`ImageList`) won't scale with the zoom; fine for v0.6. The new dialog uses `FormZoom.ZoomDialog`.
- **Invariants at risk:** existing `gui_*.json` must keep loading (new file and new optional fields only, missing = defaults). Never write min-ed-launcher's files. `ArgumentList` only. No credentials: companion output is masked by `TokenMasker` when `hideTokens` is on, like min-ed-launcher's.

## Spec

### Data (`Models.cs`, `AppStore`, `docs/data.md`)
`gui_settings.json`, new field:

| Field | Type | Default |
|---|---|---|
| `companionAppsEnabled` | bool: the tab's global switch | false. Adding an app to an **empty** list switches it on (saved); adding to a non-empty list never changes it. |

New file `gui_companions.json`: array in display order (missing file = empty list):

| Field | Type | Default |
|---|---|---|
| `id` | int | `max+1` on add |
| `name` | string | the exe's `FileDescription`, else its file name without extension |
| `path` | string: full path to the `.exe` | `""` |
| `args` | string: split like `extraArgs` (`LaunchArgs.SplitExtra`); tokens allowed | `""` |
| `mode` | string: `preLaunch` or `parallel` | `"parallel"`; case-insensitive, unknown values mean parallel |
| `killOnQuit` | bool (ignored for pre-launch apps) | false |
| `defaultOn` | bool | false |

`gui_profiles.json`, new fields:

| Field | Type | Default |
|---|---|---|
| `companionApps` | bool: start companion apps with this profile | false |
| `companionAppIds` | int[]: the ticked apps | `[]`; ids that don't exist are ignored |

Removing an app also removes its id from every profile (profiles saved first, then companions), so a later `max+1` can't inherit old ticks.

### Tokens and product folder (`CompanionArgs`, new, unit tested)
`Build(app, gameDir, productDir)` splits `args` with `LaunchArgs.SplitExtra`, then replaces `{gameDir}` and `{productDir}` inside each argument (so a path with spaces stays one argument). Tokens are case-sensitive; unknown `{...}` text is left as it is. Returns the argument list, or a reason to skip the app when a token it uses has no value (`gameDir` empty, or no product folder found).

**Product folder (`ProductFolder`, new, unit tested).** min-ed-launcher takes the folder from Frontier's product list (the `directory` field or the SKU, depending on platform and which exists on disk) and follows a `<name>.rdr` redirect file (first listed path that exists). The GUI can't read that list, so:
- `Detect(gameDir, product)`: under `<gameDir>\Products`, try the known names for the product in order; for each, a `<name>.rdr` whose first existing listed folder wins, else the folder `<name>` if it exists. First hit wins; none → null.
  - `edo`, `edh4`: `elite-dangerous-odyssey-64` (Steam/Epic, seen on the owner's Steam install), `FORC-FDEV-DO-1000` (Odyssey SKU), `FORC-FDEV-DO-38-IN-40` (Horizons 4.0 SKU). The 4.0 client is shared, so both products use the same list.
  - `edh`: `elite-dangerous-64` (expected Steam/Epic name, unverified), `FORC-FDEV-D-1010` (seen on the owner's Steam install).
- `Resolve(override, gameDir, product)`: the profile's override when it's set (used even if missing: the user chose it; a missing folder gives a console line and the app is skipped), else `Detect`.

New profile field `productDir` (string, default `""` = detect): the override.

### ED-UP detection (`EdupDetector`, new, unit tested)
`Find(localAppData)`: `<localAppData>\EDUP\launcher\ed-up-launcher.exe`, else `<localAppData>\EDVR\launcher\ed-up-launcher.exe`, else null. Read-only, `File.Exists` only. The real call passes `Environment.GetFolderPath(LocalApplicationData)`.
"Add ED-UP" pre-fills: name `ED-UP update`, that path, args `--update --install --dir "{productDir}"`, mode pre-launch, default on.

### Processes (`CompanionProcesses`, new)
- `IsRunning(path, processes)`: pure matcher over an injected list of `(pid, path?, name)` (unit tested); the real list comes from `Process.GetProcesses()` + `QueryFullProcessImageName`.
- `StartParallel(app, args)`: `UseShellExecute = false`, `WorkingDirectory` = the exe's folder, `ArgumentList`, Steam variables removed, no redirection. Error 740 → shell-execute retry.
- `RunPreLaunchAsync(app, args, output, token)`: as above, plus stdout/stderr redirected and read in chunks (the `LauncherProcess` way), each line shown in the console with a `[<name>] ` prefix and passed through `TokenMasker`; stdin redirected and closed at once so a "press any key" can't hang it. Waits for exit. Cancel kills the process tree. Returns the exit code, or the start error.
- `CloseAllAsync(path)`: for each instance: `CloseMainWindow()`, wait up to 5 s for all of them, then `Kill(entireProcessTree: true)` on the ones left. Access denied → console line, carry on.

### Companion apps tab (UI, `CompanionAppsPage` or `MainForm.Companions.cs`)
- Top: checkbox **Start companion apps with launches** (`companionAppsEnabled`, saved on change). Below it, when `EdupDetector` finds ED-UP and no app's path equals it: `ED-UP found: <path>` and an **Add ED-UP** button.
- `ListView` (details, small icons from `Icon.ExtractAssociatedIcon`, a blank icon when the exe is missing). Columns: Name, Mode (`Pre-launch`/`Parallel`), Kill on quit, Default on, Status (`Running`, `Running (started by launch)`, `Not running`, `Missing exe`). Status refreshes every 2 s while the tab is visible and the window isn't minimised, on a worker thread.
- Buttons: **Add**, **Edit** (also double-click), **Remove** (confirm; says how many profiles use it), **Move up**, **Move down**, **Start** (starts it now, untracked; if it's already running, a message and nothing else), **Start for this launch** (only while a launch is active: starts it like a parallel app and tracks it, so "kill when the game quits" applies), **Kill** (confirm, then `CloseAllAsync`).
- Edit dialog `EditCompanionApp` (new form, zoomed like the other dialogs): Name; Exe path + Browse (`*.exe` filter); Arguments, with a hint line `{gameDir} = game folder, {productDir} = the profile's product folder`; Mode radio buttons Pre-launch / Parallel; Kill when the game quits (disabled for pre-launch); Default on. Save requires a name and an existing `.exe`.

### Profile dialog (`EditProfile`)
A new group "Companion apps": checkbox **Start companion apps** and a `CheckedListBox` of all apps in list order. A new profile starts with the checkbox ticked if any app is default on, with those apps ticked. Ticking the checkbox on a profile with no ticked apps ticks the default-on apps. Unticking keeps the ticks (saved, unused). The list is disabled while the checkbox is off. Below the list: **Product folder** text box + Browse (folder picker), with a grey hint showing the detected folder (or "not found") when it's empty. When the global switch is off, a note says "Companion apps are switched off on the Companion apps tab".

### Launch (`MainForm.Launch.cs`)
- A launch with `companionAppsEnabled` and the profile's `companionApps` uses the profile's existing, ticked apps, in list order.
- **Each run** (`runOnceAsync`), before min-ed-launcher: for each pre-launch app that isn't running: console line, `RunPreLaunchAsync`, console line with the exit code (non-zero or a start error: logged, the launch carries on). Then the bindings/graphics swap as today. Then each parallel app: running → `<name> is already running, left alone`; else start it and, if it has "kill when the game quits", add its path to the launch's **started** set (unless it was already in it).
- Token skips and missing exes give a console line and skip that app.
- **End of the launch** (after the last run, a cancel, an error end, before the auto-close countdown): if no `EliteDangerous64` is running, `CloseAllAsync` each path in the started set now. Otherwise wait in the background (poll every 5 s, like `RestoreWhenGameClosedAsync`) and close them once Elite has gone. A new launch cancels that wait and takes over its started set. Closing the GUI cancels the wait, so the apps keep running.
- The close confirmation while a game runs adds: "Companion apps started by the launch keep running."
- Dry run behaves the same (no Elite runs, so the apps are closed right after the dry run).

### Docs
`docs/data.md` (new file and fields), `docs/launcher.md` (ED-UP hook findings, companion apps around a run), `docs/architecture.md` (new classes, launch order), `README.md` (the tab, tokens, ED-UP, don't also list an app in min-ed-launcher's `processes`), `docs/smoke-test.md` section M, `docs/backlog.md` (remove "Companion apps per profile" and ED-UP's "Pre-launch hook" bullet; add the non-scope file types).

## Steps
~~1. Set version: csproj `<Version>0.6.0</Version>`, plan heading. Open `docs/devlog/v0.6.md`.~~
~~2. Data: `CompanionApp` record, `gui_companions.json` in `AppStore` (load, add/update/remove/move, removal cleans profiles), `companionAppsEnabled` (first app switches it on), profile fields. Tests for missing file/fields, round trip, unknown mode, removal cleanup, the first-app switch. `docs/data.md`.~~
~~3. `CompanionArgs` (tokens), `ProductFolder` (detect, `.rdr`, override; profile field `productDir`) and `EdupDetector`, with tests. `docs/data.md`.~~
4. `CompanionProcesses`: matcher (tested), start, pre-launch run with output, close/kill. ED-UP hook findings in `docs/launcher.md`.
5. Companion apps tab: list, icons, status refresh, global switch, Add/Edit/Remove/Move, `EditCompanionApp` dialog, ED-UP line and button, Start and Kill. (Start for this launch comes in step 7.)
6. Profile dialog: companion group with pre-ticks.
7. Launch integration: pre-launch per run, parallel start, started set, end-of-launch close with the Elite wait, Start for this launch, close confirmation text.
8. Docs: architecture, README, smoke-test section M, backlog, `docs/human-todo.md` (smoke M).

## Done when
- Build with 0 warnings, format clean, unit tests pass (new: data, tokens, product folder, ED-UP detection, running matcher).
- Older `gui_*.json` files load unchanged; v0.5 still loads a v0.6 file (it ignores the new fields and file).
- Smoke **M** passes (owner), plus regression items **D** (launch) and **J**/**K** (sets swap around a run, now with companions before and after it). Section M covers at least: add/edit/remove/move, icons and status; Start / Kill / Start for this launch; a profile with one pre-launch and two parallel apps in dry run (order in the console, kill-on-quit closes one, the other stays); an app already running is left alone and not killed; global switch off starts nothing; auto-restart doesn't restart running parallel apps and reruns pre-launch; Cancel mid-game closes the apps once the game exits; closing the GUI mid-game leaves them; ED-UP found → Add ED-UP → a real launch runs its update (console output, exit code) and the game starts; an elevated app (UAC fallback); GUI started from Steam: a companion app doesn't show as Elite in Steam, and check whether Steam still shows Elite as running while a left-running companion app is open.
