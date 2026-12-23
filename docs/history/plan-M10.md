# DiscGalaxy: plan, M10 (closed)

Moved from `docs/plan.md` on 2026-12-23, when the owner's last hand test passed and closed M10. Hand tests: `docs/manual/M10.md`. Decisions: 0046 to 0054.

## M10 Second ships for pirates, Brakk and Rustborn

Goal: three new enemies that ask for something the first three do not.

DoD: three new enemies, each beatable in at least two ways, each met alone and in mixed fights.

Ships (agreed 2026-12-20; all three flown and kept by the owner, 2026-12-21; rules and values in the decisions):
- Brakk mortar, denies space (0046): slow and armored, shells several marked spots one after another, so one shield does not cover them all. Beat it: stay close and keep moving, or keep changing direction at long range.
- Pirate rocket boat, makes you deal with missiles (0047): fast, launches pairs of homing missiles. Beat it: shoot them down or lead them into an asteroid while closing in, or dodge and chase it.
- Rustborn menders, make you choose targets (0048): a pair in gun passes; the one hurt less repairs the other through a link. Beat it: hit the one that mends, or catch both with one blast.

Ground rules: each ship is first flown with a plain drawn hull and existing sounds; after that playtest the owner says keep, change or plan B (a pull request of its own, before task 4), and only a kept ship gets its sprite and sounds. New behavior is a part in Core with tests, the rest is data with Normal and Hard values. The three old enemies stay identical to `main` in scripted flights.

Tasks (one pull request each):
1. Mortar, playable. Done 2026-12-21, PR #96.
2. Rocket boat, playable. Done 2026-12-21, PR #99.
3. Menders, playable. Done 2026-12-21, PR #100.

Before task 4: two issues, each in a session and a pull request of its own; scope and "done when" are in the issue:
- #97 first. Done 2026-12-21, hand test ok (decision 0049): art settings in `game/data/art/`, one file per effect, and F9 reloads them in the running fight, so the looks of task 4 are tuned without a rebuild. The shot colors, the mortar and (task 4) the menders' link have moved.
- #98 second. Done 2026-12-21 (decision 0050): `enemies.json` split into `game/data/enemies/`, one file per enemy, named by its id; no value changed.

4. Looks and sounds of the kept ships: sprites from candidate outlines and five sounds, picked by the owner (decision 0051). Done 2026-12-21, hand test ok.
5. Mixed and random fights: mortar with rocket boat, raider with menders, all three new ships; the new kinds in the random fight; the fight list fits 1280 x 720 (decision 0052). Done 2026-12-21, PR #104, hand test ok.
   - 5b. Custom fight (owner's idea, to test exact lineups such as gunship with mortar; a pull request of its own): "Custom" under "Random mix", with - and + per kind in "In this fight"; limits, starts and cost in decision 0053; gunships keep off each other (0054). Not balanced for. Done 2026-12-22, PR #105, hand test ok.
6. Hand test and tuning: each new enemy at each level in mixed order, both ways to beat it, then the mixes with all three hulls; note whether the siege cannon still wins standing still (its balance stays in M14). Closes M10. Results in by 2026-12-23: the levels can be felt, each hull wins at least two of the three mixes, nothing changed; what to consider in M13 and what is left for M14 is in `docs/plan.md`.
