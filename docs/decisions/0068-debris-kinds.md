# 0068: Kinds of debris: rock, ice, wreckage and cargo, with sprites

Date: 2026-12-28. M12 task 2a, the owner's wish from the hand test of task 2 (`docs/manual/M12.md`). The owner chose: compact pieces and long ones, the long ones as rows of circles; asteroid chips, ship wreckage, cargo and trash, and ice; sizes from 8 to 45 px in radius with a few big wrecks; rendered sprites. Claude proposed the details below; the owner's hand test passed on 2026-12-28. Changes the debris field of 0067.

- **Where:** `game/data/debris.json` holds the kinds; an arena's file lists its pieces under `debris`, each with a `kind`, a place, an `angle` in degrees and a `scale`. The list may be left out. Round asteroids stay in `asteroids`.
- **A kind** has an `outline`, which its sprite is cut to, and `circles`, which the rules use. A compact piece has one circle, a long one a row of up to seven. A test holds the two within 10 px of each other at full size, so what is bumped is what is seen.
- **Rules:** none is new. Ships, shots, beams, missiles, branches, mines and teleports ask the arena for its `Obstacles` and do not know a rock from a wreck. In the asteroid field, 138 scripted fights (every fight, each level, a still and a flying ship) equal `main` step by step.
- **Enemies steer around a long piece as one circle** (`Detours`), while bumps and shots use the exact ones. With a row of circles to steer around they hung in the notch between two of them for up to 55 s.
- **The field:** 84 things instead of 70 rocks: 16 of the old round rocks and 68 pieces of 12 kinds, drawn by a script once and then written down. Four are big wrecks, 180 to 280 px long: landmarks and cover. Wreckage and cargo lie around the wrecks, ice in the north and the south-east, rock elsewhere. No long piece lies within 600 px of the start.
- **Gaps:** the gunship, the widest enemy, fits between any two things and between them and the wall, whichever way a long one lies (a test guards it). The narrowest gaps are 235 px; they were 345.
- **A wreck is cover, not a hiding place:** a test puts a still ship on both sides of each wreck, and every enemy still hits it.
- **The smallest pieces are 17 px in radius for now.** The bits of 8 to 15 px come with task 2b, loose from the start: fixed ones caught in the notches of enemy hulls for up to a minute (rocket boat, stalker, verger, menders), and a pebble that stops a ship dead feels wrong.
- **Looks:** a sprite per kind, drawn at 70% brightness (`game/data/art/debris.json`, F9 reloads it), so debris stays behind the ships and drones. The sprites are imported with mipmaps, since small pieces are drawn far below their size. In the raw renders of the two big wrecks and the wing, the pure black of their holes was painted over with very dark steel (the fit check takes black for unpainted); a new render brings it back. No piece has red lines or lights: those are enemy warnings.
- **Cost:** a step of a fight in the debris field takes about 0.1 ms on average.

## Rejected

- True outlines for debris, as ships have: shots, beams, steering and teleports would all need new rules.
- Small bits close around the wrecks, with enemies steering around the whole heap: enemies that came inside it still got stuck.
- Letting enemies fly through small bits that stop the player: unfair, and gone again with 2b.

**Revisit when:** debris should move (task 2b), break up, or lie in another arena.
