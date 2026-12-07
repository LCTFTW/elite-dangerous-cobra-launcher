# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

- Launch/edit/delete with nothing selected → `Int32.Parse("")` crash. [v0.2 #8]
- A profile without a CMDR, or whose CMDR is missing (only possible with v0.1 data now), → NullReferenceException in `buildArgs`. [v0.2 #8]
- The profile "Delete selected" button has no handler. [v0.2 #8]
- Deleting the last CMDR or profile leaves it visible in the list, because `refreshUiData` only rebinds non-empty lists. [v0.2 #8]
- Every keystroke in the config textboxes rewrites the file and rebinds all lists. [v0.2 #9]
- The server status call has no error handling: offline startup → unhandled exception. [v0.2 #10]
- Auto-launch on startup ignores the profile's auto-restart. Auto-restart works by recursion, and the `autoAbort` bool leaks between launches. [v0.2 #11]
- Console appends with `Text +=` (O(n²)) and has no cap. [v0.2 #11]
- Closing the form kills a running launcher without asking. [v0.2 #11]
- Arguments are built by string concatenation, so an alias with spaces breaks. [v0.2 #7]
- The credential flow doesn't work (dialog off the UI thread, placeholder `"a\r"` input, `ReadLine` on prompts with no newline). [v0.2 #7: removed]
- The download is synchronous (freezes the UI), has a hard-coded version and no error handling. [v0.2 #12]
