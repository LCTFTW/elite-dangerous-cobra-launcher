# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are three forms: `MainForm` (tabs: Launch, Console, Config), `EditProfile` (add/edit profile dialog) and `AddCmdr`.

## Current state (v0.2 in progress, after step 10)

- **Persistence (done):** `Program` creates one `AppStore` and passes it to `MainForm`, which passes it to `EditProfile` and `AddCmdr`. The store loads the three `gui_*.json` files once into immutable records (`Models.cs`) and saves a file atomically only when it changes. It never touches min-ed-launcher's files. `GameDirDetector` (Steam libraries, Epic, Frontier; read-only) runs from `Program` when `gameDir` is empty.
- **UI refresh:** `refreshUiData()` = `refreshConfigControls()` + `refreshLists()`, only at load. Dialogs and deletes call `refreshLists()` (typed lists, selection kept by id). Config controls write the config without refreshing anything: checkboxes and the delay on change, the two textboxes on `Leave`, after Browse and on form closing.
- **Launch:** `execute_launch()` → `buildArgs()` (a `List<string>`) → `LauncherProcess.RunAsync(token)`, which streams output chunks to `appendConsole` (`BeginInvoke` onto the UI thread) and kills min-ed-launcher on a login prompt. One `CancellationTokenSource` per launch (Cancel button, form closing). State still lives in `button_launch.Text` and an `autoAbort` bool, and auto-restart still works by recursion (step 11).
- **Other:** `FrontierApi.GetServerStatusAsync()` (static `HttpClient`, 5 s timeout, any failure → "UNKNOWN"). Config tab download button (hard-coded min-ed-launcher v0.12.2, blocking `WebClient`).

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
