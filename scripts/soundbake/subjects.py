"""Reads game/sounds/source/subjects.json: what the bake renders for each sound id and how it cuts it."""

import json
from dataclasses import dataclass
from pathlib import Path

from result import fail, ok


@dataclass(frozen=True)
class Loop:
    """Where a loop is taken from the render, in seconds, and how long its end blends into its start.

    With `search`, the loop's length is moved by up to that many seconds either way to where its end matches its
    start best; music gives a whole number of bars as the length, and the search finds the beat.
    """

    start: float
    length: float
    crossfade: float
    search: float = 0


@dataclass(frozen=True)
class Candidate:
    """One render: a model, one of the sound's prompts, a seed."""

    sound_id: str
    model: str
    prompt_number: int
    prompt: str
    seed: int

    @property
    def name(self):
        return f"{self.model}-p{self.prompt_number}-s{self.seed}"


@dataclass(frozen=True)
class Sound:
    id: str
    models: tuple
    seconds: float
    prompts: tuple
    seeds: tuple
    keep: float
    loop: Loop | None
    pick: str
    inputs: dict
    alternates: tuple

    def candidates(self):
        return [
            Candidate(self.id, model, number, prompt, seed)
            for model in self.models
            for number, prompt in enumerate(self.prompts, start=1)
            for seed in self.seeds
        ]


@dataclass(frozen=True)
class Subjects:
    negative: str
    loudness_db: float
    peak_db: float
    models: dict
    sounds: tuple

    def select(self, only):
        """The sounds to work on: all, or those whose ids are given, separated by commas."""
        if not only:
            return ok(self.sounds)
        wanted = [name.strip() for name in only.split(",")]
        known = {sound.id for sound in self.sounds}
        unknown = [name for name in wanted if name not in known]
        if unknown:
            return fail(f"No sound {', '.join(repr(name) for name in unknown)} in subjects.json.")
        return ok(tuple(sound for sound in self.sounds if sound.id in wanted))


def read_sound(entry, seeds, models):
    unknown = [model for model in entry["models"] if model not in models]
    if unknown:
        return fail(f"Sound '{entry['id']}' names unknown models: {', '.join(unknown)}.")
    if "loop" not in entry and "keep" not in entry:
        return fail(f"Sound '{entry['id']}' needs 'keep' (seconds of a one-shot) or 'loop'.")
    loop = entry.get("loop")
    return ok(Sound(
        id=entry["id"],
        models=tuple(entry["models"]),
        seconds=float(entry["seconds"]),
        prompts=tuple(entry["prompts"]),
        seeds=tuple(entry.get("seeds", seeds)),
        keep=float(entry.get("keep", 0)),
        loop=Loop(float(loop["start"]), float(loop["length"]), float(loop["crossfade"]), float(loop.get("search", 0))) if loop else None,
        pick=entry.get("pick", ""),
        inputs=entry.get("inputs", {}),
        alternates=tuple(entry.get("alternates", ())),
    ))


def load(path: Path):
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        return fail(f"Cannot read {path}: {error}")
    try:
        sounds = []
        for entry in data["sounds"]:
            sound = read_sound(entry, data["seeds"], data["models"])
            if sound.failed:
                return sound
            sounds.append(sound.value)
        return ok(Subjects(data["negative"], data["loudnessDb"], data["peakDb"], data["models"], tuple(sounds)))
    except (KeyError, TypeError, ValueError) as error:
        return fail(f"{path} is malformed: {error!r}")
