# Plan: v0.8 public release

Branch `v0.8-public-release`. Decisions: `docs/decisions/v0.8.md`. Devlog: `docs/devlog/v0.8.md`. Approved by the owner on 2026-12-10 (repo-facing work first).

## Scope
- MIT license and package metadata.
- Rename what users see to **ED Advanced Launcher** (exe `elite-dangerous-advanced-launcher.exe`); internal names stay.
- Repo files for strangers: `CONTRIBUTING.md`, `SECURITY.md`, issue forms; `docs/human-todo.md` moves to a git-ignored `docs/private/`.
- CI: `ci.yml` (build, format, tests) and `release.yml` (draft release from a tag, checksums, provenance attestation).
- README rewritten as a short, user-facing overview.
- Settings move to the launcher's own folder, with a one-time copy from min-ed-launcher's folder.
- Epic detection removed for now.
- First public tag: **v0.8**.
- **Part 2 (added 2026-12-11):** fixes from the codebase review: five bugs, delete confirmations, input checks, a profile menu with clone, smaller UX fixes, and tech debt (one folder class, shared helpers, legacy names). See "Part 2" below and the 2026-12-11 decisions.

## Non-scope
- Update check and auto-updater (backlog, "Update checks").
- Installer hardening (backlog, "Public release" leftovers).
- A new icon: the Elite Dangerous emblem stays until the owner provides one.
- Code signing (SignPath after launch), a project/namespace rename, any change to the `gui_*.json` files.
- The "Log in…" button (next version), editing CMDRs, moving the launch out of `MainForm` (backlog, "LaunchCoordinator"), the three older entries in `docs/known-bugs.md`.

## For the builder
- **Privacy:** before any commit, grep the changed files for the owner's last name and personal email (not in this file on purpose; see the `public-release-privacy` memory). Authors come from the repo-level git config (`LCTFTW <LCTFTW@pm.me>`); don't change it. The copyright holder is `LCTFTW`.
- **Remotes:** `origin` is the private dev repo (default push), `public` gets `main` and tags only, after asking the owner (see `CLAUDE.md`, Commits).
- **Internal names must not change:** `%LOCALAPPDATA%\ed-min-launcher-gui` and `-dev` (`OptionsSwap`, `Program.DevFolderName`), the prefix check in `OptionsSwap` (~line 642, recognises the other build's sets), `MainWindowLock`'s mutex name, `ConsoleLog`'s fallback folder, `RootNamespace`, project, solution and folder names, the installer's temp folder prefix. Existing users' sets, backups and game links point into the `ed-min-launcher-gui` folder: renaming it breaks them.
- **The exe name** comes from `<AssemblyName>`. Changing it doesn't touch `InternalsVisibleTo` (that names the test assembly). Check that nothing looks for `ed-min-launcher-gui.exe` by name (grep the code, `build-release.ps1`, the README's Steam line).
- **SDK versions:** the dev machine has only the .NET 11 SDK; CI should use 10. Pin with `global.json` (`10.0.100`, `rollForward: latestMajor`) so both work. `dotnet format` can differ between SDKs: if CI's format check fails on code that's clean here, record it in `gotchas.md` and pin `setup-dotnet` to what passes.
- **Workflows can't be run locally.** Keep them small, pin third-party actions by full commit SHA with the version in a comment, and give each job only the permissions it needs. Test them on the dev repo: CI runs on push there; the release flow with an `-rc` tag (owner step).
- Tests run on `windows-latest` as well: they already use temp folders only; junction tests need nothing special.
- Claude never runs the app. The renamed exe's first start is in the smoke test.

## Spec

### License and metadata
- `LICENSE`: MIT, `Copyright (c) 2024–2026 LCTFTW`.
- csproj: `<Authors>LCTFTW</Authors>`, `<Copyright>Copyright © 2024–2026 LCTFTW</Copyright>`, `<RepositoryUrl>https://github.com/LCTFTW/elite-dangerous-advanced-launcher</RepositoryUrl>`, `<Product>ED Advanced Launcher</Product>`, `<Description>A launcher GUI for min-ed-launcher (Elite Dangerous)</Description>`.

