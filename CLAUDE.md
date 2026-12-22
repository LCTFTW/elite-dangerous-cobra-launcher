# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

A Windows-only WinForms GUI that sits in front of [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher), the command-line Elite Dangerous launcher. Users define CMDRs (Frontier accounts, each identified by a min-ed-launcher alias) and profiles (CMDR + product + options). The GUI runs `MinEdLauncher.exe` for the selected profile and streams its output into a console tab.

Users see it as **Cobra Launcher** (`cobra-launcher.exe`, since v0.8.2). The project, namespace, data folders and mutex keep the name `ed-min-launcher-gui` (`docs/gotchas.md`, "Two names").

## Docs: read what the task touches

| File | What's in it |
|---|---|
| `docs/plan.md` | The **current version only**: scope, spec, steps. Start here. |
| `docs/architecture.md` | How the pieces fit together, current state vs target |
| `docs/data.md` | JSON files, field names, compatibility rules |
| `docs/launcher.md` | min-ed-launcher integration: args, process I/O, login, download |
| `docs/gotchas.md` | Traps that already cost time. Read before touching an area. |
| `docs/known-bugs.md` | Known defects not yet fixed |
| `docs/private/human-todo.md` | Things only the owner can do (logins, smoke tests, installs). Git-ignored: local only, never committed |
| `docs/smoke-test.md` | Manual click-through checklist |
| `docs/backlog.md` | Future versions and ideas. Not in scope until moved to `plan.md`. |
| `docs/changelog.md` | What shipped, newest first |
| `docs/decisions/<version>.md` | Dated decisions |
| `docs/devlog/<version>.md` | Per session: done / open / next |

`docs/decisions/` and `docs/devlog/` grow without bound: never read them whole. List titles with `grep -rn '^## ' docs/decisions/`, read the newest file first, and add entries at the bottom of the current version's file.

## Stack

C# / WinForms on **`net10.0-windows`**: SDK-style csproj, nullable enabled everywhere (no `#nullable disable` left), System.Text.Json. The app has **one NuGet package, Velopack** (install and updates, v0.9, `docs/decisions/v0.9.md`; its `vpk` tool is pinned in `dotnet-tools.json` at the same version). The test project `ed-min-launcher-gui.Tests` uses xUnit (decision in `docs/decisions/v0.3.md`). `FakeLauncher` (v0.11) is a small `net10.0` project, a `WinExe` so it opens no console window (keep it so), that stands in for min-ed-launcher and companion apps in tests; it is never published or shipped. (v0.1 was .NET Framework 4.8 with Newtonsoft.Json; v0.2 migrated it.) Only the .NET **11** SDK is installed on the dev machine. It builds `net10.0` fine. `global.json` asks for SDK `10.0.100` with `rollForward: latestMajor`, so CI uses 10 and the dev machine 11. User-facing docs are in `README.md`.

## Commands

```
dotnet build ed-min-launcher-gui.sln -c Release      # must finish with 0 warnings
dotnet format ed-min-launcher-gui.sln --verify-no-changes
dotnet test ed-min-launcher-gui.sln                  # unit tests
dotnet test ed-min-launcher-gui.sln --filter "FullyQualifiedName~AppStoreTests"   # one test class
dotnet publish ed-min-launcher-gui -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
powershell -ExecutionPolicy Bypass -File build-release.ps1      # release: tests + both exes + zips in dist\<version>\
powershell -ExecutionPolicy Bypass -File build-release.ps1 -Rc  # owner's test build: dist\<version>-rc<n>\ (after every app change)
```

Verification is build + format + unit tests + `docs/smoke-test.md`, which the owner runs. Unit tests (xUnit, `ed-min-launcher-gui.Tests`, from v0.3 on) cover the logic without UI: the data store, argument building, prompt matching, game folder detection and similar. From v0.11, process handling and the launch (`LauncherProcess`, `LaunchCoordinator`) are tested against `FakeLauncher`. UI and anything that needs a real install stay in the smoke test. GitHub Actions run the same build, format and test checks on every push (`.github/workflows/ci.yml`), and `release.yml` builds a draft release from a `v*` tag. There is no UI automation (backlog).

