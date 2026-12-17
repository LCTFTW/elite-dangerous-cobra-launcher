# Contributing

Thanks for your interest. This is a small hobby project, so replies may take a while.

## Before you start
- For anything bigger than a small fix, open an issue first so we can agree on the approach.
- Windows only: C# / WinForms on .NET 10 (`net10.0-windows`), one NuGet package in the app (Velopack, for install and updates; `vpk` is a local tool in `dotnet-tools.json`, run `dotnet tool restore`). The test project uses xUnit.
- The launcher never handles Frontier credentials. Logins stay in min-ed-launcher; please don't add password dialogs or anything that reads its login files.

## Build and test
Needs the .NET 10 SDK or newer.
```
dotnet build ed-min-launcher-gui.sln -c Release      # must finish with 0 warnings
dotnet format ed-min-launcher-gui.sln --verify-no-changes
dotnet test ed-min-launcher-gui.sln
```
Release files (both zips, Setup and the update package): `powershell -ExecutionPolicy Bypass -File build-release.ps1` (output in `dist\<version>\`).

GitHub Actions runs the same three checks on every push and pull request.

## Pull requests
- One topic per pull request, with a short description of what changes for the user.
- New logic without UI gets unit tests. Tests must not touch real machine state: use temp folders and pass paths in, never `%LOCALAPPDATA%\min-ed-launcher`, the registry or real game folders.
- Existing `gui_*.json` settings files must keep loading: don't rename JSON fields.

## Project docs
Much of this project was built with AI assistance, and the working notes are public:
- `CLAUDE.md`: the rules the project follows (also read by Claude Code).
- `docs/architecture.md`, `docs/data.md`, `docs/launcher.md`: how it works.
- `docs/gotchas.md`: traps that already cost time.
- `docs/smoke-test.md`: the manual test checklist.
