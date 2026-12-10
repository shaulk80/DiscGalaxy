# 0019: Sound sources and licences

Date: 2026-12-09. Decided by the owner after the M6 task 4 sound spike (`docs/manual/M6.md`, task 4). Planned as 0018 until decision 0018 took that number.

- **Rule:** the repo is public, so every committed sound must be redistributable. Sound effects start from CC0 packs; sounds the owner flags are reworked later by a local model in ComfyUI (M6 task 5), and music comes from a local model (M6 task 6b). Only models whose licence allows commercial use of their outputs; each model and its licence is added here before its first output is committed.
- **Packs:** three CC0 packs by Kenney, downloaded by the owner on 2026-12-09 from kenney.nl. Each zip's `License.txt` reads "License: (Creative Commons Zero, CC0)" and says the content is free to use in commercial projects, credit not mandatory. The zips are unpacked in `game/sounds/packs/`, which git ignores; only the sounds the game uses are copied to `game/sounds/`.

| Pack | Page | Licence |
| --- | --- | --- |
| Sci-fi Sounds 1.0 (2020-10-11) | https://kenney.nl/assets/sci-fi-sounds | CC0 1.0 |
| Impact Sounds 1.0 (2019-12-19) | https://kenney.nl/assets/impact-sounds | CC0 1.0 |
| Digital Audio | https://kenney.nl/assets/digital-audio | CC0 1.0 |

- **The spike:** three candidate sets of an autocannon shot, a hit and a kill, switched with F8 in a fight: A (Sci-fi `laserSmall_000`, Impact `impactMetal_heavy_000`, Sci-fi `explosionCrunch_000`), B (Sci-fi `laserRetro_000`, Sci-fi `impactMetal_004`, Sci-fi `explosionCrunch_002`), C (Digital Audio `phaserDown2`, Impact `impactPlate_heavy_001`, Sci-fi `lowFrequency_explosion_001`). The owner: "A for shot and kill, B for hit".
- **In the game:**

| File in `game/sounds/` | Sound id | From |
| --- | --- | --- |
| `autocannon.ogg` | `autocannon` | Sci-fi Sounds `laserSmall_000.ogg` |
| `hit.ogg` | `hit` | Sci-fi Sounds `impactMetal_004.ogg` |
| `kill.ogg` | `kill` | Sci-fi Sounds `explosionCrunch_000.ogg` |
| `missile.ogg` | `missile` (launch) | Digital Audio `phaserUp3.ogg` |
| `beam.ogg` | `beam` (loop) | Sci-fi Sounds `engineCircular_000.ogg` |
| `blast.ogg` | `blast` (missile explosion) | Sci-fi Sounds `lowFrequency_explosion_001.ogg` |
| `hostile-gun.ogg` | `hostile-gun` (pirates, practice turret) | Sci-fi Sounds `laserRetro_000.ogg` |
| `heavy-gun.ogg` | `heavy-gun` (Brakk gunship) | Sci-fi Sounds `laserLarge_000.ogg` |
| `afterburner.ogg` | `afterburner` (loop) | Sci-fi Sounds `thrusterFire_000.ogg` |
| `shield.ogg` | `shield` (raised) | Sci-fi Sounds `forceField_000.ogg` |
| `dash.ogg` | `dash` | Digital Audio `phaseJump1.ogg` |

The rows from `missile` down were picked by Claude for M6 task 5a, unheard, by name and length; the owner's hand test decides whether they stay (`docs/manual/M6.md`).

