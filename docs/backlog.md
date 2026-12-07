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
