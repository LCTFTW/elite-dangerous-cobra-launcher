# Changelog

Newest first. A version's entry replaces its `docs/plan.md` section on wrap-up.

## v0.2: Modernise (2026-12-08)
Branch `v0.2-modernise`. Decisions: `docs/decisions/v0.2.md`. Devlog: `docs/devlog/v0.2.md`.
- Repo hygiene: `.gitignore`; build output, IDE state and the `.pfx` are no longer tracked.
- SDK-style project on `net10.0-windows`, nullable everywhere, System.Text.Json, no NuGet packages. ClickOnce, `packages.config`, `App.config` and `AssemblyInfo.cs` are gone.
- `AppStore`: one typed store for the three `gui_*.json` files, with atomic saves, safe ids, backups of unreadable files, and tolerance for missing or extra fields. min-ed-launcher's files are never touched. Debug builds use a dev folder; any build takes `--data-dir`.
- Deleting a CMDR is blocked while profiles use it. Profile delete works. Selecting nothing no longer crashes.
- The game folder is detected from Steam, Epic or Frontier installs. The game folder has a Browse button.
- The in-GUI login is removed. `LauncherProcess` streams output, spots min-ed-launcher's login prompt, stops it and tells the user to log in manually.
- Launch state machine: start countdown, auto-restart loop (stops after an error), auto-close, cancel, and a confirmation before closing while running. The console is capped.
- Server status uses a timeout and shows UNKNOWN when it fails.
- min-ed-launcher installer: GitHub release list with a version dropdown, `CompatibleVersion`, async download with progress and an idle timeout.
- Code-review fixes: readable load and save errors, profile editor keeps a missing CMDR or product empty, game folder detection off the UI thread.
- `README.md` and the docs set.

## v0.1: prototype (before 2026-12)
WinForms on .NET Framework 4.8. CMDR and profile management stored as `gui_*.json` in min-ed-launcher's config folder. Launches min-ed-launcher with `/autorun /autoquit /frontier <alias>` plus product/VR/dry-run, streams output into a console tab, and supports auto-launch, auto-close and auto-restart. Shows server status. Can download min-ed-launcher v0.12.2. An in-GUI login was started but never worked.
