# DiscGalaxy: plan, M12 (closed)

Moved from `docs/plan.md` on 2027-01-01, when the owner's last hand test passed and closed M12. Hand tests: `docs/manual/M12.md`. Decisions: 0066 to 0073.

## M12 Arenas

Goal: arenas that change how a fight is flown. Planned with the owner on 2026-12-27; numbers are first guesses, in data.

DoD: any fight can be flown in four arenas (asteroid field as before, debris field, planet, star), picked on the loadout screen; enemies take the hazards into account; hazards are no easy win.

Rules:
- Gravity pulls all ships: about 200 px/s² at the surface, zero about 1,200 px out. Each enemy has its own share of it, at most half its engine, so it can always climb out. Shots fly straight (owner). Flight assist hides much of a sideways pull: the first flight shows whether enough is left.
- Planet: off-center, stops shots; impact damage grows with speed, a slow touch is free. The player's dive may pass top speed for a moment (slingshot).
- Star: in the center, heat about 3 times a second, harder closer in; the ship starts near the edge.
- Impact and heat hurt enemies too (owner: risky and rewarding), are taken by the shield like any hit, and are named on the result screen.

Tasks (one pull request each; decisions from 0066, hand tests in `docs/manual/M12.md`):
1. Zoom (#32, 0066; done 2026-12-27): mouse wheel, 1x (today's view, the default), 0.8x, 0.65x.
2. A file per arena (0067; done 2026-12-28): `game/data/arenas/`, the picker under Difficulty, the debris field (many small rocks, today's rules).
   - 2a. Debris variety (owner's wish from the hand test of task 2; 0068; done 2026-12-28): twelve kinds of rock, ice, wreckage and cargo, four big wrecks as cover.
   - 2b. Loose debris (owner's wish, same test; 0069; done 2026-12-30): pieces up to 26 px move when bumped, shot or caught in a blast, those up to 75 px are heavy and move slowly; 63 new bits of 8 to 15 px, most around the wrecks.
3. Planet for the ship (0070; done 2026-12-31): gravity, impact, slingshot; flown against drones.
4. Planet for enemies (0071; done 2026-12-31): pull, impact, a way round it, goals and teleport spots off it.
5. Star (0072; done 2027-01-01): heat, ship start in data, enemy starts drawn around the ship.
6. Looks and sounds (0073; done 2027-01-01): star, nine planets of which each fight draws one, burning and impacts; hull bars and HUD made readable over the bright star.
7. Hand test and tuning: each arena with all three hulls, and the mixes; whether a pass through the star's heat should pay (0072: not worth its damage today). Closes M12. Done 2027-01-01: the arenas are flown differently, each hull wins in each of them but the fast one at the planet (one try), a hazard at the back does not help the siege cannon standing still; no value changed, the heat stays as it is.

Checks: scripted fights in the asteroid field equal `main`; every fight finds clear starts in every arena; no enemy dies to a hazard on its own. Gunship and mortar pushed into planet and star, each level and hull: one push costs at most a third of their hull (owner: test the big slow ships thoroughly).
