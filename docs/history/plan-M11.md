# DiscGalaxy: plan, M11 (closed)

Moved from `docs/plan.md` on 2026-12-26, when the owner's last hand test passed and closed M11. Hand tests: `docs/manual/M11.md`. Decisions: 0055 to 0063.

## M11 Choir and Skarn

Goal: two new enemy factions: Choir (mines and area control) and Skarn (cloak and strike).

DoD: two ships each; cloak, teleport and mines signaled so the player can read them; each beatable in at least two ways.

Ships (agreed 2026-12-23; values are first guesses):
- Choir minelayer: circles and leaves mines that blink, show their trigger ring and creep slowly toward the ship. Beat it: shoot the mines to clear a lane, or chase the layer, which has no other weapon.
- Choir verger (owner, 2026-12-24; rules and values in decision 0058): holds mid-range and throws a spinning branch that comes back, so it can hit twice; between throws the branch guards its front. It reflects cannon rounds by where they hit it, destroys missiles and mines, stops beams. Beat it: bait a throw, dodge or shield it and shoot while the branch is away, or get to its flank. Replaces the cantors (0057), which were flown and put aside.
- Skarn stalker (0059): cloaks, circles near, uncloaks on any side with a sound and a glow, fires a close burst, stays visible until the cloak recovers. Beat it: hit it in the glow, or chase it while it cannot cloak.
- Skarn marksman (0060): jumps to a spot marked 0.8 s before, near the view's edge, fires one heavy shot along a line, does so 2 to 4 times, recharges. Beat it: missile on the mark, or dodge and catch it recharging.
- Plan B (owner), not needed: a Skarn ship with two false images.

Rules: a cloak lasts about 4 s and recovers for about 5 s; when it runs out the ship uncloaks and attacks from where it is. A faint shimmer shows at every level, and no attack comes from a cloaked ship. No missile lock on a cloaked ship, but one already locked follows (not on the stalker's harder levels, nor after a teleport); shots, blasts and mines hit it; the pause screen only counts the cloaked. A teleport always has its mark and recharge, never lands on the ship or an asteroid, and is no answer to a hit. Choir mines hurt only the player, whose weapons can all shoot them.

Tasks (one pull request each; ground rules as in M10: first flown with a plain hull and existing sounds, then keep, change, drop or plan B; three levels from the start; the old enemies stay identical to `main`):
1. Loadout screen: a tab per group, room for ten kinds in the previews (decision 0055). Done 2026-12-23, hand test ok.
2. Minelayer: part `lay`, hostile mines in the fight step, shot down like missiles (decision 0056). Done 2026-12-23, hand test ok.
3. Verger, two pull requests (0058): a) the ship, the throw and the return; b) the guard and the reflection. Both done 2026-12-24. Cantors: branch `feat/m11-cantors`.
4. Stalker: a cloak any enemy can use, and a part `ambush`. Done 2026-12-25, hand test ok.
5. Marksman: parts `teleport` and `snipe` (decision 0060). Done 2026-12-25, hand test ok.
6. Looks and sounds (0061, 0062). Done 2026-12-25, hand test ok.
7. Mixes (0063): minelayer with verger, stalker with marksman, ambush party; random and custom. Done 2026-12-26, hand test ok.
8. Hand test and tuning at each level, then the mixes with all three hulls. Closes M11. Done 2026-12-26: the levels can be felt, each hull wins at least two of the three mixes, no enemy changed; what is left for M14 is in `docs/plan.md`.
