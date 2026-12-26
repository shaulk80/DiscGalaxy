# 0060: Skarn marksman: a marked teleport any enemy can use, and a series of aimed shots

Date: 2026-12-25. M11 task 5, following the ships and rules agreed in `docs/plan.md` (M11). The values are Claude's first guesses. The owner's first hand test on 2026-12-25 led to the series of jumps below; the retest on the same day: keep, with nearer spots, and those were ok on every row (`docs/manual/M11.md`, task 5). First flown with a hull drawn in code and existing sounds; its sprite and sounds come in task 6.

- **The teleport** is a part of its own (`teleport`), so any enemy can have such a phase. The enemy recharges, circling the ship slowly 640 px off, then brakes and marks a spot for 0.8 s, then stands on it at rest with its nose on the ship.
- **Series:** jumps come in series, whatever the enemy does between them (`series`). Only the first waits for the long recharge, the others for 0.2 s.
- **The spot** lies on an ellipse round where the ship will be at the landing if it flies straight on, 640 px to its sides and 360 px above and below (`verticalDistance`), at least 60 degrees round the ship from where the enemy is, on a side the pilot cannot foresee. It is always inside the wall and off the asteroids, and it has a clear line to the ship if any free spot has one. The side comes from the ship's place and the time, so the same fight still gives the same result.
- **Never on the ship:** with the ship within 150 px of the mark at the landing, the enemy stays and marks another spot. This is a safety rule: the owner could not reach a mark in time.
- **Missiles** lose their lock as it lands, at every level. On Normal and Hard it also jumps early from a missile it notices while it recharges (`evade`), with a mark of 0.5 s, so one from near still hits. A hit does not bring a jump on.
- **The shot** is a second part (`snipe`): one burst for each time it lands. The line runs ahead of the ship, to where the round meets it if it flies straight on; it stands still for the last 0.3 s of the warning. It starts no warning with an asteroid in the way, but one that has begun goes on, so cover takes the shot. Without a shot in 2.5 s it jumps again.
- **The marksman** has 200 hull, flies 260 px/s at most and fires one round of 30 damage at 1600 px/s.
- **Out of view:** the ellipse is as wide and high as the view, so with the ship in the middle at least half of each ring shows. In flight, or with the view shifted toward the mouse, a mark can still be outside; a dart at the screen's edge then points to it, as for the rocket boat's missiles. The look of the mark, the flashes and the dart's color are in `game/data/art/teleport.json` (F9).

| Level | Jumps in a series | Recharge after it | Warning | Notices a missile after | Early jump again after |
| --- | --- | --- | --- | --- | --- |
| Easy | 2 | 4.5 s | 1.2 s | never | |
| Normal | 3 | 3.5 s | 1.0 s | 0.4 s | 8 s |
| Hard | 4 | 2.8 s | 1.0 s | 0.2 s | 6 s |

## Changed after the hand test (owner, 2026-12-25)

- **The problems:** being a teleporter and a long-range ship "feels redundant", and its rare shots were "easily shield-able, even on hard difficulty". Core confirmed the second: a ship that lay still and raised the shield for each shot lost nothing in 90 s, with every hull on Hard.
- **Series of jumps,** where it had one jump and one shot for each recharge. The next shot comes from another side, so cover and the last dodge do not hold. The shots of a series land about 2 s apart, and the shield needs 2.5 s after it drops.
- **Missiles lose their lock,** where they followed it through the jump as the plan had it. The owner wants the teleport to be a defence too.
- **Rejected:** a close-range teleporter without the long shot (nearly the stalker), a marksman without the teleport (nearly the gunship, and it loses the "no place on map feels safe" the owner likes), and two ships in its place (both overlaps, and a third Skarn ship in M11).

## Changed after the retest (owner, 2026-12-25)

- **Spots within the view:** all spots lay 750 px off, and "a lot of jumps are out of screen, especially when enemy jumps on top or bottom". The view is 1280 x 720 px.
- **The line stands still for 0.3 s,** where it had 0.25 s, since a round from above or below now arrives 0.23 s after the shot instead of 0.47 s. Every hull still has time for a dash after a reaction of 0.2 s.

## Changed after the first scripted flights

- **200 hull instead of 150:** with 150 it was often broken after a single shot.
- **The spot leads the ship:** at first it was placed round where the ship was as the mark appeared. A ship at full speed was then out of reach before the shot more often.

## Measured

Scripted pilots in Core with the autocannon and perfect aim, so a real one does worse; five starts each, 90 s at most. Hull lost on average, Easy / Normal / Hard, and fights won of five:

| Pilot | Balanced (100) | Heavy (180) | Fast (65) |
| --- | --- | --- | --- |
| Lies still, holds fire | broken in 18 / 15 / 11 s | broken in 26 / 19 / 18 s | broken in 15 / 10 / 9 s |
| Lies still, shields each shot, holds fire | broken in 35 / 36 / 22 s | broken in 53 / 54 / 32 s | broken in 26 / 26 / 18 s |
| Lies still, shields each shot, shoots | 30 / 30 / 60, wins all | 30 / 30 / 60, wins all | 30 / 30 / 60, wins all |
| Lies still, shoots | 60 / 92 / 100, wins 5 / 4 / 0 | 60 / 96 / 120, wins all | 60 / 65 / 65, wins 5 / 0 / 0 |
| Strafes from side to side, shoots | 6 / 36 / 30, wins all | 6 / 42 / 54, wins all | 0 / 18 / 0, wins all |
| Chases it, shoots | 42 / 60 / 60, wins all | 60 / 72 / 78, wins all | 48 / 55 / 54, wins 5 / 4 / 5 |
| Flies round the arena at full speed, shoots | 18 / 18 / 24, wins all | 42 / 96 / 84, wins all | 0 / 0 / 0, wins all |

**A missile on the mark** needs timing now: the blast missile launched as the mark appears hits about four times in ten from a still ship, where it hit at every landing with spots 750 px off, because it now flies past a near mark before the landing.

**Old enemies unchanged:** 576 scripted fights (every fixed fight of `main` with enemies, three levels, three hulls, four pilots; 781,326 steps) give the same result as on `main`.

## Open

- Lying still, shielding and shooting still wins with perfect aim, in about 12 s, at the cost of hull. The owner on the heavy hull: safe on Easy, "hits trading" on Hard, "overall ok".
- An early jump begins a new series, so missiles alone make it more aggressive: the chasing pilot with nothing but the blast missile loses every fight on Hard with the balanced and heavy hulls. The owner found missiles "well balanced".
- Mines are of no use against it (owner: "too hard to predict").

**Not yet in the mixes:** without a `cost` it is in no random or custom fight; that is task 7.

**Changed by 0063 (M11 task 7):** two marksmen that mark in the same step look for their spots from opposite sides of the ship.
