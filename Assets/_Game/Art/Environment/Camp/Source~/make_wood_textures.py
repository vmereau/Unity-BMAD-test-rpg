"""The five district woods of the worker camp, and the Warren's moss: colour textures made from the camp's one plank texture.
Plain Python with numpy and Pillow, no Blender, no credits:  python make_wood_textures.py

Source: T_ModularWood_Basecolor (ten planks a tile, stacked in V, grain along U). The planks stay where they are, so every camp
mesh takes these textures with the UVs it has, and the source's normal map still fits. Each wood is set to one average
lightness (CIE L*), so the districts read apart in grey as well: change LIGHTNESS and run again.
Writes ../Textures/T_Camp_Wood*.png and T_Camp_Moss.png. Materials: M_Camp_<Wood>Board / M_Camp_<Wood>Frame.
"""
import os
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "Textures")
ASSETS = HERE
while os.path.basename(ASSETS) != "Assets":
    ASSETS = os.path.dirname(ASSETS)
SOURCE = os.path.join(ASSETS, "Hivemind", "HDRP(Default)", "MedievalFantasyVillage", "Art", "Textures", "T_ModularWood_Basecolor.png")
SIZE, PLANKS = 2048, 10
LIGHTNESS = {"Bleached": 59.0, "Dry": 46.0, "Bark": 37.0, "Damp": 28.0, "Tar": 18.0, "Moss": 33.0}
AVERAGE = {"Bleached": (150, 141, 126), "Dry": (126, 106, 86), "Bark": (110, 80, 58), "Damp": (68, 67, 50), "Tar": (47, 42, 39), "Moss": (78, 82, 46)}   # hue only
CALM = {"Bleached": 0.6, "Dry": 0.55, "Bark": 0.6, "Damp": 0.6, "Tar": 0.5, "Moss": 0.55}   # how much of its colour contrast a wood keeps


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
    save("T_Camp_Moss" if kind == "Moss" else "T_Camp_Wood" + kind, at_lightness(np.clip(out, 0, None), LIGHTNESS[kind]))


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
    row = (np.arange(SIZE) / SIZE * PLANKS) % 1.0
    edge = 1.0 - np.minimum(row, 1.0 - row) * 2.0                   # 0 mid-plank, 1 at its seams
    edge = np.repeat(edge[:, None], SIZE, 1)
    rng = np.random.default_rng([1306, sorted(LIGHTNESS).index(kind)])
    plank = rng.random(PLANKS)[(np.arange(SIZE) * PLANKS // SIZE)][:, None]
    tones = (0.86 + 0.28 * plank)[..., None]

    def wood(base, contrast, hue):
        flat = np.array(base)[None, None, :] * (grain ** contrast)[..., None]
        return flat * (1 - hue + hue * tint / tint.mean((0, 1)))

    if kind == "Bleached":      # years of sun and no oil: silver grey, open cracks, some boards paler
        w = wood(colour(178, 172, 158), 0.95, 0.15) * tones
        w = mix(w, w * 1.35, smooth(noise(rng, 160, 6, 3), 0.62, 0.9) * 0.6)
    elif kind == "Dry":         # boards that see a fire every day: a warm middle and sooty seams
        w = wood(colour(158, 124, 88), 0.9, 0.3) * tones
        w = mix(w, w * 0.55, smooth(edge, 0.72, 1.0) * 0.6)
    elif kind == "Bark":        # red-brown wood with the bark still on in flakes
        w = wood(colour(142, 90, 58), 1.0, 0.25) * tones
        flakes = smooth(noise(rng, 40, 10, 4), 0.5, 0.6)
        w = mix(w, colour(78, 60, 48) * (0.55 + 0.75 * noise(rng, 120, 24, 3))[..., None], flakes * 0.6)
    elif kind == "Damp":        # dark wet wood, green from the seams inwards in places
        w = wood(colour(84, 76, 62), 0.9, 0.2) * tones
        green = colour(74, 84, 44) * (0.5 + noise(rng, 200, 200, 2))[..., None]
        grown = smooth(edge * 0.4 + noise(rng, 14, 9, 5) * 0.9, 0.6, 1.0)
        w = mix(w, green * (0.5 + 0.5 * grain)[..., None], grown * 0.8)
    elif kind == "Tar":         # brushed on along the boards, thin where the brush ran dry
        w = wood(colour(46, 42, 40), 0.75, 0.1)
        w = mix(w, wood(colour(98, 78, 62), 0.9, 0.2), smooth(noise(rng, 90, 5, 4), 0.66, 0.86) * 0.5)
    else:                       # the Warren's moss: cushions, box-projected at 1 m per tile
        lumps, fine = noise(rng, 14, 14, 4, 0.6), noise(rng, 220, 220, 2)
        flat = np.ones((SIZE, SIZE, 3))
        w = mix(flat * colour(50, 56, 32), flat * colour(108, 112, 62), smooth(lumps, 0.25, 0.8))
        w = mix(w, flat * colour(112, 96, 66), smooth(noise(rng, 9, 9, 4), 0.6, 0.85) * 0.6) * (0.5 + fine)[..., None]
    finish(kind, w)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    with ProcessPoolExecutor(3) as pool:
        list(pool.map(make, LIGHTNESS))
