# DiscGalaxy: status

Updated: 2026-12-04. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 is closed: PR #1, `v0.0.1` pre-release on 2026-12-02 (`docs/history/plan-M0.md`).

M1 is closed on 2026-12-03: PRs #3 (screen flow), #4 (camera and style), #5 (product basics); all owner hand tests pass (`docs/manual/M1.md`, plan text in `docs/history/plan-M1.md`). The game has a main menu (Start, About, Quit), loadout, arena and result placeholders; F7, F8 and Esc end a fight until combat exists. The arena flies with W, A, D; the view is north up with mouse lead and line art (decision 0003), with dust as the speed cue; F2, F3, F4 still switch camera, style and trails until M2 closes. The exe has its icon and file properties; the zip holds `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`.

`build.ps1` runs headless UI checks (`game/checks/`: shell flow, arena view, flight, gunnery), checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

M2 (flight) is closed on 2026-12-03: PRs #8, #9, #10, #11, #13; all owner hand tests pass (`docs/manual/M2.md`, plan text in `docs/history/plan-M2.md`). Core `ShipMotion` (brake, strafe, side-grip flight assist, decisions 0004 and 0005), the shared `EnergyBar` with the Shift afterburner, a round arena with a bouncing wall and 15 asteroids (decision 0006), the hull as the drawn outline (`hull` in `ship.json`). F2 to F5 are gone; line art and the north-up lead camera are fixed (decision 0003); plain north up waits for a settings screen (#12).

## Next

- M3 (weapons, shields, pause) started on 2026-12-04: six tasks in `docs/plan.md`, practice targets stand in for enemies. Owner answers in the plan; practice drones stay as a training fight (M5).
- Task 1 (PR #14): mouse-aimed autocannon and six practice drones; Core `Fight` steps ship, slots, drones and rounds (swept hits); weapon format in decision 0007; ship and drones bump (decision 0006).
- Task 2 (PR #15): beam (range 450, 40 damage and 30 energy per second); Core `BeamStrike` stops the ray at the first drone, asteroid or wall (`ShotImpacts`, shared with rounds); an empty bar locks it out until release.
- Task 3 (branch `m3-missile`): blast missile (decision 0007): locks the drone nearest the mouse, homes at a limited turn rate, 20 damage to every drone within 70 px; Core `MissileFlight`, `MissileLock`; lock marks drawn. Slots: missile, autocannon until task 4; a group of three drones added. Owner hand tests passed (`docs/manual/M3.md`). Next: task 4.
- Backlog: dash for energy #6 (M4), drift toggle #7 and camera lead setting #12 (M6).

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
