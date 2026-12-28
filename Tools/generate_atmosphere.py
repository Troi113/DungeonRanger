"""
The dungeon's layered atmosphere for DungeonRanger, synthesized from code (no samples).

Writes two 16-bit stereo WAV files of exactly the same length to Assets/Audio/Resources/Music/:
  dungeon_calm.wav    exploring: a low drone, slow pads, a cave draught, water drips and a rare
                      harp note. 56 BPM, no drums.
  dungeon_battle.wav  fighting: the same chords in double time (112 BPM): driving low strings,
                      war drums, a shaker and short brass stabs. Played on top of the calm layer.

The game starts both together and only raises the battle layer in a big fight
(PrototypeMusic, PrototypeCombatIntensity), so they must stay in step: change BPM, BARS or
CHORDS here and both follow. The battle layer has no build-up, because it can fade in anywhere.

Run: python3 Tools/generate_atmosphere.py [calm] [battle]   (both by default; under a minute)
"""
import math
import os
import random
import struct
import sys
import wave

from generate_music import BRASS, CELLO, OUT, RATE, STRINGS, freq, pluck, reverb, timpani, tone

BPM = 56
BAR = 4 * 60 / BPM
BARS_PER_CHORD = 2
# Root (drone and ostinato) and the pad above it.
CHORDS = [("A1", ("A2", "E3", "C4")), ("A1", ("A2", "E3", "B3")), ("F1", ("F2", "C3", "A3")), ("C2", ("G2", "E3", "C4")),
          ("D2", ("A2", "F3", "D4")), ("A1", ("A2", "E3", "C4")), ("F1", ("F2", "C3", "A3")), ("E1", ("E2", "B2", "G#3")),
          ("A1", ("A2", "E3", "C4")), ("D2", ("A2", "F3", "D4")), ("F1", ("F2", "C3", "A3")), ("E1", ("E2", "B2", "G#3"))]
CHORD_SECONDS = BAR * BARS_PER_CHORD
SECONDS = CHORD_SECONDS * len(CHORDS)
TAIL = 6.0


class StereoTrack:
    def __init__(self):
        self.length = int(SECONDS * RATE)
        size = self.length + int(TAIL * RATE)
        self.sides = [0.0] * size, [0.0] * size
        self.bass = [0.0] * size  # stays out of the echo, which booms on some low notes

    def add(self, start, samples, gain, pan=0.0):
        """pan: -1 left, 0 middle, 1 right (equal power)."""
        angle = (pan + 1) * math.pi / 4
        begin = int(start * RATE)
        for side, share in zip(self.sides, (math.cos(angle), math.sin(angle))):
            amount = gain * share
            for i in range(begin, min(len(side), begin + len(samples))):
                side[i] += samples[i - begin] * amount

    def add_bass(self, start, samples, gain):
        begin = int(start * RATE)
        for i in range(begin, min(len(self.bass), begin + len(samples))):
            self.bass[i] += samples[i - begin] * gain

    def write(self, name, mix, level):
        folded = []
        for index, side in enumerate(self.sides):
            # A slightly later right side makes the echo wide.
            wet = reverb(side if index == 0 else [0.0] * 180 + side[:-180], 1.0)
            both = [dry * (1 - mix) + echo * mix + bass for dry, echo, bass in zip(side, wet, self.bass)]
            # Fold the tail onto the start so the loop point is seamless.
            loop = both[:self.length]
            for i, value in enumerate(both[self.length:]):
                loop[i] += value
            folded.append(loop)
        peak = max(max(abs(v) for v in side) for side in folded) or 1.0
        scale = level / peak * 32767
        path = os.path.join(OUT, name)
        with wave.open(path, "wb") as out:
            out.setnchannels(2)
            out.setsampwidth(2)
            out.setframerate(RATE)
            out.writeframes(b"".join(struct.pack("<hh", int(a * scale), int(b * scale)) for a, b in zip(*folded)))
        print(f"wrote {path} ({self.length / RATE:.1f}s)")


def draught():
    """Air moving through the halls: noise through a slowly wandering low-pass filter, without its rumble."""
    count = int(SECONDS * RATE)
    blend = 2 * RATE
    out = []
    low = lower = rumble = 0.0
    for i in range(count + blend):
        t = 2 * math.pi * (i % count) / count
        gust = 0.5 + 0.28 * math.sin(t * 5) + 0.22 * math.sin(t * 8 + 1.3)
        cut = 0.02 + 0.04 * gust
        low += cut * (random.uniform(-1, 1) - low)
        lower += cut * (low - lower)
        rumble += 0.02 * (lower - rumble)
        out.append((lower - rumble) * gust)
    # The extra seconds melt into the start, so the end runs straight on into it.
    for i in range(blend):
        share = i / blend
        out[i] = out[i] * math.sqrt(share) + out[count + i] * math.sqrt(1 - share)
    return out[:count]


