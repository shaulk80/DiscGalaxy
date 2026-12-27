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
- M10 Second ships: Brakk mortar, pirate rocket boat and Rustborn menders, each alone, in mixed and in random fights (decisions 0046 to 0048, 0051, 0052); art settings reloaded with F9 (0049), a file per enemy (0050), a custom fight (0053, 0054). Done 2026-12-23, PRs #96, #99 to #105.
- M11 Choir and Skarn: minelayer, verger, stalker and marksman (decisions 0056, 0058 to 0060) with looks and sounds (0061, 0062), three mixes, random and custom fights (0063), a tab per fight group (0055); cantors (0057) put aside. Done 2026-12-26, PRs #107 to #110, #112 to #115.

### HUD and gameplay settings (between M11 and M12)

Goal: a fight that is easier to read, and the first gameplay options on the Settings screen (owner, 2026-12-26, `docs/manual/M11.md`, task 8).

Tasks (one pull request each):
1. Hull bars and legend (#44, #60; decision 0064; done 2026-12-26, hand test in `docs/manual/hud-settings.md`). A thin, half-transparent hull bar below each enemy and the player's ship replaces the ring; none while a ship is whole or cloaked; it shows when an enemy is being repaired, as the ring's color did. The legend and the status line are hidden, F1 shows both; the portal's countdown always stays, and a short "F1: controls" shows as a fight starts.
2. "Gameplay" on the Settings screen (decision 0065; done 2026-12-27, hand test in `docs/manual/hud-settings.md`), saved with the volumes: drift by hold (default) or toggle, with a sign on the HUD while drifting (#7); hull bars for all, enemies, the player or none; legend shown at the start; camera lead on or off (#12).

Zoom levels (#32) are decided with M12: they change how far one sees, and the marksman lands by today's view.

### M12 Arenas

Goal: arenas that change how a fight is flown.

DoD: a planet arena (gravity, impact damage) and a star arena (gravity, heat damage), and one more from the brief's candidates; enemies take hazards into account; whether gravity bends rounds and missiles decided by playtest.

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
