# Backlog

Not in scope until moved into `docs/plan.md` during a version's design phase. Newest ideas at the bottom.

## In-GUI Frontier login
A credential + 2FA dialog that writes to min-ed-launcher's stdin.
- First check how min-ed-launcher reads the password. If it uses `Console.ReadKey`/masked input, redirected stdin won't work. Fallback: start it once in a visible console window (`UseShellExecute=true`, no redirect) so the user logs in there.
- Lessons from v0.1's failed attempt: show the dialog on the UI thread, write real input + `\n` and flush, and detect prompts on partial lines (no newline). Never log the password.

## Login status per profile
Show whether each CMDR alias has a stored login (detect min-ed-launcher's credential file; name and location still to verify, see `docs/launcher.md`).

## Dark mode
`Application.SetColorMode(SystemColorMode.Dark)` / System, with a toggle in Config (WinForms on .NET 9+).

## WPF rewrite
XAML + MVVM for cleaner styling and binding. Weigh against WinForms on .NET 10 with dark mode. Only worth it if the UI grows a lot.

## Minimal tests
If the data layer gets more complex: a small xUnit project for `AppStore` (loading v0.1 files, IDs, the in-use block).

## Steam login mode (planned for v0.3)
Decisions: `docs/decisions/v0.3.md`. Why: with `/frontier`, the game never loads the Steam overlay (see `docs/launcher.md`, "Steam overlay").
- **Data:** new profile field `steamCompatible` (bool, missing = false) in `gui_profiles.json`. A checkbox in `EditProfile`. The profile keeps its CMDR, which is still used as the fallback.
- **Started by Steam?** Decided once at GUI startup. Candidates: the GUI's own argv contains a token ending in `EDLaunch.exe` (what Steam's `%command%` puts there), or a Steam env var (`SteamAppId`/`SteamGameId`). Verify which is reliable first.
- **Arguments:** Steam-compatible profile + started by Steam → `/autorun /autoquit /steam [/dryrun] [/vr] [/<product>]`. Otherwise → `/frontier <alias>` as today, with no warning.
- **Verify first (owner, dry run):** that min-ed-launcher accepts `/steam` without the `EDLaunch.exe` path in front of it, and signs in through Steam when started from the GUI (env inherited through the GUI). Check the console output and `tasklist /m GameOverlayRenderer64.dll` on a real launch.
- Show the mode used in the console line ("Starting ... (Steam login)").

## Steam overlay for Frontier-login profiles
Only if upstream or the mod scene changes. Options looked at on 2026-12-08, all set aside:
- Ask min-ed-launcher for an option to pass `/steam` with `/frontier` (unknown whether the game accepts that combination).
- A small native proxy DLL (e.g. behind ED-UP's `advanced.real_dll`, or an ASI loader) that loads `steamclient64.dll` + `GameOverlayRenderer64.dll` before device creation. Unproven; needs a C++ component, a decision, and reinstalling after a Steam file verify.
