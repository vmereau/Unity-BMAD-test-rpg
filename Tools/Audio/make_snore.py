"""Writes SFX_Snore_Loop.wav: three snores of a sleeping man, looping without a seam (the pauses are part of the clip).

Run:  python Tools/Audio/make_snore.py Assets/_Game/Art/Sounds/SFX/SFX_Snore_Loop.wav
Made from noise and pulses, not recorded: a stand-in until a real snore is chosen (it keeps the file name, so nothing is rewired).
"""
import sys
import wave

import numpy as np

RATE = 44100
rng = np.random.default_rng(11)


def band(signal, low, high):
    """Keeps low..high Hz, with soft edges."""
    spectrum = np.fft.rfft(signal)
    f = np.fft.rfftfreq(len(signal), 1 / RATE)
    spectrum *= 1 / (1 + (low / np.maximum(f, 1)) ** 6) / (1 + (f / high) ** 6)
    return np.fft.irfft(spectrum, len(signal))


def resonance(length, freq, decay):
    t = np.arange(int(RATE * length)) / RATE
    return np.sin(2 * np.pi * freq * t) * np.exp(-t / decay)


def envelope(n, attack, release, power=1.4):
    t = np.linspace(0, 1, n)
    return np.clip(np.minimum(t / attack, (1 - t) / release), 0, 1) ** power


def inhale(seconds, pitch):
    """The palate flapping: pulses that ring in the throat and the nose, over rushing air."""
    n = int(RATE * seconds)
    out = np.zeros(n + RATE)
    at = 0.0
    ring = sum(a * resonance(0.09, f, d) for f, d, a in ((165, 0.022, 1.0), (330, 0.014, 0.7), (690, 0.008, 0.45), (1350, 0.004, 0.22)))
    while at < seconds:
        i = int(at * RATE)
        burst = ring * rng.uniform(0.6, 1.0)
        burst += band(rng.normal(size=len(ring)), 200, 2400) * np.exp(-np.arange(len(ring)) / RATE / 0.010) * 0.5
        out[i:i + len(burst)] += burst
        rise = 1 + 0.35 * np.sin(np.pi * at / seconds)
        at += 1 / (pitch * rise * rng.uniform(0.86, 1.14))
    out = out[:n] + band(rng.normal(size=n), 300, 1800) * 0.22
    return out * envelope(n, 0.35, 0.18)


def exhale(seconds):
    """Air let go through loose lips."""
    n = int(RATE * seconds)
    t = np.arange(n) / RATE
    air = band(rng.normal(size=n), 350, 1500)
    flutter = 0.72 + 0.28 * np.sin(2 * np.pi * (15 - 4 * t / seconds) * t)
    return air * flutter * envelope(n, 0.22, 0.6) * 0.55


parts = []
for pitch, breath_in, hold, breath_out, pause in ((31, 1.55, 0.25, 1.35, 0.85), (27, 1.75, 0.3, 1.25, 1.0), (34, 1.4, 0.2, 1.5, 0.95)):
    snore = inhale(breath_in, pitch)
    parts += [snore / np.max(np.abs(snore)), np.zeros(int(RATE * hold)), exhale(breath_out) * 0.5, np.zeros(int(RATE * pause))]
clip = np.concatenate(parts)
clip = clip / np.max(np.abs(clip)) * 0.8

with wave.open(sys.argv[1], "wb") as out:
    out.setnchannels(1)
    out.setsampwidth(2)
    out.setframerate(RATE)
    out.writeframes((clip * 32767).astype("<i2").tobytes())
rms = [float(np.sqrt(np.mean(clip[i:i + RATE // 4] ** 2))) for i in range(0, len(clip) - RATE // 4, RATE // 4)]
print(f"{len(clip) / RATE:.1f} s", " ".join(f"{r:.2f}" for r in rms))
