# Plan: v0.14, the polish update

Branch `v0.14-polish`. The last version before 1.0: open bugs, small companion app gaps, and one pass over every label and text. Decisions: `docs/decisions/v0.14.md`.

## Scope
The steps below. Steps 7 to 9 come last, together with the owner (owner, 2026-12-22).

## Non-scope
"Log file order around held-back launcher text" and "Unexplained exit" (`docs/known-bugs.md`), new features, restyling (the new UI is 2.0).

## For the builder
- Texts are also in tests (`LaunchCoordinatorTests`, `CodeLayoutTests`, `UpdateCheckTests` and others) and in `README.md`: grep for the old text after each change.
- The profile editor and Add CMDR are designer forms: keep the designer changes minimal (`CLAUDE.md`). Rows of buttons built in code go through `CodeLayout.PlaceRow`, which sizes them to their text.
- JSON field names, folder names and `known-apps.json` ids don't change.
- A changed preset path must keep the old path as a candidate, or everyone who added the app gets it offered again (`KnownApps.NotAdded`).

## Spec
**Words, the same everywhere:** "game folder" (not Elite Dangerous directory or folder), "settings folder" (not config directory), "min-ed-launcher" for that program and "Cobra Launcher" for ours, "closes" for the game ending, "in use" for a set linked in for a launch, "Couldn't". "..." on a button or menu item that opens a dialog asking for something. `→` for our own tabs, `>` only for Steam's menus.

**Dialogs:** Add CMDR and the profile editor get Cancel, Enter and Esc. Add CMDR says CMDR name and Alias, and explains the alias as the setup does. The profile editor's title is Add profile, Edit profile or Clone profile.

**Names:** General's boxes are "Cobra Launcher" and "Game and min-ed-launcher". The bindings pane's first tab is "Main controls" (Elite calls a control's two binding slots primary and secondary). The versions column "Why" is "Reason".

**Texts:** explanations and questions say what the user needs to decide, in one or two short sentences.

## Steps
1. ~~Version, plan, decisions.~~
2. ~~Bugs: the countdown starts a fresh line when something was written after it; arguments with spaces are quoted in the console; a launch ends when min-ed-launcher can't be stopped, and its late output is dropped; a browser is never followed as a companion app; a second failed settings copy keeps its marker.~~
3. ~~Companion apps: "Open folder" in the right-click menu; Odyssey Materials Helper starts through its own launcher, so it updates.~~
4. ~~Dialogs: Add CMDR and the profile editor.~~
5. ~~Labels and messages: the General tab, the Profiles tab, the launch panel, setup, console lines.~~
6. ~~Labels and messages: Bindings, Graphics, viewers and Companion apps.~~
6b. ~~Rename CMDR: the name only, not the alias (owner, 2026-12-22).~~
6c. ~~Profiles and CMDRs: full right-click menus, CMDRs can be moved (owner, 2026-12-22).~~
6d. ~~Console: hide the account's name and email with the tokens (owner, 2026-12-22).~~
6e. ~~Dark mode: the General tab's two dropdowns stay dark (owner, 2026-12-22).~~
7. ~~README: general rewrite, Troubleshooting (with the owner).~~
8. ~~README screenshots (the owner takes them, after step 6).~~
9. ~~VirusTotal scan in `release.yml` (the owner's API key is on the public repo).~~

## Done when
Build, format and tests pass in Debug and Release, and the owner has done smoke AG (`docs/smoke-test.md`) and the scaling pass in `docs/private/human-todo.md`.
