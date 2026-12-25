# 0059: Skarn stalker: a cloak any enemy can wear, and an ambush out of it

Date: 2026-12-25. M11 task 4, following the ships and rules agreed in `docs/plan.md` (M11). The values are Claude's. The owner's hand tests on 2026-12-25: keep, with three changes; the retest with them was ok on every row, the fast hull on Hard "rewards good piloting" (`docs/manual/M11.md`, task 4). First flown with a hull drawn in code and existing sounds; its sprite and sounds come in task 6.

- **The cloak** is an object of its own in an enemy file (`cloak`), whatever the enemy's phases are. It comes on when it has recovered and the phase allows it, for 4 s at most. It goes off when its time is up, when a hit takes hull points, and in the same step in which a weapon or a signal starts to warn, so nothing attacks out of it. This is checked with every kind of weapon and with the raider's rush.
- **Cloaked,** only a faint shimmer shows: the outline with two brighter waves running round it (since 0062 no outline, but a slight blur of what lies behind). No missile locks on it. The tactical pause gives no mark and no arrow, and only counts it ("1 cloaked"). Rounds, beams, blasts, mines and bumps meet it as ever.
- **The stalker** has 130 hull. It circles 450 px off in plain sight while its cloak recovers, cloaks within 650 px, circles close round the ship for 2 s or more, then shows itself with a sound, a glow and a line, and fires five rounds of 8 damage 0.8 s later. It does this once for each time it cloaks. It holds its fire while an asteroid is in the way.
- **Levels:** how long the cloak takes to recover, 6, 5 and 4 s, and getting away in it on Normal and Hard (below). The warning, the shimmer and the damage stay the same.

## Changed after the hand test (owner, 2026-12-25)

- **A broken cloak does not stop the attack.** At first a hit that broke the cloak cost it that attack. Shooting in all directions then stopped all its attacks, most of all with the rapid cannon. Now it attacks from where it is, as when the cloak runs out.
- **It strikes from any side.** At first it flew to the ship's tail. The ship's guns turn, so the tail is no better than another side, and turning toward the shimmer kept it from striking. Now it comes out wherever its circle has taken it.
- **On Normal and Hard it also uses the cloak to get away** (`evade` in the `cloak`): it cloaks though the cloak has not recovered yet, when it notices a missile locked on it (0.6 and 0.3 s after the launch, as in 0043), or once it lost 35 or 25 hull points in plain sight since its last cloak ("sometimes projectiles as well"). Missiles then lose their lock and fly straight on; so they do whenever it cloaks on these levels. On Easy they follow it into the cloak, as agreed in the plan. The next ambush follows from there.
- **The counters:** it can get away once in 8 s (Normal) or 6 s (Hard), so bait it with one missile or a burst, then launch; and it cannot while it warns or fires, so the glow is the moment for a missile.

## Changed after the first scripted flights

- **A hit in the first 0.6 s hurts but does not break the cloak** (`settle`). Rounds already in flight broke it about 0.3 s after it came on.
- **It flies faster in its cloak** (`speed`): 860 px/s against 620 in plain sight, so it reaches a ship in flight and can still be chased.
- **It stays cloaked for 2 s at least** (`stalkSeconds`), so there is time to look for it.
- **It circles and cloaks nearer the ship** than at first (650 and 900 px). The screen shows about 640 px to each side and 360 px up and down, so the pilot hardly ever saw it vanish.
- **It stops turning 0.2 s before the burst** (`steady`), so the burst flies along the line. From the strike distance every hull still has time for a dash after a reaction of 0.2 s.

## Measured

Scripted pilots in Core with the autocannon and perfect aim, so a real one does worse; five starts each, 60 s at most. Hull lost on average, Easy / Hard, and fights won of five:

| Pilot | Balanced (100) | Heavy (180) | Fast (65) |
| --- | --- | --- | --- |
| Lies still, holds fire | broken in 22 / 18 s | broken in 39 / 31 s | broken in 14 / 12 s |
| Lies still, shoots it in plain sight | 40 / 80, wins all | 40 / 80, wins all | 40 / 65, wins 5 / 0 |
| The same, and shoots all round while it is cloaked | 40 / 80, wins all | 40 / 80, wins all | 40 / 65, wins 5 / 0 |
| Strafes from side to side, shoots it in plain sight | 2 / 5, wins all | 8 / 29, wins all | 6 / 16, wins all |
| Chases it while it shows | 24 / 62, wins 5 / 4 | 27 / 77, wins all | 40 / 55, wins 5 / 2 |
| Flies round the arena at full speed, shoots | 21 / 16, wins 4 / 5 | 43 / 66, wins all | 0 / 0, wins none |

**Missiles:** about nine in ten of those it gets away from miss. Share of all missiles that hit on Hard, without and with `evade`: the swarm missiles of a pilot who lies still 84%, now 55%; of one who chases it 76%, now 65%. The blast missile hardly changes (71%, now 69%, for the chase): most of these hit during the warning and the burst. Shorter cooldowns (4 s on Hard) did not help: more escapes mean more attacks and with them more openings, and 79 to 81% of the swarm missiles of a strafing pilot hit.

**Old enemies unchanged:** 540 scripted fights (every fixed fight of `main` with enemies, three levels, three hulls, four pilots; 757,269 steps) give the same result as on `main`.

## Open

- A fast hull that only runs at full speed is never caught, but does not win either. The owner's test: ok.
- A mender's link would give a cloaked patient away. No fight pairs them; look at it when a mix does.
- The marksman (task 5) may use the same cloak or `evade`; the plan's rule that a locked missile follows holds for enemies without `evade`.

**Not yet in the mixes:** without a `cost` it is in no random or custom fight; that is task 7.
