# DiscGalaxy: plan

Scope: brief stage 0 (combat POC) and stage 1 (combat sandbox), split on 2026-12-07 (decision 0016). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## Stage 0: Combat POC

Done 2026-12-07 (decision 0016). Full text of each milestone: `docs/history/plan-M<n>.md`.

- M0 Walking skeleton: build, test, package and smoke-test in CI, release path proved. Done 2026-12-02, PR #1, `v0.0.1`.
- M1 Clickable skeleton and product basics. Done 2026-12-03, PRs #3 to #5.
- M2 Flight: flying and dodging are fun with no weapons. Done 2026-12-03, PRs #8 to #11, #13.
- M3 Weapons, shields and pause. Done 2026-12-05, PRs #14, #15, #17, #20 to #22.
- M4 Enemies: the three enemy types, each met alone. Done 2026-12-07, PRs #23 to #29.

## Stage 1: Combat sandbox

Goal: the brief's stage 1 "Done when" list: three hulls, weapon variants, two ships each for five enemy factions, arenas with hazards, three difficulty levels, finished art, sound and feel (decision 0016).

Ground rules: art and feel come before new content, so each new ship, weapon and effect is drawn and given its sound once, in the chosen style, in the task that adds it. Every task's hand test goes to `docs/manual/<milestone>.md`; every change to feel ends with what to try in the game.

Closed milestones; full text of each: `docs/history/plan-M<n>.md`.

- M5 Art direction: rendered sprites at 2x hull size (decision 0017), the art pipeline, ships and arena in style. Done 2026-12-08, PRs #33 to #40.
- M6 Feel and sound: weapon effects, explosions and hit feedback, model-made sounds for every weapon, hit and signal (decision 0019), music per screen, saved volumes (0020); no screen shake, no hit-stop (0018). Done 2026-12-12, PRs #41 to #55.
- M7 Session loop: fights by group with a preview, result screen with damage by source, pickups, exit portal, mixed and random fights (decisions 0021 to 0024); enemy behaviors from the owner's playtest (0025 to 0028). Done 2026-12-13, PRs #57 to #68.
- M8 Hulls and weapons: three hulls in data with a signature system each, slots that fire from their pods, weapon variants, mines, a siege cannon whose shell the pilot detonates, loadout screen with hull cards (decisions 0029 to 0040). Done 2026-12-18, PRs #70 to #73, #75 to #83, #85.

### M9 Behavior parts and difficulty hooks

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
7. Hand test: the owner flies single and mixed fights at each level; results in `docs/manual/M9.md`; closes M9.

Proof of "no change in feel" (tasks 1 to 3): a test flies the old and the new version of each enemy side by side for 60 s against a still, a circling and a fleeing ship and requires identical movement and shots; the old code is deleted only after that passes. The existing enemy tests and in-game checks move to the new types.

Owner answers (2026-12-18): today's play is Easy, the starting pick, with no reactions; Normal reacts slowly and Hard quickly, with first values that M13 tunes. Enemies do not avoid mines or react to signature systems in M9; M13 looks at both again.

### M10 Second ships for pirates, Brakk and Rustborn

Goal: a second ship type for each existing enemy faction, each with its own counter.

DoD: three new enemies, each beatable in at least two ways, each met alone and in mixed fights.

### M11 Choir and Skarn

Goal: two new enemy factions: Choir (mines and area control) and Skarn (cloak and strike).

DoD: two ships each; cloak and mines signaled so the player can read them; each beatable in at least two ways.

### M12 Arenas

Goal: arenas that change how a fight is flown.

DoD: a planet arena (gravity, impact damage) and a star arena (gravity, heat damage), and one more from the brief's candidates; enemies take hazards into account; whether gravity bends rounds and missiles decided by playtest.

### M13 Difficulty levels

Goal: Easy, Normal and Hard differ in how enemies fight.

DoD: values for all enemies at three levels (aim lead, reaction, coordination, wind-up length); signals stay honest on every level; whether Hard enemies avoid mines or react to signature systems is decided (left out of M9); how many pirates fire on the first pass at each level is decided (#88); the owner plays each enemy at each level.

### M14 Playtest and tuning

Goal: meet the brief's stage 1 "Done when" list.

DoD: the criteria in `docs/brief.md` answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.
