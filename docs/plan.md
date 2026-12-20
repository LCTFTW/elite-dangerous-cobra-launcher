# Plan: v0.12.3, the primary bindings tab
Decisions: `docs/decisions/v0.12.3.md`. Branch: `v0.12.3-primary-bindings`.

## Scope
- A **Primary bindings** tab on Configuration → Bindings, left of Versions in the right pane, selected when the page opens.
- It lists the selected set's primary bindings: a fixed list shipped in `controls.json` (draft below, the owner checks it), grouped by Ship, SRV, On foot, General.
- One entry per action, with the controls that can do it; it shows what is bound and reads "not bound" (warning colour) only when none of them is.
- Read-only. Double-click opens the control viewer for the set at that control.

## Non-scope
- User-picked or starred controls, editing bindings, copy as text.
- Graphics (v0.13). The "View active controls" game folder gets no primary tab.
- Deadzones and other settings, as in the viewer.

## For the builder
- **Logic without UI** (backlog "2.0 UI", `docs/backlog.md` v0.12.3 entry): the list is built by a `PrimaryBindings` class from `ControlTree.Build`'s tabs and unit tested; `OptionSetsPage` only shows it.
- **Reuse the viewer's tree**: build with `ControlTree.Build(names, setFolder, PresetFiles.ControlSchemesFor(gameDir), devices)` and device names as `ControlViewer.ShowFor` does, so a tab on a built-in preset shows the preset's bindings, exactly like the viewer. Don't parse `.binds` again.
- **Off the UI thread**, with a generation counter like `versionsGeneration`, so a slow earlier refresh can't overwrite a newer one. Skip the result if the page closed (`docs/gotchas.md`, the data-bound ListBox trap applies to any `await` continuation here).
- **Refresh** wherever `RefreshVersions` runs (set selected, saved, renamed, deleted, version restored, Load into game). Put both behind one call rather than duplicating each site.
- **An unshown `TabControl` leaves its page at 200x100** (`docs/gotchas.md`): size the new page the way the Versions page is.
- **Warning colour** must read in light and dark (`ColorModes`). Don't use colour alone: the text says "not bound".
- **Problems** (no `StartPreset`, preset missing, game folder not set, `controls.json` missing or without `primary`) show as the tab's status text, never the crash dialog (`docs/decisions/v0.12.md`, review fixes).
- `controls.json` keeps `"version": 1`: `primary` is a new optional field, and the file ships with the exe, so no old reader meets it.
- Use the render-preview skill to check the pane at 100% and 150% after step 3 (UI).
- Tests: temp folders only, as `ControlTreeTests` does. No game folder, no registry.

## Spec
### `controls.json`: `primary`
```json
"primary": [
  { "tab": "ship", "name": "Yaw", "controls": ["YawAxisRaw", "YawLeftButton", "YawRightButton"] },
  { "tab": "ship", "name": "Boost", "controls": ["UseBoostJuice"] }
]
```
- `tab`: a tab id from `tabs` (`ship`, `srv`, `on-foot`, `general`). `name`: what the row says. `controls`: game control names, at least one.
- Groups show in the order their tab first appears in the list (the shipped list: Ship, SRV, On foot, General); entries in file order within a group.
- `ControlNames` parses it into `Primary` (`IReadOnlyList<PrimaryEntry>`, `PrimaryEntry(string Tab, string Name, IReadOnlyList<string> Controls)`). A bad entry (unknown tab, no controls) is skipped and named in `Problem`; a missing `primary` gives an empty list.

