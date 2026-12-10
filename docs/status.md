# DiscGalaxy: status

Updated: 2026-12-10. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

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
- M6 (feel and sound), seven tasks in `docs/plan.md`. Done: tasks 1, 2, 4, 5a (PRs #42, #43, #46, #48); task 3 hit-stop dropped (decision 0018). All 11 sounds in `game/sounds/` are "too arcade" placeholders (decision 0019).
- Next: the model sound spike before task 5b (plan task 5). Owner's blind test (`docs/manual/M6.md`, decision 0019): Stable Audio 3 Small-SFX first, LTX-2.5 audio-only second. Start from the owner's research outside the repo, `Info\audio-research` in the ComfyUI install: workflows, prompts (`effects.json`), best clips (`listening\clips`). To do: workflows and prompts into the repo; candidates for all 11 ids; new `shield` prompts; seamless `beam` and `afterburner` loops, afterburner louder; check LTX's 16 kHz line; keep file metadata; About says AI generated; before an LTX-2.5 sound is committed, record its file source and its Gemma 4 encoder's licence. LTX audio-only needs the owner's local node `LtxAudioOnlyLocal`.
- Backlog: drift toggle #7, camera lead #12, zoom levels #32, hull bars by the ships #44 (stage 1 settings); later: blast cover #16, turret hardpoints #18, saved loadout #19.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
