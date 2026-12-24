# 0058: Choir verger: a spinning branch that strikes twice and reflects

Date: 2026-12-24. M11 task 3, in place of the cantors (0057, `docs/design-bank.md`). The ship is the owner's idea; the owner agreed to the guard, the mirror rule and the name. The throw (task 3a) and the guard with its mirror (task 3b) are built, see "Built" below. The values are Claude's starting points, and the rules marked "proposed" were in the same proposal without a word against them: settle them in the playtest.

A verger is a church officer who carries a rod; the word comes from the Latin *virga*, "branch".

## Agreed

- **The ship (owner):** medium armor. It tries to hold mid-range from the player's ship. Its only weapon is a spinning energy branch.
- **The throw (owner):** the branch flies out a certain distance and comes back like a boomerang, so it can hit the ship twice. It turns back when it hits an asteroid.
- **What it does to shots (owner):** cannon rounds are reflected by the angle at which they hit, not always straight at the player. Missiles and mines are destroyed. Beams are stopped.
- **The guard:** between throws the branch spins in front of the ship and does the same to shots. Without it the fast hull would win from far off, as it did against the cantors (the autocannon reaches 1400 px). While the branch is away the ship is open, and its flanks and back always are.
- **The mirror:** the branch reflects like a slightly curved mirror that faces the round. A round that meets its middle goes back the way it came; the nearer the rim, the more it glances off to that side, up to about 25 degrees off the way back.
- **Beat it:** bait a throw, dodge or shield it, shoot while the branch is away, and be gone before the next throw (owner); or get round the guard to its flank.

## Why not a real blade or a round disc

A rough simulation outside the game: autocannon from two pods 18 px off the middle, a branch of 42 px radius thrown and coming back, 350 to 650 px between the ships, a target circle of 30 px. Share of the reflected rounds that hit the player's ship:

| Reflection | Standing still | Strafing at 200 px/s | Strafing at 450 px/s |
| --- | --- | --- | --- |
| Real spinning blade, any angle | 26 to 31% | 6 to 7% | 0 to 8% |
| Round disc | 1 to 3% | 7 to 17% | 8 to 12% |
| Curved mirror, 25 degrees at the rim | 25 to 49% | 27 to 56% | 0% |

The blade's angle at the moment of a hit cannot be read by the pilot. The disc hardly punishes the pilot who stands still and shoots, which is the point of the ship. The mirror does, and lets one who moves fast go free. The simulation left out the guard and the verger's own flight: measure again in Core.

## Proposed

- **Values:** 140 hull, 540 px/s (the balanced hull flies 600, the fast one 780), keeps about 450 px off, throws within about 600 px, branch radius about 42 px, reach about 650 px, about 1 s out and 1 s back. Damage per pass is open; start near 18, as a mine.
- **The time that counts is from throw to throw.** The player's shield is back 4 s after it goes up (1.5 s up, 2.5 s cooldown, decision 0045). Easy about 4.5 s, so a held shield is always back; Normal 3.5 s and Hard 2.8 s, so it is not (owner: on Normal and Hard faster than the shield). Do not set this from the cooldown alone: the flight takes about 2 s of it.
- **Signals:** a glow and a thin line along the path before the throw. The branch slows at the far end, hangs for a moment, then flies back to where the verger is then.
- **Damage:** at most once on the way out and once on the way back, not in every step. A raised shield takes a pass at the usual price and the branch flies on.
- **Asteroids:** it throws only with a clear line. A rock sends the branch home early, so cover also shortens the opening.
- **Reflected rounds:** they keep their damage, become hostile and hurt only the player. The result screen names them "your own rounds".
- **Reflect (fast hull, F):** sends the branch home early. A round reflected by both sides must not grow without end (Reflect doubles the damage each time).
- **Missiles and mines:** gone without a blast. A siege shell is destroyed on contact, but the pilot can still detonate it beside the ship, and its blast is not stopped by the branch.
- **Choir mines:** the branch passes over them.

## Where it fits in Core

- `MissileScreen.Behind` puts hostile missiles and mines behind the fight's targets, so that every weapon meets them. The branch could stand in the same list, thrown or held, as one that never breaks.
- `RoundFlight` moves the player's rounds and is where a round would bounce; the round then joins `Fight.HostileRounds`. `ReflectParameters.Bounced` is the same thing the other way round.
- `IFiringCycle` and `GunState` give the glow, the throw and the cooldown, as for the minelayer (`LayerParameters`); the next throw also has to wait for the branch to be back.
- `StandoffPart` holds a distance but stops there, as the slow gunship does; `SkirmishPart` keeps moving. Look at both before writing a new part.
- The branch's look goes to `game/data/art/`, one file (decision 0049).

