# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

## Unexplained exit (found in v0.6 testing)
The GUI closed once without an error during the v0.6 smoke test. There's no trace yet (the `MainForm closing` trace line was never collected). If it happens again, note what was on screen and check the VS Output window or a debugger.

## Log file order around held-back launcher text (found in the v0.8 review)
With "Hide sensitive information" off, the console shows min-ed-launcher's text as it arrives, but the log file gets each launcher line only once it's complete (`LauncherOutput`: the log is always masked, and masking needs whole lines). A GUI line written meanwhile (a countdown, a companion start) lands before that launcher text in `console.log`. The console is right; only the log's order differs. Possible fix: flush the held-back text into the log before each GUI line, which needs the output threads and the UI thread to agree on order.
