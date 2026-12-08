# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

## Countdown can fall back to one number after another (found in the v0.3 review)
`MainForm.countdownAsync` updates the number in place through `replaceConsoleTail`, which only works if the countdown is still the last text in the console. `LauncherProcess.RunAsync` stops waiting for output 2 s after min-ed-launcher exits, but the output pumps keep running, and `appendConsole` posts with `BeginInvoke`. Output that arrives late lands after the countdown line, and the countdown then appends ` 29s 28s …` instead. Cosmetic only. Possible fix: wait for the pumps before counting down, or start the countdown on a fresh line when the tail doesn't match.

## Launch log hides argument boundaries (found in the v0.3 review)
The `Starting (…) with:` line joins the arguments with spaces, so extra arguments `/novr "a b"` show as `/novr a b`, the same as three arguments. min-ed-launcher gets the right arguments (`ArgumentList`); only the log is ambiguous. Possible fix: quote arguments that are empty or contain whitespace when logging them.
