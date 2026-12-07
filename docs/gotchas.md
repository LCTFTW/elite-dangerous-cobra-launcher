# Gotchas

Traps that already cost time. Add new ones at the bottom: one line of what happens, one line of what to do instead.

- **The config folder is shared with min-ed-launcher.** `%LOCALAPPDATA%\min-ed-launcher` holds its `settings.json` and credentials. Only ever write `gui_*.json`.
- **Login prompts have no newline.** `StandardOutput.ReadLine()` blocks forever on `Username (Email): `. Read in chunks.
- **Showing dialogs from `Task.Run`** (v0.1 `askCredentials`) creates them on a non-UI thread. Marshal to the UI thread first.
- **Designer files wire event handlers by name.** Deleting a handler from `MainForm.cs` without deleting the `+=` line in `MainForm.Designer.cs` breaks the build, and the reverse leaves dead code.
- **Running the app can start the real game.** With `autoRun` enabled, launching the GUI starts min-ed-launcher on a real account after the delay. Claude never runs it; the owner smoke-tests with Dry run.
- **Only the .NET 11 SDK is installed.** It builds `net10.0-windows`, but running a framework-dependent build needs the .NET 10 Desktop Runtime. Self-contained publish avoids that.
- **The old csproj still needs `packages/`.** It's untracked since v0.2 step 3, so a fresh clone needs a NuGet restore in Visual Studio until step 4 switches to `PackageReference`.
- **The guard hook is PowerShell 5.1.** No `??`, `?.` or `&&` in `.claude/hooks/guard-git.ps1`. Test changes by piping a JSON payload into it (see `docs/devlog/v0.2.md`, 2026-12-07).
- **The source files use CRLF line endings.** `sed -i` in Git Bash rewrites them as LF, and the whole file shows up in the diff. Edit with the Edit tool, or check `git diff --stat` after any scripted edit.
