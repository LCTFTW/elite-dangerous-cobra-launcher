# Plan: v0.5 window zoom

Branch `v0.5-window-zoom`. Decisions: `docs/decisions/v0.5.md`. Devlog: `docs/devlog/v0.5.md`.

## Scope
- The main window can be resized by dragging its edges and corners. The aspect ratio stays fixed, and the whole layout (positions, sizes, fonts, console text) zooms by the same factor, live while dragging.
- Zoom range: 75% up to the largest size where the window fits the working area of its screen. Fitting the screen wins over 75%.
- On first start (no saved zoom), a window that wouldn't fit the screen at 100% opens at the largest zoom that fits.
- The zoom and the window position are saved in `gui_settings.json` and restored at startup. A position that's off every screen falls back to Windows' default.
- Dialogs (Add CMDR, Edit profile, name prompt) open at the main window's zoom. They stay non-resizable.

## Non-scope
- Free (unlocked-ratio) resizing, anchoring controls, a UI scale setting.
- Maximize (stays disabled). A "reset zoom" control.
- Layout changes on any tab. The two known bugs in `docs/known-bugs.md`.

## For the builder
- **You can't run the app.** Everything that needs the real window (drag feel, flicker, Aero Snap, monitors) is a smoke item for the owner. Put the logic in classes without UI so it can be unit tested.
- **Avoid rounding drift.** WinForms autoscaling (`AutoScaleMode.Font` on a font change, `Control.Scale`) scales the *current* bounds by a ratio and rounds to whole pixels each time. A live drag applies hundreds of small zooms, and the gaps between controls would slowly drift. Compute every control's bounds and font from a **baseline** (the layout at zoom 1 after construction at the current DPI) times the zoom. Check in the WinForms source (github.com/dotnet/winforms, `ContainerControl.PerformAutoScale`, `OnFontChanged`, `Form.OnDpiChanged`) that setting fonts doesn't trigger autoscaling on top of yours. With `AutoScaleMode.Font`, a font change *on the form* does. Record the mechanism you choose in the decisions file.
- **Three controls have their own font** (`lable_profile`, `label_server_status`, `button_launch`, all in `MainForm.Designer.cs`). They don't inherit the form's font, so they need scaling from their own base size.
- **Runtime-created controls:** `OptionSetsPage` adds its buttons, label and list in its constructor (called from the `MainForm` constructor). Take the baseline after that. Nothing else adds controls later. Check this again before relying on it.
- **DPI changes (PerMonitorV2):** moving the window to a monitor with another scale makes WinForms rescale the form itself. The baseline then has to follow (scale it by the DPI ratio and reapply the zoom from it), or you get double scaling. Find out what .NET 10 does on `DpiChanged` before writing this. Fonts are in points, so their base size probably stays the same.
- **The ratio applies to the client area.** The title bar and borders don't scale with zoom. Enforce the ratio in `WM_SIZING` (adjust the proposed rectangle, keep the edge or corner opposite the dragged one fixed). Sizes that don't come through `WM_SIZING` (Aero Snap, Win+arrow keys, a DPI change) are corrected afterwards: zoom = min(width zoom, height zoom), clamped, window set to that size.
- **Dark mode** (`ColorModes`) and the light tab headers must look as before at every zoom.
- **Invariants at risk:** `gui_settings.json` must keep loading (new optional fields only, missing = defaults, out-of-range values clamped when used, file not rewritten on load, as with `autoRunDelay`). Keep `*.Designer.cs` changes minimal (border style only); do the rest in code.
- **Flicker:** if live zoom flickers and double buffering or `SuspendLayout`/`ResumeLayout` doesn't fix it, stop and ask the owner (the fallback is zooming on release, which needs a decision).

## Spec

### Settings (`gui_settings.json`, `Models.cs`)
| Field | Type | Default |
|---|---|---|
| `windowZoom` | double: 1.0 = today's layout at the current Windows scale | 1.0 when missing. Used clamped to 0.75–4.0, then to what fits the screen. |
| `windowLeft` | int?: left edge of the window in screen pixels | null = Windows' default position |
| `windowTop` | int?: top edge of the window in screen pixels | null |

Saved when the window closes (in the existing `MainForm_FormClosing` save path, without breaking its order: cancel launch, restore swapped sets). Older versions ignore these fields.

### `WindowZoom` (new, static, no UI; unit tested)
Pure geometry on `Size`/`Rectangle`/`Point`, given the baseline client size, the non-client size (frame + title bar) and screens' working areas as parameters:
- `MinZoom = 0.75`, `MaxStoredZoom = 4.0`.
- `FitZoom(baseClient, nonClient, workArea)`: the largest zoom where the whole window fits the working area.
- `Clamp(zoom, fitZoom)`: clamp to [0.75, 4.0], then to `fitZoom` (which wins over 0.75).
- `AdjustSizing(edge, proposedWindowRect, baseClient, nonClient, fitZoom)`: the `WM_SIZING` rectangle with the ratio applied and the zoom clamped. Left/right edges follow the width, top/bottom follow the height, corners follow the width. The edge or corner opposite the dragged one stays put.
- `ZoomForClientSize(clientSize, baseClient)`: min of width and height ratio (for snap corrections).
- `Restore(savedLeft, savedTop, windowSize, workAreas)`: the saved position if at least the top 30 px of the window and 100 px of its width lie inside some working area, otherwise null (default position).
- `Scale(Rectangle, zoom)` / `Scale(float fontSize, zoom)`: rounding helpers used by `FormZoom`.

