# 0057: Choir cantors: a pair with a beam between them

Date: 2026-12-23. M11 task 3, following the ships and rules agreed in `docs/plan.md` (M11). The values are Claude's; the owner's hand test (`docs/manual/M11.md`, task 3) put the ship aside on 2026-12-24: it is not in the game, its code is on the branch `feat/m11-cantors`, and `docs/design-bank.md` says why and what would bring it back. First flown with a hull drawn in code and existing sounds; its sprite and sounds come in task 6.

- **The pair:** 100 hull each, 620 px/s. They part to two sides of the ship, 300 px off, so both are on the screen. Their line turns slowly round the ship. Near the wall it turns along the wall, so the wall is no safe place.
- **The beam:** once the ship is between them and they have rested, a thin line warns for 1 s, then the beam burns for 2.5 s at 24 damage a second. It is a line between the two ships: it moves as they move, and it hurts whatever part of the ship touches it.
- **Longer than one shield:** a shield is up for 1.5 s at most, so the shield takes a part of a burn and never all of it. Reflect does nothing to it.
- **While the beam is on they follow worse:** they match only a share of the ship's speed (`follow`), so flying across the line leaves it. Along the line does not.
- **Beat them:** break one, and the beam is gone; the last one has only a weak gun (two rounds of 5). Or keep an asteroid between them: a rock anywhere on the line puts the whole beam out, not only the part behind it. Other ships do not block it.
- **Partners in general:** the parts `sides` and `crossbeam` work for any enemy. Those without a partner pair up in the order of the fight; an odd one, or one whose partner breaks, goes to its `onMiss` phase.
- **What the pilot sees and hears:** the warning grows brighter until the burn. The ship's hit flash and sound come every 0.4 s of a burn, not every step. The result screen names "beam". Looks are in `game/data/art/crossbeam.json` (F9).
- **Levels:** only the rest before a beam and how well they follow change. Warning, burn, damage and width stay the same, so what the pilot learned holds.

| | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Rest before a beam, s (`restSeconds`) | 2.2 | 1.8 | 1.4 |
| Share of the ship's speed followed (`follow`) | 0.4 | 0.55 | 0.7 |

**Measured** with scripted flights in Core, against a simulated pilot with perfect aim, so a real one does worse:

| Balanced hull (100) | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Still, not shooting: hull gone after | 11 s | 11 s | 10 s |
| Still, shield only: hull gone after | 28 s | 26 s | 21 s |
| Dodging each beam, not shooting: hull lost in 60 s | 52 | 88 | gone after 24 s |
| Dodging and shooting: won in 11 to 12 s, hull lost | 10 | 10 | 19 |
| Still and shooting: won in 10 s, hull lost | 70 | 70 | 70 |

So standing still, the shield alone and dodging alone do not win; shooting one down while leaving the line does. The fast hull (65) loses when it stands still and shoots, and wins when it dodges (11 to 15 lost). Circling at full speed, the fast hull was not hit at any level; without shooting that wins nothing.

**Old enemies unchanged:** 1080 scripted fights (the 15 fights of `main` with fixed enemies, three levels, three hulls, four flights, firing and not; 1.4 million steps) give the same result as on `main`, step by step. The random and custom fights were not part of it.

- **Not yet in the mixes:** without a `cost` they are in no random or custom fight; that is task 7.
- **Rejected:** 75 hull (they broke too fast in the scripted fights); 330 px off (one of the two was partly off the screen); a rock that shadows only the part behind it (hard to read, and the agreed rule is that the rock beats the beam); more damage on Hard (the pilot could not see the difference).
- **Revisit when:** the hand test finds the beam too easy to leave or the pair broken before it matters, or circling in the fast hull is a boring sure win.
