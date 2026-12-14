# Plan: v0.8.1 first-start setup

Branch `v0.8.1-first-start`. Decisions: `docs/decisions/v0.8.1.md`. Devlog: `docs/devlog/v0.8.1.md`. Approved by the owner 2026-12-14.

## Scope
- A setup dialog on the first start: folders, min-ed-launcher, the first account, ED-UP, the first profile.
- "Log in…": min-ed-launcher's login in its own console window, from the setup and from the CMDRs tab.
- The Steam launch option, ready to copy, in the setup and on the General tab (Steam installs only).
- `--setup` launch argument to show the setup again (no button). README Quick start follows.

## Non-scope
- Login dialogs, known-apps JSON, installer and auto-update (v0.9, `docs/backlog.md`).
- Importing aliases from min-ed-launcher's folder (decision 2026-12-14).
- Editing CMDRs, more detected apps than ED-UP, Epic.
- Any change to the `gui_*.json` fields. The first start is recognised by missing files, not a new field.

## For the builder
- **Credentials rule still holds** (`CLAUDE.md` [hard]): the login window is min-ed-launcher's own console. Nothing redirected, nothing read or written by the GUI. It changes only in v0.9.
- **The login console:** start `MinEdLauncher.exe` with `UseShellExecute = false`, no redirection and `CreateNoWindow = false`. A GUI process has no console, so Windows gives the child its own window. Arguments through `ArgumentList` (`/frontier`, alias, `/dryrun`), working folder = the game folder, Steam variables removed (`SteamLaunch.RemoveVariables`). `/dryrun` keeps the window open until the user closes it (accepted, decision 2026-12-14). Don't wait for it.
- **First start** = in `Program`, after the settings copy: a main window, and none of `AppStore.Files` exist in the folder before the store loads. Debug's `-dev` folder and `--data-dir` count too (an empty dev folder shows the setup, which is how to test it). Never for a secondary window.
- **Never block the UI thread:** detection reads the registry and Steam libraries, and the install downloads. Run both off the UI thread like `detectGameDirAsync` and `button_install_Click` do; reuse their code rather than copying it (extract a method if needed).
- **Saves go through `trySave`.** Each page saves when the user goes past it (game folder, CMDR, app). Cancel keeps what was saved so far and creates no profile. Running the setup again (`--setup`) adds; it never deletes or overwrites.
- **Controls built in code** follow `CodeLayout` (`docs/gotchas.md`). Check every page with the `render-preview` skill at 100% and 150%.
- Claude never runs the app or `MinEdLauncher.exe`. The login window and the install are smoke items.

## Spec

### Steam launch option (`SteamLaunch`)
- `IsSteamInstall(string gameDir)`: true when the full path has a `steamapps\common` segment (case-insensitive). Pure, tested.
- `LaunchOption(string exePath)`: `"<exePath>" %command%`. Pure, tested.
- General tab, under the game folder row, only while `IsSteamInstall(GameDir)`: label "Steam launch option", a read-only text box with `LaunchOption(Environment.ProcessPath)` and a **Copy** button (clipboard, then "Copied." in the console). Updates when the game folder changes.

### Log in (`MinEdLauncherLogin`)
- `Start(string gameDir, string exe, string alias)`: starts as above; returns an error message or null. The start info is built by a pure `StartInfo(...)` that the tests check (arguments, working folder, no redirect, no Steam variables). Nothing is started in tests.
- CMDRs tab: a **Log in…** button for the selected CMDR. Before the start, an info box: "min-ed-launcher opens in its own window. Log in there (email, password, then the code Frontier sends you). When it says it's ready, close that window." After closing it, the login status in the list refreshes the next time the tab is shown.
- The "isn't logged in" launch message points to "Configuration → CMDRs → Log in…".
- Refuses with a message when the game folder or `MinEdLauncher.exe` is missing.

### Setup dialog (`SetupWizard`, built in code)
One dialog, pages with **Back**, **Next** (**Finish** on the last) and **Cancel**. Title "Set up ED Advanced Launcher".
1. **Game:** the game folder (detected, else empty) with Browse. Checks shown as ✓/✗ lines: "Elite Dangerous found" (`EDLaunch.exe` or a known product folder in it), "Steam install" or "Frontier install", "Game settings folder found" (`OptionsSwap.DefaultOptionsFolder()` exists; a ✗ notes it appears after the game has run once). Next needs a folder that exists.
2. **min-ed-launcher:** "Installed: <version>" when `MinEdLauncher.exe` is in the game folder; else the version list and **Install** (progress in a label). Next works either way ("You can install it later under Configuration → General").
3. **Account:** two choices.
   - **Frontier account:** CMDR name and alias (`InputRules.Cmdr`), a short line on what an alias is, then **Log in…** (after the CMDR is saved). The page notes the login happens in min-ed-launcher's window.
   - **Steam account** (shown only for a Steam install): the launch option text and **Copy**, with "Paste this into Elite Dangerous → Properties → Launch Options in Steam, then start the game from Steam."
4. **Companion apps:** "ED-UP found: <path>. Add it as an update before each launch?" (ticked) when `EdupDetector.Find()` finds it and it isn't in the list yet; else "No companion apps found. You can add them under Companion apps." 
5. **Done:** what will be created ("Profile <name>: <CMDR or Steam account>, Odyssey, ED-UP"). **Finish** adds the profile (name: the CMDR name, or "Steam"; unique via `AppStore.CopyName` rules if taken; product `edo`, VR off, sets "Don't switch", companion apps on, with ED-UP ticked if added (owner, 2026-12-14: on even without ED-UP)), selects it, closes the setup and opens its editor.

Pure parts in `FirstStartSetup`, tested (`SetupWizardTests`, no UI): which pages show (Steam choice only for a Steam install), the game folder checks on a temp folder, the profile built from the answers, the first-start check on temp folders.

### When it shows
- First start (see "For the builder"): after `MainForm` loads and the startup work (swap recovery, game detection) is done; auto-run is skipped that start.
- `--setup` on the command line: `StartupArgs` gets a `Setup` flag (any case, any order, like `--secondary`). Shows the setup on that start even with existing settings, auto-run skipped. Ignored in a secondary window. No button anywhere; the README mentions it once.

### README
Quick start: "On the first start a setup walks you through it", with the four steps kept short, and one line: "To run it again, start the launcher with `--setup`." The Steam section mentions the copy box on the General tab. Features: the setup and the Log in button.

## Steps
~~1. Set version 0.8.1 and this plan's heading.~~
~~2. `SteamLaunch.IsSteamInstall` / `LaunchOption` and the General tab's launch option row (tests, smoke Q).~~
~~3. `MinEdLauncherLogin` and the CMDRs tab's Log in… button; the login message points to it (tests, smoke Q).~~
~~4. The setup's pure logic (`SetupWizardTests`).~~ (`FirstStartSetup`)
~~5. The setup dialog, its trigger in `Program`/`MainForm` and the `--setup` argument (tests for `StartupArgs`, render-preview, smoke Q).~~
~~6. README, `docs/architecture.md`, `docs/launcher.md`, smoke section Q, human-todo.~~

## Done when
- Build with 0 warnings, format clean, all tests pass, CI green.
- Smoke section **Q. First-start setup (v0.8.1)** passed by the owner: a fresh start with an empty `--data-dir` (Steam and Frontier choices), the install from the setup, Log in… from the setup and the CMDRs tab, the launch option copy pasted into Steam and working, ED-UP offered and ticked, Cancel half-way, `--setup` on existing settings (adds, deletes nothing), an upgrade start (existing settings) that shows no setup.
- README updated and approved.
