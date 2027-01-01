# Art pipeline

How a ship, a texture or the sky gets into the game in the style of decision 0017: rendered sprites, hulls at 2x the stage 0 size. A ship is rendered by an image model from a blockout of its hull outline in the data and cut to that outline, so nothing opaque lies outside the collision shape. Renders run on a local ComfyUI through its HTTP API; the bake tool, a headless Godot scene, does the rest.

## Files

| Path | What |
| --- | --- |
| `game/art/<id>.png` | What the game draws: a hull's sprite (a player hull's id in `hulls.json`, such as `balanced`, `drone`, `turret`, an enemy's id in `game/data/enemies/`, or a kind of debris in `game/data/debris.json`) or a texture (`rock`, `backdrop`, the planets' surfaces `planet-...`). `ArtSprites` loads them by id; a missing file is drawn in code instead. |
| `game/art/source/subjects.json` | What the bake renders: hulls (id, seed, prompt) and textures (id, seed, size, prompt, `seamless`: false for one that does not repeat, `denoise` for one with a layout). |
| `game/art/source/workflows/` | The ComfyUI workflows, API format: `hull-edit.json` (a hull from its blockout, Qwen-Image-Edit 2511 with the 4-step Lightning LoRA) `texture.json` (a texture from a prompt, Z-Image Turbo) and `texture-from-layout.json` (the same over a layout). |
| `game/art/source/layouts/` | The rough pictures that some planets' surfaces are painted over (decision 0073). |
| `game/art/source/blockouts/` | Each hull's outline from the data, flat grey on black, nose along +X, written by the bake. A player hull carries marks for its parts in `hulls.json`: a dark bar per gun pod (each slot's `pod`), a light disc for the engine, a dark square per thruster (`mounts`). |
| `game/art/source/renders/` | The raw images ComfyUI returned, kept so a cut can be rerun without rendering. |
| `game/art/source/candidates/` | Sprites of candidate outlines, not committed (see below). |
| `scripts/bake.ps1` | Runs a bake step: `blockouts`, `render`, `cut`, `all`, or `check`. |
| `game/tools/` | The bake (`SpriteBake`) and its parts; not exported. |
| `game/checks/SpriteFitCheck` | The check that every hull sprite fits its hull; `build.ps1` runs it. |

`game/art/source` holds a `.gdignore`, so Godot neither imports nor exports it.

## Setup, once per machine

1. Install ComfyUI (any recent install; ComfyUI is GPL-3.0, a tool that does not ship with the game) and the custom node ComfyUI-GGUF, which loads the quantized hull model.
2. Put the model files in ComfyUI's `models` folders: `qwen-image-edit-2511-Q4_0.gguf` and `z_image_turbo_bf16.safetensors` in `diffusion_models` (or `unet`), `Qwen-Image-Edit-2511-Lightning-4steps-V1.0-bf16.safetensors` in `loras`, `qwen_2.5_vl_7b_fp8_scaled.safetensors` and `qwen_3_4b.safetensors` in `text_encoders`, `qwen_image_vae.safetensors` and `z_ae.safetensors` in `vae`. Sources and licences: decision 0017.
3. Start ComfyUI; its API listens on http://127.0.0.1:8188. Another address goes to the bake as `-ComfyUi <address>`.
4. Set `GODOT` to the Godot .NET console exe (or put `godot` on PATH), as for `build.ps1`.

The first render after ComfyUI starts loads the models and takes a few minutes on an RTX 3060 12 GB; later ones take seconds.

## Steps

All steps run from the repo root; `-Only <id>` limits a step to one subject.

```
.\scripts\bake.ps1 blockouts            # write the blockouts from the data
.\scripts\bake.ps1 render               # send blockouts and texture prompts to ComfyUI, keep the renders
.\scripts\bake.ps1 cut                  # make the game's sprites and textures from the renders
.\scripts\bake.ps1 all                  # the three in turn
.\scripts\bake.ps1 check                # does every hull sprite fit its hull?
```

The cut crops each hull render to the frame its blockout used, scales it to the hull's size in the data (2 sprite pixels per arena pixel) and clears every pixel outside the outline, sampled 4x4 per pixel against the outline the collisions use. It then measures the sprite against the hull and fails when it does not fit (the file is still written, to look at). Textures are made seamless (blended with a copy moved by half), unless they say `"seamless": false`, and scaled to their size.

## A new ship

1. Put its hull in the data: an enemy in its own file `game/data/enemies/<id>.json` (nose along +X, at the 2x size), or a player hull in `game/data/hulls.json` with its slots and mounts.
2. Add a hull subject to `subjects.json`: the enemy's or the hull's id, a seed, and a prompt (below).
3. `.\scripts\bake.ps1 blockouts -Only <id>` and look at the blockout in `game/art/source/blockouts/`.
4. `.\scripts\bake.ps1 render -Only <id>`, then `cut -Only <id>`. Look at the sprite; if the model ignored part of the outline, or the cut fails, try another seed or make the prompt clearer, and render again.
5. Run the game once (or `godot --headless --path game --import`) so Godot writes the sprite's `.import` file. An enemy's or a player hull's sprite is drawn by its id with no code change (decision 0031); the practice drones use `drone` and the turret `turret`. Anything else needs a line in `SpritePainter`.
6. For an enemy with a mortar or a mine layer: run `.\scripts\bake.ps1 check` and put the middle of the mouth it reports into the data as `muzzle`, or the wind-up glows beside the mouth (decisions 0051 and 0061).
7. Fly it: the bump should happen where the sprite's edge is.
8. Commit the blockout, the render, the sprite and its `.import` file with the data change. `build.ps1` runs the fit check.

