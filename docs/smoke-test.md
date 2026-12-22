# Smoke test (manual, owner)

Covers what the unit tests can't: UI, processes and real installs. Turn on **Dry run** unless an item says otherwise. Note results in the current devlog or tell Claude.

Use the **Debug build** (`ed-min-launcher-gui\bin\Debug\net10.0-windows\cobra-launcher.exe`): it keeps its data in `%LOCALAPPDATA%\ed-min-launcher-gui-dev` (title shows `[DEV: ...]`), so your real CMDRs and profiles aren't touched. Section A is the exception: it checks the real files, so use the Release build there, after backing up the three `gui_*.json` files. min-ed-launcher's logins are shared in both cases.

## A. Data safety
- [ ] Record the hash of `%LOCALAPPDATA%\min-ed-launcher\settings.json` (`Get-FileHash`). Use the app for a while, close it, and check that the hash hasn't changed.
- [ ] Existing `gui_settings.json` / `gui_cmdrs.json` / `gui_profiles.json` from v0.1 load with all values intact.
- [ ] Add an unknown key to `gui_settings.json` by hand: the app starts and the settings are kept.

## B. CMDRs and profiles
- [ ] Add 2 CMDRs, delete the first, add another: no duplicate or overwritten entries.
- [ ] Deleting a CMDR that a profile uses asks first and names the profile (v0.10: it gets no preferred CMDR and launches with the selected one).
- [ ] Add, edit and delete a profile (including the Delete button).
- [ ] With nothing selected, Launch / Edit / Delete show a message and don't crash.
- [ ] (v0.4) Configuration → Profiles: ▲ and ▼ next to Edit move the selected profile, the selection follows it, and the launch list above shows the same order. First ▲ and last ▼ do nothing. The order is still there after restarting the GUI.
- [ ] (v0.7) Saves that fail: in the dev folder, make `gui_settings.json`, `gui_profiles.json` and `gui_cmdrs.json` read-only (Properties → Read-only). Tick Dry run: a warning, and the box goes back. Add a profile and press Save: a warning, and the editor stays open with your input. Add a CMDR: same. Delete a profile and move one: a warning each, the list unchanged. Never the "unexpected error" box. Clear Read-only afterwards.
- [ ] (v0.7) Launch a profile, delete it, add a new profile: the new one is not selected for auto-launch (restart with auto-launch on: "no last launched profile").

## C. Config tab
- [ ] Typing in the textboxes doesn't lag or jump the selection. Values persist after a restart.
- [ ] The game dir browse button works. With an empty `gameDir`, auto-detect finds the install.
- [ ] (v0.4) "Write the console to a log file" is off by default. Turn it on, do a dry run: `launcher_gui_logs\console.log` next to the exe has a `==== <date time> Launch: <profile> ====` line and the same output as the console, with `ServerToken [hidden] [hidden]`. "Open log folder" opens that folder. With a countdown (e.g. auto-close), the log has one line for it (`Closing in 30s`, or `..., cancelled at 12s`), not only the first number. Turn it off, dry run again: nothing is added.
- [ ] (v0.3) Colour mode: switch to Dark; the console says it applies on the next start. Restart: the GUI is dark, and PROFILE, SERVER STATUS and every other label are readable (also in the profile editor). Same for Light. System follows the Windows setting.

## D. Launch
- [ ] A dry-run launch shows the args and streams output live. The button turns into Cancel and back.
- [ ] (v0.3) With a logged-in CMDR, the dry run's game command line shows `ServerToken [hidden] [hidden]`. Untick "Hide login tokens in the console": the next dry run shows the real values. Tick it again.
- [ ] (v0.3) Profile editor: type `/novr "a b"` in Extra arguments, save, reopen: the text is kept. A dry run's Starting line ends with `/novr a b` (after the product). Clear the field again.
- [ ] Cancel during the countdown and while running: both stop cleanly.
- [ ] (v0.3) Countdowns (auto-launch, restart, auto-close) are one line whose number counts down in place (`Closing in 30s` ... `0s`), not a row of numbers. Cancelled, the line keeps the last number and the cancel message follows on its own line.
- [ ] Auto-launch on startup picks the last profile (v0.10: and the last CMDR, see V). Auto-close closes the app after the delay.
- [ ] (v0.3) Real launch with auto-close on: after `Launching ...` min-ed-launcher keeps running (no `min-ed-launcher exited`), the button stays CANCEL while the game runs, and after you quit the game the log shows `Shutdown <product>` and only then the auto-close countdown.
- [ ] Profile with auto-restart: it relaunches after the delay, and Cancel ends the loop. When min-ed-launcher exits with an error, it is not restarted.
- [ ] Closing the window while running asks for confirmation first.

## E. Not logged in
- [ ] Use a CMDR alias that has never logged in: the process stops, the "log in manually" message appears, and nothing hangs.
- [ ] (v0.3) That alias shows `(not logged in)` in the Profiles tab's CMDR list (the CMDRs tab before v0.13.1); aliases that are logged in don't. Log it in manually with min-ed-launcher in a terminal, switch back to the GUI: the marker is gone without a restart.

## F. Network
- [ ] Start with the network off: server status shows UNKNOWN, no crash.

## G. Download
- [ ] Opening the Configuration tab fills the version dropdown (first entry "Latest (vX)" or "Latest compatible (vX)", then all releases). "Installed: ..." shows the installed version.
- [ ] Installing a selected version puts `MinEdLauncher.exe` into the game dir (replace prompt works), shows progress in the console, and the UI stays responsive. "Installed: ..." updates.
- [ ] With the network off: the dropdown shows "(offline)" after Refresh, and Install says no release is available, without a crash.
- [ ] (v0.7) Open Configuration and press Install at once, while the dropdown still says "Loading...": it waits for the list and installs (or asks to replace), no "No release is available". Same right after Refresh.
- [ ] (v0.7) Close the window during an Install (pick an old, big release): it closes without an error box, and `MinEdLauncher.exe` in the game folder is either the old one or complete (it still runs).
- [ ] (v0.7) With auto-launch on, close the window right after starting it, before the server status shows: no launch starts and no error box.

## H. Steam login (v0.3)
Steam launch options: `"<path>\cobra-launcher.exe" %command%`.
(Reworked in v0.10: the Steam account is its own entry in the CMDR list; the per-profile checkbox is gone.)
- [ ] (v0.10) The profile editor has no Steam checkbox; its "Preferred CMDR" offers "Steam account", which saves and reloads.
- [ ] Started from a desktop shortcut: the console says nothing about Steam, the CMDR list has no "Steam account", and every CMDR's dry run shows `/frontier <alias>` and `(Frontier login)`, also with a profile that had the old Steam tick.
- [ ] Started from Steam: the console says "Started by Steam: the Steam account is at the top of the CMDR list." The Steam account's dry run shows `/steam` and `(Steam login)`, and min-ed-launcher logs in via Steam. A CMDR still shows `/frontier <alias>`.
- [ ] Real launch from Steam with the Steam account (Dry run off): `tasklist /m GameOverlayRenderer64.dll` lists `EliteDangerous64.exe`, and Shift+Tab opens the overlay.

- [ ] (v0.10) A profile whose Preferred CMDR is "Steam account": started from Steam, clicking it selects the Steam account. Started from a desktop shortcut, clicking it leaves the CMDR selection as it is.

## I. Release exes (v0.4)
Build with `build-release.ps1`, then copy each exe on its own into an empty folder (a PC without the .NET 10 Desktop Runtime is best for the standalone one).
- [ ] `standalone\cobra-launcher.exe` starts, the title is `Cobra Launcher – Elite Dangerous`, and Configuration → General shows `Cobra Launcher v<version>` (no `+` hash).
- [ ] `needs-dotnet10\cobra-launcher.exe` starts where the runtime is installed. Without it, Windows shows the "install .NET" message instead of crashing.
- [ ] Both show your real profiles and CMDRs (the real settings folder, no `[DEV: ...]` in the title).

