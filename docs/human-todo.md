# Human to-do

Things only the owner can do. Claude adds items, and the owner ticks them off.

## Open
- [ ] v0.3 Steam login: smoke test H (both from Steam and from a desktop shortcut), including the overlay check with a real launch.
- [ ] v0.3 login status: smoke test E (the new `(not logged in)` item).
- [ ] v0.3 colour mode: smoke test C (the new colour mode item), again after the dark-mode fixes.
- [ ] v0.3 hidden tokens: smoke test D (the new token item).
- [ ] v0.3 small fixes: smoke test D (in-place countdown, and a real launch with auto-close that waits for the game via `/autoquit waitForExit`).
- [ ] v0.3 wrap-up: smoke test A–G, and check that a `gui_*.json` set saved by v0.3 still loads in v0.2.
- [ ] For each CMDR alias: run min-ed-launcher once manually with `/frontier <alias>` and log in. From v0.2 on, the GUI won't do this.

## Done
- [x] v0.2 checkpoint 3: quick test after the review fixes, accepted for merge (owner, 2026-12-08). The full A–G pass was not run.
- [x] v0.2 checkpoint 2 (step 11): quick test of launch, cancel and restart, all fine (owner, 2026-12-08).
- [x] v0.2 checkpoint 1 (steps 7+8, Debug build, Dry run): smoke B and E pass, dry-run launch streams output (owner, 2026-12-08).
- [x] Step 5: smoke test of the basic CMDR/profile features with the new store: works (owner, 2026-12-08).
- [x] .NET 10 Desktop Runtime: already installed (10.0.15), checked 2026-12-07.
