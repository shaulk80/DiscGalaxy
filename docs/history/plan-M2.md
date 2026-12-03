# DiscGalaxy: plan, M2 (closed)

Moved from `docs/plan.md` when M2 closed on 2026-12-03.

## M2 Flight

Goal: flying and dodging are fun with no weapons (brief pillar 1).

DoD: thrust, brake, turn, strafe, afterburner, flight assist and drift on the brief's keys; shared energy bar; asteroids and arena bounds; ship values come from data files (tuning data format decided here); owner playtest note recorded.

Tasks (one pull request each):
1. Flight model: decide the tuning data format (decision 0004: JSON files vs Godot resources); extend Core `ShipMotion` with brake (S), strafe (Q, E), flight assist (the aether slows the ship) and drift (Ctrl held: assist off, the ship keeps its momentum); values from the data file; Core tests; `ArenaViewCheck` (or a new flight check) holds each key and checks the motion. Owner hand test: `docs/manual/M2.md`.
2. Energy and afterburner: shared energy bar in Core (capacity, recharge, spend, empty), Shift afterburner draws from it; energy bar on screen; values from data; tests.
3. Arena bounds and asteroids: a bounded field (the edge is a wall that bounces the ship, no damage: decision 0006), asteroids as obstacles with collision rules in Core (ship bounces, no damage until M3), asteroid layout from data; tests and a headless check.
4. Flight playtest and tuning: the owner flies for a while; tuning changes recorded; playtest note in `docs/manual/M2.md`; remove the F2, F3, F4 view switches (decision 0003 is the default) and the F5 flight assist switch (side grip is the pick, decision 0005; drag only and steering stay as ship data).

## Outcome

- Task 1: PR #8 (flight model, decisions 0004 and 0005). Task 2: PR #9 (energy bar, afterburner). Task 3: PR #10 (round arena wall, 15 asteroids, decision 0006).
- Task 4 playtest: flight ok, no tuning changes. The owner found a gap between the ship's side and an asteroid; follow-up PR #11 made the hull collide as its drawn outline (`hull` in `ship.json`).
- Task 4: PR #13 removed F2 to F5. Flat shapes, pixel art, the ship-up camera and dust trails were deleted; plain north up is kept for a settings screen (issue #12). The camera lead follows mouse motion events, checked headless by `ArenaViewCheck`.
- All owner hand tests pass (`docs/manual/M2.md`).