### Settings folder (owner, 2026-12-10)
- `AppStore.DefaultFolder()` becomes `%LOCALAPPDATA%\ed-min-launcher-gui` (the folder the sets already use). New `AppStore.MinEdLauncherFolder()` returns `%LOCALAPPDATA%\min-ed-launcher`; `MainForm.Profiles` (login check) uses it instead of `DefaultFolder()`.
- New `SettingsMigration.CopyFromOldFolder(string newFolder, string oldFolder)`: when none of the four `AppStore` files exists in `newFolder` and at least one exists in `oldFolder`, copy each that exists. Names come from the `AppStore` constants: never enumerate the old folder (min-ed-launcher keeps login files there) and never write, rename or delete anything in it. Copy all to `<name>.tmp` in the new folder first, then rename them; if anything fails, delete the temps and return a failure, so the new folder is never half-filled. Returns a message for the console ("Settings copied from … The old files were left there.") or the failure reason.
- `Program`: only for the default folder (Release, no `--data-dir`, not secondary). On a failed copy, that run uses the old folder and says so; the next start tries again. Debug and `--data-dir` are unchanged.
- Tests (`SettingsMigrationTests`, temp folders): copies when new is empty; does nothing when new has any of the files or old has none; never touches other files in the old folder (a fake login file there stays unread and unchanged); a failure leaves no files in the new folder.
- Update `docs/data.md` and `docs/architecture.md`; smoke item in section O (first start after the upgrade finds the old settings; v0.7 still starts from the old folder).
- Shell commands that name the min-ed-launcher folder together with a wildcard are blocked by the guard hook: edit such text with the Edit/Write tools.

### Epic detection removed (owner, 2026-12-10)
- `GameDirDetector` drops `FromEpic` and its `programData` parameter: Steam, then Frontier. Its Epic tests go. `TokenMasker` keeps masking `ConfigureEpic` (a safety net that costs nothing). Users can still browse to any game folder.

### Rename (user-facing only)
- `<AssemblyName>elite-dangerous-advanced-launcher</AssemblyName>`.
- Main form title "ED Advanced Launcher" (`MainForm.Designer.cs` `this.Text`; `Program` keeps appending the version, `[Secondary]` and `[DEV: …]`).
- Message box captions and texts that say `ed-min-launcher-gui` (`Program.cs`, `MainForm.cs` "Close …", `MainWindowLock.Warning`) say "ED Advanced Launcher". The installer's User-Agent product becomes `elite-dangerous-advanced-launcher`.
- `build-release.ps1`: exe `elite-dangerous-advanced-launcher.exe`, zips `elite-dangerous-advanced-launcher-<version>-<flavour>.zip`.
- Tests that assert the old texts follow.

### Repo files
- `docs/private/` in `.gitignore`; `git mv docs/human-todo.md docs/private/human-todo.md` then `git rm --cached` so the file stays on disk but leaves the repo. Update the paths in `CLAUDE.md`, the `version` skill and any doc that names it.
- `CONTRIBUTING.md`: build and test commands, the 0-warnings and format rules, one topic per PR, Windows only, link to `docs/` and `CLAUDE.md`.
- `SECURITY.md`: report privately through GitHub's "Report a vulnerability"; what's in scope (the GUI; min-ed-launcher issues go upstream). The owner turns on private vulnerability reporting in the repo settings.
- `.github/ISSUE_TEMPLATE/bug_report.yml` (version, exe flavour, Windows version, steps, console output with tokens removed, never credentials), `feature_request.yml`, `config.yml` (blank issues off, link to min-ed-launcher for its own bugs).
- `CLAUDE.md`: CI leaves "Out of scope"; Commands mention the workflows.

