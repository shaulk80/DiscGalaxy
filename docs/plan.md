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

### M11 Choir and Skarn

Goal: two new enemy factions: Choir (mines and area control) and Skarn (cloak and strike).

DoD: two ships each; cloak, teleport and mines signaled so the player can read them; each beatable in at least two ways.

Ships (agreed 2026-12-23; values are first guesses):
- Choir minelayer: circles and leaves mines that blink, show their trigger ring and creep slowly toward the ship. Beat it: shoot the mines to clear a lane, or chase the layer, which has no other weapon.
- Choir verger (owner, 2026-12-24; rules and values in decision 0058): holds mid-range and throws a spinning branch that comes back, so it can hit twice; between throws the branch guards its front. It reflects cannon rounds by where they hit it, destroys missiles and mines, stops beams. Beat it: bait a throw, dodge or shield it and shoot while the branch is away, or get to its flank. Replaces the cantors (0057), which were flown and put aside.
- Skarn stalker (0059): cloaks, circles near, uncloaks on any side with a sound and a glow, fires a close burst, stays visible until the cloak recovers. Beat it: hit it in the glow, or chase it while it cannot cloak.
- Skarn marksman (0060): jumps to a spot marked 0.8 s before, near the view's edge, fires one heavy shot along a line, does so 2 to 4 times, recharges. Beat it: missile on the mark, or dodge and catch it recharging.
- Plan B (owner): a Skarn ship with two false images, for the stalker or the marksman if its playtest fails; a pull request of its own before task 6.

Rules: a cloak lasts about 4 s and recovers for about 5 s; when it runs out the ship uncloaks and attacks from where it is. A faint shimmer shows at every level, and no attack comes from a cloaked ship. No missile lock on a cloaked ship, but one already locked follows (not on the stalker's harder levels, nor after a teleport); shots, blasts and mines hit it; the pause screen only counts the cloaked. A teleport always has its mark and recharge, never lands on the ship or an asteroid, and is no answer to a hit. Choir mines hurt only the player, whose weapons can all shoot them.

Tasks (one pull request each; ground rules as in M10: first flown with a plain hull and existing sounds, then keep, change, drop or plan B; three levels from the start; the old enemies stay identical to `main`):
1. Loadout screen: a tab per group, room for ten kinds in the previews (decision 0055). Done 2026-12-23, hand test ok.
2. Minelayer: part `lay`, hostile mines in the fight step, shot down like missiles (decision 0056). Done 2026-12-23, hand test ok.
3. Verger, two pull requests (0058): a) the ship, the throw and the return; b) the guard and the reflection. Both done 2026-12-24. Cantors: branch `feat/m11-cantors`.
4. Stalker: a cloak any enemy can use, and a part `ambush`. Done 2026-12-25, hand test ok.
5. Marksman: parts `teleport` and `snipe` (decision 0060). Done 2026-12-25, hand test ok.
6. Looks and sounds of the kept ships.
7. Mixed, random and custom fights: minelayer with verger, stalker with marksman, one mix with older ships.
8. Hand test and tuning at each level, then the mixes with all three hulls. Closes M11.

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

Balance issue from the owner's M9 hand test (`docs/manual/M9.md`, task 7), how to solve it is open: the siege cannon on the heavy hull beat every fight of M9 standing still (war party on Hard in about 30 s), against the brief's "no loadout wins every fight". Owner: in the actual game it can be a late-game weapon, maybe with some restrictions. The shield fix did not solve it (decision 0045). M10's ships solve it in part: on Hard it lost to mortar with rocket boat and to the siege party in about 10 s, but still won raider with menders in 19 s.
