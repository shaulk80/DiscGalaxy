# 0041: Enemies are named phases with shared behavior parts

Date: 2026-12-18. M9 task 1, following the ground rules in `docs/plan.md` (M9). Claude proposed the format, open for the owner's review in this task's pull request. Changes decision 0013 (one behavior object per enemy) for the gunship; the pirate and the raider follow in tasks 2 and 3.

- **Phases in data:** an enemy has a list `phases` in `enemies.json`. Each entry has a `name`, one behavior part with its values, and the phases that follow it: `onSuccess` and `onMiss`. The first entry starts the fight. A phase that names none to follow starts again.
- **Parts:** a part (Core `IPhasePart`) says how the enemy flies, when its gun may wind up, and how the phase stands: going, success or miss. It does not know which phase follows, so any enemy can use any part, in any order, with its own values. The part is an object named after it (`"standoff": { ... }`), as weapons and the old behaviors are written, so each part's values are checked by name at load.
- **The runner:** Core `PhaseRunner` counts the phase's time, asks the part, moves on, then flies and fires by the phase it is then in. The old cycles did it in the same order.
- **One state:** `Enemy.Phase` (`PhaseState`: which phase, and for how long) is meant for every part. It replaces the state of the pass and the raid cycle in tasks 2 and 3, which add the values their parts need (a bearing, a burst fired, time losing ground).
- **Stand-off:** the gunship is one phase, `stand-off`, with the values it had. The part never ends by itself, so it needs no phase to follow.
- **Checked at load:** at least one phase, each with a name of its own and a part, and `onSuccess` and `onMiss` name phases of the same enemy.
- **Proof that nothing changed:** `SameFlightTests` flies the gunship fight twice side by side for 60 s, from phases and with the old behavior, against a still, a circling and a fleeing ship: movement, gun, rounds and damage are identical in every step. Both use the same flying code (`StandoffPilot`, whose calculation did not change). The test fails when the keep distance differs by 1 px.
- **Still there until task 3:** `StandoffBehavior` and the old `standoff` object of an enemy, which no enemy uses, for that test.
- **Rejected:** a part named by a text with its values beside it (`"part": "standoff", "keepDistance": ...`: values of different parts would mix in one object, and a missing one could not be told from one that does not belong); phases that follow by their place in the list (a success and a miss lead to different phases); a state of its own for each part (three states on every enemy already, and more with each new part).
- **Revisit when:** a part needs more than two ways to end, or a reaction (M9 tasks 5 and 6) has to change the phase from outside.

## Added by M9 task 2: the pirates

- **Four phases, four parts:** the pirate's pass is now `run-in` (`runIn`), `break-away` (`breakAway`), `regroup` (`regroup`) and `flank` (`flank`, the old swing-out), each with the values it uses from the old `passes` object. `breakDistance` was two things, so it is now the run-in's `breakDistance` and the break-away's `distance`; `phaseSeconds` is each part's own `maxSeconds`, and the regroup's `waitSeconds`.
- **Success and miss:** a run-in succeeds with its burst and misses without one; a break-away and a flank succeed where they were to go and miss when their time is up; a regroup succeeds when all are gathered and misses when the last one has waited long enough. The pirate goes to the same phase either way, as before; a later enemy or level can tell them apart.
- **State:** `PhaseState` has two more values, a bearing and whether the gun fired. A part gives the bearing once, as its phase begins (`IPhasePart.Bearing`); the first phase of a fight begins in the enemy's first step, so a fight can start with a flank.
- **Flank for a lone ship:** the bearings are spread over the unbroken enemies of the kind (Core `Swarm`), so an enemy alone gets the point straight behind the ship. The part does not need a regroup before it.
- **Swarm:** a kind with a regroup phase flies in a swarm (`EnemyKind.FliesInSwarm`): its goals are not kept off its own kind.
- **Proof:** `SameFlightTests` also flies the pirate swarm and the war party, old and new side by side, and fails when the spacing differs by 1 px. Both share the flying code (`PassPilot`), so once, before and after the change, the four fights with pirates were also flown for 60 s against four ship flights: all 16 were identical to the last bit.
- **Still there until task 3:** `PassBehavior`, `PassCycle` and the old `passes` object, for that test.

## Added by M9 task 3: the raider

- **Five phases, four parts:** the raid is now `hold` (`hold`), `signal` (`signal`), `rush` (`rush`), `retreat` (`retreat`) and `regroup`, which is a second `hold` with a shorter wait. Each has the values it uses from the old `raid` object. `rushRange` was two things, so it is now the holds' `shipRange` (how near the ship must be for the hold to end) and the signal's `aimLine` (the length of its line); `runSeconds` is the retreat's `maxSeconds`.
- **Success and miss:** a rush succeeds with its strike (then `retreat`) and misses when the ship falls behind its nose, when it loses ground, or when its time is up (then `regroup`). A hold and a signal only succeed; a retreat succeeds back near its distance and misses when its time is up, and goes to the hold either way.
- **The strike ends the rush at once:** the next phase begins in the same step, after the bumps, as before, not one step later. `ITarget.Strike` therefore gets the `Surroundings` a phase needs to begin.
- **State:** `PhaseState` has one more value, the time a rush has lost ground. A part may count more than the phase's time (`IPhasePart.Counted`).
- **Glow and gun:** a part says how bright the nose glows for an attack that is not the gun's (`IPhasePart.Glow`). A gun is needed when a phase fires it (`standoff`, `runIn`) and refused when none does. A rush leads the ship by the enemy's own top speed, so an enemy with a gun can rush too.
- **Deleted:** the three old behaviors with their cycles and states, the objects `passes`, `standoff` and `raid` of an enemy, `IEnemyBehavior`, and `SameFlightTests`, which needed them. `phases` is now required.
- **Proof:** before that, `SameFlightTests` also flew the raider alone and in the war party, old and new side by side, strikes included; all passed, and failed when the hold distance differed by 1 px. After the deletion, the seven fights with enemies were flown for 60 s against four ship flights, each also with hits and knocks on the enemies: all 56 were identical to `main` before this task, to the last bit.
