# Data

Folder: `%LOCALAPPDATA%\min-ed-launcher`. This is **min-ed-launcher's own config folder**. Its `settings.json` and credential files live here too and are **not ours** (hard invariant: never write or delete them). v0.1 wrongly creates `settings.json` with `[]` when it's missing. v0.2 stops that.

**Dev folder:** Debug builds keep the `gui_*.json` files in `%LOCALAPPDATA%\ed-min-launcher-gui-dev` instead, and any build takes `--data-dir <folder>` (title bar shows `[DEV: <folder>]`). min-ed-launcher itself still uses its own folder, so logins are shared.

All files are owned by the GUI, and their field names are fixed (existing user files must load):

### `gui_settings.json`: a single object
| Field | Type | Default |
|---|---|---|
| `dryRun` | bool | false |
| `minEdLauncherExecutable` | string | `""` (file name, relative to `gameDir`) |
| `gameDir` | string | `""` |
| `autoRun` | bool | false |
| `autoClose` | bool | false |
| `lastProfileId` | int? | null |
| `autoRunDelay` | int (seconds) | 5 |
| `colorMode` | string: `system`, `light` or `dark` (v0.3) | `"system"`; case-insensitive, unknown values mean system |
| `hideTokens` | bool (v0.3): mask login tokens in the console | **true** (also when missing) |
| `logToFile` | bool (v0.4): append the console to `launcher_gui_logs\console.log` next to the exe | false |

v0.1 resets the whole file to defaults if it doesn't have exactly 7 keys (so v0.1 can't read a v0.3 file; v0.2 ignores `colorMode` and `hideTokens`). v0.2 must tolerate extra and missing keys.

**Console log (v0.4):** not in this folder. `launcher_gui_logs\console.log` sits next to the exe (fallback `%LOCALAPPDATA%\ed-min-launcher-gui\launcher_gui_logs` when that can't be written), rolled over to `console.old.log` at 5 MB. It holds exactly what the console showed, so it only has login tokens masked if `hideTokens` was on.

### `gui_cmdrs.json`: array
`{ "index": int?, "username": string, "alias": string }`. `alias` is the min-ed-launcher `/frontier` profile name, and `username` is only shown in the UI.

### `gui_profiles.json`: array, sorted by `id`
`{ "id": int?, "name": string, "CmdrIndex": int?, "product": string, "vr": bool, "AutoRestart": bool, "RestartDelay": int?, "steamCompatible": bool, "extraArgs": string }`
- `CmdrIndex` refers to `Cmdr.index`.
- `product` is one of `edo` (Odyssey), `edh4` (Horizons), `edh` (Horizons legacy), or null.
- `steamCompatible` (v0.3, default false): launch with `/steam` when the GUI was started by Steam (`docs/launcher.md`, "Steam login"). v0.2 ignores it.
- `extraArgs` (v0.3, default ""): extra min-ed-launcher arguments, appended after the GUI's own (`docs/launcher.md`, "Invocation"). v0.2 ignores it.
- **Mixed casing is real**: keep `CmdrIndex`, `AutoRestart`, `RestartDelay` as-is when writing.

### IDs
v0.1 assigns `Count` as the new id/index, which collides after a delete. v0.2 uses `max+1`.
