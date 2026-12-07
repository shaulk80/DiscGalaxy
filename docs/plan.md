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

### M5 Art direction

Goal: one art style and one ship size for ships, asteroids and space, chosen by flying them, and a pipeline that makes a new ship in that style cheaply.

DoD: a spike draws the player ship, the Brakk gunship, asteroids and a backdrop in both candidates, rendered sprites (ComfyUI) and richer line art (code), flown in the arena at three hull sizes; the owner picks style and size (a decision record that replaces the style part of 0003); the chosen size is in the data and the fights are retuned; the sprite always matches the hull polygon in the data; the pipeline (workflows, steps, model licences checked for commercial use) is in the repo; the existing ships, asteroids, debris, dust and background are in the chosen style.

Ground rules: the spike is throwaway; what loses is deleted and stays in git history. Ships are about 34 px long today (pirate 24 px), too small for detail, so size is picked with the style: the hulls grow in the data (collisions follow), not by camera zoom. Sprites are rendered top-down, nose along +X, lit evenly from above, so a turning ship carries no fixed sun; each sprite is cut to its hull polygon, so nothing opaque lies outside the collision shape. Renders run on the owner's local ComfyUI (path outside the repo) through its HTTP API; only models whose licence allows commercial use of outputs are used. Effects (rounds, beams, blasts, explosions) stay for M6.

Tasks (one pull request each):
1. Spike, richer line art and hull size: a spike setting on the loadout screen picks style and hull size (1x, 1.5x, 2x), applied to hull outlines and shield rings as the data loads, so collisions match the drawing. A second painter draws line art in code: filled hulls with panel lines and engine glow, Godot's 2D HDR glow, shaded asteroids with craters, a star field and a nebula backdrop. Headless check: each style and size starts a fight.
2. Spike, rendered sprites: licences of the installed image models checked first (Qwen-Image, Qwen-Image-Edit, Z-Image, Flux.2 klein), result noted for task 3's decision. A tool writes each hull's blockout from the data polygon at each size; a ComfyUI workflow renders the player ship and the gunship from it, plus a rock texture and a backdrop; a post-process cuts each sprite to its hull. A sprite painter draws ships from the textures, asteroids as their outline polygons filled with rock, and the backdrop. Spike files in `game/art/spike/`.
3. Pick: the owner flies both styles at each size in the training and gunship fights; decision 0017 records style, size and the model licences (replaces the style part of 0003); the losing painter and the spike setting are removed.
4. Hull size: the chosen size goes into the data for every hull and drone, with the values tied to it (shield radii, front shield, strike radius, distances where needed); Core tests follow; the owner plays each fight once and the retune is recorded.
5. Pipeline: for sprites, workflows and scripts in the repo, steps in `docs/art-pipeline.md`, and a headless check that fails when a ship sprite has opaque pixels outside its hull or leaves part of it empty; for line art, each hull's panel lines and glow points move into the data, so a new ship is data only.
6. Ships in style: player, pirate, gunship, raider and the practice drone and turret, with their hit flash, damage and repair states.
7. Arena in style: asteroids, debris, dust, backdrop and wall; the owner's hand test closes M5.

Owner answers (2026-12-07): ComfyUI is installed locally; hulls grow in the data rather than the camera zooming; the spike draws ships, asteroids and backdrop; the spike's enemy is the Brakk gunship.

### M6 Feel and sound

Goal: hits, kills and weapons feel heavy and readable.

DoD: explosions, hit-stop, clear hit feedback on hull and shield, sound effects for every existing weapon, hit and enemy signal, music for menus and fights, volume settings; no screen shake. Sound sources and their licences in a decision record.

### M7 Session loop

Goal: the full sandbox session: pick a hull and loadout, arena and difficulty, preview the enemies, fight 1-3 minutes, refit, repeat.

DoD: pickups (energy, repair), exit portal, training fight, single-enemy fights, mixed fights, a random mode; a loss screen that shows what hurt the player.

### M8 Hulls and weapons

Goal: three hulls that fly and fight differently, and a wider weapon list.

DoD: hulls defined in data (slots, turret or fixed mount, signature system); balanced, heavy (fixed forward gun) and fast (strong shield, fragile) hulls, each with its own signature system; variants for each weapon family; mines; a few hull-specific weapons; the loadout screen shows hulls and their slots.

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
