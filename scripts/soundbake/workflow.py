"""A ComfyUI workflow in API format from game/sounds/source/workflows, filled in for one candidate.

The bake fills the nodes it finds by title: "Prompt" (text, or tags for a music model), "Negative" (text; a workflow
without a negative prompt has no such node), "Length" (seconds, frames at the node's frame rate, or the value of a
number node that feeds several others), "Seed" (seed, noise_seed or a number node's value) and "Save" (the output
file's prefix). A sound's "inputs" in subjects.json set further inputs by node title, such as a music track's tempo.
"""

import copy
import json
import math
from pathlib import Path

from result import fail, ok

REQUIRED_TITLES = ("Prompt", "Length", "Seed", "Save")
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
    """The inputs of the node with that title, or None when the workflow has none."""
    return next((node["inputs"] for node in nodes.values() if node.get("_meta", {}).get("title") == title), None)


def first_key(node_inputs, keys):
    return next(key for key in keys if key in node_inputs)


def frames(seconds, frame_rate):
    """LTX wants a frame count of 8k+1."""
    return 1 + LTX_FRAME_STEP * math.ceil(seconds * frame_rate / LTX_FRAME_STEP)


def set_length(length, seconds):
    if "frames_number" in length:
        length["frames_number"] = frames(seconds, length["frame_rate"])
    else:
        length[first_key(length, ("seconds", "value"))] = seconds


def set_inputs(nodes, settings):
    """Sets each {title: {input: value}} of a sound's "inputs"; an unknown title or input fails."""
    for title, values in settings.items():
        node_inputs = inputs(nodes, title)
        unknown = [key for key in values if node_inputs is None or key not in node_inputs]
        if unknown:
            return fail(f"The workflow has no node titled {title} with the inputs {', '.join(unknown)}.")
        node_inputs.update(values)
    return ok(nodes)


def fill(template, candidate, negative, seconds, prefix, settings):
    nodes = copy.deepcopy(template)
    prompt = inputs(nodes, "Prompt")
    prompt[first_key(prompt, ("text", "tags"))] = candidate.prompt
    negative_inputs = inputs(nodes, "Negative")
    if negative_inputs is not None:
        negative_inputs["text"] = negative
    set_length(inputs(nodes, "Length"), seconds)
    seed = inputs(nodes, "Seed")
    seed[first_key(seed, ("noise_seed", "seed", "value"))] = candidate.seed
    inputs(nodes, "Save")["filename_prefix"] = prefix
    return set_inputs(nodes, settings)
