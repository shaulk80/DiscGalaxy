"""Turns a raw render into the game's sound: silence trimmed, cut to length or made a seamless loop, leveled.

Audio is a float array of shape (samples, channels).
"""

import numpy as np
from scipy import signal

from result import fail, ok

SILENCE_DB = -50
LEAD_IN_S = 0.005
FADE_IN_S = 0.002
FADE_OUT_SHARE = 0.3
FADE_OUT_MAX_S = 0.3
LOUD_WINDOW_S = 0.4


def decibels_to_gain(decibels):
    return 10 ** (decibels / 20)


def audible(data):
    """Indexes of the samples louder than the silence threshold, relative to the peak."""
    loudness = np.abs(data).max(axis=1)
    return np.nonzero(loudness > loudness.max() * decibels_to_gain(SILENCE_DB))[0]


def trim(data, rate):
    """Cuts the silence at both ends, keeping a few milliseconds before the first sound."""
    heard = audible(data)
    if heard.size == 0:
        return data
    start = max(0, heard[0] - int(rate * LEAD_IN_S))
    return data[start:heard[-1] + 1]


def fade(data, rate, seconds, rising):
    length = min(len(data), int(rate * seconds))
    if length == 0:
        return data
    ramp = np.linspace(0, 1, length) if rising else np.linspace(1, 0, length)
    shaped = data.copy()
    if rising:
        shaped[:length] *= ramp[:, None]
    else:
        shaped[-length:] *= ramp[:, None]
    return shaped


def one_shot(data, rate, keep):
    """At most `keep` seconds from the first sound, faded in for a moment and out over its last part."""
    cut = trim(data, rate)[: int(rate * keep)]
    fade_out = min(FADE_OUT_MAX_S, FADE_OUT_SHARE * len(cut) / rate)
    return fade(fade(cut, rate, FADE_IN_S, rising=True), rate, fade_out, rising=False)


def moving_sums(values, window):
    """The sum of every `window` values in a row (a cumulative sum, so a long track takes no longer than a short one)."""
    sums = np.concatenate(([0.0], np.cumsum(values)))
    return np.maximum(sums[window:] - sums[:-window], 0)


def best_length(data, start, length, blend, search):
    """The loop length within `search` samples of `length` whose end sounds most like the loop's start.

    The start's first `blend` samples are compared with every place the end could be (normalized cross-correlation),
    so the blend joins the same beat and the waveforms add up instead of cancelling.
    """
    mono = data.mean(axis=1)
    start_part = mono[start:start + blend]
    end_part = mono[start + length - search:start + length + search + blend]
    match = signal.correlate(end_part, start_part, mode="valid", method="fft")
    energy = np.sqrt(moving_sums(end_part ** 2, blend))
    score = match / (energy * np.linalg.norm(start_part) + 1e-12)
    return length - search + int(np.argmax(score))


def loop(data, rate, spec):
    """`length` seconds from `start` whose end blends into its start over `crossfade` seconds (equal power)."""
    start = int(rate * spec.start)
    length = int(rate * spec.length)
    blend = int(rate * spec.crossfade)
    search = int(rate * spec.search)
    if blend == 0 or blend > length:
        return fail("A loop's crossfade must be longer than 0 and not longer than the loop.")
    if search >= length - blend or start + length + search + blend > len(data):
        needed = spec.start + spec.length + spec.search + spec.crossfade
        return fail(f"The render is {len(data) / rate:.1f} s; the loop needs {needed:.1f} s, and its search less than its length.")
    if search > 0:
        length = best_length(data, start, length, blend, search)
    segment = data[start:start + length + blend]
    looped = segment[:length].copy()
    angle = np.linspace(0, np.pi / 2, blend)[:, None]
    looped[:blend] = segment[:blend] * np.sin(angle) + segment[length:length + blend] * np.cos(angle)
    return ok(looped)


def loudest(data, rate):
    """The mean power of the loudest stretch of LOUD_WINDOW_S."""
    power = np.mean(data ** 2, axis=1)
    window = max(1, min(len(power), int(rate * LOUD_WINDOW_S)))
    return moving_sums(power, window).max() / window


def level(data, rate, loudness_db, peak_db):
    """Brings the loudest stretch to `loudness_db` RMS, unless the peak would pass `peak_db`."""
    power = loudest(data, rate)
    peak = np.abs(data).max()
    if power == 0 or peak == 0:
        return data
    gain = min(decibels_to_gain(loudness_db) / np.sqrt(power), decibels_to_gain(peak_db) / peak)
    return data * gain


def shape(data, rate, sound, subjects):
    if sound.loop:
        shaped = loop(data, rate, sound.loop)
        if shaped.failed:
            return shaped
        data = shaped.value
    else:
        data = one_shot(data, rate, sound.keep)
    return ok(level(data, rate, subjects.loudness_db, subjects.peak_db))
