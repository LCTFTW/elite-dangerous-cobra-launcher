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

## Non-scope
- Update check and auto-updater (backlog, "Update checks").
- Installer hardening (backlog, "Public release" leftovers).
- A new icon: the Elite Dangerous emblem stays until the owner provides one.
- Code signing (SignPath after launch), a project/namespace rename, any change to the `gui_*.json` files.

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
- Absolute links (the README goes into the zip). Screenshots and visual polish later (backlog).
- `CLAUDE.md` gets the rule: a new or changed user-facing feature updates the README's feature overview in the same version.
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
## Done when
- Build with 0 warnings, format clean, all tests pass; CI green on the dev repo.
- An `-rc` tag on the dev repo produces a draft release with both zips and `SHA256SUMS.txt` (owner). The attestation runs only on the public repo (decision 2026-12-10): `gh attestation verify` is checked on the first public release.
- No last name or personal email anywhere in the tree or history.
- Smoke test, by the owner: new section O (the renamed exe starts, finds the existing `gui_*.json`, the sets and their links still work, the title and dialogs say ED Advanced Launcher, a Steam launch option with the new name works), plus the release-candidate test from the backlog: the full A–G; both exes in Windows Sandbox (no runtime, first start, no game); a standard user account; a username with a space or non-ASCII characters; upgrade from the current `gui_*.json`; high DPI. The deferred v0.7 smoke test can be folded into this.
- The owner approves the README.
- Screenshots and README polish are a later backlog item, not a v0.8 condition.
