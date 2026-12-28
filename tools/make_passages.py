"""Makes the songs' passages (Content/songs): python3 tools/make_passages.py, with numpy and ffmpeg.

Each is two measures of 4/4 that begin with the song's six notes, for a flute with a harp under it. The sound is made here
from sine waves and a little breath: nothing is taken from the game. It prints how long each lasts, for Songs.cs.
"""
import pathlib
import subprocess

import numpy as np

RATE, TAIL = 44100, 1.6
OUT = pathlib.Path(__file__).resolve().parent.parent / "Content" / "songs"
PITCH = {"D": 74, "E": 76, "F": 77, "F#": 78, "G": 79, "A": 81, "B": 83, "C": 84, "D'": 86, "E'": 88, "F#'": 90, "G'": 91}
CHORDS = {"G": [55, 59, 62], "e": [52, 55, 59], "C": [48, 55, 64], "D": [50, 57, 66], "b": [47, 54, 62], "d": [50, 57, 65], "F": [53, 57, 60]}

# the melody (note and beats), the beats in a minute, the chords and their beats
SONGS = {
    "healing": ("C 1, B .5, G .5, A 1, G .5, E .5, F# .5, G .5, A 1, G 2", 72, "C 2, e 2, D 2, G 2"),
    "fortitude": ("D .75, D .25, G .75, G .25, A 1, B 1, C .5, A .5, B .5, D' .5, G 2", 108, "G 2, D 1, G 1, D 1, G 1, G 2"),
    "swiftfoot": ("G .5, A .5, G .5, B .5, G .5, D' .5, B .5, A .5, G .5, B .5, D' .5, E' .5, D' .5, B .5, G 1", 138, "G 2, G 2, e 2, G 2"),
    "fairy": ("D' .5, B .5, G .5, C .5, A .5, F# .5, B .5, G .5, A .5, F# .5, G .5, B .5, D' 2", 92, "G 1.5, D 1.5, G 1, D 1, G 3"),
    "sun": ("D .5, F# .5, A .5, G .5, B 1, D' 1, B .5, D' .5, F#' 1, G' 2", 96, "D 2, G 2, b 2, G 2"),
    "moon": ("D' 1, B .5, A .5, F# 1, E .5, D .5, E 1, F# .5, E .5, D 2", 72, "b 2, D 2, e 2, D 2"),
    # (Hyrule's Refrain, by its key in the game file)
    "time": ("A 1, D .5, F .5, A 1, D .5, F .5, E .5, G .5, C 1, E .5, F .5, D 1", 80, "d 2, F 2, C 3, d 1"),
}

breath = np.random.default_rng(1)


def parse(text):
    return [(name, float(beats)) for name, beats in (part.split() for part in text.split(","))]


def hertz(pitch):
    return 440 * 2 ** ((pitch - 69) / 12)


def flute(pitch, seconds):
    t = np.arange(int((seconds + 0.12) * RATE)) / RATE
    vibrato = 0.013 * np.clip((t - 0.25) / 0.4, 0, 1) * np.sin(2 * np.pi * 5 * t)
    phase = 2 * np.pi * np.cumsum(hertz(pitch) * 2 ** vibrato) / RATE
    tone = np.sin(phase) + 0.28 * np.sin(2 * phase) + 0.10 * np.sin(3 * phase) + 0.03 * np.sin(4 * phase)
    noise = np.convolve(breath.standard_normal(t.size), np.ones(6) / 6, "same") * 0.05 * (1 + 3 * np.exp(-30 * t))
    return (tone + noise) * np.minimum(1, t / 0.035) * np.clip((seconds + 0.1 - t) / 0.12, 0, 1) * 0.3


def harp(pitch):
    t = np.arange(int(1.8 * RATE)) / RATE
    return sum(np.sin(2 * np.pi * hertz(pitch) * k * t) * np.exp(-t * (2 + k)) / k ** 1.6 for k in (1, 2, 3, 4)) * 0.11 * np.minimum(1, t / 0.004)


def add(mix, sound, at):
    start = int(at * RATE)
    mix[start:start + sound.size] += sound[:mix.size - start]


def save(name, sound):
    samples = (sound / abs(sound).max() * 0.6 * 32767).astype("<i2")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "3", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                    str(OUT / f"{name}.ogg")], input=samples.tobytes(), check=True)


OUT.mkdir(parents=True, exist_ok=True)
for name, (melody, tempo, chords) in SONGS.items():
    beat = 60 / tempo
    notes, chords = parse(melody), parse(chords)
    length = sum(b for _, b in notes)
    assert length == sum(b for _, b in chords) == 8, name
    dry = np.zeros(int((length * beat + TAIL) * RATE))
    at = 0
    for note, beats in notes:
        add(dry, flute(PITCH[note], beats * beat * 0.95), at)
        at += beats * beat
    at = 0
    for chord, beats in chords:
        for i, pitch in enumerate(CHORDS[chord] + [CHORDS[chord][0] + 12]):
            add(dry, harp(pitch), at + i * min(0.12, beat / 4))
        at += beats * beat
    wet = dry.copy()
    for delay, gain in ((0.031, 0.30), (0.047, 0.25), (0.071, 0.20), (0.113, 0.16), (0.19, 0.12), (0.29, 0.08)):
        n = int(delay * RATE)
        wet[n:] += dry[:-n] * gain
    end = int(0.5 * RATE)
    wet[-end:] *= np.linspace(1, 0, end)
    save(name, wet)
    if name == "time":    # and as time turns back: the same the wrong way round, twice as fast
        back = wet[int(length * beat * RATE)::-2].copy()
        back[:2000] *= np.linspace(0, 1, 2000)
        save("time-back", back)
    print(name, round(length * beat, 2))
