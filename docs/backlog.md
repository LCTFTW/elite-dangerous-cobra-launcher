# Backlog

Not in scope until moved into `docs/plan.md` during a version's design phase. Newest ideas at the bottom.

## Before 1.0 (owner, 2026-12-14)
The first real release is 1.0. Before it, besides the v0.8.2 rename (Cobra Launcher, new icon) and the v0.9 items below:
- **min-ed-launcher download checks:** the installer hardening under "After the public release".
- **"Open EDRefCard" button, and a local control viewer:** see "Keybinds follow-ups". The viewer shows a bindings set's controls inside the launcher, without uploading anything.
- **News tab:** see "News tab".
- **ED-UP settings:** see "ED-UP support", Settings.

## In-GUI Frontier login
The console-window "Log in…" button moved to v0.8.1 (`docs/plan.md`).

**v0.9 (owner, 2026-12-14, `docs/decisions/v0.8.1.md`):** login dialogs for when min-ed-launcher asks for credentials, and a separate dialog for the 2FA code. They only pass what the user types to min-ed-launcher; nothing is stored or logged. An "Open min-ed-launcher's login externally" button keeps the console-window way. Changes the `CLAUDE.md` credentials rule and the README's security note when it's built.
- First check how min-ed-launcher reads the password. If it uses `Console.ReadKey`/masked input, redirected stdin won't work. Fallback: start it once in a visible console window (`UseShellExecute=true`, no redirect) so the user logs in there.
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

## Update checks (owner, 2026-12-08: when the repo is public)
Tell the user when a newer GUI or min-ed-launcher release is out. The GUI already lists min-ed-launcher releases for the download.

**v0.9 (owner, 2026-12-14): installer and auto-update.** Leaning to Velopack (per-user install, updates from GitHub Releases, adds the .NET runtime if missing) with the needs-dotnet10 build; Inno Setup plus our own updater is the alternative. Needs the NuGet decision. To settle in the design: never update during a launch or while the game runs; an on/off setting; at most one check a day; the portable zips only say "update available"; the installed exe's fixed path for the Steam launch option; Velopack's package id must not be `ed-min-launcher-gui` (its uninstall deletes its own folder under `%LOCALAPPDATA%`, which would take the settings with it); code signing is not required for it (owner, 2026-12-14: a problem for later, see "Code signing").

## Known apps as data (owner, 2026-12-14: v0.9)
Detect more installed companion apps than ED-UP from a JSON list shipped with the launcher: paths to check (Program Files, AppData, registry, Steam), default arguments and mode, "close when the game quits", and the real exe behind a launcher stub (closes it by path instead of following processes). Used by the first-start setup (v0.8.1) and the Companion apps tab.

## LaunchCoordinator (v0.7 decision B1)
Move the whole launch (companion apps, swaps, min-ed-launcher runs, restart and auto-close) out of `MainForm` into a class without UI. Only worth it once the fake min-ed-launcher exists to test it with. v0.7 moved only the swap lifecycle out (`OptionsSwapRunner`). The 2026-12-11 review named it the largest piece of untested logic left; the owner keeps it for later.

## After the public release (left from the v0.8 design, 2026-12-10)
v0.8 took the license, rename, repo files, CI, release workflow and README (`docs/decisions/v0.8.md`). Left here:
- **Installer hardening** (`MinEdLauncherInstaller`, owner: "add that to the todo list"): check the asset's `digest` SHA-256 when GitHub gives one; accept only `https://github.com/rfvgyhn/min-ed-launcher/releases/download/` URLs; size limit on the download; extract to `MinEdLauncher.exe.new` and then move over the old one; a clear message for GitHub's rate limit; set `CompatibleVersion` to the tested line (ask the owner which version they run).
- **Update check / auto-updater:** the owner wants an auto-updater soon (not in v0.8). See "Update checks" above; the release checksums from v0.8 make a verified download-and-replace possible.
- **Icon:** the owner provides a launcher icon; it replaces the Elite Dangerous emblem in the three `.resx` files and becomes `ApplicationIcon`.
- **Signing:** apply to SignPath Foundation after launch. Scan each release with Defender and VirusTotal, and link the report.

## News tab (owner, 2026-12-09)
A tab with Elite news, like the official launcher. The page the official launcher loads (`https://hosting.zaonce.net/launcher/elite/en.html`, checked 2026-12-09) has no news: an old Drupal page in IE9 mode with a background image, links (account, support, forums, store, manual) and "For news, see https://www.elitedangerous.com/news". Real news comes from Frontier's CMS JSON:API, per community notes (unofficial, test before relying on them): `https://cms.zaonce.net/en-GB/jsonapi/node/news_article` and `.../galnet_article`. Idea: a native list (title, date, summary; click opens the browser), fetched async like the server status, no embedded browser (WebView2 would be a NuGet package and needs a decision; the built-in `WebBrowser` is IE-based).

## README polish (owner, 2026-12-10)
v0.8 got four screenshots (owner's, 2026-12-13, `docs/images/`). Later: retake them when the UI changes (without the mouse pointer), and make the README look nicer. A Troubleshooting section (owner, 2026-12-13: "later"): "isn't logged in", the game not starting (Console tab, min-ed-launcher's issues), antivirus false positives (checksums, attestation), and how to get a log file for a bug report.
