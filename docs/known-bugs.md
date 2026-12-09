# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

## Countdown can fall back to one number after another (found in the v0.3 review)
`MainForm.countdownAsync` updates the number in place through `replaceConsoleTail`, which only works if the countdown is still the last text in the console. `LauncherProcess.RunAsync` stops waiting for output 2 s after min-ed-launcher exits, but the output pumps keep running, and `appendConsole` posts with `BeginInvoke`. Output that arrives late lands after the countdown line, and the countdown then appends ` 29s 28s …` instead. Cosmetic only. Possible fix: wait for the pumps before counting down, or start the countdown on a fresh line when the tail doesn't match.

## Unexplained exit (found in v0.6 testing)
The GUI closed once without an error during the v0.6 smoke test. There's no trace yet (the `MainForm closing` trace line was never collected). If it happens again, note what was on screen and check the VS Output window or a debugger.

## Junction can't be read while another program has it open (external review, 2026-12-09) [v0.7 step 2]
`Junction` opens with share mode 0, so `ReadTarget` returns null while Explorer or anything else has the folder open. `OptionsSwap` then treats its own link as foreign, and `LinkedSet` returns null, so renaming or deleting the linked set isn't refused. `ReadTarget` also doesn't check the buffer bounds.

## Swap reads the junction target twice (found while checking the review, 2026-12-09) [v0.7 step 2]
`recover()` and `restore()` call `GetState()`, then `LinkedSet()!` again. If the second read fails, the `OriginalMissing` branch passes null to `SetFolder` (`ArgumentNullException`, not caught), and the restore branch drops the comparison.

## Option sets can change during a swap (external review, 2026-12-09) [v0.7 step 3]
`GetState`/`LinkedSet` and `OptionSets.SaveCurrentAs`/`Rename`/`Delete` don't take the swap's lock, so a rename can move a set while it's being linked in. The cleanup deletes in `catch` blocks can throw `UnauthorizedAccessException`, which hides the original error and gets past `busy`'s `catch (IOException)`.

## Deleting the last-used profile leaves `LastProfileId` behind (external review, 2026-12-09) [v0.7 step 5]
New ids are max + 1, so after deleting the highest profile the next new profile gets its id and becomes the auto-run target.

## Saves don't handle `IOException` in the UI (external review, 2026-12-09) [v0.7 step 6]
Config handlers, CMDR/profile delete and move, `AddCmdr`, `EditProfile` and the companions switch call the store without catching `IOException`. The user gets "unexpected error", and the control no longer matches the settings.

## Async work continues after the window closes (external review, 2026-12-09) [v0.7 step 7]
`Form1_Load` can start auto-run after `FormClosing`. Install isn't cancelled on close and touches the form after `await`. Clicking Install while the release list loads says "No release is available". Companion Start/Kill can be clicked twice. `UnobservedTaskException` shows a dialog from the finalizer thread. `appendConsole` misses `ObjectDisposedException`.

## Small leaks and cleanups (external review, 2026-12-09) [v0.7 step 8]
Undisposed `AddCmdr`/`EditProfile` dialogs, `manualRuns` and Explorer `Process` objects. An empty game folder opens Explorer at its default. `Controls["groupBox_lauch_options"]` lookup. `MainForm.Companions.cs` missing from the csproj `DependentUpon`. `OptionsKind` is a record with arrays (no live bug: nothing compares kinds as records).

## Layout built in code ignores display scaling (external review, 2026-12-09) [v0.7 steps 9–11]
`OptionSetsPage` places its controls at fixed 100% coordinates. `NamePrompt` and `EditCompanionApp` set autoscaling outside `SuspendLayout` (needs a render to confirm). `FormZoom` doesn't zoom `ListView` columns. The Companion apps button rows may sit too close.

## Saved zoom is limited at the wrong DPI (external review, 2026-12-09) [v0.7 step 12]
`startZoom` limits the saved zoom with the window size at the current monitor's DPI, not the saved monitor's. `OnDpiChanged` corrects the size afterwards, but the zoom can end up smaller than needed.

## Two windows on the same settings overwrite each other (external review, 2026-12-09) [v0.7 steps 13–15]
Each window saves its whole in-memory settings, and both use the same `.tmp` file name. The console log stops when rotation can't move a file the other window holds.

## Launch log hides argument boundaries (found in the v0.3 review)
The `Starting (…) with:` line joins the arguments with spaces, so extra arguments `/novr "a b"` show as `/novr a b`, the same as three arguments. min-ed-launcher gets the right arguments (`ArgumentList`); only the log is ambiguous. Possible fix: quote arguments that are empty or contain whitespace when logging them.
