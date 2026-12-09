# Plan: v0.7 hardening and secondary windows

Branch `v0.7-hardening`. Decisions: `docs/decisions/v0.7.md`. Devlog: `docs/devlog/v0.7.md`. Approved by the owner on 2026-12-09.

## Scope
- Fixes for the external review's confirmed bugs (`docs/known-bugs.md`, entries marked v0.7), in order of impact.
- The swap lifecycle moved out of `OptionSetsPage` into a class without UI.
- One layout rule (and helper) for UI built in code. `OptionSetsPage` and the two code-built dialogs follow it. `FormZoom` zooms `ListView` columns.
- Secondary windows (`--secondary`, "Open secondary window"), and a warning when a second main window opens.

## Non-scope
- A UI-free `LaunchCoordinator` for the whole launch (backlog, with the fake min-ed-launcher).
- Everything for the public release (v0.8, backlog "Public release"): license, CI, README rework, installer hardening, update check.
- The two older known bugs (countdown falling back, launch log argument boundaries) and the unexplained exit from v0.6.
- Locks across processes for the swap. Secondary windows never swap, and two main windows only get a warning.

## For the builder
- Read `docs/gotchas.md` first, especially the entries on junctions, `FormZoom`, nested containers and controls added in code.
- **Junctions:** never delete one recursively. Tests create junctions only in temp folders (`TempFolder`). Opening a second handle on a junction in a test needs a P/Invoke `CreateFileW` in the test project. That's fine: it touches only the temp folder.
- **Locking:** `OptionsSwap`'s lock is a `lock (gate)` monitor, which is re-entrant on the same thread. `OptionSets` runs on a worker thread through `busy()`. Never `await` inside the lock.
- **Cleanup in `catch` blocks must not replace the original error:** a best-effort delete catches `IOException` and `UnauthorizedAccessException`, then rethrows the original.
- **Secondary windows must write nothing.** Check every `store.UpdateConfig`/`Save` caller (window zoom on close, `LastProfileId` on launch, game folder detection, the config handlers), and also `ConsoleLog`, the swap recovery at startup and on close, and companion apps. The read-only store is the safety net (it never writes a file). Hiding the tabs and skipping the calls is the main mechanism.
- **Starting the secondary process:** `Process.Start` with `Environment.ProcessPath` and `ArgumentList` (`--secondary`, `--data-dir <the store's folder>`), `UseShellExecute = false`. Dispose the `Process`. Steam's environment is inherited, as it is today.
- Claude never runs the app. Everything in the UI goes into the smoke test; logic gets unit tests.
- Display scaling: render-preview draws at the dev machine's scaling only. 125–175% stays in the owner's smoke test.

## Spec

### Junction reads (fix)
- `Junction` opens a junction for reading with **no access rights** (`dwDesiredAccess = 0` suffices for `FSCTL_GET_REPARSE_POINT`) and `FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE`. Creating a junction keeps its current open.
- `ReadTarget` checks `bytesReturned`, the reparse tag, and that `offset + length` lies inside the returned data. Otherwise it returns null.
- `OptionsSwap` reads the target **once** per decision: `GetState` returns the target with the state, and `recover`/`restore` use that value instead of calling `LinkedSet()` again.

### Swap locking (fix)
- `OptionsSwap.GetState` and `LinkedSet` take the swap's lock.
- `OptionSets.SaveCurrentAs`, `Rename` and `Delete` run their check and their change inside the same lock (through a small `OptionsSwap` method that runs a function under the lock), so a swap can't happen between them.
- Best-effort cleanup (`OptionsSwap.LoadIntoGame` catch, `backUpOriginalOnce`, `OptionSets.SaveCurrentAs` catch, `Junction.Create` catch): a failed delete never hides the original exception.
- `OptionSetsPage.busy` also catches `UnauthorizedAccessException`.

### Swap lifecycle without UI (B1)
- A new class (`OptionsSwapRunner.cs`) holds one `OptionsSwap` and does swap-for-run, the restore after the game closes (with its `CancellationTokenSource`), recovery at startup and recovery on close. Logging goes through an `Action<string>`, and "is the game running" through the existing injected function.
- `OptionSetsPage` keeps the list and buttons and reaches the runner. `MainForm` calls the runner, not the page.
- Behaviour unchanged. Tests cover the runner with temp folders and a fake `isGameRunning`.

### Store and UI errors (fix)
- `AppStore.DeleteProfile` clears `Config.LastProfileId` when it points at the deleted profile.
- `AppStore.Save` writes to a unique temp name (`<file>.<pid>.tmp`) before `File.Replace`.
- One helper in `MainForm` runs a store change, catches `IOException`, shows a warning, and puts the control back to the stored value. It is used by: the config checkboxes, the number box, `saveTextConfig`, the game folder detection save, CMDR and profile delete and move, and the companions switch. `AddCmdr` and `EditProfile` catch it themselves and stay open.

### Async lifecycle (fix)
- `Form1_Load`: after each `await`, stop if the form is closing or disposed, and never start auto-run then.
- The release list is one task in flight: Install awaits it instead of finding "Loading...".
- Install uses a `CancellationTokenSource` that `FormClosing` cancels, and checks for a closed form after `await`.
- Companion Start/Kill: the button is disabled while its action runs, and nothing touches the UI once the page has left the form.
- `TaskScheduler.UnobservedTaskException` only logs (`Trace`), with no dialog from the finalizer thread.
- `appendConsole` also catches `ObjectDisposedException`.