### `PrimaryBindings` (no UI)
`IReadOnlyList<PrimaryGroup> Build(ControlNames names, IReadOnlyList<TabNode> tabs)`.
- `PrimaryGroup(string Name, string? Problem, IReadOnlyList<PrimaryRow> Rows)`: the tab's display name; `Problem` is the `TabNode`'s (preset missing...), and then the rows are empty.
- `PrimaryRow(string Name, string Bindings, bool IsBound, string FocusControl)`.
  - One control: `Bindings` is the control's bindings joined " | " (as `ControlRow.Text`).
  - Several: each bound control as "<its readable name>: <bindings>", joined "; ". Example: "Yaw left: Keyboard: A; Yaw right: Keyboard: D". The name is left out when it is the action's own (the throttle axis is named "Throttle"), so an axis-only row reads "Device ...: Z axis".
  - None bound: `IsBound` false, `Bindings` "not bound".
  - A control not found in the tree (not in the preset's file) counts as unbound.
  - `FocusControl`: the first bound control, otherwise the first listed. Double-click opens the viewer there.

### The tab
- Right pane: `Primary bindings` (index 0), `Versions` (index 1).
- A `ListView` in Details view with groups (one per `PrimaryGroup`), two columns: **Control** and **Bound to**. The owner asked for Primary / Secondary columns, but an action with alternatives (axis or two buttons) doesn't fit them, so one column holds both. Check this with the owner at the first rc. A status label underneath: "Select a set to see its primary bindings.", "N of M primary controls bound", or the problem.
- A group with a `Problem` shows a single greyed row with the problem.
- Unbound rows: warning colour, text "not bound".
- Double-click or Enter on a row: `ControlViewer.ShowFor` for the selected set, then select `FocusControl` in the tree (expand, scroll, select). A new viewer always opens with "Hide unbound" off, so an unbound control is there too. Only the first fill selects it, so a later search never jumps back. The viewer gets an optional `focus` parameter.
- Long text in "Bound to" also shows in the row's tooltip (like the versions note).

### Draft primary list (owner checks)
In-game names from `controls.json`; "/" means any of them.

**Ship:** Pitch (axis / up / down), Roll (axis / left / right), Yaw (axis / left / right), Lateral thrust (axis / left / right), Vertical thrust (axis / up / down), Throttle (axis / forward / reverse keys), All stop, Flight assist, Boost, Frame shift (frame shift / supercruise / hyperspace), Landing gear, Hardpoints, Fire 1, Fire 2, Next fire group, Target ahead, Highest threat, Next subsystem, Next jump dest, Cargo scoop, Lights, Heatsink, Silent running, Shield cell, Chaff, Engines power, Systems power, Weapons power, Reset power distribution, UI focus, Nav panel, Comms panel, Role panel, Systems panel, Galaxy map, System map, Enter FSS, HUD mode.

**SRV:** Steer (axis / left / right), Speed (axis / increase / decrease), Vertical thrusters, Handbrake, Drive assist, Primary weapons, Turret mode, Target ahead, Lights, Cargo scoop, Recall/Dismiss ship, Galaxy map.

**On foot:** Forward/back (axis / forward / back), Strafe (axis / left / right), Turn (axis / left / right), Pitch (axis / up / down), Sprint, Jump, Crouch, Interact, Fire, Zoom, Reload, Primary weapon, Secondary weapon, Melee, Throw grenade, Health pack, Battery pack, Flashlight, Galaxy map.

**General:** UI up, UI down, UI left, UI right, UI select, UI back, Next panel, Previous panel.

## Steps
1. **set version**: csproj `<Version>0.12.3</Version>`, this heading, open `docs/devlog/v0.12.3.md`.
~~2. **primary list in controls.json**: the `primary` array (draft above), `ControlNames.Primary` and its parsing, tests (valid, missing, bad entries, unknown control names are kept: the tree decides). `docs/data.md`.~~
~~3. **PrimaryBindings**: the class and `PrimaryGroup`/`PrimaryRow`, tests over temp bindings folders (single control, alternatives with axis only and buttons only, nothing bound, control missing from the file, a tab whose preset is missing, group order).~~
~~4. **The tab**: the Primary bindings page in `OptionSetsPage`, first and selected; async refresh with the versions refresh; warning colour; status; tooltip. Render-preview check at 100% and 150%.~~
~~5. **Open in the viewer**: double-click/Enter opens the viewer at the control (`focus` parameter; "Hide unbound" starts off in a new viewer, so nothing to untick).~~
~~6. **docs**: README feature overview (Bindings tab), `docs/architecture.md`, smoke test item **AC. Primary bindings (v0.12.3)**, `docs/private/human-todo.md` lists AC and asks the owner to check the primary list against the game.~~

## Done when
- The Bindings page opens on Primary bindings for the selected set; grouped Ship / SRV / On foot / General; unbound actions in a warning colour; an action bound by buttons only, or axis only, is not a gap.
- A set whose Ship tab uses a built-in preset shows that preset's bindings, as the viewer does.
- Double-click opens the viewer at that control.
- Problems (no game folder, missing preset, no `StartPreset`) show as text, never a crash.
- Build with 0 warnings, format clean, tests pass; smoke AC passed by the owner, primary list checked.
