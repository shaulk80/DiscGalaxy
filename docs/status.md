# DiscGalaxy: status

Updated: 2026-12-07. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 is closed: PR #1, `v0.0.1` pre-release on 2026-12-02 (`docs/history/plan-M0.md`).

M1 is closed on 2026-12-03: PRs #3, #4, #5 (`docs/manual/M1.md`, `docs/history/plan-M1.md`): screen flow, north-up line-art view (decision 0003), icon, file properties, license files in the zip.

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

M2 (flight) is closed on 2026-12-03: PRs #8, #9, #10, #11, #13 (`docs/manual/M2.md`, `docs/history/plan-M2.md`): `ShipMotion` with side grip (decisions 0004, 0005), the shared energy bar and afterburner, a walled arena with 15 asteroids (0006).

M3 (weapons, shields, pause) is closed on 2026-12-05: PRs #14, #15, #17, #20, #21, #22; all owner hand tests pass, no tuning changes (`docs/manual/M3.md`, plan text in `docs/history/plan-M3.md`). Autocannon, beam, blast missile, 1/2 and Alt combined fire, loadout picker (decision 0007); hull, right-button shield, a practice turret, Won or Lost by itself (0008); Space tactical pause with target marks, T for targets out of view (0009). Practice drones stand in for enemies.

## Next

- M4 (enemies) started 2026-12-05: tasks and the owner's answers in `docs/plan.md`.
- Task 1, the dash (#6), done 2026-12-06, PR #23: double tap of W, Q or E (decision 0010); hand tests pass.
- Task 2, enemy ships and the fight list, done 2026-12-06, PRs #24, #25: shared target rules (`ITarget`), `enemies.json`, `fights.json` and a Fight row (decision 0011); hand tests pass.
- Task 3, the pirate swarm, done 2026-12-06, PR #26: five fighters attack in passes from spread bearings and regroup behind the ship (decision 0012); hand tests pass.
- Task 4, the Brakk gunship, done 2026-12-06, PR #27: hull-outline hits, a front shield arc, a slow turn and a heavy round after a 1.2 s wind-up (decision 0013); hand tests pass after a turn-rate change and two asteroid fixes.
- Task 5, the Rustborn raider, done 2026-12-06, PR #28: holds off, signals 1 s, rushes faster than the ship but slower than the afterburner, retreats; partial self-repair (decision 0014); `RaiderCheck` in the build; hand tests pass.
- Task 6, the playtest, started 2026-12-07: the raider's ram felt weak; it now strikes with a high-voltage discharge at 70 px, a white ring flashes, 20 damage (decision 0015); hand tests pass.
- Backlog: drift toggle #7, camera lead #12 (M6); later: blast cover #16, turret hardpoints #18, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
