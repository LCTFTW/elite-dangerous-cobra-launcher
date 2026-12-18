# min-ed-launcher integration

Upstream: https://github.com/rfvgyhn/min-ed-launcher (settings reference is in its README).

## Invocation
`<gameDir>\<minEdLauncherExecutable>` with:
`/autorun /autoquit waitForExit /frontier <cmdr.alias>`, plus `/dryrun` (config), `/vr` (profile) and `/<product>` (`edo`|`edh4`|`edh`), in that order (`LaunchArgs.Build`).
**v0.10:** the CMDR is the one selected in the main window's CMDR list (`LaunchAccount`), not the profile's own; a launch is that account plus the profile, fixed for the whole launch (restarts included). The "Steam account" entry gets `/steam` instead of `/frontier <cmdr.alias>` (see "Steam login").
A profile's **extra arguments** (`extraArgs`) come last, split on whitespace with double quotes grouping (`LaunchArgs.SplitExtra`). They are passed as-is: the GUI doesn't check them, and the last platform flag wins in min-ed-launcher, so an extra `/frontier <other>` overrides the CMDR. Useful for testing and for min-ed-launcher options the GUI has no control for.
`/dryrun` makes min-ed-launcher go through the flow without starting the game. Use it when testing.
`/autoquit waitForExit` (case-insensitive) keeps min-ed-launcher running until the game exits, so the GUI's auto-restart and auto-close wait for the game, and min-ed-launcher's own game-lifetime features (`/restart`, `processes`, `shutdownProcesses`) keep working. A bare `/autoquit` means "quit as soon as the game has started" since min-ed-launcher 0.11 (its changelog calls the value `waitForQuit`; the code accepts `waitForExit`). Older versions ignore the extra word.

## Bindings and graphics sets around a run (v0.4)
If the profile has a `bindingsSet`, the GUI links that set in as the game's `Options\Bindings` before starting min-ed-launcher (not while any `EliteDangerous64` runs) and puts the game's own folder back once no Elite runs after the run (see `docs/architecture.md`). min-ed-launcher itself knows nothing about it. A `graphicsSet` works the same way with `Options\Graphics`; each kind is switched and restored on its own. Dry run swaps and restores too, which is a cheap way to test the swap.

## Process I/O
- `LauncherProcess` runs it hidden (`CreateNoWindow`), arguments via `ArgumentList`, stdout and stderr redirected and read asynchronously in chunks, streamed into the Console tab.
- **stdin is redirected and left open, never written.** With closed stdin, min-ed-launcher's `ReadLine()` gets EOF (null) at once and carries on with a null username or code (crash, or a failed 2FA request) before the GUI can react. Open stdin makes it block at the prompt.
- Login prompts are printed **without a trailing newline**, so a line-based `ReadLine` loop never sees them. Read in chunks and match against the current partial line.
- `Press any key to quit...` is only printed when stdin is **not** redirected (`waitForQuit` checks `Console.IsInputRedirected`), so the GUI never sees it. With `/autoquit` it isn't shown on normal completion anyway; on errors it would be.
- Cancel kills min-ed-launcher only, not a game it already started. The game may inherit min-ed-launcher's output pipe, so after exit the GUI waits at most 2 s for the end of output.
- Log lines look like `[HH:mm:ss INF] <message>`; prompts have no such prefix. Useful lines: `Logging in`, `Logged in via <platform> as <name>`, `Launching <product>`, `Shutdown <product>`, `Couldn't login: <reason>`.

## Login (v0.2 behaviour)
min-ed-launcher stores a login per `/frontier` alias. When one is missing, it prompts on the console. **The GUI does not answer.** It detects the prompt, kills the process and tells the user to log in under Configuration → CMDRs → Log in... (v0.8.1; before, to run min-ed-launcher manually once with `/frontier <alias>`). Login dialogs are v0.9 work (`docs/backlog.md`).

**Log in... (v0.8.1, `MinEdLauncherLogin`):** opens min-ed-launcher's own login in its own console window: `MinEdLauncher.exe /frontier <alias> /dryrun`, working folder = the game folder, `UseShellExecute = false` with nothing redirected and `CreateNoWindow = false` (a GUI process has no console, so Windows gives the child a new one), every Steam variable removed. The user types email, password and code there; the GUI sees none of it, doesn't wait for the window and never reads its output. With `/dryrun` min-ed-launcher logs in and stops before the game; its window stays open until the user closes it (accepted, decision 2026-12-14). Refused during a launch (both would use the same login) and when the game folder or the exe is missing. The CMDR list shows the new status when the main window is activated again (below).

