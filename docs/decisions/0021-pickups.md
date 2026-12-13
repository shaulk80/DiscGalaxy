# 0021: Pickups

Date: 2026-12-12. Made by Claude for M7 task 3, on the owner's answer in the plan ("pickups at fixed spots that respawn"); the owner can overrule it in the pull request or the hand test.

- **Data:** the `pickups` object of `game/data/arena.json`: one `radius` for all, `energy` and `repair` with an `amount` and a `respawn` in seconds, and the `spots` (kind, x, y). An arena without it has no pickups. A spot must lie inside the arena, clear of the center, the asteroids and the practice drones' lanes; the data check refuses it otherwise.
- **Taking:** the ship's hull takes a ready pickup when it reaches the pickup's circle (`PickupField` in Core, in `Fight.Step` after the ship's move and before the strikes). Energy goes into the bar, repair gives back hull points, each at most up to full.
- **Nothing to give, not taken:** with the bar full an energy pickup stays, with the hull whole a repair pickup stays, so flying past one by chance does not waste it. The other way (every touch takes it) is one line to change if the hand test prefers it.
- **Coming back:** a taken pickup is away for its kind's respawn time, then lies ready again. While it is away a faint ring at its spot fills clockwise from the top, so the player can see where and when it returns.
- **Look and sound:** drawn in code in the M5 style (`PickupArt`), in the color of the HUD bar it fills: cyan with a bolt for energy, green with a cross for repair; taking one flashes it and its HUD bar. Two sounds from the sound bake, `energy-pickup` and `repair-pickup`, picked by the owner.
- **Result screen:** repairs do not change the damage taken by source; it still counts every hit, so its Hull column can add up to more than the hull points.
- **First values:** energy 50 of the bar's 100, back after 20 s; repair 25 of 100 hull points, back after 35 s; radius 28; two of each, about 1100 to 1550 px from the center. Tuned in the M7 hand test (task 10).
