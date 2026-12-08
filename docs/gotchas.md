# Gotchas

Traps that already cost time. Add new ones at the bottom: one line of what happens, one line of what to do instead.

- **The config folder is shared with min-ed-launcher.** `%LOCALAPPDATA%\min-ed-launcher` holds its `settings.json`, `cmdrs.json`, `profiles.json`, `cache/`, a log, and the credentials (`.frontier-<alias>.cred`, plus `.cred.old`). Only ever write `gui_*.json`, and only ever read them by explicit name: no wildcards or recursive reads in that folder (the guard hook blocks them).
- **Login prompts have no newline.** `StandardOutput.ReadLine()` blocks forever on `Username (Email): `. Read in chunks.
- **Showing dialogs from `Task.Run`** (v0.1 `askCredentials`) creates them on a non-UI thread. Marshal to the UI thread first.
- **Designer files wire event handlers by name.** Deleting a handler from `MainForm.cs` without deleting the `+=` line in `MainForm.Designer.cs` breaks the build, and the reverse leaves dead code.
- **Running the app can start the real game.** With `autoRun` enabled, launching the GUI starts min-ed-launcher on a real account after the delay. Claude never runs it; the owner smoke-tests with Dry run.
- **Only the .NET 11 SDK is installed** (plus runtimes 6–11, including Desktop 10.0.15). It builds `net10.0-windows` fine. End users without the .NET 10 Desktop Runtime need the self-contained publish.
- **Old .NET Framework output is still in `bin/` and `obj/`.** It's untracked and ignored. The SDK build writes to `bin/<Config>/net10.0-windows/`, so don't run a stale v0.1 exe from `bin/Release/` by mistake.
- **`dotnet format` and legacy brace style.** v0.1 code used `} else {` on one line; `dotnet format` reflows it. Run `dotnet format ed-min-launcher-gui.sln` before committing, not just `--verify-no-changes`.
- **The guard hook is PowerShell 5.1.** No `??`, `?.` or `&&` in `.claude/hooks/guard-git.ps1`. Test changes by piping a JSON payload into it (see `docs/devlog/v0.2.md`, 2026-12-07).
- **Closing min-ed-launcher's stdin makes it read EOF, not wait.** `ReadLine()` returns null and it carries on with a null username or code. Keep stdin redirected and open; the login guard kills it at the prompt.
- **The source files use CRLF line endings.** `sed -i` in Git Bash rewrites them as LF, and the whole file shows up in the diff. Edit with the Edit tool, or check `git diff --stat` after any scripted edit.
- **Plain `xunit.v3` 4.x fails `dotnet test` on the .NET 10+ SDK** ("Testing with VSTest target is no longer supported by Microsoft.Testing.Platform"). The test project uses `xunit.v3.mtp-off` instead; don't swap it back without also opting in to the new runner in `global.json` and changing the documented commands.
- **A bare `/autoquit` doesn't wait for the game.** Since min-ed-launcher 0.11 it quits as soon as the game has started (v0.1 hid this by blocking on the output pipe, which the game inherits; v0.2 exposed it, and auto-close fired mid-game). Pass `/autoquit waitForExit`.
- **Copying only the .exe and .dll from `bin/` gives a ".NET runtime missing" error.** Without `ed-min-launcher-gui.runtimeconfig.json` next to it, the exe doesn't know which shared runtime to use and treats itself as self-contained. Copy the whole `bin/<Config>/net10.0-windows/` folder, or use the `dotnet publish` single-file command from `CLAUDE.md`.
- **Single-file exes have no `Assembly.Location`** (it's empty). Use `AppContext.BaseDirectory` for the exe's folder (the console log does).
- **`Application.ProductVersion` ends in `+<git hash>`** on .NET 8+ (SourceRevisionId). Show `AppVersion.Current`, which strips it.
- **Junctions, not symlinks, for the bindings swap.** A directory symlink needs admin rights or developer mode; a junction doesn't. `Junction` makes them with `DeviceIoControl` (no `mklink`, which would be a started process). `Directory.Delete(junction, recursive: false)` removes only the link; never delete a junction recursively, and check `Junction.IsJunction` first.
- **The game writes into `Options\Bindings` on every start** (`*.binds.backup`, `BindingLoadingErrors.log`), whether or not anything changed. Comparing whole folders would always say "changed"; `OptionsSwap` compares only `*.binds` and `*.start`.
- **`Directory.Move` can't change only the case of a folder name** on Windows (same name). `OptionSets.Rename` goes through a temporary name.
- **A data-bound `ListBox` that is no longer on the form has no items**, even after `DataSource = items` (no `BindingContext`, so nothing binds). Setting `SelectedIndex = 0` then throws "value (0) must be less than 0". This happens to an `await` continuation that runs while the window closes. Pick the index from `list.Items.Count`, not from the source list, and skip the refresh when the wait was cancelled.
- **`Debug.WriteLine` is compiled out of Release builds.** `Program.ShowError` uses `Trace.WriteLine`, so the stack trace reaches the VS Output window in both builds.
- **`FlowLayoutPanel` with `AutoSize` starts at 200x100 and never shrinks** (`AutoSizeMode` defaults to `GrowOnly`). In dark mode it paints an opaque box over whatever is under it. `OptionSetsPage` places its buttons straight on the tab page instead.
