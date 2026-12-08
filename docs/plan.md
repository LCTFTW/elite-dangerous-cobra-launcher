# Plan: v0.3.0

Decisions: `docs/decisions/v0.3.md`. Branch: `v0.3-steam-tests`.

## Scope
1. **Unit tests**: an xUnit project for the logic that has no UI.
2. **Steam login mode**: a per-profile flag; `/steam` when the GUI was started by Steam.
3. **Login status**: `(not logged in)` in the CMDR list.
4. **Dark mode**: System/Light/Dark in Config, applied on the next start.

## Non-scope
- A fake min-ed-launcher, CI, UI automation (backlog: "More test automation").
- A Steam overlay for Frontier-login profiles (decision 2026-12-08).
- Changing launch behaviour for missing logins: the prompt guard stays as it is.
- In-GUI login, a WPF rewrite.

## For the builder
- **Credential files.** Login status needs the login file's path (`docs/launcher.md`, "Prompt strings", "Stored login"). Only call `File.Exists` on it: never open, read, list, copy or log it.
  - The guard hook blocks any shell command containing `.cred` or `.frontier-`, so write that code and its tests with the Edit/Write tools.
  - Tests create fake login files **only in temp folders**, never in `%LOCALAPPDATA%\min-ed-launcher`.
- **Internal classes.** Everything is `internal`. Add `<InternalsVisibleTo Include="ed-min-launcher-gui.Tests" />` to the app csproj instead of making things public.
- **The test project** targets `net10.0-windows`, because it references a WinExe that uses WinForms.
  - Pick current stable versions of `xunit.v3`, `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`.
  - Check that `dotnet test` runs under the .NET 11 SDK with the installed .NET 10 runtime.
  - The solution build must stay at 0 warnings, test project included.
- **No real machine state in tests.**
  - `AppStore` takes a folder, so use a fresh temp folder per test and delete it afterwards.
  - `GameDirDetector` reads the registry, Program Files and ProgramData, so step 4 (detector testable) adds an overload that takes those roots as parameters.
  - The Steam check takes the environment as a parameter.
- **Refactors in step 3 (extract args and matcher) and step 4 (detector testable) must not change behaviour.** The tests pin the current behaviour first.
- **Keep JSON compatibility.**
  - The new fields are `steamCompatible` (profile) and `colorMode` (settings). They are camelCase and missing means the default.
  - Existing files load unchanged, and v0.2 must still be able to read files that v0.3 wrote. Unknown fields are already tolerated, so check that.
- **Dark mode colours.**
  - `MainForm.Designer.cs` hard-codes `ForeColor = Color.Black` on `lable_profile` (sic) and `label_server_status`, which would be unreadable in dark mode.
  - Change only those properties. The status label's colour is set in code; check it works on both backgrounds.
- **No `.Designer.cs` churn.** Add the new controls (the profile checkbox, the colour mode combo and its label) by hand in the same style.
- **Line endings.** Source files are CRLF, so don't use `sed -i` (see `docs/gotchas.md`).

## Spec

### Unit tests
- **Project:** `ed-min-launcher-gui.Tests/ed-min-launcher-gui.Tests.csproj`, in the solution. Run with `dotnet test ed-min-launcher-gui.sln`.
- **Coverage:**
  - `AppStore`:
    - Loading v0.1-style files: mixed casing, missing fields, extra fields, a missing file.
    - Writing keeps `CmdrIndex`, `AutoRestart` and `RestartDelay` cased as they are.
    - IDs are `max+1` after a delete, for CMDRs and profiles.
    - Deleting a CMDR that profiles use is refused, and the result names those profiles.
    - No `*.tmp` is left after a save.
    - It never creates a file other than `gui_*.json`.
  - `LoginPromptMatcher`: each prompt, a prompt without a newline, a prompt split across chunks, a prompt after a log line in the same chunk, leading spaces, and lines that aren't prompts.
  - `LaunchArgs`: the exact argument list for each combination of dry run, VR and product; a missing CMDR.
  - `GameDirDetector`, with temp folders:
    - The new and old `libraryfolders.vdf` formats.
    - An `appmanifest_359320.acf` with and without `installdir`.
    - An Epic `*.item`.
    - The Frontier default path.
    - Nothing found → null.
  - Steps 5 to 7 (Steam, login status, dark mode) add tests for their own logic.

### Steam login mode
- **Data:** `Profile.SteamCompatible` is `[JsonPropertyName("steamCompatible")] bool`, default false.
- **EditProfile:** a checkbox labelled "Use Steam login when started from Steam", placed under the existing launch options.
- **Detection:** `SteamLaunch.IsStartedBySteam(IDictionary environment)` is true when `SteamAppId` or `SteamGameId` equals `"359320"`. `Program` evaluates it once from `Environment.GetEnvironmentVariables()` and passes the result to `MainForm`.
- **Arguments** (`LaunchArgs.Build(config, profile, cmdr, startedBySteam)`):
  - When `profile.SteamCompatible && startedBySteam`: `/autorun /autoquit waitForExit /steam [/dryrun] [/vr] [/<product>]`. This path doesn't need the CMDR.
  - Otherwise: `/autorun /autoquit waitForExit /frontier <alias> …` as today, or null when the CMDR is missing.
- **Console:**
  - At startup, when started by Steam only, one line: `Started by Steam: profiles marked for Steam login will use it.` (Nothing otherwise: owner request during testing.)
  - The per-launch "Starting …" line ends with ` (Steam login)` or ` (Frontier login)`.
