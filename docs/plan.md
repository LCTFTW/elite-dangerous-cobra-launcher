# Plan: v0.12.2, versions of bindings sets

Branch `v0.12.2-set-versions`. Decisions: `docs/decisions/v0.12.2.md`. Backlog origin: "Before 1.0", the v0.12.2 entry (moved here).

## Scope
- **Versions of a bindings set**: the copies in `backups\bindings\<set>\<time>\` listed with when and why they were made, restorable, deletable.
- **Save version**: a copy on demand, with an optional note. **Before restore**: a copy of the current files before every restore.
- **The split Bindings tab**: sets on the left, a tab control on the right with one tab, **Versions** (v0.12.3 adds the primary bindings tab).
- Pruning keeps the 10 newest automatic versions per set; versions saved by hand stay.

## Non-scope
- Graphics sets (v0.13), a control-by-control diff between versions, the primary bindings tab (v0.12.3).
- Versions of the game's own `Options\Bindings` (`backups\game-bindings\`, `original-bindings-*`): unchanged, not listed.
- Git, compression, versions outside our folder.

## For the builder
- **The backups already exist** (v0.4): `OptionsSwap.swapIn` copies the set to `BackupsFolder\<set>\<yyyyMMdd-HHmmss>` before a launch, `compareWithSnapshot` keeps it when the game changed the set and calls `pruneBackups`. `UniqueFolder` avoids a clash within the same second. Reuse `CopyFolder`, `SameFiles`, `StampFormat`, `UniqueFolder`, `Locked`.
- **Pruning changes**: `PruneFolder` today keeps the 10 newest sub-folders of any kind. For a set's folder it must count only automatic versions (no `version.json`, or kind `beforeRestore`), skip manual ones, and never delete the running launch's snapshot. `GameBackupsFolder` pruning stays as it is.
- **The running launch's snapshot** sits in the same folder while a set is linked in (`ReadState().Snapshot`): leave it out of the list and out of every count.
- **Restore under the lock** (`Swap.Locked`), refused while `Swap.LinkedSet()` is that set; the set folder must exist. Order: copy the set to a new "Before restore" version (with `version.json`), then replace the set's `*.binds`/`*.start` from the version (`Kind.ComparedPatterns`), deleting compared files the version doesn't have; other files stay. A failure after the safety copy says where the safety copy is, as `LoadIntoGame` does.
- **Old GUIs**: v0.12.1 and earlier prune `backups\bindings\<set>` by count, manual versions included, and ignore `version.json`. Fine: say so in `docs/data.md`.
- **Layout traps** (`docs/gotchas.md`): every control built in code goes through `CodeLayout` (100% units, `PlaceRow`, `Scale` by `Factor`, no anchors, no `AutoSize`); a no-overlap test at several factors; an off-screen render. The right side's `TabControl` is new on these pages: check the window zoom (`FormZoom`) lays out its page's children too, and check the render shows them (an unshown `TabControl` leaves its page 200x100: give the page its size).
- **Graphics page unchanged**: `OptionSetsPage` is shared; the split and the pane only for `OptionsKind.Bindings`, like the viewer buttons.
- Logic without UI (the "2.0 UI" rule): a `SetVersions` class (list, save, restore, delete, prune) that v0.12.3 and v0.13 reuse; the pane stays thin.

## Spec

### Data (`version.json`, `docs/data.md`)
- `backups\bindings\<set>\<yyyyMMdd-HHmmss>\version.json`, optional: `{ "kind": "manual" | "beforeRestore", "note": string }`. Missing file, unreadable file or unknown kind = "Changed in game". `note` only for `manual`, trimmed, at most 80 characters, may be empty.
- Not copied back into the set on restore (only `*.binds` and `*.start` are).

### `SetVersions` (new, no UI)
- `SetVersions(OptionsSwap swap)`.
- `List(set)` → newest first: `SetVersion(Folder, When, Kind, Note)` (`When` from the folder name, local time; folders whose name isn't a timestamp are skipped). The running launch's snapshot is left out.
- `SameAsSet(set, version)` → bool: `SameFiles` on the compared patterns.
- `Save(set, note)` → the new version: copies the set folder, writes `version.json` (manual). Refused when the set doesn't exist.
- `Restore(set, version)` → the "Before restore" version: under the lock, refused while the set is linked in. Then prunes.
- `Delete(version)`: deletes the folder; only folders under `BackupsFolder\<set>`, never the running snapshot.
- `Prune(set)`: keeps the 10 newest automatic versions; used by `Restore` and by `OptionsSwap.compareWithSnapshot` (in place of `pruneBackups`).

### The Bindings tab (`OptionSetsPage`, bindings only)
- Rows 1 and 2 and the info label stay full width. Below them: the sets list on the left (about 45% of the width), a `TabControl` on the right with the tab **Versions**.
- Versions tab: a `ListView` (Details, full row select, one selection) with columns **When** (`2026-12-19 22:27`), **Why** ("Saved by you", "Changed in game", "Before restore"), **Note**. Versions matching the set's current files get ", same as now" after Why. Under the list the buttons **Save version**, **Restore**, **Delete**, **Open folder**.
- No set selected: an empty list, a line "Select a set to see its versions.", all buttons disabled. A set with no versions: "No versions yet. One is kept when the game changes the set, or save one now."
- **Save version** asks for the note with `NamePrompt` (optional, may be blank), saves, selects the new row. **Restore** asks first ("Restore set X to the version of <when>? The current files are kept as a version first."), then refreshes; disabled while the set is linked in, and the line says why. **Delete** asks first. **Open folder** opens the version's folder in Explorer.
- The pane refreshes when the selected set changes, after the swap's restore (`runner.Restored`), and after its own actions. File work runs off the UI thread through the page's `busy` like the other buttons.
- A secondary window (v0.7 rule: it doesn't change files): the pane lists versions, its buttons except Open folder are disabled.
- As built: a secondary window has no Configuration tab at all (v0.7), so it never shows the pane. The pane starts at 340 (100% units) so the Why column fits "Changed in game, same as now"; cut-off cells show a tooltip; a double-click opens the version's folder.

## Steps
~~1. **Set version**: csproj `0.12.2`, this plan, the decisions, backlog move.~~
~~2. **`SetVersions`**: list, `version.json`, save, restore, delete, prune; `compareWithSnapshot` uses the new prune. Tests on temp folders (old backups without `version.json`, manual ones survive pruning, the running snapshot hidden and kept, restore refused while linked, the safety copy). `docs/data.md`.~~
~~3. **The split Bindings tab**: the list on the left, the `TabControl` with the Versions tab and its buttons, the secondary-window rule. No-overlap test, render preview, smoke item.~~
~~4. **Docs**: README (features), `docs/architecture.md`, backlog's v0.12.3 entry (now only the primary bindings tab), devlog.~~

## Done when
- Build with 0 warnings, format clean, all tests pass.
- The owner's bindings sets show their existing backups as "Changed in game" versions; Save version with a note shows at the top; Restore brings the files back and adds a "Before restore" version; restoring that one undoes it.
- Manual versions survive more than 10 automatic ones.
- The Graphics tab looks as before.
- Owner smoke test (new section **AB**) with the latest rc, at 100% and 150% scaling and with the window zoom.
