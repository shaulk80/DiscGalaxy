# DiscGalaxy: plan

Scope: brief stage 0 (combat POC) and stage 1 (combat sandbox), split on 2026-12-07 (decision 0016). Later stages are planned after stage 1 has been played. Ship designs put aside: `docs/design-bank.md`. Each milestone has a goal and a Definition of Done (DoD); task detail is written when the milestone starts. Each task is one pull request. Keep this file under 8 KB: when a milestone closes, move its text to `docs/history/plan-<milestones>.md` and leave the goal plus "done <date>, PRs #..." here.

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
- M6 Feel and sound: weapon effects, hit feedback, model-made sounds (decision 0019), music, saved volumes (0020); no screen shake, no hit-stop (0018). Done 2026-12-12, PRs #41 to #55.
- M7 Session loop: fight list, result screen, pickups, exit portal, mixed and random fights (decisions 0021 to 0024); enemy behaviors (0025 to 0028). Done 2026-12-13, PRs #57 to #68.
- M8 Hulls and weapons: three hulls in data with a signature system each, weapon variants, mines, a siege cannon, loadout screen (decisions 0029 to 0040). Done 2026-12-18, PRs #70 to #73, #75 to #83, #85.
- M9 Behavior parts and difficulty hooks: enemies as named phases with shared parts in data (decision 0041), Easy, Normal and Hard as overrides per enemy with a Difficulty row on the loadout screen (0042), enemies react to missiles and the shield (0043, 0044). Done 2026-12-20, PRs #86, #87, #89 to #93.
- Shield fix before M10: up for 1.5 s at most, then a 2.5 s cooldown, no recharge while up (decision 0045). Done 2026-12-20, PR #95.
- M10 Second ships: Brakk mortar, pirate rocket boat and Rustborn menders; art settings on F9, a file per enemy, a custom fight (decisions 0046 to 0054). Done 2026-12-23, PRs #96, #99 to #105.
- M11 Choir and Skarn: minelayer, verger, stalker and marksman, three mixes, a tab per fight group; cantors put aside (decisions 0055 to 0063). Done 2026-12-26, PRs #107 to #110, #112 to #115.
- HUD and gameplay settings, between M11 and M12: hull bars and a hidden legend (0064), gameplay options in Settings (0065). Done 2026-12-27, PRs #117, #118; text in `docs/history/plan-hud-settings.md`.
- M12 Arenas: zoom on the mouse wheel (decision 0066), a file per arena and a picker, a debris field with loose pieces (0067 to 0069), a planet with gravity and impact (0070, 0071), a star with heat (0072), their looks and sounds (0073). Done 2027-01-01, PRs #119 to #126.
- More combat music, between M12 and M13: eight fight tracks, a random one for each fight, never the same twice in a row (decision 0074). Done 2027-01-01, PR #128; text in `docs/history/plan-combat-music.md`.

### M13 Difficulty levels

Goal: Easy, Normal and Hard differ in how enemies fight, not only in how often they fire. Planned with the owner on 2027-01-01.

Rules: Normal stays close to today, Easy gets less skilled pilots (owner: it may become easier than before), Hard better teamwork. Hull points, damage and warnings do not change.

Tasks (one pull request each; decisions from 0075, hand tests in `docs/manual/M13.md`):
1. Aim on Easy (0075; done 2027-01-01): gunship and marksman lead the ship less, the gunship turns slower.
2. Taking turns on Easy (0076; done 2027-01-02): in a mixed fight an enemy holds its attack up to 1 s while another kind attacks. Not pirates or the minelayer.
3. First pirate pass (#88, 0077; done 2027-01-02): run-in spacing 100 / 60 / 40 px, so 2, 3 and 5 of 5 fire at a still ship, 3.3, 3.8 and 4.2 at a moving one.
4. Mines on Hard (0078; done 2027-01-02): enemies but the gunship steer round armed mines, not in an attack run; the mine layer does about half the damage there.
5. Hand test and tuning: each enemy at each level in mixed order, then war, siege and ambush party on Easy and Hard; whether the rocket boat's missiles are too hard to dodge on Normal (owner: maybe no issue at all). Closes M13.

Checks: levels a task does not touch equal `main`; hull lost per level measured before and after. Not in M13: reactions to signature systems (too short for a fair answer); the gunship on Hard stays (owner).

### M14 Playtest and tuning

Goal: meet the brief's stage 1 "Done when" list.

DoD: the criteria in `docs/brief.md` answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.

To decide here (owner, 2026-12-27): on the heavy hull the three weapon boxes of the HUD are too narrow for the names of their weapons ("Siege cann").

Balance issue from the owner's M9 hand test (`docs/manual/M9.md`, task 7), how to solve it is open: the siege cannon on the heavy hull beat every fight of M9 standing still (war party on Hard in about 30 s), against the brief's "no loadout wins every fight". Owner: in the actual game it can be a late-game weapon, maybe with some restrictions. The shield fix did not solve it (decision 0045). M10's ships solve it in part: on Hard it lost to mortar with rocket boat and to the siege party in about 10 s, but still won raider with menders in 19 s. M11 (`docs/manual/M11.md`, task 8), on Hard: it lost to minelayer with verger, won stalker with marksman after five tries and the ambush party by luck, both with 20 hull left. M12 (`docs/manual/M12.md`, task 7): on Hard it now lost to the war party too, in 26 to 31 s in all four arenas, with and without cover. The other side: without the siege cannon, the heavy hull took 3:24 to beat the war party on Normal in the star arena, most of it on the gunship.

Mine layer of the ship (M13 hand test, task 4): a mine laid right in front of a fast enemy arms too late (1 s), so it escapes. Test a shorter arming time.

Minelayer (M11 hand test): shooting its mines does not pay off, going for the layer does. An idea: a mine shot down sets off those near it, so one round opens a lane.

Autocannon and above all the rapid autocannon (owner, 2027-01-01): they encourage mindless shooting without aiming: fly, shoot all the time, some rounds hit by chance, and in the end you win. To consider: an overheat mechanic, maybe with other rates for each hull. Today nothing makes the player hold fire: alone, the autocannon uses 10 energy a second and the rapid one 12.5, and the hulls recharge 12 to 14.

Star (M12 hand test): a pass through its heat does not pay; the owner leaves it so for now and may look at it again here.
