# 0007: Weapon data: kinds, slots, reload and energy

Date: 2026-12-04. Proposed by Claude in M3 task 1; open for the owner's review in that task's pull request.

- **One file, `game/data/weapons.json`:** a `weapons` list; each weapon has an `id` (the key ship data uses), a `name` for the screens, a `kind`, and one object named after its kind that holds its values. Parsed and checked by Core `WeaponCatalog` (decision 0004); a weapon whose kind object is missing or wrong fails with a message naming it.
- **Kinds are behavior, weapons are data:** `cannon` now (rounds that fly straight); `beam` and `missile` join in M3 tasks 2 and 3. A new weapon of an existing kind (a heavy cannon, a short beam) is a data edit only; a new kind needs Core code and tests.
- **Values per kind:** each kind says what reload and energy mean for it. A cannon has `reload` (seconds between shots), `energyPerShot`, `damage`, `roundSpeed` and `range` (the round lives range / roundSpeed seconds; the ship's velocity is added to the round's, so it reaches a little farther or shorter). A beam will draw energy per second while held, so one shared set of fields would not fit every kind.
- **Slots:** `ship.json` lists its weapons by id in `slots`, 2 to 4 (brief: 2 to 4 slots by hull), repeats allowed; the order is the order of the keys 1 to 4. A slot naming an unknown id fails at load. Each slot reloads on its own clock (brief: "each weapon keeps its own reload"). Until M3 task 4 adds selection, the first slot fires.
- **Energy:** a shot is paid from the shared bar when it fires; with less energy than its cost it does not fire (owner's answer for combined fire, applied to single fire too).
- **Starting values (autocannon):** reload 0.2 s, 2 energy per shot (10 per second, below the bar's recharge of 12, so the cannon alone never drains the bar; with the afterburner or a second weapon it does), damage 5, round speed 1100 px/s, range 1400 px. Practice drones have 30 hull points: 6 hits.
- **Rejected:** one flat record with every field optional (unclear which fields a kind uses, weaker checks); one file per weapon (more files, and ids taken from file names would be case-sensitive on Linux).
- **Revisit when:** weapons get upgrade levels or race variants (stage 2 and later): maybe a base weapon plus overrides.
