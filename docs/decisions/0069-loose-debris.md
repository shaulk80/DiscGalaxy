# 0069: Loose debris: small pieces move when bumped, shot or caught in a blast

Date: 2026-12-28, heavy pieces 2026-12-30. M12 task 2b, the owner's wish from the hand test of task 2 (`docs/manual/M12.md`). The owner chose: pieces up to 26 px in radius are loose; a bumped piece drifts, slows down and stays where it stops; loose pieces stop shots and are pushed by hits and blasts; a bump slows a ship by the piece's size, heavy ships less, with no damage. After the first hand test (2026-12-30) the owner asked for heavy pieces: a rock beside a loose one must not be immovable, but nearly stop the ship and start to move slowly. Claude proposed the details below; the second hand test (2026-12-30) passed but for the turning of long pieces, which was changed and passed the same day. Then the owner chose that a thrown branch sweeps light pieces aside, which passed too. Changes the debris field of 0068.

- **Where:** a `loose` object in the arena's file: the size threshold, the mass of a piece of that size, drag, top speed, spin, how hard hits and blasts push, how hard a branch does, and under `heavy` the size threshold and mass of the heavy ones. Without it all debris is fixed, so the asteroid field is unchanged: 138 scripted fights (every fight, each level, a still and a flying ship) equal `main` step by step.
- **Only pieces listed under `debris` can be loose.** Round asteroids are shaded for a light that does not turn, so the seven small ones of the debris field became chips and ore of the same size at the same places, and with the heavy pieces the other nine became chips, ore and ice.
- **The field:** 99 light pieces: 36 of those that were there and 63 new bits of 8 to 15 px, most of them close around the wrecks, wings and engines, the rest at the big splinters and ice. 39 heavy pieces of 28 to 72 px. Nine stay fixed, all of 84 px and more: the four wrecks, the big engine and wing, three long splinters.
- **Heavy pieces** (over 26, up to 75 px) weigh 15 balanced hulls at 75 px, less by the square of their size: 30 px about 2.4, which leaves the balanced hull about 15% of its speed and drifts off at about a third of it; a container of 60 px throws it back a little. The jump in mass at 26 px is there because the light ones stay as they were in the first hand test, and in the second the owner found the step right. No piece is between 72 and 84 px, so a loose and a fixed one do not look alike.
- **A heavy piece is an obstacle where it lies now:** enemies steer around it, take it for cover and do not land on it, branches and mines treat it as a rock, as before. Bumped, it gives way to them by its mass. The test for caught enemies now allows one that gets along: a verger pushes a plate ahead of it for up to 3 s.
- **A heavy piece and the ship share an overlap by mass,** so pressed against a wreck it holds the ship off. It keeps the circles of its kind, so a long one is bumped where it is seen.
- **A long heavy piece turns like a rod** by where it is pushed and how hard; an end gives way more easily than the middle. At first it turned in step with its drift, like the round ones, which drift too slowly for that: thrust against an end turned it by 6 to 11 degrees in 2 s.
- **Shots hardly move heavy pieces,** since hits and blasts push by mass.
- **For the rules a light piece is one circle.** A loose piece bounces off fixed debris, the wall and other pieces. Every other piece turns the other way.
- **Bumps** of light pieces split the speed by mass, as with drones and enemies. A 26 px piece weighs 0.15 of the balanced hull, smaller ones less by the square of their size: 26 px costs the balanced hull about 15% of its speed, 10 px about 3%. The hulls got a `mass` for this (balanced 1, heavy 2, fast 0.7); bumps with enemies and drones do not ask for it, so those are as before. Enemies use the mass they have.
- **A light piece pressed against a rock or a wreck gives way to the ship,** which slides over it. If the ship were pushed out of the overlap too, a pinned piece would hold it off.
- **Enemies ignore light pieces** when they steer, pick a goal, look for a clear line of fire or land from a teleport: they fly through and sweep them aside. That removes the catching of 0068: no enemy lies against a rock for more than 2 s (test).
- **A thrown branch sweeps light pieces aside and flies on** (`branchPush`: they leave it at 0.4 of its speed). One that turned back at every bit would hardly ever reach the ship, and one that passed over them without a trace looked odd. The branch in the verger's hand does not sweep; its hull bumps what it flies into. Creeping mines pass over light pieces.
- **Cost:** a step in the debris field takes about 0.10 ms on average instead of 0.07. Each piece is drawn once and then only moved.

## Rejected

- Drifting on without slowing down: the field gets busier the longer a fight lasts.
- Returning to the old place, as drones do: looks less natural.
- Loose pieces as targets of the fight: they would count for winning, locks and pause marks.

**Revisit when:** debris should break up or do damage, or another arena gets loose pieces.
