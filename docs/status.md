# DiscGalaxy: status

Updated: 2026-12-03. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 is closed: PR #1, `v0.0.1` pre-release on 2026-12-02 (`docs/history/plan-M0.md`).

M1 is closed on 2026-12-03: PRs #3 (screen flow), #4 (camera and style), #5 (product basics); all owner hand tests pass (`docs/manual/M1.md`, plan text in `docs/history/plan-M1.md`). The game has a main menu (Start, About, Quit), loadout, arena and result placeholders; F7, F8 and Esc end a fight until combat exists. The arena flies with W, A, D; the view is north up with mouse lead and line art (decision 0003), with dust as the speed cue; F2, F3, F4 still switch camera, style and trails until M2 closes. The exe has its icon and file properties; the zip holds `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`.

`build.ps1` runs two headless UI checks (`game/checks/`), checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

M2 (flight) is closed on 2026-12-03: PRs #8, #9, #10, #11, #13; all owner hand tests pass (`docs/manual/M2.md`, plan text in `docs/history/plan-M2.md`). Task 1 (PR #8): brake, strafe, flight assist and drift in Core `ShipMotion`, values in `game/data/ship.json` (decision 0004), side grip picked (decision 0005). Task 2 (PR #9): shared `EnergyBar` and Shift afterburner, HUD energy bar; owner hand test passed.

Task 3 (PR #10): a round arena with a wall at its edge (decision 0006: no damage, the ship bounces back) and 15 asteroids that bounce it the same way. Layout in `game/data/arena.json` (Core `ArenaLayout`), rules in Core `ArenaCollisions`; `bounce` 0.2. Owner hand test passed.

Task 4 playtest (2026-12-03): flight ok, no tuning changes. A gap between the ship's side and a rock led to PR #11: the hull is the drawn outline, the `hull` corners in `ship.json` (Core `Polygon`), drawn and collided alike.

Task 4 (PR #13): F2 to F5 removed. Line art and the north-up lead camera are fixed; flat shapes, pixel art, the ship-up camera and dust trails deleted; plain north up kept for a settings screen (#12). The lead follows mouse motion events; `ArenaViewCheck` checks it. Owner hand test passed.

## Next

- M3 (weapons, shields, pause) started on 2026-12-04: six tasks in `docs/plan.md`, practice targets stand in for enemies. Next: task 1, autocannon and practice targets (branch `m3-autocannon`). Owner answers in the plan; practice drones stay as a training fight (M5).
- Backlog: dash for energy #6 (M4), drift toggle #7 and camera lead setting #12 (M6).

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
