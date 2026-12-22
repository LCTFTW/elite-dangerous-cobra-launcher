# Changelog

Newest first. A version's entry replaces its `docs/plan.md` section on wrap-up.

## v0.14: the polish update (2026-12-22)
Branch `v0.14-polish`. Decisions: `docs/decisions/v0.14.md`. Devlog: `docs/devlog/v0.14.md`.
- **Texts:** one set of words over every tab, dialog, setup page and console line, and shorter explanations. The bindings pane's first tab is "Main controls". Add CMDR and the profile editor have Cancel, Enter and Esc.
- **Right-click menus:** profiles, CMDRs and companion apps get full menus. CMDRs can be renamed (the name only, never the alias) and moved. Move up and Move down, "Start for this launch" and the new "Open folder" are only in the menus.
- **Hide sensitive information:** the tokens option also hides the account's name, email and Steam ID. The log file always hides them, also in a pre-launch companion app's output.
- **Companion apps:** Odyssey Materials Helper starts through its launcher, so it updates; one opened by the user counts as running. A browser an app opened stays open when the app is closed.
- **Launch:** it ends when min-ed-launcher can't be stopped, instead of hanging; the countdown goes on in a new line after other text; arguments with spaces are quoted in the console.
- **Fixed:** the General tab's dropdowns were white in dark mode; two failed settings copies in a row could lose the profiles.
- **README:** rewritten, with new screenshots, Troubleshooting and `docs/supported-apps.md`.
- **Release:** `release.yml` sends the files to VirusTotal and puts the report links in the notes (the key is on the public repo only).
- Two review rounds (6 and 8 findings), all fixed.
- Merged on the owner's request after rc12 (2026-12-22); smoke AG stays open and goes into the 1.0 release-candidate checklist.
- 1005 unit tests.

## v0.13.2: review fixes (2026-12-21)
Branch `v0.13.2-review-fixes`. Decisions: `docs/decisions/v0.13.2.md`. Devlog: `docs/devlog/v0.13.2.md`.
- **Display scaling:** the General tab's Steam launch option and Updates boxes no longer overlap the boxes above them from 125% up.
- **Console:** the trim really deletes old lines; the log file survives rotation by another window; quoted `ServerToken` values are both masked.
- **Data:** set versions with an unreadable `version.json` show as "Unknown" and are never pruned; timestamps don't follow the Windows calendar, and Buddhist-year backup folders sort by their real date; a wrong-typed `companionAppIds` doesn't lose the profiles.
- **Processes:** a protected companion app gets its time to close; a missing browser or Explorer is no crash; auto-launch, login, updating and the first-start setup wait for a min-ed-launcher install; an empty executable setting is handled.
- **Release:** CI and `build-release.ps1` test the Release build; Velopack is in `THIRD-PARTY-NOTICES.md`.
- One review round (6 findings), all fixed. Three deferred defects are in `docs/known-bugs.md`.
- Merged on the owner's request after rc6 (2026-12-21); smoke AF, the scaling pass and the "Unknown" versions decision stay open until the owner reports.
- 965 unit tests.

## v0.13.1: Profiles and CMDRs in one tab (2026-12-21)
Branch `v0.13.1-profiles-cmdrs`. Decisions: `docs/decisions/v0.13.1.md`. Devlog: `docs/devlog/v0.13.1.md`.
- **One Profiles tab:** the Configuration tab's Profiles and CMDRs pages became one page, **Profiles**: the profiles on the left (Add profile, Edit, Clone, ▲ ▼, Delete selected), the CMDRs on the right (Add CMDR, Log in..., Delete), under bold PROFILES and CMDRS headings. The CMDRs tab is gone.
- **Launch panel:** PROFILE is now the left list and CMDR the right one (owner, rc1).
- The not-logged-in launch message and the setup's login line say Configuration → Profiles.
- One review round (3 findings), all fixed: old smoke items, a sideways scroll for long CMDR rows, accessible names for both lists.
- Merged on the owner's request after rc4 (2026-12-21); smoke AE stays open in `docs/private/human-todo.md` until reported.
- 932 unit tests.

