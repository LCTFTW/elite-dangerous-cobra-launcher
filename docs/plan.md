# Plan: v0.9.1 Known apps list

Branch `v0.9.1-known-apps`, from `main` after v0.9. Decisions: `docs/decisions/v0.9.1.md`. Devlog: `docs/devlog/v0.9.1.md`.

**Release note for the owner (decision 2026-12-17, `docs/decisions/v0.9.md`):** v0.9.1 is the first end-to-end test of the Update button. Before publishing v0.9.1, the v0.9 draft release must be published and installed with its Setup (the owner and the friend). After publishing v0.9.1: "Check now" → "Update to 0.9.1". Claude reminds the owner at the release.

## Scope
- `known-apps.json` gets nine more apps: EDMarketConnector, EDDiscovery, Odyssey Materials Helper (program exe), EDHM-UI, Elite Observatory, EDCoPilot, Elite Intel, Elite Dangerous Exploration Buddy, EDDI.
- Detection also reads the Windows uninstall entries (an optional `uninstall` rule per app), before the fixed paths. New path token `{systemDrive}`.
- An app counts as already added when a companion app has any of its candidate exe paths, not only the detected one.
- The Companion apps tab: "Add detected apps..." opens a tick-list dialog, replacing the one-at-a-time "found" line.

## Non-scope
- EDEngineer, SRVSurvey, VoiceAttack (no confirmed path; backlog).
- Microsoft Store (MSIX) apps: they can't be started by exe path.
- Fetching the list from the internet; it ships with the exe.
- Changing the setup's app page beyond what the new detection gives it (it already lists every found app, ticked).

