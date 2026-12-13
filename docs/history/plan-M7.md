# DiscGalaxy: plan, M7 (closed)

Moved from `docs/plan.md` on 2026-12-13, when the owner's hand test of task 10 passed and closed M7. Hand tests: `docs/manual/M7.md`. Decisions: 0021 to 0028.

## M7 Session loop

Goal: the full sandbox session: pick a hull and loadout, arena and difficulty, preview the enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, training fight, single-enemy fights, mixed fights, a random mode; a loss screen that shows what hurt the player.

Ground rules: rules in Core, values in data (pickup amounts and respawn, portal delay and charge, enemy budgets). Each new thing is drawn by code in the M5 style with its glow, and gets its sound from the sound bake (`docs/sound-pipeline.md`, the owner picks) in the task that adds it. One hull, one arena and one difficulty until M8, M12 and M13; the session screen shows a picker only when there is more than one choice. Fights last 1 to 3 minutes, measured in the hand tests.

Tasks (one pull request each):
1. Session screen and enemy preview: the loadout screen lists the fights by group (training, single enemies, mixed, random) and shows the chosen fight's enemies (sprite, name, count), not how to beat them. Refit returns to it with the last choices kept for the session (saving them is #19). The placeholder texts go.
2. Result screen: Core counts the hull and shield damage the ship took per source (each enemy kind and its attack, collisions); the screen shows it with the fight time and kills after every fight, and on a loss names the killing blow.
3. Pickups: energy and repair at fixed spots in `arena.json`; touching one takes it, and it comes back after a delay; Core reports taken; glow, pickup sound. Repair restores hull.
4. Exit portal: at a spot in `arena.json`, closed with a countdown until it opens (about 30 s); fly in and stay about 2 s to leave (Fled); leaving it resets the charge, whether a hit does too is decided by the hand test. Esc no longer flees: it gives up the fight, a loss, after a confirmation. Portal look and sounds (opening, charge, jump).
5. Mixed fights: enemies keep out of each other's way (the revisit notes of decisions 0013 and 0014); whether enemy fire hurts other enemies is decided and recorded; three or four mixed fights in `fights.json` where two slots cannot cover everything.
6. Random mode: each enemy kind has a cost in `enemies.json`; the random fight spends a budget from `fights.json` on random enemies at random starts clear of the ship and the asteroids, with mixes limited to what task 5 tuned; the result screen shows its seed.
7. Enemies overlap each other: no bumps between enemies and no steering around other enemies' hulls; they still meet the ship, the asteroids and the wall. A swarm keeps a light spacing among its mates so it never stacks into one sprite; goal points stay pushed off other enemies. The overlap limit of task 5 (`MixedFightTests`, `MixedFightCheck`) gives way to a check that mates do not hold each other up. Changes decision 0023.
8. Gunship shield on the hull: the arc goes; the front part of the hull (the corners within the shield's angle of the nose, seen from the center) is shielded and glows blue, and a round, beam or missile that meets the hull there does no damage and flashes it. A blast does no damage when its nearest hull point lies in that part. No pocket between shield and hull is left to fly into; flanking stays the counter. Changes decision 0013.
8b. Gunship prow hull (task 8 hand test: the hull widens toward the stern, so its open flanks show past the shielded nose and the fight is won from the front): a new outline, widest where the shield ends and tapering behind, so from ahead a shot meets only the shield and the tail is open from abeam and behind; a sprite to fit from the art pipeline (the owner picks). Hull points, mass and speed stay. Changes decision 0026.
9. Raider keeps up the pressure: it retreats only after a strike. A miss or a rush that runs out leads to a short hold and a new signal, not a retreat. A rush goes on while it still gains on the ship, with a longer cap as a safety; the afterburner stays the way to break off. In a signal it keeps pace with a fleeing ship instead of braking, and in a hold it follows the ship at its hold distance and does not drop out beyond the rush range. Changes decisions 0014 and 0015.
10. Hand test: the owner plays the session loop (each fight, random several times, a flight through the portal, a loss); fight lengths and pickup values tuned and recorded; closes M7.

Owner answers (2026-12-12): the portal opens after a delay, then you fly in and hold; pickups at fixed spots that respawn; random mode spends an enemy budget; the result screen shows damage by source after every fight.

Owner playtest (2026-12-13), base behaviors only, balance left for later: pirates block each other while they gather, and should be fast and dangerous (task 7); the ship can fly between the gunship's shield arc and its hull, where its hits are stopped (task 8; the owner chose a shield on the hull over a solid arc or hits from under the arc); the raider follows a fleeing ship a little and then gives up (task 9). Tasks 7 to 9 come before M9, which rebuilds these enemies from parts with no change in feel.

Outcome (2026-12-13, task 10): the fights feel natural; the war party is the longest at about 1:30, with a win rate of about 70 % on the current (easy) behavior; single-enemy fights end in 25 to 30 s. No values were changed. Fight length and balance are left for M13 (difficulty levels) and M14 (playtest and tuning).
