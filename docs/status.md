# DiscGalaxy: status

Updated: 2026-12-07. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

Stage 0, the combat POC, is closed on 2026-12-07 (decision 0016): M0 to M4, plan text in `docs/history/plan-M0.md` to `plan-M4.md`, hand tests in `docs/manual/`.

- M0 (walking skeleton, `v0.0.1` pre-release) and M1 (screen flow, north-up line-art view, decision 0003) closed 2026-12-02 and 2026-12-03.
- M2 (flight) closed 2026-12-03: `ShipMotion` with side grip (decisions 0004, 0005), energy bar, afterburner, a walled arena with asteroids (0006).
- M3 (weapons, shields, pause) closed 2026-12-05: autocannon, beam, blast missile, combined fire, loadout picker (0007); hull, shield, practice turret (0008); tactical pause (0009).
- M4 (enemies) closed 2026-12-07, PRs #23 to #29: dash (0010), enemy and fight data (0011), pirate swarm (0012), Brakk gunship (0013), Rustborn raider (0014) with a discharge strike (0015). The owner's playtest passed.

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

## Next

- Stage 1, the combat sandbox, is M5 to M14 in `docs/plan.md` (decision 0016): art spike, feel and sound, session loop, three hulls, behavior parts, enemy roster for five factions, arenas, difficulty levels, playtest.
- M5 (art direction), seven tasks in `docs/plan.md`. Tasks 1 and 2 (PRs #33, #34): a spike flew line art, rich line art (code) and rendered sprites (local ComfyUI, bake tool `game/tools/SpriteBake`, steps in `game/art/spike/source/README.md`) at hull sizes 1x, 1.5x and 2x; hand tests passed.
- M5 tasks 3 and 4a (PRs #35, #36): decision 0017, rendered sprites at 2x hull size (models all Apache 2.0); what has no sprite yet stays rich line art. The 2x size is in the data, with pirate spacing, strike radius and drones retuned. Hand tests passed.
- M5 task 4b (2026-12-07): the player's ship has swept wings with a gun pod each, an engine and side thrusters, as points in `ship.json` ("mounts") marked on the blockout; the flames leave from them. The owner picked candidate A of three. Hand test passed.
- Next: M5 task 5, the pipeline (workflows, steps in `docs/art-pipeline.md`, a sprite-versus-hull check).
- Backlog: drift toggle #7, camera lead #12, zoom levels #32 (stage 1 settings); later: blast cover #16, turret hardpoints #18, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