- **Sound model (2026-12-09):** the task 5a hand test found every sound "too arcade", so all of them, the task 4 picks included, are placeholders until a local model makes new ones. The owner chose Stable Audio 3 Small-SFX (Stability AI, May 2026) in ComfyUI, the files from the ungated Comfy-Org repackage (https://huggingface.co/Comfy-Org/stable-audio-3: `checkpoints/stable_audio_3_small_sfx.safetensors`, `text_encoders/t5gemma_b_b_ul2.safetensors`). Licence: Stability AI Community License (https://stability.ai/community-license-agreement): free for individuals and organizations under US $1M annual revenue; "You own any outputs generated from the Models"; outputs must not be used to create or improve a foundational generative model; registration with Stability is required for a "Commercial Purpose". The attribution duties apply to distributing the model, not its outputs. Compared and not chosen: MOSS-SoundEffect v2.0 (Apache 2.0, a young ComfyUI node), LTX-2.5 (video with audio), Xiaomi Dasheng-AudioGen and MiDashengLM-Gen (16 kHz); ruled out: ThinkSound, MMAudio, Woosh (non-commercial). ACE-Step 1.5 (MIT, music only) is the candidate for music (task 6b).
- **Blind comparison and second model (2026-12-10):** the owner rated Stable Audio 3 Small-SFX, LTX-2.5 in audio-only mode and MOSS-SoundEffect v2.0 blind, 1 to 5, on six effects with three variants each (one listener, a small sample). Mean scores: 3.0, 2.9 and 2.2. Stable Audio 3 stays the first model: better `hit` and `missile`, and about 0.6 s per further file against 7 s for LTX-2.5. LTX-2.5 is added as the second model for `autocannon`, `blast` and `afterburner`, which replaces "not chosen" above. MOSS is not used. MiniMax H3 is ruled out: its licence forbids using the model and its outputs in the US, the EU, the UK and South Korea. No model made a convincing `shield`; it needs new prompts.
- **LTX-2.5 licence:** [LTX-2.x Community License Agreement](https://github.com/Lightricks/LTX-2/blob/main/LICENSE-2_x) (as amended 2026-11-11): royalty-free under US $10M annual revenue, no registration, Lightricks claims no rights in outputs. Its Attachment A (item 5) requires saying clearly that content is machine generated. Section 6 forbids removing metadata, watermarks and provenance marks in furtherance of AI regulations and does not say whether trimming or converting a file counts, so keep a file's metadata where the format allows. The incorporated Acceptable Use Policy has not been read. Files used: `ltx-2.5-22b-distilled-transformer-nvfp4.safetensors`, `ltx-2.5-audio-vae-bf16.safetensors` and the text encoder `gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors`; their download source is recorded here with the first LTX-2.5 sound.
- **AI generated, said in About:** LTX-2.5 requires it (above) and Stability's [Use Policy](https://stability.ai/use-policy) forbids passing outputs off as made by a human, so the pull request that commits the first model-made sound, from either model, says in About that the sounds are AI generated and names the models.
- **Text encoders:** Stable Audio 3's T5Gemma is under the [Gemma Terms of Use](https://gemma.ai/resources/terms/): no registration, Google claims no rights in outputs (section 3.3). The licence of LTX-2.5's Gemma 4 encoder has not been read; it is read and added here before the first LTX-2.5 sound is committed.
- **Stability registration (2026-12-10):** not done while the game is free and non-commercial; the owner registers (https://stability.ai/community-license) before any paid content. Open, to ask Stability before either happens: whether donations count as "commercial advantage", and whether a registration covers sounds made before it.
- **Credit:** CC0 asks for none; About credits Kenney anyway.
- **How sounds play:** Core reports what a step did (shots, hits, break-ups, the beam's and the afterburner's start and stop, the shield coming up, a dash, wind-ups, bursts, strikes); `FightSounds` maps that to sound ids; `game/data/sounds.json` gives each id its volume, pitch spread, number of voices, whether it loops and whether it is positional (heard from where it happened, fading out at `hearingDistance` from the camera; the ship's own sounds are not). Hostile rounds of `heavyRoundDamage` and up sound as the heavy gun, as they look as fireballs. Every sound plays on the Effects bus; Effects and Music feed Master, which ends in a hard limiter (`game/default_bus_layout.tres`). Sounds pause with the tactical pause. A sound's file is `game/sounds/<id>.ogg`. The spike key and the candidate sets are gone.
- **Revisit when:** a sound is reworked by a model (add the model here) or a sound from another source is added (add the source and its licence here first).
