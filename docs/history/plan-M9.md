# DiscGalaxy: plan, M9 (closed)

Moved from `docs/plan.md` on 2026-12-20, when the owner's hand test of the levels passed and closed M9. Hand tests: `docs/manual/M9.md`. Decisions: 0041 to 0044.

## M9 Behavior parts and difficulty hooks

Goal: enemies are built from shared behavior parts in data, with values that each difficulty level can override.

DoD: stand off, passes, rush, flank, retreat and repair as parts; the three stage-0 enemies rebuilt from them with no change in feel (hand test); a difficulty level overrides behavior values in data; enemies react to the player's tactics (a missile launch, a dropped shield).

Ground rules: an enemy is named phases in `enemies.json`; each phase uses one part, its values, and the phase that follows after a success or a miss. Repair stays the separate part it is. A level holds only the values that differ from the enemy's own, is checked at load, and may not change hull points or the hull outline. A reaction may delay or redirect an attack, but never cancels a signal that has started.

Tasks (one pull request each):
1. Phases and the gunship: the phase runner, one shared behavior state, the stand-off part; the gunship moves to it. Decision 0041.
2. Pirates: run-in, break-away, regroup and flank (today's swing-out, also usable by a lone ship).
3. Raider: hold, signal, rush with strike, retreat; the three old behavior classes are deleted. Hand test: the owner flies all three enemies and nothing feels different.
4. Difficulty levels: `levels` overrides per enemy, a Difficulty row on the loadout screen (the pick holds for the session), and an aim-lead value (today's lead is perfect).
5. Missile reaction: after a reaction time, a gathering swarm scatters and the gunship turns its shield to the missile. Counter: launch late, or fire from one side and attack from the other.
6. Shield reaction: the raider delays its signal and the gunship its wind-up while the player's shield is up, for a limited time. Counter: drop the shield as bait, then raise it on the signal.
7. Hand test: the owner flies single and mixed fights at each level; results in `docs/manual/M9.md`; closes M9. Flown 2026-12-20: all ok, the levels feel different; the shield is fixed before M10, the balance of the siege cannon is left for M14.

Proof of "no change in feel" (tasks 1 to 3): a test flies the old and the new version of each enemy side by side for 60 s against a still, a circling and a fleeing ship and requires identical movement and shots; the old code is deleted only after that passes. The existing enemy tests and in-game checks move to the new types.

Owner answers (2026-12-18): today's play is Easy, the starting pick, with no reactions; Normal reacts slowly and Hard quickly, with first values that M13 tunes. Enemies do not avoid mines or react to signature systems in M9; M13 looks at both again.
