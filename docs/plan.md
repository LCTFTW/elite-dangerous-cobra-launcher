# Plan: v0.8.2 Cobra Launcher

Branch `v0.8.2-cobra-launcher`. Decisions: `docs/decisions/v0.8.2.md`. Devlog: `docs/devlog/v0.8.2.md`. Approved by the owner 2026-12-14 (the public repo is renamed; the private dev repo keeps its name).

## Scope
- Rename everything users see from "ED Advanced Launcher" to "Cobra Launcher"; the exe becomes `cobra-launcher.exe`.
- Title bar "Cobra Launcher – Elite Dangerous"; the version moves to Configuration → General and the console's first line.
- Repo links follow the public repo's new name, `LCTFTW/elite-dangerous-cobra-launcher`.
- The owner's new icon replaces the Elite Dangerous emblem (last step, waits for the SVG).

## Non-scope
- Internal names: data folders (`ed-min-launcher-gui`, `-dev`), mutex, log fallback folder, namespace, project, solution, `gui_*.json`. Renaming any of them loses settings or the one-window check (`docs/gotchas.md`, "Two names since v0.8").
- New screenshots (backlog "README polish"; the old ones stay until the UI is retaken).
- Anything that moves an existing user from the old exe (no migration: the settings don't depend on the exe name).

## For the builder
- **Rename only strings users see** (and the release/CI file names). Grep `ED Advanced Launcher` and `elite-dangerous-advanced-launcher` over the repo; leave `docs/changelog.md`, `docs/decisions/` and `docs/devlog/` as history.
- **The exe name is used by:** `<AssemblyName>` in the csproj, `build-release.ps1`, `.github/workflows/release.yml` (version check and zip names, if it names the exe), the README's Steam example, the smoke test and `.claude/settings.json`'s deny rules. Add the new exe name to the deny rules; keep the old one too (an old exe may still be around).
- **The runtimeconfig file follows the exe name** (`cobra-launcher.runtimeconfig.json`): update the gotcha that names it.
- **Upgrading users:** a Steam launch option or shortcut pointing at the old exe breaks. Say so in the release notes and once in the README's Steam section ("If you used an older version, update the path in the launch option"). The Steam launch option box on General already shows the new path.
- **Icon:** from the owner's SVG. Convert it to a multi-size `.ico` (16, 20, 24, 32, 40, 48, 64, 256) with whatever converter exists on the machine (check first; no NuGet package in the app). If none, ask the owner for PNG exports at those sizes and pack them into an `.ico` with a script. Set `<ApplicationIcon>` and replace the `$this.Icon` data in `MainForm.resx`, `AddCmdr.resx` and `EditProfile.resx` (other windows that show an icon too, if any). Check with `render-preview`.
- Claude never runs the app or the exe; the title, dialogs and icon are smoke items.

## Spec
- **Names:** "Cobra Launcher" in the title, message box captions ("Cobra Launcher: already open", "Close Cobra Launcher", …), the setup title ("Set up Cobra Launcher"), the one-window warning, issue forms, `SECURITY.md`. "Cobra Launcher for Elite Dangerous" for the README heading, the csproj `<Product>`/`<Description>` if present, and the GitHub repo description. Release titles in `release.yml` use the short name: "Cobra Launcher v0.8.2" (the repo name already says Elite Dangerous).
- **Exe:** `<AssemblyName>cobra-launcher</AssemblyName>`. Zips `cobra-launcher-<version>-<flavour>.zip`. HTTP User-Agent `cobra-launcher/<version>`.
- **Title:** `MainForm.Text` = "Cobra Launcher – Elite Dangerous"; `Program` stops appending the version and keeps appending ` [Secondary]` and ` [DEV: <folder>]`. Build the title in one pure method (`AppTitle.For(secondary, devFolder)` or similar) with a unit test.
- **Version on General:** a read-only line "Cobra Launcher v0.8.2" (from `AppVersion.Current`) at the bottom of Configuration → General, placed in the designed 819x754 layout (`docs/gotchas.md`: the zoom freezes anchors). render-preview at 100% and 150%.
- **Console's first line:** "Cobra Launcher v0.8.2" as the first console line on start (and so in the log file when that's on), before the other startup messages.
- **Repo links:** every `LCTFTW/elite-dangerous-advanced-launcher` URL becomes `LCTFTW/elite-dangerous-cobra-launcher` (README, csproj `RepositoryUrl`, `SECURITY.md`, issue `config.yml`, smoke test, `CLAUDE.md`'s `public` remote). The local `public` remote URL is changed with `git remote set-url` after the owner has renamed the repo.
- **Docs:** README (heading, tagline "Cobra Launcher for Elite Dangerous", exe name in Install and Steam, the upgrade note), `CLAUDE.md` (the user-facing name), `docs/gotchas.md` ("Two names" now names Cobra Launcher and `cobra-launcher.exe`; the runtimeconfig line), smoke test (rename items, the release workflow item), `CONTRIBUTING.md` if it names the old name.

## Steps
~~1. Set version 0.8.2 and this plan's heading.~~
~~2. Exe name, product name and all user-visible strings; the title without the version (`AppTitle`, test); build script, release workflow, deny rules.~~
~~3. The version line on General and the console's first line (render-preview).~~ (`label_version` in the designer, bottom right above the Open buttons; not rendered: the General tab is only in `MainForm`, which render-preview never draws. Smoke R checks it.)
~~4. Repo links, README, `CLAUDE.md`, gotchas, `SECURITY.md`, issue forms, smoke section R, human-todo (repo rename on GitHub, smoke).~~
~~5. The new icon (waits for the owner's SVG).~~ (`icon\cobra-launcher.svg` for 32 px and up, the simplified `icon\cobra-launcher-small.svg` for 16–24; `tools\build-icon.ps1` renders both with headless Edge into `icon\cobra-launcher.ico`; `ApplicationIcon` and the three `.resx`; `AppIconTests`.)

## Done when
- Build with 0 warnings, format clean, all tests pass, CI green.
- Smoke section **R. Cobra Launcher (v0.8.2)** passed by the owner: Release exe is `cobra-launcher.exe`; title "Cobra Launcher – Elite Dangerous" (and with `[Secondary]`); the version on General and in the console's first line; dialogs say Cobra Launcher (already open, close during a launch, setup title); existing settings, sets and the one-window check still work after replacing the old exe; the new icon in the title bar, taskbar, Explorer and the dialogs; the Steam launch option box shows the new path and works in Steam; the release workflow on an `-rc` tag names the zips `cobra-launcher-…`.
- The public repo renamed on GitHub, the `public` remote updated, README approved.
