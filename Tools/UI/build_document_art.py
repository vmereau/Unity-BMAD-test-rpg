"""Backgrounds of the reading window (spec-readable-documents): a sheet of paper, an open book, a slate board.

Usage: python Tools/UI/build_document_art.py

Also writes T_ChalkGrain.png, the tiling grain of the chalk letters (alpha: how much chalk stuck).
Writes Assets/_Game/Art/UI/Documents/UI_Document_{Sheet,Book,Slate}.png, RGBA, blank (Unity draws the text on top) with a soft
shadow round the shape. Painted versions can replace them in place: keep the canvas proportions and the text areas of
Editor/UI/DocumentWindowBuilder.cs clear.
Sizes are in the window's 1080p pixels (UI), drawn at SCALE.
"""
import pathlib

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets" / "_Game" / "Art" / "UI" / "Documents"
SCALE = 1.4  # keep every side a multiple of 4 pixels: Unity can't compress the others
SHEET, BOOK, SLATE = (720, 920), (1400, 900), (720, 900)
MARGIN = 26  # transparent room round the shape, for its shadow
PAPER, PAPER_EDGE = np.array([0xD8, 0xC7, 0xA0], float), np.array([0x9C, 0x80, 0x55], float)
LEATHER = np.array([0x3E, 0x2B, 0x1E], float)
STONE, WOOD = np.array([0x2B, 0x2F, 0x34], float), np.array([0x5A, 0x45, 0x2F], float)


def noise(rng, h, w, cell_y, cell_x=None):
    """Smooth value noise in -1..1 with cells of the given size in pixels."""
    cell_x = cell_x or cell_y
    grid = rng.uniform(-1, 1, (max(2, int(h / cell_y) + 2), max(2, int(w / cell_x) + 2))).astype(np.float32)
    return np.asarray(Image.fromarray(grid, "F").resize((w, h), Image.BICUBIC))


def fractal(rng, h, w, cell, octaves=4):
    total, amount, norm = np.zeros((h, w)), 1.0, 0.0
    for _ in range(octaves):
        total += amount * noise(rng, h, w, cell)
        norm += amount
        amount *= 0.55
        cell = max(2, cell / 2)
    return total / norm


def distance_in(h, w, left, top, right, bottom):
    """Distance inside a rectangle, in pixels (negative outside)."""
    y, x = np.mgrid[0:h, 0:w].astype(float)
    return np.minimum(np.minimum(x - left, right - x), np.minimum(y - top, bottom - y))