### CI
- `global.json` as above.
- `.github/workflows/ci.yml`: on push and pull_request; `windows-latest`; `actions/checkout`, `actions/setup-dotnet` (10.0.x); `dotnet build -c Release -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test`. `permissions: contents: read`.
- `.github/workflows/release.yml`: on push of tags `v*`. Tag `v<a>.<b>[.<c>][-<suffix>]`; `<a>.<b>.<c>` (c defaults to 0) must equal the csproj `<Version>`, else fail. Runs `build-release.ps1`, writes `SHA256SUMS.txt` (lowercase hex, two spaces, file name) for the zips, `actions/attest-build-provenance` on the zips, then `gh release create <tag> --draft` with the zips and sums (`--prerelease` with a suffix). Permissions: `contents: write`, `id-token: write`, `attestations: write`. The owner publishes the draft by hand.

### README
User-facing only, short: no development history, no dev-only details (Debug builds, `-dev` folder, `docs/` pointers beyond one line). Title "ED Advanced Launcher". Sections:
- One-paragraph overview: what it is, built on min-ed-launcher.
- **AI and security note:** much of the code was written with AI assistance (Claude); everything sensitive (Frontier login, credentials, game authentication and start) is done by min-ed-launcher, a well-maintained community project. The GUI never asks for, reads or stores credentials.
- Features: a quick overview, one line each.
- Requirements; download (Releases link, which zip; checksums and `gh attestation verify`); SmartScreen.
- Quick start, including the one-time login per CMDR through min-ed-launcher.
- Starting from Steam (new exe name; upgrading from `ed-min-launcher-gui.exe`: replace the exe and update the launch option, settings carry over).
- What it changes on your PC: its own `gui_*.json` files, the sets folder, the links in the game's `Options` folder while a set is in use; network: only api.github.com and ed-server-status.orerve.net.
- Building (two lines), bug reports (issue forms), credits (min-ed-launcher by rfvgyhn), license, trademark line ("Elite Dangerous is a trademark of Frontier Developments plc. This project is not affiliated with or endorsed by Frontier.").
- Absolute links (the README goes into the zip). Four screenshots (owner, 2026-12-13): one under the intro, three in a Screenshots section after Features, in `docs/images/`. Visual polish later (backlog).
- `CLAUDE.md` gets the rule: a new or changed user-facing feature updates the README's feature overview in the same version.

## Part 2: review fixes (owner, 2026-12-11)

### For the builder (part 2)
- **No JSON changes.** A profile with `CmdrIndex: null` and `steamAccount: false` is already valid (the editor makes you pick a CMDR, the launch refuses with a message). Nothing new is saved.
- **Order of saves when a CMDR is deleted:** `NextId` is max + 1, so deleting the highest-numbered CMDR frees its index for the next one added. Save the profiles (CMDR cleared) **first**, then the CMDRs. The other order can leave a profile pointing at an index that a later CMDR takes over: a launch on the wrong account.
- **Behaviour-neutral refactors** (steps 15–17): same messages, same paths in Release. Check each duplicate's exact semantics before merging it; if two differ, keep the difference explicit and note it in the commit.
- **Folders:** the Release folder, mutex name and set prefix stay `ed-min-launcher-gui` (see "Internal names must not change" above). Debug's `[DEV: …]` title marker must stay: it compares against the Release folder, not "this build's" folder.
- **The RichTextBox moves the selection** on `AppendText`, `Select` and when `Text` is replaced (the trim). Save the selection and scroll position before, restore them after. After a trim the offsets shift by the cut length; drop a selection that was cut away. Keep the existing `consoleScrollPending` logic for hidden tabs and zoom.
- **`OptionsSwap.RestoreWhenGameClosedAsync` off the UI thread:** `await Task.Yield()` isn't enough (it resumes on the UI context). Check that the callbacks it runs (`Warn` → `log`) work from any thread; `appendConsole` already does.
- **Controls added in code** follow `CodeLayout` (`docs/gotchas.md`). Use the `render-preview` skill to check the launch tab, the Configuration profiles tab, the General tab and the profile editor after their steps.
- Claude never runs the app: every UI change gets an item in a new smoke-test section **P. Review fixes (v0.8)**, added in the step that makes the change.

