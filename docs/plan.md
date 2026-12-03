# DiscGalaxy: plan

Scope: brief stage 1 only (combat sandbox). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## M0 Walking skeleton

Goal: build, test, package and smoke-test a trivial Godot game in CI on Windows, and prove the release path. Done 2026-12-02, PR #1, `v0.0.1` pre-release. Full text: `docs/history/plan-M0.md`.

## M1 Clickable skeleton and product basics

Goal: the owner clicks through the whole game shell before features are built, and the product basics (icon, file properties, About, version, README) are in place. Done 2026-12-03, PRs #3, #4, #5. Full text: `docs/history/plan-M1.md`.

## M2 Flight (current)

Goal: flying and dodging are fun with no weapons (brief pillar 1).

DoD: thrust, brake, turn, strafe, afterburner, flight assist and drift on the brief's keys; shared energy bar; asteroids and arena bounds; ship values come from data files (tuning data format decided here); owner playtest note recorded.

Tasks (one pull request each):
1. Flight model: decide the tuning data format (decision 0004: JSON files vs Godot resources); extend Core `ShipMotion` with brake (S), strafe (Q, E), flight assist (the aether slows the ship) and drift (Ctrl held: assist off, the ship keeps its momentum); values from the data file; Core tests; `ArenaViewCheck` (or a new flight check) holds each key and checks the motion. Owner hand test: `docs/manual/M2.md`.
2. Energy and afterburner: shared energy bar in Core (capacity, recharge, spend, empty), Shift afterburner draws from it; energy bar on screen; values from data; tests.
3. Arena bounds and asteroids: a bounded field (the edge is a wall that bounces the ship, no damage: decision 0006), asteroids as obstacles with collision rules in Core (ship bounces, no damage until M3), asteroid layout from data; tests and a headless check.
4. Flight playtest and tuning: the owner flies for a while; tuning changes recorded; playtest note in `docs/manual/M2.md`; remove the F2, F3, F4 view switches (decision 0003 is the default) and the F5 flight assist switch (side grip is the pick, decision 0005; drag only and steering stay as ship data).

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
