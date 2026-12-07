# Architecture

All code is in `ed-min-launcher-gui/`, namespace `ed_min_launcher_gui`. There are three forms: `MainForm` (tabs: Launch, Console, Config), `EditProfile` (add/edit profile dialog) and `AddCmdr`.

## Current state (v0.1 prototype)

- **Persistence:** `ConfigManager` owns the folder and the raw file I/O. `CmdrManager` and `ProfileManager` parse JSON with Newtonsoft. Nothing is cached: every getter re-reads the file and every setter rewrites it. **Each form creates its own `ConfigManager`**, so forms share state only through the files on disk.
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
