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

### M8 Hulls and weapons

Goal: three hulls that fly and fight differently, and a wider weapon list.

DoD: hulls defined in data (slots, turret or fixed mount, signature system); balanced, heavy (siege cannon) and fast (strong shield, fragile) hulls, each with its own signature system; variants for each weapon family; mines; a few hull-specific weapons; the loadout screen shows hulls and their slots; each slot fires from its gun pod on the hull (issue #18).

Ground rules: hulls and weapons are data; a new weapon kind or signature system is Core code with tests. Each new hull gets its sprite from the art pipeline and each new weapon or system its look and sound (Stable Audio first) in the task that adds it; the owner picks. The pick of hull and weapons holds for the session (#19 stays later). Values are starting points; balance is for M13 and M14. Enemies do not react to signatures or mines until M9.

Tasks (one pull request each):
1. Hulls in data: `ship.json` becomes `hulls.json`, a list of hulls with an id and a name; each slot is an object with its mount (turret or fixed), its pod and its starting weapon, and each weapon says which mounts it fits. The current ship becomes the balanced hull with no change in feel; the loadout screen shows a hull picker only when there is more than one hull.
2. Hardpoints (#18): each slot fires from its pod. Turrets turn full circle and aim from the pod at the mouse point, so two guns converge on the cursor; a fixed mount fires along the nose. Rounds, beams, missiles and muzzle flashes leave from the pod.
3. Heavy hull: slow, armored, a larger outline; two turrets and a fixed forward slot that only its heavy gun fits (a hull-specific weapon: a slow, hard-hitting round along the nose; replaced in task 12). Sprite.
4. Fast hull: fast and fragile, two turret slots, a strong shield (cheaper per point absorbed); one weapon that fits only it, proposed in the task. Sprite.
5. Signature systems and Overcharge (balanced hull): one signature per hull on F, paid from the energy bar, with a cooldown and a HUD mark. Overcharge: for about 4 s combined fire has no penalty and the bar recharges fast; afterward the recharge stops for a few seconds.
6. Ram (heavy hull): an armored lunge forward; the prow deals heavy damage to an enemy it meets and the ship takes none from the ram.
7. Reflect (fast hull): an enemy round that meets the shield within a short window after it is raised flies back at its shooter and can hurt it; the window and its cooldown are set in the task.
8. Cannon and missile variants: a rapid and a heavy autocannon (data); a swarm missile, several small missiles per shot with a spread, each locking on its own.
9. Beam variants: a wide short beam that hits everything in a strip, and a long pulse beam that fires pulses with a reload.
10. Mines, the fourth family: laid at the pod, they arm after a delay, blink while armed and blow up when an enemy comes near or their time runs out; a cap on mines out; they never hurt the player (as missile blasts, decision 0007).
11. Loadout screen: each hull with its sprite, hull points, speed, signature and slots (turret or fixed); each slot offers only the weapons that fit it; each hull keeps its own pick for the session.
12. Hand test: the owner flies each hull with several loadouts in single and mixed fights; values tuned and recorded; closes M8. Flown 2026-12-18: all ok but the siege cannon, which becomes a turret whose shell the pilot detonates (decision 0040); its retest closes M8.

Owner answers (2026-12-13): signatures Overcharge (balanced), Ram (heavy), Reflect (fast); turrets turn full circle and aim from their pod at the mouse point.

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
