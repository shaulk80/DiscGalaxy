# 0053: Custom fight: the player's own lineup, random starts

Date: 2026-12-22. M10 task 5b, the owner's idea of 2026-12-21 (`docs/manual/M10.md`): a random fight may never bring the lineup one wants to test, such as gunship with mortar. Limits as proposed in `docs/plan.md`; Claude chose the starting lineup and the row spacing. The owner's hand test on 2026-12-22: ok, with two changes: an empty lineup is allowed, and gunships keep off each other (decision 0054).

- **Where:** "Custom" under "Random mix"; the group's heading is now "Random and custom". With it picked, "In this fight" shows a - and a + per kind, and below them "2 of 8 ships, cost 11 (random: 11)": the cost beside a random fight's budget, for comparison only.
- **Limits** (`custom` object in `fights.json`): pirate 6, gunship, raider, mortar and rocket boat 2 each, mender 4 (one alone allowed), 8 ships in all. A button that would break a limit is greyed out.
- **An empty lineup is allowed (owner, 2026-12-22):** at first the last ship could not be removed, so changing from one kind to another meant adding the new one first. Now Launch is greyed out while there is no ship, and the line below says why.
- **It starts with one gunship and one mortar,** the lineup that never came up in the random fight. The lineup is kept until the game is closed, not saved.
- **Starts:** drawn per launch as in the random fight, by the same code (Core `GroupPlacer`): each kind in a row, 1200 to 2000 px out, 800 px between groups. The result screen shows "Custom fight, seed N".
- **Row spacing per kind:** the random fight's 100 px would start two gunships inside each other (their hull reaches 112 px from its middle). So each kind has its own `spread`: 260 px for gunship and mortar, 200 for raider and rocket boat, 100 for pirate and mender. Data that lets neighbors overlap is refused.
- **Every lineup finds its starts:** all 1235 lineups with 300 seeds each, no draw failed. The tests repeat it with 5 seeds each.
- **Not balanced for:** a custom fight may be hopeless or dull; that is what it is for.
- **Rejected:** a group of its own (one more heading for one button); the cost as a limit (it would forbid the lineups to test); choosing the starts (more controls, not asked for); saving the lineup to the settings (the loadout is not saved either, #19).
- **Revisit when:** M11 adds kinds: the preview is full at six rows (its icons are 36 px here, 40 in the random fight), so more kinds need another layout.
- **Changed by 0063 (M11 task 7):** ten kinds, 21,292 lineups.
