# Backlog

Not in scope until moved into `docs/plan.md` during a version's design phase. Newest ideas at the bottom.

## Before 1.0 (owner, 2026-12-14)
The first real release is 1.0. Before it, besides v0.8.2 (rename, icon) and v0.9 (installer, updates, download checks, known apps; `docs/decisions/v0.9.md`):
- **Known apps list (v0.9.1, owner 2026-12-14):** v0.9 builds the `known-apps.json` system with ED-UP only. v0.9.1 adds the apps: EDMarketConnector, EDDiscovery, EDO Materials Helper (ODMH, the launcher-stub case: may need a "real exe" field in the list and in `gui_companions.json`), EDEngineer, VoiceAttack (often under Steam), EDHM-UI, SRVSurvey, Elite Observatory. Check each one's install paths first. Registry lookups if a path rule isn't enough. **Remind the owner at design and release time:** v0.9.1 is the first end-to-end test of the Update button (decision 2026-12-17, `docs/decisions/v0.9.md`): before publishing v0.9.1, the owner has v0.9.0 installed with Setup; after publishing, "Check now" → "Update to 0.9.1" (25/50/75/100% in the console, closes, restarts as v0.9.1 with settings kept), and the same in the friend's copy. The release notes say to reinstall with the new Setup if the update fails.
- **"Open EDRefCard" button, and a local control viewer:** see "Keybinds follow-ups". The viewer shows a bindings set's controls inside the launcher, without uploading anything.
- **News tab:** see "News tab".
- **ED-UP settings:** see "ED-UP support", Settings.
- **README check (owner, 2026-12-17):** one pass over the whole README before 1.0, replacing the v0.8.1, v0.8.2 and v0.9 checks (`docs/decisions/v0.9.md`).
- **CMDR and profile split, CMDR sidebar (v0.10, owner 2026-12-17):** pick the CMDR and the profile separately; a launch is CMDR + profile. See "CMDR and profile split".

