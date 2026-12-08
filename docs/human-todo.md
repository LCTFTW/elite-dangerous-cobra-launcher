# Human to-do

Things only the owner can do. Claude adds items, and the owner ticks them off.

## Open
- [ ] v0.4 smoke test K (graphics sets), the new layout item at the end of J, and the profile order item in B (▲/▼). Back up `Options\Graphics` by hand first.
- [ ] v0.4 smoke tests: C (log file item) and I (release exes, after running `build-release.ps1`). The needs-dotnet10 exe without the runtime is optional (needs a PC or VM without it).
- [ ] v0.4 smoke test H, the new "Steam account" item.
- [ ] For each CMDR alias: run min-ed-launcher once manually with `/frontier <alias>` and log in. From v0.2 on, the GUI won't do this.

## Done
- [x] v0.4 smoke test J (bindings sets), including saving through the link (owner, 2026-12-08: "it seems to work pretty decent").
- [x] v0.3 smoke tests (Steam login from Steam and a shortcut, login status, colour mode, hidden tokens, in-place countdown, auto-close waiting for the game, extra arguments): owner tested during development and accepted for wrap-up (owner, 2026-12-08: "I tested enough"). Not confirmed one by one: the full A–G pass, the overlay `tasklist` check, and loading v0.3 files in v0.2.
- [x] v0.2 checkpoint 3: quick test after the review fixes, accepted for merge (owner, 2026-12-08). The full A–G pass was not run.
- [x] v0.2 checkpoint 2 (step 11): quick test of launch, cancel and restart, all fine (owner, 2026-12-08).
- [x] v0.2 checkpoint 1 (steps 7+8, Debug build, Dry run): smoke B and E pass, dry-run launch streams output (owner, 2026-12-08).
- [x] Step 5: smoke test of the basic CMDR/profile features with the new store: works (owner, 2026-12-08).
- [x] .NET 10 Desktop Runtime: already installed (10.0.15), checked 2026-12-07.