### Bugs
- **Secondary windows and Steam** (step 11): `Program` passes `startedBySteam = !startup.Secondary && SteamLaunch.IsStartedBySteam(...)`. `button_open_secondary_Click` removes the Steam variables from the child's environment. Move `CompanionProcesses.SteamVariables` to `SteamLaunch.Variables` with a `SteamLaunch.RemoveVariables(IDictionary<string, string?>)` helper used by both (tested). Result: "Use Steam login when started from Steam" profiles use their CMDR in a secondary window; a "Steam account" profile refuses with "Steam account profiles launch only from a main window started by Steam." `docs/launcher.md` and README (Steam section) say so in one line.
- **Log file masks tokens** (step 12): whatever "Hide login tokens" says, nothing min-ed-launcher prints reaches `console.log` unmasked. Recommended: `LauncherProcess` always runs a `TokenMasker` (line-buffered, so a token split across chunks is still caught) and hands both texts to the form, the console's (masked only with the setting) and the log's (always masked); the form writes both in one UI-thread call so the order with the GUI's own lines holds. The setting's text becomes "Hide login tokens in the console (the log file always hides them)". `docs/launcher.md` updated.
- **Restore check off the UI thread** (step 13): the first `recover()` in `RestoreWhenGameClosedAsync` runs on the thread pool. No other change.
- **Companion apps** (step 14): "Start for this launch" runs inside `whileDisabled` like Start and Kill. `RefreshList`: dispose each bitmap after `icons.Images.Add` (the image list keeps its own copy) and the extracted icons.

### Tech debt
- **Legacy names and leftovers** (step 15):
  - `Form1_Load` → `MainForm_Load`, `lable_profile` → `label_profile`, MainForm `label1` → `label_launch_delay`.
  - EditProfile: `label1` → `label_game`, `label2` → `label_restart_delay`, `groupBox_lauch_options` → `groupBox_launch_options`.
  - AddCmdr: `label1` → `label_cmdr`, `label2` → `label_alias`.
  - The tab "CMDR's" → "CMDRs" (and any other "CMDR's" the user sees).
  - The duplicate `setState(LaunchState.Closing)` and double blank line in `MainForm.Launch.cs` (~113–120); stray blank lines in `MainForm.Companions.cs` (~241), `MainForm.Config.cs` (~92), `MainForm.Console.cs` (before `replaceConsoleTail`).
- **Shared helpers** (step 16):
  - `Ui` (static): `OpenInExplorer`, `NewButton`, `Info`, `Warn`, `Confirm` (Yes/No, No is the default; used by step 18) and `TrySave(owner, title, change, revert)`, replacing the copies in `MainForm`, `OptionSetsPage` and `CompanionAppsPage` (`owner()`, `info()`, `warn()`, `showInfo`, `newButton`, `openInExplorer`, the save wrappers).
  - `Paths` (static): `TryFull`, `Same` (full path, trailing separator trimmed, case-insensitive), `IsUnder`, replacing `Program.IsSameFolder`, `CompanionAppsPage.samePath`, `CompanionProcesses.TryFullPath` and `OptionsSwap.IsUnder`.
  - Tests: `PathsTests` (strings only: case, trailing separator, relative paths, an invalid path, `C:\a` is not under `C:\ab`).
