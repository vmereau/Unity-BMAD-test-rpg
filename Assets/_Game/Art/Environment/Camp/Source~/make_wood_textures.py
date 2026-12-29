"""The East Court's bark wood: a colour texture made from the camp's one plank texture.
Plain Python with numpy and Pillow, no Blender, no credits:  python make_wood_textures.py

Source: T_ModularWood_Basecolor (ten planks a tile, stacked in V, grain along U). The planks stay where they are, so every camp
mesh takes this texture with the UVs it has, and the source's normal map still fits. The wood is set to one average
lightness (CIE L*): change LIGHTNESS and run again. The rest of the camp wears the common wood (spec-camp-districts-lore-looks).
Writes ../Textures/T_Camp_WoodBark.png. Materials: M_Camp_BarkBoard / M_Camp_BarkFrame.
"""
import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "Textures")
ASSETS = HERE
while os.path.basename(ASSETS) != "Assets":
    ASSETS = os.path.dirname(ASSETS)
SOURCE = os.path.join(ASSETS, "Hivemind", "HDRP(Default)", "MedievalFantasyVillage", "Art", "Textures", "T_ModularWood_Basecolor.png")
SIZE, PLANKS = 2048, 10
LIGHTNESS = {"Bark": 37.0}
AVERAGE = {"Bark": (110, 80, 58)}   # hue only
CALM = {"Bark": 0.6}   # how much of its colour contrast a wood keeps


def to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def luminance(linear):
    return linear @ np.array([0.2126, 0.7152, 0.0722])


def noise(rng, cells_v, cells_u, octaves=4, gain=0.5):
    """Tiling value noise, 0 to 1."""
    out, amp, total = np.zeros((SIZE, SIZE)), 1.0, 0.0
    for o in range(octaves):
        nv, nu = cells_v * 2 ** o, cells_u * 2 ** o
        if max(nv, nu) > SIZE // 2:
            break
        grid = rng.random((nv, nu))
        v, u = np.arange(SIZE) / SIZE * nv, np.arange(SIZE) / SIZE * nu
        v0, u0 = v.astype(int), u.astype(int)
        fv, fu = v - v0, u - u0
        fv, fu = (fv * fv * (3 - 2 * fv))[:, None], (fu * fu * (3 - 2 * fu))[None, :]
        a, b = grid[np.ix_(v0 % nv, u0 % nu)], grid[np.ix_(v0 % nv, (u0 + 1) % nu)]
        c, d = grid[np.ix_((v0 + 1) % nv, u0 % nu)], grid[np.ix_((v0 + 1) % nv, (u0 + 1) % nu)]
        out += amp * ((a * (1 - fu) + b * fu) * (1 - fv) + (c * (1 - fu) + d * fu) * fv)
        total += amp
        amp *= gain
    out /= total
    return (out - out.min()) / (out.max() - out.min())


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a * (1 - t[..., None]) + b * t[..., None]


def at_lightness(rgb_linear, target):
    """Scales a linear picture so that its average luminance has the lightness `target`."""
    y = ((target + 16) / 116) ** 3
    out = rgb_linear
    for _ in range(6):       # clipping moves the average a little
        out = np.clip(out * (y / luminance(np.clip(out, 0, 1)).mean()), 0, 1)
    return out


def finish(kind, rgb_linear):
    """Calms the colours, then sets the average hue and lightness."""
    y = luminance(rgb_linear)[..., None]
    hue = rgb_linear / np.maximum(y, 1e-5)
    mean = (hue * y).mean((0, 1)) / y.mean()
    out = y * (mean + (hue - mean) * CALM[kind])
    wanted = colour(*AVERAGE[kind])
    out = out * (wanted / luminance(wanted)) / (out.mean((0, 1)) / luminance(out.mean((0, 1))))
    save("T_Camp_Wood" + kind, at_lightness(np.clip(out, 0, None), LIGHTNESS[kind]))


def save(name, rgb_linear):
    Image.fromarray((to_srgb(rgb_linear) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))
    y = luminance(rgb_linear).mean()
    print(name, "L* %.1f" % (116 * y ** (1 / 3) - 16))


def colour(r, g, b):
    return to_linear(np.array([r, g, b]) / 255.0)


def make(kind):
    src = to_linear(np.asarray(Image.open(SOURCE).convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)) / 255.0)
    grain = luminance(src)
    grain = grain / grain.mean()                                   # 1 on average: cracks and seams are dark
    tint = src / luminance(src)[..., None]                          # the source's own hue
    rng = np.random.default_rng([1306, sorted(LIGHTNESS).index(kind)])
    plank = rng.random(PLANKS)[(np.arange(SIZE) * PLANKS // SIZE)][:, None]
    tones = (0.86 + 0.28 * plank)[..., None]

    def wood(base, contrast, hue):
        flat = np.array(base)[None, None, :] * (grain ** contrast)[..., None]
        return flat * (1 - hue + hue * tint / tint.mean((0, 1)))

    # red-brown wood with the bark still on in flakes
    w = wood(colour(142, 90, 58), 1.0, 0.25) * tones
    flakes = smooth(noise(rng, 40, 10, 4), 0.5, 0.6)
    w = mix(w, colour(78, 60, 48) * (0.55 + 0.75 * noise(rng, 120, 24, 3))[..., None], flakes * 0.6)
    finish(kind, w)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for kind in LIGHTNESS:
        make(kind)
