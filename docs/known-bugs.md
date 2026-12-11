# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

## A secondary window can log in through Steam (found in the 2026-12-11 review) [v0.8 step 11]
`button_open_secondary_Click` starts the child with the whole environment, so a main window started by Steam passes `SteamAppId`/`SteamGameId` on and the secondary window thinks Steam started it too. A profile with "Use Steam login when started from Steam" then launches there with `/steam`: the Steam account's CMDR, not the profile's.

## The log file can hold login tokens (found in the 2026-12-11 review) [v0.8 step 12]
Tokens are masked where the output is read (`LauncherProcess`), so the log file gets whatever the console shows. With "Hide login tokens" off and the log file on, tokens are written to `console.log`, which contradicts the README.

## The restore check can block the UI thread (found in the 2026-12-11 review) [v0.8 step 13]
`OptionsSwap.RestoreWhenGameClosedAsync` runs its first `recover()` before its first `await`, on the caller's (UI) thread: the process lookup, the folder comparison and, when the original is missing, a folder copy.

## "Start for this launch" can start an app twice (found in the 2026-12-11 review) [v0.8 step 14]
Unlike Start and Kill, the button isn't disabled while it runs, so two quick clicks can both pass the "already running" check.

## The companion list leaks icon bitmaps (found in the 2026-12-11 review) [v0.8 step 14]
`CompanionAppsPage.RefreshList` adds a new bitmap per app to the image list and never disposes it (the image list keeps its own copy), so each refresh leaves GDI objects behind until garbage collection.

## Countdown can fall back to one number after another (found in the v0.3 review)
`MainForm.countdownAsync` updates the number in place through `replaceConsoleTail`, which only works if the countdown is still the last text in the console. `LauncherProcess.RunAsync` stops waiting for output 2 s after min-ed-launcher exits, but the output pumps keep running, and `appendConsole` posts with `BeginInvoke`. Output that arrives late lands after the countdown line, and the countdown then appends ` 29s 28s …` instead. Cosmetic only. Possible fix: wait for the pumps before counting down, or start the countdown on a fresh line when the tail doesn't match.

## Unexplained exit (found in v0.6 testing)
The GUI closed once without an error during the v0.6 smoke test. There's no trace yet (the `MainForm closing` trace line was never collected). If it happens again, note what was on screen and check the VS Output window or a debugger.

## Launch log hides argument boundaries (found in the v0.3 review)
The `Starting (…) with:` line joins the arguments with spaces, so extra arguments `/novr "a b"` show as `/novr a b`, the same as three arguments. min-ed-launcher gets the right arguments (`ArgumentList`); only the log is ambiguous. Possible fix: quote arguments that are empty or contain whitespace when logging them.
