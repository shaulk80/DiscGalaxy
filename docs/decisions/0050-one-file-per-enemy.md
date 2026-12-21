# 0050: One data file per enemy

Date: 2026-12-21. Issue #98, agreed with the owner on 2026-12-21 together with #97 (0049). Replaces the single `enemies.json` of 0011; no value and no behavior changed. Claude proposed the details, open for the owner's review in this task's pull request.

- **Where:** `game/data/enemies/`, one file per enemy, named by its id (`brakk-mortar.json`). The file holds what the entry in the list held, `levels` included. A new enemy is a new file; no list names it.
- **The name must match the id:** otherwise the file is refused ("Enemy file pirat.json: 'id' is 'pirate', so the file must be named pirate.json."). So an enemy is found by its file, and two enemies cannot share an id.
- **Errors name the file:** "Enemy file brakk-mortar.json: 'mortar.range' must be a positive number.", where it was `enemies[3].mortar.range`. The names in `levels` follow: `levels.hard.gun.windUp`.
- **Order:** Core (`EnemyCatalog.Parse`) sorts the files by name, character by character, however the folder lists them. A random fight does not depend on it: it draws from the order of its own `kinds` in `fights.json` and looks an enemy up by its id.
- **Nothing changed in a fight:** the values of all six enemies at the three levels, and the random fight's draws for 2000 seeds, were written out by the old and the new code and were equal in every byte.
- **The exported game:** the export filter `data/*.json` also takes the files in subfolders. The game reads its enemies and fights as it starts, but only logs an error and still exits with 0, so the smoke test of `build.ps1` now also fails on an error in the log. That covers a file missing from the package.
- **Rejected:** a list of the files in an index file (one more place to forget); the id taken from the file name and left out of the file (the entry stays as it was, and a file copied for a new enemy with its old id is refused).
