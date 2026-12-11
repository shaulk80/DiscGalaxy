"""The sound bake (docs/sound-pipeline.md): makes the game's sounds in game/sounds from prompts, on a local ComfyUI.

Steps:
    render  render every candidate (model x prompt x seed) of each sound that has no file yet into candidates/
    listen  cut every candidate as the game would get it and write candidates/index.html to pick from
    keep    copy each sound's pick (subjects.json) from candidates/ to renders/<id>.flac, its alternates to
            renders/<id>--<candidate>.flac
    cut     make game/sounds/<id>.ogg from renders/<id>.flac

Run it with ComfyUI's own Python (numpy, scipy, soundfile, av): scripts/sounds.ps1 finds it.
"""

import argparse
import shutil
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import audiofile  # noqa: E402
import listen  # noqa: E402
import shaping  # noqa: E402
import subjects as subjects_file  # noqa: E402
import workflow  # noqa: E402
from comfy import Comfy  # noqa: E402
from result import fail, ok  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
SOUNDS = ROOT / "game" / "sounds"
SOURCE = SOUNDS / "source"
CANDIDATES = SOURCE / "candidates"
RENDERS = SOURCE / "renders"
OUTPUT_PREFIX = "discgalaxy"


def candidate_path(candidate):
    return CANDIDATES / candidate.sound_id / f"{candidate.name}.flac"


def model_of(candidate_name):
    return candidate_name.split("-p")[0]


def render(subjects, sounds, options):
    comfy = Comfy(options.comfyui)
    templates = {}
    for model in subjects.models:
        loaded = workflow.load(SOURCE / "workflows" / f"{model}.json")
        if loaded.failed:
            return loaded
        templates[model] = loaded.value
    wanted = [c for sound in sounds for c in sound.candidates() if options.again or not candidate_path(c).exists()]
    # One model after the other, and a prompt's seeds in a row, so ComfyUI keeps the models and the text loaded.
    wanted.sort(key=lambda c: (c.model, c.sound_id, c.prompt_number, c.seed))
    by_id = {sound.id: sound for sound in sounds}
    failures = 0
    for number, candidate in enumerate(wanted, 1):
        sound = by_id[candidate.sound_id]
        prefix = f"{OUTPUT_PREFIX}/{candidate.sound_id}/{candidate.name}"
        print(f"[{number}/{len(wanted)}] {candidate.sound_id} {candidate.name}", flush=True)
        graph = workflow.fill(templates[candidate.model], candidate, subjects.negative, sound.seconds, prefix, sound.inputs.get(candidate.model, {}))
        if graph.failed:
            print(f"  {graph.error}", flush=True)
            failures += 1
            continue
        made = comfy.run(graph.value)
        if made.failed:
            print(f"  {made.error}", flush=True)
            failures += 1
            continue
        path = candidate_path(candidate)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(made.value)
    return fail(f"{failures} of {len(wanted)} renders failed.") if failures else ok()


def cut_file(source, target, sound, subjects, model):
    read = audiofile.read(source)
    if read.failed:
        return read
    data, rate = read.value
    shaped = shaping.shape(data, rate, sound, subjects)
    if shaped.failed:
        return fail(f"{source.name}: {shaped.error}")
    graph = audiofile.workflow_of(source)
    if graph.failed:
        return graph
    target.parent.mkdir(parents=True, exist_ok=True)
    return audiofile.write_ogg(target, shaped.value, rate, sound.id, subjects.models[model], graph.value)


def preview(subjects, sounds, _options):
    previewed = []
    failures = []
    for sound in sounds:
        made = []
        for candidate in sound.candidates():
            source = candidate_path(candidate)
            if not source.exists():
                continue
            target = source.parent / "preview" / f"{candidate.name}.ogg"
            written = cut_file(source, target, sound, subjects, candidate.model)
            if written.failed:
                failures.append(written.error)
                continue
            made.append(candidate)
        previewed.append((sound, made))
    page = CANDIDATES / "index.html"
    page.parent.mkdir(parents=True, exist_ok=True)
    page.write_text(listen.page(previewed), encoding="utf-8")
    print(f"{sum(len(made) for _, made in previewed)} candidates: {page}")
    return fail("\n".join(failures)) if failures else ok()


def kept_renders(sound):
    """Each candidate to keep and where its render goes: the pick as the sound's render, each alternate beside it."""
    picked = [(sound.pick, RENDERS / f"{sound.id}.flac")] if sound.pick else []
    return picked + [(name, RENDERS / f"{sound.id}--{name}.flac") for name in sound.alternates]


def keep(_subjects, sounds, _options):
    """Alternates are renders the owner liked as well, kept for later (a random track in the arena); cut skips them."""
    failures = []
    for sound in sounds:
        for name, target in kept_renders(sound):
            source = CANDIDATES / sound.id / f"{name}.flac"
            if not source.exists():
                failures.append(f"{sound.id}: the candidate {source} does not exist; render it first.")
                continue
            RENDERS.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, target)
            print(f"{sound.id}: kept {name} as {target.name}")
    return fail("\n".join(failures)) if failures else ok()


def cut(subjects, sounds, _options):
    failures = []
    for sound in sounds:
        source = RENDERS / f"{sound.id}.flac"
        if not source.exists():
            continue
        if not sound.pick:
            failures.append(f"{sound.id}: renders/{source.name} exists but subjects.json names no pick (its model).")
            continue
        written = cut_file(source, SOUNDS / f"{sound.id}.ogg", sound, subjects, model_of(sound.pick))
        if written.failed:
            failures.append(written.error)
            continue
        print(f"{sound.id}: {written.value}")
    return fail("\n".join(failures)) if failures else ok()


STEPS = {"render": render, "listen": preview, "keep": keep, "cut": cut}


def parse_arguments():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("step", choices=sorted(STEPS))
    parser.add_argument("--only", default="", help="one sound id from subjects.json, or several separated by commas")
    parser.add_argument("--comfyui", default="http://127.0.0.1:8188", help="ComfyUI's address")
    parser.add_argument("--again", action="store_true", help="render candidates that already have a file again")
    return parser.parse_args()


def main():
    options = parse_arguments()
    subjects = subjects_file.load(SOURCE / "subjects.json")
    if subjects.failed:
        print(subjects.error)
        return 1
    sounds = subjects.value.select(options.only)
    if sounds.failed:
        print(sounds.error)
        return 1
    done = STEPS[options.step](subjects.value, sounds.value, options)
    if done.failed:
        print(done.error)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
