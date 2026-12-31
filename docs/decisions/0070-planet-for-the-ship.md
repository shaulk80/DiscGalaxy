# 0070: A planet that pulls the ship and hurts it on impact

Date: 2026-12-31. M12 task 3. The gravity's strength, that shots fly straight, that a slow touch is free, that impact damage grows with speed and that a dive may pass the top speed were agreed with the owner in `docs/plan.md` (M12); Claude proposed the details below. The owner's first hand test on 2026-12-31 (`docs/manual/M12.md`, task 3) found the strength of the pull, the damage and the pickup right, but the fall's direction wrong and the slingshot not worth it; both were changed the same day, and the second hand test passed that day too.

- **Where:** a `planet` object in the arena's file: place, radius, `gravity` (pull at the surface, reach, `fallDrag`, `boostFade`) and `impact` (free speed, damage per speed). Without it nothing changes: 414 scripted fights in the asteroid and the debris field (every fight, each level, a still, a circling and a fleeing ship) equal `main` step by step. The new arena is `game/data/arenas/planet.json`.
- **The arena:** the planet, 400 px in radius, lies 1,200 px south of the start, the side farthest from the enemies' fixed starts. The eleven asteroids and most drones are those of the asteroid field. One drone hovers just above the planet, one patrols beside it, the turret stands next to it, and an energy pickup lies behind it.
- **Gravity:** 200 px/s² at the surface, fading evenly to nothing 1,200 px above it. "About 1,200 px out" in the plan is read as from the surface, so at the start the pull is about 67 px/s².
- **The pull adds to the engines** before the brake and flight assist, so the brake holds the ship still anywhere.
- **Falling is not flying:** the ship keeps apart which part of its speed gravity gave it (`ShipState.Fall`). Flight assist grips the rest to the nose as ever, but slows the fall evenly by `fallDrag`, so a ship left alone falls straight at the planet's middle wherever its nose points, at up to about 200 px/s near the surface. At first the grip took the part of the fall across the nose and left the part along it, and the ship slid toward its nose or tail. While drifting (Ctrl) nothing slows the fall.
- **The planet pushes a ship straight up** from its middle, not away from where the hull touched it. Off a wing tip, a ship pressed down by gravity slid round the planet for ever.
- **Slingshot:** a dive raises the speed limit by what gravity adds along the ship's way (`ShipState.Boost`); after it, that boost fades by 30 px/s per second, while speed above it, from the afterburner, fades by the hull's own 300 as ever. A dive of the balanced hull at full thrust reaches about 760 px/s instead of 600; after a pass close by the planet it stays above its limit for about 3 s and 2,100 px (at first a third of a second, not worth it). A ship that slows down loses the boost, so it cannot be saved up.
- **Impact:** 0.08 damage for each px/s above 175, counted straight down, so sliding along the surface is free, and so is falling onto it with flight assist on. A head-on dive of the balanced hull costs about half of its 100 hull points. It is a hit like any other: a raised shield takes it for energy, it has the look and sound of a hull hit, and the result screen names it "Planet, impact". A ship pushed into the planet by an enemy is hurt too.
- **Otherwise the planet is an obstacle like an asteroid:** it stops shots, bounces ships and drones, and nothing may start on it.
- **Enemies are not pulled or hurt yet,** that is task 4. Until then they treat the planet as a large asteroid. Practice drones are never pulled: they keep to their lanes.
- **Look:** the asteroids' rock texture, tinted, with a haze around it; values in `game/data/art/planet.json` (F9). It is a stand-in until task 6. The texture's seam shows on something this large.

## Rejected

- Speed above the limit fading during and after a dive as it does otherwise: the fade (300 px/s²) is stronger than the pull, so there would be no slingshot, or one that is gone right behind the planet.
- A sign at the edge of the screen for the planet: the owner does not need one.
- The planet's damage as a rule of all obstacles: bumps into asteroids stay free (0006).

**Revisit when:** turning away from a dive with flight assist on feels unfair, or the slingshot is too weak or too strong.