## J. Bindings sets (v0.4)
Before starting: copy `%LOCALAPPDATA%\Frontier Developments\Elite Dangerous\Options\Bindings` somewhere safe by hand. A Debug build keeps its sets in `%LOCALAPPDATA%\ed-min-launcher-gui-dev`, a release exe in `...\ed-min-launcher-gui`; the game's folder is the real one either way.
- [ ] Configuration → Bindings → **Save current bindings as** "Test": the set appears in the list ("no profile uses it"), **Open sets folder** opens the folder with all sets, **Open game folder** opens the game's `Options\Bindings`; the Test folder in the sets folder has the `.binds` files without `*.backup` or `.log` files.
- [ ] Bad names are refused with a message: empty, `a/b`, `CON`, the name of an existing set in other case.
- [ ] Edit a profile: the Bindings dropdown has "Don't switch" and Test. Pick Test, save; the Bindings tab now lists the profile next to Test.
- [ ] **Dry run** launch of that profile: the console shows "first switch ... backed up once", "using set Test", then after min-ed-launcher exits "set Test unlinked". Afterwards `Options\Bindings` is a normal folder again, there is no `Bindings.edgui-original`, and `backups\original-bindings-<time>` exists once.
- [ ] **Real launch** (Dry run off) of that profile: while the game runs, `Options\Bindings` is a link (Explorer shows a shortcut arrow; `dir` shows `<JUNCTION>`) and the Bindings tab marks Test "linked in". In game, change one binding and save, then quit. The console says "set Test was changed in game; the previous version is in ...", the Test set has the change, and the game's own `Bindings` doesn't.
- [ ] Start the game again with a profile set to "Don't switch": it has its own (unchanged) bindings.
- [ ] Launch a profile with a set while Elite is already running (second account): the console says Elite is already running and nothing is switched; the launch goes ahead.
- [ ] Close the GUI while the game runs with a set linked in, quit the game, start the GUI: the console says the set was unlinked, and `Options\Bindings` is the game's own again.
- [ ] With Elite closed, change a binding in the Test folder's copy (or save a second set from different bindings), select it, **Load into game**, answer Yes: the console names a backup in `backups\game-bindings\<time>`, and the game's `Options\Bindings` now has the set's `.binds` (the old ones are in the backup). With Elite running, Load is refused with a message.
- [ ] Rename Test while no game runs: the profile follows the new name. Delete is refused while a profile uses the set.
- [ ] Layout: Save current and Load into game are the first two buttons, Rename next to them (on the Bindings tab then View controls), Delete on the right; Open sets folder and Open game folder on a second row (on the Bindings tab then View active controls). No button text ends in "..." (v0.12).
- [ ] Layout with Windows display scaling at 125% and at 150% (sign out and in after changing it), Bindings and Graphics tabs: the two button rows, the explanation and the list don't overlap, no button text is cut off, and the list ends inside the tab. (v0.7)

## K. Graphics sets (v0.4)
Before starting: copy `Options\Graphics` somewhere safe by hand (same folder as J).
- [ ] Configuration → Graphics looks like the Bindings tab. **Save current graphics settings as** "Flat": the Flat folder has `Settings.xml`, `DisplaySettings.xml` and the game's other graphics files.
- [ ] Edit a profile: the Graphics dropdown sits under Bindings, with "Don't switch" and Flat. Pick Flat for one profile and a bindings set too.
- [ ] **Dry run** launch: the console shows both "Bindings: ... using set" and "Graphics: ... using set" lines and both are unlinked afterwards. `backups\original-graphics-<time>` exists once.
- [ ] **Real launch**: change a graphics setting in game (e.g. a quality preset), quit. The console says set Flat was changed, the Flat set has the change, the game's own `Graphics` doesn't.
- [ ] **Load into game** on the Graphics tab with Elite closed: the game's `Options\Graphics` now has the set's files, the old ones are in `backups\game-graphics\<time>`.

## M. Companion apps (v0.6)
Debug build, dry run on unless an item says otherwise. Use two harmless test programs (for example `notepad.exe` copied to a folder of its own, and a small console program or `cmd.exe` copy for pre-launch).
- [ ] New data folder: the Companion apps tab sits between Console and Configuration; the switch is off. Add a parallel app: it shows with its icon and name (from the exe), and the switch turns on. Switch it off, add a second app: it stays off. Switch it on again.
- [ ] Add, Edit (and double-click), Move up/down, Remove (asks, names the profiles using it): the list and `gui_companions.json` follow. A removed app is no longer ticked in any profile.
- [ ] Status column: Running / Not running within about 2 s of starting or closing the program by hand; Missing exe after renaming it.
- [ ] Start a pre-launch app that waits (`cmd.exe` copy with `/k`) from the tab, then close the GUI: the `cmd` process is gone (Task Manager).
- [ ] Start: starts it; again while running: says it's already running.
 Kill: asks, then closes every copy (also one you started yourself). Kill is greyed out unless the selected app's status says Running.
- [ ] Kill a copy started as administrator (right-click, Run as administrator), from a GUI that isn't: the console says it couldn't close the process (access denied) and that it's still running, not "Closed"; no error dialog, the GUI keeps working.

- [ ] Profile editor: a new profile has the default-on apps ticked and the switch on. On an existing profile, ticking the switch with nothing ticked ticks the default-on apps. With the global switch off, the note shows. The product folder box shows the detected folder as grey text for each game; Browse fills it.
- [ ] Launch (dry run) with a pre-launch and a parallel app ticked: the console shows the pre-launch run with `[name]` lines and its exit code, then the parallel start, then min-ed-launcher. After the dry run the parallel app with "close when the game quits" closes; one without it stays.
- [ ] Auto-close on with a delay of 0, dry run with a close-on-quit parallel app (one that asks before closing, like Notepad with unsaved text, makes it take about 5 s): the app is closed before the GUI closes. Without auto-close, clicking X during that close doesn't ask "min-ed-launcher is still running".

- [ ] Cancel a dry run after its close-on-quit app started (Notepad with unsaved text, so its close takes about 5 s), then press Launch at once: the console says it waits for the close, then the new launch starts the app again and closes it at its own end. It's never "already running, left alone".
- [ ] The parallel app already running before the launch: "already running, left alone", and it's not closed afterwards.
- [ ] Cancel during a pre-launch app that waits (for example `cmd.exe` with `/k`): it's ended and the launch stops.
- [ ] Cancel during a pre-launch app that needs admin (accept the UAC prompt; skip if you have none) while it still runs: the console says it couldn't close the process and couldn't stop the app, and the launch ends within about 5 s.
- [ ] Real launch (dry run off) with a close-on-quit app: it stays while the game runs (status "Running (started by launch)"), and closes within about 5 s after quitting the game. Closing the GUI while the game runs: the confirmation mentions companion apps, and the app keeps running.
- [ ] Start for this launch: enabled only during a launch; the app started that way closes with the game if it has "close when the game quits". A pre-launch app (switched from parallel with the tick on) started that way stays running after the launch.
- [ ] A `{productDir}` app: the console shows the real product folder in its arguments. With a product folder override that doesn't exist, the app is skipped with a console line.
- [ ] An exe that needs admin (if you have one): a UAC prompt appears, and the console says it was started through Windows.
- [ ] ED-UP (if installed): the tab shows "ED-UP found" and Add ED-UP; the dialog is pre-filled (pre-launch, default on, `--update --install --dir "{productDir}"`). A launch runs it first: note what the console shows, whether a message box appears and waits, and its exit code.
- [ ] Zoom at about 150%: the tab and the companion dialog are zoomed; nothing clipped. Dark mode: readable.
- [ ] (v0.7) The list's columns zoom with the window (at 75% and 150% the headers fit as at 100%). Widen a column by hand, then zoom: it keeps its widened share. The Add…Move down buttons and the Start / Start for this launch / Kill buttons read as two separate groups.
- [ ] (v0.7) Start and Kill grey out while they work: double-clicking Start starts the app once; Kill can't be pressed again while it waits for the app to close. Close the window while a pre-launch app started with Start runs: no error box.

## L. Window zoom (v0.5)
Debug build is fine. Close the GUI between items that restart it.
- [ ] Drag each edge and each corner: the window keeps its shape, the contents zoom while you drag, and any flicker doesn't bother you.
- [ ] Shrink as far as it goes: it stops at 75%, text still readable. Grow: it stops when the window fills the screen (taskbar not covered).
- [ ] Shrink, grow and go back to the start size several times: the layout doesn't drift (gaps and alignment as before).
- [ ] Every tab (Console; Configuration: General, Profiles, CMDRs, Bindings, Graphics) at about 75% and about 150%: nothing clipped or overlapping that isn't also at 100%. Once in light and once in dark mode. The console text zooms too. With the console full enough to scroll: zoom in and out, and switch to another tab and back while output arrives. The newest line stays visible at the bottom each time. With no output arriving: select some console text, switch to another tab and back (the selection stays); scroll up and zoom (the view isn't jumped to the end).