The drones are round: their hull is a 64-corner circle of the radius of the first drone in the first arena file (`game/data/arenas/asteroid-field.json`) without a gun (`drone`) or with one (`turret`). The game scales the one sprite to each drone's radius. The turret's barrel is drawn in code on top, so it can turn toward the ship; its sprite is the platform only.

When a hull changes in the data, its sprite no longer fits and the check fails: rerun `blockouts`, `render` and `cut` for it. A cut alone is enough only when the outline's bounding box stayed the same and the render still covers the new outline.

## A new kind of debris

A kind of debris (decision 0068) is baked like a hull. Put it into `game/data/debris.json`: an `outline` around its middle, at the largest size it is used at, and the `circles` it is bumped by, which must follow the outline to within 10 px (`DebrisCatalogTests`). Add a hull subject with its id, then `blockouts`, `render` and `cut`. Prompts say "No lights, nothing glows" and keep the metal scorched and dull, so nobody takes a wreck for a live enemy. An arena places it in its `debris` list. Set `mipmaps/generate=true` in its `.import` file.

## A new planet

A planet's surface is a flat square picture that the shader wraps once over a ball (decision 0073). Add a texture subject `planet-<name>` with `"size": 1024` and `"seamless": false`, then `render` and `cut`, import it, set `mipmaps/generate=true` in its `.import` file, and add it to `surfaces` in `game/data/art/planet.json` with the color of its dust. Describe the ground ("canyons, dark basalt regions, hundreds of small craters"), filling the frame and evenly lit. With seas and land in the prompt, or "frozen world", the model paints the continents of Earth. For such a planet put a rough square picture of its coasts, in the colors it should have, into `game/art/source/layouts/<id>.png` and give the subject a `"denoise"`: how far the render may leave the layout, 0 to 1. At 0.58 the coasts stay and the detail is the model's; at 0.75 it goes its own way. Ask for a "satellite photograph from high orbit", and for "green lowlands" rather than forests, or it draws trees as large as mountains.

## Hit, damage and repair

One sprite per hull serves every state; the game draws the states over it in code (`HullSprite`), so a new ship gets them with no extra render. A hit flashes the sprite white-hot for a moment (its colors brightened, with a white veil, so it blooms). Burn marks show as the hull falls: four soot blotches, one more below 80%, 60%, 40% and 20% of the hull left, with glowing embers below 30%. `ScorchLayout` in Core places them inside the outline, sized by the hull's area, the same marks every time; they turn with the ship and go away as a raider repairs. A ship repairing itself pulses green. Every damaged ship also has a hull bar below it (`HullBarLayer`, decision 0064).

A hull that breaks up falls apart in pieces of the same sprite (`ShardLayout`, `WreckArt`): four to seven wedges, more for a larger hull, that fly apart white-hot and fade, so a new ship gets its wreck with no extra render either. `WreckCheck` in `build.ps1` checks that the pieces of every hull in `subjects.json` cover it exactly; run in a window with `-- --shots=<folder>`, it saves a sheet of every wreck.

## Prompts

A hull prompt that works with Qwen-Image-Edit: start with what to make of the silhouette ("Turn the flat grey silhouette into a ... seen exactly from above, top-down orthographic view, nose pointing right"), then "Keep the exact outline, size and position of the silhouette and paint nothing outside it", then the faction's colors and parts, what each blockout mark is (for a ship with mounts), and end with "Flat even lighting from straight above, no cast shadows, no perspective. Pure black background. Clean hand-painted 2D game sprite." Even lighting matters: a turning ship carries no fixed sun.

What was learned so far:

- A plain grey disc as blockout is enough for a round drone; the prompt says what goes in the middle (a sensor eye, a turret ring).
- Qwen-Image-Edit keeps a blockout's outline closely in one 4-step render; it adds exhaust plumes and barrels past the outline, which the cut removes.
- Black panel lines and rivets are fine; the fit check counts only patches of black background inside the hull as unpainted (more than 1% fails).
- Look at every sprite: the fit check does not see parts left in the blockout's grey, nor a ship painted askew. Loose parts in a prompt (robot arms, an upright mortar tube) bring that on; "armor plates cover the whole silhouette to its edges" keeps it away (decision 0051).
- Nothing on a hull may glow where the ship warns before it attacks: a bright spot in the middle hid the mortar's wind-up (decision 0051).
- With the models partly out of memory a render takes about a minute on the RTX 3060; try one seed per outline before the rest.
- Render a few seeds of each candidate: one seed can leave part of the hull unpainted (the cut fails) or paint exhaust flames at the nose. For the gunship's prow hull (decision 0027) four seeds of two outlines gave the owner enough to pick from.
- Z-Image Turbo runs at cfg 1, so there is no negative prompt: naming what to avoid draws it in. Describe only what should be there. The backdrop tended to a Milky Way band; the kept render is drawn at 45% brightness so it stays behind ships and HUD.
- When the model leaves a gap in a design that is otherwise right, paint the gap in the raw render and cut again; asking the model to redraw the repaired picture added noise all over it. Say so in the decision, since a new render brings the gap back (decision 0061).

## Candidate outlines

To compare outlines before one goes into the data, give a hull subject its own `hull`, `mounts` (same format as in `hulls.json`) and `pods` (a list of points) and a new id. The bake renders it like any other hull but cuts its sprite into `game/art/source/candidates/` (not committed), and the game never sees it. Once the owner picks, the outline goes into the data and the candidate subjects are removed.

## Models

Only models whose licence allows commercial use of their outputs. Those in use and their licences are in decision 0017, with one residual risk (the texture VAE). Before a workflow uses another model: read its licence on the model card and add a row to the table in 0017.
