# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are three forms: `MainForm` (profile list + LAUNCH button and server status on top; tabs Console and Configuration with General / Profiles / CMDR's), `EditProfile` (add/edit profile dialog) and `AddCmdr`. Non-UI classes: `AppStore` + `Models.cs`, `GameDirDetector`, `LauncherProcess` + `LoginPromptMatcher`, `LaunchArgs`, `SteamLaunch`, `LoginStatus`, `ColorModes`, `FrontierApi`, `MinEdLauncherInstaller`, `ConsoleLog` (v0.4: the console's log file), `AppVersion` (title bar version). `Program` picks the data folder (dev folder in Debug builds, `--data-dir`), applies the colour mode and checks once whether Steam started the GUI (passed to `MainForm`).

## Current state (v0.2)

- **Persistence (done):** `Program` creates one `AppStore` and passes it to `MainForm`, which passes it to `EditProfile` and `AddCmdr`. The store loads the three `gui_*.json` files once into immutable records (`Models.cs`) and saves a file atomically only when it changes. It never touches min-ed-launcher's files. `GameDirDetector` (Steam libraries, Epic, Frontier; read-only) runs on a worker thread from `MainForm` load when `gameDir` is empty. A file that can't be read at startup (locked, no access) stops the app with a message instead of falling back to defaults, so a later save can't overwrite it. A failed save deletes its `.tmp` and throws an `IOException` with a readable message; memory keeps the old state.
- **UI refresh:** `refreshUiData()` = `refreshConfigControls()` + `refreshLists()`, only at load. Dialogs and deletes call `refreshLists()` (typed lists, selection kept by id). Config controls write the config without refreshing anything: checkboxes and the delay on change, the two textboxes on `Leave`, after Browse and on form closing.
- **Launch:** `runLaunchAsync(profileId, startDelay)` owns one `CancellationTokenSource` and a `LaunchState` (Idle, CountingDown, Running, Restarting, Closing; the button text follows it). Loop: optional start countdown → `runOnceAsync` (`LaunchArgs.Build()` → `LauncherProcess.RunAsync(token)`, output chunks to `appendConsole` via `BeginInvoke`, kill when `LoginPromptMatcher` spots a login prompt) → while the profile (re-read each run) has auto-restart, count down `RestartDelay` and run again → auto-close countdown. Cancel, a login prompt, a missing CMDR, a start failure or a non-zero exit code end the launch (no auto-restart after an error, so a broken setup can't loop). Closing the form while Running asks first. The console is capped at 200k chars (trimmed to 150k at a line start).
- **Other:** `FrontierApi.GetServerStatusAsync()` (static `HttpClient`, 5 s timeout, any failure → "UNKNOWN"). `MinEdLauncherInstaller` (GitHub release list, `CompatibleVersion`, async download + install) behind the Config tab's version dropdown, Refresh and Install buttons. No file has the legacy `#nullable disable` header any more.

## Structure

```
Program ──creates──> AppStore (gui_*.json, in memory, atomic save)
   │                    ▲
   └─> MainForm ────────┤ (passed through constructors)
         ├─ EditProfile / AddCmdr dialogs
         ├─ LauncherProcess (async I/O, login-prompt guard, cancel)
         ├─ FrontierApi (server status)
         ├─ GameDirDetector (Steam / Epic / Frontier)
         └─ MinEdLauncherInstaller (GitHub release list, CompatibleVersion, install)
```

## Tests

`ed-min-launcher-gui.Tests/` (xUnit v3, `net10.0-windows`, in the solution) tests the non-UI classes through `InternalsVisibleTo`. Each test gets its own `TempFolder` (a fresh folder under `%TEMP%\ed-min-launcher-gui-tests`, deleted afterwards) and passes it, or other paths and environment values, into the code under test. Nothing reads the real min-ed-launcher folder, the registry or Steam. It uses `xunit.v3.mtp-off` with `xunit.runner.visualstudio` (VSTest), so `dotnet test ed-min-launcher-gui.sln` and `--filter` work under the .NET 11 SDK without a `global.json`.

MainForm owns the `LaunchState` and one `CancellationTokenSource` per launch. `LauncherProcess` raises `Output` on background threads, and MainForm marshals it with `BeginInvoke`; the installer reports through `Progress<string>` (UI thread).
