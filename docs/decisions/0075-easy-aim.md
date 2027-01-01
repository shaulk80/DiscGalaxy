# 0075: On Easy the gunship and the marksman aim worse

Date: 2027-01-01. M13 task 1, following the plan the owner approved on the same day (`docs/plan.md`, M13). The owner added the slower turn of the gunship on Easy and wants no change to it on Hard. Claude proposed the values; the owner's hand test on the same day: all ok, Easy "feels ok" (`docs/manual/M13.md`). Uses the `aimLead` of 0042, which no enemy had so far.

- **Easy is no longer the play of stage 0 (owner):** it becomes easier, for new players. Normal and Hard keep every value they had (but for two marksmen, below); since a level starts from the enemy's Easy values (0042), both now name the old ones.
- **Gunship:** on Easy it leads the ship by 0.7 of its motion instead of all of it, and turns at 1.3 rad/s instead of 1.5.
- **Marksman:** on Easy it leads by 0.8. Its line still shows where the shot goes: it aims worse, it does not signal falsely.
- **Pirate, mender and stalker keep the full lead,** against the plan, which named them too with a first guess of 0.8. A full lead is right for a ship that flies straight and too far ahead for one that turns, so a smaller lead hits a turning ship more often. A new pilot who circles would have had a harder Easy.
- **Raider, mortar and verger** keep theirs, as planned.
- **Two marksmen** (custom fight only) now fly aside from each other while they recharge, as the minelayer, verger and stalker do (0063): `spacing` 200 in `teleport`. With the new lead two of them lay on each other for up to 3.2 s on Easy, above the 2 s `EnemyPairTests` allows; the lead only shifts when they drift over each other. Longest overlap now, in 24 runs of 45 s each: 0.8 / 1.5 / 0 s (Easy / Normal / Hard), before this task 1.3 / 1.8 / 0.8 s. This is the one change on Normal and Hard; a lone marksman flies as before.
- **Signals:** a test holds every warning of every enemy at 0.3 s or more, and never longer at a harder level.

## Measured

Core, 60 s on Easy in the asteroid field without its rocks, against a ship that does not fire, dodge or shield. Hull lost, mean of eight starts, summed over eight ways to fly (long laps straight and weaving, three circles of its own, three circles around the nearest enemy).

| Enemy | Value | Balanced | Heavy | Fast |
| --- | --- | --- | --- | --- |
| Gunship | lead 1, turn 1.5 (before) | 816 | 1966 | 369 |
| Gunship | lead 0.7, turn 1.5 | 594 | 1075 | 278 |
| Gunship | lead 0.7, turn 1.3 (now) | 488 | 872 | 294 |
| Marksman | lead 1 (before) | 863 | 1579 | 304 |
| Marksman | lead 0.8 (now) | 334 | 1504 | 98 |
| Pirates | lead 1 (kept) | 871 | 1499 | 813 |
| Pirates | lead 0.8 | 1243 | 1691 | 992 |
| Menders | lead 1 (kept) | 2001 | 3082 | 2009 |
| Menders | lead 0.8 | 2069 | 3278 | 1898 |
| Stalker | lead 1 (kept) | 136 | 298 | 104 |
| Stalker | lead 0.8 | 160 | 303 | 64 |

- **The flank:** a balanced ship that circles the gunship 200 to 300 px off has its open hull in front 28 to 33% of 60 s at 1.3 rad/s, at most 3% at 1.5 (asteroid field with its rocks; without them 50 to 55% and 0%). Farther out, and for the heavy hull at any distance, circling alone does not get there at 1.3 either.
- **A still ship** is hit as before by both.

**Rejected:** a smaller lead for all gun enemies (above); 1.4 rad/s for the gunship (at 300 px the balanced hull still sees only the nose); 1.2 (little more than 1.3 for the balanced hull).

**Revisit when:** the hand test finds the gunship on Easy too harmless, or the pirates too hard on Easy, which needs another means than the lead.
