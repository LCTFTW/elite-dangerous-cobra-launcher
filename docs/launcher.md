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

## Download
v0.1 downloads a hard-coded `v0.12.2` zip. v0.2 uses `releases/latest` from the GitHub API, picks the asset `*_win-x64.zip`, and copies `MinEdLauncher.exe` from it into the game dir.
