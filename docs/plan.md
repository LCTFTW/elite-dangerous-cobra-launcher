# Plan: v0.13.2, review fixes

Branch `v0.13.2-review-fixes`. Fixes for the findings Claude recommended from an outside code review (2026-12-21), and the scaling bug from the owner's screenshot. Decisions: `docs/decisions/v0.13.2.md`.

## Scope
The steps below, each with tests where the logic can be tested without the real window.

## Non-scope
Findings judged low priority, by design or unconfirmed: the migration retry (needs two failures in a row), pipe pumps outliving min-ed-launcher, the companion stub adopting a browser, rc naming in `release.yml`, "Filter by button" taking all input (intended), refactors and test removals.

## Steps
1. ~~Version, plan, decisions.~~
2. ~~General tab at display scaling: the Steam launch option and Updates boxes sit under the box above them, scaled by its real width and height factors.~~
3. ~~Console: the trim really deletes (read-only box); the log file survives rotation by another window; quoted `ServerToken` values are both masked.~~
4. ~~Data: set versions with an unreadable `version.json` are never pruned; timestamps in the invariant culture; a wrong-typed `companionAppIds` doesn't lose the profiles.~~
5. ~~Processes: closing a protected companion app, a missing browser or Explorer, installing twice or during auto-launch, an empty min-ed-launcher executable setting; the install download tested.~~
6. ~~Release: tests in Release in CI and `build-release.ps1`, Velopack in `THIRD-PARTY-NOTICES.md`, the version test works past 0.x.~~
7. Docs: smoke AF, known bugs, gotchas, devlog.

## Done when
Build, format and tests pass in Debug and Release, and the owner has done smoke AF (`docs/smoke-test.md`) and the scaling pass in `docs/private/human-todo.md`.
