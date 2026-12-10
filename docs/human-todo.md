# Human to-do

Things only the owner can do. Claude adds items, and the owner ticks them off.

## Open
- [ ] v0.7 smoke test, extensive, after the merge (owner, 2026-12-10: "Need to do an extensive test later") (`docs/smoke-test.md`), the items marked (v0.7): new section N (secondary windows and the second-start warning); J/K with "Open game folder" left open in Explorer during a launch and its restore, plus the J layout item at 125% and 150% display scaling; M's column, button-row and Start/Kill items; L's dialog item and, if you have two monitors at different scaling, the saved-zoom item; B, G and M's save-error and close-during items; D (launch) and B (CMDRs and profiles) quickly again.
- [ ] Provide a launcher icon (for v0.8: replaces the Elite Dangerous emblem, also becomes the exe icon).
- [ ] Tell Claude which min-ed-launcher version you run (for v0.8: `CompatibleVersion`).
- [ ] For each CMDR alias: run min-ed-launcher once manually with `/frontier <alias>` and log in. From v0.2 on, the GUI won't do this.

## Done
- [x] Game-name GitHub account (LCTFTW) and the public repo set up; history rewritten and pushed (2026-12-10).
- [x] v0.6 smoke test M (companion apps), D and the J/K spot check: owner asked to merge (2026-12-09: "Merge, push, tag and build a local release"). The items were not reported one by one, nor was the `MainForm closing` trace for the unexplained exit.
- [x] v0.5 smoke test L (window zoom), retested after the splitter fix (owner, 2026-12-09: "Works. Merge and push"). The C/J/K spot check at other zooms was not mentioned separately.
- [x] v0.4 smoke tests K (graphics sets), J's layout item, B's profile order item, C (log file), I (release exes) and H's "Steam account" item (owner, 2026-12-09: "Test is good, wrap it up"). The optional check of the needs-dotnet10 exe on a PC without the runtime was not mentioned.
- [x] v0.4 smoke test J (bindings sets), including saving through the link (owner, 2026-12-08: "it seems to work pretty decent").
- [x] v0.3 smoke tests (Steam login from Steam and a shortcut, login status, colour mode, hidden tokens, in-place countdown, auto-close waiting for the game, extra arguments): owner tested during development and accepted for wrap-up (owner, 2026-12-08: "I tested enough"). Not confirmed one by one: the full A–G pass, the overlay `tasklist` check, and loading v0.3 files in v0.2.
- [x] v0.2 checkpoint 3: quick test after the review fixes, accepted for merge (owner, 2026-12-08). The full A–G pass was not run.
- [x] v0.2 checkpoint 2 (step 11): quick test of launch, cancel and restart, all fine (owner, 2026-12-08).
- [x] v0.2 checkpoint 1 (steps 7+8, Debug build, Dry run): smoke B and E pass, dry-run launch streams output (owner, 2026-12-08).
- [x] Step 5: smoke test of the basic CMDR/profile features with the new store: works (owner, 2026-12-08).
- [x] .NET 10 Desktop Runtime: already installed (10.0.15), checked 2026-12-07.