def smooth(value, a, b):
    t = np.clip((value - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def paper(rng, h, w, inside):
    """Parchment colour: blotches, fibres, browner towards the edge."""
    tone = 1 + 0.07 * fractal(rng, h, w, 260) + 0.035 * fractal(rng, h, w, 40) + 0.018 * noise(rng, h, w, 2, 14) \
        + 0.015 * rng.uniform(-1, 1, (h, w))
    edge = 1 - smooth(inside + 26 * fractal(rng, h, w, 120), 0, 90 * SCALE)
    colour = PAPER[None, None] * (1 - 0.55 * edge[..., None]) + PAPER_EDGE[None, None] * 0.55 * edge[..., None]
    return colour * tone[..., None]


def stains(rng, colour, count, area):
    h, w = colour.shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(float)
    for _ in range(count):
        cx, cy = rng.uniform(area[0], area[2]), rng.uniform(area[1], area[3])
        r = rng.uniform(40, 110) * SCALE
        d = np.hypot(x - cx, y - cy) / r + 0.22 * fractal(rng, h, w, 70)
        ring = np.exp(-((d - 0.9) / 0.06) ** 2) * 0.09 + (1 - smooth(d, 0.75, 0.95)) * 0.05
        colour *= 1 - ring[..., None] * np.array([0.7, 1.0, 1.4])


def crease(colour, axis, at, strength, rng):
    """A fold: a dark line with a light one beside it, uneven along its length."""
    h, w = colour.shape[:2]
    length = w if axis == "h" else h
    line = np.arange(h if axis == "h" else w, dtype=float)[:, None]
    bend = at + 1.5 * noise(rng, 1, length, 1, 120)
    wear = 0.7 + 0.3 * noise(rng, 1, length, 1, 50)
    d = line - bend
    shade = (-np.exp(-(d / (2.2 * SCALE)) ** 2) + 0.7 * np.exp(-((d - 4 * SCALE) / (4 * SCALE)) ** 2)) * strength * wear
    colour *= 1 + (shade if axis == "h" else shade.T)[..., None]


def finish(colour, alpha, name):
    """Adds the soft shadow and writes the PNG."""
    rgba = np.dstack([np.clip(colour, 0, 255), np.clip(alpha, 0, 1) * 255]).astype(np.uint8)
    shape = Image.fromarray(rgba, "RGBA")
    shadow_alpha = Image.fromarray((np.clip(alpha, 0, 1) * 150).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(9 * SCALE))
    shadow = Image.merge("RGBA", [Image.new("L", shape.size, 0)] * 3 + [shadow_alpha])
    offset = Image.new("RGBA", shape.size)
    offset.paste(shadow, (0, int(5 * SCALE)))
    OUT.mkdir(parents=True, exist_ok=True)
    Image.alpha_composite(offset, shape).save(OUT / f"UI_Document_{name}.png", optimize=True)
    print(name, shape.size)


def canvas(size):
    w, h = (int(round(s * SCALE)) for s in size)
    return h, w, MARGIN * SCALE


def sheet():
    rng = np.random.default_rng(8)
    h, w, m = canvas(SHEET)
    inside = distance_in(h, w, m, m, w - m, h - m)
    ragged = inside + 5 * SCALE * fractal(rng, h, w, 46) + 1.6 * SCALE * noise(rng, h, w, 6)
    colour = paper(rng, h, w, inside)
    stains(rng, colour, 3, (0.1 * w, 0.1 * h, 0.9 * w, 0.9 * h))
    crease(colour, "h", h * 0.35, 0.13, rng)
    crease(colour, "h", h * 0.665, 0.11, rng)
    crease(colour, "v", w * 0.505, 0.07, rng)
    colour *= (1 - 0.3 * (1 - smooth(ragged, 0, 3.5 * SCALE)))[..., None]  # the torn edge catches less light
    finish(colour, smooth(ragged, 0, 1.6), "Sheet")


def book():
    rng = np.random.default_rng(21)
    h, w, m = canvas(BOOK)
    y, x = np.mgrid[0:h, 0:w].astype(float)
    cover_in = distance_in(h, w, m, m, w - m, h - m) - 3 * SCALE
    colour = LEATHER[None, None] * (1 + 0.22 * fractal(rng, h, w, 60) + 0.1 * noise(rng, h, w, 5))[..., None]
    alpha = smooth(cover_in + 1.5 * noise(rng, h, w, 40), -2, 0)
    # The pages: a block with a stepped edge on the outer sides, curving into the gutter.
    pad = 15 * SCALE
    side = np.abs(x - w / 2) / (w / 2 - m - pad)
    top_curve = 7 * SCALE * np.exp(-(side / 0.12) ** 2)
    pages_in = np.minimum(np.minimum(x - m - pad, w - m - pad - x), np.minimum(y - m - pad - top_curve, h - m - pad - top_curve - y))
    page = paper(rng, h, w, pages_in - 6 * SCALE)
    stains(rng, page, 2, (0.62 * w, 0.15 * h, 0.9 * w, 0.85 * h))
    leaves = (pages_in < 9 * SCALE) & (np.minimum(x - m - pad, w - m - pad - x) < 9 * SCALE)
    stripes = 0.80 + 0.12 * np.sin(pages_in / SCALE * 2.6)
    page = np.where(leaves[..., None], page * stripes[..., None], page)
    gutter = np.exp(-(side / 0.085) ** 2) * 0.52 + np.exp(-(side / 0.012) ** 2) * 0.3
    swell = 0.05 * np.exp(-((side - 0.28) / 0.16) ** 2)
    page *= (1 - gutter + swell)[..., None]
    mask = smooth(pages_in, 0, 1.5)[..., None]
    shade = 1 - 0.45 * np.exp(-(np.clip(-pages_in, 0, None) / (6 * SCALE)) ** 2)[..., None]
    finish(colour * shade * (1 - mask) + page * mask, alpha, "Book")


def slate():
    rng = np.random.default_rng(5)
    h, w, m = canvas(SLATE)
    y, x = np.mgrid[0:h, 0:w].astype(float)
    inside = distance_in(h, w, m, m, w - m, h - m)
    rail = 34 * SCALE
    # Wooden frame: grain along each rail, a joint line at 45 degrees in the corners.
    dx, dy = np.minimum(x - m, w - m - x), np.minimum(y - m, h - m - y)
    grain_v = 0.16 * noise(rng, h, w, 180, 5) + 0.10 * noise(rng, h, w, 60, 2)
    grain_h = 0.16 * noise(rng, h, w, 5, 180) + 0.10 * noise(rng, h, w, 2, 60)
    wood = 1 + np.where(dx < dy, grain_v, grain_h) + 0.08 * fractal(rng, h, w, 90)
    wood *= 1 - 0.45 * np.exp(-((dx - dy) / (1.3 * SCALE)) ** 2)
    wood *= 1 - 0.3 * np.exp(-(inside / (4 * SCALE)) ** 2) + 0.12 * np.exp(-((inside - 9 * SCALE) / (5 * SCALE)) ** 2)
    colour = WOOD[None, None] * wood[..., None]
    # The stone: cloudy where chalk was wiped off, a few scratches, sunk under the frame.
    dust = np.clip(fractal(rng, h, w, 190) * 0.7 + 0.5 * noise(rng, h, w, 40, 260), 0, 1)
    stone = STONE[None, None] * (1 + 0.10 * fractal(rng, h, w, 80) + 0.05 * rng.uniform(-1, 1, (h, w)))[..., None]
    stone += (22 * dust)[..., None]
    scratch = Image.new("L", (w, h), 0)
    draw = ImageDraw.Draw(scratch)
    for _ in range(16):
        px, py, a, length = rng.uniform(0, w), rng.uniform(0, h), rng.normal(0.5, 0.5), rng.uniform(40, 220) * SCALE
        draw.line([(px, py), (px + np.cos(a) * length, py + np.sin(a) * length)], fill=int(rng.uniform(25, 70)), width=1)
    stone += np.asarray(scratch.filter(ImageFilter.GaussianBlur(0.7)), float)[..., None] * 0.4
    sunk = inside - rail
    stone *= (1 - 0.6 * np.exp(-(np.clip(sunk, 0, None) / (9 * SCALE)) ** 2))[..., None]
    mask = smooth(sunk, -1, 1)[..., None]
    finish(colour * (1 - mask) + stone * mask, smooth(inside + 1.2 * noise(rng, h, w, 30), 0, 1.5), "Slate")


def chalk_grain(size=512):
    """Tiling: white noise blurred on a torus, at two sizes, stretched a little along the stroke of a right hand."""
    rng = np.random.default_rng(11)
    fy, fx = np.meshgrid(np.fft.fftfreq(size), np.fft.fftfreq(size), indexing="ij")

    def layer(across, along):
        u, v = fx * 0.8 - fy * 0.6, fx * 0.6 + fy * 0.8
        keep = np.exp(-2 * (np.pi * u * along) ** 2 - 2 * (np.pi * v * across) ** 2)
        out = np.real(np.fft.ifft2(np.fft.fft2(rng.normal(size=(size, size))) * keep))
        return out / out.std()

    grain = 0.75 * layer(0.8, 1.6) + 0.5 * layer(3, 6)
    alpha = np.clip(0.78 + 0.42 * grain, 0.08, 1)
    rgba = np.full((size, size, 4), 255, np.uint8)
    rgba[..., 3] = (alpha * 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(OUT / "T_ChalkGrain.png")


if __name__ == "__main__":
    chalk_grain()
    sheet()
    book()
    slate()
