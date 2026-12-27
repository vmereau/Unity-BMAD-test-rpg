"""Textures of the hunting camp: the tiling hide its roof and hangings are made of, and the pictures of the Tripo props.

Run:  python make_hunting_textures.py [<folder with deer.jpg and hide.jpg>]     (needs numpy and Pillow)
Writes ../textures/T_Camp_Hide.png, T_Camp_Hide_N.png, and with the folder T_Camp_HangingDeer.png and T_Camp_HideFrame.png. The hare wears the item's
own picture (Art/Items/Hare).
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "textures")
N = 1024
rng = np.random.default_rng(17)


def noise(across, along):
    """Tiling noise, 0 to 1: features about `across` pixels wide and `along` pixels long."""
    fy, fx = np.fft.fftfreq(N)[:, None], np.fft.fftfreq(N)[None, :]
    f = np.fft.fft2(rng.standard_normal((N, N))) * np.exp(-0.5 * ((fx * across * 2.2) ** 2 + (fy * along * 2.2) ** 2))
    a = np.real(np.fft.ifft2(f))
    a = (a - a.mean()) / a.std()
    return 0.5 + 0.5 * np.tanh(a * 0.8)


big, mid = noise(170, 210), noise(46, 70)
hair = 0.6 * noise(2.0, 20.0) + 0.4 * noise(3.6, 38.0)            # the hair lies down the skin
worn = np.clip((noise(80, 100) - 0.66) * 4.0, 0.0, 1.0)           # rubbed down to the leather
dark, fur, pale, leather = (np.array(c, float) for c in ((58, 42, 30), (104, 79, 55), (140, 116, 86), (122, 97, 72)))
t = np.clip(0.55 * big + 0.45 * mid, 0.0, 1.0)[..., None]
rgb = np.where(t < 0.5, dark + (fur - dark) * t * 2.0, fur + (pale - fur) * (t - 0.5) * 1.3)
rgb = rgb * (0.66 + 0.62 * hair[..., None])
rgb = rgb * (1.0 - 0.65 * worn[..., None]) + leather * (0.86 + 0.24 * mid[..., None]) * 0.65 * worn[..., None]
Image.fromarray(np.clip(rgb, 0, 255).astype("uint8")).save(os.path.join(OUT, "T_Camp_Hide.png"))
h = hair * 2.2 * (1.0 - 0.7 * worn) + mid * 5.0
dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.8, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.8
n = np.dstack([-dx, dy, np.ones_like(h)])
n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype("uint8")).save(os.path.join(OUT, "T_Camp_Hide_N.png"))
if len(sys.argv) > 1:
    for source, name in (("deer.jpg", "T_Camp_HangingDeer.png"), ("hide.jpg", "T_Camp_HideFrame.png")):
        Image.open(os.path.join(sys.argv[1], source)).convert("RGB").save(os.path.join(OUT, name))