## v0.13: the Graphics tab like Bindings (2026-12-21)
Branch `v0.13-graphics-sets`. Decisions: `docs/decisions/v0.13.md`. Devlog: `docs/devlog/v0.13.md`.
- **Split Graphics tab:** the sets list on the left, on the right **Key settings** (first) and **Versions** (the v0.12.2 pane, now for graphics sets too).
- **Key settings:** a fixed list of 11 values that tell sets apart (resolution, window mode, monitor, refresh rate, frame rate limit, VSync, quality preset, supersampling, upscaling, field of view, custom HUD colour). The status line says where the quality values came from: the set's newest `Custom.<major>.<minor>.fxcfg` or the game's built-in `OptionDefaults\<preset>.fxcfg`.
- **Graphics viewer:** every value of a set or of the game's `Options\Graphics` under readable names, in sections, with search and Ctrl+C; unknown values under "Other" with their game names. Opened from View settings, View active settings, the set's right-click menu, and a double-click on a key setting (at that row).
- **`graphics.json`:** our table of names, sections, value labels and the key list (63 settings), shipped next to `controls.json`. Read-only throughout: no graphics file is written.
- The csproj version is `0.13.0`: Velopack needs three parts (`docs/gotchas.md`).
- One review round (8 findings), all handled.
- Merged on the owner's request after rc3 (2026-12-21), before smoke AD; AD and the label checks (window mode values, quality level labels, which preset file the game uses) stay open in `docs/private/human-todo.md`.
- 932 unit tests.