### `FormZoom` (new, UI helper; unit tested on in-memory controls)
- `new FormZoom(root)`: snapshot every descendant control's bounds, font, padding, minimum/maximum size and split container distance; freeze anchors to top-left (see the mechanism decision).
- `Apply(scale)`: set every control's font (explicitly, quarter-point steps) and bounds etc. from the snapshot × scale, inside `SuspendLayout`/`ResumeLayout`. Docked controls, tab pages and split panels are left to the layout. Applying 1.6, then 0.75, then 1.0 gives exactly the original bounds and fonts. The root's own size and font are not touched.
- Used by the main form (live) and the dialogs (once, before they're shown).

### Main form
- `FormBorderStyle.Sizable`, `MaximizeBox = false` (as now). Startup: take the baseline, read the settings, compute the zoom (`Clamp(windowZoom, FitZoom(...))` for the screen the window opens on), apply it, restore the position if `Restore` allows it.
- `WndProc`: `WM_SIZING` → `AdjustSizing`; after any resize, apply the zoom (live). Corrections for snap and DPI changes as in "For the builder".
- `MainForm.Zoom` (current zoom) is passed to the dialogs.

### Dialogs
`AddCmdr`, `EditProfile` and `NamePrompt` take the zoom and apply it with `FormZoom` before showing. They stay `FixedSingle`/`FixedDialog`.

## Steps
~~1. Settings fields `windowZoom`, `windowLeft`, `windowTop` in `Models.cs`; `docs/data.md`; tests (missing fields give defaults, an old file loads, values round-trip). Not used yet.~~
~~2. `WindowZoom` with unit tests (fit, clamp incl. fit winning over 75%, each sizing edge and corner, snap correction, restore on/off screen, rounding).~~
~~3. `FormZoom` with unit tests on in-memory controls (no handles, nothing shown): round trip back to the original bounds, own fonts scaled, inherited fonts left alone, docked controls untouched.~~ (All fonts are set explicitly; see decisions.)
~~4. Main form: sizable border, baseline, `WM_SIZING` ratio lock, live zoom, snap and DPI corrections. Smoke items L1–L5, L8–L9.~~
~~5. Restore and save zoom and position (startup fit to screen, off-screen fallback, save on close). Smoke items L6–L7.~~
~~6. Dialogs open at the main window's zoom. Smoke item L10.~~
~~7. Docs: `docs/smoke-test.md` section L, `docs/architecture.md`, `README.md` (window can be resized), new traps in `docs/gotchas.md`.~~

## Done when
- The main window resizes by dragging only, with the ratio fixed, and the contents zoom live without drift: shrinking and growing back gives the same layout.
- It never opens bigger than its screen's working area, can't be dragged smaller than 75% (unless that doesn't fit) or bigger than the screen.
- Zoom and position come back after a restart. An off-screen position falls back to the default, and an old `gui_settings.json` loads unchanged.
- Dialogs open at the same zoom.
- Build with 0 warnings, format clean, all unit tests pass.
- Owner passes `docs/smoke-test.md` section L (new) and spot-checks C (Config tab), J and K (Bindings and Graphics tabs) at a zoom other than 100%, in light and dark mode.

### Smoke items for section L (write them into `docs/smoke-test.md` in step 7)
1. Drag each edge and each corner: the ratio stays fixed, the contents zoom while dragging, no visible flicker that bothers you.
2. Shrink to the minimum: stops at 75%; text still readable. Grow: stops when the window fills the screen (taskbar not covered).
3. Shrink, grow, back to the start size several times: the layout doesn't drift (gaps and alignment as before).
4. Every tab (Console, Config: General, Profiles, CMDRs, Bindings, Graphics) at about 75% and about 150%: nothing clipped or overlapping that isn't also at 100%. Light and dark mode.
5. Maximize button disabled; double-clicking the title bar does nothing.
6. Close and start again: same size and position.
7. Set `windowLeft` to 99999 in `gui_settings.json` (or disconnect the monitor it was on): it opens at the default position, fully on screen. With Windows scaling at 150% on a 1080p screen and no saved zoom, it opens fitting the screen.
8. Aero Snap (drag to a screen edge) and Win+arrow keys: the window ends up at the fixed ratio, not stretched.
9. If you have two monitors with different scaling: move the window across; it stays at the same zoom, no double-sized or tiny layout.
10. Add CMDR, Edit profile and Rename (name prompt) open at the main window's zoom.
