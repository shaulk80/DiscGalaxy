# Art source

What the sprite bake reads and writes: `subjects.json`, the ComfyUI `workflows`, the hull `blockouts`, the planets' `layouts` and the raw `renders`. The game reads only the cut files one level up, in `game/art/`; this folder holds a `.gdignore`, so Godot neither imports nor exports it.

Steps, setup and prompts: `docs/art-pipeline.md`. Models and their licences: `docs/decisions/0017-art-style-and-hull-size.md`.
