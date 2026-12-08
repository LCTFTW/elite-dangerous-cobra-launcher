# min-ed-launcher integration

Upstream: https://github.com/rfvgyhn/min-ed-launcher (settings reference is in its README).

## Invocation
`<gameDir>\<minEdLauncherExecutable>` with:
`/autorun /autoquit /frontier <cmdr.alias>`, plus `/dryrun` (config), `/vr` (profile) and `/<product>` (`edo`|`edh4`|`edh`).
`/dryrun` makes min-ed-launcher go through the flow without starting the game. Use it when testing.

## Process I/O
- The GUI runs it hidden (`CreateNoWindow`) with output redirected and streams it into the Console tab.
- Login prompts are printed **without a trailing newline**, so a line-based `ReadLine` loop never sees them. Read in chunks and match against the current partial line.
- At the end, min-ed-launcher prints `Press any key to quit...` and waits. v0.1 kills it at that point.

## Login (v0.2 behaviour)
min-ed-launcher stores a login per `/frontier` alias. When one is missing, it prompts for credentials on stdin. **The GUI does not answer.** It closes stdin, detects the prompt, stops the process and tells the user to run min-ed-launcher manually once with `/frontier <alias>`. In-GUI login is backlog work (`docs/backlog.md`).

### Prompt strings: VERIFY against upstream source before v0.2 step 7
| Prompt | Text seen in v0.1 | Verified |
|---|---|---|
| Credentials header | `Enter Frontier credentials` | no |
| Username | `Username (Email): ` | no |
| Password | ? | no |
| Verification / 2FA code | ? | no |
| End | `Press any key to quit...` | no |
| Stored-login file name and location | ? | no |

## Steam overlay (investigated 2026-12-08)
- The overlay DLL (`GameOverlayRenderer64.dll`) is loaded by the **game itself**, when it starts the Steam API. With a Steam login, `tasklist /m GameOverlayRenderer64.dll` lists only `EliteDangerous64.exe`, not `cmd` or `MinEdLauncher`. So Steam doesn't load it from outside, and the GUI in the chain is not the problem.
- min-ed-launcher passes `/steam` to the game only on the Steam platform (`Product.fs`, `createArgString`: `| Steam, true -> "/steam"`). `/frontier <profile>` sets the Frontier platform, so the game gets no `/steam` and no overlay. There's no option to force it. In `parseArgs` the last platform flag wins.
- min-ed-launcher rebuilds the game's arguments itself. Steam's `%command%` args (`EDLaunch.exe /Steam /novr`) are only parsed, never forwarded.
- Starting `EliteDangerous64.exe` by hand with a dry-run `ServerToken` (with or without `/steam`) hangs on a black screen, even with a Steam token. Not a usable test.
- ED-UP (`ed-unofficial-patch`) plugins can't help: they only load in VR, and the plugin interface is experimental.
- Result: Frontier-login profiles have no Steam overlay. Steam login mode is planned (backlog, v0.3).

## Download
v0.1 downloads a hard-coded `v0.12.2` zip. v0.2 uses `releases/latest` from the GitHub API, picks the asset `*_win-x64.zip`, and copies `MinEdLauncher.exe` from it into the game dir.
