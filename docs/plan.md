# DiscGalaxy: plan

Scope: brief stage 1 only (combat sandbox). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## M0 Walking skeleton

Goal: build, test, package and smoke-test a trivial Godot game in CI on Windows, and prove the release path. Done 2026-12-02, PR #1, `v0.0.1` pre-release. Full text: `docs/history/plan-M0.md`.

## M1 Clickable skeleton and product basics

Goal: the owner clicks through the whole game shell before features are built, and the product basics (icon, file properties, About, version, README) are in place. Done 2026-12-03, PRs #3, #4, #5. Full text: `docs/history/plan-M1.md`.

## M2 Flight

Goal: flying and dodging are fun with no weapons (brief pillar 1). Done 2026-12-03, PRs #8, #9, #10, #11, #13. Full text: `docs/history/plan-M2.md`.

## M3 Weapons, shields and pause (current)

Goal: the three weapons, mouse-aimed turrets, combined fire, shields and tactical pause behave as the brief's stage 1 section says.

DoD: autocannon, beam, blast missile; keys 1-2 select, Alt combines, combined fire costs extra energy; shields raised while the right button is held; tactical pause shows enemies and allows changing the active weapons only; Core rules covered by tests.

Ground rules for all tasks: Core owns the combat state (projectiles, targets, hull, hits) and steps it with the flight; Godot reads input and draws. Weapon values live in `game/data/weapons.json`, the two slots and hull in `ship.json`, practice targets in `arena.json`. Shots are checked as swept segments so fast rounds do not pass through thin hulls. Asteroids block shots, beams and missiles (they are cover). Enemies come in M4, so M3 fights practice targets: drifting drones with hull points, and one turret that shoots back.

Tasks (one pull request each):
1. Autocannon and practice targets: weapon data format (decision 0007: weapon kinds, per-weapon reload and energy cost); Core weapon slot with its own reload; mouse-aimed turret drawn on the ship; left button fires; rounds fly at a fixed speed plus the ship's velocity, live for a set range, hit drones and asteroids; drones (some still, some drifting, so leading matters) lose hull points and break up; hit flash; slots from `ship.json` (two autocannons until task 4). Core tests; a headless check fires at a drone and sees the hit. Owner hand test: `docs/manual/M3.md`.
2. Beam: hits instantly along a short ray while the button is held, damage and energy per second, stopped by the first asteroid or drone; Core ray against circles (hull polygons wait for the first target with a polygon hull, M4); beam drawn to its end point; tests.
3. Blast missile: on fire it locks the drone nearest the cursor, turns toward it at a limited rate (a nimble target can dodge), explodes on contact or at the end of its life and damages everything in its radius; slow reload; no lock means it flies straight; tests.
4. Selection and combined fire: 1 and 2 select one slot, Alt+1 and Alt+2 add or remove a slot from the active set (the last one stays); the set stays until changed; firing two weapons costs their energy times a combine factor from data (start 1.5); with too little energy nothing fires; HUD shows both slots, the active set and each reload; the loadout screen picks the two slots from the three weapons, duplicates allowed. Tests; headless check for the keys.
5. Hull and shields: player hull points (`ship.json`); a practice turret with a visible wind-up shoots at the player; right button held raises the shield: energy per second while held plus energy per absorbed damage, no protection when the bar is empty; firing while shielded is allowed; hull at zero ends the fight as Lost, all drones broken ends it as Won (F7, F8 go). Tests; HUD hull bar.
6. Tactical pause and playtest: Space toggles the pause; the world stops; an overlay marks each target with its hull condition and lists the slots; only 1, 2, Alt+1, Alt+2 work while paused. Headless check. The owner plays; tuning changes and answers recorded in `docs/manual/M3.md`; M3 closed.

Owner answers (2026-12-04):
- The blast missile does not hurt the player's own ship.
- With too little energy for combined fire, nothing fires, so the burst stays a decision.
- Practice drones stay after M4: a training fight for new players (M5).

## M4 Enemies

Goal: the three enemy types, each met alone.

DoD: pirate swarm, Brakk renegade gunship, Rustborn raider with signaled attacks; each beatable in at least two ways; behavior values in data files.

## M5 Session loop

Goal: the full sandbox session: pick a loadout, preview enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, a training fight against the M3 practice drones, single-enemy fights then mixed fights then a random mode; loss screen that shows what hurt the player.

## M6 Playtest and tuning

Goal: meet the brief's "Done when" list for stage 1.

DoD: the five stage-1 criteria in `docs/brief.md` are answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.
