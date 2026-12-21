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
- M7 Session loop: fights by group with a preview, result screen with damage by source, pickups, exit portal, mixed and random fights (decisions 0021 to 0024); enemy behaviors from the owner's playtest (0025 to 0028). Done 2026-12-13, PRs #57 to #68.
- M8 Hulls and weapons: three hulls in data with a signature system each, slots that fire from their pods, weapon variants, mines, a siege cannon whose shell the pilot detonates, loadout screen with hull cards (decisions 0029 to 0040). Done 2026-12-18, PRs #70 to #73, #75 to #83, #85.
- M9 Behavior parts and difficulty hooks: enemies as named phases with shared parts in data (decision 0041), Easy, Normal and Hard as overrides per enemy with a Difficulty row on the loadout screen (0042), enemies that react to a missile and to a raised shield (0043, 0044). Done 2026-12-20, PRs #86, #87, #89 to #93.
- Shield fix before M10: up for 1.5 s at most, then a 2.5 s cooldown, no recharge while up (decision 0045). Done 2026-12-20, PR #95.

### M10 Second ships for pirates, Brakk and Rustborn

Goal: three new enemies that ask for something the first three do not.

DoD: three new enemies, each beatable in at least two ways, each met alone and in mixed fights.

Ships (agreed with the owner, 2026-12-20; values are first guesses for M13 and M14):
- Brakk mortar, denies space: slow, large, armored; lobs salvos over asteroids onto several marked spots (where the ship is, where it is heading, beside its path), bursting one after another, so one shield does not cover them all. Beat it: get close, where every shot at its slow hull hits, and keep moving there, or keep changing direction at long range. It shells a ship right beside it too (owner's hand test, 2026-12-21). No rammer: the owner found the raider's ram too easy to dodge (0014, 0015).
- Pirate rocket boat, makes you deal with missiles: fast, fragile, keeps its distance, launches a signaled pair of slow homing missiles. Beat it: shoot them down or lead them into an asteroid while closing in, or dodge and chase it with the afterburner. Plan B: a boat that launches small attack drones.
- Rustborn mender, makes you choose targets: a pair that attacks in gun passes; one not hit for a moment repairs a damaged Rustborn ship (its mate or a raider) through a visible link; part of all damage stays. Beat it: hit the mender to cut the link, or catch both with one blast. Plan B: a ship that splits in two when broken.

Ground rules: each ship is first flown with a plain drawn hull and existing sounds; after that playtest the owner says keep, change or plan B (a pull request of its own, before task 4), and only a kept ship gets its sprite and sounds. New behavior is a part in Core with tests, the rest is data with Normal and Hard values. The three old enemies stay identical to `main` in scripted flights.

Tasks (one pull request each):
1. Mortar, playable: a `bombard` part, shells with marked spots, blasts that can hurt the player, single fight, decision 0046. A Core test flies a still, a straight and a circling ship; the salvo must hit all three.
2. Rocket boat, playable: homing missiles that stop at asteroids and can be shot down by rounds, beams and blasts; the shield takes their blast, Reflect sends them back, the player's missiles do not lock on them (owner); an edge arrow for those off screen; single fight, decision 0047.
3. Mender, playable: a `mend` part with the link, single fight as a pair, decision 0048.
4. Looks and sounds of the kept ships: sprites from candidate outlines, effects, sounds (Stable Audio first); the owner picks.
5. Mixed and random fights: mortar with rocket boat, raider with menders, all three new ships; the new kinds in the random fight; the fight list (9 to 15 entries) fits 1280 x 720.
6. Hand test and tuning: each new enemy at each level in mixed order, both ways to beat it, then the mixes with all three hulls; note whether the siege cannon still wins standing still (its balance stays in M14). Closes M10.

### M11 Choir and Skarn

Goal: two new enemy factions: Choir (mines and area control) and Skarn (cloak and strike).

DoD: two ships each; cloak and mines signaled so the player can read them; each beatable in at least two ways.

### M12 Arenas

Goal: arenas that change how a fight is flown.

DoD: a planet arena (gravity, impact damage) and a star arena (gravity, heat damage), and one more from the brief's candidates; enemies take hazards into account; whether gravity bends rounds and missiles decided by playtest.

### M13 Difficulty levels

Goal: Easy, Normal and Hard differ in how enemies fight.

DoD: values for all enemies at three levels (aim lead, reaction, coordination, wind-up length); signals stay honest on every level; whether Hard enemies avoid mines or react to signature systems is decided (left out of M9); how many pirates fire on the first pass at each level is decided (#88); the owner plays each enemy at each level, not always from Easy up to Hard, because knowing the fight by then hides the difference (M9 hand test).

### M14 Playtest and tuning

Goal: meet the brief's stage 1 "Done when" list.

DoD: the criteria in `docs/brief.md` answered by the owner after about 30 fights; tuning changes recorded; `v0.1.0` released as a draft the owner publishes.

Balance issue from the owner's M9 hand test (`docs/manual/M9.md`, task 7), how to solve it is open: the siege cannon on the heavy hull beats every fight standing still (war party on Hard in about 30 s), against the brief's "no loadout wins every fight". Owner: in the actual game it can be a late-game weapon, maybe with some restrictions. The shield fix did not solve it (decision 0045).
