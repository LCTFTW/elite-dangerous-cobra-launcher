# Plan: v0.11, the launch out of MainForm

Branch `v0.11-launch-coordinator`. Decisions: `docs/decisions/v0.11.md`. Backlog origin: "v0.11: launch out of MainForm, fake min-ed-launcher" (moved here).

## Scope
- **`LaunchCoordinator`**, a class without UI, runs a whole launch: the wait for the previous launch's companion close, the start countdown, pre-launch companion apps, the set swaps (`OptionsSwapRunner`), parallel companion apps, the min-ed-launcher run (`LauncherProcess`), the restart loop, the end-of-launch companion close, and the auto-close countdown. It reports through events; `MainForm` only shows them.
- **`FakeLauncher`**, a small project in the solution (a `WinExe`: no console window) that stands in for min-ed-launcher and for a companion app in tests.
- **Tests** of `LauncherProcess` and `LaunchCoordinator` against the fake.
- `CLAUDE.md`: the test exception (decision "Tests may start the fake exe"), the new project, the commands.

## Non-scope
- Any UI or behaviour change: texts, order of console lines, button texts, message boxes and timings stay as v0.10 has them. v0.10's smoke test passes unchanged.
- The console itself (`MainForm.Console.cs`: the RichTextBox, following, the in-place countdown, the log file) stays in the form. The coordinator says what to print; the form prints it.
- The Companion apps tab's own Start/Kill buttons and status (`CompanionsPage`); only its "Start for this launch" goes through the coordinator.
- A core class library, UI automation, a fake for the game.

