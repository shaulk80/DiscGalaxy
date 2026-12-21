# 0042: Difficulty levels as overrides in each enemy's data

Date: 2026-12-19. M9 task 4, following the ground rules and the owner's answers of 2026-12-18 in `docs/plan.md` (M9). Claude proposed the format and the first values, open for the owner's review in this task's pull request.

- **Easy is the enemy's own entry:** the values in `enemies.json` are the ones at Easy, today's play. An enemy may have an object `levels` with `normal` and `hard`, each holding only the values that differ. An enemy without it fights the same at every level.
- **Laid out like the enemy:** a change sits where the value sits in the enemy, such as `"hard": { "gun": { "windUp": 0.3 } }`. Phases are a list, so a level names the phase: `"phases": { "regroup": { "regroup": { "waitSeconds": 2 } } }`. A level cannot add or remove phases.
- **Each level starts from Easy:** Hard does not build on Normal, so a level is read without looking at another one; a value that both change is written twice.
- **Checked at load, every level:** the changed enemy passes the same checks as the enemy itself, and errors name the level (`'enemies[0].levels.hard.gun.windUp' must be a positive number.`). A name an enemy does not have is refused, so a misspelled value is not silently ignored.
- **The same at every level:** `hull` and `hullPoints` (plan), and also `id`, `name` and `cost`, so one seed draws the same random fight at every level.
- **Aim lead:** an enemy may have `aimLead`, 0 to 1: the share of the ship's motion it aims ahead for, with its gun and in a rush. 1 (left out) is today's perfect lead; 0 aims at where the ship is. No enemy uses it yet: Easy has the perfect lead and Easy does not change in M9, so a harder level cannot lead better. M13 decides whether Easy gets a smaller one.
- **First values, for M13 to tune:** only the warning before an attack and the waits between attacks (Easy / Normal / Hard, in seconds). Pirate: wind-up 0.5 / 0.4 / 0.3, longest wait for the swarm 4 / 3 / 2. Gunship: wind-up 1.2 / 1.0 / 0.8, cooldown 2.5 / 2.1 / 1.7. Raider: signal 1.0 / 0.8 / 0.6, hold 2.5 / 2.0 / 1.5, hold after a miss 0.8 / 0.6 / 0.4.
- **Loadout screen:** three buttons under "Difficulty", right of the weapon slots, so the screen does not grow taller. The pick starts as Easy and holds for the session, like the fight and the hangar.
- **Rejected:** a file per level (the same enemy in three places); factors per level, such as "wind-up x 0.8" for all enemies (the plan wants values per enemy, and a factor hides the number that is played); `aimLead` on the gun (the raider has none, and a turret shares that object).
- **Revisit when:** a hull gets a fourth slot (no room beside it for the difficulty), or M13 wants a level to change an enemy's phases themselves.
- **Changed by 0050 (issue #98):** each enemy has its own file, so errors name the file and `levels.hard.gun.windUp`, without `enemies[0]`.
