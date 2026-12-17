# Plan: v0.10, CMDR and profile split

Branch `v0.10-cmdr-split`. Decisions: `docs/decisions/v0.10.md`. The owner's mockup: `docs/private/v0.10-mockup.png` (local only; its CMDR names are real, never copy it into the repo).

## Scope
- Pick the CMDR and the profile separately in the main window; a launch is CMDR + profile.
- Twin lists (CMDR, profile) under the console, a launch summary column, and a LAUNCH button that names the pair.
- "Steam account" becomes an entry at the top of the CMDR list, shown only when Steam started the main window. Every other CMDR logs in with its Frontier alias.
- A profile's own CMDR (or Steam account) only pre-selects that entry when the profile is clicked.
- Remember the last pair (`lastCmdrIndex`, `lastSteamAccount`); auto-run launches it.
- Profile editor: the CMDR field becomes optional ("Preferred CMDR"); the "Use Steam login when started from Steam" checkbox goes.
- First-start setup: the first profile is "Odyssey" with no CMDR; the setup saves the pair.

## Non-scope
- Launching several CMDRs at once with one profile (backlog).
- Merging profiles that only differ by CMDR.
- Managing CMDRs from the main window (add, delete, log in stay on Configuration → CMDRs).
- A new window size, a sidebar, the UI overhaul, cAPI status.
- README screenshots (after v0.10, `docs/backlog.md`, "Before 1.0").

## For the builder
- **Layout in the designer, not in code.** Add the new controls in `MainForm.Designer.cs` inside `splitContainer1.Panel2` (designed 819x754, Panel2 is the 169 px under the splitter at 581). The window zoom snapshots designer controls; controls built in code need `CodeLayout` (`docs/gotchas.md`). No anchors on the new controls (the zoom freezes them). The window's designer size doesn't change, so `WindowZoom`'s constants stay.
- **Render the window before and after** with the `render-preview` skill, at 100% and 150%, light and dark. Check nothing overlaps and long names don't run into the next column.
- **Selection events fire during `bindList`.** Pre-selecting a profile's CMDR must happen only on a user's change of the profile selection, not when `refreshLists` rebinds (after an edit, a delete, `Activated`), or the CMDR the user picked jumps back. Guard with a flag around programmatic binds.
- **`Activated` rebinds the CMDR list** (`refreshCmdrList`, login status). It must keep the selection by key, including the Steam account entry (a key that is not a CMDR index).
- **Never launch a different account than the one shown.** Auto-run launches only if the remembered CMDR is in the list and selected; otherwise it logs why and doesn't launch.
- **Secondary windows** have a read-only store: the remembered pair changes in memory only. They never show the Steam account entry and have no "Edit…" link.
- **`steamCompatible` round-trips.** v0.10 ignores it but keeps the value when it saves a profile (older versions read it), and sets it true together with `steamAccount` as v0.4 did.
- **Old versions on new files:** a profile saved without a CMDR shows "no CMDR" in v0.9 and refuses to launch there. Accepted (decision "Pre-select only").
- Designer handlers are wired by name: remove the `checkBox_steam` lines from `EditProfile.Designer.cs` and its uses in `EditProfile.cs` together.
- Invariants at risk: JSON field names (add only, `docs/data.md`), UI thread, no real machine state in tests.

## Spec

### Data (`docs/data.md`)
`gui_settings.json`, two new fields:
| Field | Type | Default |
|---|---|---|
| `lastCmdrIndex` | int? (v0.10): the CMDR of the last launch | null |
| `lastSteamAccount` | bool (v0.10): the last launch used the Steam account (then `lastCmdrIndex` is null) | false |

Saved together with `lastProfileId` when a launch starts (where `LastProfileId` is saved today, `MainForm.Launch.cs`).

**Old files** (neither field present, i.e. `lastCmdrIndex` null and `lastSteamAccount` false): the remembered CMDR comes from the last launched profile: its `steamAccount` → Steam account, else its `CmdrIndex`. Computed on load, the file isn't rewritten until the next launch.

`AppStore`:
- Deleting the CMDR `lastCmdrIndex` points at keeps the field (build-time change, decisions 2026-12-17 "Deleted last CMDR stays remembered"): cleared, the old-file fallback would pick the last profile's own CMDR and auto-run could launch another account.
- A new CMDR never gets the index `lastCmdrIndex` holds (add it to `taken` in `AddCmdr`).

Profiles: no new fields. `CmdrIndex` and `steamAccount` now mean "preferred CMDR"; `steamCompatible` is ignored on read and kept on write.