### Prompt strings (verified against upstream `Console.fs`, master, 2026-12-08)
| Prompt | Exact text | Printed with | Read with |
|---|---|---|---|
| Credentials header | `Enter Frontier credentials` | `printfn` (newline) | — |
| Username | `Username (Email): ` | `printf` (no newline) | `Console.ReadLine()` |
| Password | `Password: ` | `printf` | masked `Console.ReadKey(true)` loop (throws with redirected stdin) |
| Verification code | `Enter verification code that was sent to <email>: ` | `printf` | `Console.ReadLine()` |
| Product choice (no product given and several owned) | `Product: ` | `printf` | `Console.ReadKey(true)` (throws with redirected stdin → error, exit 1) |
| End | `Press any key to quit...` | `printfn` | `Console.ReadKey()`, skipped when stdin is redirected |

- A saved login with username + password but no token skips straight to the verification-code prompt.
- No retry: a wrong code ends with `Couldn't login: <reason>`, and min-ed-launcher drops the token from its stored login.
- Stored login: `.frontier-<alias lower-cased>.cred` in min-ed-launcher's config folder (`Settings.fs`, `frontierCredPath`). The GUI never reads it.
- **Login status (v0.3):** `LoginStatus.HasStoredLogin` only calls `File.Exists` on that path, always in min-ed-launcher's real folder (`AppFolders.MinEdLauncher()`, also with `--data-dir` or in Debug builds). A CMDR without it shows ` (not logged in)` in the Config tab's CMDR list. The list is re-checked on `refreshLists()` and whenever the main window is activated, so a manual login in another window shows up on return. An alias with characters that aren't allowed in a file name counts as not logged in. Launching is unchanged: the prompt guard still handles a missing login.
- The GUI matches the start of a line (after trimming leading spaces) against: `Enter Frontier credentials`, `Username (Email):`, `Password:`, `Enter verification code that was sent to`.

## Tokens in the output (v0.3)
min-ed-launcher prints the game's full command line in a dry run (`App.fs`: a tab-indented `Dry run` line, then `<exe> <args>`, also tab-indented, always on the console) and in the debug log (`Product.fs`: `Process: <exe> <args>`). The args carry login tokens (`Product.fs`, `createArgString`, checked 2026-12-08):
- `"ServerToken <machine token> <session token> <server args>"`, values separated by spaces, unquoted; the whole group is quoted (quotes doubled in watchdog mode).
- Watchdog mode: `/MachineToken <t> … /AuthToken <t>`.
- Epic: `"ConfigureEpic <refresh token> <sId> <dId>"`.
With `hideTokens` on (default), `TokenMasker` replaces those values with `[hidden]`, per stream, in whole lines (an unfinished line waits for its line end, `\n` or `\r`, a login prompt or the end of the stream; `\r` counts so a progress line rewritten in place still shows). A quote between the keyword and its value (`"/AuthToken" "<t>"`) is allowed too.
The **log file is always masked** (v0.8): `LauncherProcess` runs a `TokenMasker` per stream whatever the setting (`LauncherOutput`) and hands the form two texts, the console's (raw as it arrives when `hideTokens` is off) and the log's (masked whole lines). The form writes both in one UI-thread call.

## Companion apps (v0.6)
The GUI starts companion apps around a launch (`CompanionProcesses`, `docs/plan.md`). They are separate from min-ed-launcher's own `processes` setting, which the GUI never reads or writes.

