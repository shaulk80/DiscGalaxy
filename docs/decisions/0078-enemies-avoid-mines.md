# 0078: On Hard enemies steer round the ship's mines, but for the gunship

Date: 2027-01-02. M13 task 4, following the plan the owner approved on 2027-01-01 (`docs/plan.md`, M13) and the question left open by 0038 and 0043. Claude proposed the details; the owner's hand test on 2027-01-02: ok, the enemies look as if they see the mines and the mine layer is still worth its slot on Hard; the gunship was changed after it (`docs/manual/M13.md`).

- **Rule:** on Hard every enemy but the gunship flies round the ship's armed mines while it does not attack: on its way in, while it gathers, flanks, circles, holds off or retreats. Its goals do not lie on a mine, and the marksman does not teleport onto one.
- **Not the gunship** (owner's hand test): its front shield stops a mine on its way, so it flies straight through at every level, and fights on Hard as before.
- **Not in an attack:** the run-in of pirates and menders, the raider's rush and the stalker closing in fly straight through, so mines stay an answer to an attack.
- **Only armed mines:** one just laid is not noticed. Laid about 300 px or less in front of a slow ship, it arms too late for the ship to turn away.
- **Data:** `avoidsMines` of an enemy, false when left out. Only `hard` sets it, for all but the gunship; Easy and Normal fight as before.
- **A free direction, not a push:** when a mine is on the way, the enemy takes the nearest direction that is free of mines and asteroids, and favors the side it already turns to (`Steering.Clear`). It looks 2 s ahead. Its way round asteroids alone is unchanged at every level.
- **No reaction of its own:** it only flies another way. It shoots no mines, and its signals, damage and waits stay.

## Measured

Core, Hard, asteroid field, 60 s, balanced and fast hull, mean of five ways to fly and six starts. Only the mine layer fires, all the time; neither side can be lost. Damage done by the mines, and in brackets the part of it in an attack (signal, run-in, rush):

| Fight | Before | Now | Hull lost before | Now |
| --- | --- | --- | --- | --- |
| Pirate swarm | 1024 (100) | 340 (90) | 175 | 168 |
| Gunship | 2 (0) | 2 (0) | 225 | 225 |
| Raider | 321 (137) | 256 (133) | 173 | 171 |
| Menders | 560 (284) | 531 (315) | 215 | 216 |
| Minelayer | 427 (0) | 23 (0) | 612 | 623 |
| Stalker | 326 (35) | 100 (27) | 121 | 117 |
| War party | 985 (188) | 471 (157) | 499 | 497 |
| Siege party | 718 (275) | 557 (290) | 868 | 845 |
| Ambush party | 1018 (177) | 514 (178) | 926 | 839 |
| All 20 fights | 461 (99) | 230 (98) | 397 | 389 |

- **The mine layer does about half the damage on Hard,** the same as before in attacks and about a third of it otherwise. Most of what is left outside attacks is the raider and the menders, which come out of an attack among the mines at the ship.
- **Enemies fight on as before:** they fire about as often (45 shots instead of 47), and the ship loses about as much hull.
- **Unchanged:** 1500 scripted fights of up to 60 s (every fixed fight with enemies, three hulls, five pilots) are identical to `main` in every step: Easy and Normal with and without mines, Hard without. The gunship's own fight on Hard is the same with mines too.

**Rejected:** mines as one more obstacle that pushes the way aside, as asteroids do (a ship with a mine dead ahead wavered and flew into it, and a mine hid the asteroid behind it); avoiding mines in attacks too (the mine layer would be useless on Hard); avoiding them on Normal (Normal stays close to what it was).

**Revisit when:** M14 tests a shorter arming time (owner: a mine laid right in front of a fast enemy arms too late and the enemy escapes), or enemies that turn away from mines prove too easy to herd.
