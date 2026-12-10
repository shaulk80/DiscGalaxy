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

### M6 Feel and sound

Goal: hits, kills and weapons feel heavy and readable.

DoD: explosions, clear hit feedback on hull and shield, sound effects for every existing weapon, hit and enemy signal, music for menus and fights, volume settings; no screen shake and no hit-stop (decision 0018). Sound sources and their licences in a decision record. Rounds, beams, missiles and blasts in the M5 style (decision 0017 left them as line art).

Ground rules: effects are drawn by code (brief), sized from the data, and bloom with the M5 glow. No screen shake, not even as a setting. Sounds play from what Core reports a step did (fired, hit, broke, signaled), never from timers in the view; event-to-sound, volume and pitch spread live in `game/data/sounds.json`. The repo is public, so every committed sound must be redistributable: CC0 first, then reworked by a local model in ComfyUI where the owner's feedback asks; music from a local model in ComfyUI. Only models whose licence allows commercial use of outputs; sources, models and licences in decision 0019, credits in About. Volumes on a Settings screen, saved between sessions; the backlog settings (#7, #12, #32) join it later.

Tasks (one pull request each):
1. Weapon effects: glowing tracer rounds (hostile ones in another color), muzzle flashes, a beam with a hot core, glow and a burn where it stops, missile exhaust trails; the line art goes.
2. Explosions and hit feedback: a kill flashes and bursts (fireball, embers, a smoke ring) sized by its hull, then the M5 wreck; a missile blast as a shockwave; hull and shield hits told apart at a glance, on targets and on the player (sparks and the white-hot flash on hull, a ripple on the shield ring where it struck); the HUD bar that lost points flashes.
3. Hit-stop: dropped on 2026-12-09 after the hand test, because it hurt the flight and fight dynamic (decision 0018); the code was reverted.
4. Sound spike and pick: Core reports what fired in a step (rounds, missile launches, beam start and stop, enemy wind-ups and bursts, strikes); a minimal player; two or three CC0 candidate sets for autocannon, hit and kill, switched by a spike key in the training fight. The owner picks; decision 0019; the spike key goes, the events stay.
5. Sounds for everything, two pull requests. 5a: audio buses (Master, Effects, Music), voice limits and pitch spread so autocannon fire does not pile up; every weapon (beam as a loop), afterburner, dash, shield. 5b: hits on hull and shield (ship and targets), kills, the ship breaking up, enemy signals (wind-ups, the raider's signal; its strike got its sound in the model sound spike). 5a's hand test found every CC0 sound "too arcade", so between 5a and 5b a sound spike makes all of them in ComfyUI (decision 0019): Stable Audio 3 Small-SFX first, LTX-2.5 second where it sounds better (in the owner's blind test: autocannon, blast, afterburner); a few candidates per sound, the owner picks; workflows and prompts in the repo, the steps in `docs/sound-pipeline.md`. 5b's new sounds are made the same way.
6. Settings and music, two pull requests. 6a: a Settings screen from the main menu with Master, Effects and Music sliders, saved in the user folder; `ShellFlowCheck` covers it. 6b: music model licence checked (added to 0019); a menu track and a fight track, looping, crossfaded on screen change.
7. Hand test: the owner plays every fight with sound; feedback and tuning recorded; closes M6.

Owner answers (2026-12-09): sound effects start from CC0 and are fine-tuned by a local model on the owner's feedback; music from a local model; sounds picked by an in-game spike; the Settings screen holds volumes only for now.

### M7 Session loop

Goal: the full sandbox session: pick a hull and loadout, arena and difficulty, preview the enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, training fight, single-enemy fights, mixed fights, a random mode; a loss screen that shows what hurt the player.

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
