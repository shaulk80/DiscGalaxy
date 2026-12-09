# 0018: No hit-stop

Date: 2026-12-09. Decided by the owner after the M6 task 3 hand test. Drops hit-stop from decision 0016's feel list and from the M6 Definition of Done. The sound sources and licences, planned as 0018, become decision 0019.

- **What was tried:** the fight and the world froze for a few hundredths of a second on heavy hits, the way the tactical pause freezes them: 0.06 s for each kill, 0.05 s for a blast missile that hit, 0.04 s for a hostile round or strike that took hull points from the player's ship, several in one step adding up to at most 0.1 s. It was a Core rule in `Fight` with its lengths in data, covered by tests and a headless check.
- **Why it goes:** it sounds right on paper, but in the game it hurts the flight and fight dynamic. The game is about continuous flying and dodging, and every catch interrupts the ship's motion and the player's control.
- **Weight comes from elsewhere instead:** explosions, hit flashes, sparks and shield ripples (M6 task 2), and sound (M6 tasks 4 and 5).
- **Rejected:** shorter holds, or holds on kills only. The owner's verdict is on the freeze itself, not its length. Hit-stop is not offered as a setting either.
- **Revisit when:** only if the owner asks for it again. The code was reverted before any commit; the description above is enough to rebuild it.