## CMDR and profile split (v0.10, owner 2026-12-17)
Today a profile carries its CMDR, so 3 CMDRs × 3 setups means 9 profiles. Instead: a CMDR selector (sidebar or a second tab row at the top, to decide in the design; a sidebar scales past ~5 CMDRs and has room for a status line, later the cAPI's) and the profile list, chosen separately.
- **Profile keeps:** product, VR, auto-restart, extra args, bindings and graphics sets, companion apps, product folder, Steam-compatible. **CMDR side:** who logs in; "Steam account" becomes an entry in the CMDR list instead of a profile setting.
- **Which CMDR (owner):** the last used CMDR, unless the profile has one (its existing `CmdrIndex`). Keeps old files loading and old versions working on new files. New setting `lastCmdrIndex` next to `lastProfileId`; auto-run launches that pair.
- **Duplicates:** profiles that only differed by CMDR stay as they are; no merge (owner: only two users so far).
- **To check in the design:** every way a launch starts with a profile already chosen (auto-run, Steam launch option, `--setup`, secondary windows) also needs the CMDR. The setup creates and selects both. The main window's layout changes (zoom and scaling gotchas).
- **Later (owner: future todo):** launch several CMDRs at once with one profile.

## In-GUI Frontier login
The console-window "Log in…" button moved to v0.8.1 (`docs/plan.md`).

**After 1.0 (owner, 2026-12-14, `docs/decisions/v0.9.md`):** a login popup. "Log in..." opens a dialog with Email, Password and Verification code fields and a small read-only output box. Behind it runs the same `/frontier <alias> /dryrun` as today, in a hidden Windows pseudo-console (ConPTY), for the login run only; normal launches keep their pipes. "Open in a console window" keeps v0.8.1's way. Changes the `CLAUDE.md` credentials rule and the README's security note when it's built.
- Why ConPTY: min-ed-launcher (v0.14.0, `Console.fs`) reads the password with `Console.ReadKey(true)`, which throws on redirected stdin. Username and 2FA code use `ReadLine`. Prompts, all without a newline: `Username (Email): `, `Password: `, `Enter verification code that was sent to <email>: `. No "remember me" prompt; it saves the login after a successful 2FA.
- Costs: Win32 calls (`CreatePseudoConsole`, `CreateProcess` with `STARTUPINFOEX`), our own pipes and exit code, a hand-quoted command line instead of `ArgumentList`, filtering VT sequences and wrapping out of the output. Only the smoke test can check the real run; the filter and quoting get unit tests.
- Lessons from v0.1's failed attempt: show the dialog on the UI thread, write real input + `\n` and flush, and detect prompts on partial lines (no newline). Never log the password.

## WPF rewrite
XAML + MVVM for cleaner styling and binding. Weigh against WinForms on .NET 10 with dark mode. Only worth it if the UI grows a lot.

## More test automation
Unit tests arrive in v0.3 (`docs/decisions/v0.3.md`). The remaining layers, each useful alone:
2. **Fake min-ed-launcher**: a tiny console exe in the test project that prints scripted output (login prompt without newline, "Press any key to quit...", slow output, exit codes) and echoes its args. Lets `LauncherProcess` and the launch loop be tested with no game or account.
3. **CI**: moved into v0.8 (`docs/plan.md`).
4. **UI automation (later, optional)**: FlaUI driving the real GUI with an isolated data folder and the fake launcher. Needs a way to point the app at another data folder and launcher (command-line switch), and a change to the "never run the app" rule for that isolated mode.
Smoke tests then shrink to what needs a real install: a real launch, Steam/overlay, real login state.

## Steam overlay for Frontier-login profiles
The owner wants a workaround (2026-12-08, again after v0.3 testing). Options looked at on 2026-12-08, all set aside for v0.3:
- Ask min-ed-launcher for an option to pass `/steam` with `/frontier` (unknown whether the game accepts that combination).
- A small native proxy DLL (e.g. behind ED-UP's `advanced.real_dll`, or an ASI loader) that loads `steamclient64.dll` + `GameOverlayRenderer64.dll` before device creation. Unproven; needs a C++ component, a decision, and reinstalling after a Steam file verify.

## Keybinds follow-ups (from the v0.4 keybinds item)
Bindings sets per profile shipped in v0.4. Left from the owner's original item:
- **"Open EDRefCard" button:** quick win. Open the EDRefCard site and the bindings folder (or the profile's `.binds` file) so it can be uploaded.
- **Local control viewer (owner, 2026-12-14: before 1.0):** read a set's `.binds` XML and show the controls (action, keyboard key or device button/axis) in a list or card inside the launcher, like EDRefCard but local. Read-only. Needs readable names for the actions and devices.
- **Keybind editor:** a much bigger separate item. The `.binds` XML is documented by the community, but joystick and controller input (DirectInput/XInput device and axis names, capturing button presses) is most of the work.

## ED-UP support (owner, 2026-12-08)
ED-UP (ED Unofficial Patch, https://github.com/characterecho-sean/ed-unofficial-patch, MIT) is a `d3d11.dll` mod plus its own launcher, `ed-up-launcher.exe`. Read on 2026-12-08: the launcher is mostly the mod's installer/updater (signed manifest, verified downloads, repair, elevated copy for Program Files), a C++ port of min-ed-launcher's sign-in and launch, and the mod's settings window. Sources: its `wiki/The-launcher.md` and `docs/design-launcher-2026-11-07.md`.

- **Owner decision (2026-12-08): ED-UP never launches or manages the game.** min-ed-launcher keeps doing that. We don't copy ED-UP's install code either: it's a security boundary (DLLs beside the game) and tied to their release format, which changes. We call their launcher for mod work only. We already pass `/vr` (`LaunchArgs.cs`; min-ed-launcher adds `/novr` itself), so nothing to take from there.
- **Pre-launch hook:** moved to v0.6 (companion apps, "Add ED-UP").
- **Settings:** if ED-UP is installed, manage its settings from the GUI (per profile, if that makes sense). Its config is ini files in the game folder (`edup.ini`, plus `edup-flat.ini` for flat; older installs use `edvr.ini`), with named presets and settings that need a game restart. Check their current docs for the format first, and whether their settings table (shipped as data in their core asset) can drive our editor. Writing their files needs a decision (backups, never while the game runs). Alternative: a button that opens their own settings window, if it can be opened without it launching anything. Related: the overlay idea above uses its `advanced.real_dll`.
- **Installer for the installer:** if ED-UP isn't installed, offer to download `ed-up-launcher.exe` from their latest GitHub release (like the min-ed-launcher download) and run it once so it registers itself and installs the mod. Check the asset's SHA-256 against the `digest` GitHub's release API returns. Their exe does its own signature checks from there. Open: their first-run flags (`--install --dir`?), and whether to show the stable or RC channel.

## UI refresh (owner, 2026-12-08, low priority)
The current UI is fine for now. Includes the tab headers, which stay light in dark mode because WinForms on .NET 10 doesn't theme them (owner-drawn tabs would fix it). See also "WPF rewrite".

## Code signing (from v0.4 release packaging)
Unsigned exes get a SmartScreen "unknown publisher" warning; the README explains "More info, Run anyway". Signing needs a certificate (cost, and the `*.pfx` rules). Owner, 2026-12-14: later, not tied to v0.9. Options looked at: SignPath Foundation (free for open source, signs from CI with a manual approval per release, publisher shown as SignPath Foundation), Azure Trusted Signing (about $10/month, own name, check eligibility), a bought OV certificate (hardware key, awkward in CI).

## Companion apps follow-ups (from v0.6 non-scope)
- Shortcuts (`.lnk`), scripts (`.bat`/`.cmd`) and `steam://` URLs as companion apps (v0.6 takes `.exe` only).
- Apps that start once the game is up, or after it has shut down (like min-ed-launcher's `shutdownProcesses`).
- ED-UP under Program Files: its hook doesn't elevate itself (exit 3); the GUI could offer to run it elevated.

## LaunchCoordinator (v0.7 decision B1)
Move the whole launch (companion apps, swaps, min-ed-launcher runs, restart and auto-close) out of `MainForm` into a class without UI. Only worth it once the fake min-ed-launcher exists to test it with. v0.7 moved only the swap lifecycle out (`OptionsSwapRunner`). The 2026-12-11 review named it the largest piece of untested logic left; the owner keeps it for later.

## After the public release (left from the v0.8 design, 2026-12-10)
v0.8 took the license, rename, repo files, CI, release workflow and README (`docs/decisions/v0.8.md`). Left here:
- **Signing:** apply to SignPath Foundation after launch. Scan each release with Defender and VirusTotal, and link the report.

## News tab (owner, 2026-12-09)
A tab with Elite news, like the official launcher. The page the official launcher loads (`https://hosting.zaonce.net/launcher/elite/en.html`, checked 2026-12-09) has no news: an old Drupal page in IE9 mode with a background image, links (account, support, forums, store, manual) and "For news, see https://www.elitedangerous.com/news". Real news comes from Frontier's CMS JSON:API, per community notes (unofficial, test before relying on them): `https://cms.zaonce.net/en-GB/jsonapi/node/news_article` and `.../galnet_article`. Idea: a native list (title, date, summary; click opens the browser), fetched async like the server status, no embedded browser (WebView2 would be a NuGet package and needs a decision; the built-in `WebBrowser` is IE-based).

## README polish (owner, 2026-12-10)
v0.8 got four screenshots (owner's, 2026-12-13, `docs/images/`). Later: retake them when the UI changes (without the mouse pointer), and make the README look nicer. A Troubleshooting section (owner, 2026-12-13: "later"): "isn't logged in", the game not starting (Console tab, min-ed-launcher's issues), antivirus false positives (checksums, attestation), and how to get a log file for a bug report.

## cAPI: CMDR status (after 1.0, owner 2026-12-17)
The owner's Frontier Companion API (cAPI) access was approved. Read-only data, no game login or launch: `/profile` (name, credits, ranks, ship, last system and station), `/fleetcarrier`, `/market`, `/shipyard`, `/communitygoals`, `/journal`, `/visitedstars`. Live host `companion.orerve.net`, Legacy `legacy-companion.orerve.net`. Community docs: github.com/Athanasius/fd-api.
- **Use:** a status line per CMDR in the v0.10 sidebar (ship, location, credits, when read); the setup reads the commander name; refresh once after the game exits; fleet carrier box for owners.
- **Auth:** OAuth2 with PKCE on `auth.frontierstore.net` in the browser; no client secret needed. Access tokens ~4 h, refresh tokens for at most 25 days, then approve again. Redirect: probably a loopback listener; check what the developer page allows.
- **Rules:** User-Agent `EDCD-<Name>-<version>`; about one request a minute; `/journal` not polled live. Read Frontier's developer terms first (consent, data use, whether the Client ID may be public).
- **Needs a decision first:** tokens touch the `CLAUDE.md` credentials rule. Proposal: opt-in per CMDR, browser only, our own DPAPI-encrypted file never next to min-ed-launcher's files, a Disconnect button. The Shared Key never goes in the repo or a build. README "What it changes" gets the connection. No new package.
