# Sound pipeline

How a sound effect gets into the game (decision 0019): a local model renders a few candidates of each sound from a prompt in ComfyUI, the owner picks one by ear, and the bake cuts it into `game/sounds/<id>.ogg`. The game plays a sound by its id (`game/data/sounds.json`, `SoundPlayer`); a missing file stays silent. Renders run on a local ComfyUI through its HTTP API, like the art bake (`docs/art-pipeline.md`).

## Files

| Path | What |
| --- | --- |
| `game/sounds/<id>.ogg` | What the game plays. Each file carries in its tags that it is AI generated and by which model (artist), and the ComfyUI workflow that made it (comment). |
| `game/sounds/source/subjects.json` | What the bake renders and how it cuts it: per sound id the models, prompts, render length, seeds, `keep` (seconds of a one-shot) or `loop`, and the `pick`. Also the loudness every sound is leveled to and the label of each model. |
| `game/sounds/source/workflows/` | The ComfyUI workflows, API format, one per model: `stable-audio-3.json` and `ltx-2.5.json`. The bake fills the nodes titled Prompt, Negative, Length, Seed and Save. |
| `game/sounds/source/renders/<id>.flac` | The raw render of each pick, as ComfyUI saved it (its workflow in the metadata), so a cut can be rerun without rendering. |
| `game/sounds/source/candidates/` | Every candidate render, its cut preview and the listening page `index.html`; not committed. |
| `scripts/sounds.ps1` | Runs a bake step: `render`, `listen`, `keep` or `cut`. |
| `scripts/soundbake/` | The bake, in Python: it runs on ComfyUI's own Python, which has numpy, scipy, soundfile and av. |

`game/sounds/source` holds a `.gdignore`, so Godot neither imports nor exports it.

## Setup, once per machine

1. Install ComfyUI (a tool that does not ship with the game). LTX-2.5 runs audio-only through a small custom node, `LtxAudioOnlyLocal` (`custom_nodes/ltx_audio_only/__init__.py` in the owner's install): it clones the model and sets the transformer options `run_vx`, `a2v_cross_attn` and `v2a_cross_attn` to false, the same switches as `LTXVAudioOnlyModel` in ComfyUI-LTXVideo.
2. Put the model files in ComfyUI's `models` folders: `stable_audio_3_small_sfx.safetensors` in `checkpoints`; `t5gemma_b_b_ul2.safetensors` and `gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors` in `text_encoders`; `ltx-2.5-22b-distilled-transformer-nvfp4.safetensors` in `diffusion_models`; `ltx-2.5-audio-vae-bf16.safetensors` in `vae`. Sources and licences: decision 0019.
3. Start ComfyUI; its API listens on http://127.0.0.1:8188. Another address goes to the bake as `-ComfyUi <address>`.
4. Set `COMFY_PYTHON` to the python.exe that runs ComfyUI (in a portable install, `python_embeded\python.exe`).

On an RTX 3060 12 GB a Stable Audio 3 render takes about a second; LTX-2.5 takes about a minute for the first seed of a prompt (the text encoder and the model swap places in memory) and about 7 s for each further seed.

## Steps

All steps run from the repo root; `-Only <id>` limits a step to one sound.

```
.\scripts\sounds.ps1 render     # render each candidate (model x prompt x seed) that has no file yet; -Again renders them anew
.\scripts\sounds.ps1 listen     # cut every candidate as the game would get it, write candidates/index.html
.\scripts\sounds.ps1 keep       # copy each sound's pick from candidates/ to renders/<id>.flac
.\scripts\sounds.ps1 cut        # make game/sounds/<id>.ogg from renders/<id>.flac
```

A candidate is named `<model>-p<prompt>-s<seed>`, for example `ltx-2.5-p1-s2`: model, the prompt's number in the sound's list, seed. The listening page numbers the candidates of each sound in a shuffled order and shows their names only when "Show sources" is ticked; "List picks" gives the picks and notes as JSON. A pick goes into the sound's `pick` in `subjects.json`.

The cut, for a one-shot: silence trimmed at the start (5 ms kept before the first sound), at most `keep` seconds, a 2 ms fade-in and a fade-out over the last 30% (at most 0.3 s). For a loop: `length` seconds from `start`, its end blended into its start over `crossfade` seconds (equal power), so it wraps with no click or gap. Then every sound is leveled: its loudest 0.4 s to `loudnessDb` RMS (-16 dBFS), unless its peak would pass `peakDb` (-1 dBFS). How loud each sound plays next to the others is set in `game/data/sounds.json`, not in the file.

## A new sound

1. Give it an id in `game/data/sounds.json` and a place where Core reports it (`FightSounds`).
2. Add it to `subjects.json`: models, prompt, render length, `keep` or `loop`.
3. `render -Only <id>`, `listen -Only <id>`, open `game/sounds/source/candidates/index.html`, pick.
4. Set `pick`, then `keep -Only <id>` and `cut -Only <id>`; run the game once (or `godot --headless --path game --import`) so Godot writes the `.import` file.
5. Commit the render, the `.ogg`, its `.import` file and the `subjects.json` change.

## Prompts

What was learned so far:

- One sound event per prompt, described by its parts in order ("a deep mechanical thump with a sharp metallic crack and a short tail"), ending in "Realistic cinematic sound design."; "arcade" style is what the owner does not want.
- Both workflows run at cfg 1, so the negative prompt has no effect; it is kept for a later workflow with guidance.
- A loop prompt asks for "constant intensity"; Stable Audio 3 still tends to fade out toward the end of a render, so a loop is taken from its first seconds.
- In the owner's blind test (`docs/manual/M6.md`), Stable Audio 3 made the better hit and missile launch, LTX-2.5 the better autocannon, blast and afterburner; neither made a convincing shield.
- LTX-2.5 leaves a faint steady line near 16 kHz (about 13 dB above the band around it in an afterburner, but some 85 dB below the sound): not audible, so the bake does not filter it.

## Models

Only models whose licence allows commercial use of their outputs. Those in use, their file sources and licences are in decision 0019. Before a workflow uses another model: read its licence and add it to 0019. LTX-2.5's licence asks to say that content is machine generated and to keep provenance metadata: the bake keeps the workflow in each file, and About says the sounds are AI generated.
