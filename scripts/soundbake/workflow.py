"""A ComfyUI workflow in API format from game/sounds/source/workflows, filled in for one candidate.

The bake fills the nodes it finds by title: "Prompt" and "Negative" (text), "Length" (seconds, or frames at the
node's frame rate), "Seed" (seed or noise_seed) and "Save" (the output file's prefix).
"""

import copy
import json
import math
from pathlib import Path

from result import fail, ok

REQUIRED_TITLES = ("Prompt", "Negative", "Length", "Seed", "Save")
LTX_FRAME_STEP = 8


def load(path: Path):
    try:
        nodes = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        return fail(f"Cannot read the workflow {path}: {error}")
    titles = {node.get("_meta", {}).get("title") for node in nodes.values()}
    missing = [title for title in REQUIRED_TITLES if title not in titles]
    if missing:
        return fail(f"The workflow {path.name} has no node titled {', '.join(missing)}.")
    return ok(nodes)


def inputs(nodes, title):
    return next(node["inputs"] for node in nodes.values() if node.get("_meta", {}).get("title") == title)


def frames(seconds, frame_rate):
    """LTX wants a frame count of 8k+1."""
    return 1 + LTX_FRAME_STEP * math.ceil(seconds * frame_rate / LTX_FRAME_STEP)


def set_length(length, seconds):
    if "frames_number" in length:
        length["frames_number"] = frames(seconds, length["frame_rate"])
    else:
        length["seconds"] = seconds


def fill(template, candidate, negative, seconds, prefix):
    nodes = copy.deepcopy(template)
    inputs(nodes, "Prompt")["text"] = candidate.prompt
    inputs(nodes, "Negative")["text"] = negative
    set_length(inputs(nodes, "Length"), seconds)
    seed = inputs(nodes, "Seed")
    seed["noise_seed" if "noise_seed" in seed else "seed"] = candidate.seed
    inputs(nodes, "Save")["filename_prefix"] = prefix
    return nodes
