# Known bugs

Remove entries when they're fixed. The plan step that fixes each one is in brackets.

- Launch/edit/delete with nothing selected → `Int32.Parse("")` crash. [v0.2 #8]
- A profile whose CMDR was deleted → NullReferenceException in `buildArgs`. [v0.2 #5, #8]
- `ConfigManager` creates min-ed-launcher's `settings.json` with `[]` if it's missing. [v0.2 #5]
- `gui_settings.json` is reset to defaults unless it has exactly 7 keys. [v0.2 #5]
- New CMDR/profile id = `Count` → collides with or overwrites an existing entry after a delete. [v0.2 #5]
- CMDR delete matches by `alias` (removes the wrong one if aliases repeat), and it's allowed while profiles still use the CMDR. [v0.2 #5, #8]
- The profile "Delete selected" button has no handler. [v0.2 #8]
- Every keystroke in the config textboxes rewrites the file and rebinds all lists. [v0.2 #9]
- The server status call has no error handling: offline startup → unhandled exception. [v0.2 #10]
- Auto-launch on startup ignores the profile's auto-restart. Auto-restart works by recursion, and the `autoAbort` bool leaks between launches. [v0.2 #11]
- Console appends with `Text +=` (O(n²)) and has no cap. [v0.2 #11]
- Closing the form kills a running launcher without asking. [v0.2 #11]
- Arguments are built by string concatenation, so an alias with spaces breaks. [v0.2 #7]
- The credential flow doesn't work (dialog off the UI thread, placeholder `"a\r"` input, `ReadLine` on prompts with no newline). [v0.2 #7: removed]
- The download is synchronous (freezes the UI), has a hard-coded version and no error handling. [v0.2 #12]
