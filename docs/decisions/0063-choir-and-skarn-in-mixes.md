# 0063: The Choir and the Skarn in mixed, random and custom fights

Date: 2026-12-26. M11 task 7, following the task text in `docs/plan.md` (M11) and the pattern of 0052 and 0053. Claude proposed the third mix, the costs and the values, open for the owner's review in this task's pull request. The owner's hand test on 2026-12-26: ok on every row, minelayer and verger "hard, but doable" (`docs/manual/M11.md`, task 7).

- **Three mixed fights,** after the seven of 0052, each ship where it starts in its own fight unless noted:
  - "Minelayer and verger" (`minelayer-verger`): the verger's guard asks the pilot to fly round it, and the mines lie where one wants to fly.
  - "Stalker and marksman" (`stalker-marksman`): attacks from any side, one from near and one from far. While the stalker is cloaked, the marksman is the only ship to shoot at.
  - "Ambush party" (`ambush-party`): the raider, the minelayer and the stalker. The raider and the stalker punish a ship that holds still, the mines one that runs without looking. The raider starts in the north-west here, away from the minelayer.
- **Costs:** minelayer 4, verger 5, stalker 4, marksman 5, beside pirate 2, mender 3, raider 4, gunship 5, rocket boat 5 and mortar 6. The budget stays 11, and a random fight brings one of each new kind at most.
- **What a random fight brings** (3000 seeds): 44 mixes instead of 14, none in more than 4% of the fights, always at least two kinds; each kind but the pirates in 19 to 24% of them, pirates in 53%.
- **Custom fight:** up to two of each new kind. It now has 21,292 lineups; 20 seeds each, no draw failed. `CustomFightTests` tries each once, where it had 5 seeds each for 1235 lineups.

## Two of a kind no longer fly as one

The custom fight is the only one with two of a new kind, and there they flew on top of each other, the fault of the gunships in 0054.

- **Cause:** two that circle the ship the same way at the same distance and speed stay together once they meet. Two marksmen recharge in step and mark their spots in the same step, so neither sees the other's mark, and at times both chose the same side, up to three jumps in a row.
- **Minelayer, verger and stalker** have a `spacing` in their part (`lay`, `throw`, `ambush`), 200 px: nearer than that to another of its kind, each flies aside, with the push the pirates and gunships have.
- **Marksmen** begin to look for a spot on opposite sides of the ship.
- **Measured** (Core, 45 s from each of 12 starts, Easy and Hard, a ship that is still, stops and goes, or circles; "together": centers nearer than 60 px):

| Pair | Together before | Longest | Together now | Longest |
| --- | --- | --- | --- | --- |
| Minelayers | 40 to 80% | 42 s | 0 to 1.3% | 0.2 s |
| Vergers | 57 to 70% | 44 s | 0 to 0.1% | 0.4 s |
| Stalkers | 11 to 59% | 43 s | 0.3 to 1.5% | 1.4 s |
| Marksmen | 0.3 to 10% | 7 s | 0.3 to 3% | 1.6 s |

`EnemyPairTests` (before: `GunshipPairTests`) holds it at 2 s.

## Measured

Core, balanced hull, Easy / Normal / Hard. The scripted pilot has perfect aim, fires all its weapons at the nearest ship in sight, strafes from side to side, and never dodges or shields; hull lost until it wins, median of 15 runs. It is no measure of how hard a fight feels, only of how the fights compare.

| Fight | A still ship is lost after | Hull lost by the pilot |
| --- | --- | --- |
| Raider and menders | 13 / 11 / 11 s | 44 / 40 / 70 |
| Mortar and rocket boat | 9 / 7 / 5 s | 105 / 135 / 160 |
| Siege party | 9 / 7 / 6 s | 212 / 283 / 365 |
| Minelayer and verger | 10 / 9 / 8 s | 107 / 107 / 177 |
| Stalker and marksman | 9 / 8 / 7 s | 30 / 70 / 60 |
| Ambush party | 19 / 14 / 10 s | 98 / 138 / 204 |
| Random, 60 seeds | 10 / 10 / 8 s, was 13 / 11 / 9 s | 79 / 100 / 129, was 83 / 120 / 113 |

So the siege party stays the hardest fight, and the random fight is about as hard as before. A pilot who circles instead of strafing loses far more to the mines: 272 / 360 / 292 in minelayer and verger. The fights with a gunship are left out: this pilot does not get past its front shield.

**Old fights unchanged:** 612 scripted fights (every fixed fight of `main` with enemies, three levels, three hulls, four pilots; 807,223 steps) give the same result as on `main`.

## Closed and rejected

- **A mender's link would give a cloaked patient away** (open in 0059): it cannot happen, since the menders mend only their own kind and the raider.
- **Rejected:** all four new ships in one fight (it cost the pilot 313 to 412 hull, the most of all, with four kinds of signal at once; the custom fight can bring it); the mortar instead of the raider in the ambush party (its marks would lie among the rings of the mines; expected to be hard to read, not flown); keeping the marksman's spots off all other enemies (measured, it changed next to nothing).
- **Revisit when:** a mix is hard to read, or too hard or too dull (note the seed of a random one); two of a kind still look like one ship; two marksmen that shoot in the same moment are too easy to shield; or an eleventh kind comes, for which the preview has no room (0055).