- **`AppFolders`** (step 17): one static class with the folder names (`ed-min-launcher-gui`, `-dev`, `min-ed-launcher`, `launcher_gui_logs`) and methods taking a `localAppData` parameter (plus parameterless versions): `Release`, `Ours` (this build's: `-dev` in Debug), `MinEdLauncher`, `LogsFallback` (`Ours\launcher_gui_logs`).
  - Callers: `AppStore.DefaultFolder`/`MinEdLauncherFolder`, `Program.DefaultDataFolder` (and `DevFolderName` goes), `OptionsSwap.DefaultOurFolder` and its prefix check, `ConsoleLog.DefaultFolders` (Debug logs now go to `-dev`, a fix), `MainWindowLock`'s name prefix, the installer's temp prefix.
  - **The main-window lock is keyed on `AppFolders.Ours()`**, not the settings folder, so any two main windows of one build warn, including with `--data-dir` or after a failed settings copy. The mutex name for the Release default doesn't change.
  - `MainWindowLock.Warning`: "Another ED Advanced Launcher main window is already open. Both switch the same bindings and graphics sets, and changes can overwrite each other. To launch a second account, use 'Open secondary window' in the first window."
  - Tests: `AppFoldersTests` (injected `localAppData`); existing lock tests follow. `docs/architecture.md` and `docs/data.md` (folders) updated.

### UX
- **Deletes ask first** (step 18). `Ui.Confirm`, No by default:
  - Profile: "Delete profile <name>? This can't be undone."
  - CMDR: "Delete CMDR <name> [<alias>]? This can't be undone." Plus, when profiles use it, "These profiles will have no CMDR until you pick one in Edit: A, B." Always: "min-ed-launcher's stored login for this alias stays."
  - Sets and companion apps: their current text plus " This can't be undone."
  - Store: `TryDeleteCmdr` becomes `DeleteCmdr(int index)` (false if there's no such CMDR) and `ProfilesUsingCmdr(int index)`; deleting clears `CmdrIndex` in those profiles (saved first, see above).
  - Tests (`AppStoreTests`): used CMDR deleted and its profiles cleared, also after reloading from disk; unused CMDR; missing CMDR; a CMDR added afterwards doesn't attach to the cleared profiles.
- **Input checks** (step 19): a static `InputRules`, tested, that returns a message or null.
  - CMDR: name and alias not empty after trimming; the alias has no spaces and no characters Windows doesn't allow in file names, and isn't `.` or `..`; the alias isn't taken (case-insensitive).
  - Profile: name not empty after trimming; a new or changed name must not match another profile's (case-insensitive). Existing duplicates still load and can be saved unchanged.
  - Messages are short and plain; the caption is the dialog's title, Information icon. AddCmdr's "Please fill all text boxes..." / "Error" goes.
- **Profile menu, double-click, clone** (step 20):
  - The launch tab's profile list: a right-click menu with Launch, Edit… and Clone…, built in code. Right-click selects the item under the mouse; on empty space no menu. Launch follows the LAUNCH button's state; Edit and Clone follow the Configuration buttons. Double-click on an item opens Edit. A secondary window shows only Launch and ignores double-click (it has no Configuration tab).
  - Configuration → Profiles: a Clone button next to Edit; double-click opens Edit.
  - Clone opens the profile editor, titled "Clone profile", on a copy of everything (sets, companion apps, product folder included), named "<name> (copy)", then "(copy 2)" and so on until unique. Save adds it right after the original and selects it; Cancel adds nothing.
  - Store: `AddProfile(profile, int? afterId)`. Tests: position, new id, the last-launched-id rule still holds, the copy-name helper.
  - README feature list mentions clone and the right-click menu.
- **LAUNCH, delays, auto-restart text** (step 21):
  - LAUNCH reads "LAUNCH (DRY RUN)" while dry run is on; it updates as soon as the setting changes. CANCEL is unchanged.
  - The auto-launch countdown waits `Math.Max(5, AutoRunDelay)` seconds (a small tested helper); auto-close uses the setting as is. The label: "Auto launch/close delay (seconds; auto launch waits at least 5)".
  - The profile editor's checkbox: "Restart the game whenever it closes (cancel in the countdown)".
- **Server status every 5 minutes** (step 22): a WinForms timer refreshes it every 5 minutes after the first fetch, skips a tick while a fetch is still running, and stops when the window closes. Same host as before.
- **Console** (step 23): the countdown and new output never change the user's selection. New output scrolls only while the view is at the end (`consoleAtEnd`); scrolled up, the view stays put, and scrolling back to the end resumes following. Hidden-tab and zoom catch-up keep working.

## Steps
~~1. Set version 0.8.0 and this plan's heading.~~
~~2. README rewrite and the `CLAUDE.md` README rule.~~
~~3. `LICENSE` and csproj metadata.~~
~~4. `docs/private/`, `CONTRIBUTING.md`, `SECURITY.md`, issue forms, `CLAUDE.md` updates.~~
~~5. Settings folder and the one-time copy (`SettingsMigrationTests`).~~
~~6. Remove Epic detection.~~
~~7. Rename what users see (exe, title, captions, texts, `build-release.ps1`, tests).~~
~~8. `global.json` and `ci.yml`.~~
~~9. `release.yml`.~~
~~10. Smoke section O (rename, settings move, release) and the human-todo list.~~

Part 2 (each step adds its section P smoke items and removes its `docs/known-bugs.md` entry):

~~11. Secondary windows never use the Steam login (`SteamLaunch.Variables`, tests).~~
~~12. The log file always masks login tokens.~~
~~13. The restore check runs off the UI thread.~~
~~14. Companion apps: "Start for this launch" once; dispose the list icons.~~
~~15. Legacy names and leftovers (designer names, "CMDRs", duplicate `setState`, blank lines).~~
~~16. Shared helpers `Ui` and `Paths` (`PathsTests`).~~
~~17. `AppFolders` and the per-build main-window lock (`AppFoldersTests`).~~
~~18. Every delete asks first; deleting a used CMDR clears its profiles (`AppStoreTests`).~~
~~19. Input checks for CMDRs and profile names (`InputRulesTests`).~~
~~20. Profile right-click menu, double-click to edit, clone (`AppStoreTests`).~~
~~21. LAUNCH shows dry run; auto-launch waits at least 5 s; auto-restart text.~~
~~22. Server status every 5 minutes.~~
~~23. Console keeps the selection and follows only at the end.~~
~~24. README features, `docs/architecture.md` check, human-todo list for section P.~~
## Done when
- Build with 0 warnings, format clean, all tests pass; CI green on the dev repo.
- An `-rc` tag on the dev repo produces a draft release with both zips and `SHA256SUMS.txt` (owner). The attestation runs only on the public repo (decision 2026-12-10): `gh attestation verify` is checked on the first public release.
- No last name or personal email anywhere in the tree or history.
- Smoke test, by the owner: new section O (the renamed exe starts, finds the existing `gui_*.json`, the sets and their links still work, the title and dialogs say ED Advanced Launcher, a Steam launch option with the new name works), plus the release-candidate test from the backlog: the full A–G; both exes in Windows Sandbox (no runtime, first start, no game); a standard user account; a username with a space or non-ASCII characters; upgrade from the current `gui_*.json`; high DPI. The deferred v0.7 smoke test can be folded into this.
- The owner approves the README.
- README polish is a later backlog item, not a v0.8 condition. The screenshots are in (2026-12-13).
- Part 2: steps 11–24 struck through; the five review bugs gone from `docs/known-bugs.md`; smoke section P passed by the owner (secondary window from a Steam start, log file with "Hide login tokens" off, every delete, CMDR delete with profiles, input checks, profile menu, double-click and clone, LAUNCH (DRY RUN), auto-launch countdown with delay 0, server status after 5 minutes, console selection and scroll-back, two main windows with `--data-dir`, Debug logs in `-dev`, a double-click on "Start for this launch").