def drip():
    """A water drop: a short high ping that slides up a little."""
    hz = random.uniform(900, 1700)
    out = []
    phase = 0.0
    for i in range(int(0.16 * RATE)):
        t = i / RATE
        phase += 2 * math.pi * hz * (1 + 1.6 * t) / RATE
        out.append(math.sin(phase) * math.exp(-t * 34) * min(1.0, t * 900))
    return out


def shake(accent):
    count = int(0.07 * RATE)
    last = 0.0
    out = []
    for i in range(count):
        noise = random.uniform(-1, 1)
        out.append((noise - last) * math.exp(-i / RATE * 60) * accent)
        last = noise
    return out


def calm():
    random.seed(71)
    track = StereoTrack()
    pads = {}
    for i, (root, pad) in enumerate(CHORDS):
        start = i * CHORD_SECONDS
        key = (root, pad)
        if key not in pads:
            pads[key] = ([tone(CELLO, freq(root), CHORD_SECONDS - 1.5, 3.0, 4.0, detune=(0,))],
                         [tone(STRINGS, freq(note), CHORD_SECONDS - 2.0, 3.6, 4.5, vibrato=0.002, detune=(-7, 0, 6)) for note in pad])
        drone, voices = pads[key]
        track.add_bass(start, drone[0], 0.09)
        for voice, pan in zip(voices, (-0.5, 0.5, 0.0)):
            track.add(start, voice, 0.075, pan)
        # One lonely harp note, now and then two; some chords have none.
        if i % 4 != 3:
            at = start + BAR * random.choice((0.5, 0.75, 1.0))
            track.add(at, pluck(freq(random.choice(pad)) * 2, 3.5, 0.55), 0.1, random.uniform(-0.6, 0.6))
            if random.random() < 0.35:
                track.add(at + BAR * 0.5, pluck(freq(random.choice(pad)) * 2, 3.5, 0.45), 0.07, random.uniform(-0.6, 0.6))
    track.add(0, draught(), 0.9)
    at = 2.0
    while at < SECONDS - 1:
        track.add(at, drip(), random.uniform(0.05, 0.11), random.uniform(-0.9, 0.9))
        at += random.uniform(3.5, 9.0)
    track.write("dungeon_calm.wav", mix=0.5, level=0.4)


def battle():
    random.seed(72)
    track = StereoTrack()
    beat = BAR / 8  # double time
    pattern = (0, 0, 12, 0, 7, 0, 10, 7)  # semitones over the root, two notes to the beat
    low, high, tick = timpani(freq("A1"), 1.2), timpani(freq("E2"), 0.7), [shake(0.6), shake(1.0)]
    notes, stabs = {}, {}
    for i, (root, pad) in enumerate(CHORDS):
        start = i * CHORD_SECONDS
        base = freq(root) * (2 if freq(root) < 60 else 1)
        for step in range(BARS_PER_CHORD * 16):
            at = start + step * beat / 2
            hz = base * 2 ** (pattern[step % 8] / 12)
            if hz not in notes:
                notes[hz] = tone(CELLO, hz, beat * 0.32, 0.008, 0.09, detune=(-6, 6)), tone(STRINGS, hz * 2, beat * 0.25, 0.008, 0.07, detune=(-5, 5))
            push = 1.0 if step % 4 == 0 else 0.72
            track.add(at, notes[hz][0], 0.34 * push, -0.25)
            track.add(at, notes[hz][1], 0.12 * push, 0.35)
            track.add(at, tick[step % 2], 0.05, 0.5)
        for half in range(BARS_PER_CHORD * 2):  # four fast beats each
            at = start + half * beat * 4
            track.add(at, low, 0.5)
            track.add(at + beat * 1.5, low, 0.3)
            track.add(at + beat * 2, high, 0.34, 0.3)
            if half % 2:
                for k in range(4):
                    track.add(at + beat * 3 + k * beat / 4, high, 0.12 + 0.05 * k, 0.3)
            for note, pan in zip(pad, (-0.4, 0.1, 0.5)):
                if note not in stabs:
                    stabs[note] = tone(BRASS, freq(note), beat * 0.7, 0.03, 0.25, detune=(-5, 5))
                track.add(at, stabs[note], 0.075 if half % 2 else 0.1, pan)
    track.write("dungeon_battle.wav", mix=0.18, level=0.95)


if __name__ == "__main__":
    layers = {"calm": calm, "battle": battle}
    for layer in sys.argv[1:] or layers:
        layers[layer]()
