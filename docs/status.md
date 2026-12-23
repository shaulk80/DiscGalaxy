# DiscGalaxy: status

Updated: 2026-12-23. Keep this file under 3 KB; history belongs in git, pull requests and Releases.

## Now

Stage 0, the combat POC, is closed on 2026-12-07 (decision 0016): M0 to M4, plan text in `docs/history/plan-M0.md` to `plan-M4.md`, hand tests in `docs/manual/`.

- M0 (skeleton, `v0.0.1`), M1 (screen flow, 0003), M2 (flight, 0004 to 0006), M3 (weapons, shield, pause, 0007 to 0009) closed 2026-12-02 to 12-05.
- M4 (enemies) closed 2026-12-07, PRs #23 to #29: dash (0010), enemy and fight data (0011), pirates (0012), gunship (0013), raider (0014, 0015).

`build.ps1` runs the headless UI checks in `game/checks/`, checks the exe's file properties and writes the notices (`game/tools/`). The version is in `Directory.Build.props` and `game/project.godot`; the build fails when they differ. Godot 4.7.2 and `net10.0` are pinned (0002); a Godot hang at exit is met with timeouts and retries (issue #2).

## Next

- **Now: M11** (Choir and Skarn), planned 2026-12-23. Task 1 (fight tabs, 0055) done; task 2 (Choir minelayer, 0056) done, hand test ok (`docs/manual/M11.md`); next: task 3.
- Stage 1, the combat sandbox, is M5 to M14 in `docs/plan.md` (decision 0016).
- M5 (art direction) closed 2026-12-08, PRs #33 to #40: sprites at 2x (decision 0017), art pipeline (`docs/art-pipeline.md`).
- M6 (feel and sound) closed 2026-12-12, PRs #41 to #55: no screen shake or hit-stop (0018). Sounds and music are model-made (`docs/sound-pipeline.md`), picked by the owner by ear (0019); volumes saved in `%APPDATA%\DiscGalaxy\settings.json` (0020).
- M7 (session loop) closed 2026-12-13, PRs #57 to #68: fights by group with a preview, result screen with damage by source, pickups (0021), exit portal (0022), mixed and random fights (0023, 0024), enemy behaviors (0025 to 0028).
- M8 (hulls and weapons) closed 2026-12-18, PRs #70 to #85: `hulls.json` with slots and pods, heavy and fast hulls (0029 to 0032); signatures on F (0033 to 0035); cannon, missile and beam variants, mines (0036 to 0038); loadout screen (0039); siege cannon (0040).
- M9 (behavior parts, difficulty) closed 2026-12-20, PRs #86 to #93: enemies as named phases (0041), Easy, Normal and Hard (0042), reactions to missiles and the shield (0043, 0044). Shield fix (0045), PR #95.
- M10 (second ships) closed 2026-12-23, PRs #96, #99 to #105: mortar (0046), rocket boat (0047), menders (0048), art settings and F9 (0049), a file per enemy (0050), looks and sounds (0051), mixes (0052), custom fight (0053, 0054).
- Balance for M14: the heavy hull's siege cannon is too strong.
- Bugs: leaks at exit #51, flaky fled step #74.
- Backlog: drift toggle #7, camera lead #12, zoom levels #32, hull bars by ships #44 (stage 1 settings), random arena music #54, rocket boat boss (0047), hide arena hint #60, first pirate pass #88 (M13), blast cover #16, saved loadout #19, fixed mounts #84.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.
