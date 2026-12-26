# 0064: Hull bars below the ships, legend on F1

Date: 2026-12-26. First of the two tasks between M11 and M12 (`docs/plan.md`), issues #44 and #60. The owner in the hand test of M11: the ring around an enemy that shows its hull is confusing, since it is shot at instead of the ship and looks like the missile lock, and the legend at the top should be hidden unless asked for. What is agreed is in the plan; Claude proposed the details below. The owner's hand test on 2026-12-26: ok, with one change, a limit to the length of the bars (`docs/manual/hud-settings.md`).

## Hull bars

- **Replaces the ring** around every damaged target. A thin, half-transparent bar lies below the ship and does not turn with it; the player's ship has one too.
- **None** while a ship is whole, cloaked (the bar would give it away) or broken, and none for the player once they left through the portal.
- **Colors:** pink for all targets, the practice drones too (their ring was orange); the green of repairs while an enemy repairs itself or is mended; the mint of the HUD's hull bar for the player, red below 30% as on the HUD.
- **The hull lost** is a faint shade of the same color. Black was tried first: over the sky it does not show, so half a bar looked like a short one off to the left.
- **Length (owner):** as long as the ship is wide, but 120 px at most (`maxLength`). The gunship's bar was 224 px, too big; the limit shortens only the gunship's and the mortar's (204 px), since the next widest ship has 116 px.
- **Not in the tactical pause:** its marks have a hull bar each.
- **Where:** which ships have a bar is decided in Core (`HullBar.Of`), the look is in `game/data/art/hull-bar.json` (F9 in the running fight).

## Legend

- **F1 shows and hides** the four lines of keys and the status line. They are hidden at the start of every fight, and the choice holds for that fight. A setting to start with them shown comes with the next task.
- **"F1: controls"** shows for 6 s as a fight starts, or until the first F1. The time stands still in the pause.
- **The portal's countdown** has its own line at the top left and stays, above the legend. Only the tactical pause hides it, as before, because its panel lies there; F1 does nothing in the pause.

## Rejected

- Colors by the hull left (green, yellow, red) for enemies, as in the pause: green would then mean both a healthy enemy and one being repaired.
- The player's bar below the shield ring, which it now crosses while the shield is up: farther from the ship it is easier to miss, and the shield is up for 1.5 s at most. The owner: "it's ok this way".

**Revisit when:** bars of ships close together are hard to tell apart, or an arena of M12 has a bright background.
