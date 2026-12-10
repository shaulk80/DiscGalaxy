# Sound source

What the sound bake reads and writes: `subjects.json`, the ComfyUI `workflows`, the raw `renders` of the picks and, not committed, the `candidates` with their listening page. The game reads only the cut files one level up, in `game/sounds/`; this folder holds a `.gdignore`, so Godot neither imports nor exports it.

Steps, setup and prompts: `docs/sound-pipeline.md`. Models and their licences: `docs/decisions/0019-sound-sources-and-licences.md`.
