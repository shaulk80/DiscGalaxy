# DiscGalaxy: status

Updated: 2026-12-11. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

Stage 0, the combat POC, is closed on 2026-12-07 (decision 0016): M0 to M4, plan text in `docs/history/plan-M0.md` to `plan-M4.md`, hand tests in `docs/manual/`.

- M0 (walking skeleton, `v0.0.1` pre-release) and M1 (screen flow, north-up line-art view, decision 0003) closed 2026-12-02 and 2026-12-03.
- M2 (flight) closed 2026-12-03: `ShipMotion` with side grip (decisions 0004, 0005), energy bar, afterburner, a walled arena with asteroids (0006).
- M3 (weapons, shields, pause) closed 2026-12-05: autocannon, beam, blast missile, combined fire, loadout picker (0007); hull, shield, practice turret (0008); tactical pause (0009).
- M4 (enemies) closed 2026-12-07, PRs #23 to #29: dash (0010), enemy and fight data (0011), pirate swarm (0012), Brakk gunship (0013), Rustborn raider (0014) with a discharge strike (0015). The owner's playtest passed.

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (decision 0002); a Godot hang at exit is mitigated by timeouts and retries (issue #2).

## Next

- Stage 1, the combat sandbox, is M5 to M14 in `docs/plan.md` (decision 0016): art spike, feel and sound, session loop, three hulls, behavior parts, enemy roster for five factions, arenas, difficulty levels, playtest.
- M5 (art direction) closed 2026-12-08, PRs #33 to #40: sprites at 2x (decision 0017), the art pipeline (`docs/art-pipeline.md`), ships, arena and wrecks in style.
- M6 (feel and sound), seven tasks in `docs/plan.md`. Done: tasks 1, 2, 4, 5a, 5b (PRs #42, #43, #46, #48, #52); task 3 hit-stop dropped (decision 0018). The "too arcade" Kenney sounds are replaced by model-made ones (below).
- Sounds (2026-12-10 and 11): every sound is model-made in ComfyUI by the sound bake (`docs/sound-pipeline.md`) and picked by the owner by ear (decision 0019); task 5b added hits on shield and ship, the break-up and enemy signals (`FightSounds`). Hand tests passed.
- Task 6a (2026-12-11): a Settings screen off the main menu with Master, Effects and Music sliders, heard at once, saved in `%APPDATA%\DiscGalaxy\settings.json` (decision 0020); `ShellFlowCheck` covers it. Hand test passed.
- Next: task 6b (music: model licence, a menu and a fight track).
- Backlog: drift toggle #7, camera lead #12, zoom levels #32, hull bars by the ships #44 (stage 1 settings); later: blast cover #16, turret hardpoints #18, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