### Disposal and small cleanups (fix)
- `using` for the `AddCmdr`/`EditProfile` dialogs, `manualRuns` disposed with the page, and the Explorer `Process` disposed in both `openInExplorer`s.
- "Open game folder" with an empty or missing game folder shows a message.
- `groupBox_lauch_options` becomes a designer field (minimal designer change), replacing the `Controls[...]` lookup.
- `MainForm.Companions.cs` is added to the csproj `DependentUpon` list.
- `OptionsKind` becomes a sealed class (no record equality over arrays).

### Layout for UI built in code (C1)
- A static helper (`CodeLayout.cs`) with the scale factor taken from a designer control (actual width / designed width) and a method that scales a container's code-built children by it. `CompanionAppsPage` and `EditProfile.addCompanionGroup` switch to it.
- `OptionSetsPage` lays out at 100% units and scales with the helper.
- `NamePrompt` and `EditCompanionApp` follow the dialog pattern (Suspend, autoscale, controls, Resume). First render each at the dev machine's scaling, and note in the devlog what the render showed.
- Gotchas: the entry "Controls added in code after `InitializeComponent`…" is rewritten as this rule.
- Unit tests: building `OptionSetsPage` and `CompanionAppsPage` in a host whose designer control is 1.0× and 1.5× its designed width leaves no overlapping controls inside the page.

### Zoom (fix)
- `FormZoom` snapshots `ListView` column widths and scales them with the zoom. Test in `FormZoomTests`.
- The two button rows on the Companion apps tab get a clear gap (measure after the zoom fix; render).
- `startZoom` limits the saved zoom with the size the window will have on the saved monitor's DPI, not the current one. Owner check with two monitors at different scaling.

### Secondary windows
- `StartupArgs.cs` parses `--data-dir <folder>` (as today) and `--secondary`. Other arguments, such as Steam's, are still ignored. Unit tests.
- `AppStore` gets a read-only mode: changes stay in memory, and nothing is ever written (no saves, no `.bak` repair files). The repair messages still show. Unit test: a read-only store writes no file.
- A secondary window:
  - Title: `ED Launcher v<version> [Secondary]` (plus the `[DEV: …]` marker as today).
  - Shows the profile list, LAUNCH/Cancel and the Console tab. The Configuration and Companion apps tabs are removed before `OnLoad`, so `FormZoom` doesn't snapshot them.
  - No auto-run, no swap recovery at startup or close, no bindings or graphics swap for its launches (the console says so once per launch when the profile has a set), no companion apps, no console log file, no window zoom or position saved, no `LastProfileId` saved.
  - Launching, auto-restart and auto-close work as in the main window.
- Main window: Configuration → General gets an "Open secondary window" button that starts the exe as described under "For the builder". A failed start shows a message.
- A main window holds a named mutex (`Local\ed-min-launcher-gui-<hash of the settings folder>`). When it's already held, a warning appears before the window opens: "Another ed-min-launcher-gui window is already open with these settings. Changes in two windows can overwrite each other. To launch a second account, use 'Open secondary window' in the first window." After OK the window opens normally. Secondary windows don't take the mutex.
- `ConsoleLog` opens with `FileShare.ReadWrite | FileShare.Delete`. If rotation fails, it keeps appending without rotating and doesn't give up the log.
- README: the "second account" sentence in Bindings sets and a short "More than one account at once" section.

## Steps
~~1. Set version 0.7.0 and this plan's heading.~~
~~2. Junction reads: share modes, no access rights, bounds checks, target read once in `OptionsSwap` (`JunctionTests`: second open handle, malformed data; `OptionsSwapTests`).~~
~~3. Swap locking and best-effort cleanup (`OptionsSwapTests`, `OptionSetsTests`: the original error survives a failed cleanup; a change waits while the lock is held).~~
~~4. Swap lifecycle into `OptionsSwapRunner` (B1), with tests.~~
~~5. `AppStore`: clear `LastProfileId` on delete, unique temp name (`AppStoreTests`).~~ Also: a new profile never takes the id a stale `lastProfileId` holds.
~~6. UI save helper and `IOException` handling in the dialogs (smoke items).~~ Text boxes keep what was typed when their save fails (no revert), so the user can try again.
~~7. Async lifecycle fixes (smoke items: close during startup and during Install).~~
~~8. Disposal and small cleanups.~~
~~9. `CodeLayout` helper, `OptionSetsPage` layout, no-overlap tests, gotchas rule.~~
~~10. `NamePrompt` and `EditCompanionApp` dialog pattern (render first).~~
~~11. `FormZoom` `ListView` columns and the Companion apps button rows (`FormZoomTests`).~~
~~12. `startZoom` on a monitor with different scaling.~~
~~13. `StartupArgs` and the read-only `AppStore` (tests).~~
~~14. Secondary window mode and the "Open secondary window" button (smoke section N).~~
~~15. Main-window mutex warning, `ConsoleLog` sharing and rotation fallback (`ConsoleLogTests`), README.~~

## Done when
- Build with 0 warnings, format clean, all tests pass. Each step's tests are listed above.
- `docs/known-bugs.md` has no v0.7 entries left. The two older bugs and the unexplained exit stay.
- Smoke test, by the owner:
  - New section N (secondary windows): open one and two secondary windows; both launch different CMDRs with Dry run; no settings, swap or log file changes (check `gui_*.json` timestamps); the title shows `[Secondary]`; the second normal start shows the warning.
  - J/K: swap with "Open game folder" left open in Explorer during a launch and its restore.
  - Bindings, Graphics and Companion apps tabs, and both code-built dialogs, at 125% and 150% display scaling, and the window zoom at 75% and maximum.
  - Close the window during startup, during Install, and right after Start/Kill on the Companion apps tab.
  - D (launch) and B (CMDRs and profiles) quickly again, because of the save helper.
