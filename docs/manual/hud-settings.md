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

## Task 2: gameplay options in Settings

"Gameplay" on the Settings screen: drift by hold or toggle, which ships have hull bars, the legend at the start, the camera lead (decision 0065). `ShellFlowCheck` picks them with the keys and the mouse and checks the saved file; `GameplaySettingsCheck` tests what they do in a fight. Open is how they look and feel. The options hold from the next fight on; Settings cannot be opened during one.

| Step | Expected | Result | Date |
| --- | --- | --- | --- |
| Main menu, Settings | Three volumes, then Drift, Hull bars, Legend at start and Camera lead; the names are clear | ok | 2026-12-27 |
| Up and Down, Left and Right; then click some values | The outlined line changes with the keys as a slider does; a click picks a value directly | ok | 2026-12-27 |
| Change all four, close the game, start it again | The changes were kept | ok | 2026-12-27 |
| Drift on Hold (default): hold Ctrl in a fight | A "Drift" box above the shield's while you hold it | ok, see below | 2026-12-27 |
| Drift on Toggle: press Ctrl, fly, press it again | The drift goes on until the second press; you notice the box when you forget the drift, or say where it should be | ok, see below | 2026-12-27 |
| Toggle in a hard fight | Easier than holding Ctrl | yes | 2026-12-27 |
| Hull bars: Enemies, Player, None, a fight each | Only those bars show; the tactical pause still shows the hull of all | ok | 2026-12-27 |
| Legend at start: Shown | The keys show from the start, Ctrl as your drift setting works; F1 hides them | ok | 2026-12-27 |
| Camera lead: Off | The ship stays in the middle of the screen; aiming still works well | ok | 2026-12-27 |

Owner, 2026-12-27: the drift indication stands out, being above the other HUD indicators; how can they be more compact, to limit their height?

Done after this test (the owner picked it from four options, decision 0065): the boxes of drift, shield and signature are 28 px high instead of 46, so the three end level with the weapon boxes; the drift's box has an orange frame and no bar.

### Retest after the change

| Step | Expected | Result | Date |
| --- | --- | --- | --- |
| Any fight: hold Ctrl | The drift box ends level with the weapon boxes and no longer stands out above the HUD | ok | 2026-12-27 |
| Drift on Toggle | You still notice the box; its orange differs enough from the gold frames | ok | 2026-12-27 |
| Shield and F in a fight | The slimmer boxes and their bars are still easy to read | ok | 2026-12-27 |

Noticed by Claude: on the heavy hull the three weapon boxes cut the names of their weapons ("Siege cann"). Owner, 2026-12-27: no issue needed, decide in the final testing stage (M14, `docs/plan.md`).
