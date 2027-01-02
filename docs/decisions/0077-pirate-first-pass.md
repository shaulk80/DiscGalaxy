# 0077: More pirates fire on the first pass at a harder level

Date: 2027-01-02. M13 task 3, issue #88, following the plan the owner approved on 2027-01-01 (`docs/plan.md`, M13). Values from the plan, measured by Claude with a moving ship and in the mixed fights before they were set; the owner's hand test on 2027-01-02: all ok, the first wave on Hard is "just right" (`docs/manual/M13.md`).

- **Cause (#88):** pirates start in a row 100 px apart, and in the run-in each is pushed sideways off mates nearer than `spacing`, so the outer noses stay off the lead point until it is time to break away.
- **Values:** `spacing` of the run-in is 100 on Easy (as before), 60 on Normal, 40 on Hard. Only the run-in: in the other phases the pirates keep 100 px at every level and do not overlap while they gather.
- **It counts for every run-in,** but shows most in the first: later ones start from all sides, where the mates are far apart.
- **Signals, damage, hull points and the waits** do not change.
- **Overlap:** on Normal and Hard pirates may fly over each other for a moment in a run-in. `SwarmFightTests` now holds at every level that they do not stack into one sprite; `HullSizeDataTests` leaves out the run-in above Easy.

## Measured

Core, asteroid field, a ship that does not fire, dodge or shield and cannot be lost, 60 s. "Moving": mean of three hulls, five ways to fly and eight starts. Fired on the first pass, and hull lost to the pirates:

| Fight | Level | Spacing | Fired, still ship | Fired, moving ship | Hull lost, moving ship |
| --- | --- | --- | --- | --- | --- |
| Pirate swarm | Easy | 100 (kept) | 2 of 5 | 3.3 of 5 | 103 |
| Pirate swarm | Normal | 100 (before) | 2 of 5 | 3.3 of 5 | 107 |
| Pirate swarm | Normal | 60 (now) | 3 of 5 | 3.8 of 5 | 113 |
| Pirate swarm | Hard | 100 (before) | 3 of 5 | 3.3 of 5 | 103 |
| Pirate swarm | Hard | 40 (now) | 5 of 5 | 4.2 of 5 | 114 |
| War party | Normal | 100 (before) | 1 of 3 | 1.7 of 3 | 64 |
| War party | Normal | 60 (now) | 1 of 3 | 2.2 of 3 | 65 |
| War party | Hard | 100 (before) | 1 of 3 | 1.8 of 3 | 67 |
| War party | Hard | 40 (now) | 3 of 3 | 2.4 of 3 | 71 |

"Still ship" is the balanced hull at the fight's own start.

- **A small change for a ship that moves:** about 6% more hull lost on Normal and 11% on Hard in the swarm, and hardly any in the mixes. What changes is the opening: the first wave shoots as a wave.
- **Three pirates on Normal:** against a ship that stays still it is still one of three. The row is symmetric, so the outer two are pushed off alike, and all three fire only from 55 px down (50 in the fight with the raider alone).
- **Two pirates nearer than 40 px,** part of the time in which one flies a run-in, moving ship: 4.3% before and 5.3% now on Normal, 3.9% and 6.7% on Hard.
- **Unchanged:** Easy, and every fight without pirates; only two values in `pirate.json` changed.

**Rejected:** 55 on Normal (all three fire at a still ship in two of the three mixes; Normal is to stay close to what it was); 20 on Hard (no more pirates fire, more overlap); a wider `fireCone` (the rounds would go past the ship).

**Revisit when:** the hand test finds the opening on Hard unfair, or overlapping pirates look like one ship.
