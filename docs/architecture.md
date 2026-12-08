# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are three forms: `MainForm` (tabs: Launch, Console, Config), `EditProfile` (add/edit profile dialog) and `AddCmdr`.

## Current state (v0.2 in progress, after step 12)

- **Persistence (done):** `Program` creates one `AppStore` and passes it to `MainForm`, which passes it to `EditProfile` and `AddCmdr`. The store loads the three `gui_*.json` files once into immutable records (`Models.cs`) and saves a file atomically only when it changes. It never touches min-ed-launcher's files. `GameDirDetector` (Steam libraries, Epic, Frontier; read-only) runs from `Program` when `gameDir` is empty.
- **UI refresh:** `refreshUiData()` = `refreshConfigControls()` + `refreshLists()`, only at load. Dialogs and deletes call `refreshLists()` (typed lists, selection kept by id). Config controls write the config without refreshing anything: checkboxes and the delay on change, the two textboxes on `Leave`, after Browse and on form closing.
- **Launch:** `runLaunchAsync(profileId, startDelay)` owns one `CancellationTokenSource` and a `LaunchState` (Idle, CountingDown, Running, Restarting, Closing; the button text follows it). Loop: optional start countdown → `runOnceAsync` (`buildArgs()` → `LauncherProcess.RunAsync(token)`, output chunks to `appendConsole` via `BeginInvoke`, kill on a login prompt) → while the profile (re-read each run) has auto-restart, count down `RestartDelay` and run again → auto-close countdown. Cancel, a login prompt, a missing CMDR or a start failure end the launch. Closing the form while Running asks first. The console is capped at 200k chars (trimmed to 150k at a line start).
- **Other:** `FrontierApi.GetServerStatusAsync()` (static `HttpClient`, 5 s timeout, any failure → "UNKNOWN"). `MinEdLauncherInstaller` (GitHub release list, `CompatibleVersion`, async download + install) behind the Config tab's version dropdown, Refresh and Install buttons. No file has the legacy `#nullable disable` header any more.

## Target (v0.2): see `docs/plan.md` Spec

```
Program ──creates──> AppStore (gui_*.json, in memory, atomic save)
   │                    ▲
   └─> MainForm ────────┤ (passed through constructors)
         ├─ EditProfile / AddCmdr dialogs
         ├─ LauncherProcess (async I/O, login-prompt guard, cancel)
         ├─ FrontierApi (server status)
         ├─ GameDirDetector (Steam / Epic / Frontier)
         └─ MinEdLauncherInstaller (GitHub latest release)
```

MainForm owns the `LaunchState` and one `CancellationTokenSource` per launch. Background components raise events, and MainForm marshals them to the UI thread.