## v0.12.3: the primary bindings tab (2026-12-21)
Branch `v0.12.3-primary-bindings`. Decisions: `docs/decisions/v0.12.3.md`. Devlog: `docs/devlog/v0.12.3.md`.
- **Primary bindings** tab, first in the Bindings page's right pane (before Versions): the selected set's key ship controls (Pitch, Roll, Yaw, Throttle, Lateral and Vertical thrust, Boost, Frame shift, Fire 1 and 2), so a glance tells which set it is. One row per action with every control that can do it (an axis or its two buttons); "not bound" in a warning colour only when none is bound. Tabs on a built-in preset show the preset's bindings, as the viewer does. Problems show as the tab's status text.
- **Open in the viewer:** double-click or Enter opens the control viewer for that set at the control (`ControlViewer.ShowFor` takes a `focus`).
- **Edit list:** a window with a checkbox tree of every control (tab, section, action) in game order, search, Defaults / OK / Cancel. One list for every set, `primaryControls` in `gui_settings.json` (null while it equals the defaults, which come from `primary` in `controls.json`). Read-only in a secondary window.
- Two columns, Control and Bound to, instead of Primary / Secondary (an action with alternatives doesn't fit them); the owner kept it at rc5.
- One review round (5 findings), all fixed; after rc2 the list went from 77 actions over four tabs to 10 ship ones, without blue group headings.
- Merged on the owner's request after rc5 ("Good enough", 2026-12-21), pushed to the private repo only; smoke AC stays open in `docs/private/human-todo.md` until reported.
- 892 unit tests.

## v0.12.2: versions of bindings sets (2026-12-20)
Branch `v0.12.2-set-versions`. Decisions: `docs/decisions/v0.12.2.md`. Devlog: `docs/devlog/v0.12.2.md`.
- **Split Bindings tab:** the sets list on the left, a **Versions** tab on the right (v0.12.3 adds the primary bindings tab next to it). The Graphics tab is unchanged.
- **Versions** (`SetVersions`, no UI): a set's copies in `backups\bindings\<set>\<time>` listed with When / Why ("Changed in game", "Saved by you", "Before restore", ", same as now") / Note. **Save version** with an optional note; **Restore** keeps the current files as a "Before restore" version first, so it can be undone; **Delete**; **Open folder**. Save and Restore are refused while the set is linked in for a launch; a version without bindings files can't be restored. Kind and note in `version.json`.
- **Kept:** the 10 newest automatic versions per set; hand-saved ones until deleted; never the version just restored.
- **Deleted sets' versions** move to `backups\deleted-bindings\<set> <time>`, so a new set of the same name starts empty (also leftovers found when saving or renaming onto a name).
- Two review rounds (6 and 5 findings), all fixed.
- Merged on the owner's request (2026-12-20), pushed to the private repo only; smoke AB stays open in `docs/private/human-todo.md` until reported.
- 871 unit tests.

## v0.12.1: joystick support in the viewer (2026-12-19)
Branch `v0.12.1-joysticks`. Decisions: `docs/decisions/v0.12.1.md`. Devlog: `docs/devlog/v0.12.1.md`.
- **Readable keys:** gamepad keys with Xbox labels (A, LB, "D-pad up", View, Menu), joystick keys as "Button 10", "Hat 1 up", "RZ axis +", the mouse wheel as "Wheel", and the game's own per-device names from `DeviceButtonMaps` (the game's and the set's). The Steam Input pad shows as "Gamepad (Steam Input)".
- **Device names:** yours (`deviceNames` in `gui_settings.json`), the game's `DeviceMappings.xml`, Windows' Game Controllers name (registry `OEMName`), the shipped `devices.json` (brands by vendor id), else the id. A **Devices** dialog in the viewer lists the set's and the connected devices, where each name comes from, and renames them (main window only).
- **Filter by button:** a toggle in the viewer; a controller button, hat or axis moved far (WinMM + XInput through P/Invoke, no new package), a keyboard key (left and right modifiers apart) or a mouse button or the wheel over the list filters the tree to what it does. Esc stops. Controllers are read on one dedicated thread (rc4 crashed with heap corruption on a hot-plugged controller).
- Merged on the owner's request after rc5 ("That works", 2026-12-19), pushed to the private repo only. Open from smoke AA: what the VKB thumb sticks report (U/V or RX/RY), the sticks' Windows names and which id is left and right, before models go into `devices.json`.
- 852 unit tests.

## v0.12: bindings improvements and the control viewer (2026-12-19)
Branch `v0.12-control-viewer`. Decisions: `docs/decisions/v0.12.md`. Devlog: `docs/devlog/v0.12.md`.
- **Control viewer:** Configuration → Bindings → "View controls" (a set) or "View active controls" (the game's `Options\Bindings`) opens a read-only window: the controls as a tree in the in-game tabs and sections, each tab following its preset in `StartPreset.4.start` (custom or built-in), primary and secondary binding per control, search by name or binding, "Hide unbound", Ctrl+C. Names from `controls.json` (441 controls, readable names from EDRefCard2, MIT, `THIRD-PARTY-NOTICES.md`); devices named from the game's `DeviceMappings.xml`, others by id (joysticks: v0.12.1). Never writes a file.
- **Upload to EDRefCard:** the viewer's button posts the `.binds` file to EDRefCard's API and opens the card; unlisted unless ticked. Only in the viewer (owner).
- **Crash log:** unexpected errors append to `gui_crash.log` in the data folder with the last 50 masked console lines; the dialog says where (a secondary window writes nothing). Hidden `--test-crash` option for testing; the bug form asks for the entry.
- **Bindings tab buttons:** "View controls" on the top row, "View active controls" on the second; no button or menu item ends in "..." any more.
- **Tests:** a process count right after a kill polls briefly (`RunningCountAfterExit`), after a flaky CI run.
- Road to 1.0 recorded: v0.12.1 joysticks, v0.12.2 set backups, v0.12.3 split Bindings tab, v0.13 the same for graphics, Profiles and CMDRs in one tab.
- Merged on the owner's request (2026-12-19), pushed to the private repo only; smoke X, Y, Z stay open in `docs/private/human-todo.md` until reported.
- 790 unit tests.

## v0.11: the launch out of MainForm (2026-12-19)
Branch `v0.11-launch-coordinator`. Decisions: `docs/decisions/v0.11.md`. Devlog: `docs/devlog/v0.11.md`.
- **`LaunchCoordinator`** runs a whole launch without UI (countdowns, companion apps, set swaps, runs, restarts, auto-close) and reports through `ILaunchHost`, which `MainForm` implements. A pure move: texts and order unchanged.
- **`FakeLauncher`**, a `WinExe` in the solution that stands in for min-ed-launcher and companion apps; tests may start temp copies of it and nothing else (`CLAUDE.md`). Never shipped. `LauncherProcessTests` and `LaunchCoordinatorTests` run against it, CI too.
- **Fix:** an exited companion app that some program still held a handle to counted as running (since v0.8), so a closed app could stay "Running" and a launcher stub's app could be missed (`ProcessTree.RunningCreatedOf`).
- **Dry run:** after min-ed-launcher exits, the launch keeps running until END DRY RUN, which counts as the game closing (restart and auto-close follow).
- **Close messages:** "Closed X." or "Failed to close X: reason" (not running, processes left).
- **`build-release.ps1 -Rc`:** numbered test builds `dist\<version>-rc<n>\`, one after every app change.
- Merged on the owner's request (2026-12-19): "tested enough from this bug hunting" (rc1 to rc4); smoke items not reported one by one stay open in `docs/private/human-todo.md`.
- 688 unit tests.

## v0.10: CMDRs and profiles picked separately (2026-12-18)
Branch `v0.10-cmdr-split`. Decisions: `docs/decisions/v0.10.md`. Devlog: `docs/devlog/v0.10.md`.
- **Twin lists:** the bottom of the main window is a `LaunchPanel` user control with the CMDR list next to the profile list, a launch summary (game, VR, sets, companion apps) with the server status, and LAUNCH naming the pair (`LAUNCH — CMDR X · Profile`). The selected CMDR launches; a profile's CMDR is now only a preferred one that selecting or clicking it pre-selects. Right-click menus on both lists; the "Edit…" button went again (owner).
- **Steam account** is its own entry at the top of the CMDR list, only in a main window Steam started (`LaunchAccount`). The profile's Steam-login checkbox is gone: `steamCompatible` is ignored but kept on save, and an old file's last profile with it still starts a Steam-started window on the Steam account.
- **The last pair:** `lastCmdrIndex` and `lastSteamAccount` in `gui_settings.json`; the window starts on the last launched CMDR and profile, and auto-launch launches only that pair (skipped when the CMDR is gone or the Steam account isn't listed). A deleted last CMDR stays remembered and its index reserved.
- **Profile editor:** "Preferred CMDR" (None, a CMDR, Steam account). **Setup:** the first profile is "Odyssey" with no CMDR, and the setup's account is selected.
- Merged on the owner's request (2026-12-18) after testing the dist build; smoke V and the adjusted B, D, H, N, Q, U, L stay open in `docs/private/human-todo.md` until reported.
- 648 unit tests.

## v0.9.2: Steam launch option when installed (2026-12-17)
Branch `v0.9.2-steam-path`. Decisions: `docs/decisions/v0.9.2.md`. Devlog: `docs/devlog/v0.9.2.md`.
- **Fix:** a Setup install's Steam launch option pointed at `%LOCALAPPDATA%\CobraLauncher\cobra-launcher.exe`, which doesn't exist (Velopack's stub is `Cobra Launcher.exe`, named after the title), so Steam said the game's exe was missing. It now shows the running exe, `%LOCALAPPDATA%\CobraLauncher\current\cobra-launcher.exe`, whose path stays across updates. Setup installs of v0.9/v0.9.1 must copy the line again (README, release notes).
- Smoke U (the new launch option, and Steam after an update) stays open in `docs/private/human-todo.md`; merged on the owner's request.
- 628 unit tests (the stub-path tests went with the code).

## v0.9.1: known apps list (2026-12-17)
Branch `v0.9.1-known-apps`. Decisions: `docs/decisions/v0.9.1.md`. Devlog: `docs/devlog/v0.9.1.md`.
- **Nine more known apps** in `known-apps.json`: EDMarketConnector, EDDiscovery, Odyssey Materials Helper (its program exe), EDHM-UI, Elite Observatory, EDCoPilot (`LaunchEDCoPilot.exe`), Elite Intel, Exploration Buddy, EDDI (exe name unconfirmed). EDEngineer, SRVSurvey and VoiceAttack wait for a confirmed path (backlog).
- **Found through Windows' uninstall entries** as well as fixed paths (`uninstall` rule, read once per run, network folders skipped), so a folder the user chose is found; new path token `{systemDrive}`. An app counts as added when a companion app has any of its candidate paths (tab and setup).
- **"Add detected apps..."** on the Companion apps tab: a tick list of the found apps, added with their known settings (a pre-launch app like ED-UP shows the Edit dialog first), then one "Add to profiles" for all. The first-start setup pre-ticks only ED-UP.
- Merged on the owner's request (2026-12-17) after "Adding apps works"; the other smoke T items stay open in `docs/private/human-todo.md`. First release to test the Update button end to end (v0.9 → v0.9.1).
- 635 unit tests.

## v0.9: installer and updates (2026-12-17)
Branch `v0.9-installer`. Decisions: `docs/decisions/v0.9.md`. Devlog: `docs/devlog/v0.9.md`.
- **Installer and updates with Velopack 1.2.161** (the app's first NuGet package): `cobra-launcher-<version>-setup.exe` installs per user to `%LOCALAPPDATA%\CobraLauncher\`, adds the .NET 10 Desktop Runtime if missing, and updates from the public repo's published releases. The Steam launch option and the setup show the installed stub path (`AppInstall`). Logs go to the settings folder when installed. A downloaded update is applied only by Update or "Restart to update" (auto-apply off), never during a launch or while the game runs; the restart keeps the start arguments except `--setup`.
- **Update checks** for Cobra Launcher and min-ed-launcher (`UpdateCheck`, the "Updates" box on General): once a day at start (setting `checkForUpdates`, on by default) and "Check now"; messages name the installed and the newest version. Zip builds get "Open download page". Timeouts for a stalled download (60 s) and Velopack's check (30 s).
- **min-ed-launcher download checks:** SHA-256 digest, URL prefix, size limit, `.new` then move, rate-limit message; `CompatibleVersion` 0.14.
- **Known apps:** `known-apps.json` next to the exe (ED-UP only for now), with path tokens and a null-safe loader (`KnownApps`); the setup and the Companion apps tab offer every detected app. `EdupDetector` removed. The setup's profile now gets the ticked apps (a bug since v0.8.1).
- **Release pipeline:** `build-release.ps1` and `release.yml` add Setup, the package and `releases.win.json` to the zips, checksums and attestation.
- README check moved to before 1.0 (decision 2026-12-17).
- Merged on the owner's request (2026-12-17) after Setup was tested in Windows Sandbox and the review findings were fixed, before the rest of smoke S; that stays open in `docs/private/human-todo.md`. The Update button is first tested end to end at v0.9.0 → v0.9.1.
- 607 unit tests.

## v0.8.2: Cobra Launcher (2026-12-17)
Branch `v0.8.2-cobra-launcher`. Decisions: `docs/decisions/v0.8.2.md`. Devlog: `docs/devlog/v0.8.2.md`.
- **Renamed for users to Cobra Launcher:** exe `cobra-launcher.exe`, zips `cobra-launcher-<version>-<flavour>.zip`, every caption, the setup title, the User-Agent and the release titles. Internal names (data folders, mutex, namespace, project) stay `ed-min-launcher-gui`.
- **Title bar** "Cobra Launcher – Elite Dangerous" without the version (`AppTitle`); the version moved to Configuration → General (`label_version`) and the console's first line.
- **Repo links** follow the public repo's new name, `LCTFTW/elite-dangerous-cobra-launcher`. README heading, logo, upgrade line for the Steam launch option; a GitHub social preview image.
- **New icon** from the owner's artwork, with a simpler drawing for 16–24 px (`tools\build-icon.ps1`, `AppIconTests`).
- Merged on the owner's request (2026-12-17) before smoke R and before a separate review; smoke R stays open in `docs/private/human-todo.md`.
- 518 unit tests.

## v0.8.1: first-start setup (2026-12-14)
Branch `v0.8.1-first-start`. Decisions: `docs/decisions/v0.8.1.md`. Devlog: `docs/devlog/v0.8.1.md`.
- **First-start setup** (`SetupWizard`, logic in `FirstStartSetup`): shown when the data folder has no settings yet, or with `--setup`. Five pages: game folder with checks, min-ed-launcher (installed version or Install), the account (Frontier CMDR with Log in…, or the Steam launch option), ED-UP as a companion app, and the first profile (Odyssey, companion apps on). Running it again adds; it never deletes or overwrites.
- **Log in…** on the CMDRs tab: opens min-ed-launcher's own console window for the alias (`MinEdLauncherLogin`, nothing redirected). The "isn't logged in" message points to it.
- **Steam launch option** on the General tab (Steam installs only): ready to copy (`SteamLaunch`).
- README Quick start follows the setup.
- Merged on the owner's request after "Setup works" (smoke Q on a fresh Debug start); the other Q items were not reported one by one and stay open in `docs/private/human-todo.md`.
- 510 unit tests.

## v0.8: public release (2026-12-13)
Branch `v0.8-public-release`. Decisions: `docs/decisions/v0.8.md`. Devlog: `docs/devlog/v0.8.md`.
- **Renamed for users to ED Advanced Launcher:** exe `elite-dangerous-advanced-launcher.exe`, window title, dialogs, release zips. Internal names (data folders, mutex, namespace, project) stay `ed-min-launcher-gui`.
- **Public repo files:** MIT license and package metadata, a short user-facing README with screenshots and a Limitations section (tested with min-ed-launcher 0.14.0), `CONTRIBUTING.md`, `SECURITY.md`, issue forms. Owner notes moved to the git-ignored `docs/private/`.
- **CI:** `ci.yml` (Release build with warnings as errors, format, tests on every push) and `release.yml` (draft release from a `v*` tag: version check, both zips, `SHA256SUMS.txt`, provenance attestation on the public repo). `global.json` pins SDK 10 with roll-forward.
- **Settings moved** to `%LOCALAPPDATA%\ed-min-launcher-gui`, copied once from min-ed-launcher's folder (a marker redoes an incomplete copy; the old files stay for v0.7). The main-window lock is per build, also holds v0.7's lock name, and is taken before the copy; a second window waits for the first one's copy.
- **Epic detection removed** (Steam, then Frontier; any folder can still be browsed to).
- **Review fixes (part 2):** secondary windows never use the Steam login; the log file always masks login tokens; the restore check runs off the UI thread; "Start for this launch" once per click; shared `Ui`, `Paths` and `AppFolders` helpers; legacy designer names gone, the tab reads "CMDRs".
- **UX:** every delete asks first, and deleting a used CMDR clears it from its profiles; input checks for CMDR aliases and profile names; a right-click menu on the profile list (Launch, Edit, Clone), double-click to edit, Clone; "LAUNCH (DRY RUN)"; auto-launch waits at least 5 s; the launch button counts down; server status every 5 minutes; the console keeps the selection and follows only at the end.
- **Companion apps:** apps started through a launcher stub (Odyssey Materials Helper) are tracked by process and closed with the launch; only a stub's children count as the app; after Add, "Add to profiles" ticks the new app in chosen profiles; companion apps and secondary windows get none of Steam's variables (the overlay appeared on ODMH).
- **High display scaling:** windows that Windows capped at the screen height shrink to fit instead of being cut off.
- Two high-effort code reviews; every finding fixed except the log file's line order (`docs/known-bugs.md`).
- Merged before the extensive smoke test (sections O and P, the release-candidate checks): the owner asked to merge after the `-rc` release build worked (2026-12-13). Those items stay open in `docs/private/human-todo.md`.
- 474 unit tests.

## v0.7: hardening and secondary windows (2026-12-10)
Branch `v0.7-hardening`. Decisions: `docs/decisions/v0.7.md`. Devlog: `docs/devlog/v0.7.md`.
- **Secondary windows** for a second account at once: "Open secondary window" (Configuration → General) starts the exe with `--secondary --data-dir <folder>`. The window shows only profiles, LAUNCH, server status and the console; the title ends in `[Secondary]`. It never writes settings, never swaps bindings or graphics sets (the console says so), starts no companion apps, writes no log file and doesn't auto-run. Several may run at once.
- A second normal start shows a warning (named mutex per settings folder), then opens.
- `--data-dir` and `--secondary` startup arguments (`StartupArgs`); a read-only `AppStore`.
- Fixes from the external review: junction reads share everything and check the buffer; the swap lock covers set changes and a failed cleanup never hides the original error; the swap lifecycle moved into `OptionsSwapRunner` (B1); `LastProfileId` cleared on delete; save errors in dialogs are warnings that keep what was typed; async work stops when the window closes; dialogs and processes are disposed.
- One layout rule for UI built in code (`CodeLayout`, C1): the sets pages and the companion rows use it, with no-overlap tests at 100–200%. The two code-built dialogs now autoscale. `ListView` columns zoom with the window; a hand-widened column stays. The saved zoom is limited at the saved monitor's DPI.
- `ConsoleLog`: two writers on one file no longer overwrite each other; if rotation fails it keeps appending.
- Merged without the smoke test and without a separate code review: the owner asked to merge and test extensively later (2026-12-10). The v0.7 smoke items stay open in `docs/human-todo.md`.
- 375 unit tests.

## v0.6: companion apps (2026-12-09)
Branch `v0.6-companion-apps`. Decisions: `docs/decisions/v0.6.md`. Devlog: `docs/devlog/v0.6.md`.
- Companion apps tab (Console | Companion apps | Configuration): a list of exes (EDMC, VoiceAttack, an ED-UP update and similar) with icon, mode and status; Add, Edit, Remove, Move up/down, Start, Start for this launch and Kill; a global "Start companion apps with launches" switch (on with the first app). Stored in `gui_companions.json`.
- Two modes: **pre-launch** (runs before every run and is waited for, output prefixed into the console, tokens masked) and **parallel** (started right before min-ed-launcher). Arguments can use `{gameDir}` and `{productDir}`; the product folder is detected on disk, with a per-profile override.
- "Close it when the game quits" (on by default, parallel only): apps the launch started are closed once Elite has exited, before the auto-close countdown. Apps that were already running are left alone. Closing the GUI mid-game leaves them running.
- Profiles: a "Start companion apps" switch and a ticked app list; "default on" apps are pre-ticked.
- ED-UP: when its launcher is found, the tab offers to add it as a pre-launch update with its hook arguments.
- Apps that need admin are retried with a UAC prompt; Steam's `SteamAppId`/`SteamGameId` aren't passed on.
- Two code reviews (high), every finding fixed. Smoke test M: the owner asked to merge without reporting the items one by one.
- 325 unit tests.

## v0.5: window zoom (2026-12-09)
Branch `v0.5-window-zoom`. Decisions: `docs/decisions/v0.5.md`. Devlog: `docs/devlog/v0.5.md`.
- The main window can be resized by dragging an edge or corner. Its shape stays the same, and the whole layout (positions, sizes, text, console) zooms with it, live while dragging. Range: 75% up to what fits the screen; a window too big for the screen at startup opens shrunk to fit.
- Zoom and position are saved on close (`windowZoom`, `windowLeft`, `windowTop` in `gui_settings.json`) and restored at startup; a position that's off every screen falls back to the default. Maximize stays off; Aero Snap sizes are corrected to the window's shape.
- Add CMDR, Add/Edit profile and the name prompt open at the main window's zoom.
- `WindowZoom` (geometry) and `FormZoom` (layout from a snapshot, WinForms autoscaling switched off inside the window), `MainForm.Zoom.cs`. Smoke test section L.
- Not separately code-reviewed: the owner asked to merge after the smoke test.
- 247 unit tests.

## v0.4.1: review fixes (2026-12-09)
Branch `v0.4.1-review-fixes`.
- Auto-launch at startup no longer starts a second launch when the user launched by hand first.
- An out-of-range `autoRunDelay` in `gui_settings.json` is clamped to 0-60 instead of failing startup (the file isn't rewritten).
- A failed settings save while closing no longer skips cancelling the launch and restoring swapped sets.
- Cancelling during the set swap no longer starts min-ed-launcher.
- "Load into game" no longer reports a failure when only deleting old backups fails; the console shows a warning.
- Removed the unused `LauncherProcess.LoginRequired` event; fixed stale comments, the installer User-Agent version and a docs heading.

## v0.4: release packaging, console log, bindings and graphics sets (2026-12-09)
Branch `v0.4-release-log`. Decisions: `docs/decisions/v0.4.md`. Devlog: `docs/devlog/v0.4.md`.
- Release script `build-release.ps1`: runs the tests, then builds a standalone and a needs-.NET 10 single-file exe plus a zip of each in `dist\<version>\`. The window title shows the version. The README has a "Download and first run" section.
- Console log to a file (`logToFile`, off by default): `launcher_gui_logs\console.log` next to the exe (fallback `%LOCALAPPDATA%\ed-min-launcher-gui\launcher_gui_logs`), rolled over at 5 MB, tokens masked like the console, one line per countdown.
- Bindings and graphics sets: named copies of the game's `Options\Bindings` and `Options\Graphics` folders in `%LOCALAPPDATA%\ed-min-launcher-gui`. A profile can pick one of each (`bindingsSet`, `graphicsSet`). On launch the game's folder is swapped for a directory junction to the set, and put back when the game closes; if the game changed the set, the previous version is kept as a backup (10 per set). Leftover swaps are recovered at startup and before each launch; nothing is swapped while Elite runs. Bindings and Graphics tabs: save the current folder as a set, load a set into the game for good, rename, delete, open the folders.
- Profile order: ▲/▼ on the Profiles tab. The order is the order of `gui_profiles.json`.
- "Steam account" as a profile's account (`steamAccount`): logs in with `/steam`, no CMDR needed; refused with a message when the GUI wasn't started by Steam.
- `MainForm.cs` split into partial files by area. Code review (high): 7 findings, all fixed.
- 206 unit tests. The two v0.3 known bugs (countdown fallback, launch log argument boundaries) are still open.

## v0.3: Steam login, tests, dark mode (2026-12-08)
Branch `v0.3-steam-tests`. Decisions: `docs/decisions/v0.3.md`. Devlog: `docs/devlog/v0.3.md`.
- Unit tests: xUnit v3 project `ed-min-launcher-gui.Tests` (130 tests), temp folders and injected paths only. `LaunchArgs` and `LoginPromptMatcher` extracted, `GameDirDetector` testable.
- Steam login mode: a per-profile "Use Steam login when started from Steam" flag (`steamCompatible`). Started by Steam, those profiles launch with `/steam`; otherwise `/frontier <alias>` as before. The launch line says which login is used.
- Login status: the CMDRs tab shows `(not logged in)` for aliases without a stored min-ed-launcher login (existence check only), refreshed when the window is activated.
- Colour mode: System/Light/Dark (`colorMode`), applied on the next start. Labels, console and tab pages readable in dark mode.
- Hide login tokens (`hideTokens`, default on): ServerToken, MachineToken, AuthToken and Epic refresh tokens are masked in the console, per line (`\n` or `\r`).
- Per-profile extra min-ed-launcher arguments (`extraArgs`), appended after the GUI's own.
- min-ed-launcher now gets `/autoquit waitForExit`, so auto-restart and auto-close wait for the game to close (a bare `/autoquit` quits as soon as the game starts).
- The start, restart and close countdowns update one number in place.
- Review: two items left as known bugs (countdown fallback with late output, launch log hides argument boundaries).

## v0.2: Modernise (2026-12-08)
Branch `v0.2-modernise`. Decisions: `docs/decisions/v0.2.md`. Devlog: `docs/devlog/v0.2.md`.
- Repo hygiene: `.gitignore`; build output, IDE state and the `.pfx` are no longer tracked.
- SDK-style project on `net10.0-windows`, nullable everywhere, System.Text.Json, no NuGet packages. ClickOnce, `packages.config`, `App.config` and `AssemblyInfo.cs` are gone.
- `AppStore`: one typed store for the three `gui_*.json` files, with atomic saves, safe ids, backups of unreadable files, and tolerance for missing or extra fields. min-ed-launcher's files are never touched. Debug builds use a dev folder; any build takes `--data-dir`.
- Deleting a CMDR is blocked while profiles use it. Profile delete works. Selecting nothing no longer crashes.
- The game folder is detected from Steam, Epic or Frontier installs. The game folder has a Browse button.
- The in-GUI login is removed. `LauncherProcess` streams output, spots min-ed-launcher's login prompt, stops it and tells the user to log in manually.
- Launch state machine: start countdown, auto-restart loop (stops after an error), auto-close, cancel, and a confirmation before closing while running. The console is capped.
- Server status uses a timeout and shows UNKNOWN when it fails.
- min-ed-launcher installer: GitHub release list with a version dropdown, `CompatibleVersion`, async download with progress and an idle timeout.
- Code-review fixes: readable load and save errors, profile editor keeps a missing CMDR or product empty, game folder detection off the UI thread.
- `README.md` and the docs set.

## v0.1: prototype (before 2026-12)
WinForms on .NET Framework 4.8. CMDR and profile management stored as `gui_*.json` in min-ed-launcher's config folder. Launches min-ed-launcher with `/autorun /autoquit /frontier <alias>` plus product/VR/dry-run, streams output into a console tab, and supports auto-launch, auto-close and auto-restart. Shows server status. Can download min-ed-launcher v0.12.2. An in-GUI login was started but never worked.
