# Plan: v0.4 (release packaging, console log, keybinds design)

Owner, 2026-12-08: "Implement 1 and 2. Then plan how the code will work for the controls. When that works we implement the same system for the graphics." Recorded as approval to build items 1 and 2 straight away. Decisions are in `docs/decisions/v0.4.md`.

## Scope
1. **Release packaging:** one script builds the two release exes (standalone and needs-.NET 10) plus a zip each, into `dist/`. The window title shows the version. The README gets a "Download and first run" section (which exe, SmartScreen, logging in).
2. **Console log to a file:** a setting, off by default. Everything the console shows is appended to one file, `launcher_gui_logs\console.log` next to the exe, kept under about 5 MB.
3. **Per-profile keybinds: design only** (section "Keybinds design" below). Built after the owner approves it. Graphics follows with the same mechanism once keybinds works.

## Non-scope
- Code signing, GitHub releases, update checks (the repo is private; the owner shares the files themselves).
- A log viewer in the GUI, per-launch log files, timestamps on every line.
- Building keybinds or graphics in this pass.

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
5. Keybinds design written below, for the owner to approve.

## Done when
- `build-release.ps1` produces the two exes and zips; the owner starts each once (human-todo).
- The title shows the version.
- With the log setting on, a dry run's output ends up in `launcher_gui_logs\console.log` next to the exe, tokens masked; off by default.
- Smoke test: the new C (log) and I (release exes) items pass.

## Keybinds design (proposal, needs owner approval)
Written in step 5 (keybinds design).
