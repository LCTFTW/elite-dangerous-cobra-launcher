# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

## Countdown can fall back to one number after another (found in the v0.3 review)
`MainForm.countdownAsync` updates the number in place through `replaceConsoleTail`, which only works if the countdown is still the last text in the console. `LauncherProcess.RunAsync` stops waiting for output 2 s after min-ed-launcher exits, but the output pumps keep running, and `appendConsole` posts with `BeginInvoke`. Output that arrives late lands after the countdown line, and the countdown then appends ` 29s 28s …` instead. Cosmetic only. Possible fix: wait for the pumps before counting down, or start the countdown on a fresh line when the tail doesn't match.

## Unexplained exit (found in v0.6 testing)
The GUI closed once without an error during the v0.6 smoke test. There's no trace yet (the `MainForm closing` trace line was never collected). If it happens again, note what was on screen and check the VS Output window or a debugger.

## Launch log hides argument boundaries (found in the v0.3 review)
The `Starting (…) with:` line joins the arguments with spaces, so extra arguments `/novr "a b"` show as `/novr a b`, the same as three arguments. min-ed-launcher gets the right arguments (`ArgumentList`); only the log is ambiguous. Possible fix: quote arguments that are empty or contain whitespace when logging them.

## Log file order around held-back launcher text (found in the v0.8 review)
With "Hide login tokens" off, the console shows min-ed-launcher's text as it arrives, but the log file gets each launcher line only once it's complete (`LauncherOutput`: the log is always masked, and masking needs whole lines). A GUI line written meanwhile (a countdown, a companion start) lands before that launcher text in `console.log`. The console is right; only the log's order differs. Possible fix: flush the held-back text into the log before each GUI line, which needs the output threads and the UI thread to agree on order.

## A failed settings copy can lose profiles after two failures in a row (found in the v0.13.2 review)
`SettingsMigration` (the one-time copy from min-ed-launcher's folder) leaves `gui_migration.pending` when a copy fails halfway and can't be cleaned up. If the next start's first copy fails too, nothing counts as written, so the marker is deleted while the partial copy stays. The start after that takes the folder as complete and shows no profiles or CMDRs. The old files are still in the old folder. Possible fix: on a redo, delete the marker only after a complete copy.

## A cancelled launch can hang when min-ed-launcher can't be stopped (found in the v0.13.2 review)
`LauncherProcess.RunAsync` waits for the exit without a limit after a cancel. If the kill fails (min-ed-launcher runs as administrator), the launch stays "Running" until it exits by itself. Its output pumps also keep running for as long as the game holds the pipes. Possible fix: a limit after the cancel, as `CompanionProcesses.RunPreLaunchAsync` has, and unsubscribing the output after the drain time.

## A browser opened by a companion app can count as that app (found in the v0.13.2 review)
`CompanionTracker` follows what a launcher stub started when the stub exits within 2 minutes. A normal app that opens a browser and closes within that time looks the same: the browser shows as the app "Running" and is closed with it when the game quits. Possible fix: follow only processes from the app's own folder, or leave known browsers out.
