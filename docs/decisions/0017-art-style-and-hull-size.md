# 0017: Art style and hull size

Date: 2026-12-07. Decided by the owner after flying the M5 spike in the training and gunship fights, in line art, rich line art and rendered sprites, at hull sizes 1x, 1.5x and 2x (`docs/manual/M5.md`, tasks 1 and 2). Replaces the visual style part of decision 0003; its camera part stays.

- **Style: rendered sprites** for ships, asteroids and the sky. The owner: "Sprites are clear winner". Ships are rendered by an image model from a blockout of their hull outline in the data and cut to that outline, so nothing opaque lies outside the collision shape. Asteroids are their outlines filled with a rendered rock texture, shaded from the upper left. The sky is a rendered backdrop at 45% brightness under two layers of code-drawn stars ("right", owner). The brightest colors bloom with Godot's 2D glow.
- **Until each thing has its sprite:** what has none yet is drawn in code. The pirate, the raider, the practice drones and turret are filled hulls with panel lines (the spike's rich line art) until M5 task 6. Task 7 (2026-12-08) drew the rest of the arena in code to match: the wall as an energy barrier, the dust as crisp warm or cool specks (soft ones with a halo looked like motion blur at full speed, owner), asteroids shaded as round bodies, and debris as pieces of a broken hull's own sprite (the owner picked the barrier and the wreck shards); the backdrop stayed as rendered. Rounds, beams, blasts and the other effects stay line art until M6. The grid is gone: stars and dust show motion, asteroids and the wall show place.
- **Hull size: 2x** the stage 0 data: the player's ship about 68 px long, the pirate about 48 px. Both 1.5x and 2x looked right to the owner; 2x leaves room for sprite detail. Only hulls, shield rings and drones grow, so collisions follow the drawing. Speeds, distances, rounds, missiles, beams and blast radii stay as they are, so targets are easier to hit. M5 task 4 wrote the size into the data on 2026-12-07 and retuned what is tied to it (`docs/manual/M5.md`, task 4a); until then the game grew every hull by 2 as the data loaded. Zoom levels on the mouse wheel are a separate camera setting (issue #32): they scale the whole view, not the hulls.
- **Models:** only models whose licence allows commercial use of their outputs. In use, all Apache 2.0 (checked on the Hugging Face cards on 2026-12-07; Apache 2.0 places no terms on outputs):

| Model file in ComfyUI | Role | Source | Licence |
| --- | --- | --- | --- |
| `qwen-image-edit-2511-Q4_0.gguf` | hull renders | Qwen/Qwen-Image-Edit-2511 (GGUF quantization) | Apache 2.0 |
| `Qwen-Image-Edit-2511-Lightning-4steps-V1.0-bf16.safetensors` | hull renders, 4-step LoRA | lightx2v/Qwen-Image-Edit-2511-Lightning | Apache 2.0 |
| `qwen_2.5_vl_7b_fp8_scaled.safetensors` | hull text encoder | Comfy-Org/Qwen-Image_ComfyUI (upstream Qwen2.5-VL-7B-Instruct, Apache 2.0) | Apache 2.0 |
| `qwen_image_vae.safetensors` | hull VAE | Comfy-Org/Qwen-Image_ComfyUI (repackage of Qwen/Qwen-Image) | Apache 2.0 |
| `z_image_turbo_bf16.safetensors` | textures | Tongyi-MAI/Z-Image-Turbo | Apache 2.0 |
| `qwen_3_4b.safetensors` | texture text encoder | Comfy-Org/z_image_turbo (upstream Qwen3-4B, Apache 2.0) | Apache 2.0 |
| `z_ae.safetensors` | texture VAE | Comfy-Org/z_image_turbo `split_files/vae/ae.safetensors` (SHA-256 matched) | Apache 2.0 (repo licence) |

- **Not used:** FLUX.2 klein 9B and its base, under the FLUX Non-Commercial License. ComfyUI itself (GPL-3.0) is a tool and does not ship with the game.
- **Residual risk:** the texture VAE's repo gives no licence per file, and its size (335 MB) suggests it is the FLUX.1 autoencoder. The FLUX.1 [schnell] release that carries it is Apache 2.0, and Tongyi ships its own Z-Image VAE in its Apache 2.0 repo. If that ever matters (a store review, a publisher), switch the texture workflow to Tongyi's VAE file and rebake the rock and backdrop. Steam asks for a disclosure of AI-generated content (decision 0016); that is noted for the release.
- **Rejected:** line art (decision 0003's style), which the owner found weaker than rich line art in ships, rocks and sky ("all looks better"). Rich line art, which lost to the sprites; its hull drawing stays as the stand-in until task 6. A mix of sprite ships over code-drawn rocks. Hull sizes 1x (too small for detail) and 1.5x.
- **Removed (M5 task 3):** the spike rows on the loadout screen (style, hull size), the line art painter's ships, rocks and grid, the nebula, and the 1x and 1.5x sprites; they stay in git history.
- **Revisit when:** a new ship cannot be made in this style within one task, or the renders cannot be kept consistent across factions.