## For the builder
- **Tests never read the real registry.** The registry read is a thin `UninstallEntries.Real()`; the matching takes a list of entries as a parameter. `KnownAppFolders` gets `SystemDrive`; `Real()` fills it from the `SystemDrive` environment variable (fallback: the root of the Windows folder).
- **`EDDI` must not match `EDDiscovery`:** a display name matches when it equals the rule's name or starts with the name followed by a space (`EDDiscovery 19.1.2`, `Elite Observatory version 1.5.1.1350`, `Elite Dangerous Exploration Buddy v2.7.6`). Case-insensitive.
- **The registry gives anything:** `InstallLocation` may be empty, quoted, relative or junk. Use it only when it's a full path (`KnownApps.IsFullPath`); trim quotes. When it's empty, fall back to the folder of `DisplayIcon` (strip `,0` and quotes). The exe must then exist (`exists`), as for the paths.
- **Keep `Parse` null-safe** (review fix in v0.9): an `uninstall` with a null or blank name or exe is ignored (the app keeps its paths); not a reason to skip the app. An app needs at least one path or a usable `uninstall`.
- **The shipped file is tested:** a test loads `ed-min-launcher-gui/known-apps.json` from the repo (found from the test assembly's folder, not the machine) and checks it parses with no problem, ten apps, unique ids.
- v0.9's update code isn't touched. The Update button test is the owner's, at the release.

## Spec

### `known-apps.json` format (still version 1)
```json
{ "id": "edmc", "name": "EDMarketConnector",
  "uninstall": { "name": "EDMarketConnector", "exe": "EDMarketConnector.exe" },
  "paths": ["{programFilesX86}\\EDMarketConnector\\EDMarketConnector.exe", "{programFiles}\\EDMarketConnector\\EDMarketConnector.exe"],
  "args": "", "mode": "parallel", "defaultOn": false, "killOnQuit": true }
```
- `uninstall` (optional): `name` = the uninstall entry's display name or its start (rule above); `exe` = the exe relative to the install folder (may hold a subfolder, `program\\...`).
- `KnownApp` gets `Uninstall` (`KnownAppUninstall?` with `Name`, `Exe`).

### The apps
All `parallel`, `killOnQuit` true, `defaultOn` false, no args (ED-UP unchanged).

| id | name | uninstall name → exe | paths |
|---|---|---|---|
| `edmc` | EDMarketConnector | `EDMarketConnector` → `EDMarketConnector.exe` | `{programFilesX86}\EDMarketConnector\EDMarketConnector.exe`, `{programFiles}\EDMarketConnector\EDMarketConnector.exe` |
| `eddiscovery` | EDDiscovery | `EDDiscovery` → `EDDiscovery.exe` | `{programFiles}\EDDiscovery\EDDiscovery.exe` |
| `odmh` | Odyssey Materials Helper | `Elite Dangerous Odyssey Materials Helper` → `program\Elite Dangerous Odyssey Materials Helper.exe` | `{localAppData}\Elite Dangerous Odyssey Materials Helper Launcher\program\Elite Dangerous Odyssey Materials Helper.exe` |
| `edhm-ui` | EDHM-UI | `EDHM-UI-V3` → `EDHM-UI-V3.exe` | `{localAppData}\EDHM-UI-V3\EDHM-UI-V3.exe` |
| `observatory` | Elite Observatory | `Elite Observatory` → `ObservatoryCore.exe` | `{localAppData}\Programs\Elite Observatory\ObservatoryCore.exe` |
| `edcopilot` | EDCoPilot | `EDCoPilot` → `LaunchEDCoPilot.exe` | `{systemDrive}\EDCoPilot\LaunchEDCoPilot.exe` |
| `elite-intel` | Elite Intel | `Elite Intel` → `elite-intel.exe` | `{localAppData}\Programs\elite-intel\elite-intel.exe` |
| `exploration-buddy` | Exploration Buddy | `Elite Dangerous Exploration Buddy` → `Elite Dangerous Exploration Buddy.exe` | `{localAppData}\Programs\Elite Dangerous Exploration Buddy\Elite Dangerous Exploration Buddy.exe` |
| `eddi` | EDDI | `EDDI` → `EDDI.exe` | `{localAppData}\EDDI\Application\EDDI.exe`, `{programFiles}\EDDI\EDDI.exe` |

Sources: the owner's PC (uninstall entries, Start menu shortcuts, 2026-12-17); EDDI's README for its folders (exe name unconfirmed). EDCoPilot's shortcut starts `LaunchEDCoPilot.exe`, a stub: the v0.8 stub tracking applies (smoke).

### Detection
- `UninstallEntry(string DisplayName, string? InstallLocation, string? DisplayIcon)`; `UninstallEntries.Real()` reads `HKCU` and `HKLM` `Software\Microsoft\Windows\CurrentVersion\Uninstall` and `HKLM\Software\WOW6432Node\...`, skipping unreadable keys. Read once per detection, only if some app has an `uninstall` rule.
- `KnownApps.Detect(apps, folders, entries, exists)`: per app, candidates in order = each matching entry's folder + `exe`, then the expanded `paths`; the first that `exists` wins. `DetectReal()` passes the real ones.
- `DetectedApp` gets `IReadOnlyList<string> Candidates` (every candidate path, found or not).
- `NotAdded(detected, companions)`: a detected app is added when a companion's path is the same (`Paths.Same`) as any of its candidates. So the owner's ODMH, Observatory and ED-UP entries count as added.

### Companion apps tab
- The "<app> found: <path>" label and its Add button are replaced by one button "Add detected apps..." (same place), shown when `NotAdded` isn't empty, with a label "<n> companion app(s) found on this PC."
- The dialog `AddDetectedApps` (new, code-built like `ChooseProfiles`): title "Add detected apps", a `CheckedListBox` with "<name> (<path>)" per app, all unticked; Add (enabled when any is ticked) and Cancel. Returns the ticked apps.
- Add: each ticked app is added with its known settings (`ToCompanion()`, no Edit dialog per app; the user edits afterwards), one `Ui.TrySave` per app. Then `ChooseProfiles` once for all of them, and `AddCompanionToProfiles` for each added app. Console: "Added EDMarketConnector, EDDiscovery." and "<n> app(s) added to <m> profile(s)."
- Render-preview the tab and the dialog at the dev machine's scaling.

## Steps
~~1. Set version 0.9.1 (csproj; plan heading already set).~~
~~2. Detection: `KnownAppUninstall`, `UninstallEntry`/`UninstallEntries`, `{systemDrive}`, `Detect` with entries, candidates, `NotAdded` on candidates; the format in `data.md`. Tests: matching (exact, prefix with space, `EDDI` vs `EDDiscovery`, case), junk install locations, the DisplayIcon fallback, null-safe `uninstall`, order (registry before paths), "already added" by a non-detected candidate.~~
~~3. The list: the nine apps in `known-apps.json`; the shipped-file test.~~
~~4. Companion apps tab: "Add detected apps..." and `AddDetectedApps`, profiles once; render-preview.~~
~~5. Docs: README feature line (the apps it finds), `architecture.md`, smoke section T, human-todo, backlog (EDEngineer, SRVSurvey, VoiceAttack).~~

## Done when
- Build 0 warnings, format clean, tests pass.
- Smoke section **T** (new): on the owner's PC, "Add detected apps..." lists EDMC, EDDiscovery, EDHM-UI, EDCoPilot, Elite Intel, Exploration Buddy (ED-UP, Observatory and ODMH are already added); ticking two adds them and asks for profiles once; a launch starts them; EDCoPilot through `LaunchEDCoPilot.exe` shows running and is closed with the launch (stub tracking). The setup (`--setup` with `--data-dir <empty>`) lists every found app. 125%/150% scaling of the dialog.
- The release (owner): v0.9 published and installed with Setup before v0.9.1 is published; then the update test (`docs/private/human-todo.md`).
