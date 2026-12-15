# Plan: v0.9 Installer and updates

Branch `v0.9-installer`, started from `v0.8.2-cobra-launcher` before that was merged (v0.8.2 merges first). Approved by the owner 2026-12-14 ("Go build it"). Decisions: `docs/decisions/v0.9.md`. Devlog: `docs/devlog/v0.9.md`.

## Scope
- An installer and updates with Velopack: `Setup.exe` installs per user to `%LOCALAPPDATA%\CobraLauncher\`, adds the .NET 10 Desktop Runtime if missing, and updates itself from GitHub Releases when the user clicks Update.
- Update checks for Cobra Launcher and for min-ed-launcher: at most once a day (a setting, on by default) and on a button; the result goes to the console and to General.
- The min-ed-launcher download checks: digest, URL, size, safe replace, rate-limit message, `CompatibleVersion` = `0.14`.
- Known apps: `known-apps.json` next to the exe, its loader and detector, with ED-UP as the only entry.
- Release pipeline: `Setup.exe` and the update files next to the two zips on each draft release.

## Non-scope
- Login dialogs (after 1.0, `docs/decisions/v0.9.md`).
- More known apps (v0.9.1), and a "real exe behind the stub" field (comes with the first app that needs it, ODMH).
- Code signing (backlog), Velopack's own portable zip, delta-update tuning, update channels/prereleases.
- Any change to the data folders, the mutex or the settings files beyond the two new config fields.

## For the builder
- **Verify first, before writing code:**
  1. The current stable `Velopack` package version (NuGet says 1.2.161; the docs describe 1.3 features). Pin it, and pin `vpk` to the same version in `dotnet-tools.json` (repo root; that's where `dotnet new tool-manifest` puts it now). Done in step 4 (Velopack in): 1.2.161.
  2. Whether `vpk pack` takes our single-file framework-dependent publish; if not, pack a normal (non-single-file) framework-dependent publish. The zips stay single-file. Checked in step 6 (release pipeline): it does (Setup 9.8 MB, full package 2.5 MB).
  3. The `GithubSource` constructor and `UpdateManager` API in the C# reference (`docs.velopack.io/reference/cs`): `IsInstalled`, `CheckForUpdatesAsync`, `DownloadUpdatesAsync`, `ApplyUpdatesAndRestart`.
  4. What uninstall removes. It must not touch `%LOCALAPPDATA%\ed-min-launcher-gui` (different name, so it shouldn't); confirm in the smoke test.
- **`VelopackApp.Build().Run()` is the first line of `Main`.** It handles install/update/uninstall hooks and may exit the process. Nothing before it: no mutex, no settings copy, no message boxes.
- **Two exe paths when installed.** `Environment.ProcessPath` is `...\CobraLauncher\current\cobra-launcher.exe`, which changes on update. The Steam launch option box and the setup must show the stub `...\CobraLauncher\cobra-launcher.exe` (one level up) when installed. Secondary windows may keep starting `ProcessPath`.
- **Logs:** `ConsoleLog.DefaultFolders` puts the exe folder first. When installed, skip it (`current\` is replaced by updates).
- **New config fields keep old files loading** (`docs/data.md`): `checkForUpdates` (bool, default true) and `lastUpdateCheck` (DateTimeOffset?, null). Use init properties with initializers, not constructor parameters, so a missing field gets the default. Test both "missing" cases.
- **Tests never touch the network or the real machine.** Put the version comparison, the "is a check due" rule, the release-JSON parsing, the digest check, the URL check and the known-apps path expansion in pure methods with tests. `UpdateManager`, `HttpClient` calls and the file move stay thin and untested (smoke).
- **Never update during a launch.** The Update button is disabled while `launchState != Idle` or the game is running (the same check as the profile buttons), and re-checked just before applying.
- **The `.claude/settings.json` deny rules** cover `cobra-launcher.exe`; `Setup.exe` and `vpk` are fine to build but Claude never runs `Setup.exe` or the installed app.
- The NuGet invariant in `CLAUDE.md` ("the app has no packages") changes with this version: update `CLAUDE.md`'s Stack line in the Velopack step.

## Spec

### Velopack and the installed build
- Package id `CobraLauncher`, title "Cobra Launcher", main exe `cobra-launcher.exe`, version = csproj `<Version>` (SemVer, 3 parts).
- `AppInstall` (new, static): `IsInstalled` (from Velopack), `StubPath` (the stub one level above `AppContext.BaseDirectory` when installed, else null), and `LaunchPath` = `StubPath ?? Environment.ProcessPath`. `SteamLaunchGroup` and `SetupWizard` get `LaunchPath`.
- Update source: `GithubSource("https://github.com/LCTFTW/elite-dangerous-cobra-launcher", token: null, prerelease: false)`. Drafts are invisible to it, so an update only reaches users once the owner publishes the draft.

### Update checks
- `UpdateCheck` (pure): `IsDue(lastCheck, now)` = null or ≥ 24 h ago; `IsNewer(current, candidate)` on SemVer (3 parts, a `-suffix` is older than the same version without one; dev builds with no version never see updates).
- At start, after the main window shows, if `checkForUpdates` and due: one background check. Results:
  - Cobra Launcher, both builds: GitHub API `releases/latest` of the public repo (same `HttpClient` setup as the installer: User-Agent, 10 s timeout), compared with this build's version (Velopack's when installed). Installed and newer: `UpdateManager.CheckForUpdatesAsync` fetches the package info. Console: `Cobra Launcher 0.9.1 is available (you have 0.9.0): Configuration → General → Update.` (zip: `→ Download page.`; the button opens the release's `html_url`). "Check now" when up to date: `Cobra Launcher is up to date (you have 0.9.0, newest release 0.9.0).` and the same line for min-ed-launcher (owner, 2026-12-15).
  - min-ed-launcher: the newest compatible release from `MinEdLauncherInstaller.GetReleasesAsync` against `InstalledVersion` of the configured exe. Console: `min-ed-launcher 0.14.1 is available (you have 0.14.0): Configuration → General → Download.` Nothing if it isn't installed (the setup covers that).
  - Errors (offline, rate limit) give one quiet console line and don't move `lastUpdateCheck`, so the next start tries again.
- `lastUpdateCheck` is saved after a successful check. The "Check for updates" button checks regardless of the setting and the day.
- A checkbox "Check for updates once a day" on General (`checkForUpdates`).
- Update (installed): disabled during a launch or while the game runs; downloads with progress in the console, then `ApplyUpdatesAndRestart`. Settings are saved as they change, so nothing is pending; companion apps the GUI started outside a launch are left running.

### min-ed-launcher download checks (`MinEdLauncherInstaller`)
- `CompatibleVersion = "0.14"`.
- Release parsing also reads the asset's `digest` (`sha256:<hex>`, may be absent) and `size`.
- Accept only `browser_download_url`s starting with `https://github.com/rfvgyhn/min-ed-launcher/releases/download/`; others skip the release.
- Abort when the download passes the asset's `size` + 1 MB, or 200 MB when no size is given.
- With a digest: SHA-256 of the zip must match, else delete it and fail with "The download doesn't match the checksum GitHub gave". Without one: a console line saying it wasn't checked.
- Install: extract to `MinEdLauncher.exe.new` in the game folder, then `File.Move(..., overwrite: true)`; on any failure delete the `.new`.
- HTTP 403/429 with `x-ratelimit-remaining: 0`: "GitHub's rate limit for this PC is used up; try again after <reset time>."

