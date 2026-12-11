"""Reads a render with the metadata ComfyUI wrote into it, and writes a game sound that carries it on.

ComfyUI stores the workflow it ran in a render's "prompt" tag. The game's Ogg Vorbis file keeps that workflow as
its comment and says in its artist tag that the sound is AI generated and by which model (decision 0019: LTX-2.5's
licence asks to keep provenance metadata and to say that content is machine generated).
"""

from pathlib import Path

import av
import soundfile

from result import fail, ok

VORBIS_COMPRESSION = 0.3

# libsndfile's Vorbis encoder overflows the stack when it gets a long track in one write, so it gets it in blocks.
WRITE_BLOCK_FRAMES = 1 << 15


def read(path: Path):
    try:
        data, rate = soundfile.read(path, always_2d=True)
    except (OSError, RuntimeError, soundfile.LibsndfileError) as error:
        return fail(f"Cannot read {path}: {error}")
    return ok((data, rate))


def workflow_of(path: Path):
    """The workflow ComfyUI stored in the render, or an empty text when it has none."""
    try:
        with av.open(str(path)) as container:
            return ok(container.metadata.get("prompt", ""))
    except (OSError, av.FFmpegError) as error:
        return fail(f"Cannot read the metadata of {path}: {error}")


def write_ogg(path: Path, data, rate, sound_id, model_label, workflow):
    try:
        with soundfile.SoundFile(
            path, "w", samplerate=rate, channels=data.shape[1], format="OGG", subtype="VORBIS",
            compression_level=VORBIS_COMPRESSION,
        ) as stream:
            stream.title = sound_id
            stream.artist = f"AI generated with {model_label}"
            stream.software = "ComfyUI"
            stream.comment = workflow
            for first in range(0, len(data), WRITE_BLOCK_FRAMES):
                stream.write(data[first:first + WRITE_BLOCK_FRAMES])
    except (OSError, RuntimeError, soundfile.LibsndfileError) as error:
        return fail(f"Cannot write {path}: {error}")
    return ok(path)
