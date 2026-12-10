# Backlog

Not in scope until moved into `docs/plan.md` during a version's design phase. Newest ideas at the bottom.

## In-GUI Frontier login
A credential + 2FA dialog that writes to min-ed-launcher's stdin.
- First check how min-ed-launcher reads the password. If it uses `Console.ReadKey`/masked input, redirected stdin won't work. Fallback: start it once in a visible console window (`UseShellExecute=true`, no redirect) so the user logs in there.
- Lessons from v0.1's failed attempt: show the dialog on the UI thread, write real input + `\n` and flush, and detect prompts on partial lines (no newline). Never log the password.

## WPF rewrite
XAML + MVVM for cleaner styling and binding. Weigh against WinForms on .NET 10 with dark mode. Only worth it if the UI grows a lot.

## More test automation
Unit tests arrive in v0.3 (`docs/decisions/v0.3.md`). The remaining layers, each useful alone:
2. **Fake min-ed-launcher**: a tiny console exe in the test project that prints scripted output (login prompt without newline, "Press any key to quit...", slow output, exit codes) and echoes its args. Lets `LauncherProcess` and the launch loop be tested with no game or account.
3. **CI**: moved to "Public release (v0.8)" below.
4. **UI automation (later, optional)**: FlaUI driving the real GUI with an isolated data folder and the fake launcher. Needs a way to point the app at another data folder and launcher (command-line switch), and a change to the "never run the app" rule for that isolated mode.
Smoke tests then shrink to what needs a real install: a real launch, Steam/overlay, real login state.

