# Plan: v0.9.2 Steam launch option when installed

Branch `v0.9.2-steam-path`, from `main` after v0.9.1. Decisions: `docs/decisions/v0.9.2.md`. Devlog: `docs/devlog/v0.9.2.md`.

## Scope
The Steam launch option (General tab, setup) of a Setup install points at the running exe, `%LOCALAPPDATA%\CobraLauncher\current\cobra-launcher.exe`, not at a stub path that doesn't exist. Non-scope: the installer, the stub's name, shortcuts.

## Steps
~~1. Set version 0.9.2; `AppInstall.LaunchPath()` = `Environment.ProcessPath` (the stub path code and its tests removed); README, gotchas, launcher, architecture, smoke section U.~~

## Done when
Build 0 warnings, format clean, tests pass; smoke section U (owner, after installing v0.9.2 with Setup). The v0.9.2 release notes tell Setup installs of v0.9/v0.9.1 to copy the Steam launch option again (the owner adds it to the draft; generated notes only list commits).
