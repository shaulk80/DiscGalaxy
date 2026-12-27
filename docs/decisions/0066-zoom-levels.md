# 0066: Zoom levels on the mouse wheel

Date: 2026-12-27. M12 task 1, issue #32. The wheel, the three levels (1x, 0.8x, 0.65x) and today's view as the closest and the default were agreed with the owner in `docs/plan.md` (M12); Claude proposed the details below, the owner's hand test on 2026-12-27: ok on every row (`docs/manual/M12.md`, task 1).

- **Wheel:** a notch toward the player shows more of the arena, a notch away less. It stops at the closest and the widest level. No other control uses the wheel.
- **Each fight starts at the closest view;** the level holds for that fight and is not saved. The owner: "ok for now".
- **Eased,** not instant: a step takes about a quarter of a second (`rate`). The levels and the rate are in `game/data/art/zoom.json`; F9 reloads them in the running fight.
- **The camera lead** is counted in screen pixels (35% of the mouse's distance, at most 260 px, as in 0003). The ship therefore stays at its place on the screen during a step, and the turrets keep their direction from the ship to the mouse.
- **In the tactical pause** the wheel works too, since the pause is for reading the fight; the lead stands still as before. The panel of the pause names the wheel.
- **The sky and the stars** keep their size on the screen, because they are too far away for a zoom to change them. The dust, the wall and all ships, shots and marks scale together. The HUD does not change.
- **The rules of the fight** do not know the zoom: reach, the missile lock's radius and the enemies' choices are in arena pixels. The marksman's spots (0060) were made for the closest view, so a wider one shows more of them; the owner: "difficulty is not affected".

## Rejected

- The middle level as the default (a question of #32): every fight so far was tuned at 1x.
- The lead in arena pixels: the ship would slide across the screen at each step.

**Revisit when:** one level is used all the time (then it should be the default or be saved), or the planet and the star of M12 need a wider view.
