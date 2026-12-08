# v0.2: Modernise (status: in progress)

Branch: `v0.2-modernise`. Decisions: `docs/decisions/v0.2.md`.

## Scope
- Repo hygiene: `.gitignore`, untrack build output and IDE state.
- Move to SDK-style `net10.0-windows`, nullable, System.Text.Json. Drop ClickOnce, `packages.config`, `App.config`, `AssemblyInfo.cs`.
- Rewrite the data layer (one store, typed records, atomic saves, safe IDs, never touch min-ed-launcher's files).
- Fix MainForm bugs from `docs/known-bugs.md`. Add a launch state machine.
- **Remove** the in-GUI credential flow. Detect the login prompt, stop the process and tell the user to log in manually.
- min-ed-launcher download from GitHub's latest release.
- `README.md`.

## Non-scope
In-GUI login, WPF, dark mode, per-profile login status, automated tests (all in `docs/backlog.md`).

## For the builder
- Build checks (0 warnings, format clean) apply from step 4 on.
- Legacy files start with a 3-line header (`// Legacy v0.1 code...`, `#nullable disable`, and sometimes `#pragma warning disable ...`). Remove the whole header from each file as it gets rewritten. No header should be left after step 12.
- Newtonsoft stays as a `PackageReference` from step 4 until its last use is gone (step 10). Remove it in the step where it's last used. No other packages.
- **Verify before step 7:** in the min-ed-launcher source (github.com/rfvgyhn/min-ed-launcher), check the exact login prompt strings (credentials, username, password, verification/2FA code) and the "Press any key to quit" text, and record them in `docs/launcher.md`.
- `%LOCALAPPDATA%\min-ed-launcher` belongs to min-ed-launcher. Hard invariant: only `gui_*.json` are ours.
- Existing JSON field names: see `docs/data.md`. Mixed casing (`CmdrIndex`, `AutoRestart`) must keep working.
- Designer edits: remove dead handlers from the designer **and** the code in the same commit, or the form won't compile.

## Spec
- **Store** (`AppStore`): loads `gui_settings.json`, `gui_cmdrs.json`, `gui_profiles.json` once. Saves each on change: write `<file>.tmp`, then `File.Replace`, or `File.Move` the first time. Missing or empty or invalid file → defaults; never overwrite an unparseable file silently (rename it to `<file>.<yyyyMMdd-HHmmss>.bak` first). Empty, whitespace or `[]` (what v0.1 wrote into a new `gui_settings.json`) counts as missing: no backup. Nothing is written at startup: the folder and files are created on the first save. One instance created in `Program`, passed to forms through their constructors.
  - Immutable records `AppConfig`, `Cmdr`, `Profile` (`Models.cs`). Every property has `[JsonPropertyName]` with the exact field name from `docs/data.md`. STJ options: case-insensitive read, indented write.
  - Load: parse with `JsonNode`, drop `null`-valued properties so record defaults apply (STJ can't read `null` into `int`), then deserialize. Items without an id/index, or with a duplicate one (first wins), get `max+1`. Repairs and backups are listed in `LoadMessages`; `Program` shows them in one message box.
  - API: read-only `Config`, `Cmdrs`, `Profiles`, `LoadMessages`; `GetCmdr(index)`, `GetProfile(id)`; `UpdateConfig(Func<AppConfig, AppConfig>)` (no save if nothing changed); `TryAddCmdr(username, alias)` (refuses a duplicate alias, case-insensitive); `AddProfile(profile)` (gets `max+1`); `UpdateProfile(profile)` (replace by id); `DeleteProfile(id)`; `TryDeleteCmdr(index, out usedBy)`; `FolderPath`. Profiles are written sorted by id.
  - IDs: `max(existing)+1`, or 0 when empty.
  - `DeleteCmdr(index)`: if any profile has that `CmdrIndex`, refuse and return the profile names. The UI shows "CMDR is used by profiles: A, B. Remove or edit those profiles first."
- **Game dir detection** (`GameDirDetector`, only runs when `gameDir` is empty): Steam (`HKCU\Software\Valve\Steam\SteamPath` + `steamapps\libraryfolders.vdf`, app 359320 → `steamapps\common\Elite Dangerous`), Epic (`%ProgramData%\Epic\EpicGamesLauncher\Data\Manifests\*.item`, Elite entry `InstallLocation`), Frontier (`%ProgramFiles(x86)%\Frontier\EDLaunch`). The first one that exists wins.
- **LauncherProcess**: `ArgumentList` = `/autorun /autoquit /frontier <alias> [/dryrun] [/vr] [/<product>]`. Redirect stdout and stderr, and redirect stdin but **leave it open and never write to it** (changed in step 7, see decisions). Read async in chunks and raise `Output(string)` per text chunk. Keep the current partial line and check it against the login prompts. On a match: kill, then raise `LoginRequired`. No "Press any key" handling (never printed with redirected stdin). Cancelling the token kills min-ed-launcher. Exposes `Task<int> RunAsync(CancellationToken)`.
- **Login message**: "Profile '<name>' (alias <alias>) isn't logged in. Run min-ed-launcher once manually with `/frontier <alias>` to log in, then launch again."
- **Launch state**: `enum LaunchState { Idle, CountingDown, Running, Restarting, Closing }`. Button text comes from the state. One `CancellationTokenSource` per launch, and Cancel cancels the countdown or the process. Auto-restart is a loop: run → if the profile has AutoRestart and it wasn't cancelled, count down `RestartDelay` → run again. Auto-launch on startup selects `lastProfileId` (if it exists) and uses `autoRunDelay`.
- **Form closing** while Running: confirm, then cancel.
- **Server status**: static `HttpClient` with a 5s timeout. DTO `{ status, message }`. Any failure → "UNKNOWN".
- **Download**: a code constant `CompatibleVersion` (`string?`, in `MinEdLauncherInstaller`) picks the release (added 2026-12-08, see decisions): `null` → newest release; a prefix like `"0.12"` → newest release whose tag (without the `v`) is that version or starts with it plus `.` (`"0.12"` matches `0.12.3`, not `0.120`); a full version pins it. GET `https://api.github.com/repos/rfvgyhn/min-ed-launcher/releases?per_page=100` (send a User-Agent header), skip drafts and pre-releases, pick the newest match by version. **Version selector** (added 2026-12-08): a dropdown next to the download button. The first entry is the default ("Latest compatible (vX)" or "Latest (vX)"), then all releases newest first, with releases outside `CompatibleVersion` marked "(untested)". The list is fetched in the background on first use per app run and kept in memory; a Refresh button refetches. Offline: only the default entry, marked "(offline)". A label shows the installed version (file version of the launcher exe in gameDir). Asset matching `*_win-x64.zip` → temp dir under `Path.GetTempPath()` → extract `MinEdLauncher.exe` → confirm overwrite → copy into gameDir. Clean up in `finally`. Show progress in the console tab and the version in the Config tab. The UI stays responsive.

## Steps
1. ~~Set version: create the branch, set the version to 0.2.0 in `Properties/AssemblyInfo.cs` and in this heading.~~
2. ~~Checkpoint the existing WIP **source** changes (`*.cs`, `*.resx`, `*.csproj`, `App.config`, `packages.config`, `Credentials.*`). Don't stage `bin/ obj/ .vs/`.~~
3. ~~Repo hygiene: Visual Studio `.gitignore` (+ `*.pfx`); `git rm -r --cached` `bin/ obj/ .vs/ packages/`, `ed-min-launcher-gui/.vs/`, `*.csproj.user`, `*_TemporaryKey.pfx`. Remove `claude-plan-draft.md`.~~
4. ~~SDK-style csproj (`net10.0-windows`, WinForms, nullable, implicit usings, PerMonitorV2, `<Version>0.2.0</Version>`). Delete `packages.config`, `App.config`, `Properties/AssemblyInfo.cs`, ClickOnce props. `Program.cs`: `ApplicationConfiguration.Initialize()`, global exception handlers. `#nullable disable` on legacy files. Build has 0 warnings. Update the Commands section in `CLAUDE.md` if anything differs.~~ Also removed the empty `Properties/Settings.*` and `Properties/Resources.*`. Legacy files also got a `#pragma warning disable` line for their non-nullable warnings (see decisions).
5. ~~Data layer: `AppStore` + records, replacing `ConfigManager`/`CmdrManager`/`ProfileManager`. Forms take the store through their constructors. Stop creating `settings.json`. CMDR delete uses `TryDeleteCmdr` and shows the in-use message (moved here from step 8). `AddCmdr` refuses duplicate aliases. The old default-Steam-path check moves into a `GameDirDetector` stub, called from `Program` when `gameDir` is empty; step 6 fills it out. Verify with a scratchpad round-trip of the owner's real `gui_*.json` (read-only).~~ API names differ slightly from the first draft (`TryAddCmdr`, `AddProfile`/`UpdateProfile` instead of `SaveProfile`, see decisions). `AddCmdr.cs` lost its legacy header; `MainForm.cs` and `EditProfile.cs` keep theirs until steps 8/11.
6. ~~`GameDirDetector`.~~ Steam: registry `SteamPath` (then HKLM `InstallPath`, then the default folder) + `libraryfolders.vdf` (current and old format), and the library must have `appmanifest_359320.acf`; the folder name comes from its `installdir`. Epic matches `DisplayName` containing "Elite Dangerous" and skips incomplete installs. Every read failure just skips that source.
7. ~~Remove the credential flow (`Credentials.*`, `askCredentials`, `setCredentials`, stdin writes). Add `LauncherProcess` with the login-prompt guard.~~ Prompt strings verified upstream (`docs/launcher.md`). stdin stays open instead of closed (decisions). MainForm uses `LauncherProcess` with one `CancellationTokenSource` per launch; arguments go through `ArgumentList`. A login prompt shows the login message and stops auto-restart and auto-close.
8. ~~MainForm: null-safe selection (`SelectedValue as int?`), wire profile Delete, CMDR delete via the store with the in-use block, refresh lists without rebinding on every keystroke, and remove dead empty handlers (code + designer).~~ `refreshUiData` split into `refreshConfigControls` + `refreshLists`; lists bind typed `List<KeyValuePair<int?, string>>` (empty lists clear too) and keep the selection by id, else the neighbour after a delete. A profile with a missing CMDR shows a message instead of launching. 9 empty handlers removed.
8b. ~~Dev data folder (added 2026-12-08, see decisions): Debug builds use `%LOCALAPPDATA%\ed-min-launcher-gui-dev`, `--data-dir <folder>` overrides, `[DEV: ...]` in the title.~~
9. ~~Config tab: save on `Leave`/`CheckedChanged`/`ValueChanged` without a full refresh. Game dir browse button (`FolderBrowserDialog`).~~ Both textboxes save together (trimmed) on `Leave`, after Browse, and on form closing (Leave doesn't always fire then). Browse also fills in an empty launcher name when `MinEdLauncher.exe` is in the chosen folder.
10. ~~Server status via STJ + timeout. Drop Newtonsoft and `Microsoft.CSharp`.~~ `FrontierApi` is a static class with one `GetServerStatusAsync()`. It reads `status`/`message` with `JsonDocument` instead of a DTO, because the API's field types aren't documented (string or number both work). There was no explicit `Microsoft.CSharp` reference to drop; removing `dynamic` was enough.
11. ~~Launch state machine + auto-restart loop + auto-launch + form-closing confirm. Console uses `AppendText` with a cap (e.g. 200k chars, trimmed from the top).~~ The auto-close countdown uses `autoRunDelay` (as v0.1 did). Auto-restart restarts after any normal exit, including a non-zero exit code; only Cancel, a login prompt, a missing CMDR or a start failure stop it. Closing during a countdown cancels without asking; only Running asks. The legacy header stays on `MainForm.cs` until step 12 (the old download code still needs it).
12. Async downloader for the latest release.
13. `README.md` (what it is, requirements: .NET 10 Desktop Runtime or self-contained build, first-login instructions, build/publish). Final docs pass.

## Done when
- All steps struck through. Release build has 0 warnings and format is clean.
- No legacy header (`#nullable disable` / `#pragma warning disable`) left, and no Newtonsoft.
- The owner has run `docs/smoke-test.md` sections A–G on a real install and they pass.
- The `settings.json` hash in `%LOCALAPPDATA%\min-ed-launcher` is the same before and after a session (smoke-test A).