## Steam overlay for Frontier-login profiles
The owner wants a workaround (2026-12-08, again after v0.3 testing). Options looked at on 2026-12-08, all set aside for v0.3:
- Ask min-ed-launcher for an option to pass `/steam` with `/frontier` (unknown whether the game accepts that combination).
- A small native proxy DLL (e.g. behind ED-UP's `advanced.real_dll`, or an ASI loader) that loads `steamclient64.dll` + `GameOverlayRenderer64.dll` before device creation. Unproven; needs a C++ component, a decision, and reinstalling after a Steam file verify.

## Keybinds follow-ups (from the v0.4 keybinds item)
Bindings sets per profile shipped in v0.4. Left from the owner's original item:
- **"Open EDRefCard" button:** quick win. Open the EDRefCard site and the bindings folder (or the profile's `.binds` file) so it can be uploaded.
- **Keybind editor:** a much bigger separate item. The `.binds` XML is documented by the community, but joystick and controller input (DirectInput/XInput device and axis names, capturing button presses) is most of the work.

## ED-UP support (owner, 2026-12-08)
ED-UP (ED Unofficial Patch, https://github.com/characterecho-sean/ed-unofficial-patch, MIT) is a `d3d11.dll` mod plus its own launcher, `ed-up-launcher.exe`. Read on 2026-12-08: the launcher is mostly the mod's installer/updater (signed manifest, verified downloads, repair, elevated copy for Program Files), a C++ port of min-ed-launcher's sign-in and launch, and the mod's settings window. Sources: its `wiki/The-launcher.md` and `docs/design-launcher-2026-11-07.md`.

- **Owner decision (2026-12-08): ED-UP never launches or manages the game.** min-ed-launcher keeps doing that. We don't copy ED-UP's install code either: it's a security boundary (DLLs beside the game) and tied to their release format, which changes. We call their launcher for mod work only. We already pass `/vr`/`/novr` (`LaunchArgs.cs`), so nothing to take from there.
- **Pre-launch hook:** moved to v0.6 (companion apps, "Add ED-UP").
- **Settings:** if ED-UP is installed, manage its settings from the GUI (per profile, if that makes sense). Its config is ini files in the game folder (`edup.ini`, plus `edup-flat.ini` for flat; older installs use `edvr.ini`), with named presets and settings that need a game restart. Check their current docs for the format first, and whether their settings table (shipped as data in their core asset) can drive our editor. Writing their files needs a decision (backups, never while the game runs). Alternative: a button that opens their own settings window, if it can be opened without it launching anything. Related: the overlay idea above uses its `advanced.real_dll`.
- **Installer for the installer:** if ED-UP isn't installed, offer to download `ed-up-launcher.exe` from their latest GitHub release (like the min-ed-launcher download) and run it once so it registers itself and installs the mod. Check the asset's SHA-256 against the `digest` GitHub's release API returns. Their exe does its own signature checks from there. Open: their first-run flags (`--install --dir`?), and whether to show the stable or RC channel.

## UI refresh (owner, 2026-12-08, low priority)
The current UI is fine for now. Includes the tab headers, which stay light in dark mode because WinForms on .NET 10 doesn't theme them (owner-drawn tabs would fix it). See also "WPF rewrite".

## Code signing (from v0.4 release packaging)
Unsigned exes get a SmartScreen "unknown publisher" warning; the README explains "More info, Run anyway". Signing needs a certificate (cost, and the `*.pfx` rules).

## Companion apps follow-ups (from v0.6 non-scope)
- Shortcuts (`.lnk`), scripts (`.bat`/`.cmd`) and `steam://` URLs as companion apps (v0.6 takes `.exe` only).
- Apps that start once the game is up, or after it has shut down (like min-ed-launcher's `shutdownProcesses`).
- ED-UP under Program Files: its hook doesn't elevate itself (exit 3); the GUI could offer to run it elevated.

## Update checks (owner, 2026-12-08: when the repo is public)
Tell the user when a newer GUI or min-ed-launcher release is out. The GUI already lists min-ed-launcher releases for the download.

## LaunchCoordinator (v0.7 decision B1)
Move the whole launch (companion apps, swaps, min-ed-launcher runs, restart and auto-close) out of `MainForm` into a class without UI. Only worth it once the fake min-ed-launcher exists to test it with. v0.7 moved only the swap lifecycle out (`OptionsSwapRunner`).

## Public release (v0.8) (owner, 2026-12-09)
The next version after v0.7. Its first public tag is **v0.8**, so it's easy to share with friends. Owner decisions from 2026-12-09, to copy into `docs/decisions/v0.8.md` during its design:
- **License: MIT.** csproj gets `Authors`, `RepositoryUrl` and `Copyright © 2024–2026 <handle>`.
- **Identity:** published under the owner's existing game-name GitHub account. Nothing public may show the owner's last name or identifying info; first-name paths and the PC name are fine.
- **History: done 2026-12-10** (see `docs/decisions/v0.7.md`, "History rewritten, two remotes"). Was: rewrite into a new repo with `git filter-repo`: author and committer mapped to the handle and its noreply email (mailmap), and the old v0.1 `bin/ obj/ .vs/ packages/ *.user *.pfx` dropped in the same pass (recommended; the owner is fine with the expired key either way). Push only `main` and the version tags. Tag v0.6.1 first; it was merged untagged, with the csproj still at 0.6.0.
- **Docs:** `CLAUDE.md`, `.claude/`, decisions and the devlog stay public. `docs/human-todo.md` moves to a git-ignored `docs/private/`. Short `CONTRIBUTING.md` for humans.
- **CI (CI1):** `ci.yml` on push and PR (`windows-latest`, SDK pinned with `global.json`): build with 0 warnings, format check, tests. `release.yml` on `v*` tags: tag must match the csproj `<Version>`, `build-release.ps1`, `SHA256SUMS.txt`, `actions/attest-build-provenance`, a draft release published by hand.
- **Signing:** apply to SignPath Foundation after launch. Scan each release with Defender and VirusTotal, and link the report.
- **Installer hardening** (`MinEdLauncherInstaller`): check the asset's `digest` SHA-256 when GitHub gives one; accept only `https://github.com/rfvgyhn/min-ed-launcher/releases/download/` URLs; size limit on the download; extract to `MinEdLauncher.exe.new` and then move over the old one; a clear message for GitHub's rate limit; set `CompatibleVersion` to the tested line (ask the owner which version they run).
- **Update check / auto-updater:** the owner wants an auto-updater soon. Decide during design whether v0.8 only checks (link to the release) or also downloads and replaces the exe. Also "newer min-ed-launcher available".
- **README** reworked together with the owner: screenshot (real dark-mode capture with a demo `--data-dir`), Releases link, security and privacy section (no credentials; contacts only api.github.com and ed-server-status.orerve.net; what it writes, including junctions), checksum and attestation check, troubleshooting, uninstall, trademark line. Absolute links, since the README goes into the zip.
- **GitHub files:** bug report and feature request issue forms, `SECURITY.md` (private vulnerability reporting).
- **Owner to-dos:** provide the launcher icon (replaces the Elite Dangerous emblem in the three `.resx` files, and becomes `ApplicationIcon`); set up the game-name account (done: LCTFTW). Open question: rename the project and exe to match the repo name `elite-dangerous-advanced-launcher`?
- **Release-candidate test:** the full smoke A–G; both exes in Windows Sandbox (no runtime, first start, no game); a standard user account; a username with a space or non-ASCII characters; upgrade from the current `gui_*.json`; high DPI.

## News tab (owner, 2026-12-09)
A tab with Elite news, like the official launcher. The page the official launcher loads (`https://hosting.zaonce.net/launcher/elite/en.html`, checked 2026-12-09) has no news: an old Drupal page in IE9 mode with a background image, links (account, support, forums, store, manual) and "For news, see https://www.elitedangerous.com/news". Real news comes from Frontier's CMS JSON:API, per community notes (unofficial, test before relying on them): `https://cms.zaonce.net/en-GB/jsonapi/node/news_article` and `.../galnet_article`. Idea: a native list (title, date, summary; click opens the browser), fetched async like the server status, no embedded browser (WebView2 would be a NuGet package and needs a decision; the built-in `WebBrowser` is IE-based).
