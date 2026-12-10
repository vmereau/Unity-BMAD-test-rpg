"""Spider cave: the three textures that come from no pack (spec-area-1-spider-cave). Run: python make_cave_textures.py

Writes ../Textures/T_Cave_CutStone.png (pale dressed stone, tileable), T_Cave_CutStone_N.png (its faint normal map),
T_Cave_Inscription.png (the same stone, darker, with rows of worn incised strokes: lines, never letters) and
T_Cave_Web.png (old web, alpha). Seeded: a rerun gives the same files.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Textures")
N = 1024


def periodic_noise(rng, n, falloff):
    """Tileable noise in 0..1: white noise filtered in the frequency domain (1 / f^falloff)."""
    spectrum = np.fft.fft2(rng.standard_normal((n, n)))
    fx, fy = np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n))
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    out = np.real(np.fft.ifft2(spectrum / f ** falloff))
    out -= out.min()
    return out / out.max()


def cut_stone(rng):
    broad, fine, grain = periodic_noise(rng, N, 1.9), periodic_noise(rng, N, 1.1), periodic_noise(rng, N, 0.3)
    value = 0.60 + (broad - 0.5) * 0.16 + (fine - 0.5) * 0.10 + (grain - 0.5) * 0.05
    # water stains: darker streaks running down (v), wrapped so the tile repeats
    streak = periodic_noise(rng, N, 1.6)
    streak = np.clip((np.roll(streak, 37, axis=1) - 0.62) * 4.0, 0.0, 1.0)
    streak = np.asarray(Image.fromarray((streak * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), dtype=np.float64) / 255.0
    smear = sum(np.roll(streak, k * 6, axis=0) for k in range(24)) / 24.0
    value -= smear * 0.16
    rgb = np.stack([value * 0.96, value * 1.0, value * 1.045], axis=-1)   # a cool grey
    height = broad * 0.5 + fine * 0.35 + grain * 0.15
    return np.clip(rgb, 0.0, 1.0), height


def normal_map(height, strength):
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * strength
    nz = np.ones_like(height)
    length = np.sqrt(dx * dx + dy * dy + nz * nz)
    return np.stack([(-dx / length) * 0.5 + 0.5, (dy / length) * 0.5 + 0.5, (nz / length) * 0.5 + 0.5], axis=-1)


def inscription(rng, stone):
    img = Image.fromarray((np.clip(stone * 0.62, 0, 1) * 255).astype(np.uint8))
    marks = Image.new("L", (N, N), 0)
    draw = ImageDraw.Draw(marks)
    rows = 26
    for r in range(rows):
        y = int((r + 0.5) * N / rows)
        x = int(rng.integers(8, 40))
        while x < N - 30:
            kind = int(rng.integers(0, 5))
            length = int(rng.integers(6, 22))
            if kind == 0:      # a short upright stroke
                draw.line([(x, y - 9), (x, y + 9)], fill=200, width=2)
                x += 9
            elif kind == 1:    # a level stroke
                draw.line([(x, y), (x + length, y)], fill=200, width=2)
                x += length + 7
            elif kind == 2:    # a pair of strokes
                draw.line([(x, y - 8), (x, y + 8)], fill=200, width=2)
                draw.line([(x + 6, y - 8), (x + 6, y + 8)], fill=200, width=2)
                x += 16
            elif kind == 3:    # a slanted stroke
                draw.line([(x, y + 8), (x + 8, y - 8)], fill=200, width=2)
                x += 15
            else:              # a gap: worn away
                x += int(rng.integers(14, 60))
    worn = (periodic_noise(rng, N, 1.4) > 0.30).astype(np.float64)   # patches where the strokes are gone
    marks = np.asarray(marks.filter(ImageFilter.GaussianBlur(0.7)), dtype=np.float64) / 255.0 * worn
    out = np.asarray(img, dtype=np.float64) / 255.0 * (1.0 - marks[..., None] * 0.55)
    return out


def web(rng):
    img = Image.new("L", (N, N), 0)
    draw = ImageDraw.Draw(img)
    centre = (N * 0.52, N * 0.56)
    spokes = sorted(rng.uniform(0, 2 * np.pi, 19))
    reach = [rng.uniform(0.75, 1.0) * N * 0.72 for _ in spokes]
    for a, r in zip(spokes, reach):
        draw.line([centre, (centre[0] + np.cos(a) * r, centre[1] + np.sin(a) * r)], fill=95, width=2)
    for ring in range(1, 22):
        f = ring / 22.0
        for i in range(len(spokes)):
            if rng.random() < 0.38:
                continue   # torn
            a0, a1 = spokes[i], spokes[(i + 1) % len(spokes)]
            r0, r1 = reach[i] * f, reach[(i + 1) % len(spokes)] * f
            p0 = (centre[0] + np.cos(a0) * r0, centre[1] + np.sin(a0) * r0)
            p1 = (centre[0] + np.cos(a1) * r1, centre[1] + np.sin(a1) * r1)
            sag = 0.9
            mid = ((p0[0] + p1[0]) * 0.5 * sag + centre[0] * (1 - sag), (p0[1] + p1[1]) * 0.5 * sag + centre[1] * (1 - sag))
            draw.line([p0, mid, p1], fill=70, width=1)
    alpha = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8)), dtype=np.float64) / 255.0
    dust = periodic_noise(rng, N, 1.5)
    haze = np.asarray(img.filter(ImageFilter.GaussianBlur(14)), dtype=np.float64) / 255.0
    alpha = np.clip(alpha * 1.0 + haze * 5.0 * dust * dust, 0.0, 0.7)
    yy, xx = np.mgrid[0:N, 0:N]
    edge = np.clip(np.minimum(np.minimum(xx, N - 1 - xx), np.minimum(yy, N - 1 - yy)) / 40.0, 0.0, 1.0)
    alpha *= edge
    rgba = np.zeros((N, N, 4))
    rgba[..., 0], rgba[..., 1], rgba[..., 2], rgba[..., 3] = 0.80, 0.80, 0.76, alpha
    return rgba


def save(name, array):
    mode = "RGBA" if array.shape[-1] == 4 else "RGB"
    Image.fromarray((np.clip(array, 0, 1) * 255).astype(np.uint8), mode).save(os.path.join(OUT, name))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(1207)
    stone, height = cut_stone(rng)
    save("T_Cave_CutStone.png", stone)
    save("T_Cave_CutStone_N.png", normal_map(height, 2.0))
    save("T_Cave_Inscription.png", inscription(rng, stone))
    save("T_Cave_Web.png", web(rng))


if __name__ == "__main__":
    main()
