# Plan: v0.12.1, joystick support in the viewer

Branch `v0.12.1-joysticks`. Decisions: `docs/decisions/v0.12.1.md`. Backlog origin: "Before 1.0", the v0.12.1 entry (moved here).

## Scope
- **Readable keys**: gamepad keys with Xbox labels, joystick buttons, hats and axes in plain words, and the game's own per-device button names (`DeviceButtonMaps`).
- **Device names**: devices with only an id get a name: the user's own, the game's, Windows', a small built-in table, else the id. A "Devices" dialog in the viewer lists them and renames them.
- **Device test**: a "Press a button" toggle in the viewer; pressing a button or hat, or moving an axis past half its range, filters the tree to what that input does.

## Non-scope
- Editing bindings, a controller picture, PlayStation labels.
- More than 32 buttons or one hat per joystick in the test (WinMM's limits; decision 2026-12-19).
- Writing `DeviceButtonMaps` or `DeviceMappings.xml`: the user's names live in `gui_settings.json` only.
- Graphics sets (v0.13).

## For the builder
- **Read-only, as in v0.12.** `DeviceButtonMaps` files are read from the game's `ControlSchemes\DeviceButtonMaps` and the shown bindings folder's `DeviceButtonMaps` (a set folder or `Options\Bindings`), opened for reading with sharing (`StartPreset.ReadShared`). Never written.
- **Tests touch no real state**: no registry, no real controllers. Windows' device names (registry) and the controller reading (WinMM, XInput) sit behind small interfaces with a real implementation that only the app uses; tests pass fakes. The P/Invoke code itself is covered by the smoke test.
- **Key names seen in real files** (the owner's sets and the game's built-in presets, read 2026-12-19):
  - Gamepad: `GamePad_FaceDown/FaceRight/FaceLeft/FaceUp` (A/B/X/Y), `LBumper`, `RBumper`, `LTrigger`, `RTrigger`, `LThumb`, `RThumb`, `LStickX/Y`, `RStickX/Y`, `DPadUp/Down/Left/Right`, `Back`; `Start` assumed. The Steam Input pad (`28DE11FF`) uses the same `GamePad_` keys.
  - Joystick: `Joy_<n>` (1-based button), `Joy_POV<n>Up/Down/Left/Right`, `Joy_XAxis`, `YAxis`, `ZAxis`, `RXAxis`, `RYAxis`, `RZAxis`, `UAxis`, `VAxis`, with `Pos_`/`Neg_` for half axes.
- **WinMM to Elite**: button bit `n-1` of `dwButtons` is `Joy_<n>`; `dwPOV` (hundredths of a degree, `0xFFFF` centred) is `Joy_POV1`; axes `dwXpos`, `dwYpos`, `dwZpos` are X, Y, Z and `dwRpos` is RZ. **Verify first** how `dwUpos`/`dwVpos` relate to Elite's RX/RY/U/V on the owner's VKB sticks (they bind RX and RY); until checked, the test shows an unmatched axis as "<device>: axis U/V" so the smoke test can tell. `JOYCAPS.wMid`/`wPid` are the HID vendor and product ids: the device id is `$"{vid:X4}{pid:X4}"`, as `.binds` files write it.
- **Device ids in `.binds`**: a raw id (`231D0200`) or the game's name for it (`ThrustMasterWarthogJoystick`). A connected device matches both: map its id through `DeviceNames` to the game's name when there is one.
- **Windows' name for a joystick**: `HKCU` then `HKLM` `System\CurrentControlSet\Control\MediaProperties\PrivateProperties\Joystick\OEM\VID_xxxx&PID_xxxx`, value `OEMName` (what the Game Controllers panel shows). Only for connected devices or ones Windows has seen; missing is fine.
- **`devices.json`** ships like `controls.json` (`CopyToOutputDirectory`, `ExcludeFromSingleFile`, `build-release.ps1` copies it into both zips and the Velopack package). Brands by vendor id; a model only when checked (the owner's sticks: confirm `0200`/`0201` against Windows' names in the smoke test before adding them).
- **`ControlRow` keeps only text** today: the device test needs the inputs too. Add the `InputKey`s of each binding (primary, secondary, axis, and the modifiers) to the row.
- **Polling** runs off the UI thread (a timer task, about every 50 ms) and posts changes to the UI; it stops when the toggle is off or the window closes. No polling while the viewer is closed.
- Logic in classes without UI (the "2.0 UI" rule); the window and dialog stay thin.

## Spec

### Key names (`BindingText.Key`)
- Gamepad (Xbox labels): FaceDown "A", FaceRight "B", FaceLeft "X", FaceUp "Y", LBumper "LB", RBumper "RB", LTrigger "LT", RTrigger "RT", LThumb "Left stick press", RThumb "Right stick press", LStickX "Left stick X", LStickY "Left stick Y" (and right), DPadUp "D-pad up" (and down, left, right), Back "View", Start "Menu". Unknown `GamePad_` keys: split into words as in v0.12.
- Joystick: `Joy_10` "Button 10", `Joy_POV1Up` "Hat 1 up", `Joy_XAxis` "X axis", `Joy_RZAxis` "RZ axis", `Pos_Joy_RZAxis` "RZ axis +", `Neg_Joy_RZAxis` "RZ axis −".
- Device "Gamepad" for `GamePad_` keys as now; "Gamepad (Steam Input)" when the device is `28DE11FF`.

### The game's button names (`ButtonMaps`)
- `ButtonMaps.Load(controlSchemesFolder, bindingsFolder)` reads `DeviceButtonMaps\*.buttonMap` from both (the bindings folder's entries win). File name without extension = the game's device name. Each child of `<Root>`: element name = the key (`Joy_1`, `Joy_XAxis`), text = the name. A text in brackets (`[x360A]`) or empty is skipped. Broken XML: that file is skipped.
- `BindingText` uses a button map name in place of the plain key name: "Warthog Throttle: Boat switch forward".

### Device names (`DeviceNames`, `devices.json`)
- Order: the user's name (`deviceNames` in `gui_settings.json`), the game's `DeviceMappings.xml` (as v0.12), Windows' `OEMName`, `devices.json` (model by id, else "<brand> device <pid>"), else "Device <id>".
- `devices.json`: `{ "version": 1, "vendors": { "231D": "VKB" }, "devices": { "231D0200": "..." } }`. Seed vendors: VKB `231D`, Virpil `3344`, Thrustmaster `044F`, Logitech `046D`, Saitek / Mad Catz `06A3` and `0738`, WinWing `4098`, CH Products `068E`, Microsoft `045E`, Sony `054C`, Valve `28DE`. A missing or broken file: no table (logged once), like `KnownApps`.
- `gui_settings.json` gets `deviceNames`: object, id (or game device name) → the user's name, default empty. Missing keeps loading (data.md compatibility rules); an empty name removes the entry.

### Devices dialog (`DeviceNamesDialog`)
- A "Devices" button in the viewer's top row. A list of the devices the shown set uses plus the connected ones: id, where the name comes from (yours / game / Windows / table / none), connected or not, and an editable "Your name" column. OK saves to `gui_settings.json` (main window only; a secondary window shows it read-only, the v0.7 rule) and redraws the viewer; Cancel changes nothing.

### Device test (`ControllerInput`, `ControlTree.FilterByInput`)
- `IControllerSource` gives snapshots: per connected device its id, name, buttons, hat and axes (WinMM devices 0–15, XInput pads 0–3). `WinMmXInputSource` is the real one.
- `InputWatcher.Next(previous, current, baseline)` (pure) → the inputs that just went active: a button pressed, a hat direction entered, an axis that moved more than half its range from its value when the test started (as `Pos_`/`Neg_`, and the whole axis). XInput pads give `GamePad_` keys; triggers count as buttons past half.
- As built: `InputWatcher` keeps the start and the last snapshot itself (`Next(current)`); an axis counts once it moves 0.35 of its range from its start (half the range would never be reached by a centred stick), and again only after coming back within 0.15. A device connected during the test starts from its first snapshot.
- `ControlTree.FilterByInput(tabs, InputKey)` → the controls with that input in a primary, secondary or axis binding or as a modifier, all tabs, sections without matches dropped. A device matches by its id or its game name.
- As built: an axis that WinMM reports as U or V shows as "U axis"/"V axis" (Elite's names); the smoke test tells whether the owner's thumb stick needs mapping to RX/RY. The viewer opens 680 wide so the search box can show the input.
- As built (owner, after rc4): the toggle is **Filter by button** and also takes keyboard keys (every key goes to the filter, Esc stops) and mouse buttons and the wheel over the list. All WinMM and XInput calls run on one dedicated thread (rc4 crashed with heap corruption when a controller was plugged in after start).
- The viewer: a "Press a button" toggle next to the search. On: the search box is disabled and shows "Press a button, move a stick..."; each new input replaces the filter and the box shows it ("VKB Gladiator: Button 10"). "No control uses <input>" when nothing matches. Off, Escape or closing the window stops polling and restores the search.

## Steps
~~1. **Set version**: csproj `0.12.1`, this plan, the decisions, backlog move.~~
~~2. **Key names and button maps**: Xbox labels, joystick keys, `ButtonMaps`, Steam Input pad. Tests on temp files.~~
~~3. **Device names**: `devices.json` (and its build and release copy), the Windows name behind an interface, `deviceNames` in `gui_settings.json`, the naming order. Tests; `docs/data.md`.~~
~~4. **Devices dialog**: the dialog and the viewer button; render preview; smoke item.~~
~~5. **Controller reading**: `IControllerSource`, the WinMM/XInput P/Invoke source, `InputWatcher`; `ControlRow` inputs and `ControlTree.FilterByInput`. Tests with fake snapshots.~~
~~6. **Device test in the viewer**: the toggle, polling, the filter; smoke item (the owner's sticks: buttons, the hat, each axis; the RX/RY/U/V check).~~
~~7. **Docs**: README (features), `docs/architecture.md`, devlog.~~

## Done when
- Build with 0 warnings, format clean, all tests pass.
- The owner's HOTAS set shows the sticks by name (Windows' or their own) with "Button 10", "Hat 1 up", "RZ axis"; the Steam Controller set shows Xbox labels.
- Pressing a stick button in the viewer's device test shows the controls it's bound to.
- `devices.json` is in both zips and the Setup.
- Owner smoke test with the latest rc.
