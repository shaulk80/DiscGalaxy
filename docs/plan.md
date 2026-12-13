# DiscGalaxy: plan

Scope: brief stage 0 (combat POC) and stage 1 (combat sandbox), split on 2026-12-07 (decision 0016). Later stages are planned after stage 1 has been played. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

## Stage 0: Combat POC

Done 2026-12-07 (decision 0016). Full text of each milestone: `docs/history/plan-M<n>.md`.

- M0 Walking skeleton: build, test, package and smoke-test in CI, release path proved. Done 2026-12-02, PR #1, `v0.0.1`.
- M1 Clickable skeleton and product basics. Done 2026-12-03, PRs #3 to #5.
- M2 Flight: flying and dodging are fun with no weapons. Done 2026-12-03, PRs #8 to #11, #13.
- M3 Weapons, shields and pause. Done 2026-12-05, PRs #14, #15, #17, #20 to #22.
- M4 Enemies: the three enemy types, each met alone. Done 2026-12-07, PRs #23 to #29.

## Stage 1: Combat sandbox

Goal: the brief's stage 1 "Done when" list: three hulls, weapon variants, two ships each for five enemy factions, arenas with hazards, three difficulty levels, finished art, sound and feel (decision 0016).

Ground rules: art and feel come before new content, so each new ship, weapon and effect is drawn and given its sound once, in the chosen style, in the task that adds it. Every task's hand test goes to `docs/manual/<milestone>.md`; every change to feel ends with what to try in the game.

Closed milestones; full text of each: `docs/history/plan-M<n>.md`.

- M5 Art direction: rendered sprites at 2x hull size (decision 0017), the art pipeline, ships and arena in style. Done 2026-12-08, PRs #33 to #40.
- M6 Feel and sound: weapon effects, explosions and hit feedback, model-made sounds for every weapon, hit and signal (decision 0019), music per screen, saved volumes (0020); no screen shake, no hit-stop (0018). Done 2026-12-12, PRs #41 to #55.

### M7 Session loop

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

### M8 Hulls and weapons

Goal: three hulls that fly and fight differently, and a wider weapon list.

DoD: hulls defined in data (slots, turret or fixed mount, signature system); balanced, heavy (fixed forward gun) and fast (strong shield, fragile) hulls, each with its own signature system; variants for each weapon family; mines; a few hull-specific weapons; the loadout screen shows hulls and their slots; each slot fires from its gun pod on the hull (issue #18).

### M9 Behavior parts and difficulty hooks

Goal: enemies are built from shared behavior parts in data, with values that each difficulty level can override.

DoD: stand off, passes, rush, flank, retreat and repair as parts; the three stage-0 enemies rebuilt from them with no change in feel (hand test); a difficulty level overrides behavior values in data; enemies react to the player's tactics (a missile launch, a dropped shield).

### M10 Second ships for pirates, Brakk and Rustborn

Goal: a second ship type for each existing enemy faction, each with its own counter.

DoD: three new enemies, each beatable in at least two ways, each met alone and in mixed fights.

### M11 Choir and Skarn

Goal: two new enemy factions: Choir (mines and area control) and Skarn (cloak and strike).

DoD: two ships each; cloak and mines signaled so the player can read them; each beatable in at least two ways.

### M12 Arenas

Goal: arenas that change how a fight is flown.

DoD: a planet arena (gravity, impact damage) and a star arena (gravity, heat damage), and one more from the brief's candidates; enemies take hazards into account; whether gravity bends rounds and missiles decided by playtest.

### M13 Difficulty levels

Goal: Easy, Normal and Hard differ in how enemies fight.

DoD: values for all enemies at three levels (aim lead, reaction, coordination, wind-up length); signals stay honest on every level; the owner plays each enemy at each level.

### M14 Playtest and tuning

Goal: meet the brief's stage 1 "Done when" list.

DoD: the criteria in `docs/brief.md` answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.
