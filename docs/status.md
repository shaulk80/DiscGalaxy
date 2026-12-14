# DiscGalaxy: status

Updated: 2026-12-14. Keep this file under 3 KB; history belongs in git, pull requests and Releases.

## Now

Stage 0, the combat POC, is closed on 2026-12-07 (decision 0016): M0 to M4, plan text in `docs/history/plan-M0.md` to `plan-M4.md`, hand tests in `docs/manual/`.

- M0 (walking skeleton, `v0.0.1`), M1 (screen flow, decision 0003), M2 (flight, 0004 to 0006) and M3 (weapons, shield, pause, 0007 to 0009) closed 2026-12-02 to 2026-12-05.
- M4 (enemies) closed 2026-12-07, PRs #23 to #29: dash (0010), enemy and fight data (0011), pirate swarm (0012), Brakk gunship (0013), Rustborn raider (0014) with a discharge strike (0015). The owner's playtest passed.

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

## Next

- Stage 1, the combat sandbox, is M5 to M14 in `docs/plan.md` (decision 0016): art spike, feel and sound, session loop, three hulls, behavior parts, enemy roster for five factions, arenas, difficulty levels, playtest.
- M5 (art direction) closed 2026-12-08, PRs #33 to #40: sprites at 2x (decision 0017), art pipeline (`docs/art-pipeline.md`).
- M6 (feel and sound) closed 2026-12-12, PRs #41 to #55: effects, explosions, hit feedback; no screen shake or hit-stop (0018). Sounds and music are model-made (`docs/sound-pipeline.md`), picked by the owner by ear (0019); volumes saved in `%APPDATA%\DiscGalaxy\settings.json` (0020).
- M7 (session loop) closed 2026-12-13, PRs #57 to #68: fights by group with a preview, result screen with damage by source, pickups (0021), exit portal (0022), mixed and random fights (0023, 0024), enemy behaviors from the owner's playtest (0025 to 0028). New sounds: Stable Audio first, LTX only on request.
- M7 task 10 hand test: fights feel natural; war party is the longest at about 1:30, won about 70 % of the time; single-enemy fights take 25 to 30 s. No values changed; length and balance left for M13 and M14.
- M8 (hulls and weapons), 12 tasks in `docs/plan.md`; signatures Overcharge, Ram and Reflect (owner, 2026-12-13).
- M8 task 1 (0029): `hulls.json` replaces `ship.json`; slots have mount, pod and weapon; weapons list the mounts they fit; hull picker only with several hulls. Hand test: `docs/manual/M8.md`.
- Next: M8 task 2, hardpoints (#18).
- Bugs: embers triangulation log #47, check leaks at exit #51.
- Backlog: drift toggle #7, camera lead #12, zoom levels #32, hull bars by the ships #44 (stage 1 settings), random arena music #54, hide the arena hint #60; later: blast cover #16, saved loadout #19. Turret hardpoints #18 is M8 task 2.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
