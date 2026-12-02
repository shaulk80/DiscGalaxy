# DiscGalaxy: plan

Scope: brief stage 1 only (combat sandbox). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## M0 Walking skeleton (current)

Goal: build, test, package and smoke-test a trivial Godot game in CI on Windows, and prove the release path before there is anything to lose.

DoD:
- Godot .NET project in `game/` shows a window with a controllable placeholder ship; Core library and one xUnit test project exist; `DiscGalaxy.slnx` builds.
- `scripts/build.ps1` runs locally and in CI: restore, build with warnings as errors, test, Godot export, zip, `SHA256SUMS.txt`, smoke test of the extracted zip (starts headless, log file appears, exit code 0).
- NuGet license check against an allow list is part of `build.ps1` (the repo is public and redistributes).
- Godot version and the .NET target it needs are chosen and pinned (`global.json`, `GODOT_VERSION` in `ci.yml`); action majors in the workflows are checked.
- A pull request merged through the protected `main` (rulesets applied after the first green run).
- `v0.0.1` pre-release pushed through `release.yml`: dry run first, then the tag, then the draft reviewed by the owner.

## M1 Clickable skeleton and product basics

Goal: the owner clicks through the whole game shell before features are built: main menu, loadout screen, arena (empty), result screen, back to loadout.

DoD:
- Owner reviewed the flow and the camera/visual-style decision is recorded in `docs/decisions/`.
- Product basics: icon, product name and description shown in Windows file properties, privacy statement ("collects nothing, no network"), license shown in an About screen, version shown in the UI, README with the "not signed" warning and the SmartScreen text.

## M2 Flight

Goal: flying and dodging are fun with no weapons (brief pillar 1).

DoD: thrust, brake, turn, strafe, afterburner, flight assist and drift on the brief's keys; shared energy bar; asteroids and arena bounds; ship values come from data files (tuning data format decided here); owner playtest note recorded.

## M3 Weapons, shields and pause

Goal: the three weapons, mouse-aimed turrets, combined fire, shields and tactical pause behave as the brief's stage 1 section says.

DoD: autocannon, beam, blast missile; keys 1-2 select, Alt combines, combined fire costs extra energy; shields raised while the right button is held; tactical pause shows enemies and allows changing the active weapons only; Core rules covered by tests.

## M4 Enemies

Goal: the three enemy types, each met alone.

DoD: pirate swarm, Brakk renegade gunship, Rustborn raider with signaled attacks; each beatable in at least two ways; behavior values in data files.

## M5 Session loop

Goal: the full sandbox session: pick a loadout, preview enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, single-enemy fights then mixed fights then a random mode; loss screen that shows what hurt the player.

## M6 Playtest and tuning

Goal: meet the brief's "Done when" list for stage 1.

DoD: the five stage-1 criteria in `docs/brief.md` are answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.