### Launch account
A small type for what the CMDR list holds: a CMDR (by index) or the Steam account. `LaunchArgs.Build(config, profile, account, startedBySteam)`:
- Steam account and started by Steam: `/steam`.
- Steam account otherwise: null (refused). Messages as today: secondary window "The Steam account launches only from a main window started by Steam."; main window the existing "only works when Steam starts this launcher…" text.
- A CMDR: `/frontier <alias>`, whatever `steamCompatible` says and whether or not Steam started the launcher.
- No account (nothing selected, or a deleted CMDR): null, "Choose a CMDR." 
- The rest of the arguments as today. `UsesSteamLogin` is true only for the Steam account. Update `docs/launcher.md`, "Steam login", and `LaunchArgsTests`.
- The startup console line becomes "Started by Steam: the Steam account is at the top of the CMDR list."

### Main window (bottom panel)
From the mockup, left to right, same window size:
- **CMDR** (bold label) over the CMDR list. Rows: "Steam account" first (only in a main window started by Steam), then the CMDRs in file order as `CMDR <username>`, with LoginStatus's " (not logged in)" suffix as on the CMDRs tab. No alias in this list.
- **PROFILE** (bold label) over the profile list, with an "Edit…" link right-aligned above it (main window only) that opens the profile editor for the selected profile, as the Profiles tab's Edit does.
- **Launch summary** (bold label) and a wrapped text for the selected profile: product, "VR" if on, "Bindings: <set>" and "Graphics: <set>" when set, "<n> companion apps" when the profile starts any. Secondary window: sets and companion apps are left out and the text ends with "secondary window: no sets or companion apps". Under it, the server status (moved from the middle).
- **LAUNCH button**, full width as today: `LAUNCH — CMDR <username> · <profile>`, `LAUNCH (DRY RUN) — …` with dry run, `LAUNCH — Steam account · <profile>`; just `LAUNCH` when either list has no selection (the click then says what's missing). CANCEL and the countdown texts are unchanged. Long text ends with an ellipsis (`AutoEllipsis`).
- Text building (button, summary, list rows) lives in a pure helper with unit tests.

Behaviour:
- **At start:** the profile list selects `lastProfileId` (as today); the CMDR list selects the remembered CMDR (see Data). If it isn't in the list (deleted, or the Steam account without a Steam start), the first entry is selected and auto-run doesn't launch ("Auto-launch skipped: the last CMDR isn't available."). With no remembered CMDR at all, the first entry is selected and auto-run doesn't launch either.
- **User picks a profile:** if it names a CMDR that's in the list, that CMDR is selected; if it's a Steam account profile and the entry is shown, the Steam account is selected; otherwise the CMDR selection stays.
- **User picks a CMDR:** only the button and summary change.
- **Launch** uses the two selections and saves them as the last pair (`lastProfileId`, `lastCmdrIndex`, `lastSteamAccount`). Restarts within a launch keep the pair it started with, even if the lists change meanwhile.
- **Auto-run** launches the remembered pair, as above. Started by Steam or not makes no difference (decision "Which CMDR at start").
- Keyboard: Tab order CMDR list → profile list → LAUNCH. Keep the profile list's existing launch shortcuts (double-click, Enter) if any.

### Profile editor
- Label "CMDR" → "Preferred CMDR". Items: "None (use the selected CMDR)", the CMDRs, "Steam account" (always offered here). The "Choose a CMDR or Steam account" check on save goes: none is valid.
- Saving: None → `CmdrIndex` null, `steamAccount` false; a CMDR → its index, `steamAccount` false; Steam account → `CmdrIndex` null, `steamAccount` true, `steamCompatible` true. Otherwise `steamCompatible` keeps the profile's old value.
- Remove the "Use Steam login when started from Steam" checkbox and move the controls under it up by its row (25 px), shrinking the group box and the dialog to match.

### First-start setup (`FirstStartSetup`, `SetupWizard`)
- The profile is named "Odyssey" (`AppStore.CopyName` when taken), no `CmdrIndex`, `steamAccount` false. Product, companion apps as today.
- The setup saves the pair: `lastProfileId` = the new profile, `lastCmdrIndex` = the CMDR (Frontier) or `lastSteamAccount` = true (Steam).
- The Done page's summary names the account and the profile: "CMDR <name> [<alias>] with profile Odyssey" / "Steam account with profile Odyssey" (plus the apps as today).

### Docs
- `README.md`: the feature overview (CMDRs and profiles picked separately) and the Steam section (select "Steam account"; the per-profile checkbox is gone).
- `docs/data.md`, `docs/launcher.md` ("Steam login"), `docs/architecture.md` if the main window section names the profile list.
- `docs/smoke-test.md`: new section V (below); adjust B, D, H, N and Q where they mention a profile's CMDR or the Steam checkbox.

## Steps
~~1. **Set version**: csproj `<Version>0.10.0</Version>`, heading of this plan.~~
~~2. **Remembered CMDR (data)**: `AppConfig.LastCmdrIndex`, `LastSteamAccount`; the remembered-account rule with the old-file fallback; delete keeps it; `AddCmdr` skips its index. Tests in `AppStoreTests` (old file, new file, deleted CMDR, index reuse). `docs/data.md`.~~
~~3. **Launch account**: the account type, `LaunchArgs.Build` by account, `steamCompatible` ignored, refusal messages, startup console line. `LaunchArgsTests`. `docs/launcher.md`.~~ (Until step 5, LAUNCH uses the profile's own account.)
~~4. **Twin lists layout**: designer changes to Panel2 (CMDR label and list, profile list, "Edit…" link, summary labels, server status moved), the Steam account row, CMDR rows with login status. Render previews. No behaviour change to launching yet beyond filling the lists.~~ Built as a designer `LaunchPanel` user control docked in Panel2 (so it renders without `MainForm`), and "Edit…" became a small button (a link was dark blue on dark grey and clipped at 150%).
~~5. **Pair selection and launch**: start selection, profile pre-select (with the rebind guard), launch with the pair and save it, auto-run rule, secondary window, button and summary texts (pure helper + tests).~~ Auto-run also skips when another CMDR or profile was selected during the startup checks. The summary refreshes on tab switches and window activation (the Companion apps tab has no change event).
~~6. **Profile editor**: Preferred CMDR, checkbox removed, layout moved up, save rules. Render preview of the dialog.~~ The General group's fields moved to x 97 (as in Launch options) so "Preferred CMDR" fits; a CMDR that no longer exists shows as None.
~~7. **First-start setup**: "Odyssey" profile, saved pair, Done text. `SetupWizardTests`.~~ Done text: "CMDR <name> [<alias>] with profile Odyssey (Odyssey)[, starting <apps>]". The Account and Done page intros and the Steam note were reworded for the split.
~~8. **Docs and smoke test**: README, `docs/smoke-test.md` section V and the adjusted sections, `docs/architecture.md`. (The backlog item already moved here during the design.)~~ Section V has the draft's items plus the CMDR markers, the summary, an old settings file and keeping the CMDR across edits. H was rewritten for the Steam account entry; B, D, N, Q and U were adjusted.

## Done when
- With 3 CMDRs and 3 profiles, any of the 9 pairs launches (dry run) with the CMDR and profile shown on the button, and the console's "Starting …" line has that CMDR's alias.
- Clicking a profile that names a CMDR selects it; clicking a CMDR afterwards launches that CMDR instead.
- Restarting the launcher selects the last launched pair; with auto-run on it launches that pair. An old `gui_settings.json` without the new fields starts on the last profile's CMDR.
- Started by Steam, "Steam account" is the first CMDR row and launches with `/steam` ("(Steam login)"); started normally and in a secondary window it isn't listed, and a CMDR launches with `/frontier` even for a profile that had the Steam checkbox ticked.
- A fresh setup gives a CMDR, a profile "Odyssey" and both selected.
- Profile editor: no Steam checkbox; "None" saves; old files with `steamCompatible` load and keep the value.
- Build with 0 warnings, format clean, tests pass; smoke-test V plus the adjusted B, D, H, N, Q, L (zoom with the new layout) pass for the owner.

### Smoke test V (to add): CMDR and profile split (v0.10)
1. Twin lists show at 100% and 150% display scaling and at window zoom 0.75 / 2.0, light and dark, without overlap or clipping.
2. Pick each CMDR with one profile, dry run: button text and the `/frontier <alias>` in the console match.
3. Profile with a preferred CMDR pre-selects it; changing the CMDR afterwards launches the changed one.
4. Close and reopen: last pair selected. Auto-run on: launches it after the countdown.
5. Delete the last-used CMDR on the CMDRs tab, reopen: first CMDR selected, auto-run says it skipped.
6. Start from Steam: "Steam account" on top, launches with Steam login; a CMDR launches with Frontier login. Secondary window from it: no Steam account row.
7. `--setup` on a dev data folder: profile "Odyssey" and the CMDR are selected after the setup.
8. Profile editor: preferred CMDR None / CMDR / Steam account save and reopen correctly; no Steam checkbox.
