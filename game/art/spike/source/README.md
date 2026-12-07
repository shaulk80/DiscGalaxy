# M5 spike: rendered sprites

Spike of M5 task 2 (`docs/plan.md`). Sprites won in task 3 (decision 0017), so it stays; task 5 turns it into the pipeline in `docs/art-pipeline.md`. This folder holds a `.gdignore`, so Godot neither imports nor exports it; the game reads only the cut files one level up, in `game/art/spike/`.

## Contents

- `subjects.json`: what is rendered: the hulls (`ship`, `brakk-gunship`) with prompt and seed, and the two textures (`rock`, `backdrop`) with prompt, seed and game size. A hull entry may carry its own `hull` and `mounts` (same format as `ship.json`): a candidate outline not in the data yet. Its sprite is cut into `candidates/` (not committed), not into the game.
- `workflows/hull-edit.json`: ComfyUI workflow (API format) that renders a hull from its blockout with Qwen-Image-Edit 2511 and the Lightning 4-step LoRA.
- `workflows/texture.json`: ComfyUI workflow that renders a texture from a prompt alone with Z-Image Turbo.
- `blockouts/`: each hull's outline from the data, flat grey on black, nose along +X, written by the bake. The player's ship carries marks for its mounts in `ship.json`: a dark bar per gun pod, a light disc for the engine, a dark square per thruster; its prompt says what each mark is.
- `renders/`: the raw images ComfyUI returned, kept so the cut can be rerun without rendering again.

## Running the bake

ComfyUI must run on the same machine (its launcher starts the API on http://127.0.0.1:8188; another address goes in `--comfyui=<address>`). Build the game's C# first (`dotnet build game/DiscGalaxy.csproj`), then from the repo root:

```
& $env:GODOT --headless --path game res://tools/SpriteBake.tscn -- blockouts
& $env:GODOT --headless --path game res://tools/SpriteBake.tscn -- render
& $env:GODOT --headless --path game res://tools/SpriteBake.tscn -- cut
```

`all` runs the three steps in turn; `--only=<id>` limits a step to one subject, for example `-- render --only=backdrop` after a prompt change. The first render loads the models and takes a few minutes on an RTX 3060 12 GB; later ones take seconds. The cut crops each hull render to the frame its blockout used, writes the sprite at the hull's size in the data (`ship.png`, 2 sprite pixels per arena pixel) and clears every pixel outside the hull outline, sampled 4x4 per pixel against the outline the collisions use. Textures are made seamless (blended with a copy moved by half) and scaled to their size.

## Model licences (checked 2026-12-07)

Checked on each model's Hugging Face card (license tag and card text); the LICENSE files themselves were not read.

| Model file in ComfyUI | Source | Licence | Used |
| --- | --- | --- | --- |
| `qwen-image-edit-2511-Q4_0.gguf` | Qwen/Qwen-Image-Edit-2511 (GGUF quantization) | Apache 2.0 | hulls |
| `Qwen-Image-Edit-2511-Lightning-4steps-V1.0-bf16.safetensors` | lightx2v/Qwen-Image-Edit-2511-Lightning | Apache 2.0 | hulls |
| `z_image_turbo_bf16.safetensors` | Tongyi-MAI/Z-Image-Turbo | Apache 2.0 | textures |
| `qwen-image-2512-Q4_0.gguf` | Qwen/Qwen-Image-2512 | Apache 2.0 | no |
| `Wuli-Qwen-Image-2512-Turbo-LoRA-2steps-V1.0-bf16.safetensors` | Wuli-art/Qwen-Image-2512-Turbo-LoRA | Apache 2.0 | no |
| `flux-2-klein-9b-Q8_0.gguf`, `flux-2-klein-base-9b-Q8_0.gguf` | black-forest-labs/FLUX.2-klein-9B (and base) | FLUX Non-Commercial License | no, not allowed for a commercial game |
| `qwen_2.5_vl_7b_fp8_scaled.safetensors` | Comfy-Org/Qwen-Image_ComfyUI (upstream Qwen2.5-VL-7B-Instruct, Apache 2.0) | Apache 2.0 | hulls, text encoder |
| `qwen_image_vae.safetensors` | Comfy-Org/Qwen-Image_ComfyUI | Apache 2.0 | hulls, VAE |
| `qwen_3_4b.safetensors` | Comfy-Org/z_image_turbo (upstream Qwen3-4B, Apache 2.0) | Apache 2.0 | textures, text encoder |
| `z_ae.safetensors` | Comfy-Org/z_image_turbo `split_files/vae/ae.safetensors` (SHA-256 matched) | Apache 2.0 (repo licence) | textures, VAE |

The text encoders and VAEs were checked in task 3; the residual risk of `z_ae` (likely the FLUX.1 autoencoder, no per-file licence) and its way out are in decision 0017. Apache 2.0 places no terms on outputs, so the game needs no notice for them. FLUX.2 klein 4B is Apache 2.0 but is not installed. ComfyUI itself (GPL-3.0) is a tool and does not ship with the game.

## Spike findings

- Qwen-Image-Edit kept each blockout's outline closely in one 4-step render each; it added exhaust plumes and the gunship's barrel past the outline, which the cut removes.
- Z-Image Turbo painted a usable rock texture at once. The backdrop took three prompts: it tends to a Milky Way band, and with cfg 1 there is no negative prompt, so naming what to avoid draws it in. The third render is kept and drawn at 45% brightness, so it stays behind the ships and the HUD.
