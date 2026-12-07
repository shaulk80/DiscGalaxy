# DiscGalaxy: plan

Scope: brief stage 1 only (combat sandbox). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## M0 Walking skeleton

Goal: build, test, package and smoke-test a trivial Godot game in CI on Windows, and prove the release path. Done 2026-12-02, PR #1, `v0.0.1` pre-release. Full text: `docs/history/plan-M0.md`.

## M1 Clickable skeleton and product basics

Goal: the owner clicks through the whole game shell before features are built, and the product basics (icon, file properties, About, version, README) are in place. Done 2026-12-03, PRs #3, #4, #5. Full text: `docs/history/plan-M1.md`.

## M2 Flight

Goal: flying and dodging are fun with no weapons (brief pillar 1). Done 2026-12-03, PRs #8, #9, #10, #11, #13. Full text: `docs/history/plan-M2.md`.

## M3 Weapons, shields and pause

Goal: the three weapons, mouse-aimed turrets, combined fire, shields and tactical pause behave as the brief's stage 1 section says. Done 2026-12-05, PRs #14, #15, #17, #20, #21, #22. Full text: `docs/history/plan-M3.md`.

## M4 Enemies

Goal: the three enemy types, each met alone.

DoD: pirate swarm, Brakk renegade gunship, Rustborn raider with signaled attacks; each beatable in at least two ways; behavior values in data files.

Ground rules for all tasks: an enemy flies with the player's flight model (Core `ShipMotion`: inertia, turn rate, top speed from its own data), steered by its behavior, which gives the same `ShipInput` the keyboard gives the player; so enemies bounce off asteroids and the wall like the player, and the afterburner can catch them. Drones and enemies are both targets: rounds, beams, missile locks, blasts, bumps, pause marks and the fight's end use one set of target rules, not a copy (refactor in task 2). Enemy guns reuse the turret's rules (decision 0008): rounds stop at asteroids and the wall and are swept against the hull or the shield ring. Every enemy attack is signaled before it hits, so the shield or a dodge can be timed. Values live in `game/data/enemies.json` (one object per enemy type: flight, hull, gun, behavior timings) and `game/data/fights.json` (which enemies, how many, where they start); `arena.json` keeps the asteroids and the training drones. Pause marks show kind and condition only, no "how to beat it" text (decision 0009; the brief's "weaknesses" line is updated to match). Each task's hand test tries both ways to beat its enemy from the brief's table, with two loadouts; results go to `docs/manual/M4.md`. Mixed fights, enemy preview and the session sequence are M5.

Tasks (one pull request each):
1. Dash (#6): double-tap Q or E gives a short sideways burst paid from energy (double-tap W a forward one, added after the owner's hand test); energy cost, burst speed, length and cooldown in `ship.json`; it works while drifting and with side grip (grip pauses during the dash as it does while strafing, decision 0005); with too little energy nothing happens. Rules and tests in Core; added to the brief's controls and combat rules; a headless check for the double tap. First tried against the M3 practice turret's shot, then tuned again against each enemy in the tasks below.
2. Enemy ships and the fight list: shared target rules for drones and enemies; `enemies.json` and `fights.json` (decision 0011); Core enemy with motion, hull, a fixed forward gun and a behavior that turns its input into `ShipInput`; the loadout screen gets a fight list: Training (the M3 drones) and one fight per enemy as it arrives. First enemy: one pirate fighter that chases the ship, turns its nose onto a lead point and fires a short burst from its fixed forward gun when the ship is inside its cone and range; the nose glows briefly before a burst. Core tests; a headless check picks the pirate fight, sees the fighter move and fire, and sees a round break it.
3. Pirate swarm: five fighters (count in `fights.json`); each takes its own bearing around the ship and attacks in passes from it (run in, burst, break away past the ship, swing out, run in again), so attacks come from several sides; between passes they regroup loosely behind the ship, the moment a missile catches several. Light hulls: one blast breaks or nearly breaks those in its radius, the beam breaks one in about a second. They steer around asteroids and keep apart from each other. Tests: bearings spread, the pass cycle, avoidance.
4. Brakk renegade gunship: a large polygon hull, the first target that is not a circle (rounds, the beam ray, missile contact and bumps against the polygon); a frontal shield arc that stops rounds and beams from the front and takes no blast damage when the blast's center is in front of it; a slow turn rate, so circling it reaches the flanks; a heavy forward gun with a long visible wind-up (charge and aim line) that leads the ship and hits hard: shield or strafe out of the line. It keeps a middle distance. Tests: the arc, polygon hits, a blast behind it.
5. Rustborn raider: a cycle from data: hold off at a distance, signal (glow and a line toward the ship, about 1 s), rush in slightly faster than the ship's top speed but slower than the afterburner, ram (contact damage; the shield or a dodge beats it), retreat, repeat every few seconds; repairs start after some seconds without being hit and restore only part of the damage. It retreats within autocannon reach, so steady long-range fire keeps it from repairing. Tests: the cycle, repair start and cap, speeds against `ship.json`.
6. Playtest: the owner plays each enemy fight several times with at least two loadouts, the dash included; tuning changes and answers recorded in `docs/manual/M4.md`; M4 closed.

Owner answers (2026-12-05):
- Dash on a double tap of Q or E, no new key.
- Dash first (task 1), so it is tuned all through M4.
- The raider's strike is a ram. Changed in the playtest on 2026-12-07: a high-voltage discharge at point-blank range (decision 0015).
- Pirate fighters have fixed forward guns: the nose is the warning, and flanking matters.

## M5 Session loop

Goal: the full sandbox session: pick a loadout, preview enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, a training fight against the M3 practice drones, single-enemy fights then mixed fights then a random mode; loss screen that shows what hurt the player.

## M6 Playtest and tuning

Goal: meet the brief's "Done when" list for stage 1.

DoD: the five stage-1 criteria in `docs/brief.md` are answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.