## For the builder
- **Pure move first.** Move code with as few edits as possible, then adapt. Keep every log text identical (the smoke test and users compare them). Check the console output of a launch before and after by reading the code paths, not by running the app (never run it).
- **Tests start processes now, but only `FakeLauncher`.** Never name `MinEdLauncher.exe` in a test, a script or a command (deny rules). Tests get the fake's path from the build output (copied next to the test assembly by a project reference with `ReferenceOutputAssembly=false` or a build target; check it works in CI and in `dotnet test` from the repo root).
- **Real machine state is still off limits.** The launch today calls `OptionsSwap.IsEliteRunning` (reads the real process list) and `CompanionProcesses` (closes processes by exe path). Inject the Elite check (`Func<bool>`), and only let tests close processes whose path is a temp copy of the fake, so a test never touches the owner's running apps. Copy the fake (and its runtime files) into each test's temp folder, so tests running in parallel don't kill each other's processes, or put the process tests in one xUnit collection that doesn't run in parallel. Decide in step 2 and note it in `docs/gotchas.md`.
- **Time.** Countdowns use `Task.Delay(1000)`. Inject the delay (`Func<TimeSpan, CancellationToken, Task>`) so tests don't wait real seconds; the form passes `Task.Delay`.
- **UI thread.** The form runs the launch on the UI thread with `await`, so its state is touched from one thread. Keep that model: the coordinator is called and awaited from the UI thread, raises events on the caller's context, and does blocking work in `Task.Run` as today. `LauncherProcess.Output` already arrives off the UI thread and is marshalled by `appendConsole`; keep that.
- **Message boxes** (why a launch can't start, login required, "No launch is running") stay in the form: the coordinator raises an event or returns an outcome with the text.
- **Auto-close** ends with `this.Close()` in the form: the coordinator raises `AutoCloseRequested`; the form sets `closingByAutoClose` and closes.
- **Things only the form knows** go in as parameters or callbacks: the store, `startedBySteam`, `secondary`, the swap runners, the companion tracker, refreshing the set pages and the companion status after a swap or start.
- Invariants at risk: credentials (the fake never asks for or stores one; its "login prompt" is only printed text), `ArgumentList` for every start, no real min-ed-launcher folder.

## Spec

### FakeLauncher
- Project `FakeLauncher/FakeLauncher.csproj`: `net10.0` `WinExe` (not `-windows`; no console window, decision 2026-12-18; it still writes to redirected pipes), nullable on, no packages, `IsPackable=false`, never published by `build-release.ps1` or `release.yml` (they publish the app project only; check).
- It prints `ARGS: <each argument, |-separated>` first, then follows a script. The script comes from `--fake-script <path>` anywhere in its arguments (tests put it in a profile's extra arguments or a companion app's args): a text file with one command per line:
  - `out <text>` prints a line; `outn <text>` prints without a newline (a login prompt: `outn Username (Email): `)
  - `err <text>` prints a line to stderr
  - `sleep <ms>`
  - `wait` blocks until killed (a long-running game or parallel app)
  - `readkey` waits for a line on stdin ("Press any key to quit..."), ending on EOF
  - `exit <code>` exits with that code (0 at the end of the script otherwise)
- No script: prints the arguments and exits 0.

### LaunchCoordinator
- File `LaunchCoordinator.cs`, `internal sealed class`. One instance per window, made by `MainForm`. Holds what `MainForm.Launch.cs` and the launch parts of `MainForm.Companions.cs` hold today: the launch state, its `CancellationTokenSource`, the started companion paths, the companion close task.
- Main API (names may change in the build if the code argues for it; record it):
  - `Task RunAsync(int profileId, LaunchAccount? account, int startDelay)`, today's `runLaunchAsync`.
  - `void Cancel()`, `LaunchState State`, `bool LaunchedSinceStart`, `bool IsClosingCompanions`.
  - `Task StartForLaunchAsync(CompanionApp app)` for the Companion apps tab.
  - What `FormClosing` needs today (the close prompt and the companion handling on close).
- Events: `Log(string line, bool toLogFile)` for `log`/`appendConsole`, `Output(string text, string logText)` for min-ed-launcher and companion output, `StateChanged(LaunchState)`, the countdown (start, each second with the button text, end), `Notice(string message, string title)` for the message boxes, `AutoCloseRequested`, and `SetsSwapped` / `CompanionsChanged` for the page refreshes.
- Dependencies passed in: `AppStore`, `bool startedBySteam`, `bool secondary`, the swap runners, `CompanionTracker`, `Func<bool> isEliteRunning`, the delay function. The min-ed-launcher path comes from the config as today; tests point the config's game folder and executable at the fake's temp copy.
- `MainForm.Launch.cs` keeps the button click, the button text and the subscriptions; `MainForm.Companions.cs` keeps the tab wiring.

### Tests (new)
- `LauncherProcessTests`: output arrives in order; a login prompt without a newline sets `WasLoginRequired` and kills it; stdin is left open, so a read blocks instead of reading end of input; exit codes; cancel kills the process (not its tree: a game min-ed-launcher started keeps running, as the code says; decision 2026-12-18); hidden tokens are masked in the output.
- `LaunchCoordinatorTests` (temp data folder, the fake as min-ed-launcher, a no-wait delay, `isEliteRunning` from the test):
  - one run, exit 0: states Running → Closing → Idle, the last pair remembered;
  - auto-restart runs again after the delay until cancel; a non-zero exit or a login prompt ends it without a restart; a deleted profile ends it;
  - auto-close raises `AutoCloseRequested` after the countdown; cancel during it doesn't;
  - a missing CMDR, or the Steam account without a Steam start, raises the same `Notice` texts as v0.10 and starts nothing;
  - a pre-launch app (the fake with a script) is waited for and its exit code logged; a parallel app is started and closed after the run once `isEliteRunning` says false, and not while it says true; an already running app is left alone;
  - set swaps: a profile with a bindings set swaps before the run and restores after it (temp game and set folders, as the existing swap tests do);
  - a secondary window swaps no sets and starts no companion apps.
- Every process test has a timeout (e.g. 30 s) and kills what it started in `finally`.

## Steps
~~1. **Set version**: csproj `0.11.0`, this plan, the decisions, `CLAUDE.md` (test exception, `FakeLauncher` in the stack and commands), backlog item moved.~~
~~2. **FakeLauncher and LauncherProcess tests**: the project, the script, the copy into the test output, `LauncherProcessTests`, CI check. Gotcha for parallel process tests.~~
~~3. **LaunchCoordinator: the run loop**: countdowns, runs, restarts, auto-close and the failure notices move from `MainForm.Launch.cs`; companion and swap calls still go back to the form through callbacks for now. Tests for the loop.~~
~~4. **LaunchCoordinator: companion apps and set swaps**: the launch parts of `MainForm.Companions.cs` and the swap calls move in, with the injected Elite check. Tests for companion apps and swaps.~~
~~5. **Thin form and docs**: the form keeps only UI; `docs/architecture.md` (the launch section, `LaunchCoordinator`, `FakeLauncher`), `docs/launcher.md` if anything changed, `docs/gotchas.md`, devlog.~~

## Done when
- Build with 0 warnings, format clean, all tests pass locally and in CI, the new ones included.
- `MainForm.Launch.cs` and `MainForm.Companions.cs` hold only UI code (clicks, texts, subscriptions, message boxes).
- The release zips and Setup contain no `FakeLauncher`.
- Owner smoke test, items unchanged: **D** (launch, cancel, restart, auto-launch, auto-close), **J/K** (sets swapped and restored), **M** (companion apps: pre-launch, parallel, close with the game, "Start for this launch"), **N** (secondary window), **V** (the v0.10 pair) and **C** (log file), with a Debug build and Dry run, plus one real launch.
