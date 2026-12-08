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
3. **CI**: GitHub Actions on `windows-latest`: build with 0 warnings, `dotnet format --verify-no-changes`, unit tests, on every push.
4. **UI automation (later, optional)**: FlaUI driving the real GUI with an isolated data folder and the fake launcher. Needs a way to point the app at another data folder and launcher (command-line switch), and a change to the "never run the app" rule for that isolated mode.
Smoke tests then shrink to what needs a real install: a real launch, Steam/overlay, real login state.

## Steam overlay for Frontier-login profiles
The owner wants a workaround (2026-12-08, again after v0.3 testing). Options looked at on 2026-12-08, all set aside for v0.3:
- Ask min-ed-launcher for an option to pass `/steam` with `/frontier` (unknown whether the game accepts that combination).
- A small native proxy DLL (e.g. behind ED-UP's `advanced.real_dll`, or an ASI loader) that loads `steamclient64.dll` + `GameOverlayRenderer64.dll` before device creation. Unproven; needs a C++ component, a decision, and reinstalling after a Steam file verify.

## Per-profile keybinds (owner, 2026-12-08) [next: v0.4]
Each profile can use its own control bindings (e.g. HOTAS on the main account, keyboard and mouse on an alt).
- **Owner's idea:** the GUI keeps binding sets in its own folder ("Save current bindings as..." copies the game's `Options\Bindings\` folder in). On Launch, it renames the game's folder, links the profile's set in its place, and puts the original back when the game has closed (min-ed-launcher now waits for the game, so "launch finished" = "game closed").
- **Recovery is the hard part:** a crash, a power cut or a killed GUI leaves the game's folder renamed. The GUI must notice and restore it at startup, and never swap while the game runs. Prefer a directory junction (no admin rights needed) over a symlink. Changes made in-game go into the profile's set through the link, which is probably what we want.
- **Owner decision (2026-12-08): swap the whole folder.** The game's preset handling (`StartPreset*.start`, `*.binds` side by side) is unreliable in practice, so don't switch presets through those files.
- Writing the game's files needs a decision either way (backups, never while the game runs).
- **"Open EDRefCard" button:** quick win. Open the EDRefCard site and the bindings folder (or the profile's `.binds` file) so it can be uploaded.
- **Keybind editor:** a much bigger separate item, later. The `.binds` XML is documented by the community, but joystick and controller input (DirectInput/XInput device and axis names, capturing button presses) is most of the work.

## Per-profile graphics settings (owner, 2026-12-08) [next: v0.4]
Same mechanism as the keybinds (`Options\Graphics\`), but a separate item. Do it after keybinds and reuse whatever approach worked.
## ED-UP support (owner, 2026-12-08)
ED-UP (ED Unofficial Patch, https://github.com/characterecho-sean/ed-unofficial-patch, MIT) is a `d3d11.dll` mod plus its own launcher, `ed-up-launcher.exe`. Read on 2026-12-08: the launcher is mostly the mod's installer/updater (signed manifest, verified downloads, repair, elevated copy for Program Files), a C++ port of min-ed-launcher's sign-in and launch, and the mod's settings window. Sources: its `wiki/The-launcher.md` and `docs/design-launcher-2026-11-07.md`.

- **Owner decision (2026-12-08): ED-UP never launches or manages the game.** min-ed-launcher keeps doing that. We don't copy ED-UP's install code either: it's a security boundary (DLLs beside the game) and tied to their release format, which changes. We call their launcher for mod work only. We already pass `/vr`/`/novr` (`LaunchArgs.cs`), so nothing to take from there.
- **Pre-launch hook:** an optional per-profile setting, "Update ED-UP before launch". Run `ed-up-launcher.exe --update --install --dir "<product folder>"` (documented by ED-UP as a min-ed-launcher pre-launch hook that does not launch the game), stream its output to the console tab, wait for it without blocking the UI, then start min-ed-launcher. `ArgumentList`, no credentials. Open questions: exit codes and offline behaviour (wiki says "non-blocking if offline"; check their source), the UAC prompt when the game is under Program Files, getting the product folder from our game folder detection, where `ed-up-launcher.exe` lives (`%LOCALAPPDATA%\EDUP\launcher\` by default, older docs say `EDVR`).
- **Settings:** if ED-UP is installed, manage its settings from the GUI (per profile, if that makes sense). Its config is ini files in the game folder (`edup.ini`, plus `edup-flat.ini` for flat; older installs use `edvr.ini`), with named presets and settings that need a game restart. Check their current docs for the format first, and whether their settings table (shipped as data in their core asset) can drive our editor. Writing their files needs a decision (backups, never while the game runs). Alternative: a button that opens their own settings window, if it can be opened without it launching anything. Related: the overlay idea above uses its `advanced.real_dll`.
- **Installer for the installer:** if ED-UP isn't installed, offer to download `ed-up-launcher.exe` from their latest GitHub release (like the min-ed-launcher download) and run it once so it registers itself and installs the mod. Check the asset's SHA-256 against the `digest` GitHub's release API returns. Their exe does its own signature checks from there. Open: their first-run flags (`--install --dir`?), and whether to show the stable or RC channel.

## UI refresh (owner, 2026-12-08, low priority)
The current UI is fine for now. Includes the tab headers, which stay light in dark mode because WinForms on .NET 10 doesn't theme them (owner-drawn tabs would fix it). See also "WPF rewrite".

## Release packaging (owner, 2026-12-08: wants to start, to share with friends) [next: v0.4]
A zip or a single exe that friends can just run.
- **Two builds per release (owner, 2026-12-08):** a self-contained single exe (`--self-contained -p:PublishSingleFile=true`, about 100+ MB, no runtime needed) and a framework-dependent single exe (`--no-self-contained -p:PublishSingleFile=true`, small, needs the .NET 10 Desktop Runtime; the README links the download). Name them clearly, e.g. `ed-min-launcher-gui-<version>-standalone.exe` and `...-needs-dotnet10.exe`. A small script or csproj publish profiles build both. Trimming doesn't support WinForms.
- Unsigned exes get a SmartScreen "unknown publisher" warning. Signing needs a certificate (cost, and the `*.pfx` rules). Document the "More info, Run anyway" step for now.
- Version in the window title or an About box, a short "first run" section in the README (min-ed-launcher download, one manual login per alias), where the GUI's settings live.
- Where to host it while the repo is private (a GitHub release on a private repo needs friends to have access).

## Console log to a file (owner, 2026-12-08) [next: v0.4]
A setting, off by default. Masked like the console when "Hide login tokens" is on. Decide where it goes (our data folder), rotation or size limit, one file per launch or appended.

## Companion apps per profile (owner, 2026-12-08: later)
Start EDMC, VoiceAttack, EDHM-UI and so on per profile. min-ed-launcher's `processes` setting does it, but for all profiles at once.

## Update checks (owner, 2026-12-08: when the repo is public)
Tell the user when a newer GUI or min-ed-launcher release is out. The GUI already lists min-ed-launcher releases for the download.
