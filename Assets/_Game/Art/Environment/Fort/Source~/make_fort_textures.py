"""Fort walls: the three stone textures that come from no pack (spec-area-1-fort-walls). Run: python make_fort_textures.py

Writes ../Textures/T_Fort_Masonry.png (roughly squared stone in uneven courses with wide washed-out joints, a neutral
grey so a material's tint makes it the older grey or the newer buff stone; tileable, one tile = TILE metres in
build_fort_walls.py), T_Fort_Masonry_N.png (its normal map), T_Fort_Dressed.png (one plain rough-dressed stone face,
for quoins, merlon caps, steps and lintels), T_Fort_Dressed_N.png, and T_Fort_Worn.png / _N.png (the face of the huge old
blocks where weather and hands reached them: pits, hair cracks, damp and thin moss). Seeded: a rerun gives the same files.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Textures")
N = 1024
TILE = 2.5              # metres across the tile (mirrors MASONRY_TILE in build_fort_walls.py)
PX = N / TILE


def periodic_noise(rng, n, falloff):
    spectrum = np.fft.fft2(rng.standard_normal((n, n)))
    fx, fy = np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n))
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    out = np.real(np.fft.ifft2(spectrum / f ** falloff))
    out -= out.min()
    return out / out.max()


def normal_map(height, strength):
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * strength
    nz = np.ones_like(height)
    length = np.sqrt(dx * dx + dy * dy + nz * nz)
    return np.stack([(-dx / length) * 0.5 + 0.5, (dy / length) * 0.5 + 0.5, (nz / length) * 0.5 + 0.5], axis=-1)


def blur(a, r):
    """Gaussian blur that wraps, so the tile still repeats."""
    pad = int(r * 4) + 1
    big = np.pad(a, pad, mode="wrap")
    out = np.asarray(Image.fromarray((np.clip(big, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), dtype=np.float64) / 255.0
    return out[pad:-pad, pad:-pad]


def masonry(rng):
    courses, y = [], 0.0
    while N - y > 0.42 * PX:
        h = rng.uniform(0.17, 0.3) * PX
        courses.append((y, y + h))
        y += h
    courses.append((y, float(N)))
    mask = Image.new("L", (N, N), 0)
    tone = Image.new("L", (N, N), 128)
    warm = Image.new("L", (N, N), 128)
    dm, dt, dw = ImageDraw.Draw(mask), ImageDraw.Draw(tone), ImageDraw.Draw(warm)
    for y0, y1 in courses:
        joint = rng.uniform(0.010, 0.017) * PX
        x = -rng.uniform(0.0, 0.3) * PX
        start = x
        while x < start + N - 0.12 * PX:
            w = min(rng.uniform(0.2, 0.62) * PX, start + N - x)
            if start + N - (x + w) < 0.14 * PX:
                w = start + N - x
            j = lambda s=1.0: rng.uniform(-0.012, 0.012) * PX * s
            poly = [(x + joint + j(), y0 + joint + j()), (x + w * 0.5 + j(2), y0 + joint + j(0.6)), (x + w - joint + j(), y0 + joint + j()),
                    (x + w - joint + j(0.6), (y0 + y1) * 0.5 + j(2)), (x + w - joint + j(), y1 - joint + j()), (x + w * 0.5 + j(2), y1 - joint + j(0.6)),
                    (x + joint + j(), y1 - joint + j()), (x + joint + j(0.6), (y0 + y1) * 0.5 + j(2))]
            t, wm = int(rng.uniform(120, 154)), int(rng.uniform(96, 160))   # a narrow range: a few dark stones per tile read as a pattern on a long wall
            for sx in (0, N, -N):
                for sy in (0, N, -N):
                    p = [(px + sx, py + sy) for px, py in poly]
                    dm.polygon(p, fill=255)
                    dt.polygon([(px + sx, py + sy) for px, py in [(x - 2, y0 - 2), (x + w + 2, y0 - 2), (x + w + 2, y1 + 2), (x - 2, y1 + 2)]], fill=t)
                    dw.polygon([(px + sx, py + sy) for px, py in [(x - 2, y0 - 2), (x + w + 2, y0 - 2), (x + w + 2, y1 + 2), (x - 2, y1 + 2)]], fill=wm)
            x += w
    mask = np.asarray(mask, dtype=np.float64) / 255.0
    tone = np.asarray(tone, dtype=np.float64) / 255.0
    warm = (np.asarray(warm, dtype=np.float64) / 255.0 - 0.5) * 2.0
    soft = blur(mask, 2.2)                         # rounded arrises
    edge = np.clip(blur(mask, 5.0) * 1.25, 0.0, 1.0)
    broad, fine, grain = periodic_noise(rng, N, 1.8), periodic_noise(rng, N, 1.1), periodic_noise(rng, N, 0.35)
    fine = np.clip(fine - blur(fine, 28.0) + 0.5, 0.0, 1.0)      # no tone wider than a stone or two: on a long wall it repeats as diamonds
    stone = 0.2 + tone * 0.5 + (fine - 0.5) * 0.3 + (grain - 0.5) * 0.14 + (broad - 0.5) * 0.04   # hardly any broad tone: it would repeat as a pattern every tile
    stone *= 0.78 + 0.22 * edge                    # darker toward the joints
    lichen = np.clip((periodic_noise(rng, N, 1.0) - 0.7) * 4.0, 0.0, 1.0)   # faint olive stain, over stones and joints alike
    mortar = 0.36 + (fine - 0.5) * 0.1 + (grain - 0.5) * 0.08
    value = mortar * (1.0 - soft) + stone * soft
    r = value * (1.0 + warm * 0.035 * soft) * (1.0 - lichen * 0.045)
    g = value * (1.0 - lichen * 0.015)
    b = value * (1.0 - warm * 0.045 * soft) * (1.0 - lichen * 0.07)
    height = soft * (0.62 + 0.25 * fine + 0.13 * grain) + (1.0 - soft) * 0.12 * fine
    return np.clip(np.stack([r, g, b], axis=-1), 0.0, 1.0), height


def dressed(rng):
    broad, fine, grain = periodic_noise(rng, N, 1.9), periodic_noise(rng, N, 1.2), periodic_noise(rng, N, 0.4)
    tool = periodic_noise(rng, N, 1.0)
    tool = sum(np.roll(tool, k, axis=0) for k in range(10)) / 10.0      # short upright chisel strokes
    tool = (tool - tool.min()) / (tool.max() - tool.min())
    value = 0.5 + (broad - 0.5) * 0.2 + (fine - 0.5) * 0.14 + (grain - 0.5) * 0.08 + (tool - 0.5) * 0.12
    rgb = np.stack([value * 1.0, value * 1.0, value * 0.985], axis=-1)
    return np.clip(rgb, 0.0, 1.0), broad * 0.35 + fine * 0.3 + tool * 0.25 + grain * 0.1


def worn(rng):
    broad, mid, fine, grain = (periodic_noise(rng, N, k) for k in (1.7, 1.35, 1.0, 0.35))
    mid = np.clip(mid - blur(mid, 90.0) + 0.5, 0.0, 1.0)
    fine = np.clip(fine - blur(fine, 24.0) + 0.5, 0.0, 1.0)
    pits = np.clip((0.40 - blur(periodic_noise(rng, N, 0.9), 1.6)) * 9.0, 0.0, 1.0)
    ridge = np.abs(blur(periodic_noise(rng, N, 1.55), 1.5) - 0.5)                  # the level line of a noise wanders like a crack
    crack = np.clip(1.0 - ridge / 0.0045, 0.0, 1.0) * np.clip((mid - 0.5) * 9.0, 0.0, 1.0)
    chips = np.clip((mid - 0.56) * 10.0, 0.0, 1.0)                                # flaked skins, a shallow step down
    moss = np.clip((periodic_noise(rng, N, 1.35) - 0.6) * 5.0, 0.0, 1.0) * np.clip(0.45 + (fine - 0.5) * 4.0, 0.0, 1.0)
    value = 0.5 + (broad - 0.5) * 0.12 + (mid - 0.5) * 0.4 + (fine - 0.5) * 0.42 + (grain - 0.5) * 0.2
    value *= (1.0 - 0.4 * pits) * (1.0 - 0.5 * crack) * (1.0 + 0.1 * chips)
    r = value * (1.0 - moss) + moss * (0.25 + 0.38 * value) * 0.92
    g = value * (1.0 - moss) + moss * (0.25 + 0.38 * value) * 0.98
    b = value * (1.0 - moss) + moss * (0.25 + 0.38 * value) * 0.62
    height = 0.45 * mid + 0.3 * fine + 0.1 * grain - 0.22 * pits - 0.25 * crack - 0.12 * chips + 0.4
    return np.clip(np.stack([r, g, b], axis=-1), 0.0, 1.0), height


def save(name, array):
    Image.fromarray((np.clip(array, 0, 1) * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, name))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(1215)
    rgb, height = masonry(rng)
    save("T_Fort_Masonry.png", rgb)
    save("T_Fort_Masonry_N.png", normal_map(height, 4.5))
    rgb, height = dressed(rng)
    save("T_Fort_Dressed.png", rgb)
    save("T_Fort_Dressed_N.png", normal_map(height, 3.0))
    rgb, height = worn(np.random.default_rng(1216))
    save("T_Fort_Worn.png", rgb)
    save("T_Fort_Worn_N.png", normal_map(height, 4.5))


if __name__ == "__main__":
    main()