### Known apps
- `known-apps.json` next to the exe (`AppContext.BaseDirectory`), copied into the publish output, the zips and the Velopack pack:
  ```json
  { "version": 1,
    "apps": [ { "id": "ed-up", "name": "ED-UP update",
      "paths": ["{localAppData}\\EDUP\\launcher\\ed-up-launcher.exe", "{localAppData}\\EDVR\\launcher\\ed-up-launcher.exe"],
      "args": "--update --install --dir \"{productDir}\"", "mode": "preLaunch", "defaultOn": true, "killOnQuit": false } ] }
  ```
- Path tokens: `{localAppData}`, `{appData}`, `{programFiles}`, `{programFilesX86}`, `{steamLibraries}` (each Steam library's `steamapps\common`, from `GameDirDetector`'s library list). The first path that exists wins. Expansion takes the folders as parameters (tests).
- `args`, `mode`, `defaultOn`, `killOnQuit` map 1:1 to `CompanionApp`.
- Missing or broken file: one console line ("known-apps.json is missing/broken: <reason>"), no detected apps, nothing else fails. Unknown `version` > 1: same, "made for a newer launcher".
- `KnownApps.Detect(...)` replaces `EdupDetector.Find()`; the setup and the Companion apps tab offer every detected app that isn't in the list yet ("Add ED-UP" becomes "Add detected apps..." with a tick list, or stays a button per app if only one; builder's choice, render-preview it). `EdupDetector` goes away once nothing uses it.

