# 0006: The arena edge is a wall

Date: 2026-12-03. The owner decided the edge's behavior at the start of M2 task 3 ("Edge is a wall, non-damaging"); Claude proposed the shape and the bounce.

- **Wall, no damage:** the ship cannot leave the arena. Flying into the edge puts it back against the wall and bounces it; nothing is lost. Asteroids follow the same rule (the plan: "ship bounces, no damage until M3").
- **Round field:** the arena is a circle around the start point (radius 2500 px, about 8 s across at the normal top speed), which suits a disc-shaped galaxy and has no corners to get stuck in. Asteroids are circles for collisions; they are drawn with a slight wobble around the circle.
- **Bounce:** a fifth of the speed into a surface comes back as speed away from it (`bounce` 0.2); speed along the surface is kept, so a glancing hit slides along. The owner tried 0.5 first and found it too lively ("like billiard balls"), and wants wall and asteroids to behave the same, so there is one value.
- **Data:** `game/data/arena.json` holds the radius, the bounce and the asteroid list (center and radius each), parsed by Core `ArenaLayout` (decision 0004). The ship's collision shape is its drawn outline, the `hull` corner list in `ship.json`, turned with the ship (Core `Polygon`). Until the M2 task 4 playtest it was a circle (`hullRadius` 16); the owner saw a gap of about 9 px when the dart's side met a rock, so the circle was replaced on 2026-12-03 (`docs/manual/M2.md`, Findings).
- **Rejected:** wrap-around (leaving one side enters the other; confusing with enemies and a portal), soft push-back (a force field that slows the ship; harder to read as a boundary), and a damaging edge (the owner's call).
- **Shots (M3 task 1):** asteroids and the wall stop rounds; asteroids are cover (plan, M3 ground rules).
- **Practice drones (M3 task 1, owner's answer):** the ship and a drone bump with the same `bounce`, both pushed apart by their mass shares (`droneKnock` in `arena.json`, Core `DroneCollisions`); no damage. A knocked drone bounces off asteroids and the wall and settles back onto its lane.
- **Changed by 0067:** each arena has its own file in `game/data/arenas/`; `arena.json` is now `asteroid-field.json`.
- **Revisit when:** enemies arrive (M4): whether hits on the wall should cost hull.
