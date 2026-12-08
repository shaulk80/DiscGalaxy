# DiscGalaxy: plan, M5 (closed)

Moved from `docs/plan.md` on 2026-12-08, when the owner's hand test of task 7 passed and closed M5. Hand tests: `docs/manual/M5.md`. Decision: 0017.

## M5 Art direction

Goal: one art style and one ship size for ships, asteroids and space, chosen by flying them, and a pipeline that makes a new ship in that style cheaply.

DoD: a spike draws the player ship, the Brakk gunship, asteroids and a backdrop in both candidates, rendered sprites (ComfyUI) and richer line art (code), flown in the arena at three hull sizes; the owner picks style and size (a decision record that replaces the style part of 0003); the chosen size is in the data and the fights are retuned; the sprite always matches the hull polygon in the data; the pipeline (workflows, steps, model licences checked for commercial use) is in the repo; the existing ships, asteroids, debris, dust and background are in the chosen style.

Ground rules: the spike is throwaway; what loses is deleted and stays in git history. Ships are about 34 px long today (pirate 24 px), too small for detail, so size is picked with the style: the hulls grow in the data (collisions follow), not by camera zoom. Sprites are rendered top-down, nose along +X, lit evenly from above, so a turning ship carries no fixed sun; each sprite is cut to its hull polygon, so nothing opaque lies outside the collision shape. Renders run on the owner's local ComfyUI (path outside the repo) through its HTTP API; only models whose licence allows commercial use of outputs are used. Effects (rounds, beams, blasts, explosions) stay for M6.

Tasks (one pull request each):
1. Spike, richer line art and hull size: spike setting on the loadout screen, hulls grown as the data loads, a rich line art painter. Done 2026-12-07, PR #33.
2. Spike, rendered sprites: model licences checked, a bake tool (blockouts from the data, local ComfyUI, cut to the hull), a sprite painter. Done 2026-12-07; the owner picked Sprites.
3. Pick: the owner flies both styles at each size in the training and gunship fights; decision 0017 records style, size and the model licences (replaces the style part of 0003); the losing painter and the spike setting are removed. Done 2026-12-07: sprites at 2x.
4. Hull size and ship outline, two pull requests. 4a: the chosen size goes into the data for every hull and drone, with the values tied to it (shield radii, front shield, strike radius, distances where needed); Core tests follow; the owner plays each fight once and the retune is recorded. 4b: the player's ship gets a new, wider outline (owner, 2026-12-07): swept-back wings with a gun pod per slot, a main engine at the back, side thrusters inside the outline; pods, engine and thrusters are points in `ship.json`, marked on the blockout, and the flames leave from them; two or three candidates rendered, the owner picks. Slots fire from the center until M8. 4a done 2026-12-07, PR #36; 4b done 2026-12-07: candidate A, pods mid-wing.
5. Pipeline: workflows and scripts in the repo, steps in `docs/art-pipeline.md`, and a headless check that fails when a ship sprite has opaque pixels outside its hull or leaves part of it empty. Done 2026-12-08: `scripts/bake.ps1`, `SpriteFitCheck`.
6. Ships in style: player, pirate, gunship, raider and the practice drone and turret, with their hit flash, damage and repair states. Done 2026-12-08: white-hot flash, burn marks, green repair pulse (owner); hand test passed.
7. Arena in style: asteroids, debris, dust, backdrop and wall; the owner's hand test closes M5. Done 2026-12-08, PR #40: debris as wreck shards and an energy barrier wall (owner), asteroids shaded as round bodies, crisp dust specks (soft ones blurred at speed); hand test passed.

Owner answers (2026-12-07): ComfyUI is installed locally; hulls grow in the data rather than the camera zooming; the spike draws ships, asteroids and backdrop; the spike's enemy is the Brakk gunship.
