# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are three forms: `MainForm` (tabs: Launch, Console, Config), `EditProfile` (add/edit profile dialog) and `AddCmdr`.

## Current state (v0.2 in progress, after step 6)

- **Persistence (done):** `Program` creates one `AppStore` and passes it to `MainForm`, which passes it to `EditProfile` and `AddCmdr`. The store loads the three `gui_*.json` files once into immutable records (`Models.cs`) and saves a file atomically only when it changes. It never touches min-ed-launcher's files. `GameDirDetector` (Steam libraries, Epic, Frontier; read-only) runs from `Program` when `gameDir` is empty.
- **UI refresh:** `MainForm.refreshUiData()` reloads the config and rebinds every list. Every config control's change event writes the config and then calls it.
- **Launch:** `execute_launch()` → `buildArgs()` → `Process.Start` with stdout/stdin redirected → `Task.Run(updateConsoleWhileRunning)`, which reads stdout line by line and `Invoke`s each line onto the console. State lives in `button_launch.Text` and an `autoAbort` bool. Auto-restart works by recursion.
- **Other:** `FrontierApi` (server status, `dynamic` JSON). Config tab download button (hard-coded min-ed-launcher v0.12.2, blocking `WebClient`).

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
