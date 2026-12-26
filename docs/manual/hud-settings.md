# HUD and gameplay settings hand-test checklist (between M11 and M12)

Results are written in the same session the owner reports them. `skipped by owner` is a valid result. Run in the standalone window (`& $env:GODOT --path game`) or the packaged exe, not the editor's embedded view.

## Task 1: hull bars and legend

Hull bars below the ships instead of the ring, and the legend on F1 (decision 0064). `FightHudCheck` tests when they show; open is whether they are easy to read in a fight. The look of the bars is in `game/data/art/hull-bar.json`; F9 reloads it in the running fight.

| Step | Expected | Result | Date |
| --- | --- | --- | --- |
| Start any fight | At the top left only the portal's countdown and "F1: controls", which goes after 6 s | ok | 2026-12-26 |
| F1, then F1 again | The keys and the status line show, then hide; the countdown stays | ok | 2026-12-26 |
| Portal out of view to the north | Its arrow is easy to see | ok | 2026-12-26 |
| Training: shoot a drone | A thin bar below it shrinks; nothing is drawn around the drone but the missile lock | ok | 2026-12-26 |
| One enemy, then a mixed fight | You aim at the ships, not at the bars; you can tell how much hull each has left | ok | 2026-12-26 |
| Pirates or another group close together | You can tell which bar belongs to which ship | ok | 2026-12-26 |
| Brakk gunship | Its long bar is not too much; say if large ships should have a shorter one | it indeed is too big, make a limit for bar length | 2026-12-26 |
| Raider or menders: hurt one and leave it alone | Its bar turns green while it is repaired and grows | ok | 2026-12-26 |
| Stalker: hurt it, then wait for its cloak | The bar goes with the ship and comes back with it | ok | 2026-12-26 |
| Get hit yourself | A bar below your ship, red below 30%; you notice your hull without looking at the corner | ok | 2026-12-26 |
| Raise the shield with a damaged hull | The ring crosses your bar; say if that bothers you | it's ok this way | 2026-12-26 |
| Space in a fight with damaged ships | Only the marks of the pause show, no second bar | ok | 2026-12-26 |

Done after this test: a bar is 120 px long at most (`maxLength` in `game/data/art/hull-bar.json`). The gunship's was 224 px and the mortar's 204 px; all other ships are narrower than the limit, so their bars are as tested above.

### Retest after the change

| Step | Expected | Result | Date |
| --- | --- | --- | --- |
| Brakk gunship and mortar, damaged | The bar is short enough and still easy to read; say if 120 px is too long or too short | ok | 2026-12-26 |
