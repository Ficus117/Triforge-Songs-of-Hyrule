"""Makes the flute's notes (Content/notes): python3 tools/make_notes.py, with numpy and ffmpeg.

One file for each semitone, from C sharp (00: low D lowered) to D sharp (14: high D raised). The sound is made here
from sine waves and a little breath: nothing is taken from the game.
"""
import pathlib
import subprocess

import numpy as np

RATE, SECONDS, LOWEST = 44100, 2.6, 73
OUT = pathlib.Path(__file__).resolve().parent.parent / "Content" / "notes"

breath = np.random.default_rng(1)
t = np.arange(int(SECONDS * RATE)) / RATE
for i in range(15):
    pitch = 440 * 2 ** ((LOWEST + i - 69) / 12)
    vibrato = 0.013 * np.clip((t - 0.3) / 0.5, 0, 1) * np.sin(2 * np.pi * 5 * t)
    phase = 2 * np.pi * np.cumsum(pitch * 2 ** (vibrato * 1.0)) / RATE
    tone = np.sin(phase) + 0.28 * np.sin(2 * phase) + 0.10 * np.sin(3 * phase) + 0.03 * np.sin(4 * phase)
    noise = np.convolve(breath.standard_normal(t.size), np.ones(6) / 6, "same") * 0.05 * (1 + 3 * np.exp(-30 * t))
    level = np.minimum(1, t / 0.03) * np.clip((SECONDS - t) / 1.4, 0, 1)
    dry = (tone + noise) * level
    wet = dry.copy()
    for delay, gain in ((0.031, 0.22), (0.047, 0.18), (0.071, 0.14), (0.113, 0.10)):
        n = int(delay * RATE)
        wet[n:] += dry[:-n] * gain
    samples = (wet / 2.2 * 0.6 * 32767).astype("<i2")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "3", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                    str(OUT / f"{i:02}.ogg")], input=samples.tobytes(), check=True)