Never run the app or `MinEdLauncher.exe` yourself (both are denied in settings). Auto-run can start the real game on a real account, and you can't drive the GUI anyway. Running the unit tests is fine, but **tests must not touch real machine state**: no `%LOCALAPPDATA%\min-ed-launcher` or dev data folder, no registry, Steam or Program Files lookups, no started processes. The one exception (`docs/decisions/v0.11.md`): tests may start the `FakeLauncher` exe the solution builds, from a temp copy, and close only processes they started from it. Never the real min-ed-launcher, the game or a real companion app. Pass temp folders, paths and environment values in as parameters, and delete the temp folders afterwards. Code that only works against the real machine needs a parameterised overload first.

## Invariants

**[hard]** = stop and ask before breaking it. **[pref]** = follow it, but use judgment.

- **[hard]** Never write, delete or reformat min-ed-launcher's own files (`settings.json`, `*.cred`) in `%LOCALAPPDATA%\min-ed-launcher`. Only the GUI's `gui_*.json` files are ours.
- **[hard]** Existing `gui_*.json` files must keep loading. Don't rename JSON fields (mixed casing included), and treat missing fields as defaults. See `docs/data.md`.
- **[hard]** The GUI does not handle Frontier credentials: no dialogs, no stdin writes, never log or store them. Users log in manually through min-ed-launcher.
- **[hard]** No new NuGet dependency, UI framework or target framework without a decision recorded. The app has Velopack only. The test project may use xUnit and the test SDK/runner; anything beyond that needs a decision too.
- **[pref]** Never block the UI thread. Do process and HTTP work async, and marshal to the UI with `Invoke`/`await`.
- **[pref]** When editing forms, keep `*.Designer.cs` changes minimal and update the `.cs` handlers in the same commit. The designer wires handlers by name.
- **[pref]** Pass process arguments with `ProcessStartInfo.ArgumentList`, never by string concatenation.

The guard hook (`.claude/hooks/guard-git.ps1`) enforces the git rules: no amend/rebase/force-push/reset --hard, no commits on `main`, no staging of `bin/ obj/ .vs/ packages/ *.pfx *.cred`. It also blocks shell commands that name a credential file or read the min-ed-launcher folder by wildcard, recursion or pipe (min-ed-launcher keeps `.frontier-<alias>.cred` next to our `gui_*.json`). Name `gui_*.json` files explicitly when you read them. Because of this, a shell command can't contain the text `.cred` or `.frontier-` at all (commit messages included): write docs, code and tests that mention them with the Edit/Write tools, and keep those strings out of commit messages. Tests that need a fake login file create it in a temp folder only.

## Out of scope (until moved from `docs/backlog.md`)

In-GUI Frontier login, a WPF/Avalonia rewrite, non-Windows support, UI automation.

## Workflow

Use the **`version` skill** (`.claude/skills/version/SKILL.md`) for all version work: design → start → build → done checklist → review → finish.

Roles: **owner + Claude design together** (Claude asks, the owner decides, Claude records). **Claude builds.** **Review happens separately**: the owner reviews on their own, Claude runs a review in a fresh pass, and the owner answers the findings before the merge.

Stop and ask whenever the plan is unclear or wrong. Don't improvise scope.

`README.md` is the public, user-facing front page: a short overview, no development history or dev-only details. When a version adds or changes a user-facing feature, update the README's feature overview (and any affected section, such as the Steam line or "What it changes on your PC") in the same version. When an app in `known-apps.json` is added, changed or removed, update `docs/supported-apps.md` in the same commit.

## Commits

- Branch per version: `v<version>-<slug>` (e.g. `v0.2-modernise`). Never commit to `main`.
- One commit per plan step. Subject: `v0.2: <imperative summary>`, ≤ 72 chars.
- End every message with the `Co-Authored-By` trailer.
- Check `git status` before committing. Stage files by name, not with `git add -A`.
- Push the version branch to `origin` after every commit (owner, 2026-12-19), so CI runs on each step. Merge and tag only when the owner asks.
- Two remotes. `origin` is the private dev repo: pushes go there by default (branches, main, tags). `public` (`git@github-lctftw:LCTFTW/elite-dangerous-cobra-launcher.git`, through the `github-lctftw` SSH alias) is the public repo: only `main` and version tags, pushed when a whole version is merged into `main` (owner, 2026-12-19: no need to ask each time). Never a version branch or an unmerged commit.
- Commits are authored as `LCTFTW <LCTFTW@pm.me>` (repo-level git config). No last name or other identifying info in files, commit messages or history.