- **Start:** `UseShellExecute = false`, working folder = the exe's folder, `ArgumentList`, and every variable Steam sets removed from the environment (`SteamLaunch.RemoveVariables`: names starting with `Steam`, such as `SteamAppId`, `SteamGameId` and `SteamOverlayGameId`, and `ENABLE_VK_LAYER_VALVE_*`). A Steam-aware app would otherwise think it's Elite, and Steam could put its overlay on the app (seen with Odyssey Materials Helper in v0.8 testing; before that fix only the two app-id variables were removed). An exe that needs admin fails with Win32 error 740; it's started again through the shell (UAC prompt), with the arguments joined by `WindowsArgs.Join`. That way it keeps the Steam variables and its output can't be read.
- **Pre-launch apps:** stdout/stderr redirected and shown with a `[name] ` prefix (masked like min-ed-launcher's when `hideTokens` is on), stdin closed at once. Each stream has its own prefixer (`PrefixedStreams`): a line one stream left unfinished is ended before the other writes. The run waits for the exit code; a non-zero code or a start error is logged and the launch carries on. A cancel kills the process tree at once and waits up to 5 s; an app still running then (a refused kill, e.g. one running as admin) is logged as left running and the launch ends. The tab's Start runs a pre-launch app the same way, and closing the GUI kills it.
- **Running check:** full image path via `QueryFullProcessImageName` (works on elevated processes too), case-insensitive. A process whose path can't be read counts as running when its name matches, but is never closed. Also running (v0.8): a process the GUI started for the app, and, if that process exited within 2 minutes (a launcher stub, which starts the real app under another exe and exits), the processes it started in that time (`CompanionTracker`, `TrackedStart`, `ProcessTree`; Toolhelp parent ids plus creation times, so a reused id doesn't match, and a parent id held by a process whose time can't be read is skipped). An app that is still its own process after 2 minutes counts as itself only: what it opened (a browser for a login) doesn't keep it running and isn't closed with it.
- **Close:** `CloseMainWindow` on every instance of the exe path and every tracked process still running (v0.8), up to 5 s, then `Kill(entireProcessTree: true)`, then up to 2 s for the killed ones to go. Returns how many were found and how many still run (a refused kill), so the console doesn't say "Closed" for those.
- **End of a launch:** with no `EliteDangerous64` running, the launch waits for the close (state Closing) before the auto-close countdown, so auto-close can't cut it short. With the game running it waits in the background. Paths leave `companionsStarted` one at a time as each close starts; a new launch cancels the close between apps, takes over the paths not closed yet, and waits for the app being closed before its "already running" checks.

- **Tokens:** `{gameDir}` and `{productDir}` in the arguments. The product folder is the profile's `productDir`, else detected under `<gameDir>\Products` (`ProductFolder`): `edo`/`edh4` try `elite-dangerous-odyssey-64`, `FORC-FDEV-DO-1000`, `FORC-FDEV-DO-38-IN-40`; `edh` tries `elite-dangerous-64`, `FORC-FDEV-D-1010`. A `<name>.rdr` redirect file wins (first listed folder that exists), like min-ed-launcher. min-ed-launcher itself gets the name from Frontier's product list (`directory` field or SKU), which the GUI can't read.

### ED-UP's hook (read from its source, 2026-12-09)
`ed-up-launcher.exe --update --install --dir "<product folder>"` (ED Unofficial Patch, `src/installer/` in `characterecho-sean/ed-unofficial-patch`; not run here).
- **Exits by itself:** with a command it runs the update stage, then the install stage, and returns before its window, its single-instance check or any game start. No stdin reads.
- **Exit codes:** update stage 0 = up to date or updated, 1 = download/verify failed, 3 = manifest refused, 4 = skipped (offline, rate limit); 1 and 3 stop there. Install stage 0 = done or nothing to do, 1 = blocked or failed (rolled back), 2 = no `EliteDangerous64.exe` under `--dir` or bad arguments, 3 = the folder needs admin and it isn't elevated, 5 = nothing to install yet (never updated, offline). So 3 is ambiguous.
- **Offline:** the update is skipped and the install uses the last downloaded release (exit 0), or exits 5 if there is none.
- **Elevation:** its manifest is `asInvoker`; on this path it does **not** elevate itself. A game folder that needs admin (Program Files, which includes many Steam libraries) gives exit 3 and "Run the same command from an elevated prompt". The GUI doesn't elevate it either (no error 740); the exit code is logged and the launch carries on.
- **Output:** it's a GUI-subsystem exe that attaches to the parent's console (`AttachConsole`) and writes there. Our GUI has no console. When it finds no console, its update report goes to a **message box** that blocks until dismissed (the pre-launch wait waits with it), and install output is dropped. Unverified whether redirected pipes count as a console for it: smoke M checks what shows up.
- **Location:** `%LOCALAPPDATA%\EDUP\launcher\ed-up-launcher.exe` (its code and wiki); older installs `EDVR` (its design doc; a migration exists in its code, unread). ED-UP's entry in `known-apps.json` checks both (v0.9; `EdupDetector` before).

## Steam overlay (investigated 2026-12-08)
- The overlay DLL (`GameOverlayRenderer64.dll`) is loaded by the **game itself**, when it starts the Steam API. With a Steam login, `tasklist /m GameOverlayRenderer64.dll` lists only `EliteDangerous64.exe`, not `cmd` or `MinEdLauncher`. So Steam doesn't load it from outside, and the GUI in the chain is not the problem.
- min-ed-launcher passes `/steam` to the game only on the Steam platform (`Product.fs`, `createArgString`: `| Steam, true -> "/steam"`). `/frontier <profile>` sets the Frontier platform, so the game gets no `/steam` and no overlay. There's no option to force it. In `parseArgs` the last platform flag wins.
- min-ed-launcher rebuilds the game's arguments itself. Steam's `%command%` args (`EDLaunch.exe /Steam /novr`) are only parsed, never forwarded.
- Starting `EliteDangerous64.exe` by hand with a dry-run `ServerToken` (with or without `/steam`) hangs on a black screen, even with a Steam token. Not a usable test.
- ED-UP (`ed-unofficial-patch`) plugins can't help: they only load in VR, and the plugin interface is experimental.
- Result: Frontier-login profiles have no Steam overlay. Steam login mode (v0.3, below) covers the Steam account.

## Steam login (v0.3, reworked in v0.10)
- **Started by Steam** = the GUI's environment has `SteamAppId` or `SteamGameId` equal to `359320` (`SteamLaunch.IsStartedBySteam`, read once in `Program`). Steam sets these on whatever the launch options run; min-ed-launcher inherits them and needs them for `SteamAPI_Init`. The `%command%` arguments are not used.
- **v0.10: the Steam account is its own entry** at the top of the main window's CMDR list, shown only in a main window started by Steam (`docs/decisions/v0.10.md`). Launched with it: `/autorun /autoquit waitForExit /steam [/dryrun] [/vr] [/<product>]`. Every other CMDR launches with `/frontier <alias>`, started by Steam or not. Why: `/steam` logs in to whatever Frontier account Steam is linked to, not the CMDR shown, so a per-profile switch could launch a different account than the one selected.
- v0.3–v0.9 had a per-profile `steamCompatible` switch (`/steam` for that profile when started by Steam, else `/frontier`). v0.10 ignores it and keeps the value for older versions.
- The console says at startup "Started by Steam: the Steam account is at the top of the CMDR list.", and each "Starting ..." line ends with `(Steam login)` or `(Frontier login)`.
- The **Steam account** never falls back to Frontier: launched without a Steam start (an auto-run or a hand-edited setting), it stops with a message to start the launcher from Steam (`LaunchArgs.WhyNot`). A profile with `steamAccount` (v0.4) pre-selects the entry when it's listed.
- **Secondary windows (v0.8)** never count as started by Steam: `Program` ignores the variables there, and "Open secondary window" and companion apps start without them (`SteamLaunch.RemoveVariables`). They don't list the Steam account; if it's asked for anyway it refuses with "The Steam account launches only from a main window started by Steam."
- The login guard is unchanged: if a Steam-mode run hits a Frontier prompt, the usual "isn't logged in" message appears.
- **Launch option to copy (v0.8.1):** when the game folder is a Steam install (`SteamLaunch.IsSteamInstall`: the path has a `steamapps\common` segment, checked on the path only), the General tab shows `"<this exe>" %command%` (`SteamLaunch.LaunchOption`, `AppInstall.LaunchPath()` = `Environment.ProcessPath`; installed, that's `...\CobraLauncher\current\cobra-launcher.exe`, not Velopack's stub, see `docs/gotchas.md`) with a Copy button (`SteamLaunchGroup`, built in code under the Launcher group). Pasted into Elite Dangerous' Launch Options, Steam starts this GUI instead of `EDLaunch.exe`.

## Download
`MinEdLauncherInstaller` (v0.2). v0.1 downloaded a hard-coded `v0.12.2` zip synchronously.
- Release list: `GET https://api.github.com/repos/rfvgyhn/min-ed-launcher/releases?per_page=100` with a User-Agent, 10 s timeout. Drafts, pre-releases, tags that aren't a version and releases without a `*_win-x64.zip` asset are skipped; newest first. Fetched once per app run when the Configuration tab is first opened (Refresh refetches); no cache file. Unauthenticated limit: 60 requests/hour per IP.
- `CompatibleVersion` (code constant, `"0.14"` since v0.9): `null` = all releases are compatible; `"0.12"` = `0.12` and `0.12.x`; a full version pins one. The dropdown's first entry is the newest compatible release; others outside it are marked "(untested)".
- Install: zip into a fresh folder under `%TEMP%` → check it → extract the entry named `MinEdLauncher.exe` (any folder in the zip) → confirm if one is already installed → copy to `MinEdLauncher.exe.new` in gameDir and move that over `MinEdLauncher.exe` (the `.new` is deleted on failure) → set `minEdLauncherExecutable`. The temp folder is deleted in `finally`. The download fails with a "stalled" message when no data arrives for 30 s (no overall timeout). Progress goes to the console tab. Blocked while a launch is active (the exe would be in use).
- Checks (v0.9): only assets whose `browser_download_url` starts with `https://github.com/rfvgyhn/min-ed-launcher/releases/download/` are listed or downloaded. The download stops past the asset's `size` + 1 MB (200 MB when GitHub gives no size). With the asset's `digest` (`sha256:<hex>`) the zip's SHA-256 must match, else nothing is installed; without one the console says it wasn't checked. A 403/429 with `x-ratelimit-remaining: 0` gives "GitHub's rate limit for this PC is used up; try again after HH:mm" (from `x-ratelimit-reset`).
- Installed version: `FileVersionInfo.ProductVersion` (else `FileVersion`) of the configured exe, with `+build` metadata cut off. Reading version info doesn't run the exe.
