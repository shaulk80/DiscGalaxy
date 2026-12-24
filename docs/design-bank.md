# DiscGalaxy: design bank

Ship designs with potential that are not in the game for now (owner's idea, 2026-12-24). Look here first when a faction, an arena or a boss needs a ship. Each entry says why it was put aside and what would bring it back. When a design is taken up, move it to `docs/plan.md` and leave one line here with its decision.

| Design | Faction | State | Waits for |
| --- | --- | --- | --- |
| Cantors, a pair with a beam between them | Choir | Built and flown | Arenas with corners or tight cover; a big slow ship to fight |
| Rammer | Brakk | On paper; a ram was flown on the raider | A way to make a miss cost the player something |
| Drone boat | Pirates or Vessk | On paper | A fight that needs targets which keep coming |

## Choir cantors

**Idea:** two ships take opposite sides of the player and burn a beam between them, after a thin warning line. An asteroid on the line puts the beam out. Rules and measurements: decision 0057. Code, data and tests: branch `feat/m11-cantors`, not merged (last there: 2026-12-24). Hand test: `docs/manual/M11.md`, task 3.

**Put aside:** 2026-12-24, by the owner after the hand test: very cool looking, but too unreliable against the player's present hulls.

**Pros**
- Looks great, and the warning, the burn and the way out are clear.
- Position matters: no other enemy makes a dangerous line out of where its two ships are.
- Can be great against a big slow ship, if the pair has proper cover (owner).

**Cons**
- Fast and balanced hulls outrun the pair and shoot it from a distance.
- A slow hull can hug an asteroid, circle it in the pair's rhythm and shoot them meanwhile.
- The round arena has no corners to pin a ship in.
- The beam misses a fast hull that hugs the wall: the pair keeps 44 px off the wall, so the line passes just inside the narrow hull.

**To bring it back**
- An arena with corners, corridors or dense cover (the owner plans some), or a big slow ship as their target.
- The last one alone gets a mid-range beam in place of its weak gun: weaker and shorter than the pair's, but still dangerous (owner).
- Close the gap at the wall: let the pair touch the wall, or let the beam reach past both ships to it.

## Brakk rammer

**Idea:** its nose glows, a line shows its path, then it charges straight at high speed and cannot turn. A hit does about 30 damage and knocks the ship away; after a miss it drifts for about 2 s. Its prow is shielded, its back is open.

**Put aside:** twice. The Rustborn raider first had a ram; it did not feel impactful, and a discharge replaced it (decisions 0014, 0015). The Brakk rammer was proposed for M10 and dropped before it was built, because the raider's ram "wasn't dangerous at all, too easy to dodge" (owner, 2026-12-20). The mortar took its place (0046).

**Pros**
- Easy to read: one line, one moment to dodge.
- Punishes standing still.
- A miss gives the player a clear opening at its back.

**Cons**
- One sideways dash beats it every time: in the Core runs of 0015 a late dash dodged every rush, with the ram as with the discharge.
- A charge that cannot turn is easier to dodge than the raider's, which could.
- The raider already has the rush, and the player's heavy hull has Ram (0034).

**To bring it back**
- Narrow arenas where there is little room to step aside.
- A miss that still matters: it breaks asteroids and throws the pieces, leaves a burning trail, or bounces off the wall into a second charge.
- A partner that pins the ship, such as the mortar or the minelayer; or a boss, for which one charge is only a part of the fight.

## Drone boat

**Idea:** a boat whose weapon is small attack drones: it launches them, keeps its distance and replaces the ones it loses.

**Put aside:** never built. Suggested for M10 as an alternative, then kept as plan B for the pirate rocket boat, which passed its playtest (decision 0047).

**Pros**
- A choice of targets: clear the drones or chase the boat.
- Gives blasts, swarm missiles and the wide beam something to do through the whole fight.
- Fits the Vessk, whose fighting style in the brief is hired drone swarms.

**Cons**
- Close to what is there: the pirate swarm (many small ships) and the rocket boat (shoot down what it launches, then chase it).
- Fights can drag if the drones come back faster than the player can break them, so it needs a cap and a pause between launches.
- Many small ships are hard to read, more so in mixed fights.

**To bring it back**
- The Vessk (stage 3), or a boss that launches them.
- Drones that do something pirates do not: guard the boat, latch on and drain energy, or form a line or a ring.
