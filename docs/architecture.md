# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are five forms: `MainForm` (profile list + LAUNCH button and server status on top; tabs Console, Companion apps (v0.6) and Configuration with General / Profiles / CMDRs / Bindings / Graphics), `EditProfile` (add/edit profile dialog), `AddCmdr`, `NamePrompt` (v0.4, a name dialog built in code) and `EditCompanionApp` (v0.6, built in code). Non-UI classes: `AppStore` + `Models.cs`, `GameDirDetector`, `LauncherProcess` + `LauncherOutput` (v0.8: console and log texts) + `LoginPromptMatcher`, `LaunchArgs`, `SteamLaunch`, `LoginStatus`, `ColorModes`, `FrontierApi`, `MinEdLauncherInstaller`, `ConsoleLog` (v0.4: the console's log file), `AppVersion` (title bar version), `WindowZoom` + `FormZoom` (v0.5: window zoom, see below), `Junction` + `OptionsSwap` + `OptionSets` + `OptionsSwapRunner` (v0.4/v0.7: per-profile bindings and graphics sets, see below), `CompanionProcesses` + `CompanionArgs` + `ProductFolder` + `EdupDetector` + `LinePrefixer` + `WindowsArgs` (v0.6: companion apps, see below), `Ui` + `Paths` (v0.8: shared message box, save, button, Explorer and path helpers), `InputRules` (v0.8: CMDR and profile name checks). `Program` picks the data folder (dev folder in Debug builds, `--data-dir`), applies the colour mode and checks once whether Steam started the GUI (passed to `MainForm`).

**`MainForm` is split by area** (v0.4) into partial files, nested under `MainForm.cs` in Solution Explorer. Read only the part a change touches:

| File | What's in it |
|---|---|
| `MainForm.cs` | Fields, constructor, Load (recovery, game folder, server status and its 5-minute refresh timer (v0.8), auto-launch), Closing, `trySave` |
| `MainForm.Launch.cs` | LAUNCH button, `runLaunchAsync` (countdown, runs, restarts, auto-close), `runOnceAsync` (sets swapped around a run), `startAndWaitAsync` (the min-ed-launcher process) |
| `MainForm.Console.cs` | `appendConsole`, `replaceConsoleTail`, `log`, the log file. From v0.8 every change goes through `changeConsole`, which keeps the selection and follows the end only while the view is there (`ConsoleText` has the arithmetic) |
| `MainForm.Profiles.cs` | CMDRs and Profiles tabs, `refreshLists`/`bindList`, profile order |
| `MainForm.Config.cs` | General tab: settings handlers, game folder detection and Browse, min-ed-launcher versions and install |
| `MainForm.Designer.cs` | Designer code: every control except the Bindings and Graphics tabs' contents |
| `OptionSetsPage.cs` | The Bindings and Graphics tabs' contents (built in code): the set list and its buttons |
| `MainWindowLock.cs` | The named mutex per build that main windows take (v0.7; keyed on `AppFolders.Ours()` from v0.8, so `--data-dir` doesn't dodge it); a second main window warns |
| `AppFolders.cs` | The folder names (`ed-min-launcher-gui`, `-dev`, `min-ed-launcher`, `launcher_gui_logs`) and their paths, with a `localAppData` parameter for tests (v0.8) |
| `StartupArgs.cs` | Command-line arguments (v0.7): `--data-dir <folder>` and `--secondary`; anything else is ignored |
| `CodeLayout.cs` | The rule for controls built in code (v0.7): 100% layout scaled by the factor a designer control got, button rows, overlap checks for tests |
| `OptionsSwapRunner.cs` | The swap around a run, without UI (v0.7): recovery at start and close, swap for a run, the restore wait |
| `CompanionAppsPage.cs` | The Companion apps tab (v0.6, built in code): switch, ED-UP offer, list with status, buttons |
| `MainForm.Companions.cs` | Companion apps around a launch (v0.6): pre-launch and parallel starts, the started set, the close once Elite has gone |
| `MainForm.Secondary.cs` | Secondary windows (v0.7): the tabs taken out, the "Open secondary window" button, the "set not switched" note. Elsewhere, `secondary` skips swaps, companion apps, the log file, recovery, detection, auto-run and saves on close |
| `MainForm.Zoom.cs` | Window zoom (v0.5): snapshot at load, `WM_SIZING` ratio lock, live zoom, snap and DPI corrections, restore and save of zoom and position |

## Current state

- **Persistence (done):** `Program` creates one `AppStore` and passes it to `MainForm`, which passes it to `EditProfile` and `AddCmdr`. The store loads the three `gui_*.json` files once into immutable records (`Models.cs`) and saves a file atomically only when it changes. It never touches min-ed-launcher's files. From v0.8 the files live in the launcher's own folder (`%LOCALAPPDATA%\ed-min-launcher-gui`); `Program` runs `SettingsMigration` first, which copies them once from min-ed-launcher's folder and passes a console note to `MainForm`. `GameDirDetector` (Steam libraries, then Frontier; Epic dropped in v0.8; read-only) runs on a worker thread from `MainForm` load when `gameDir` is empty. A file that can't be read at startup (locked, no access) stops the app with a message instead of falling back to defaults, so a later save can't overwrite it. A failed save deletes its `.tmp` and throws an `IOException` with a readable message; memory keeps the old state.
- **UI refresh:** `refreshUiData()` = `refreshConfigControls()` + `refreshLists()`, only at load. Dialogs and deletes call `refreshLists()` (typed lists, selection kept by id). Config controls write the config without refreshing anything: checkboxes and the delay on change, the two textboxes on `Leave`, after Browse and on form closing.
- **Launch:** `runLaunchAsync(profileId, startDelay)` owns one `CancellationTokenSource` and a `LaunchState` (Idle, CountingDown, Running, Restarting, Closing; the button text follows it). Loop: optional start countdown → `runOnceAsync` (`LaunchArgs.Build()` → `LauncherProcess.RunAsync(token)`, output chunks to `appendConsole` via `BeginInvoke`, kill when `LoginPromptMatcher` spots a login prompt) → while the profile (re-read each run) has auto-restart, count down `RestartDelay` and run again → auto-close countdown. Cancel, a login prompt, a missing CMDR, a start failure or a non-zero exit code end the launch (no auto-restart after an error, so a broken setup can't loop). Closing the form while Running asks first. The console is capped at 200k chars (trimmed to 150k at a line start).
- **Other:** `FrontierApi.GetServerStatusAsync()` (static `HttpClient`, 5 s timeout, any failure → "UNKNOWN"). `MinEdLauncherInstaller` (GitHub release list, `CompatibleVersion`, async download + install) behind the Config tab's version dropdown, Refresh and Install buttons. No file has the legacy `#nullable disable` header any more.

- **Bindings and graphics sets (v0.4, split in v0.7):** `MainForm` has one `OptionsSwapRunner` (no UI) and one `OptionSetsPage` (the Configuration sub-tab, built in code) per kind (Bindings, Graphics); the two kinds never touch each other. The runner owns the `OptionsSwap`; the page uses it through `OptionSets` and refreshes its list on the runner's `Restored` event. At startup `MainForm` calls each runner's `RecoverAtStartupAsync` (puts back a set left linked in by a crash or by closing the GUI while the game ran; waits in the background if Elite still runs). `runOnceAsync` calls `SwapForRun` on each runner, which calls `SwapIn` with the profile's set of that kind (or only `Recover` for a profile without one), on a worker thread before starting min-ed-launcher, and after every run that swapped it starts `StartRestore` → `RestoreWhenGameClosedAsync` (polls every 5 s for `EliteDangerous64`, then unlinks and compares). A newer swap or closing the form (`RecoverOnClose`) cancels the wait; closing also restores at once if Elite has gone. `OptionsSwap` reads the state from the disk every time and serialises its changes and reads with one lock, which `OptionSets` also takes for its check-then-change operations; its swap counter makes an old wait skip a newer swap. Nothing in it throws into the launch: problems become console lines.

- **Companion apps (v0.6):** `gui_companions.json` in `AppStore`; profiles tick apps (`companionApps`, `companionAppIds`). `runLaunchAsync` → `beginCompanionLaunch` (cancels a pending close, takes over the apps it hasn't closed, and the launch waits for the app being closed). Each `runOnceAsync`: pre-launch apps one at a time (`CompanionProcesses.RunPreLaunchAsync`, output prefixed and masked into the console, waited for; failures logged, the launch carries on) → the bindings/graphics swap → parallel apps (`StartParallel`) → min-ed-launcher. Apps already running (`IsRunning`, by full image path) are skipped and never closed. Started "close when the game quits" apps go into `companionsStarted` (exe paths, not PIDs: many apps are stubs). `endCompanionLaunchAsync` (before the auto-close countdown, and in `finally`) closes them once no `EliteDangerous64` runs: awaited when the game isn't running (so auto-close can't cut it short), else polling every 5 s in the background; a new launch or closing the form cancels it between apps (closing leaves them running).
 Folder tokens: `CompanionArgs` with `ProductFolder.Resolve` (the profile's `productDir`, else known names under `Products`, with `.rdr` redirects). Details: `docs/launcher.md`, "Companion apps".

- **Window zoom (v0.5):** the main window is sizable with a locked aspect ratio, and the whole layout zooms with it. `WindowZoom` (no UI, unit tested) does the geometry: the zoom range (0.75 up to what fits the screen's working area, fitting wins), the `WM_SIZING` rectangle, the zoom for a client size, the restore position. `FormZoom` snapshots every control's bounds, font, padding, min/max size and split distance once the window has loaded, freezes anchors to top-left, and on each zoom sets all of them from the snapshot (no rounding drift; the form's own font is never changed, so WinForms autoscaling never starts). `MainForm.Zoom.cs` wires it: `OnLoad` takes the snapshot and restores `windowZoom`/`windowLeft`/`windowTop`, `WndProc` keeps the ratio while dragging, `OnSizeChanged` zooms live (and corrects Aero Snap sizes), `OnDpiChanged` cancels WinForms' own rescale and zooms from the snapshot at the new DPI (scale = zoom × monitor DPI / snapshot DPI). The zoom is saved on close. Dialogs get the main window's zoom through `FormZoom.ZoomDialog`. Design: `docs/decisions/v0.5.md`.

## Structure

```
Program ──creates──> AppStore (gui_*.json, in memory, atomic save)
   │                    ▲
   └─> MainForm ────────┤ (passed through constructors)
         ├─ EditProfile / AddCmdr dialogs
         ├─ LauncherProcess (async I/O, login-prompt guard, cancel)
         ├─ FrontierApi (server status)
         ├─ GameDirDetector (Steam / Frontier)
         ├─ MinEdLauncherInstaller (GitHub release list, CompatibleVersion, install)
         ├─ OptionsSwapRunner ×2 → OptionsSwap (junctions into Options\Bindings and Options\Graphics around a run)
         ├─ OptionSetsPage ×2 → OptionSets (the set lists; refresh on the runner's Restored)
         └─ CompanionAppsPage + MainForm.Companions → CompanionProcesses, CompanionArgs, ProductFolder, EdupDetector (companion apps)
```

## Tests

`ed-min-launcher-gui.Tests/` (xUnit v3, `net10.0-windows`, in the solution) tests the non-UI classes through `InternalsVisibleTo`. Each test gets its own `TempFolder` (a fresh folder under `%TEMP%\ed-min-launcher-gui-tests`, deleted afterwards) and passes it, or other paths and environment values, into the code under test. Nothing reads the real min-ed-launcher folder, the registry or Steam. It uses `xunit.v3.mtp-off` with `xunit.runner.visualstudio` (VSTest), so `dotnet test ed-min-launcher-gui.sln` and `--filter` work under the .NET 11 SDK without a `global.json`.

MainForm owns the `LaunchState` and one `CancellationTokenSource` per launch. `LauncherProcess` raises `Output` on background threads, and MainForm marshals it with `BeginInvoke`; the installer reports through `Progress<string>` (UI thread).
