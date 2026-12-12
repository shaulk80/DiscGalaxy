# DiscGalaxy: plan, M6 (closed)

Moved from `docs/plan.md` on 2026-12-12, when the owner's hand test of task 7 passed and closed M6. Hand tests: `docs/manual/M6.md`. Decisions: 0018, 0019, 0020.

## M6 Feel and sound

Goal: hits, kills and weapons feel heavy and readable.

DoD: explosions, clear hit feedback on hull and shield, sound effects for every existing weapon, hit and enemy signal, music for menus and fights, volume settings; no screen shake and no hit-stop (decision 0018). Sound sources and their licences in a decision record. Rounds, beams, missiles and blasts in the M5 style (decision 0017 left them as line art).

Ground rules: effects are drawn by code (brief), sized from the data, and bloom with the M5 glow. No screen shake, not even as a setting. Sounds play from what Core reports a step did (fired, hit, broke, signaled), never from timers in the view; event-to-sound, volume and pitch spread live in `game/data/sounds.json`. The repo is public, so every committed sound must be redistributable: CC0 first, then reworked by a local model in ComfyUI where the owner's feedback asks; music from a local model in ComfyUI. Only models whose licence allows commercial use of outputs; sources, models and licences in decision 0019, credits in About. Volumes on a Settings screen, saved between sessions; the backlog settings (#7, #12, #32) join it later.

Tasks (one pull request each):
1. Weapon effects: glowing tracer rounds (hostile ones in another color), muzzle flashes, a beam with a hot core, glow and a burn where it stops, missile exhaust trails; the line art goes. Done 2026-12-09, PR #42.
2. Explosions and hit feedback: a kill flashes and bursts (fireball, embers, a smoke ring) sized by its hull, then the M5 wreck; a missile blast as a shockwave; hull and shield hits told apart at a glance, on targets and on the player (sparks and the white-hot flash on hull, a ripple on the shield ring where it struck); the HUD bar that lost points flashes. Done 2026-12-09, PR #43.
3. Hit-stop: dropped on 2026-12-09 after the hand test, because it hurt the flight and fight dynamic (decision 0018); the code was reverted. PR #45.
4. Sound spike and pick: Core reports what fired in a step (rounds, missile launches, beam start and stop, enemy wind-ups and bursts, strikes); a minimal player; two or three CC0 candidate sets for autocannon, hit and kill, switched by a spike key in the training fight. The owner picks; decision 0019; the spike key goes, the events stay. Done 2026-12-09, PR #46.
5. Sounds for everything, two pull requests. 5a: audio buses (Master, Effects, Music), voice limits and pitch spread so autocannon fire does not pile up; every weapon (beam as a loop), afterburner, dash, shield. 5b: hits on hull and shield (ship and targets), kills, the ship breaking up, enemy signals (wind-ups, the raider's signal; its strike got its sound in the model sound spike). 5a's hand test found every CC0 sound "too arcade", so between 5a and 5b a sound spike makes all of them in ComfyUI (decision 0019): Stable Audio 3 Small-SFX first, LTX-2.5 second where it sounds better (in the owner's blind test: autocannon, blast, afterburner); a few candidates per sound, the owner picks; workflows and prompts in the repo, the steps in `docs/sound-pipeline.md`. 5b's new sounds are made the same way. 5a done 2026-12-09, PR #48; model sounds PRs #49, #50; 5b done 2026-12-11, PR #52.
6. Settings and music, two pull requests. 6a: a Settings screen from the main menu with Master, Effects and Music sliders, saved in the user folder; `ShellFlowCheck` covers it. 6b: music model licence checked (added to 0019); a menu track and a fight track, looping, crossfaded on screen change. 6a done 2026-12-11, PR #53 (decision 0020); 6b done 2026-12-11, PR #55: a calm "cosmos" fight track, the first one kept as `boss-music`, alternates for random arena music (#54).
7. Hand test: the owner plays every fight with sound; feedback and tuning recorded; closes M6. Done 2026-12-12: every fight played with sound, all in place, no tuning needed.

Owner answers (2026-12-09): sound effects start from CC0 and are fine-tuned by a local model on the owner's feedback; music from a local model; sounds picked by an in-game spike; the Settings screen holds volumes only for now.
