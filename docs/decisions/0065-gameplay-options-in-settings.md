# 0065: Gameplay options on the Settings screen

Date: 2026-12-27. Second of the two tasks between M11 and M12 (`docs/plan.md`), issues #7 and #12. Which options there are and their defaults were agreed with the owner in the plan; Claude proposed the details below. The owner's hand test on 2026-12-27: ok, with one change, slimmer boxes on the HUD (`docs/manual/hud-settings.md`).

| Option | Values (default first) | In `settings.json` |
| --- | --- | --- |
| Drift (Ctrl) | Hold, Toggle | `driftToggle`: false, true |
| Hull bars | All, Enemies, Player, None | `hullBars`: "all", "enemies", "player", "none" |
| Legend at start | Hidden, Shown | `showLegend`: false, true |
| Camera lead | On, Off | `cameraLead`: true, false |

- **File:** the same as the volumes (decision 0020). A missing value keeps its default, so files saved before load as they are; an unknown word for the hull bars is read as "all", so it does not cost the player the other settings.
- **When they apply:** from the next fight on. Settings opens only from the main menu, never during a fight.
- **Drift as a toggle:** each press of Ctrl starts or ends the drift (`DriftKey` in Core). Every fight starts with flight assist on. In the tactical pause the key does nothing.
- **Sign of the drift:** a box above the shield's on the HUD, only while drifting, in both modes; it says "Ctrl held" or "press Ctrl to end". The status line said it before, but it is hidden with the legend (decision 0064).
- **Slimmer boxes (owner):** with 46 px boxes the drift's stood out above the rest of the HUD. The boxes of drift, shield and signature are 28 px high, so all three end level with the weapon boxes. The drift's box has an orange frame, and no bar, since nothing runs out.
- **Hull bars:** "Enemies" includes the practice drones. The marks of the tactical pause keep their hull bars whatever is picked, since the pause is for reading the fight.
- **Legend:** F1 works as before and is not saved; the option only sets how a fight starts. With the legend shown there is no "F1: controls". The line about Ctrl follows the drift option.
- **Camera lead:** on or off only. Its values (35% of the mouse's distance, at most 260 px, decision 0003) stay in `ShipCamera`.
- **Screen:** a line per option with a button per value, so all values are seen at once. The line takes the focus as a whole and Left and Right change it, as with the sliders.

## Rejected

For a lower HUD: the three boxes side by side (the HUD would reach across two thirds of the screen), the drift's box to the right of the others (it would stand out sideways), a sign at the ship (clutter beside its hull bar and shield ring).

**Revisit when:** a drift left on is not noticed in a fight, the screen has no room for the next options (zoom, #32), or an option is wanted during a fight.
