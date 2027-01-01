# Sound pipeline

How a sound effect or a music track gets into the game (decision 0019): a local model renders a few candidates of each sound from a prompt in ComfyUI, the owner picks one by ear, and the bake cuts it into `game/sounds/<id>.ogg`. The game plays a sound by its id (`game/data/sounds.json`, `SoundPlayer`) and a track by the screen it belongs to (`game/data/music.json`, `MusicPlayer`; a random one where several name the same screen, decision 0074); a missing file stays silent. Renders run on a local ComfyUI through its HTTP API, like the art bake (`docs/art-pipeline.md`).

## Files

| Path | What |
| --- | --- |
| `game/sounds/<id>.ogg` | What the game plays. Each file carries in its tags that it is AI generated and by which model (artist), and the ComfyUI workflow that made it (comment). |
| `game/sounds/source/subjects.json` | What the bake renders and how it cuts it: per sound id the models, prompts, render length, seeds, `keep` (seconds of a one-shot) or `loop`, the `pick`, and `inputs` for a model's further settings (a track's tempo and key). Also the loudness every sound is leveled to and the label of each model. |
| `game/sounds/source/workflows/` | The ComfyUI workflows, API format, one per model: `stable-audio-3.json`, `ltx-2.5.json` and, for music, `ace-step-1.5.json`. The bake fills the nodes titled Prompt, Negative (where there is one), Length, Seed and Save. |
| `game/sounds/source/renders/<id>.flac` | The raw render of each pick, as ComfyUI saved it (its workflow in the metadata), so a cut can be rerun without rendering. A sound's `alternates` (candidates the owner liked as well, kept for later) are kept beside it as `<id>--<candidate>.flac`; `cut` skips them. The raw renders of music are not committed (see Music). |
| `game/sounds/source/candidates/` | Every candidate render, its cut preview and the listening page `index.html`; not committed. |
| `scripts/sounds.ps1` | Runs a bake step: `render`, `listen`, `keep` or `cut`. |
| `scripts/soundbake/` | The bake, in Python: it runs on ComfyUI's own Python, which has numpy, scipy, soundfile and av. |

`game/sounds/source` holds a `.gdignore`, so Godot neither imports nor exports it.

## Setup, once per machine