### Release pipeline
- `build-release.ps1`: after the zips, a normal framework-dependent publish (or the single-file one, per the check) plus `known-apps.json`, then `dotnet vpk pack --packId CobraLauncher --packVersion <version> --packTitle "Cobra Launcher" --mainExe cobra-launcher.exe --framework net10.0-x64-desktop --icon <ico> --packDir <publish> --outputDir dist\<version>\velopack`. Output stays in `dist\<version>\velopack\` (`CobraLauncher-win-Setup.exe`, the `-full.nupkg`, `releases.win.json`, `assets.win.json`).
- `release.yml`: `dotnet tool restore`; before packing, `vpk download github` from the public repo (for deltas; a first release has nothing to download); upload the zips, `SHA256SUMS.txt` and the Velopack files to the same draft release (`gh release create` with all files, not `vpk upload`, so the draft flow and notes stay). `SHA256SUMS.txt` and the attestation also cover `Setup.exe` and the `.nupkg`.

### Docs
- README: Install section (Setup.exe first; SmartScreen; the zips for no-install), updates, the Steam launch option path for installed builds, "uninstalling keeps your settings", `known-apps.json` one line.
- `docs/data.md`: the two config fields, `known-apps.json`. `docs/architecture.md`: Velopack startup, `AppInstall`, update checks. `CLAUDE.md`: Stack line (Velopack). `docs/gotchas.md`: the two exe paths, Velopack first in `Main`, logs.
- `docs/smoke-test.md`: new section **S** (below).

## Steps
~~1. Set version 0.9.0 (plan heading, csproj).~~
~~2. min-ed-launcher download checks: digest, URL check, size limit, `.new` then move, rate-limit message, `CompatibleVersion` `0.14`. Tests for parsing, URL, digest and size rules.~~
~~3. Known apps: `known-apps.json`, `KnownApps` loader and detector, path tokens, setup and Companion apps tab use it, `EdupDetector` removed, the file in publish and both zips. Tests.~~
~~4. Velopack in: the package and tool manifest, `VelopackApp.Build().Run()`, `AppInstall`, the stub path for Steam and setup, logs to the settings folder when installed, `CLAUDE.md` Stack line. Tests for the path rules.~~
~~5. Update checks: config fields, `UpdateCheck`, start check, console lines, General checkbox and buttons, Update with the launch/game block. Tests for due/newer/parsing; render-preview of General.~~ Built as an "Updates" box under the Steam launch option box (`UpdatesGroup`), not a button beside the version line: the setting, Check now, the result and the action fit together there.
~~6. Release pipeline: `build-release.ps1` Velopack pack, `release.yml` download/pack/upload, checksums and attestation.~~
~~7. Docs: README, data/architecture/gotchas, smoke section S, human-todo.~~

## Done when
- Build 0 warnings, format clean, tests pass, CI green on the branch.
- An `-rc` tag on the dev repo produces a draft with both zips, `Setup.exe`, the `.nupkg`, `releases.win.json` and `SHA256SUMS.txt`.
- Smoke section **S** passes (owner):
  - Setup.exe on a PC/VM without .NET 10 installs the runtime and the app; Start menu and desktop shortcuts; the Steam option on General shows the stub path; settings from the zip version are there.
  - Update from an installed older build to a newer one (how to stage that without a public release is part of step 6 (release pipeline)): console line, button, update and restart; the button is disabled during a launch.
  - The zip build says "update available" and opens the release page.
  - min-ed-launcher: an older exe gets the notice; Download checks the digest and replaces it.
  - `known-apps.json` missing or broken: one console line, the rest works; with ED-UP installed the setup and the tab offer it.
  - Uninstall from Windows Settings removes `%LOCALAPPDATA%\CobraLauncher` and leaves `%LOCALAPPDATA%\ed-min-launcher-gui`.
  - Logs land in the settings folder in the installed build.
