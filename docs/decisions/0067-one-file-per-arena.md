# 0067: One data file per arena, an arena picker and the debris field

Date: 2026-12-28. M12 task 2. The file per arena, the picker under Difficulty and the debris field ("many small rocks, today's rules") were agreed with the owner in `docs/plan.md` (M12); Claude proposed the details below; the owner's hand test passed on 2026-12-28 (`docs/manual/M12.md`, task 2). Replaces the single `arena.json` of 0006.

- **Where:** `game/data/arenas/`, one file per arena, named by its `id`, with a `name` for the screen; the rest is what `arena.json` held. As with the enemies (0050), a file whose name does not match its id is refused and errors name the file ("Arena file debris-field.json: 'radius' must be a positive number."). Both folders are read by the same Core code (`DataFolder`).
- **The asteroid field is unchanged:** its file is `arena.json` with `id` and `name` added, and no rule of the fight changed.
- **Order:** the arenas are offered in the order of their files' names; the first, the asteroid field, is the one a session starts with. A test guards that a new file does not take its place.
- **Picker:** a line "Arena" under "Difficulty" with a button per arena. The pick holds for the session and for every fight, the training and the drawn ones included. The names of both lines moved from above their buttons to the left of them: a second heading pushed Back off the 720 px screen. There is room for the four arenas of M12 (`LoadoutRoomCheck`).
- **Any fight, any arena:** the fights are checked against every arena when they are read, so a start on a rock is refused, naming the arena ("... (Arena 'debris-field'.)").
- **Every arena has its own drones, pickups and portal:** they are written out in each file, so the planet and the star can move them. The debris field has those of the asteroid field at the same places. A fight must bring the same ships in every arena, because its preview does not ask for the arena; a test guards this.
- **Debris field:** 70 rocks of 18 to 45 px radius (the asteroid field: 15 of 60 to 140), drawn once by a script and then written down, so the field is the same every fight. At least 345 px lie between two rocks: the gunship, the widest enemy at 224 px, needs 60 px of clearance on each side to fly straight on.
- **Enemies in the debris:** in scripted fights of 40 s against a still and a circling ship, with every single enemy and mix on Easy and Hard, they did about as much damage to a still ship as in the asteroid field, and none lay against a rock for longer than 1.1 s.
- **Cost of drawing:** in the busiest moment (`BurstLoadCheck`) a frame takes about 9 ms instead of 7; 60 frames a second allow 16.7.

## Rejected

- Shared drones, pickups and portal in a file of their own: less to write twice, but a planet or a star would need exceptions.
- An `order` in each file: one more value to keep unique, while the names sort as the plan lists the arenas.
- Rocks drawn anew for each fight: a fight could not be learned, and every draw would need checks for clear starts.

**Revisit when:** the arenas' order should differ from their names, or a fight should bring different ships in some arena.
