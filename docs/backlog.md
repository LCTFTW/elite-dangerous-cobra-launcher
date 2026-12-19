# Backlog

Not in scope until moved into `docs/plan.md` during a version's design phase. Newest ideas at the bottom.

## Before 1.0 (owner, 2026-12-14)
The first real release is 1.0. Before it, besides v0.8.2 (rename, icon), v0.9 (installer, updates, download checks, known apps; `docs/decisions/v0.9.md`) and v0.9.1 (the known apps list, `docs/plan.md`):
- **v0.11 (done 2026-12-19):** the launch moved out of `MainForm` into `LaunchCoordinator`, tested against `FakeLauncher` (`docs/changelog.md`). The items below are built the way "2.0 UI" asks (logic in classes without UI).
- **More known apps (owner 2026-12-17):** **2026-12-18:** EDCodex's tool list was checked for more presets ("More known apps from EDCodex"); none is widely used or recent enough to need adding before 1.0 (owner). Since v0.9.1 a preset is only an entry in `known-apps.json`, so any of these can go in later. EDEngineer, SRVSurvey and VoiceAttack were left out of v0.9.1's list: no confirmed install folder or exe name (EDEngineer: a `setup.exe` that downloads the app, repo archived 2025; SRVSurvey: Microsoft Store or a zip with `setup.exe`; VoiceAttack: Steam or its own installer). Add each once someone has it installed and sends the exe path and its uninstall entry name (`docs/decisions/v0.9.1.md`).
- **v0.12 (owner, 2026-12-18): bindings improvements and the viewer** ("Open EDRefCard" became an upload, a local control viewer, the crash log): designed 2026-12-19, `docs/plan.md` (moved there with the keybinds items below).
- **Order to 1.0 (owner, 2026-12-19, `docs/decisions/v0.12.md` "Road to 1.0 after v0.12"):** v0.12.1, v0.12.2, v0.12.3, v0.13, then the polish update and the 1.0 release-candidate test below.
- **v0.12.1 (owner, 2026-12-19): joystick support in the viewer, better controller support:** gamepad names (A/B/X/Y and LB/RB, PlayStation's own, the Steam Input virtual pad named), HOTAS and joystick names (buttons, hats, axes, per device where known), and a device test (press a button on a connected controller and the viewer jumps to its control). The device test reads controllers live: decide how (a Windows API such as XInput/DirectInput through P/Invoke, or a new library, which needs a decision) at design. Not a controller picture (`docs/decisions/v0.12.md`).
- **v0.12.2 (owner, 2026-12-19): backups and versions of bindings sets:** primitive, keep it simple (KISS): copies of a set's files kept beside it, a list of them, and restoring one. No git or anything like it. Details (when a copy is made, how many are kept, where) at design.
- **v0.12.3 (owner, 2026-12-19): the Bindings tab split in two:** the sets list on the left; on the right a tab showing either the selected set's versions (v0.12.2) or its primary bindings, the important ones (which controls count as important: at design). Note: "2.0 UI" says no more WinForms polish before 2.0; this one is the owner's choice, so keep its logic in classes without UI as that entry asks.
- **v0.13 (owner, 2026-12-19): the same treatment for the Graphics tab:** a viewer for graphics sets, backups and versions, and the split view, as v0.12 to v0.12.3 did for bindings.
- **Profiles and CMDRs in one tab (owner, 2026-12-19):** combine the Profiles and CMDRs tabs into one. Before 1.0; which version, and the layout (v0.10's twin lists, the CMDR right-click menu, Log in), at design.
- **Polish update, the last before 1.0 (owner, 2026-12-18):**
  - **Two known bugs:** "Launch log hides argument boundaries" (quote empty or spaced arguments in the log line) and "Countdown can fall back to one number after another" (fresh line when the console tail doesn't match). The log-order bug can wait.
  - **Open the exe's folder (owner, 2026-12-18):** an "Open folder" item in the Companion apps tab's right-click menu, opening the selected app's exe folder in Explorer (the folder only; nothing is run).
  - **ODMH with its launcher, so it updates (owner, 2026-12-18):** the v0.9.1 preset starts `program\Elite Dangerous Odyssey Materials Helper.exe` directly (`docs/decisions/v0.9.1.md`), so ODMH never updates itself. Its launcher is a stub that updates, starts the program exe and exits; the v0.8 stub tracking (`CompanionTracker`) already counts and closes the program it started, and v0.11 fixed its exit check. Options: (a) the preset points at the launcher; (b) two presets, the launcher (updates) and the program (faster); (c) the program exe stays, with a note that updates need the launcher. Recommended: (a), after one check on the owner's PC that "close when the game quits" closes the program started through the launcher, an update included (the follow time is 2 minutes). The launcher's exe name has to come from a real install. The owner decides at design.
  - **README work:** it needs work in general (owner). Includes the screenshots and check below, and the Troubleshooting section from "README polish".
  - **VirusTotal scan in `release.yml`:** upload each release asset through the VirusTotal API v3 and put the report links in the draft release's notes. The link is `https://www.virustotal.com/gui/file/<sha256>`, known as soon as the hash is, so the workflow doesn't wait for the scan. Plain `curl` in the workflow, no third-party action. Files over 32 MB (the single-file exes) need `GET /files/upload_url` first. The owner makes a free VirusTotal account and stores its API key as a repository secret (`VT_API_KEY`); free keys allow 4 requests a minute, enough for a release's few files. If the key is missing, the step is skipped with a warning, not a failed release. Uploaded files are shared with VirusTotal's partners, which is fine for public release files. Note it in `docs/decisions/` when built.
  - **README screenshots (owner, 2026-12-17):** retake `docs/images/*.png` after the v0.10 layout change (twin CMDR and profile lists), with the README check below. Check they show no real CMDR names.
  - **README check (owner, 2026-12-17):** one pass over the whole README before 1.0, replacing the v0.8.1, v0.8.2 and v0.9 checks (`docs/decisions/v0.9.md`).
- **1.0 release-candidate test (owner, 2026-12-18):** after the polish update, on the owner's laptop with a fresh install of everything (Windows user, Steam, the game, min-ed-launcher, companion apps), with a Release build: Setup on a PC without .NET, a full pass over `docs/smoke-test.md`, a real Velopack update from the last 0.x to the release candidate, 150% scaling, light and dark. Replaces the open smoke test items in `docs/private/human-todo.md` (v0.7 to v0.11): Claude writes the checklist then and folds the old items into it.

## After 1.0 (owner)
Not a version order, just what's set for after 1.0: "In-GUI Frontier login", "2.0 UI", "cAPI: CMDR status", "Epic accounts through Legendary". **After 2.0 (owner, 2026-12-18):** "News tab" and the ED-UP settings ("ED-UP support", Settings): both are mostly UI work, so they wait for the new UI. **After the new UI (owner, 2026-12-19):** the bindings editor ("Keybinds follow-ups", Keybind editor) and a local copy of EDRefCard ("Keybinds follow-ups"), among others.

## Several CMDRs at once (after v0.10, owner 2026-12-17)
Launch several CMDRs at once with one profile. v0.10 split the CMDR from the profile (`docs/decisions/v0.10.md`); this builds on it. The UI overhaul may rethink the CMDR list (sidebar, cAPI status line).

## In-GUI Frontier login
The console-window "Log in…" button moved to v0.8.1 (`docs/plan.md`).

**After 1.0 (owner, 2026-12-14, `docs/decisions/v0.9.md`):** a login popup. "Log in..." opens a dialog with Email, Password and Verification code fields and a small read-only output box. Behind it runs the same `/frontier <alias> /dryrun` as today, in a hidden Windows pseudo-console (ConPTY), for the login run only; normal launches keep their pipes. "Open in a console window" keeps v0.8.1's way. Changes the `CLAUDE.md` credentials rule and the README's security note when it's built.
- Why ConPTY: min-ed-launcher (v0.14.0, `Console.fs`) reads the password with `Console.ReadKey(true)`, which throws on redirected stdin. Username and 2FA code use `ReadLine`. Prompts, all without a newline: `Username (Email): `, `Password: `, `Enter verification code that was sent to <email>: `. No "remember me" prompt; it saves the login after a successful 2FA.
- Costs: Win32 calls (`CreatePseudoConsole`, `CreateProcess` with `STARTUPINFOEX`), our own pipes and exit code, a hand-quoted command line instead of `ArgumentList`, filtering VT sequences and wrapping out of the output. Only the smoke test can check the real run; the filter and quoting get unit tests.
- Lessons from v0.1's failed attempt: show the dialog on the UI thread, write real input + `\n` and flush, and detect prompts on partial lines (no newline). Never log the password.

## WPF rewrite
XAML + MVVM for cleaner styling and binding. Weigh against WinForms on .NET 10 with dark mode. Only worth it if the UI grows a lot. **2026-12-18:** now the proposed direction for the UI overhaul, see "2.0 UI".

## More test automation
Unit tests arrive in v0.3 (`docs/decisions/v0.3.md`). The remaining layers, each useful alone:
2. **Fake min-ed-launcher** (v0.11, `docs/plan.md`): a tiny console exe in its own project (`FakeLauncher`) that prints scripted output (login prompt without newline, "Press any key to quit...", slow output, exit codes) and echoes its args. Lets `LauncherProcess` and the launch loop be tested with no game or account.
3. **CI**: moved into v0.8 (`docs/plan.md`).
4. **UI automation (later, optional)**: FlaUI driving the real GUI with an isolated data folder and the fake launcher. Needs a way to point the app at another data folder and launcher (command-line switch), and a change to the "never run the app" rule for that isolated mode.
Smoke tests then shrink to what needs a real install: a real launch, Steam/overlay, real login state.

## Steam overlay for Frontier-login profiles
The owner wants a workaround (2026-12-08, again after v0.3 testing). Options looked at on 2026-12-08, all set aside for v0.3:
- Ask min-ed-launcher for an option to pass `/steam` with `/frontier` (unknown whether the game accepts that combination).
- A small native proxy DLL (e.g. behind ED-UP's `advanced.real_dll`, or an ASI loader) that loads `steamclient64.dll` + `GameOverlayRenderer64.dll` before device creation. Unproven; needs a C++ component, a decision, and reinstalling after a Steam file verify.

## Keybinds follow-ups (from the v0.4 keybinds item)
Bindings sets per profile shipped in v0.4. Left from the owner's original item:
- **"Open EDRefCard" button:** moved to v0.12 (`docs/plan.md`).
- **Local control viewer:** moved to v0.12 (`docs/plan.md`), readable controller names and a device test to v0.12.1 ("Before 1.0").
- **Local EDRefCard (owner, 2026-12-19, after the new UI):** make the reference card inside the app instead of uploading the file, a local copy of what EDRefCard does. Check EDRefCard's license and where its device pictures come from at design.
- **Keybind editor (owner, 2026-12-19: after the new UI):** a much bigger separate item. The `.binds` XML is documented by the community, but joystick and controller input (DirectInput/XInput device and axis names, capturing button presses) is most of the work.

## ED-UP support (owner, 2026-12-08)
ED-UP (ED Unofficial Patch, https://github.com/characterecho-sean/ed-unofficial-patch, MIT) is a `d3d11.dll` mod plus its own launcher, `ed-up-launcher.exe`. Read on 2026-12-08: the launcher is mostly the mod's installer/updater (signed manifest, verified downloads, repair, elevated copy for Program Files), a C++ port of min-ed-launcher's sign-in and launch, and the mod's settings window. Sources: its `wiki/The-launcher.md` and `docs/design-launcher-2026-11-07.md`.

- **Owner decision (2026-12-08): ED-UP never launches or manages the game.** min-ed-launcher keeps doing that. We don't copy ED-UP's install code either: it's a security boundary (DLLs beside the game) and tied to their release format, which changes. We call their launcher for mod work only. We already pass `/vr` (`LaunchArgs.cs`; min-ed-launcher adds `/novr` itself), so nothing to take from there.
- **Pre-launch hook:** moved to v0.6 (companion apps, "Add ED-UP").
- **Settings (after 2.0, owner 2026-12-18):** if ED-UP is installed, manage its settings from the GUI (per profile, if that makes sense). Its config is ini files in the game folder (`edup.ini`, plus `edup-flat.ini` for flat; older installs use `edvr.ini`), with named presets and settings that need a game restart. Check their current docs for the format first, and whether their settings table (shipped as data in their core asset) can drive our editor. Writing their files needs a decision (backups, never while the game runs). Alternative: a button that opens their own settings window, if it can be opened without it launching anything. Related: the overlay idea above uses its `advanced.real_dll`.
- **Installer for the installer:** if ED-UP isn't installed, offer to download `ed-up-launcher.exe` from their latest GitHub release (like the min-ed-launcher download) and run it once so it registers itself and installs the mod. Check the asset's SHA-256 against the `digest` GitHub's release API returns. Their exe does its own signature checks from there. Open: their first-run flags (`--install --dir`?), and whether to show the stable or RC channel.

## UI refresh (owner, 2026-12-08, low priority)
The current UI is fine for now. Includes the tab headers, which stay light in dark mode because WinForms on .NET 10 doesn't theme them (owner-drawn tabs would fix it). See also "WPF rewrite". **2026-12-18:** replaced by "2.0 UI"; no more WinForms polish (owner-drawn tabs dropped).

## Code signing (from v0.4 release packaging)
Unsigned exes get a SmartScreen "unknown publisher" warning; the README explains "More info, Run anyway". Signing needs a certificate (cost, and the `*.pfx` rules). Owner, 2026-12-14: later, not tied to v0.9. Options looked at: SignPath Foundation (free for open source, signs from CI with a manual approval per release, publisher shown as SignPath Foundation), Azure Trusted Signing (about $10/month, own name, check eligibility), a bought OV certificate (hardware key, awkward in CI).

## Companion apps follow-ups (from v0.6 non-scope)
- Shortcuts (`.lnk`), scripts (`.bat`/`.cmd`) and `steam://` URLs as companion apps (v0.6 takes `.exe` only).
- Apps that start once the game is up, or after it has shut down (like min-ed-launcher's `shutdownProcesses`).
- ED-UP under Program Files: its hook doesn't elevate itself (exit 3); the GUI could offer to run it elevated.

## 2.0 UI (owner, 2026-12-18)
The UI overhaul, after 1.0, probably 2.0 itself. The owner had mockups made with Google AI Studio (`docs/private/2.0-ai-studio-mockups/`, local only: they show real CMDR names, never copy them into the repo). Owner: their details are suggestions; take the good ones. The direction:
- A sidebar instead of tabs within tabs: Run (Console, Companion apps with a running count) and Configure (Profiles, CMDRs, Bindings, Graphics, General, with counts). Dry run and "Second account window" at its foot.
- The v0.10 launch bar along the bottom: CMDR list, profile list, a summary column with the server status, and a big button that says "LAUNCH (DRY RUN)" in dry run and turns into a red "STOP GAME" while the game runs.
- The profile editor inside the Profiles page (list on the left, editor on the right, "changes save automatically") instead of a dialog.
- Companion apps as a table: icon, name, "on in new profiles" or "opt-in per profile", mode, on exit, status, and Start, edit, move up/down, delete per row.
- CMDRs as rows with alias, login state, Log in / Re-authenticate and delete. Bindings and graphics sets as rows with "used by" profiles and the date, Load into game, Rename, delete.

**Framework.** The owner finds WinForms too dated. Compared on 2026-12-18:
- **WPF with .NET's built-in Fluent theme** (`ThemeMode`, .NET 9+), recommended: Windows 11 look, light/dark, no NuGet package (part of the Windows Desktop runtime), single-file publish keeps working, mature, real modal dialogs, and it renders off-screen in tests (`RenderTargetBitmap` on an STA thread), so layouts can still be checked without running the app. `ThemeMode` is still experimental in .NET 10 (warning WPF0001, needs a decision to suppress).
- **WinUI 3:** the most native look (`NavigationView` is the sidebar), but the Windows App SDK package and a Windows-version target framework (two decisions), unpackaged self-contained for Velopack, single-file unreliable (the zip becomes a folder), a bigger download, no off-screen rendering (every layout check moves to the smoke test), one in-window dialog at a time, its own `Main` so Velopack's hook runs first, check `dotnet build` on CI. Roughly 1–2 sessions more than WPF.
- Either needs a recorded decision and the "WPF/Avalonia rewrite" line in `CLAUDE.md` changed. The window zoom (`FormZoom`/`WindowZoom`/`CodeLayout`) goes away; a `Viewbox` keeps the locked-ratio zoom if wanted.

**WPF mockup (2026-12-18):** `docs/private/2.0-wpf-mockup/` (local only): a throwaway WPF app (source) that renders the window off-screen to PNG (`renders/`, dark and light, placeholder CMDR names). Learned from it:
- The Fluent theme follows the Windows accent colour. The owner's is black, so accent buttons came out gray. The app must set its own accent: override the `Accent*` brushes in the application resources (`AccentButtonBackground*`, `AccentFillColor*Brush`, `AccentTextFillColorPrimaryBrush`, `TextOnAccentFillColorPrimaryBrush`); the mockup didn't yet cover the checkbox and list-selection keys. Setting `ThemeMode` on the window as well as the application hid the app-level overrides; set it on the application only.
- The theme's critical red is pastel in dark mode: STOP GAME needs its own colour.
- Fluent controls are taller than WinForms': the launch bar's lists need more height, and long pages need a `ScrollViewer`.

**Review notes on the AI Studio mockups worth keeping:** dry run and the secondary window appear twice (sidebar and General), pick one place each; the bottom lists show 3 of 5 rows with no scroll cue, and v0.10 adds the Steam account entry; say "Saved login", not "Authenticated" (`LoginStatus` only knows a saved login exists); keep a confirmation on every delete; STOP GAME is a new feature (needs a decision: saves, auto-restart, restoring the swapped sets); auto-save in the profile editor needs answers for half-typed names, read-only secondary windows and edits while a game runs with sets swapped. The General page must keep v0.9's Updates box.

**Estimate:** about 11–13 build sessions with v0.11 done (spike 1: WPF Fluent and WinUI 3 side by side with the sidebar and launch bar, Velopack, CI build, publish size, console speed, test rendering; shell, theme and launch bar 2; pages 4–5; dialogs and setup wizard 2; smoke test, docs, README screenshots 1). Split it into 2–3 versions so each smoke test (every page, light and dark, 100% and 150%) stays manageable.

**Until then (owner, 2026-12-18):** new pre-1.0 features keep their logic in classes without UI, with tests, and only a thin WinForms layer on top, so 2.0 replaces only that layer: the control viewer's `.binds` parser and readable names, the News tab's fetching, ED-UP's ini reading and writing. No more WinForms polish.

## After the public release (left from the v0.8 design, 2026-12-10)
v0.8 took the license, rename, repo files, CI, release workflow and README (`docs/decisions/v0.8.md`). Left here:
- **Signing:** apply to SignPath Foundation after launch. Scan each release with Defender and VirusTotal, and link the report.

## News tab (owner, 2026-12-09)
**After 2.0 (owner, 2026-12-18):** UI work, and cAPI is available by then. Note: cAPI has `/communitygoals` but no news or GalNet endpoint in the community docs, so news itself would still come from the CMS JSON:API below.
A tab with Elite news, like the official launcher. The page the official launcher loads (`https://hosting.zaonce.net/launcher/elite/en.html`, checked 2026-12-09) has no news: an old Drupal page in IE9 mode with a background image, links (account, support, forums, store, manual) and "For news, see https://www.elitedangerous.com/news". Real news comes from Frontier's CMS JSON:API, per community notes (unofficial, test before relying on them): `https://cms.zaonce.net/en-GB/jsonapi/node/news_article` and `.../galnet_article`. Idea: a native list (title, date, summary; click opens the browser), fetched async like the server status, no embedded browser (WebView2 would be a NuGet package and needs a decision; the built-in `WebBrowser` is IE-based).

## README polish (owner, 2026-12-10)
v0.8 got four screenshots (owner's, 2026-12-13, `docs/images/`). Later: retake them when the UI changes (without the mouse pointer), and make the README look nicer. A Troubleshooting section (owner, 2026-12-13: "later"): "isn't logged in", the game not starting (Console tab, min-ed-launcher's issues), antivirus false positives (checksums, attestation), and how to get a log file for a bug report.

## cAPI: CMDR status (after 1.0, owner 2026-12-17)
The owner's Frontier Companion API (cAPI) access was approved. Read-only data, no game login or launch: `/profile` (name, credits, ranks, ship, last system and station), `/fleetcarrier`, `/market`, `/shipyard`, `/communitygoals`, `/journal`, `/visitedstars`. Live host `companion.orerve.net`, Legacy `legacy-companion.orerve.net`. Community docs: github.com/Athanasius/fd-api.
- **Use:** a status line per CMDR in the v0.10 sidebar (ship, location, credits, when read); the setup reads the commander name; refresh once after the game exits; fleet carrier box for owners.
- **Auth:** OAuth2 with PKCE on `auth.frontierstore.net` in the browser; no client secret needed. Access tokens ~4 h, refresh tokens for at most 25 days, then approve again. Redirect: probably a loopback listener; check what the developer page allows.
- **Rules:** User-Agent `EDCD-<Name>-<version>`; about one request a minute; `/journal` not polled live. Read Frontier's developer terms first (consent, data use, whether the Client ID may be public).
- **Needs a decision first:** tokens touch the `CLAUDE.md` credentials rule. Proposal: opt-in per CMDR, browser only, our own DPAPI-encrypted file never next to min-ed-launcher's files, a Disconnect button. The Shared Key never goes in the repo or a build. README "What it changes" gets the connection. No new package.

## Epic accounts through Legendary (after 1.0, owner 2026-12-18)
Launch CMDRs whose game is owned on Epic without the Epic Games Launcher, by automating the Legendary step from min-ed-launcher's README ("Epic account via Steam"; Legendary: github.com/derrod/legendary, an unofficial command-line Epic client). Today a copy bought on Epic can't launch from the GUI: a Frontier login (`/frontier <alias>`) doesn't see the Epic-owned game. Epic detection of the game folder was dropped in v0.8 (`docs/decisions/v0.8.md`); this is about the account, not the game folder.

- **What min-ed-launcher takes (README, read 2026-12-18):** `-auth_password=<code>`, an Epic exchange code, listed as a shared argument (not Steam-only). `legendary get-token` prints one; it's single-use, so a new one is needed every launch. There is no `/epic` flag.
- **Flow (proposal):**
  - A CMDR gets a login type: Frontier alias (today) or Epic. A new JSON field, missing means Frontier (`docs/data.md`).
  - One Legendary config folder per Epic CMDR, under our data folder, chosen with the `LEGENDARY_CONFIG_PATH` environment variable, so several Epic accounts can sit side by side.
  - "Log in…" for an Epic CMDR runs `legendary auth` in a console window (the v0.8.1 pattern): the user logs in to Epic in the browser; the GUI never sees the password.
  - Each launch: run `legendary get-token` hidden, read the exchange code, start min-ed-launcher with `-auth_password=<code>` (through `ArgumentList`), in the chosen game folder (Steam's files work).
  - Getting Legendary: download it from its GitHub releases with a SHA-256 check against the release API's `digest` (like `MinEdLauncherInstaller`), or browse to an existing `legendary.exe`.
- **Needs decisions first:**
  - **Credentials rule [hard]:** the GUI would handle a login token for the first time. The exchange code must never reach the console, the log file or our JSON (`TokenMasker` masks Epic refresh tokens, not `-auth_password` yet). Legendary's own token files get the same treatment as min-ed-launcher's login files: never read, written or logged by us. Changes the `CLAUDE.md` rule and the README's security note.
  - **A third-party tool:** not a NuGet package but a separate exe we download or the user installs. An unofficial Epic client (Heroic builds on it): a grey area with Epic. Check its maintenance status and licence (we only run it, never bundle its code).
- **Check in a spike (owner's Epic account with Elite needed):** what `get-token` prints on Windows (only the code, or more); `-auth_password` without Steam; separate config folders per account; how long a Legendary login lasts before the browser is needed again; `/restart` (the README says Epic restarts need a privileged token from Legendary or Heroic: check in min-ed-launcher's source whether it finds Legendary's token outside the default folder, or separate folders break restarts).
- **Size:** about 1 spike session, then 2–3 build sessions (login type, Legendary download or browse, login and launch steps, masking, docs, README "What it changes on your PC").

## More known apps from EDCodex (owner 2026-12-18: no rush, not before 1.0)
EDCodex lists about 300 Windows tools (https://edcodex.info/?m=tools, read 2026-12-18; no download links or ratings on the list itself, each entry has its own page). Most are websites, EDMC plugins, mods or Discord bots. Desktop apps run beside the game that the known apps list doesn't have yet (v0.9.1 has ED-UP, EDMC, EDDiscovery, Odyssey Materials Helper, EDHM-UI, Elite Observatory, EDCoPilot, Elite Intel, Exploration Buddy, EDDI):
- **Already waiting:** EDEngineer, VoiceAttack (and SRVSurvey, not on EDCodex).
- **Likely worth it:** Trade Computer Extension Mk.II, Elite VR Cockpit (VR players), Elite Dangerous Orrery, ED Live Dashboard, EDScout, TTS4ED, Keyboard/HOTAS Reference Sheet Generator.
- **Niche hardware:** MFD Cougar Display, EDXLC (X52 Pro lights), Elite G19s Companion App.
- **Not presets:** websites and web apps, EDMC plugins (they run inside EDMC), mods (EDFX, EDPE; ED-UP is the exception), other launchers (Add On Helper, ED Unified App, min-ed-launcher itself), dead tools (EliteOCR).
Same rule as v0.9.1: each needs a confirmed exe path and uninstall entry name. For open-source apps the installer script (Inno Setup, WiX, Squirrel) in their repo may give both without installing; check that first, then confirm on a real install where the script is unclear. Check each is still maintained (EDCodex's "Updated" date).
