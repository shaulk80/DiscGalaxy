# DiscGalaxy: plan, HUD and gameplay settings (closed)

Moved from `docs/plan.md` on 2026-12-27, when M12 was planned. Hand tests: `docs/manual/hud-settings.md`. Decisions: 0064, 0065.

## HUD and gameplay settings (between M11 and M12)

Goal: a fight that is easier to read, and the first gameplay options on the Settings screen (owner, 2026-12-26, `docs/manual/M11.md`, task 8).

Tasks (one pull request each):
1. Hull bars and legend (#44, #60; decision 0064; done 2026-12-26, hand test in `docs/manual/hud-settings.md`). A thin, half-transparent hull bar below each enemy and the player's ship replaces the ring; none while a ship is whole or cloaked; it shows when an enemy is being repaired, as the ring's color did. The legend and the status line are hidden, F1 shows both; the portal's countdown always stays, and a short "F1: controls" shows as a fight starts.
2. "Gameplay" on the Settings screen (decision 0065; done 2026-12-27, hand test in `docs/manual/hud-settings.md`), saved with the volumes: drift by hold (default) or toggle, with a sign on the HUD while drifting (#7); hull bars for all, enemies, the player or none; legend shown at the start; camera lead on or off (#12).

Zoom levels (#32) are decided with M12: they change how far one sees, and the marksman lands by today's view.