- [ ] The maximize button is disabled; double-clicking the title bar does nothing.
- [ ] Close and start again: same size and position.
- [ ] Close, set `windowLeft` to 99999 in `gui_settings.json` (dev folder), start: it opens at the default position, fully on screen. With Windows display scaling at 150% on a 1080p screen and `windowZoom`/`windowLeft`/`windowTop` removed: it opens fitting the screen.
- [ ] Aero Snap (drag the title bar to a screen edge) and Win+arrow keys: the window ends up at its own shape, not stretched, with the layout matching.
- [ ] Only with two monitors at different scaling: move the window across. It stays at the same zoom, the layout isn't double-sized or tiny, and text is sharp.
- [ ] (v0.7) Only with two monitors at different scaling: zoom the window large on the monitor that is **not** the main one, close, start. It opens there at the same zoom (not smaller), fully on screen.
- [ ] At a zoom other than 100%: Add CMDR, Add/Edit profile and Bindings → Rename open at the same zoom, centred on the main window.
- [ ] (v0.7) At 100% zoom: Bindings → Save current bindings as and Companion apps → Add... are a little larger than before (like Add CMDR); nothing clipped or overlapping. Again with Windows display scaling at 125% and at 150%.

## N. Secondary windows (v0.7)
Debug build is fine (both windows use the dev folder). Needs two CMDRs that are logged in. Before starting, note the "Date modified" of every `gui_*.json` in the data folder and of `Options\Bindings` and `Options\Graphics`.
- [ ] Configuration → General → **Open secondary window**: a second window opens, titled `Cobra Launcher – Elite Dangerous [Secondary]` (plus `[DEV: …]` in Debug). It has only the Console tab next to the profile list, LAUNCH and the server status; no Configuration or Companion apps tab. The console says it only launches. It doesn't open exactly on top of the main window.
- [ ] Click it again: a third window opens the same way.
- [ ] With **Dry run** on: launch one CMDR's profile in the main window and another CMDR's profile in a secondary window. Both run; each console shows only its own output.
- [ ] (v0.10) The secondary window has the CMDR list (never "Steam account", even when the main window was started by Steam) and the profile list, and Launch as the only right-click item on both; its launch summary ends with "secondary window: no sets or companion apps". Launching there doesn't change which pair the main window starts on next time.
- [ ] A profile with a bindings or graphics set, launched in the secondary window: the console says the set isn't switched in; `Options\Bindings` stays a normal folder (no link). A profile with companion apps: none start from the secondary window.
- [ ] Auto-restart and auto-close (if the profile or settings use them) work in the secondary window as in the main one.
- [ ] Close the secondary windows (one while it runs a launch: it asks first). Afterwards the `gui_*.json` dates and the `Options` folders are unchanged by them, and no log file was written by them (check `launcher_gui_logs` with "Write the console to a log file" on).
- [ ] Close the main window and start the exe twice normally: the second start warns that another main window is already open and suggests "Open secondary window"; after OK it opens normally.

## O. Public release (v0.8)
(Names as of v0.8; since v0.8.2 the exe is `cobra-launcher.exe` and the name Cobra Launcher, see R.)
Use a Release exe (the release zip or `build-release.ps1`), not a Debug build: Debug keeps its own `-dev` folder.
- [ ] Settings move: before the first start, note the dates of the four `gui_*.json` files in `%LOCALAPPDATA%\min-ed-launcher`. Start v0.8: the console says the settings were copied, and the profiles, CMDRs, companion apps and settings are all there. `%LOCALAPPDATA%\ed-min-launcher-gui` now has the four files; the old ones are unchanged (same dates), and so are min-ed-launcher's own files there.
- [ ] Restart v0.8: no copy message. Change a setting, restart: it's kept (read from the new folder).
- [ ] The CMDR list still shows "(not logged in)" only for CMDRs without a stored login.
- [ ] The old v0.7 exe still starts with the old settings (without the change you just made).
- [ ] Rename: the exe is `elite-dangerous-advanced-launcher.exe`, the title says `ED Advanced Launcher v0.8.0`, and the boxes say ED Advanced Launcher (start it twice: "already open"; close during a launch: "Close ED Advanced Launcher").
- [ ] Bindings and graphics sets from v0.7 are all listed, and a dry run with a set switches it in and out as before.
- [ ] Steam launch option with the new name (`"<path>\elite-dangerous-advanced-launcher.exe" %command%`): "Started by Steam", and a Steam-compatible profile's dry run shows `/steam`.
- [ ] Configuration → Install a min-ed-launcher version: the download works (GitHub accepts the new User-Agent).
- [ ] Release workflow: push a tag `v0.8.0-rc1` to the dev repo. The Release action passes, and a draft prerelease "ED Advanced Launcher v0.8.0-rc1" has both zips and `SHA256SUMS.txt`; `Get-FileHash` of a downloaded zip matches its line. Delete the draft and the tag afterwards. (The attestation is checked on the first public release: `gh attestation verify <zip> --repo LCTFTW/elite-dangerous-advanced-launcher`.)
- [ ] CI: the CI action is green on the pushed branch.

