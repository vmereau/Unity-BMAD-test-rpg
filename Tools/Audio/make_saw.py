"""Writes SFX_Saw_Shift.wav: a long two-man saw at work, about eight slow strokes, fading out (WorkShift plays it over the black of the fade).

Run:  python Tools/Audio/make_saw.py Assets/_Game/Art/Sounds/SFX/SFX_Saw_Shift.wav
Made from noise, not recorded: a stand-in until a real saw is chosen (it keeps the file name, so nothing is rewired).
"""
import sys
import wave

import numpy as np

RATE = 44100
rng = np.random.default_rng(5)


def band(signal, low, high):
    """Keeps low..high Hz, with soft edges."""
    spectrum = np.fft.rfft(signal)
    f = np.fft.rfftfreq(len(signal), 1 / RATE)
    spectrum *= 1 / (1 + (low / np.maximum(f, 1)) ** 6) / (1 + (f / high) ** 6)
    return np.fft.irfft(spectrum, len(signal))


def stroke(seconds, low, high, teeth):
    """Teeth dragged through wood: noise chopped at the rate the teeth pass, faster in the middle of the pull."""
    n = int(RATE * seconds)
    t = np.linspace(0, 1, n)
    speed = np.sin(np.pi * t) ** 0.6
    phase = np.cumsum(teeth * (0.35 + 0.65 * speed)) / RATE
    bite = 0.45 + 0.55 * (1 - (phase % 1)) ** 2
    return (band(rng.normal(size=n), low, high) * bite + 0.35 * band(rng.normal(size=n), 140, 420)) * speed


parts = []
for i in range(4):
    for seconds, low, high, teeth in ((0.42, 700, 3600, 105), (0.46, 500, 2700, 92)):   # down, then up
        parts += [stroke(seconds * rng.uniform(0.95, 1.05), low, high, teeth), np.zeros(int(RATE * rng.uniform(0.05, 0.08)))]
clip = np.concatenate(parts)
fade = int(RATE * 0.9)
clip[-fade:] *= np.linspace(1, 0, fade)
clip = clip / np.max(np.abs(clip)) * 0.7

with wave.open(sys.argv[1], "wb") as out:
    out.setnchannels(1)
    out.setsampwidth(2)
    out.setframerate(RATE)
    out.writeframes((clip * 32767).astype("<i2").tobytes())
print(f"{len(clip) / RATE:.1f} s")
