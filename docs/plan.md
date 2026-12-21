# Plan: v0.13.1, Profiles and CMDRs in one tab
Decisions: `docs/decisions/v0.13.1.md`. Branch: `v0.13.1-profiles-cmdrs`.

## Scope
- The Configuration tab's **Profiles** and **CMDRs** pages become one page, **Profiles**: CMDRs on the left, profiles on the right, each with its own buttons.
- The **CMDRs** page goes away.

## Non-scope
- New right-click menus on the Configuration lists (the launch panel has them).
- Any change to what the buttons do, to the launch panel, or to the data files.

## For the builder
- Designer only: move the four CMDR controls (`listBox_config_cmdr`, `button_config_cmdr_add`, `button_config_cmdr_login`, `button_config_cmdr_delete`) into `tabPage_config_profiles`, delete `tabPage_config_cmdrs` (field, `new`, `TabPages` entry, its block) and its entry in `MainForm.cs`'s dark-mode page list. Handlers keep their names (`docs/gotchas.md`, "Designer files wire event handlers by name").
- Designer comment lines are a bare `//`; check BOM and CRLF after a scripted edit (`docs/gotchas.md`).
- The page is 797 x 523 at 100%; the main window's size doesn't change, so `WindowZoom.UncappedBase` stays.
- `MainForm` can't be rendered (it reads machine state), so the layout is checked by its numbers and by the owner's smoke test.

## Spec
Page `tabPage_config_profiles`, text "Profiles", 100% units:

| Control | Location | Size | Text |
|---|---|---|---|
| `button_config_cmdr_add` | 6, 5 | 90 x 23 | Add CMDR |
| `button_config_cmdr_login` | 102, 5 | 90 x 23 | Log in... |
| `button_config_cmdr_delete` | 198, 5 | 90 x 23 | Delete |
| `listBox_config_cmdr` | 7, 34 | 282 x 485 | |
| `button_config_profiles_add` | 300, 5 | 90 x 23 | Add profile |
| `button_config_profiles_edit` | 396, 5 | 75 x 23 | Edit |
| `button_config_profiles_clone` | 477, 5 | 75 x 23 | Clone |
| `button_config_profiles_up` / `_down` | 558 / 587, 5 | 27 x 23 | ▲ / ▼ |
| `button_config_profiles_delete` | 670, 5 | 121 x 23 | Delete selected |
| `listBox_config_profiles` | 301, 34 | 490 x 485 | |

Tab order: the CMDR buttons and list first, then the profile ones.

## Steps
~~1. Set version: csproj 0.13.1, this plan, decisions, devlog.~~
~~2. One tab: the designer move, `MainForm.cs`'s dark-mode list, `MainForm.Profiles.cs`'s summary.~~
~~3. Docs: README (Getting started, CMDRs), `docs/architecture.md`, `docs/smoke-test.md` (new section AE, old "CMDRs tab" mentions), human-todo.~~

## Done when
- Configuration shows General / Profiles / Bindings / Graphics; Profiles has both lists side by side, nothing overlaps at 100% and 150%, and every button works as before.
- Smoke AE passes (owner).
