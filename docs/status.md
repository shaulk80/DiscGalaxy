# DiscGalaxy: status

Updated: 2026-12-17. Keep this file under 3 KB; history belongs in git, pull requests and Releases.

## Now

Stage 0, the combat POC, is closed on 2026-12-07 (decision 0016): M0 to M4, plan text in `docs/history/plan-M0.md` to `plan-M4.md`, hand tests in `docs/manual/`.

- M0 (skeleton, `v0.0.1`), M1 (screen flow, 0003), M2 (flight, 0004 to 0006), M3 (weapons, shield, pause, 0007 to 0009) closed 2026-12-02 to 12-05.
- M4 (enemies) closed 2026-12-07, PRs #23 to #29: dash (0010), enemy and fight data (0011), pirates (0012), gunship (0013), raider (0014, 0015).

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

## Next

- Stage 1, the combat sandbox, is M5 to M14 in `docs/plan.md` (decision 0016).
- M5 (art direction) closed 2026-12-08, PRs #33 to #40: sprites at 2x (decision 0017), art pipeline (`docs/art-pipeline.md`).
- M6 (feel and sound) closed 2026-12-12, PRs #41 to #55: effects, explosions, hit feedback; no screen shake or hit-stop (0018). Sounds and music are model-made (`docs/sound-pipeline.md`), picked by the owner by ear (0019); volumes saved in `%APPDATA%\DiscGalaxy\settings.json` (0020).
- M7 (session loop) closed 2026-12-13, PRs #57 to #68: fights by group with a preview, result screen with damage by source, pickups (0021), exit portal (0022), mixed and random fights (0023, 0024), enemy behaviors from the owner's playtest (0025 to 0028).
- M7 hand test: war party 1:30, won 70%; single enemies 25 to 30 s; balance for M13, M14.
- M8 (hulls and weapons), 12 tasks in `docs/plan.md`; hand tests in `docs/manual/M8.md`.
- M8 tasks 1 to 3 (0029 to 0031): `hulls.json`, slots; shots leave pods (#18); heavy hull, siege cannon.
- M8 task 4 (0032): fast hull, fragile, cheap shield, scatter gun; no heavy weapons.
- M8 tasks 5 to 7 (0033 to 0035): signatures on F: Overcharge (Balanced), Ram (Heavy), Reflect (Fast).
- M8 task 8 (0036): rapid, heavy autocannons; swarm missile, 4 in a fan, each its own lock; sound per weapon in data.
- Lag at blasts fixed: one draw call each (`TriangleBatch`), #47 gone; `BurstLoadCheck` by hand in a window.
- M8 task 9 (0037): wide beam, an 80 px strip that hits every target in it; pulse beam, a 900 px hitscan pulse every 1 s; a loop per held beam.
- M8 task 10 (0038): mine layer, a fourth weapon kind; mines laid at the pod arm in 1 s, blow on a target within 55 px or after 12 s; 4 out per slot; never hurt the ship.
- Next: M8 task 11, loadout screen.
- Bugs: check leaks at exit #51, flaky fled step #74.
- Backlog: drift toggle #7, camera lead #12, zoom levels #32, hull bars by ships #44 (stage 1 settings), random arena music #54, hide arena hint #60; later: blast cover #16, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
