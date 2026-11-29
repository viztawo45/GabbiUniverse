"""Render the app's original ambient loop as 16-bit PCM, using Python's standard library."""
from array import array
from math import exp, pi, sin
from pathlib import Path
import wave

RATE = 24_000
SECONDS = 48
TAU = 2 * pi
CHORDS = ((48, 55, 62, 64), (45, 52, 59, 60), (41, 48, 55, 57), (43, 50, 57, 62))


def frequency(note):
    return 440 * (2 ** ((note - 69) / 12))


def render():
    mix = array("d", [0.0]) * (RATE * SECONDS)
    for chord_index, chord in enumerate(CHORDS):
        start = chord_index * 12 - 3
        for voice, note in enumerate(chord):
            f = frequency(note)
            phase = voice * 0.8
            for i in range(RATE * 18):
                t = i / RATE
                fade = sin(pi * min(1, t / 6) / 2) ** 2
                fade *= sin(pi * min(1, (18 - t) / 6) / 2) ** 2
                carrier = TAU * f * t
                pad = sin(carrier + phase) + 0.24 * sin(carrier * 2 + phase)
                pad += 0.17 * sin(carrier * 1.0016 + phase + 0.8)
                mix[(start * RATE + i) % len(mix)] += pad * fade * 0.041

        for offset, note in ((2.2, chord[2] + 12), (6.1, chord[3] + 12), (9.0, chord[1] + 12)):
            f = frequency(note)
            note_start = int((chord_index * 12 + offset) * RATE)
            for i in range(RATE * 3):
                t = i / RATE
                envelope = min(1, t / 0.10) * exp(-1.75 * t) * min(1, (3 - t) / 0.2)
                bell = sin(TAU * f * t) + 0.18 * sin(TAU * f * 2.01 * t)
                mix[(note_start + i) % len(mix)] += bell * envelope * 0.046

    samples = array("h", (round(sample * 32767) for sample in mix))
    path = Path(__file__).with_name("Assets") / "ambiance.wav"
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, RATE, len(samples), "NONE", "not compressed"))
        output.writeframes(samples.tobytes())


if __name__ == "__main__":
    render()
