"""Fort dungeon: its own stone (spec-area-1-fort-dungeon). Run: python make_dungeon_textures.py [Blocks | Stone | Rubble | Straw]

Writes into Art/Environment/Fort/Textures, each with its normal map (_N):
- T_Fort_DungeonBlocks: a sheet of single stones, not a tiling texture. Rows 0-3 hold twelve wall blocks (3 a row), the last row three flagstones.
  Every stone carries its own edge (chipped, rounded, dirt and moss in the joint), so a block of the model shows one whole stone. The
  cells' places are read by build_fort_dungeon.py (WALL_CELLS, FLOOR_CELLS): change both together.
- T_Fort_DungeonStone: the same hewn face without joints, tiling every 2 m (steps, table, backings).
- T_Fort_DungeonRubble: the Company's small uneven masonry, tiling every 2.5 m.
- T_Fort_DungeonStraw: old bedding straw. Its lowest STRIP of v is one long plain stalk, for the loose strands; a heap is mapped above it.
The alpha of a colour map is its smoothness: damp stone shines a little, dry stone and dirt don't. Seeded: a rerun gives the same files.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Textures")
N = 2048
WALL_ROWS, WALL_COLS, WALL_H = 4, 3, 340                       # cells of 682 x 340, then flagstones of 682 x 688
RUBBLE_TILE = 2.5
STRIP = 0.05                                                   # copied by build_fort_dungeon.py


def noise(rng, n, falloff):
    spectrum = np.fft.rfft2(rng.standard_normal((n, n), dtype=np.float32))
    f = np.sqrt(np.fft.fftfreq(n)[:, None] ** 2 + np.fft.rfftfreq(n)[None, :] ** 2)
    f[0, 0] = 1.0
    out = np.fft.irfft2(spectrum / f ** falloff, (n, n))
    return np.clip((out - out.mean()) / (out.std() * 5.0) + 0.5, 0.0, 1.0).astype(np.float32)


def blur(a, r):
    """Gaussian, wrapping, so the tile still repeats."""
    n = a.shape[0]
    f2 = np.fft.fftfreq(n)[:, None] ** 2 + np.fft.rfftfreq(n)[None, :] ** 2
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2.0 * (np.pi * r) ** 2 * f2), (n, n)).astype(np.float32)


def twice(a):
    """A tile drawn at twice its size."""
    out = np.zeros((a.shape[0] * 2, a.shape[1] * 2), np.float32)
    out[::2, ::2] = a
    out[1::2, ::2] = (a + np.roll(a, -1, 0)) * 0.5
    out[:, 1::2] = (out[:, ::2] + np.roll(out[:, ::2], -1, 1)) * 0.5
    return out


def step(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def facets(rng, n, count, tilt):
    """Broken faces: every patch of the plane leans its own way, with a small step where two meet. Tiles."""
    if n > 1024:
        return twice(facets(rng, n // 2, count, tilt))
    px, py = rng.random((count, count)), rng.random((count, count))
    gx, gy, lift = rng.normal(0, tilt, (count, count)), rng.normal(0, tilt, (count, count)), rng.normal(0, tilt * 0.35, (count, count))
    y, x = np.mgrid[0:n, 0:n] * (count / n)
    wx, wy = (noise(rng, n, 1.5) - 0.5) * 1.3, (noise(rng, n, 1.5) - 0.5) * 1.3
    x, y = x + wx, y + wy
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    first, second = np.full((n, n), 9.0), np.full((n, n), 9.0)
    h1, h2 = np.zeros((n, n)), np.zeros((n, n))
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = (ix + i) % count, (iy + j) % count
            dx, dy = x - (ix + i + px[cy, cx]), y - (iy + j + py[cy, cx])
            d = np.sqrt(dx * dx + dy * dy)
            h = lift[cy, cx] + gx[cy, cx] * dx + gy[cy, cx] * dy
            near = d < first
            mid = ~near & (d < second)
            second = np.where(near, first, np.where(mid, d, second))
            h2 = np.where(near, h1, np.where(mid, h, h2))
            first, h1 = np.where(near, d, first), np.where(near, h, h1)
    share = 0.5 * (1.0 - step(second - first, 0.0, 0.14))
    return h1 * (1.0 - share) + h2 * share


def cracks(rng, n, how_many, length):
    img = Image.new("L", (n, n), 0)
    draw = ImageDraw.Draw(img)
    for _ in range(how_many):
        x, y, a = rng.random() * n, rng.random() * n, rng.random() * 2 * np.pi
        heading = a
        for k in range(int(length * rng.uniform(0.5, 1.3))):
            a = heading + (a - heading) * 0.8 + rng.normal(0, 0.5)
            x2, y2 = x + 9 * np.cos(a), y + 9 * np.sin(a)
            for sx in (0, n, -n):
                for sy in (0, n, -n):
                    draw.line((x + sx, y + sy, x2 + sx, y2 + sy), fill=255, width=2 if rng.random() < 0.6 else 3)
            x, y = x2, y2
    return blur(np.asarray(img, dtype=np.float64) / 255.0, 0.8)


def hewn(rng, n, metres, count, crack=(22, 34)):
    """Height (metres), tone (about 0.5) and damp of a rough split face, tiling."""
    fine, grain, broad = noise(rng, n, 1.4), noise(rng, n, 0.45), noise(rng, n, 1.9)
    h = facets(rng, n, count, 0.017) + facets(rng, n, count * 3, 0.0042)
    h += (fine - 0.5) * 0.011 + (grain - 0.5) * 0.0011 + (broad - 0.5) * 0.012
    pit = step(noise(rng, n, 0.95), 0.70, 0.80)
    line = cracks(rng, n, *crack)
    h -= pit * 0.0035 + line * 0.007
    cavity = np.clip((h - blur(h, n * 0.008)) / 0.004, -1.0, 1.0)      # hollows hold dirt, ridges are rubbed pale
    tone = 0.5 + (broad - 0.5) * 0.2 + (fine - 0.5) * 0.30 + (grain - 0.5) * 0.12 + cavity * 0.10
    tone *= (1.0 - 0.34 * pit) * (1.0 - 0.6 * line)
    return h, tone, step(noise(rng, n, 1.6), 0.46, 0.74)


def normals(height, metres_per_px, strength=1.0):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * metres_per_px) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / (2 * metres_per_px) * strength
    length = np.sqrt(dx * dx + dy * dy + 1.0)
    return np.stack([-dx / length, dy / length, 1.0 / length], -1) * 0.5 + 0.5


def colour(tone, damp, moss, warm=0.0):
    tone = tone * (1.0 - 0.24 * damp)
    r, g, b = tone * (1.0 + 0.05 * warm), tone * (1.0 + 0.008 * warm), tone * (1.0 - 0.07 * warm)
    mt = 0.10 + tone * 0.42
    r, g, b = r * (1 - moss) + mt * 0.88 * moss, g * (1 - moss) + mt * 0.95 * moss, b * (1 - moss) + mt * 0.56 * moss
    smooth = 0.13 + 0.33 * damp * (1.0 - moss)
    return np.clip(np.stack([r, g, b, smooth], -1), 0.0, 1.0)


def edge_distance(h, w, inset, radius, wobble):
    """Pixels inside a rounded rectangle, its outline bent by `wobble`."""
    y, x = np.mgrid[0:h, 0:w]
    qx, qy = np.abs(x + 0.5 - w / 2) - (w / 2 - inset - radius), np.abs(y + 0.5 - h / 2) - (h / 2 - inset - radius)
    out = np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2) + np.minimum(np.maximum(qx, qy), 0) - radius
    return -out - wobble


def blocks():
    rng = np.random.default_rng(2101)
    metres = 3.6                                                  # what the whole sheet would span at a block's true size
    h, tone, damp = hewn(rng, N, metres, 9)
    flat_h, flat_tone, flat_damp = hewn(rng, N, metres, 6, (30, 40))
    bite, wob, grow, streak = noise(rng, N, 1.25), noise(rng, N, 1.05), noise(rng, N, 1.1), noise(rng, N, 1.0)
    streak = sum(np.roll(streak, k * 5, 0) for k in range(40)) / 40.0
    streak = step(streak, 0.5 + streak.std() * 0.3, 0.5 + streak.std() * 2.4)
    height, rgba = np.zeros((N, N)), np.zeros((N, N, 4))
    cells = [(r * WALL_H, (r + 1) * WALL_H, c * N // WALL_COLS, (c + 1) * N // WALL_COLS, False) for r in range(WALL_ROWS) for c in range(WALL_COLS)]
    cells += [(WALL_ROWS * WALL_H, N, c * N // WALL_COLS, (c + 1) * N // WALL_COLS, True) for c in range(WALL_COLS)]
    for y0, y1, x0, x1, slab in cells:
        s = np.s_[y0:y1, x0:x1]
        wobble = (wob[s] - 0.5) * 20.0 + step(bite[s], 0.58, 0.80) * (15.0 if slab else 24.0)
        d = edge_distance(y1 - y0, x1 - x0, 5.0, 14.0, wobble)
        body = step(d, 0.0, 7.0)
        dome = 1.0 - (1.0 - np.clip(d / (26.0 if slab else 46.0), 0.0, 1.0)) ** 2
        face = flat_h[s] * 0.55 if slab else h[s] * 1.15
        height[s] = body * (0.020 + face + dome * (0.007 if slab else 0.017)) - (1 - body) * 0.004 + (wob[s] - 0.5) * 0.004
        t = (flat_tone[s] if slab else tone[s]) * rng.uniform(0.86, 1.12) + rng.uniform(-0.02, 0.03)
        rubbed = body * np.exp(-((d - 11.0) / 7.0) ** 2) * 0.10 * step(wob[s], 0.42, 0.6)
        t = t * (0.72 + 0.28 * step(d, 3.0, 34.0)) + rubbed
        t = t * body + (0.13 + (wob[s] - 0.5) * 0.12) * (1 - body)
        wet = flat_damp[s] if slab else np.clip(damp[s] * 0.8 + streak[s] * 0.7, 0, 1)
        moss = step(grow[s] - np.clip(d, 0, 60) * (0.0050 if slab else 0.0034), 0.50, 0.68) * 0.8
        if not slab:
            t *= 1.0 - 0.26 * streak[s]
        rgba[s] = colour(t, wet, moss, rng.uniform(-0.5, 0.6))
    return rgba, normals(height, metres / N, 1.0)


def stone():
    rng = np.random.default_rng(2102)
    h, tone, damp = hewn(rng, 1024, 2.0, 5, (9, 26))
    moss = step(noise(rng, 1024, 1.2), 0.70, 0.86) * 0.5
    return colour(tone, damp, moss), normals(h, 2.0 / 1024)


def rubble():
    rng = np.random.default_rng(2103)
    px = N / RUBBLE_TILE
    h, tone, damp = hewn(rng, N, RUBBLE_TILE, 16)
    wob, bite, grow = noise(rng, N, 1.05), noise(rng, N, 1.3), noise(rng, N, 1.2)
    height, value, warm = np.zeros((N, N)), 0.23 + (wob - 0.5) * 0.24, np.zeros((N, N))
    body_all, depth = np.zeros((N, N)), np.zeros((N, N))
    ys = [0.0]
    while N - ys[-1] > 0.30 * px:
        ys.append(ys[-1] + rng.uniform(0.085, 0.175) * px)
    ys = [int(v * N / (ys[-1] + 0.14 * px)) for v in ys] + [N]
    for y0, y1 in zip(ys, ys[1:]):
        x = start = -int(rng.uniform(0, 0.3) * px)
        while x < start + N:
            w = int(rng.uniform(0.13, 0.43) * px)
            if start + N - (x + w) < 0.13 * px:
                w = start + N - x
            parts = [(y0, y1)]
            if y1 - y0 > 0.145 * px and w < 0.26 * px and rng.random() < 0.6:      # two thin stones in a high course
                m = int(y0 + (y1 - y0) * rng.uniform(0.42, 0.58))
                parts = [(y0, m), (m, y1)]
            for a, b in parts:
                grid = np.ix_(np.arange(a, b) % N, np.arange(x, x + w) % N)
                d = edge_distance(b - a, w, 5.5, min(b - a, w) * 0.2, (wob[grid] - 0.5) * 24.0 + step(bite[grid], 0.56, 0.8) * 13.0 + rng.uniform(-2, 3))
                body = step(d, 0.0, 6.0)
                dome = 1.0 - (1.0 - np.clip(d / 30.0, 0, 1)) ** 2
                height[grid] = body * (0.016 + rng.uniform(-0.004, 0.006) + h[grid] * 0.8 + dome * 0.011) + (1 - body) * (wob[grid] - 0.5) * 0.008
                t = tone[grid] * rng.uniform(0.82, 1.12) * (0.72 + 0.28 * step(d, 1.0, 20.0))
                value[grid] = t * body + value[grid] * (1 - body)
                warm[grid], body_all[grid], depth[grid] = rng.uniform(-0.2, 0.9), body, d
            x += w
    moss = step(grow - np.clip(depth, 0, 40) * 0.004, 0.60, 0.76) * 0.65
    return colour(value, damp * 0.6 * body_all, moss, warm), normals(height, RUBBLE_TILE / N)


def straw():
    """Stalks laid over one another, the lowest ones dark. Drawn wrapping, then lit by the order they lie in."""
    rng, n = np.random.default_rng(2104), 1024
    img, high = Image.new("RGB", (n, n), (26, 21, 14)), Image.new("L", (n, n), 0)
    draw, up = ImageDraw.Draw(img), ImageDraw.Draw(high)
    lie = (noise(rng, n, 1.8) - 0.5) * 5.0
    count = 9000
    for k in range(count):
        t = k / count
        x, y = rng.random() * n, rng.random() * n
        a = np.pi / 2 + lie[int(y), int(x)] + rng.normal(0, 0.45)
        ln, bend = rng.uniform(35, 120), rng.normal(0, 0.25)
        shade = (0.32 + 0.68 * t) * rng.uniform(0.7, 1.1)
        tone = np.array([156, 131, 84]) * shade if rng.random() < 0.85 else np.array([120, 112, 88]) * shade
        mid = (x + ln * 0.5 * np.cos(a), y + ln * 0.5 * np.sin(a))
        end = (mid[0] + ln * 0.5 * np.cos(a + bend), mid[1] + ln * 0.5 * np.sin(a + bend))
        w = int(rng.integers(2, 5))
        for sx in (0, n, -n):
            for sy in (0, n, -n):
                if -130 < x + sx < n + 130 and -130 < y + sy < n + 130:
                    line = [(x + sx, y + sy), (mid[0] + sx, mid[1] + sy), (end[0] + sx, end[1] + sy)]
                    draw.line(line, fill=tuple(int(c) for c in tone), width=w)
                    up.line(line, fill=int(40 + 215 * t), width=w)
    rgb, h = np.asarray(img, dtype=np.float64) / 255.0, blur(np.asarray(high, dtype=np.float64) / 255.0, 0.9)
    normal = normals(h * 0.007, 1.0 / n)
    s = int(n * STRIP)
    across = np.linspace(-1.0, 1.0, s)[:, None]
    along = 0.86 + 0.14 * np.sin(np.linspace(0, 9 * np.pi, n))[None, :] ** 2
    rgb[n - s:] = (np.array([156, 131, 84]) / 255.0)[None, None, :] * ((1.0 - 0.3 * across ** 2) * along)[..., None]
    normal[n - s:] = (0.5, 0.5, 1.0)
    return np.concatenate([rgb, np.full((n, n, 1), 0.12)], -1), normal


def save(name, array):
    Image.fromarray((np.clip(array, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name))


if __name__ == "__main__":
    for name, make in (("T_Fort_DungeonBlocks", blocks), ("T_Fort_DungeonStone", stone), ("T_Fort_DungeonRubble", rubble), ("T_Fort_DungeonStraw", straw)):
        if sys.argv[1:] and name[len("T_Fort_Dungeon"):] not in sys.argv[1:]:
            continue
        rgba, normal = make()
        save(name + ".png", rgba)
        save(name + "_N.png", normal)
        print(name, "mean %.3f" % rgba[..., :3].mean())