## Two pull requests

1. The ship, the throw and the return, with damage, asteroids and the shield. Playtest: is it fun to dodge, and is a second hit fair?
2. The guard, the mirror, and what happens to missiles, mines, beams and shells. Playtest: is shooting without thinking punished, and does a reflected round feel fair? Then keep, change or drop.

## Built: the throw (task 3a, 2026-12-24)

An enemy file can name a `thrower` (`ThrowerParameters`) and a phase part `throw` (`ThrowPart`, flown by `ThrowPilot`); `HostileBranchFlight` flies the branches in the fight step. The look is `game/data/art/hostile-branch.json`. Values as proposed, except the following. In 3a shots still pass through the branch, and there is no guard.

- **It stops to throw and holds its line.** In the first try the nose followed the ship until the throw, so a pilot had only the branch's own flight to get away, about 0.45 s: scripted ships that dodged were still hit by 56 of 65 throws (balanced hull) and 61 of 64 (heavy). Now the wind-up is 0.8 s, the verger stops for it, and for the last 0.4 s (`steady`) it does not turn, so the line stays where the branch will fly. The same pilots are hit by 0 to 3 throws of 65.
- **The heavy hull cannot leave the line from rest with its side engines** (about 60 px of the 100 it needs). It needs a dash (140 px), the shield, or to be moving already.
- **It slides at 100 px/s between throws.** At 160 px/s it had moved so far by the time the branch turned that the way back missed a ship that stayed still. Now most ways back hit it too.
- **The branch does not take the verger's speed with it,** so the line is true.
- **A second hit needs a second approach.** The branch hits as it comes to the ship, once out and once back. When it turns while it touches the ship (at the end of its reach, or on a rock beside the ship), it does not hit twice at one spot.
- **On its way back it slides round asteroids,** or it might never be back. The wall turns it back as a rock does. When the verger breaks, its branch is gone.
- **Reflect:** a branch on its way out turns home; one on its way back passes without harm.
- **A ship that comes within 220 px** makes the verger turn and fly off, which shows its back. It has no engine that pushes backwards. (Changed after the playtest, see below.)

Measured in Core with scripted flights of 60 s from five starts, all three hulls: throw to throw 4.5 s, 3.5 s and 2.8 to 2.9 s (Easy, Normal, Hard). A ship that circles the verger without change is hit by at least four throws in five, since it aims ahead. A ship that keeps flying at full speed round the arena is seldom thrown at (balanced and fast hull): the verger is slower. A ship that flies straight at it and shoots breaks it about 7 s after the start, after one or two throws; the guard of 3b is meant to change that. The old enemies fly and fight as on `main`, step for step (189 flights).

## After the first playtest (2026-12-24)

The owner keeps the throw: dodging works, a second hit is fair, circling is not safe. Two changes:

- **Point blank is no safe place.** It fled from a ship within 220 px even when it could throw, so a ship that stayed close was never thrown at again: one throw in 40 s in scripted flights, with every hull and level. Now it flies off only while its next throw is farther off than half a turn takes (about 1 s); then it turns round and throws at any distance. The same flights now meet a throw every 4.4, 3.3 and 2.9 s (Easy, Normal, Hard).
- **The line must be clear for the whole branch.** It looked along a line without width, so the rim (42 px) caught on asteroids beside it: 11 to 34% of the throws at a still ship beside an asteroid. It now checks the branch's width, to the ship and to the point it aims at, from where it will have come to rest. Now it is 0 to 0.4%. An asteroid delays its first throw by 5 s at most in these flights, so it is no hiding place for a ship that lies still.

A pilot who stays at point blank and shoots still breaks it in 6 to 10 s and takes about two hits. For 3b: while it flies off, its back is open even when the branch is back in its hand, so decide then whether it should face the ship behind its guard instead.

The retest on 2026-12-24 was ok on every row, a throw at point blank included: it is fair.

## Built: the guard and the mirror (task 3b, 2026-12-24)

