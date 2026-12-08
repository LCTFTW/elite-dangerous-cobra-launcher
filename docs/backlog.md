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

## Per-profile keybinds and other game settings (owner, 2026-12-08)
A settings manager in the GUI, so each profile can use its own control bindings (e.g. a HOTAS setup on the main account and keyboard and mouse on an alt).
- The game keeps presets in `%LOCALAPPDATA%\Frontier Developments\Elite Dangerous\Options\Bindings\` (`*.binds`), and the active preset in `StartPreset*.start`. A profile could name a preset, and the GUI would write the start file before the launch. Verify the file names and format against a real install first.
- The same idea could cover graphics settings (`Options\Graphics\`).
- These are the game's files, not min-ed-launcher's, but writing them still needs a decision: back them up first, and never touch them while the game is running.

## ED-UP support (owner, 2026-12-08)
If ED-UP is installed, manage its settings from the GUI (per profile, if that makes sense). Probably leave installing it to ED-UP's own installer, unless it's as simple as the min-ed-launcher download. Read ED-UP's docs before designing (where its config lives, what format it uses, whether it is per-game or per-user). Related: the overlay idea above uses its `advanced.real_dll`.

## UI refresh (owner, 2026-12-08, low priority)
The current UI is fine for now. Includes the tab headers, which stay light in dark mode because WinForms on .NET 10 doesn't theme them (owner-drawn tabs would fix it). See also "WPF rewrite".
