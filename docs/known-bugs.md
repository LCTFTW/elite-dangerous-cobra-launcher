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