- **Login guard:** unchanged. If a Steam-mode run hits a Frontier prompt, the existing message is shown.

### Login status
- **The check:** `LoginStatus.HasStoredLogin(string minEdLauncherFolder, string alias)` is `File.Exists` on min-ed-launcher's login file for the alias, lower-cased (the exact name is in `docs/launcher.md`).
  - The folder is always min-ed-launcher's real one, `AppStore.DefaultFolder()`, even with `--data-dir` or in Debug builds, because logins are shared.
  - It returns false on an empty alias or an invalid path, and never throws.
- **CMDR list:**
  - The text for an alias without a login becomes `<current text> (not logged in)`.
  - The list refreshes on `refreshLists()` and when the main form is activated, so a login done in another window shows up when the user returns.
- No change to launching.

### Dark mode
- **Data:** `AppConfig.ColorMode` is `[JsonPropertyName("colorMode")] string`, default `"system"`. The values are `system`, `light` and `dark`, case-insensitive; anything else is treated as system.
- **Program:** after loading the store and before creating `MainForm`, it calls `Application.SetColorMode(ColorModes.Parse(config.ColorMode))`, with `#pragma warning disable WFO5001` around that call only.
- **Config tab:** a "Colour mode" combo with System, Light and Dark. A change saves immediately and logs `Colour mode changes apply the next time you start the GUI.`
- **Contrast:** the hard-coded black labels follow the theme (see "For the builder").

## Steps
~~1. **Set version** (`v0.3: set version`): `<Version>0.3.0</Version>`, the plan heading, and open `docs/devlog/v0.3.md`.~~
~~2. **Test project** (`v0.3: add unit test project with AppStore tests`):~~
   - ~~The project, `InternalsVisibleTo`, and the `AppStore` tests.~~
   - ~~Update `docs/architecture.md` (test project). `CLAUDE.md`, the version skill and the `dotnet test` permission were already updated in the dev-setup commit.~~
~~3. **Extract args and matcher** (`v0.3: extract LaunchArgs and LoginPromptMatcher with tests`):~~
   - ~~Move `MainForm.buildArgs` to `LaunchArgs.Build` (without the Steam path yet).~~
   - ~~Move the prompt matching out of `LauncherProcess` into `LoginPromptMatcher`.~~
   - ~~Tests for both. No behaviour change.~~
~~4. **Detector testable** (`v0.3: make GameDirDetector testable`):~~
   - ~~An internal overload of `Detect` that takes the Steam root candidates, ProgramData and Program Files. `Detect()` calls it with the real values.~~
   - ~~Tests. No behaviour change.~~
~~5. **Steam login mode** (`v0.3: Steam login mode for Steam-compatible profiles`):~~
   - ~~The data field, the checkbox, `SteamLaunch`, the `LaunchArgs` Steam path, and the console lines.~~
   - ~~Tests.~~
   - ~~Docs:~~
     - ~~`data.md` and `launcher.md`: invocation, plus a "Steam login" section.~~
     - ~~`smoke-test.md`: new section H.~~
     - ~~`human-todo.md`: the owner's Steam checks.~~
~~6. **Login status** (`v0.3: show login status in the CMDR list`):~~
   - ~~`LoginStatus`, the list text, and the refresh on activate.~~
   - ~~Tests with a temp folder.~~
   - ~~Docs: `launcher.md`, plus a smoke item.~~
~~7. **Dark mode** (`v0.3: colour mode setting (System/Light/Dark)`):~~
   - ~~The data field, `ColorModes.Parse` with tests, the Program call, the Config combo, and the label colours.~~
   - ~~Docs: `data.md`, plus a smoke item.~~
~~8. **Hide login tokens** (`v0.3: hide login tokens in the console, plus dark mode fixes`), added on owner request (decisions, 2026-12-08):~~
   - ~~`hideTokens` setting (default true), Config checkbox, `TokenMasker` used per stream by `LauncherProcess`. Tests.~~
   - ~~Dark mode fixes: fixed console colours, themed tab page backgrounds in dark mode.~~
   - ~~Docs: `data.md`, `launcher.md` ("Tokens in the output"), smoke items.~~
~~9. **Extra arguments** (`v0.3: per-profile extra min-ed-launcher arguments`), added on owner request (decisions, 2026-12-08):~~
   - ~~`extraArgs` profile field (default ""), a textbox in the profile editor, `LaunchArgs.SplitExtra` (whitespace, double quotes group), appended after the GUI's own arguments. Tests.~~
   - ~~Docs: `data.md`, `launcher.md`, a smoke item.~~

## Done when
- `dotnet build ed-min-launcher-gui.sln -c Release` passes with 0 warnings, `dotnet format … --verify-no-changes` is clean, and `dotnet test ed-min-launcher-gui.sln` passes.
- Existing v0.2 `gui_*.json` files load unchanged, and files saved by v0.3 still load in v0.2.
- Owner checks (`docs/human-todo.md`):
  - Smoke test A–G plus the new items.
  - Started from Steam with a Steam-compatible profile and Dry run, the console shows `/steam` and the login goes through Steam.
  - On a real Steam launch, `tasklist /m GameOverlayRenderer64.dll` lists `EliteDangerous64.exe`, and the overlay opens.
  - The same profile from a desktop shortcut launches with `/frontier`.
  - An alias that was never logged in shows `(not logged in)`, and the marker goes away after a manual login.
  - Dark and Light both work after a restart, and every label is readable.
