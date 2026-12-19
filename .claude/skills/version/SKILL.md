---
name: version
description: Lifecycle for a version of ed-min-launcher-gui (design, start, build, done checklist, review, finish). Use when planning a new version, starting or continuing work on docs/plan.md, wrapping up a version, or when the owner says "design", "start", "build", "wrap up" or "finish" about a version.
---

# Version workflow

Versions are `v0.<n>` (v0.1 = the original prototype). Only one version is in progress at a time, and `docs/plan.md` describes it.

## 1. Design (no code)

1. Pull candidates from `docs/backlog.md` and `docs/known-bugs.md`. Read `docs/gotchas.md` and the area docs the version touches.
2. Ask the owner every open decision (AskUserQuestion, with a recommended option first). Don't decide product questions alone.
3. Record each answer in `docs/decisions/v<version>.md` as `## YYYY-MM-DD: <title>` with the decision and a one-line why.
4. Write `docs/plan.md` so a fresh session can build from it with no other context:
   - **Scope / Non-scope**
   - **For the builder**: traps, things to verify first, invariants at risk
   - **Spec**: exact behaviour, file names, data shapes
   - **Steps**: numbered, one commit each, each small enough to review alone
   - **Done when**: observable outcomes, including which `docs/smoke-test.md` items apply
5. Move the chosen items out of `docs/backlog.md`. The design is finished when the owner approves the plan.

## 2. Start

1. `git switch main`, then `git switch -c v<version>-<slug>`.
2. First commit, `v<version>: set version`: bump the version in the csproj (`<Version>`, or `Properties/AssemblyInfo.cs` before the SDK migration) and the heading of `docs/plan.md`.
3. Open `docs/devlog/v<version>.md` if it doesn't exist.

## 3. Build

- Do the steps in order. When a step lands, strike it through in `docs/plan.md` (`~~3. ...~~`) in the same commit.
- Push the branch to `origin` after every commit (owner, 2026-12-19), so CI runs on each step.
- Stop and ask on anything unclear, contradictory or bigger than planned. Record the answer in the decisions file.
- Per session, add `## YYYY-MM-DD` at the bottom of `docs/devlog/v<version>.md` with **Done / Open / Next**.
- New traps go into `docs/gotchas.md`. Bugs found but not fixed go into `docs/known-bugs.md`.
- **Keep a test build in `dist` (owner, 2026-12-18):** after every commit that changes the app (a step, review fixes, owner changes), run `build-release.ps1 -Rc` from a clean tree. It builds `dist\<version>-rc<n>\` with the next free n and the rc in the exe's version. Tell the owner the folder. If the exe is open and the build fails, ask the owner to close it.

## 4. Done checklist

**Each commit:**
- [ ] `dotnet build ed-min-launcher-gui.sln -c Release` passes with **0 warnings** (nullable included)
- [ ] `dotnet format ed-min-launcher-gui.sln --verify-no-changes` is clean
- [ ] `dotnet test ed-min-launcher-gui.sln` passes. New or changed logic without UI gets unit tests (temp folders and injected paths only, never real machine state). UI, process or real-install behaviour gets an added or adjusted item in `docs/smoke-test.md`.
- [ ] Affected docs updated (`data.md`, `launcher.md`, `architecture.md`, plan strike-through)
- [ ] `git status` shows only intended files

**Version wrap-up, in addition:**
- [ ] Every step in `docs/plan.md` is struck through
- [ ] The relevant `docs/smoke-test.md` items are listed in `docs/private/human-todo.md`, and the owner reports them passing (Claude can't click through the GUI)
- [ ] Devlog entry written
- [ ] New traps are in `docs/gotchas.md`, and fixed bugs are removed from `docs/known-bugs.md`
- [ ] A `docs/changelog.md` entry replaces the plan section, and `docs/plan.md` is reset to "no version in progress"

## 5. Review (separate)

Review is not part of building. When the build is done, tell the owner it's ready for review. The owner reviews on their own. When asked, Claude runs `/code-review` on the branch in a fresh pass. The owner answers every finding (fix / won't fix / later → backlog) before the merge.

## 6. Finish (only when the owner asks)

1. `git switch main`, then `git merge --no-ff v<version>-<slug>`.
2. `git tag v<version>`. Push the branch, main and the tag to `origin`, then main and the tag to `public` (the whole version is merged, so no need to ask; `CLAUDE.md`, Commits).
3. Tell the owner what a release needs: the `dotnet publish` command from `CLAUDE.md`, where the exe ends up, and any runtime or login steps from `docs/private/human-todo.md`.
