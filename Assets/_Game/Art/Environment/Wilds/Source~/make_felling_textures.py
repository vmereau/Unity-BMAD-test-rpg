"""
Textures of the Felling and the Black Firs (spec-area-1-design-felling-black-firs; look: ../BLACK_FIRS_CONCEPTS.md).
Same script, same input: same files.

    uv run --no-project --with pillow --with numpy --with scipy python make_felling_textures.py   (from any folder)

Writes into ../Textures (or the folder in FELLING_OUT):
  T_Wilds_CutWood_D   fresh-cut fir. Lower left quarter: the end of a trunk, rings round its middle. Right half: split
                      wood, the grain along v. Upper left: the grain across, rough from the axe.
  T_Wilds_Smoke       one soft puff of smoke, for the charcoal clamp's column.
  T_Wilds_Needles_D   a loose patch of fallen fir needles with twigs and cones, alpha-cut (the firs' floor).
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get("FELLING_OUT") or os.path.join(HERE, "..", "Textures")
SEED = 7307


def noise(rng, shape, sigma):
    n = nd.gaussian_filter(rng.random(shape), sigma, mode="wrap")
    return ((n - n.min()) / (n.max() - n.min())).astype(np.float32)


def save(name, rgb, alpha=None):
    a = np.ones(rgb.shape[:2], np.float32) if alpha is None else alpha
    img = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"), optimize=True)
    print(name, rgb.shape[:2], "cover %.3f" % float((a > 0.5).mean()))


def ramp(t, *stops):
    """Colour along evenly spaced stops."""
    t = np.clip(t, 0, 1) * (len(stops) - 1)
    i = np.minimum(t.astype(int), len(stops) - 2)
    s = np.array(stops, np.float32)
    return s[i] + (s[i + 1] - s[i]) * (t - i)[..., None]


DARK, MID, PALE = (0.33, 0.26, 0.19), (0.54, 0.45, 0.345), (0.66, 0.585, 0.475)   # pale and dull, never yellow


def cut_wood(rng, size=1024):
    h = size // 2
    out = np.zeros((size, size, 3), np.float32)
    # split wood: long streaks along v
    grain = noise(rng, (size, h), (46, 1.1)) * 0.6 + noise(rng, (size, h), (120, 5)) * 0.4
    tears = noise(rng, (size, h), (14, 0.7))
    split = ramp(0.25 + grain * 0.8, DARK, MID, PALE) * (1 - 0.35 * (tears[..., None] > 0.72))
    out[:, h:] = split
    # rough across the grain, with the axe's bites
    bites = noise(rng, (h, h), (3, 22)) * 0.55 + noise(rng, (h, h), 2) * 0.45
    out[:h, :h] = ramp(0.15 + bites * 0.9, DARK, MID, PALE)
    # the end of a trunk: rings, a darker heart, drying cracks, a bark-stained rim
    y, x = np.mgrid[-1:1:h * 1j, -1:1:h * 1j].astype(np.float32)
    x2, y2 = x + (noise(rng, (h, h), 40) - 0.5) * 0.10 + 0.05, y + (noise(rng, (h, h), 40) - 0.5) * 0.10 - 0.03
    r, a = np.hypot(x2, y2), np.arctan2(y2, x2)
    rings = 0.5 + 0.5 * np.sin(r * 120 + 5 * noise(rng, (h, h), 30))
    face = ramp(0.45 + 0.35 * rings + 0.2 * noise(rng, (h, h), 3), DARK, MID, PALE)
    face *= (1 - 0.22 * np.exp(-(r / 0.28) ** 2))[..., None]
    for _ in range(7):
        at, reach = rng.uniform(-math.pi, math.pi), rng.uniform(0.35, 0.9)
        off = np.abs(np.angle(np.exp(1j * (a - at)))) * r
        face *= (1 - 0.6 * np.exp(-(off / 0.006) ** 2) * (r < reach))[..., None]
    saw = noise(rng, (h, h), (0.8, 16))
    face *= (0.9 + 0.2 * saw)[..., None]
    rim = np.clip((r - 0.86) / 0.1, 0, 1)[..., None]
    out[h:, :h] = face * (1 - rim) + np.array((0.24, 0.18, 0.13), np.float32) * rim
    return out


def needles(rng, size=1024, count=26000):
    scale = 2
    img = Image.new("RGBA", (size * scale, size * scale), (52, 36, 24, 0))
    d = ImageDraw.Draw(img)
    hues = [(74, 50, 32), (92, 62, 38), (58, 41, 28), (108, 78, 50), (44, 32, 23), (84, 70, 48)]

    def spot(edge):
        while True:
            u, v = rng.uniform(-1, 1, 2)
            q = math.hypot(u, v)
            if q < 0.95 and rng.random() > max(0.0, (q - edge) / (0.97 - edge)):
                return (u + 1) / 2 * size * scale, (v + 1) / 2 * size * scale
    for _ in range(count):
        x, y = spot(0.45)
        a, l = rng.uniform(0, math.pi), rng.uniform(9, 17) * scale   # about 2.5 cm on a 2.1 m patch
        k = rng.uniform(0.55, 1.1)
        c = tuple(int(v * k) for v in hues[rng.integers(len(hues))])
        d.line([x, y, x + math.cos(a) * l, y + math.sin(a) * l], fill=c + (255,), width=int(rng.integers(3, 6)))
    for _ in range(46):   # dead twigs
        x, y = spot(0.6)
        a, l = rng.uniform(0, 2 * math.pi), rng.uniform(40, 130) * scale
        g = int(rng.uniform(58, 96))
        pts = [(x, y)]
        for _ in range(4):
            a += rng.uniform(-0.25, 0.25)
            pts.append((pts[-1][0] + math.cos(a) * l / 4, pts[-1][1] + math.sin(a) * l / 4))
        d.line(pts, fill=(g, int(g * 0.88), int(g * 0.76), 255), width=int(rng.integers(5, 10)))
    for _ in range(9):    # cones
        x, y = spot(0.7)
        cone = Image.new("RGBA", (130, 60), (0, 0, 0, 0))
        c = ImageDraw.Draw(cone)
        c.ellipse([6, 12, 124, 48], fill=(66, 44, 28, 255))
        for i in range(9):
            for j in (-1, 0, 1):
                px, py = 14 + i * 12 + (j % 2) * 6, 30 + j * 11
                c.arc([px - 8, py - 7, px + 8, py + 7], 100, 260, fill=(112, 82, 54, 255), width=3)
        cone = cone.rotate(float(rng.uniform(0, 360)), expand=True, resample=Image.BICUBIC)
        img.alpha_composite(cone, (int(np.clip(x - cone.width / 2, 0, img.width - cone.width)), int(np.clip(y - cone.height / 2, 0, img.height - cone.height))))
    px = np.asarray(img.resize((size, size), Image.LANCZOS), np.float32) / 255
    solid = px[..., 3] > 0.5   # the colour of the nearest needle under the holes, so smaller mips don't darken
    idx = nd.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    return px[..., :3][idx[0], idx[1]], px[..., 3]


def smoke(rng, size=256):
    y, x = np.mgrid[-1:1:size * 1j, -1:1:size * 1j].astype(np.float32)
    billow = noise(rng, (size, size), 22) * 0.55 + noise(rng, (size, size), 9) * 0.3 + noise(rng, (size, size), 4) * 0.15
    r = np.hypot(x, y) + (noise(rng, (size, size), 26) - 0.5) * 0.35
    alpha = np.clip(1 - r / 0.88, 0, 1) ** 0.8 * np.clip(0.25 + billow * 1.25, 0, 1) * np.clip((0.98 - np.hypot(x, y)) / 0.2, 0, 1)
    shade = 0.72 + 0.28 * noise(rng, (size, size), 7)
    return np.repeat(shade[..., None], 3, axis=2), alpha


if __name__ == "__main__":
    save("T_Wilds_CutWood_D", cut_wood(np.random.default_rng(SEED)))
    save("T_Wilds_Needles_D", *needles(np.random.default_rng(SEED + 1)))
    save("T_Wilds_Smoke", *smoke(np.random.default_rng(SEED + 2)))