## P. Review fixes (v0.8)
Debug build is fine unless an item says otherwise.
- [ ] (step 11) Start the launcher from Steam (launch option), then Configuration → General → Open secondary window. The secondary window does **not** say "Started by Steam". A dry run there of a profile with "Use Steam login when started from Steam" shows `/frontier <alias>` and `(Frontier login)`; a Steam account profile refuses with "Steam account profiles launch only from a main window started by Steam." The same profiles in the main window still show `/steam`.
- [ ] (step 12) General → "Hide login tokens in the console (the log file always hides them)" **off**, "Write the console to a log file" on. A dry run: the console shows the tokens; the new lines in `console.log` show `[hidden]` in their place, and the rest of the output (and its order with the GUI's own lines) matches the console. With the setting on, both show `[hidden]`.
- [ ] (step 13) A dry run of a profile with a bindings set: after it ends, the console says the game's own bindings are back (as before), and the window stays responsive meanwhile (drag it, switch tabs).
- [ ] (step 14) During a dry run with companion apps on, select a parallel app that isn't running and double-click "Start for this launch" quickly: it starts once (one process, one console line); the button is greyed while it starts and comes back while the launch still runs. After the launch ends it stays greyed. The app list still shows each app's icon after several refreshes (switch tabs, add and remove an app).
- [ ] (step 15) The Configuration tab reads "CMDRs". The main window, Add CMDR and Add/Edit profile look and behave as before (labels, the launch options box, auto-close after a dry run with "Auto close" on).
- [ ] (step 16) Messages still appear over the main window: Companion apps → Edit... with nothing selected; Bindings → Open folder (Explorer opens the folder); Companion apps → Add ED-UP is offered only when ED-UP isn't in the list yet.
- [ ] (step 17) With one main window open, start the exe again with `--data-dir <some empty folder>`: it warns "Another ED Advanced Launcher main window is already open..." and opens after OK. A Debug and a Release exe open together without the warning. Debug build with "Write the console to a log file" on and the exe folder read-only (or the log folder blocked): the log goes to `%LOCALAPPDATA%\ed-min-launcher-gui-dev\launcher_gui_logs`, not the Release folder. "Install a min-ed-launcher version" still works.
- [ ] (step 18) Every delete asks first, with No as the default (Enter or Esc cancels): Configuration → Profiles → Delete ("Delete profile <name>? This can't be undone."), Bindings/Graphics → Delete, Companion apps → Remove (both end with "This can't be undone."). No deletes nothing.
- [ ] (step 18) Delete a CMDR that two profiles use: the question names both profiles and says the stored login stays. Yes: the CMDR is gone; both profiles show no CMDR in Edit, and launching one says it has no CMDR. Pick a CMDR in Edit: it launches again. Add a new CMDR: the two profiles still have none. Add the deleted alias back as a CMDR: it isn't marked "(not logged in)" (min-ed-launcher kept its login).
- [ ] (step 19) Add CMDR refuses, with a short message titled "Add CMDR": an empty name or alias (spaces only too), an alias with a space, with `\ / : * ? " < > |`, `.` or `..`, and an alias that exists in another casing. A valid one is added. Add/Edit profile refuses an empty name and a name another profile has (any casing); saving an existing profile with its name unchanged still works, also when another profile has the same name.
- [ ] (step 20) Launch tab: right-click a profile → Launch, Edit..., Clone...; the clicked profile gets selected first. Right-click below the last profile: no menu. Launch starts it (greyed during a launch); Edit opens the editor on it; double-click a profile opens Edit too. The menu text follows the window zoom.
- [ ] (step 20) Clone (menu, or Configuration → Profiles → Clone, next to Edit; the ▲▼ buttons sit right of it, nothing overlaps at 100% and 150% scaling): the editor is titled "Clone profile", named "<name> (copy)", every setting copied (CMDR, game, VR, sets, companion apps, product folder, extra arguments). Save: it appears right after the original and is selected. Clone again: "(copy 2)". Cancel adds nothing. Double-click in Configuration → Profiles opens Edit.
- [ ] (step 20) Secondary window: the right-click menu shows only Launch; double-click does nothing.
- [ ] (step 21) Dry run on: the big button reads "LAUNCH (DRY RUN)" at once; off: "LAUNCH". During a launch it reads CANCEL either way, and goes back to the right text afterwards. With dry run on at startup, it reads "LAUNCH (DRY RUN)" from the start.
- [ ] (step 21) General: delay set to 0, "Auto launch last profile" on (dry run): the start countdown runs 5 seconds; with 8 it runs 8. Auto-close after the run uses the setting as is (0 closes at once). The label reads "Auto launch/close delay (seconds; auto launch waits at least 5)" and doesn't touch the checkboxes to its right, at 100% and 150% scaling. The profile editor's checkbox reads "Restart the game whenever it closes (cancel in the countdown)".
- [ ] (step 22) Leave the window open for over 5 minutes: the server status is fetched again (with a network monitor, or by unplugging the network before the 5 minutes are up: it changes to the unknown status). Also in a secondary window. Closing the window stops it (no errors).
- [ ] (step 23) During a dry run with steady output (or an auto-close countdown): select some console text. The selection stays while output arrives and while the countdown ticks (copy it to check), and the view keeps following the end. Scroll up a little: the view stays put while output arrives; scroll back to the bottom: it follows again. Same after switching to another tab and back, and after zooming. With a console over 200k characters (long runs), the trim keeps the scrolled-up view on the same lines.
- [ ] (review fix) Companion apps with at least one app: start the launcher, open the Companion apps tab: icons and the Status column show, no error.
- [ ] (review fix) With a v0.7 main window open, start the v0.8 Release exe: the "already open" warning shows (and the other way round).
- [ ] (high scaling fix) On a 1440p screen at 175% or more (or 1080p at 125% or more): the main window opens fully on screen with the profile list and LAUNCH visible; Configuration → Profiles → Edit... opens the profile editor with Save visible. Restarting keeps it so.
- [ ] (companion stub fix) Add Odyssey Materials Helper by its **launcher** exe, "close when the game quits" on, ticked in a profile. Dry run (or a real launch): ODMH starts; the Status column shows it running while the launcher has exited. A restart of the profile doesn't start a second ODMH. When the run ends (game closed), ODMH is closed. Kill on it closes it too. An app you started yourself outside the launcher is still left alone at the launch.
- [ ] (button countdown) The big button counts down with the console: "CANCEL LAUNCH (5s)" for auto launch, "CANCEL RESTART (…s)" before an auto-restart, "CANCEL CLOSE (…s)" for auto-close; clicking it cancels that step, and it reads CANCEL or LAUNCH again afterwards.
- [ ] (add to profiles) Companion apps → Add... (and Add ED-UP), Save: an "Add to profiles" window lists every profile, unticked. Tick two, "Add to profiles": both profiles' editors show the app ticked and companion apps on; the console says "added to 2 profile(s)". "Tick all" ticks all (again: unticks). "Not now" or Esc changes nothing. With no profiles the window doesn't appear. Text not cut off at 100% and 150%.
- [ ] (review 2, companion children) With no browser open, start an app that opens a browser at start (EDMC logging in, or any app that opens a web page), from the Companion apps tab or a launch. After 2 minutes, close the app but keep the browser: its Status turns "Not running" within the next refresh, Start starts it again, and the next launch starts it instead of saying "already running". Kill on it and the end of a launch leave the browser open. The ODMH launcher-stub item above still passes.
- [ ] (review 2, settings copy) Upgrade test (old folder with settings, new folder empty or removed): double-click the v0.8 Release exe twice quickly. Both windows show the same profiles; the second shows the "already open" warning. Change something in the second window, close both, start once: the change is there. The second window's title has no `[DEV: …]`.
- [ ] (review 2, console) Scroll the console up with Ctrl+Home (or Page Up), switch to another tab during a dry run with output, come back: the view is where you left it. At the end before switching, it has followed the output.
- [ ] (review 2, Steam overlay) Start the launcher from Steam, launch with Odyssey Materials Helper ticked (and once with Start on the Companion apps tab): ODMH has no Steam overlay (no "Shift+Tab" notice, `tasklist /m GameOverlayRenderer64.dll` doesn't list its processes, e.g. `javaw.exe`), and Steam shows only Elite Dangerous as running. The game still has the overlay with a Steam-account profile.

## Q. First-start setup (v0.8.1)
- [ ] (step 2 (Steam launch option)) General tab with the game folder in a Steam library (`...\steamapps\common\Elite Dangerous`): a "Steam launch option" box under Launcher shows `"<this exe's path>" %command%` with Copy and the paste hint; nothing overlaps or is cut off at 100% and 150%. Copy, paste into Steam → Elite Dangerous → Properties → Launch Options, start the game from Steam: this launcher opens and says "Started by Steam". The console says "Copied the Steam launch option.". Change the folder to a Frontier install (Browse or type and leave the box): the Steam box disappears; back to the Steam folder: it shows again. A secondary window has no Configuration tab, so nothing to check there.
- [ ] (step 3 (Log in)) Configuration → Profiles (the CMDRs tab before v0.13.1), right half: "Log in..." sits between "Add CMDR" and "Delete", nothing overlaps at 100% and 150%. With nothing selected: "Select a CMDR first.". Select a CMDR that isn't logged in (or a new alias): the explanation box shows; Cancel opens nothing. OK: min-ed-launcher opens in its own console window and asks for email, password and the code; nothing of it appears in the GUI's console or log file (only "Opened min-ed-launcher's login for alias ..."). After logging in, close that window and click back into the GUI: the CMDR loses "(not logged in)". During a launch it says "Stop the current launch first."; with no game folder or no `MinEdLauncher.exe` it says what is missing. Started from Steam: the login window still asks for the Frontier login (no Steam login). Launch a profile whose CMDR isn't logged in: the message points to Configuration → Profiles → Log in....
- [ ] (step 5 (setup)) Fresh start: start the Release exe with `--data-dir <an empty folder>`. The main window opens, then "Set up Cobra Launcher" over it (the console says how to run it again with `--setup`); the server status loads behind it. Every page: nothing cut off or overlapping at 100% and 150%; Back, Next, Cancel work; Enter is Next.
- [ ] (step 5 (setup), game) The detected folder is filled in, with ✓/✗ lines (Elite found, Steam or Frontier install, game settings folder, min-ed-launcher). Typing another path updates the lines; Browse works. Next with an empty or missing folder refuses; a folder without the game asks "Use this folder anyway?". After Next, Configuration → General shows the folder.
- [ ] (step 5 (setup), min-ed-launcher) Without `MinEdLauncher.exe` in the game folder: the version list loads ("Recommended (vX)"), Install installs it (progress in the page and the console), Back/Next are greyed meanwhile, then "Installed: min-ed-launcher vX". Cancel during the install asks first; Yes stops it. Next without installing works too. With it installed: the page only shows the version.
- [ ] (step 5 (setup), account) Frontier install: only "Frontier account". Steam install: both. Frontier: a bad alias (space, empty name) refuses with the Add CMDR message; Log in... saves the CMDR and opens min-ed-launcher's login window as on the Profiles tab, with its message boxes over the setup. Steam: the launch option and Copy (works as on the General tab).
- [ ] (step 5 (setup), apps) With ED-UP installed (`%LOCALAPPDATA%\EDUP\launcher`): "Add ED-UP as an update before each launch", ticked, with its path; Next adds it to Companion apps (once, also after Back and Next again). Without ED-UP: "No companion apps found...".
- [ ] (step 5 (setup), done) The Done page names the account and the profile (v0.10: "CMDR <name> [<alias>] with profile Odyssey (Odyssey)" or "Steam account with profile Odyssey (Odyssey)", plus the ticked apps). Finish: the setup closes, the profile is in both lists and selected, the CMDR is selected in the CMDR list (the Steam account only when started from Steam), and the profile's editor opens (Preferred CMDR None, Odyssey, sets "Don't switch", companion apps on, also without ED-UP, with ED-UP ticked if added). Auto-launch didn't run.
- [ ] (step 5 (setup), cancel and again) Cancel on the Account page after the game folder page: no profile; the game folder and (if installed) min-ed-launcher are kept; the console says so. Start again (settings exist now): no setup. Start with `--setup`: the setup shows with the current folder; a Frontier alias that already exists is reused (console: "using the existing CMDR"), a taken profile name gets "(copy)"; nothing existing is changed or deleted. `--setup --secondary` shows no setup. An upgrade from v0.8 (existing settings) shows no setup.

## R. Cobra Launcher (v0.8.2)
Use a Release exe (`build-release.ps1`) where an item says so; Debug is fine otherwise.
- [ ] (step 2 (rename)) The Release exe is `cobra-launcher.exe`; the zips are `cobra-launcher-<version>-standalone.zip` and `…-needs-dotnet10.zip`. File → Properties → Details shows the product "Cobra Launcher for Elite Dangerous" and version 0.8.2.
- [ ] (step 2 (rename)) Title bar: `Cobra Launcher – Elite Dangerous`, no version. Debug adds `[DEV: …]`; a secondary window adds `[Secondary]`. The taskbar shows the same.
- [ ] (step 2 (rename)) The boxes say Cobra Launcher: start the exe twice ("Cobra Launcher: already open", "Another Cobra Launcher main window…"); close during a dry run ("Close Cobra Launcher"); `--setup` shows "Set up Cobra Launcher".
- [ ] (step 2 (rename)) Upgrade: replace the v0.8.1 Release exe with `cobra-launcher.exe` in the same folder. Profiles, CMDRs, sets, companion apps and settings are all there (same `%LOCALAPPDATA%\ed-min-launcher-gui`), no setup shows. With the old exe still open, the new one warns "already open".
- [ ] (step 2 (rename)) The Steam launch option box on General shows the new exe path; pasted into Steam, starting the game from Steam opens the launcher with "Started by Steam".
- [ ] (step 2 (rename)) Configuration → General → Install a min-ed-launcher version: the release list and download still work (new User-Agent).
- [ ] (step 3 (version)) Configuration → General: "Cobra Launcher v0.8.2" at the bottom right, above "Open game directory" and "Open config directory", not overlapping or cut off at 100% and 150% scaling and after zooming the window. The console's first line is "Cobra Launcher v0.8.2"; with "Write the console to a log file" on, `console.log` has it too (on the next start).
- [ ] (step 5 (icon)) The new icon in the title bar, taskbar, Alt+Tab, Explorer (the exe), a desktop shortcut, and the Add CMDR and profile editor windows; sharp at 100% and 150%.
- [ ] (release) Push an `-rc` tag (`v0.8.2-rc1`) to the dev repo: the draft is titled "Cobra Launcher v0.8.2-rc1" with both `cobra-launcher-…` zips and `SHA256SUMS.txt`. Delete the draft and the tag afterwards.

## S. Installer and updates (v0.9)
Debug is fine where an item doesn't say Release or installed.
- [ ] (step 2 (download checks)) Configuration → General → Install a min-ed-launcher version: the list's first entry is "Latest compatible" (v0.14.x); newer lines show "(untested)". Installing v0.14.0 over an existing one: the console shows "Checksum matches GitHub's." and "Installed v0.14.0 to …", the game folder has no `MinEdLauncher.exe.new` left, and a launch works.
- [ ] (step 2 (download checks)) With `MinEdLauncher.exe` running from its own console window (outside the launcher, e.g. Configuration → Profiles → Log in... left open), installing fails with an error and the old `MinEdLauncher.exe` still works; no `.new` file is left.
- [ ] (step 3 (known apps)) With ED-UP installed and not in Companion apps: the tab shows "ED-UP update found: <path>" and "Add it" opens the editor pre-filled as before (pre-launch, the `--update --install --dir "{productDir}"` hook). Once added, the line disappears.
- [ ] (step 3 (known apps)) `--setup` with ED-UP installed: the Companion apps page lists it ticked ("before each launch"); Next adds it, and the Done line says "with ED-UP update". Unticked: not added, not in the profile. (Review fix: before it, the profile never got the ticked apps.) Already in the list: "already in Companion apps", and it's ticked in the new profile.
- [ ] (step 3 (known apps)) Rename `known-apps.json` next to the exe: the console says it's missing at start, the tab and the setup offer nothing, the rest works. Put a broken one there (`{`): "is broken: …". Put it back afterwards. Both zips contain `known-apps.json` next to the exe.
- [ ] (step 4 (Velopack in)) A zip or Debug build starts and works as before (Velopack does nothing there); the Steam launch option still shows the exe's own path; logs still go next to the exe.
- [ ] (step 4 (Velopack in), installed, after step 6 (release pipeline)) Installed with Setup.exe: Configuration → General's Steam launch option shows `%LOCALAPPDATA%\CobraLauncher\current\cobra-launcher.exe` (v0.9.2; v0.9 showed a stub path that doesn't exist); pasted into Steam, a Steam start says "Started by Steam". With "Write the console to a log file" on, `console.log` is in `%LOCALAPPDATA%\ed-min-launcher-gui\launcher_gui_logs`, not under `CobraLauncher`.
- [ ] (step 5 (update checks)) Configuration → General has an "Updates" box under the Steam launch option box: "Check for Cobra Launcher and min-ed-launcher updates once a day" (ticked on an upgrade from v0.8.2), "Check now", nothing overlapping or cut off at 100% and 150% and after zooming. Unticking it is kept after a restart.
- [ ] (step 5 (update checks)) A zip build older than the newest published release (e.g. the v0.8.2 numbering won't do: use a v0.9.0 build once v0.9.1 is out, or the `-rc` trick in step 6 (release pipeline)): at start the console says "Cobra Launcher x is available (you have y): Configuration → General → Download page." and the box shows "Open download page", which opens the release in the browser. A second start the same day doesn't check again; "Check now" always does. When up to date it says "Cobra Launcher is up to date (you have x, newest release y)." and "min-ed-launcher is up to date (you have x, newest release y)."; the box shows "Up to date: you have x, newest release y (checked hh:mm)." Before any release is published: "no release published yet".
- [ ] (step 5 (update checks)) min-ed-launcher: with an older one installed (e.g. v0.13.x), the start check says "min-ed-launcher 0.14.x is available (you have 0.13.x): Configuration → General → Install." With the newest compatible one: nothing.
- [ ] (step 5 (update checks)) Offline (network cable out or airplane mode): one "Couldn't check…" line per check, the launcher works, and the next start tries again.
- [ ] (step 5 (update checks), installed) Installed from an older Setup.exe with a newer release published: "Update to x" downloads (console shows 25/50/75/100%), closes and restarts on the new version with settings intact. During a launch (Dry run waiting) or with the game running: a message says to stop the launch / close the game first, and nothing updates. Start a launch while it downloads: it says the update is downloaded and the box shows "Restart to update" (refused until the launch is over, then restarts on the new version). Restart the launcher instead: the console says "x is downloaded: … Restart to update" and the box offers it; a secondary window opened meanwhile does **not** update anything. Started with `--data-dir <folder>`: after the update it opens on the same folder. Pull the network cable mid-download: after 60 s "The download stalled…" and the buttons work again.
- [ ] (step 5 (update checks)) A secondary window's box is greyed out and says updates are checked in the main window; it never checks.
- [ ] (step 6 (release pipeline)) `build-release.ps1` writes `cobra-launcher-0.9.0-setup.exe`, `CobraLauncher-0.9.0-full.nupkg` and `releases.win.json` next to the two zips in `dist\0.9.0\`.
- [ ] (step 6 (release pipeline)) Push `v0.9.0-rc1` to the dev repo: CI green; the draft "Cobra Launcher v0.9.0-rc1" (pre-release) has both zips, `cobra-launcher-0.9.0-rc1-setup.exe`, `CobraLauncher-0.9.0-rc1-full.nupkg`, `releases.win.json` and `SHA256SUMS.txt` listing the zips, Setup and the package. The log says no earlier release was downloaded (warning only). Delete the draft and the tag afterwards.
- [ ] (step 6 (release pipeline), installed) On a PC or VM without the .NET 10 Desktop Runtime (Windows Sandbox works): Setup shows SmartScreen ("More info, Run anyway"), installs the runtime, then the app, with Start menu and desktop shortcuts named Cobra Launcher, and starts it. A second run of Setup over it is fine. Windows Settings → Apps → Cobra Launcher → Uninstall removes `%LOCALAPPDATA%\CobraLauncher` and the shortcuts and leaves `%LOCALAPPDATA%\ed-min-launcher-gui` (settings, sets, logs) alone.
- [ ] (step 6 (release pipeline), installed) Upgrade from a zip: install with Setup on the PC that ran the v0.8.2 zip: profiles, CMDRs, sets and companion apps are all there, no setup shows. Update the Steam launch option to the new path.
- [ ] (step 6 (release pipeline), installed) The update itself (item 5 above) is tested at v0.9.1 (decision 2026-12-17). It needs two **published** releases: installed copies ignore drafts and pre-releases. The first real test is v0.9.0 published, then v0.9.1. Until then, "Check now" in an installed v0.9.0 says it's up to date (with "no release published yet" before v0.9.0 is out).

## T. Known apps list (v0.9.1)
Debug is fine (`known-apps.json` is copied next to the Debug exe).
- [ ] (step 4 (Companion apps tab)) On the owner's PC, Companion apps tab: "<n> companion apps found on this PC." and "Add detected apps...". The dialog lists EDMarketConnector, EDDiscovery, EDHM-UI, EDCoPilot, Elite Intel and Exploration Buddy with their paths, all unticked, Add greyed out until one is ticked. ED-UP, Elite Observatory and Odyssey Materials Helper aren't listed (already added; ODMH by its program exe).
- [ ] (step 4 (Companion apps tab)) Tick two, Add: both appear in the list with Parallel, close when the game quits Yes, Default on No; the console says "Added …"; one "Add to profiles" window names both; ticking a profile ticks both apps there. The line and button go when nothing is left to add. Cancel adds nothing. (review) If ED-UP isn't added yet (remove it first), ticking it opens the Edit dialog with its arguments before it's added; Cancel there skips ED-UP only.
- [ ] (step 2 (detection)) An app installed to a folder you chose (EDMC or EDDiscovery, if you reinstall one elsewhere, or any app on another drive) is still found, at that folder.
- [ ] (step 3 (the list)) A launch with EDCoPilot ticked: it starts through `LaunchEDCoPilot.exe`, the Status column shows it running after the launcher stub exits, and it's closed when the game quits (stub tracking, v0.8). Elite Intel and Exploration Buddy start and close the same way.
- [ ] (step 2 (detection), review) First-start setup (`--data-dir <an empty folder>`): the companion apps page lists every found app, only ED-UP ticked; Finish adds the ticked ones and the profile has them ticked. `--setup` on existing settings shows apps already added as "already in Companion apps" and adds no second copy.
- [ ] (step 4 (Companion apps tab)) The dialog and the tab's line at 125% and 150% display scaling: nothing clipped; long paths scroll sideways.
- [ ] (release) The v0.9 → v0.9.1 update test (`docs/private/human-todo.md`).

## U. Steam launch option when installed (v0.9.2)
- [ ] Installed with Setup (v0.9.2): Configuration → General's Steam launch option is `"%LOCALAPPDATA%\CobraLauncher\current\cobra-launcher.exe" %command%` (with the real path), and that file exists. Copy, paste into Steam → Elite Dangerous → Launch Options, start from Steam: the launcher opens and says "Started by Steam"; Steam shows Elite Dangerous as running while the launcher is open; a Steam-login launch works (v0.10: the Steam account in the CMDR list). After the next update, the same launch option still works.
- [ ] (review) Started from Steam, then Update (or Restart to update) to a newer version: after the restart, does it still say "Started by Steam", does Steam still show Elite Dangerous as running, and does the Steam login still work (v0.10: the Steam account)? Note the answers. If the Steam login breaks, the fix is to not restart a Steam-started window after an update and ask the user to start it from Steam again.

## V. CMDR and profile split (v0.10)
Debug build, Dry run on. Needs 3 CMDRs (at least one logged in) and 3 profiles; one profile with a Preferred CMDR, one with none.
- [ ] Layout: the bottom shows PROFILE and CMDR lists side by side (profile left since v0.13.1) (no Edit button: double-click or right-click a profile), the launch summary with the server status on the right, and LAUNCH across the width. Nothing overlaps or is cut off at 100% and 150% display scaling, at window zoom 0.75 and 2.0, in Light and Dark. With 8 CMDRs the CMDR list scrolls.
- [ ] The CMDR list shows `CMDR <name>`, with "(not logged in)" for a CMDR that isn't. Log one in from Configuration → CMDRs and click back into the window: the marker goes in both lists.
- [ ] Pick each CMDR with the same profile and launch (dry run): the button reads `LAUNCH (DRY RUN) — CMDR <name> · <profile>` and the console's Starting line has that CMDR's alias.
- [ ] Click the profile with a Preferred CMDR: that CMDR gets selected. Pick another CMDR, launch: the one you picked launches. Click that profile again: its CMDR is selected again. Click a profile without one: the CMDR selection stays.
- [ ] Setup with the Steam account, started from a shortcut: LAUNCH says the Steam account only works when Steam starts the launcher (not "Select a CMDR first").
- [ ] Right-click a CMDR: Launch, Log in... and Delete... (the Steam account: only Launch). Log in... opens min-ed-launcher's login window for that alias; Delete... asks first, as on the Profiles tab. Right-click below the last row: no menu.
- [ ] Edit a profile (double-click or right-click → Edit...) and save: the CMDR you had selected stays selected. Same after deleting another profile and after switching windows.
- [ ] The summary shows the selected profile's game, VR, bindings and graphics sets and companion app count. Change the profile's companion apps on the Companion apps tab: the count follows once you switch tabs.
- [ ] Close and reopen: the last launched CMDR and profile are selected. With auto-launch on, that pair launches after the countdown.
- [ ] Delete the last launched CMDR on the Profiles tab, reopen: the first entry is selected (the Steam account when started from Steam), and with auto-launch on the console says "the last CMDR isn't available" and nothing launches.
- [ ] Started from Steam: see H (the Steam account at the top, `/steam` for it, `/frontier` for a CMDR). A secondary window opened from there has no Steam account row.
- [ ] An old settings file (from v0.9, or remove `lastCmdrIndex` and `lastSteamAccount` from `gui_settings.json` by hand): it starts on the last profile's own CMDR; started from Steam with a profile that had the old Steam-login tick, on the Steam account.
- [ ] Profile editor: "Preferred CMDR" with None / the CMDRs / Steam account; each saves and reopens as chosen; no Steam checkbox. Nothing overlaps at 100% and 150%.
- [ ] `--setup` on a new `--data-dir`: after Finish, profile "Odyssey" and the new CMDR are selected; restart: still selected.

## W. Launch coordinator (v0.11)

- [ ] Dry run: after min-ed-launcher exits, the button reads END DRY RUN and the launch keeps running (a close-on-quit app stays, status "Running (started by launch)"). END DRY RUN: the app is closed, the sets go back, and with "Auto close" on the close countdown follows (its CANCEL CLOSE still works). With auto-restart on the profile, the restart countdown follows instead, and cancelling it ends the launch.
- [ ] Close messages: a close-on-quit app closed after the game (or END DRY RUN): "Closed <app>." Close it by hand first, then end the run: "Failed to close <app>: not running." Kill on the Companion apps tab with the app not running: the same line.

## X. Control viewer (v0.12)

Use the latest `dist\0.12.0-rc<n>`. The viewer only reads files; nothing in `Options\Bindings` or the sets folder changes (compare the folders' modified times before and after if in doubt).

- [ ] Configuration → Bindings: "View controls" on the first row after Rename, "View active controls" on the second row, and right-click on a set offers "View controls". The Graphics tab has neither.
- [ ] "View active controls": the window lists General, Ship, SRV and On foot controls, each with the preset the game uses for it ("Ship controls (Custom)", "General controls (ConsoleX360, built-in)"). **Check against the game**: each tab here uses the same preset as the in-game Controls menu (the order of the four `StartPreset.4.start` lines is a guess), and the sections and their controls are on the tab where the game has them. Note every heading or control that's elsewhere in game.
- [ ] Open a few sections: each control shows its bindings in plain words ("Keyboard: A", "Gamepad: LB + RB", "<stick>: Button 10", "Hat 1 up", an axis with "(inverted)" where it is). Unbound controls are grey. Hovering a control shows its game name (`YawLeftButton`).
- [ ] Search: type a name ("boost"), a key ("shift x"), a device ("gamepad"): only matching controls show, opened. "Hide unbound" hides the grey ones. Clearing the search brings the full tree back. Ctrl+C on a line copies it.
- [ ] A set: right-click → "View controls" shows that set's controls (the window title names it). With the game folder unset (General → Game folder, empty it for a moment), tabs that use a built-in preset say they can't be read.
- [ ] The window resizes, stays open next to the launcher, and several can be open at once. At 150% scaling and with the window zoom on, nothing is cut off.

## Y. Upload to EDRefCard (v0.12)

Use the latest `dist\0.12.0-rc<n>`. Each upload makes a card on edrefcard.info that anyone with its link can open: upload a set without anything private in its description. EDRefCard takes 30 uploads an hour.

- [ ] Configuration → Bindings has no upload button or menu item: the upload is in the control viewer only. A right-click on empty space below the sets selects none, so "View controls" says to select one.
- [ ] Select a set, "View controls", then "Upload to EDRefCard" at the viewer's top right (disabled while it uploads): the dialog lists the set's preset files (custom first, e.g. "Custom (Custom.4.2.binds)", then "ConsoleX360 (built-in)"), the description holds the set's name, "List it in EDRefCard's public catalogue" is off.
- [ ] Upload: the console says "Uploading Custom.4.2.binds to EDRefCard (unlisted)...", then the card's link; the card opens in the browser and shows the set's bindings. Devices EDRefCard doesn't know (the Steam Input pad) get a console line.
- [ ] In a control viewer ("View active controls"), "Upload to EDRefCard" at the top right uploads what that viewer shows. At a window zoom other than 100%, its dialog opens at the same zoom.
- [ ] With the network off (or the Wi-Fi disconnected), an upload shows "Couldn't reach EDRefCard: ..." and the console says it failed. Cancel in the dialog uploads nothing.

## Z. Crash log (v0.12)

Use the latest `dist\0.12.0-rc<n>`.

- [ ] Turn **Auto-launch** off and close Cobra Launcher. Start it with the test option: a shortcut or command line `cobra-launcher.exe --test-crash`. Once the window shows, an "unexpected error" dialog says "Test crash (--test-crash): nothing is wrong." and that the details were saved to `...\gui_crash.log` in the data folder.
- [ ] Open that file: the time, the version, the exception with its stack trace, and the last console lines (the window's first lines). Nothing in it shows a password or token.
- [ ] Do it a second time: the file gets a second entry below the first. The window keeps working after OK.
- [ ] A secondary window (`--secondary --test-crash`) shows the dialog but writes nothing: it says the details couldn't be saved.
- [ ] The bug report form on GitHub (New issue → Bug report) has a "Crash log" field.

## AA. Joysticks in the control viewer (v0.12.1)

Use the latest `dist\0.12.1-rc<n>`, with your sticks plugged in.

- [ ] View controls for your HOTAS set: stick bindings read like "<stick>: Button 10", "Hat 1 up", "RZ axis +"; the sticks show Windows' names (as in Windows' Game Controllers panel, `joy.cpl`), not "Device 231D0200". Note which id is the left and which the right stick.
- [ ] View the Steam Controller set: Xbox labels ("A", "LB", "D-pad up", "Left stick X"), device "Gamepad (Steam Input)".
- [ ] **Devices**: lists both sticks with their ids, "Name from: Windows" (or the brand list), and connected. Name one "Right stick", OK: the tree shows "Right stick: Button 10". Reopen Cobra Launcher and the viewer: the name stays. Clear it, OK: Windows' name is back.
- [ ] In a secondary window, Devices says names aren't saved; a name given there is gone after it closes.
- [ ] **Filter by button** with a controller plugged in only after Cobra Launcher started (rc4 crashed there): no crash, the controller's buttons work.
- [ ] **Filter by button** (the toggle next to the search box): the box says it's waiting and greys out. Press a keyboard key (Shift, A, an arrow, Tab): its controls show, and the key doesn't move the focus. Click or scroll in the list: "Mouse: Button 1", "Mouse: Wheel +". Left and right Shift are told apart.
- [ ] Still filtering: press a stick button: the tree shows only the controls bound to it, and the box and status line name it ("Right stick: Button 10"). Press a button with nothing bound: "No control uses ...".
- [ ] The hat: each direction shows its controls ("Hat 1 up"); a diagonal counts as two directions.
- [ ] Each axis, pushed far one way: X, Y, the twist (RZ) and the small thumb stick. **Note what the thumb stick shows**: if it says "U axis" or "V axis" with no controls while your set binds RX/RY, tell Claude (the WinMM axes need mapping).
- [ ] A gamepad (or the Steam Controller): "Gamepad: A" and its controls.
- [ ] Escape or the toggle again stops the test and puts your search back; closing the viewer while it runs is fine.
- [ ] **Devices** shows "Connected: Yes" for the sticks that are plugged in, and a connected stick the set doesn't use as an extra line.

## AB. Versions of bindings sets (v0.12.2)
Needs: a bindings set that a launch has changed before (it has backups), the latest `dist\0.12.2-rc<n>`.
- [ ] Configuration → Bindings: the sets list on the left, a **Versions** tab on the right. Nothing overlaps at 100% and 150% display scaling, and with the window zoom (Ctrl+wheel) at its smallest and largest. The Graphics tab looks as before.
- [ ] Select the set: its existing backups show as "Changed in game", newest first; the one with the same files as the set says ", same as now". No set selected (or none at all): "Select a set to see its versions." and the buttons are greyed out.
- [ ] **Save version** with a note ("before remap"): a new top row "Saved by you" with the note, "same as now". A blank note works too. A note over 80 characters is refused.
- [ ] Select an older version, **Restore**, Yes: the set's bindings are that version's (View controls shows them), a new top row "Before restore" appears, and the restored one says "same as now". Restore the "Before restore" row: back to how it was.
- [ ] Delete a set that has versions, then save a new set with the same name: its Versions tab is empty, and the old versions are in `backups\deleted-bindings`.
- [ ] **Delete** a version: asks first, then it's gone. **Open folder** (or a double-click) opens the version's folder in Explorer.
- [ ] Launch a profile that uses the set: while the game runs the line says the set is linked in and Save version and Restore are greyed out. Change a binding in game and quit: after the game closes a "Changed in game" row appears on its own.
- [ ] Save more than 10 versions by hand and then play: the hand-saved ones are never removed (only the 10 newest automatic ones are kept).

## AC. Primary bindings (v0.12.3)
Needs: the game folder set, a custom bindings set (ideally one with a HOTAS or gamepad and one keyboard-only), the latest `dist\0.12.3-rc<n>`.
- [ ] Configuration → Bindings: the right pane opens on **Primary bindings**, with Versions second. Nothing overlaps or is cut off at 100% and 150% display scaling, with the window zoom at its smallest and largest, and in light and dark.
- [ ] Select a set: 10 ship actions (Pitch, Roll, Yaw, Throttle, Lateral and Vertical thrust, Boost, Frame shift, Fire 1 and 2), all visible without scrolling, no blue headings; the status line says "N of 10 primary controls bound in set ...". Unbound actions read "not bound" in orange (readable in light and dark). No set selected: "Select a set to see its primary bindings."
- [ ] Keyboard-only set: Pitch, Roll and Yaw show their keys ("Yaw left: Keyboard: A; Yaw right: Keyboard: D") and are not orange, though the axes are unbound. HOTAS set: an axis-only action shows just the axis ("Device ...: X axis"), not orange either.
- [ ] A set whose Ship preset is built in (for example ConsoleX360): the list shows the preset's bindings, as View controls does. Clear the game folder in General: one grey line says why it can't be read, the status says the set's bindings couldn't be read, no crash.
- [ ] A long "Bound to" text shows whole in the row's tooltip.
- [ ] Double-click a row (or select it and press Enter): the control viewer opens for that set with the control selected and its tab and section open. An unbound one is there too (greyed). Searching afterwards doesn't jump back to it. Click another set and double-click straight away: the viewer opens the set whose rows were shown.
- [ ] Restore a version of the set, or play and change a binding: the list shows the new bindings without reselecting the set.
- [ ] **Edit list**: the window shows every control in a tree by tab and section, the 10 defaults ticked and their sections open; Yaw, Pitch, Roll, Throttle and the thrusters are one checkbox each (not axis and buttons separately). Search ("scoop") narrows it. Tick Cargo scoop and Landing gear, OK: both appear in the list in game order, under plain heading rows if they're in another tab, and the status counts them. Reopen: they're still ticked. Ticking a section ticks everything in it; unticking it clears them.
- [ ] **Defaults**, OK: back to the 10 (`primaryControls` is null in `gui_settings.json`). Untick everything, OK: "No primary bindings chosen: pick some with Edit list." Cancel changes nothing. The window can be resized, and with the main window zoomed (Ctrl+wheel) it opens with larger text.
- [ ] The same list shows for every set. Restart Cobra Launcher: the list is kept. In a secondary window the note says the list isn't saved, and the main window's list is unchanged after it closes.
- [ ] **Check the defaults:** do these 10 tell your sets apart at a glance? Tell Claude what to change (`controls.json`, `primary`).

## AD. Graphics sets (v0.13)
Needs: the game folder set, two graphics sets (one on Custom, and ideally one on a built-in preset such as High), the latest `dist\0.13.0-rc<n>`.
- [ ] Configuration → Graphics: the set list on the left, on the right **Key settings** first and **Versions** second. Row 1 ends with **View settings**, row 2 with **View active settings**. Nothing overlaps or is cut off at 100% and 150% display scaling, with the window zoom at its smallest and largest, and in light and dark.
- [ ] Select a set: Key settings lists Resolution, Window mode, Monitor, Refresh rate, Frame rate limit, VSync, Quality preset, Supersampling, Upscaling, Field of view, Custom HUD colour, matching what the game shows for that set. The status line names the preset source ("Custom preset (Custom.4.5.fxcfg)" or "Built-in preset High (game folder)"). A value the set doesn't have reads "not set" in grey. No set selected: "Select a set to see its key settings."
- [ ] Clear the game folder in General and select the built-in-preset set: the status says the built-in preset can't be read, the display values still show, no crash.
- [ ] Double-click a row (or Enter): the graphics viewer opens for that set with the setting selected. Click another set and double-click straight away: the viewer opens the set whose rows were shown.
- [ ] **View settings** and the set's right-click menu: the viewer lists every value in Display, Preset, Quality, Camera and view, VR and 3D, Other; settings the table doesn't know under Other with their game names; tooltips name the file and element. Search ("shadow", "fov") narrows it; Ctrl+C copies a line. It resizes, and with the main window zoomed it opens with larger text.
- [ ] **View active settings**: the game's own `Options\Graphics` (or the linked set during a launch, named in the title).
- [ ] **Versions** on a graphics set: Save version with a note, Restore (asks, keeps the current files first), Delete, Open folder; play and change a graphics setting: a "Changed in game" version appears and Key settings shows the new value without reselecting the set. Restore is refused while the set is linked in for a launch.
- [ ] **Check the names and labels** against the game's graphics menu: is window mode 0/1/2 Windowed / Fullscreen / Borderless? Should the quality levels (shadows, textures, upscaling...) get labels instead of numbers? Which preset does the game use: `Settings.xml`'s (shown as Quality preset) or `StartPreset.start`'s (under Other)? Tell Claude what to change (`graphics.json`).

## AE. Profiles and CMDRs in one tab (v0.13.1)
Needs: two CMDRs (one not logged in), three profiles, the latest `dist\0.13.1-rc<n>`.
- [ ] Configuration shows General, Profiles, Bindings, Graphics (no CMDRs tab). Profiles: a bold **PROFILES** heading over the left half and **CMDRS** over the right; the profiles on the left with **Add profile**, Edit, Clone, ▲ ▼, **Delete selected**; the CMDRs on the right with **Add CMDR**, **Log in...**, **Delete**. Below the tabs, PROFILE is the left list and CMDR the right one. Nothing overlaps or is cut off at 100% and 150% display scaling, with the window zoom at its smallest and largest, and in light and dark.
- [ ] Every button works as before: Add CMDR (the dialog, the new CMDR in both CMDR lists), Log in... (min-ed-launcher's login window for the selected alias), Delete (asks first); Add profile, Edit, Clone, ▲ ▼ (the launch panel's list follows), Delete selected. The not-logged-in CMDR shows `(not logged in)`.
- [ ] Tab moves through the profile buttons and list, then the CMDR ones; in the launch panel, the profile list comes before the CMDR list.
- [ ] A launch without a login: the message says "Log in under Configuration → Profiles → Log in...". The setup's account page says you can log in later under Configuration > Profiles.

## AF. Review fixes (v0.13.2)
Needs: the latest `dist\0.13.2-rc<n>`, Dry run on, a game folder in a Steam library.
- [ ] **Scaling:** Configuration → General at 100%, 125%, 150%, 175% and 200% display scaling (restart the launcher after each change): GUI, Launcher, Steam launch option and Updates sit under each other, nothing overlaps or is cut off, and Copy and Check now work.
- [ ] **Install:** open Configuration and click **Install selected version** at once: the button and LAUNCH stay greyed out until the install has ended or you answered No. The "Replace it?" question belongs to the launcher window.
- [ ] **Console:** after a lot of output (over 200,000 characters) the oldest lines are gone, and scrolled up in the middle the view stays on the same lines while new ones arrive.
- [ ] **Two windows** (main and secondary) with the log file on: both windows' lines are in `console.log`.
- [ ] **Companion apps:** Kill on a running app closes it; on one started as administrator the console says why it couldn't, and the launcher keeps running.
- [ ] **Versions:** a set's versions show as before (Saved by you, Before restore, Changed in game).

## AG. Polish update (v0.14)
On the Companion apps tab, Move up, Move down and Start for this launch are only in the right-click menu. On the Profiles tab, Move up and Move down are too. Older sections use the old labels: "Primary bindings" is now Main controls, "Why" is Reason, "Save current ... as" is Save as new set..., "Delete selected" is Delete, the ▲ ▼ buttons are Move up and Move down.
- [ ] Every tab and dialog at 100% and 150% scaling: no label cut off or overlapping, above all General's Dry run row and the Profiles buttons.
- [ ] Add CMDR, and Add, Edit and Clone profile: the title fits, Enter saves, Esc and Cancel close without saving.
- [ ] Companion apps: right-click an app: Start, Start for this launch, Kill, Edit..., Move up, Move down, Remove and Open folder act on that app. Start for this launch is grey without a launch, Kill while the app isn't running, Move up on the first app and Move down on the last. A right-click on empty space shows no menu.
- [ ] Odyssey Materials Helper: remove it, then Add detected apps offers its launcher exe. Launch with it (dry run is fine): it updates or starts, shows as Running after its launcher has exited, and closes when the run ends. With the old entry still in the list it isn't offered again.
- [ ] Odyssey Materials Helper added as its launcher, but opened by you from its own shortcut: its status is Running, a launch leaves it alone (no second one, still open afterwards), and Kill closes it.
- [ ] A companion app that opens a browser: the browser stays open when the game closes, also when the app has to be forced to close.
- [ ] A dry run with auto-restart and a companion app that writes output: the restart countdown keeps counting on one line, or goes on in a new line after other text.
- [ ] A profile with extra arguments `/novr "a b"`: the "Starting" line shows the quotes.
- [ ] The setup (`--setup`): every page reads well and nothing is cut off.
- [ ] Rename CMDR: Configuration → Profiles → CMDRS has Add CMDR..., Rename..., Log in... and Delete, none cut off at 100% to 200%. Rename... (also by double-click in both CMDR lists and by right-click in the launch panel) asks for a name, with the current one filled in. The new name shows in both lists and on LAUNCH; the alias in brackets, the login and the profiles' preferred CMDR stay. An empty name is refused. The Steam account row has no Rename.
- [ ] Right-click menus, on the Profiles tab and in the launch panel (there with Launch on top and without Move up and Move down). A profile: Edit..., Clone..., Move up, Move down, Delete. A CMDR: Rename..., Log in..., Move up, Move down, Delete. Each acts on the row you clicked. Move up is grey on the first row and Move down on the last; a moved row stays selected, the launch panel's list follows, and the order is the same after a restart. Started by Steam: the Steam account stays first and has only Launch. Empty space: no menu. The keyboard's menu key (or Shift+F10) opens the menu for the selected row. A secondary window has only Launch.
- [ ] General → "Hide sensitive information in the console (the log always hides it)", on (default): a dry run shows `Logged in via Frontier as [hidden]` and hidden tokens; with the Steam account also `Caching Steam ID:  [hidden]`. Off: the console shows your name; new lines in `console.log` still show `[hidden]`. The text isn't cut off at 100% to 200% scaling. (Older sections call it "Hide login tokens".)
- [ ] Dark mode, Configuration → General: Colour mode and the min-ed-launcher version are dark like the other fields, also their opened lists, after switching tabs, after changing the window zoom, and after Refresh.
