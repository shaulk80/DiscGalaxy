# DiscGalaxy: plan, M3 (closed)

Moved from `docs/plan.md` when M3 closed on 2026-12-05.

## M3 Weapons, shields and pause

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

Outcome:
- Tasks 1 to 6: PRs #14 (autocannon, drones, ship-drone bump), #15 (beam), #17 (blast missile), #20 (selection, combined fire, loadout picker), #21 (hull, shield, practice turret, fight end), #22 (tactical pause). Decisions 0007, 0008, 0009.
- Playtest: weapon, shield and turret values kept as they were; no tuning changes. Follow-ups from the owner's hand tests: ship and drones collide (task 1), larger impact flares and rounds stopping at the shield ring (task 5), darts, targets out of view on T and no hints in the pause (task 6).
- Later ideas recorded as issues: blast cover #16, turret hardpoints #18, saved loadout #19.
- All owner hand tests pass (`docs/manual/M3.md`).
