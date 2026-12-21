# Plan: v0.13, the Graphics tab like Bindings
Decisions: `docs/decisions/v0.13.md`. Branch: `v0.13-graphics-sets`.

## Scope
- **Split Graphics tab**: the sets list on the left, on the right a tab control with **Key settings** (first, selected) and **Versions** (the v0.12.2 pane, now for graphics sets too).
- **Key settings**: a fixed list of about 10 values of the selected set that tell sets apart (draft below).
- **Graphics viewer**: a read-only window with every value of a set (or of the game's `Options\Graphics`) under readable names, in sections, with search and Ctrl+C. Opened from "View settings", "View active settings", the set list's right-click menu, and a double-click on a key setting (at that row).
- **`graphics.json`**: our table of names, sections, value labels and the key list, shipped next to `controls.json`.

## Non-scope
- Writing or editing any graphics file (owner: read-only).
- An Edit list for the key settings (owner: fixed list).
- Profiles and CMDRs in one tab (v0.13.1).
- Comparing two sets or two versions value by value.
- `GraphicsConfigurationOverride.xml` contents beyond "custom HUD colour: yes/no" and a one-row summary (below).

## For the builder
- **Logic without UI** (backlog "2.0 UI"): `GraphicsNames` (the table) and `GraphicsSettings` (reading a folder into sections and rows) have no UI and get unit tests over temp folders. The page and the viewer only show their results.
- **Follow the preset, like the controls viewer.** `Settings.xml` → `PresetName` picks the quality values: `Custom` → the set's newest `Custom.<major>.<minor>.fxcfg` (compare major then minor as numbers: `4.10` is newer than `4.9`); any other name → `OptionDefaults\<name>.fxcfg` in the product folder, found as `PresetFiles.ControlSchemesFor` finds `ControlSchemes` (`ProductFolder.Detect(gameDir, "edo")`, then `"edh"`). The built-in files have a different root (`RenderOptions`, not `Root`) and partly other element names (`TextureQuality` and `FOV` are in them, `BlurEnabled` isn't): read every child element of the root, whatever the root is called.
- **Check first:** `StartPreset.start` in `Options\Graphics` held `High` on the owner's PC while `Settings.xml` said `Low`. Treat `Settings.xml` as the active preset and show `StartPreset.start` only in the viewer's "Other". If the owner's smoke test shows the game uses the other one, swap.
- **Value labels are a draft.** Quality levels are not all 0-4 with the same words; `FullScreen` is 0/1/2 (windowed / fullscreen / borderless, to confirm in game). Unknown numbers show as the raw value, never a wrong label. The owner checks the table against the game's menu at the first rc, like the v0.12 headings.
- **The pane code is "Bindings only"** in `OptionSetsPage` (`bindings ?` in the constructor, `refreshPane`, `buildPane`). Make it per kind: both kinds get the pane and Versions; the first tab is Primary bindings or Key settings. Keep `CodeLayoutTests` covering both kinds at five scalings.
- **An unshown `TabControl` leaves its page at 200x100** (`docs/gotchas.md`): size pages the way the bindings pane does.
- **Off the UI thread** with a generation counter, as `RefreshPrimary` does; skip the result if the page closed.
- **Swap lock:** reading a set while it is linked in for a launch reads the junction's target, which is the same folder: fine, as for bindings. Never write.
- **Problems** (no `Settings.xml`, unreadable XML, preset file missing, no game folder) show as status text or a greyed row, never the crash dialog.
- `graphics.json` is a new file with `"version": 1`; it ships with the exe (csproj `CopyToOutputDirectory`, like `controls.json`) and has to be in the single-file publish and the zips (`build-release.ps1`). Check the rc's folder.
- Render-preview check after steps 4 and 5, at 100% and 150%.
- Tests: temp folders only, no real game or Options folder, no registry.

