# 0056: Choir minelayer: mines that show their ring and creep to the ship

Date: 2026-12-23. M11 task 2, following the ships and rules agreed in `docs/plan.md` (M11). The values are Claude's. The owner's hand tests on 2026-12-23: keep, with one change, a ship close behind the layer must not be safe (`docs/manual/M11.md`, task 2). First flown with a hull drawn in code and existing sounds; its sprite and sounds come in task 6.

- **The ship:** 130 hull, 500 px/s, circles the ship 420 px off and never stops for its wind-up, so each string of three mines lies along its circle. The mines are its only weapon. It lays within 900 px of the ship, wherever its nose points.
- **The mines:** armed as they are laid, they creep toward the ship, sliding around asteroids. They go off 70 px from the hull, or from the raised shield's ring, for 18 damage, and by themselves after 14 s. The blast reaches 100 px, so one that runs out of time close by still hurts.
- **No safe place behind the layer (owner):** mines are armed as they are laid, so one laid near the ship goes off at once and a ship that follows close flies into them. The 0.5 s glow before a string and the ring are the warning: back off, steer round, shoot them or raise the shield. The first version armed after 1 s, and a ship held up to about 110 px behind the layer lost nothing in 10 s at any level. Going off at once only when laid within the ring still left a safe gap just outside it, and so did 0.3 s of arming. Now following closer than about 200 px costs hull; from about 240 px off the ship is nearly safe again and has time to steer.
- **Only the ship is hurt:** a mine's blast spares the enemies and the other mines. The reflecting shield takes the blast and sends nothing back.
- **Every weapon shoots them:** they stand behind the enemies for rounds, blasts, beams and the ship's own mines, as missiles do (`MissileScreen`, decision 0047). 4 hull points, one autocannon round. Missiles do not lock them, and a fight is won with mines still out.
- **Cap:** no string starts if it would pass the cap, so the arena never fills up. Mines of a broken layer stay until they run out.
- **What the pilot sees:** a dark body with four red spikes, unlike the ship's magenta studded disc. The trigger ring always shows and flashes with each blink. A mine with time to arm (`armSeconds` in the enemy file, now 0) would show a faint ring and a closing arc meanwhile. The values are in `game/data/art/hostile-mine.json` (F9).
- **Levels:** only how fast it lays, how fast mines creep and the cap change. The wind-up, the ring and the damage stay the same, so what the pilot learned holds.

| | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Seconds between strings (`cooldown`) | 1.6 | 1.2 | 0.8 |
| Creep, px/s | 60 | 75 | 90 |
| Most mines out | 9 | 12 | 15 |

**Measured** with scripted flights in Core, the autocannon in every slot, against a simulated pilot with perfect aim, so a real one does worse:

| Balanced hull (100) | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Still, not shooting: hull gone after | 12 s | 10 s | 9 s |
| Still, shield only: hull gone after | 15 s | 14 s | 10 s |
| Chase and shoot only the layer: hull lost by the win at about 10 s | 144 | 149 | 176 |
| Chase, shooting mines on the way: won in 13 to 14 s, hull lost | 72 | 68 | 81 |

So a chase must deal with the mines: with the balanced hull, one that ignores them loses the ship at every level and one that shoots them on the way wins. The heavy hull (180) wins either way (95 to 153 lost, or about 20); the fast hull (65) wins on Easy and Normal shooting mines (50 and 45 lost) but not on Hard (86), where it needs more distance or its shield, which the script does not use. Standing still or the shield alone do not work. Standing still with perfect aim at the layer also wins (about 8 s; on Hard 32 lost with the balanced hull, 54 heavy, 36 fast); with 100 hull it took 6 s, which is why it has 130.

**Old enemies unchanged:** 1152 scripted fights (every fight of `main`, three levels, three hulls, four flights, firing and not; 3.9 million steps) give the same result as on `main`.

- **Not yet in the mixes:** without a `cost` it is in no random or custom fight; that is task 7.
- **Rejected:** any time to arm (see above); mines as enemies of their own (they would count for winning, lock missiles and fill the enemy list); mines that hurt enemies (agreed rule); a stop to lay (they would lie in a heap); more damage on Hard (the pilot could not see the difference).
- **Revisit when:** the hand test finds the creep too slow to matter or the field too dense, the fast hull has no fair way to win on Hard, or the cantors (task 3) make the pair unfair together.
