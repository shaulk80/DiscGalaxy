# 0071: The planet pulls enemies, and they know how to fly round it

Date: 2026-12-31. M12 task 4. That gravity pulls every ship, that each enemy has its own share of it (at most half its engine), that an impact hurts enemies too, that no enemy dies to the planet on its own and that one push costs a big ship at most a third of its hull were agreed with the owner in `docs/plan.md` (M12); Claude proposed the details below. The owner's hand test passed on 2026-12-31 (`docs/manual/M12.md`, task 4).

- **Pull:** `gravityShare` in an enemy's file, 0 to 1; left out, all of the pull. The gunship has 0.35, the mortar 0.3, the marksman 0.75, so the pull at the surface (200 px/s²) is at most half of each engine (test, every level). Enemies fall by the same rules as the ship (0070), but get no slingshot. Practice drones are not pulled.
- **Impact:** the same free speed and damage as for the ship. The gunship's front shield takes an impact it covers. It looks and sounds as a ram's hit does. An enemy broken by the planet counts as broken, so it can win the fight.
- **A way round:** with the planet between it and its goal, an enemy flies along the line that just clears it, on the nearer side. The push that bends its way around a rock is too weak for something this large: it pressed its nose into the surface and slid round slowly, for up to 4.5 s without getting along, also without gravity. Too near to the surface, only a low target leads its way down.
- **Against the fall:** its way leads a little against the fall. Not on an attack run: the point it aims at counts in its own speed already, and the second correction kept its gun off the ship.
- **Attacks reach a ship at the surface:** a run-in, a rush and the stalker's attack do not shy away from the planet, as they do from rocks. Otherwise a ship that has landed is hardly ever hit.
- **The last resort:** on a course into the planet that would hurt it, an enemy brakes just in time, whatever it wants to do. Without this, pirates and raiders near the planet killed themselves within a minute.
- **What a push costs, measured:** the most one push of any hull took, with afterburner or Ram, the enemy at rest above the planet: pirate all of its hull, raider 56%, mender 51%, rocket boat 39%, stalker 27%, minelayer and verger 20%, marksman 3%, gunship 2%, mortar nothing. The big ships are too heavy to be thrown fast enough, so for them the planet is no reward. In the hand test the light ones were too fast to be pushed in on purpose, and a Ram near the surface was hard to bring off: a push is a rare piece of luck, not a tactic, and the owner left it at that.
- **Checked by scripts:** every fight with fixed starts at every level, with a ship that waits at the planet, flies round it low and high or circles beside it and fires missiles: no impact that a push does not explain. A ship left alone on any side of the planet is hit by every enemy. 414 fights in the asteroid and the debris field equal `main` step by step.

## Rejected

- A wider berth round the planet instead of the way round it: the ship would be safe near the surface.
- No damage to enemies unless the ship pushed them: a rule the player cannot see.

**Revisit when:** pushing enemies into the planet should become a tactic, or the star (task 5) needs the same way round.