## Spec
### `graphics.json`
```json
{
  "version": 1,
  "sections": [ { "id": "display", "name": "Display" }, { "id": "quality", "name": "Quality" } ],
  "settings": [
    { "id": "display:ScreenWidth", "name": "Screen width", "section": "display" },
    { "id": "display:FullScreen", "name": "Window mode", "section": "display",
      "values": { "0": "Windowed", "1": "Fullscreen", "2": "Borderless" } },
    { "id": "quality:DOFEnabled", "name": "Depth of field", "section": "quality", "flag": true }
  ],
  "key": [
    { "name": "Resolution", "settings": ["display:ScreenWidth", "display:ScreenHeight"], "format": "{0} x {1}" },
    { "name": "Window mode", "settings": ["display:FullScreen"] }
  ]
}
```
- `id`: `file:element`, with `file` one of `display` (`DisplaySettings.xml`), `settings` (`Settings.xml`), `quality` (the active preset's `.fxcfg`). Sections in table order: Display, Quality, Camera and view, VR, Other. Settings in table order within a section.
- `values` optional; a value without a label shows raw. Booleans show as Yes / No.
- `key`: rows of the Key settings tab, each one or more `file:key` settings and an optional `format` (`string.Format` with the shown values) or `compute` (`hz`, `fpscap`, `hud`, step 2); without either, the values joined with " ". Quality levels get no labels until the owner checks them (numbers shown raw).
- `GraphicsNames.Parse` like `ControlNames.Parse`: bad entries skipped and counted in `Problem`; a missing file gives an empty table with a problem.

### `GraphicsSettings` (no UI)
`GraphicsView Read(GraphicsNames names, string folder, string? gameDir)`.
- `GraphicsView(string? PresetName, string? QualitySource, string? Problem, IReadOnlyList<GraphicsSection> Sections)`; `GraphicsSection(string Name, string? Problem, IReadOnlyList<GraphicsRow> Rows)`; `GraphicsRow(string Id, string Name, string Value, string File)`. `Id` is `file:key`.
- Rows for every element in the three files: named ones in table order, then the unknown ones under "Other" with their element name, file order.
- `QualitySource`: "Custom preset (Custom.4.5.fxcfg)" or "Built-in preset High (game folder)"; the Quality section's `Problem` when it can't be read ("The game folder isn't set, so the built-in preset High can't be read.").
- `GraphicsConfigurationOverride.xml`: in "Other" as one row, "Overrides file", value "yes (N lines)" or "no". `StartPreset.start`: one row with its first line.
- `IReadOnlyList<KeyRow> Key(GraphicsNames names, GraphicsView view)`, `KeyRow(string Name, string Value, bool Known, string FocusId)`: a row whose settings are all missing reads "not set" (`Known` false). "Custom HUD colour" is a key row computed from the overrides file (yes when it has a `GUIColour` element).

### The Graphics tab
- Row 1: Save current graphics settings as, Load into game, Rename, **View settings**. Row 2: Open sets folder, Open game folder, **View active settings**. Same places as on Bindings.
- Right pane: **Key settings** (index 0), **Versions** (index 1). Key settings: a status label ("Preset High, from the game folder." / problem), a two-column ListView (**Setting**, **Value**), "not set" rows greyed. Double-click or Enter opens the viewer at that row. No button under it.
- Versions: as on Bindings (Save version, Restore, Delete, Open folder; refused while the set is linked in).
- Right-click on a set: "View settings".

### Graphics viewer
- A docked, resizable window like `ControlViewer`: a search box, a tree (section → setting: "Name: value", tooltip with the file and element name), Ctrl+C copies the line. Title "Graphics settings: <set>" or "Graphics settings: game folder". A status line with the preset source.
- `ShowFor(owner, names, folder, gameDir, title, focus = null)`: `focus` selects that row on the first fill. Zoom scales its font, as the controls viewer does.

### Key settings draft
Resolution (ScreenWidth x ScreenHeight), Window mode (FullScreen), Monitor (Monitor), Refresh rate (DX11_RefreshRateNumerator / Denominator, as Hz), FPS cap (LimitFrameRate + MaxFramesPerSecond: "144" or "off"), VSync, Preset (Settings PresetName), Supersampling (SSAAMultiplier), Upscaling (UpscalingQuality), FOV, Custom HUD colour.

## Steps
~~1. **set version**: csproj `<Version>0.13.0</Version>` (three parts: Velopack refuses `0.13`), this heading, open `docs/devlog/v0.13.md`.~~
~~2. **graphics.json and GraphicsNames**: the table (every element seen in the owner's `Settings.xml`, `DisplaySettings.xml`, `Custom.4.5.fxcfg` and the built-in `High.fxcfg`), parsing, shipping in the output and the release folder. Tests (valid, missing file, bad entries, the shipped table parses with no problem and its key rows name known settings). `docs/data.md`.~~
~~3. **GraphicsSettings**: reading a folder, following the preset (custom newest by version number, built-in from the game folder, missing game folder or preset file), unknown elements under Other, the overrides row, key rows. Tests over temp folders.~~
~~4. **Split Graphics tab**: the pane for both kinds, Key settings first with the async refresh, Versions for graphics. Layout tests for both kinds; render check.~~
~~5. **Graphics viewer**: the window, the two buttons, the right-click menu, double-click from Key settings at the row. Render check.~~
~~6. **docs**: README feature overview (Graphics tab), `docs/architecture.md`, smoke test **AD. Graphics sets (v0.13)**, `docs/private/human-todo.md` (AD, and check the names and value labels against the game's menu).~~

## Done when
- The Graphics tab opens with Key settings for the selected set; Versions works for graphics sets as for bindings.
- A set on a built-in preset shows that preset's quality values from the game folder; a Custom one shows its newest custom file.
- The viewer lists every value, unknown ones under Other; double-click on a key setting opens it there.
- Nothing writes a graphics file; problems show as text, never a crash.
- Build with 0 warnings, format clean, tests pass; smoke AD passed by the owner, names and labels checked.
