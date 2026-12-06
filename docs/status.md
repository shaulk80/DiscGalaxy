# DiscGalaxy: status

Updated: 2026-12-06. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 is closed: PR #1, `v0.0.1` pre-release on 2026-12-02 (`docs/history/plan-M0.md`).

M1 is closed on 2026-12-03: PRs #3 (screen flow), #4 (camera and style), #5 (product basics); all owner hand tests pass (`docs/manual/M1.md`, plan text in `docs/history/plan-M1.md`). The arena flies with W, A, D; the view is north up with mouse lead and line art (decision 0003); F2, F3, F4 still switch camera, style and trails until M2 closes. The exe has its icon and file properties; the zip holds `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`.

`build.ps1` runs headless UI checks (`game/checks/`: shell flow, arena view, flight, gunnery, shield, pause), checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

M2 (flight) is closed on 2026-12-03: PRs #8, #9, #10, #11, #13; all owner hand tests pass (`docs/manual/M2.md`, plan text in `docs/history/plan-M2.md`). Core `ShipMotion` (brake, strafe, side-grip flight assist, decisions 0004 and 0005), the shared `EnergyBar` with the Shift afterburner, a round arena with a bouncing wall and 15 asteroids (decision 0006), the hull as the drawn outline (`hull` in `ship.json`). F2 to F5 are gone; line art and the north-up lead camera are fixed (decision 0003); plain north up waits for a settings screen (#12).

M3 (weapons, shields, pause) is closed on 2026-12-05: PRs #14, #15, #17, #20, #21, #22; all owner hand tests pass, no tuning changes (`docs/manual/M3.md`, plan text in `docs/history/plan-M3.md`). Autocannon, beam, blast missile, 1/2 and Alt combined fire, loadout picker (decision 0007); hull, right-button shield, a practice turret, Won or Lost by itself (0008); Space tactical pause with target marks, T for targets out of view (0009). Practice drones stand in for enemies.

## Next

- M4 (enemies) started 2026-12-05: tasks and the owner's answers in `docs/plan.md`.
- Task 1, the dash (#6), done 2026-12-06, PR #23: double tap of W, Q or E (decision 0010); hand tests pass (`docs/manual/M4.md`).
- Task 2, enemy ships and the fight list, built 2026-12-06 in PR #24 and the `m4-enemy-ship` pull request on top of it: shared target rules (`ITarget`), `enemies.json` and `fights.json` (decision 0011), a Fight row on the loadout screen, a pirate fighter that chases and fires signaled bursts; `EnemyCheck` in `build.ps1`. Owner hand tests pass, no tuning changes (`docs/manual/M4.md`). Next: task 3, the pirate swarm.
- Backlog: drift toggle #7, camera lead #12 (M6); later: blast cover #16, turret hardpoints #18, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
