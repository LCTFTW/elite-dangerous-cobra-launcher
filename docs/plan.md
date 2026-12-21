# Plan: v0.13.1, Profiles and CMDRs in one tab
Decisions: `docs/decisions/v0.13.1.md`. Branch: `v0.13.1-profiles-cmdrs`.

## Scope
- The Configuration tab's **Profiles** and **CMDRs** pages become one page, **Profiles**: profiles on the left, CMDRs on the right, each with its own buttons (owner, rc1: swapped, also in the launch panel).
- The launch panel below the tabs: PROFILE left, CMDR right (owner, rc1).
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
| `label_config_profiles` | 3, 6 | auto | PROFILES (bold, as the launch panel's headings) |
| `label_config_cmdrs` | 506, 6 | auto | CMDRS (bold) |
| `button_config_profiles_add` | 6, 28 | 90 x 23 | Add profile |
| `button_config_profiles_edit` | 102, 28 | 75 x 23 | Edit |
| `button_config_profiles_clone` | 183, 28 | 75 x 23 | Clone |
| `button_config_profiles_up` / `_down` | 264 / 293, 28 | 27 x 23 | ▲ / ▼ |
| `button_config_profiles_delete` | 376, 28 | 121 x 23 | Delete selected |
| `listBox_config_profiles` | 7, 57 | 490 x 462 | |
| `button_config_cmdr_add` | 509, 28 | 90 x 23 | Add CMDR |
| `button_config_cmdr_login` | 605, 28 | 90 x 23 | Log in... |
| `button_config_cmdr_delete` | 701, 28 | 90 x 23 | Delete |
| `listBox_config_cmdr` | 509, 57 | 282 x 462 | |

Tab order: the profile buttons and list first, then the CMDR ones.

`LaunchPanel`: `label_profile` 3, 6 and `listBox_profiles` 6, 26 (tab 0); `label_cmdr` 273, 6 and `listBox_cmdrs` 276, 26 (tab 1); sizes unchanged.

## Steps
~~1. Set version: csproj 0.13.1, this plan, decisions, devlog.~~
~~2. One tab: the designer move, `MainForm.cs`'s dark-mode list, `MainForm.Profiles.cs`'s summary.~~
~~3. Docs: README (Getting started, CMDRs), `docs/architecture.md`, `docs/smoke-test.md` (new section AE, old "CMDRs tab" mentions), human-todo.~~

## Done when
- Configuration shows General / Profiles / Bindings / Graphics; Profiles has both lists side by side, nothing overlaps at 100% and 150%, and every button works as before.
- Smoke AE passes (owner).