1. Install ComfyUI (a tool that does not ship with the game). LTX-2.5 runs audio-only through a small custom node, `LtxAudioOnlyLocal` (`custom_nodes/ltx_audio_only/__init__.py` in the owner's install): it clones the model and sets the transformer options `run_vx`, `a2v_cross_attn` and `v2a_cross_attn` to false, the same switches as `LTXVAudioOnlyModel` in ComfyUI-LTXVideo.
2. Put the model files in ComfyUI's `models` folders: `stable_audio_3_small_sfx.safetensors` in `checkpoints`; `t5gemma_b_b_ul2.safetensors` and `gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors` in `text_encoders`; `ltx-2.5-22b-distilled-transformer-nvfp4.safetensors` in `diffusion_models`; `ltx-2.5-audio-vae-bf16.safetensors` in `vae`. For music: `acestep_v1.5_turbo.safetensors` in `diffusion_models`, `qwen_0.6b_ace15.safetensors` and `qwen_1.7b_ace15.safetensors` in `text_encoders`, `ace_1.5_vae.safetensors` in `vae`. Sources and licences: decision 0019.
3. Start ComfyUI; its API listens on http://127.0.0.1:8188. Another address goes to the bake as `-ComfyUi <address>`.
4. Set `COMFY_PYTHON` to the python.exe that runs ComfyUI (in a portable install, `python_embeded\python.exe`).

On an RTX 3060 12 GB a Stable Audio 3 render takes about a second; LTX-2.5 takes about a minute for the first seed of a prompt (the text encoder and the model swap places in memory) and about 7 s for each further seed.

## Steps

All steps run from the repo root; `-Only <id>` limits a step to one sound, `-Only <id>,<id>` to several.

```
.\scripts\sounds.ps1 render     # render each candidate (model x prompt x seed) that has no file yet; -Again renders them anew
.\scripts\sounds.ps1 listen     # cut every candidate as the game would get it, write candidates/index.html
.\scripts\sounds.ps1 keep       # copy each sound's pick from candidates/ to renders/<id>.flac, its alternates beside it
.\scripts\sounds.ps1 cut        # make game/sounds/<id>.ogg from renders/<id>.flac
```

A candidate is named `<model>-p<prompt>-s<seed>`, for example `ltx-2.5-p1-s2`: model, the prompt's number in the sound's list, seed. The listening page numbers the candidates of each sound in a shuffled order and shows their names only when "Show sources" is ticked; "List picks" gives the picks and notes as JSON. A pick goes into the sound's `pick` in `subjects.json`.

The cut, for a one-shot: silence trimmed at the start (5 ms kept before the first sound), at most `keep` seconds, a 2 ms fade-in and a fade-out over the last 30% (at most 0.3 s). For a loop: `length` seconds from `start`, its end blended into its start over `crossfade` seconds (equal power), so it wraps with no click or gap. Then every sound is leveled: its loudest 0.4 s to `loudnessDb` RMS (-16 dBFS), unless its peak would pass `peakDb` (-1 dBFS). How loud each sound plays next to the others is set in `game/data/sounds.json`, not in the file.

## A new sound

1. Give it an id in `game/data/sounds.json` and a place where Core reports it (`FightSounds`); a weapon's shot sound, a mine layer's, or a held beam's loop, needs no code: the weapon names it in `game/data/weapons.json` (`"sound"`, decisions 0036 to 0038). Nor do the shot and the wind-up of an enemy's weapon, its cloak (`"sound"`, `"offSound"`) or its teleport (`"sound"`, `"jumpSound"`): its file in `game/data/enemies/` names them (`"sound"`, `"windUpSound"`, decisions 0051 and 0061); these must be `positional`.
2. Add it to `subjects.json`: models, prompt, render length, `keep` or `loop`. Start with Stable Audio 3 alone (`"models": ["stable-audio-3"]`), two prompts and four seeds (`"seeds": [1, 2, 3, 4]`): it renders in about a second, while LTX-2.5 can take minutes per candidate when the GPU is short of memory.
3. `render -Only <id>`, `listen -Only <id>`, open `game/sounds/source/candidates/index.html`, pick. Only for a sound the owner calls "none good enough", add `ltx-2.5` to its models (or a new prompt), render and listen again for that sound alone.
4. Set `pick`, then `keep -Only <id>` and `cut -Only <id>`; run the game once (or `godot --headless --path game --import`) so Godot writes the `.import` file.
5. Commit the render (not that of a music track), the `.ogg`, its `.import` file and the `subjects.json` change.

## Music

A track is a sound whose model is `ace-step-1.5` (ComfyUI's own ACE-Step 1.5 nodes, the turbo model at 8 steps, as in ComfyUI's template). Its prompt is a list of tags (genre, instruments, mood, "instrumental", "no vocals"); the workflow's lyrics are `[Instrumental]`. Tempo and key come from the sound's `inputs` (`bpm`, `keyscale` on the node titled Prompt), so the loop can be measured in bars.

A track is cut as a loop that starts after the render's intro and ends before its outro: `start` and `length` are whole bars at the asked tempo (a 4/4 bar is `240 / bpm` seconds), `crossfade` blends its end into its start, and `search` lets the bake move the length by up to that many seconds to where the end matches the start best (the model does not keep the asked tempo exactly). Each track is leveled like every other sound; how loud it plays is `volumeDb` in `game/data/music.json`, which also says on which screens it plays and how long one track fades into the next. That leveling goes by the loudest moment, so tracks still differ by up to 5 dB on the whole: set `volumeDb` so that a new fight track ends up as loud (in LUFS) as the others.

Before the owner listens, check each render's level over time: ACE-Step sometimes falls silent halfway, leaves a hole of some seconds or fades out early. Render another seed for the first two, cut the loop a few bars shorter for the last. For a new fight track, three seeds of one prompt are enough, each style under its own id, so the owner can pick one of each.

The raw render of a track is about 10 MB, so git ignores it (`fight-*.flac` and `*-music*.flac` in `renders/`, decision 0074; a track with another kind of name needs its own line in `.gitignore`). It stays in `renders/` on the owner's machine, with a backup outside the repo. Only `cut` needs it; without it, `cut` leaves the track's `.ogg` as it is. To cut a track again on another machine, put the raw back into `renders/` from the backup, or render its pick again: prompt, seed, tempo and key are in `subjects.json`. The three tracks of M6 (`menu-music`, `fight-music`, `boss-music`) were committed before this rule and stay.

## Prompts

What was learned so far:

- One sound event per prompt, described by its parts in order ("a deep mechanical thump with a sharp metallic crack and a short tail"), ending in "Realistic cinematic sound design."; "arcade" style is what the owner does not want.
- Name in the prompt only what should be heard: a wind-up described as a rocket launcher being primed sounded like the launch itself; "a loading mechanism in a small turret" gave the quiet warning that was wanted (decision 0051).
- Both workflows run at cfg 1, so the negative prompt has no effect; it is kept for a later workflow with guidance.
- A loop prompt asks for "constant intensity"; Stable Audio 3 still tends to fade out toward the end of a render, so a loop is taken from its first seconds.
- In the owner's blind test (`docs/manual/M6.md`), Stable Audio 3 made the better hit and missile launch, LTX-2.5 the better autocannon, blast and afterburner; neither made a convincing shield.
- Fight music: calm, spacious prompts that hold some hope were liked; "dark ambient, deep drones, cold and lonely, suspense" was oppressive in all three seeds, and 140 BPM battle music distracted (decisions 0019, 0074).
- LTX-2.5 leaves a faint steady line near 16 kHz (about 13 dB above the band around it in an afterburner, but some 85 dB below the sound): not audible, so the bake does not filter it.

## Models

Only models whose licence allows commercial use of their outputs. Those in use (Stable Audio 3 Small-SFX, LTX-2.5, ACE-Step 1.5), their file sources and licences are in decision 0019. Before a workflow uses another model: read its licence and add it to 0019. LTX-2.5's licence asks to say that content is machine generated and to keep provenance metadata: the bake keeps the workflow in each file, and About says the sounds are AI generated.
