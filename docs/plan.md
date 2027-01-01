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

### M12 Arenas

Goal: arenas that change how a fight is flown. Planned with the owner on 2026-12-27; numbers are first guesses, in data.

DoD: any fight can be flown in four arenas (asteroid field as before, debris field, planet, star), picked on the loadout screen; enemies take the hazards into account; hazards are no easy win.

Rules:
- Gravity pulls all ships: about 200 px/s² at the surface, zero about 1,200 px out. Each enemy has its own share of it, at most half its engine, so it can always climb out. Shots fly straight (owner). Flight assist hides much of a sideways pull: the first flight shows whether enough is left.
- Planet: off-center, stops shots; impact damage grows with speed, a slow touch is free. The player's dive may pass top speed for a moment (slingshot).
- Star: in the center, heat about 3 times a second, harder closer in; the ship starts near the edge.
- Impact and heat hurt enemies too (owner: risky and rewarding), are taken by the shield like any hit, and are named on the result screen.

Tasks (one pull request each; decisions from 0066, hand tests in `docs/manual/M12.md`):
1. Zoom (#32, 0066; done 2026-12-27): mouse wheel, 1x (today's view, the default), 0.8x, 0.65x.
2. A file per arena (0067; done 2026-12-28): `game/data/arenas/`, the picker under Difficulty, the debris field (many small rocks, today's rules).
   - 2a. Debris variety (owner's wish from the hand test of task 2; 0068; done 2026-12-28): twelve kinds of rock, ice, wreckage and cargo, four big wrecks as cover.
   - 2b. Loose debris (owner's wish, same test; 0069; done 2026-12-30): pieces up to 26 px move when bumped, shot or caught in a blast, those up to 75 px are heavy and move slowly; 63 new bits of 8 to 15 px, most around the wrecks.
3. Planet for the ship (0070; done 2026-12-31): gravity, impact, slingshot; flown against drones.
4. Planet for enemies (0071; done 2026-12-31): pull, impact, a way round it, goals and teleport spots off it.
5. Star (0072; done 2027-01-01): heat, ship start in data, enemy starts drawn around the ship.
6. Looks and sounds (0073; done 2027-01-01): star, nine planets of which each fight draws one, burning and impacts; hull bars and HUD made readable over the bright star.
7. Hand test and tuning: each arena with all three hulls, and the mixes; whether a pass through the star's heat should pay (0072: not worth its damage today). Closes M12.

Checks: scripted fights in the asteroid field equal `main`; every fight finds clear starts in every arena; no enemy dies to a hazard on its own. Gunship and mortar pushed into planet and star, each level and hull: one push costs at most a third of their hull (owner: test the big slow ships thoroughly).

### More combat music (between M12 and M13)

Goal: each fight plays a random track (#54; owner, 2026-12-27).

- New tracks in the style of the two in the game (`menu-music`, `fight-music`), different from each other, for combat only, loops of 1:30 to 2:00 (about a fight's length; today's fight loop is 1:20).
- The owner picks by ear on the listening page, as in M6; how many is decided then. The two kept alternates of `fight-music` are candidates; `boss-music` stays out.
- One track per fight, picked at random, never the same twice in a row.

### M13 Difficulty levels

Goal: Easy, Normal and Hard differ in how enemies fight.

DoD: values for all enemies at three levels (aim lead, reaction, coordination, wind-up length); signals stay honest on every level; whether Hard enemies avoid mines or react to signature systems is decided (left out of M9); how many pirates fire on the first pass at each level is decided (#88); the owner plays each enemy at each level, not always from Easy up to Hard, because knowing the fight by then hides the difference (M9 hand test).

TBD, to consider and not a task (owner, 2026-12-23: not sure there is an issue at all), from the M10 hand test (`docs/manual/M10.md`, task 6): the rocket boat's missiles were very hard to dodge on Normal, while shooting them down worked much better; one blast rarely catches both menders on Hard.

### M14 Playtest and tuning

Goal: meet the brief's stage 1 "Done when" list.

DoD: the criteria in `docs/brief.md` answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.

To decide here (owner, 2026-12-27): on the heavy hull the three weapon boxes of the HUD are too narrow for the names of their weapons ("Siege cann").

Balance issue from the owner's M9 hand test (`docs/manual/M9.md`, task 7), how to solve it is open: the siege cannon on the heavy hull beat every fight of M9 standing still (war party on Hard in about 30 s), against the brief's "no loadout wins every fight". Owner: in the actual game it can be a late-game weapon, maybe with some restrictions. The shield fix did not solve it (decision 0045). M10's ships solve it in part: on Hard it lost to mortar with rocket boat and to the siege party in about 10 s, but still won raider with menders in 19 s. M11 (`docs/manual/M11.md`, task 8), on Hard: it lost to minelayer with verger, won stalker with marksman after five tries and the ambush party by luck, both with 20 hull left.

Minelayer (M11 hand test): shooting its mines does not pay off, going for the layer does. An idea: a mine shot down sets off those near it, so one round opens a lane.