The `thrower` object has a `mirror` (`MirrorParameters`: `rimAngle` 0.44, which is 25 degrees, and `roundSeconds` 1.3). `BranchScreen` is the branch as the ship's weapons meet it, thrown or held; `ShotImpacts` finds it like a target or an asteroid, so rounds, beams, missiles and shells share one rule. It is not in the target list as proposed: there it would have set off mines and taken blasts.

- **The guard is the same circle at the nose** (42 px, 54 px ahead of the center) from the start of the fight, through the wind-up until the throw, and from the moment the branch is back. It covers shots at its center from up to about 50 degrees off the nose. Held, it is drawn dimmer (`heldStrength` in `hostile-branch.json`) and grows to full through the wind-up. Touching the held branch does no harm.
- **The thrown branch does the same to shots.** Whoever shoots along the line of the throw meets it: step out of the line first, then the way to the verger is free while the branch is behind you.
- **A reflected round flies 1.3 s more,** whatever it had left, so one shot from far off comes back too. It keeps its speed and damage. The result screen lists "Choir verger, your own rounds".
- **A shot fired from inside the circle, away from its middle, leaves it,** so a pilot the branch passes over can shoot out of it.
- **Mines:** the branch destroys one it touches, and the verger does not set off a mine that lies behind its branch. A mine at its flank goes off. Blasts pass the branch, a siege shell detonated beside it too. So does a ramming ship.
- **Reflect:** a reflected round that Reflect returns grows neither faster nor stronger. The guard may send it back once more.
- **Sounds are borrowed** until task 6: Reflect's for a round, the shield's for the rest.
- **Its flight is unchanged.** It still turns away from a ship within 220 px right after a throw. By the time the branch is back that is over on Normal and Hard; on Easy its back stays open for about half a second more.

Measured in Core with scripted pilots, all three hulls and levels, five starts each, with the autocannon alone:

| Pilot | Result |
| --- | --- |
| Lies still, shoots all the time | Loses all 45 fights in 6 to 12 s; 36 to 60% of the reflected rounds hit it |
| Flies away and shoots back | Wins 8 of 45 in 60 s, 6 of them in the heavy hull; the fast hull wins none |
| Dodges, shoots only past the thrown branch | Wins 43 of 45, in 36 to 52 s on average |
| Strafes from side to side, shoots all the time | Wins 43 of 45 in 19 to 35 s, for about a fifth to three fifths of its hull; 3 to 22% of the reflected rounds hit it |
| Stays at point blank, shoots only past the branch | Wins 36 of 45 in 10 to 17 s, after two to four hits of the branch |

Other weapons were flown on Normal only: the beam, the wide beam and the pulse beam win at point blank when they wait for the opening, and held down all the time only the pulse beam does.

Open for the playtest: strafing with the trigger held is quicker than waiting for the opening. And swarm missiles fired while flying away won all five fights on Normal (31 s), the heavy autocannon four of five (41 s): the way out that sank the cantors (0057).

## After the playtest of 3b (2026-12-24)

The owner keeps the verger. The guard is not pointless against strafing: that works, but is easier said than done. On Hard its flank cannot be reached. Flying away with missiles is safe, as in many other fights; the owner suggested a smarter enemy on the harder levels that meets missiles with its branch. Built so:

- **On Normal and Hard it turns the branch in its hand to a missile locked on it** (`missileReaction` of the `throw` part, 0.6 and 0.3 s after the launch, the gunship's values, 0043). Easy does not react. It flies on the same way meanwhile, and a throw that is due or winding up comes first, so one missile after another neither holds it off nor keeps it from throwing.
- **It does not throw the branch at missiles.** More than nine in ten of the swarm missiles fired in flight hit while the branch was in its hand, about 120 degrees off the nose: they flew round the guard. A throw needs 0.8 s of wind-up, meets one of the four, and opens the guard to the rest.
- **The counters:** missiles while the branch is out, as with every weapon; a launch from so near that it arrives before the verger notices; a missile without a lock.

Scripted pilots again, fights won of five while flying away and firing, before and after:

| Weapon and hull | Normal | Hard |
| --- | --- | --- |
| Swarm missiles, balanced | 5, now 2 | 5, now 1 |
| Swarm missiles, heavy | 5, now 4 (20 s, now 43 s) | 5, now 2 |
| Blast missile, balanced | 1, now 1 | 1, now 0 |

A pilot who strafes and fires missiles still wins all of them, in 26 to 44 s. The heavy autocannon fired while flying away is unchanged.

**Revisit when:** the mixes of task 7 pair it with the minelayer, or the owner finds the turn to a missile hard to see.
