# Plan: v0.12, control viewer, EDRefCard upload, crash log

Branch `v0.12-control-viewer`. Decisions: `docs/decisions/v0.12.md`. Backlog origin: "Before 1.0", the v0.12 entry, and "Keybinds follow-ups" (moved here).

## Scope
- **Control viewer**: a read-only window that shows a bindings set's controls (or the game's current ones) as a tree sorted like the in-game Controls tabs, each with its primary and secondary binding, with search by name and by binding.
- **Upload to EDRefCard**: sends a set's `.binds` file to EDRefCard's API (https://edrefcard.info/api/v1/generate) and opens the card it makes (decision 2026-12-19).
- **Crash log**: unhandled exceptions are written to `gui_crash.log` in the data folder.

## Non-scope
- Editing bindings (the backlog's "Keybind editor"). The viewer never writes a `.binds` file, nor anything in the game's `Options` folder.
- v0.12.1: readable gamepad and joystick names, the device test. v0.12 shows gamepad and joystick keys in a plain form (`GamePad_LBumper` → "LBumper", `Joy_5` → "Button 5").
- Deadzones, toggle settings, mouse settings.
- A viewer for graphics sets (v0.13, `docs/decisions/v0.12.md` "Road to 1.0 after v0.12").

## For the builder
- **Read-only, always.** The viewer reads files from a set folder, the game's `Options\Bindings` and the game folder's `ControlSchemes`. It opens them for reading with sharing (the game may have them open). Never write there.
- **Tests use temp folders only**: write small `.binds`, `StartPreset.4.start` and `DeviceMappings.xml` files into a temp folder. Never read the owner's real bindings or game folder from a test. Claude may read the real files by hand to check the format, as in the design (paths in the devlog), but no real CMDR data goes into the repo.
- **`.binds` format** (from the owner's `Custom.4.2.binds`): `<Root PresetName MajorVersion MinorVersion>` with one child per control, in the in-game menu's order. A button control has `<Primary Device Key/>` and `<Secondary Device Key/>`, each with optional `<Modifier Device Key/>` children (a combination; there can be more than one). An axis control has `<Binding Device Key/>`, `<Inverted Value/>`, `<Deadzone Value/>`. Some controls have both (an axis with buttons). Other children are settings (`<MouseXMode Value/>`, `<ToggleOn Value/>`): ignored. `Device="{NoDevice}"` with an empty `Key` means unbound. Elements with only a `Value` attribute (`<KeyboardLayout>`, `<MouseSensitivity Value/>`) aren't controls.
- **Which file a preset is**: in a bindings folder, `<preset>.<major>.<minor>.binds`, the highest version (ignore `*.backup`). Built-in presets: `<product folder>\ControlSchemes\<preset>.binds` (`ProductFolder.Detect` with the config's game folder; the 4.0 client for Odyssey and Horizons 4.0). The owner's `StartPreset.4.start` has four lines; which section each line is (assumed General, Ship, SRV, On foot) is checked in step 2 against the owner's files (line 2 is `Custom`, and that file has the ship flight keys bound) and in the smoke test.
- **Devices**: `Keyboard`, `Mouse`, `{NoDevice}`, a name from `DeviceMappings.xml` (`GamePad`, `ThrustMasterWarthogJoystick`...), or a raw vendor/product id (`28DE11FF` is the Steam Input virtual pad, `231D0200` a VKB stick). The game's `DeviceMappings.xml` lists names with their VID/PID; use it to name a raw id when it's there, else show the id.
- **`controls.json`** ships like `known-apps.json` (`CopyToOutputDirectory`, `ExcludeFromSingleFile`, copied by `build-release.ps1` into the zips and the Velopack package). Check the Setup and both zips contain it.
- **EDRefCard's API** (`www/api.py` in brammmers/edrefcard2, read 2026-12-19): `POST https://edrefcard.info/api/v1/generate`, `multipart/form-data`, no authentication: `bindings` (the file; name ending `.binds`, at most 512000 bytes, UTF-8), `description` (optional; empty uses the preset name), `styling` (optional, default `modifier`), `public` (`off` keeps the card unlisted; anything else or omitted lists it). Success: 200 with JSON `{"status":"success","id","url","unsupported_devices","warnings"}`. Errors: JSON `{"error"}` with 400, 413, 429 (30 uploads an hour per IP), 500. Their privacy page: every upload is reachable by its link, listed or not. Use its own `HttpClient` (not `GitHubHttp`, which sends GitHub's Accept header), a 60 s timeout, our User-Agent. Tests use a fake `HttpMessageHandler`: never the network.
- **EDRefCard2's names** (`www/scripts/controlsData.py`, MIT): take the readable names only, not their groups. Add `THIRD-PARTY-NOTICES.md` with the MIT text and copyright. Don't copy anything else from EDRefCard.
- **The crash log** must not hold credentials: the console lines are taken after `TokenMasker` (the log file's masking), and min-ed-launcher's own files are never touched.
- Build the logic as classes without UI (the "2.0 UI" rule): parsing, the table, the tree model and the search are unit-tested; the window only shows them.

## Spec

### Reading bindings (`BindsFile`, `StartPreset`)
- `BindsFile.Load(string path)` → the preset name, version, and a list of `BoundControl(string Name, Binding? Primary, Binding? Secondary, AxisBinding? Axis)` in file order. `Binding(string Device, string Key, IReadOnlyList<(string Device, string Key)> Modifiers)`; `AxisBinding(string Device, string Key, bool Inverted)`. Unbound parts are null. Malformed XML: an error the window shows, never a crash.
- `StartPreset.Load(string bindingsFolder)` → the four preset names (missing file: the game's default for each, shown as "not set").
- `PresetFiles.Find(string preset, string bindingsFolder, string? controlSchemesFolder)` → the custom file (highest version) or the built-in one, or null.

### Names (`controls.json`, `ControlNames`)
```json
{
  "version": 1,
  "tabs": [
    { "id": "ship", "name": "Ship controls", "preset": 1,
      "sections": [ { "id": "flight-rotation", "name": "Flight rotation" } ] }
  ],
  "controls": {
    "YawLeftButton": { "section": "flight-rotation", "name": "Yaw left" }
  }
}
```
- `preset` is the line of `StartPreset.4.start` the tab follows (0–3). Unknown fields are ignored; a missing or broken file leaves every control under "Other" with its raw name (logged once), like `KnownApps`.
- `BindingText.Describe(Binding)` → "Keyboard: A", "Keyboard: Left Shift + A", "Gamepad: LBumper + RBumper", "<device name>: Button 5"; `Key_` dropped and split into words; for an axis "X axis", plus " (inverted)".

### Tree and search (`ControlTree`)
- `ControlTree.Build(names, presets per tab, files)` → tabs (each with its preset, "built-in" or not, or a reason it's missing) → sections → controls, each with its readable name, the raw name, primary, secondary and axis texts. Controls in the table's sections keep the `.binds` order; controls the table doesn't know go to "Other" at the end of their tab, or of the viewer when they belong to no tab.
- `ControlTree.Filter(text, hideUnbound)` matches the readable name, the raw name and the binding texts, case-insensitive, all words (so "shift a" finds Left Shift + A). Sections and tabs without matches drop out.

### The window (`ControlViewer`)
- A form built in code (like the other dialogs, `CodeLayout`): title "Controls: <set>" or "Controls: game's current bindings"; a search box; a "Hide unbound" tick; a `TreeView` (tab → section → control). A control node's text: "Yaw left: Keyboard: A | Gamepad: RStickX"; unbound greyed. Tabs show their preset: "Ship controls (Custom)", "On foot controls (ConsoleX360, built-in)". A search expands everything that matches.
- Copy: Ctrl+C copies the selected node's text.
- Opened from Configuration → Bindings: a "View controls" button and right-click item for the selected set, and "View active controls" (the game's `Options\Bindings`, also when a set is linked in: then it's that set).

### Upload to EDRefCard (`EdRefCard`)
- "Upload to EDRefCard" on the Bindings tab (button and right-click item) for the selected set or the game's current bindings. A dialog first: the file (the custom `.binds` file the set's tabs use; a choice when there is more than one, and a message when every tab uses a built-in preset), a description (prefilled with the set's name, at most 190 characters), a "List it in EDRefCard's public catalogue" tick (off by default), and the note "The card can be seen by anyone with its link". Upload, then the card opens in the browser and its link goes to the console. Unsupported devices and warnings from the answer go to the console too.
- As built: the file list holds every preset file the four tabs use, custom ones first, then built-in ones ("ConsoleX360 (built-in)"), so a built-in preset can be uploaded too; the message comes only when none is found. The upload is only in the control viewer (owner, 2026-12-19): its "Upload to EDRefCard" button uploads what that viewer shows, a set or the active controls; the Bindings tab has no upload button or menu item.
- `EdRefCard.UploadAsync(file, description, listed, token)` → the card URL, or an error text for each failure (no connection, timeout, 400, 413 "too big", 429 "try again in an hour", other). The request and the answer's parsing are pure and unit-tested; the HTTP goes through an injected handler.

### Crash log
- `Program.cs`'s unhandled exception handlers also append to `gui_crash.log` in the data folder: time, version, the exception with its stack trace and inner exceptions, and the last 50 console lines (masked). The dialog says where the file is. Writing it never throws.
- As built: the console lines are kept in memory (`CrashLog.Recent`, fed the log file's masked text even when the log file is off). The hidden startup option `--test-crash` throws an error once the window shows, so the owner can check the dialog and the file in a release build.
- `.github/ISSUE_TEMPLATE/bug_report.yml` asks for the file's last entry.

## Steps
~~1. **Set version**: csproj `0.12.0`, this plan, the decisions, backlog moves (v0.12 and the keybinds items; v0.12.1 added).~~
~~2. **Reading bindings**: `BindsFile`, `StartPreset`, `PresetFiles`, with tests on temp files. Check the four `StartPreset` lines' sections against the owner's files.~~
~~3. **Names**: `controls.json` (all controls of the owner's `Custom.4.2.binds` and the built-in presets, names from EDRefCard2, tabs and sections drafted), `ControlNames`, `BindingText`, `THIRD-PARTY-NOTICES.md`, the build and release copy. Tests.~~
~~4. **Tree and search**: `ControlTree` with tests.~~
~~5. **Viewer window**: `ControlViewer`, the Bindings tab button and menu items; render preview; smoke items.~~
~~6. **Upload to EDRefCard**: `EdRefCard`, the dialog, the button and menu item; tests with a fake handler; smoke item (one real upload by the owner).~~
~~7. **Crash log**: the file, the dialog line, the bug template; tests for the text.~~
~~8. **Docs**: README (features), `docs/architecture.md`, `docs/data.md` (`controls.json`), devlog.~~

## Done when
- Build with 0 warnings, format clean, all tests pass.
- The viewer shows the owner's sets and the game's current bindings with the in-game tabs and the right preset per tab, finds controls by name and by binding, and never changes a file.
- `controls.json` and `THIRD-PARTY-NOTICES.md` are in both zips and the Setup.
- Owner smoke test: the new section for the viewer (tabs and headings checked against the game), an EDRefCard upload, a forced crash log (a Debug-only way to trigger it, or the steps in the smoke item), with the latest rc.
