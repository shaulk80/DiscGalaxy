# 0076: On Easy enemies of different kinds take turns

Date: 2027-01-01. M13 task 2, following the plan the owner approved on the same day (`docs/plan.md`, M13). Claude proposed the details; the owner's hand test on 2027-01-02: all ok, the step from Easy to Normal "feels right" (`docs/manual/M13.md`).

- **Rule:** in a mixed fight an enemy whose attack is due does not start its warning while an enemy of another kind warns or attacks, a raider's rush included. It waits 1 s at most, then attacks anyway; the next attack has a whole wait again. So a new pilot mostly reads one signal at a time.
- **Only the start waits.** A warning that has begun goes on, as long and as bright as before, so signals stay honest. The enemy flies on as usual meanwhile.
- **One at a time after the wait:** of two that wait, the one that waited longer goes first, so they do not both start when the other is done.
- **Data:** `turnWait` of an enemy, in seconds, 0 when left out. Easy has 1; Normal and Hard have 0 and fight as before.
- **Who does not wait:** the pirates, since one held back loses its pass, and the minelayer. Others do wait for the pirates, but not for the minelayer: it lays all the time, and its mines show their own ring.
- **The menders wait,** though they attack in passes like the pirates and lose some: about a quarter fewer attacks beside a raider against a still ship. Without them the siege party, the hardest fight, would hardly change (two kinds at once 13% instead of 5% of the time).
- **Alone, or with its own kind,** an enemy is unchanged; two of a kind have their own rules (0047, 0063).
- **In Core:** `TurnState` on the enemy, one rule for all behavior parts: `Enemy` holds back a weapon, `PhaseRunner` the signal phase of an enemy without one.

## Measured

Core, Easy, balanced hull that does not fire, dodge or shield, 60 s, mean of six starts and four ways to fly. "At once": part of the time in which two kinds warn or attack, mines left out.

| Fight | At once before | Now | Hull lost before | Now |
| --- | --- | --- | --- | --- |
| Gunship and pirates | 4% | 3% | 242 | 233 |
| Raider and pirates | 7% | 6% | 215 | 214 |
| Gunship and raider | 8% | 2% | 263 | 243 |
| War party | 18% | 11% | 367 | 342 |
| Mortar and rocket boat | 9% | 5% | 324 | 317 |
| Raider and menders | 7% | 0% | 321 | 271 |
| Siege party | 18% | 5% | 589 | 485 |
| Stalker and marksman | 2% | 0% | 191 | 195 |
| Ambush party | 4% | 1% | 544 | 556 |

- So it makes a fight easier to read more than it takes damage out of it. With pirates it does little, since they do not wait.
- **Unchanged:** 720 scripted fights of up to 60 s (every fixed fight with enemies, three levels, three hulls, four pilots; 2.6 million steps) against `main`: Normal and Hard are identical in every step, and so is every fight on Easy with one kind, and minelayer with verger.

**Rejected:** a wait of 0.5 s (siege party 10% at once); 1.5 s (little more than 1 s in most fights, and a longer pause in which nothing happens); waiting without a limit (one enemy could keep another from ever attacking).

**Revisit when:** new pilots find the pauses odd, or the war party on Easy still too busy (then the pirates).
