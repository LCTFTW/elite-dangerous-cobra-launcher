# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

- Every keystroke in the config textboxes rewrites `gui_settings.json` (it no longer rebinds the lists). [v0.2 #9]
- The server status call has no error handling: offline startup → unhandled exception. [v0.2 #10]
- Auto-launch on startup ignores the profile's auto-restart. Auto-restart works by recursion, and the `autoAbort` bool leaks between launches. [v0.2 #11]
- Console appends with `Text +=` (O(n²)) and has no cap. [v0.2 #11]
- Closing the form kills a running launcher without asking. [v0.2 #11]
- The download is synchronous (freezes the UI), has a hard-coded version and no error handling. [v0.2 #12]
