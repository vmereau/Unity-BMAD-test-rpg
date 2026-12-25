"""The farm's own textures (../Textures): combed straw (sheaves), hay, threshed grain, the three standing crops and garden leaves (cut-out
cards), each with its normal map where it is a surface. Run: python make_farm_textures.py. Seeded: the same files every time."""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Textures")


def shade(c, k):
    return tuple(int(max(0, min(255, v * k))) for v in c)


def normal(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack((-dx, dy, np.ones_like(height)))
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))


def strands(name, size, count, colours, slant, length, width, seed, strength=0.02):
    """Straws laid over each other, wrapping at the edges. `slant`: the spread of their lean from upright, in degrees."""
    rng = random.Random(seed)
    img, high = Image.new("RGB", (size, size), shade(colours[0], 0.35)), Image.new("L", (size, size), 0)
    d, h = ImageDraw.Draw(img), ImageDraw.Draw(high)
    for i in range(count):
        t = i / count
        a = math.radians(rng.gauss(0.0, slant)) if slant < 80 else rng.uniform(0.0, math.pi)
        ln, w = rng.uniform(*length), rng.randint(*width)
        x, y = rng.uniform(0, size), rng.uniform(0, size)
        dx, dy = math.sin(a) * ln, -math.cos(a) * ln
        c = shade(rng.choice(colours), (0.5 + 0.5 * t) * rng.uniform(0.85, 1.12))
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                p = (x + ox, y + oy, x + dx + ox, y + dy + oy)
                if max(p[0], p[2]) < -9 or min(p[0], p[2]) > size + 9 or max(p[1], p[3]) < -9 or min(p[1], p[3]) > size + 9:
                    continue
                d.line(p, fill=shade(c, 0.62), width=w + 2)
                d.line(p, fill=c, width=w)
                d.line((p[0] - w * 0.25, p[1], p[2] - w * 0.25, p[3]), fill=shade(c, 1.14), width=max(1, w // 3))
                h.line(p, fill=int(60 + 120 * t), width=w + 2)
                h.line(p, fill=int(95 + 150 * t), width=w)
    img.save(os.path.join(OUT, name + ".png"))
    normal(np.asarray(high.filter(ImageFilter.GaussianBlur(0.8)), float), strength).save(os.path.join(OUT, name + "_N.png"))


def grain(name, size, seed):
    rng = random.Random(seed)
    img, high = Image.new("RGB", (size, size), (92, 66, 32)), Image.new("L", (size, size), 0)
    d, h = ImageDraw.Draw(img), ImageDraw.Draw(high)
    for i in range(9000):
        t, a = i / 9000, rng.uniform(0, math.pi)
        x, y, ln = rng.uniform(0, size), rng.uniform(0, size), rng.uniform(4, 6)
        c = shade(rng.choice(((196, 152, 84), (206, 166, 98), (182, 136, 70), (214, 180, 116))), (0.6 + 0.42 * t) * rng.uniform(0.88, 1.08))
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                px, py = x + ox, y + oy
                if not (-9 < px < size + 9 and -9 < py < size + 9):
                    continue
                p = (px, py, px + math.cos(a) * ln, py + math.sin(a) * ln)
                d.line(p, fill=shade(c, 0.6), width=7), d.line(p, fill=c, width=5)
                h.line(p, fill=int(60 + 120 * t), width=7), h.line(p, fill=int(90 + 160 * t), width=4)
    img.save(os.path.join(OUT, name + ".png"))
    normal(np.asarray(high.filter(ImageFilter.GaussianBlur(0.9)), float), 0.016).save(os.path.join(OUT, name + "_N.png"))


def card(name, w, h, draw, fill, scale=2):
    """A cut-out picture; what is cut away keeps the mean colour, so no dark rim shows at a distance."""
    img = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0))
    draw(ImageDraw.Draw(img), w * scale, h * scale, scale)
    img = img.resize((w, h), Image.LANCZOS)
    a = np.asarray(img).astype(float)
    alpha = a[..., 3:4] / 255.0
    rgb = np.where(alpha > 0.02, a[..., :3], np.array(fill, float))
    Image.fromarray(np.dstack((rgb, a[..., 3])).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))


def crop(kind, stalks, straw, ear, seed):
    def draw(d, w, h, s):
        rng = random.Random(seed)
        for i in range(stalks):
            t = i / stalks
            x, top = rng.uniform(0, w), h * rng.uniform(0.11, 0.34 - 0.13 * t)
            lean, dark = rng.uniform(-0.07, 0.07) * w, 0.55 + 0.45 * t
            c = shade(rng.choice(straw), dark * rng.uniform(0.9, 1.1))
            for ox in (-w, 0, w):
                bend = lambda q: (x + ox + lean * q * q, h - (h - top) * q)
                pts = [bend(k / 8) for k in range(9)]
                if max(p[0] for p in pts) < -60 * s or min(p[0] for p in pts) > w + 60 * s:
                    continue
                d.line(pts, fill=c + (255,), width=3 * s)
                state = rng.getstate()
                rng.seed(seed * 1000 + i)
                for _ in range(2):                                                          # dry leaves hanging off the stalk
                    q = rng.uniform(0.25, 0.7)
                    p, side = bend(q), rng.choice((-1, 1))
                    d.line([p, (p[0] + side * 16 * s, p[1] - 22 * s), (p[0] + side * 30 * s, p[1] + rng.uniform(-8, 24) * s)], fill=shade(c, 0.9) + (255,), width=3 * s)
                e = shade(rng.choice(ear), dark * rng.uniform(0.92, 1.12))
                tip, below = pts[-1], pts[-2]
                ux, uy = tip[0] - below[0], tip[1] - below[1]
                ln = math.hypot(ux, uy)
                ux, uy = ux / ln, uy / ln
                droop = lean / w * 5.0 + (0.5 if kind == "Barley" else 0.0) * (1 if lean >= 0 else -1)
                if kind == "Oats":                                                          # a loose panicle: thin arms, each with a hanging spikelet
                    for k in range(11):
                        q, side = k / 11, -1 if k % 2 else 1
                        a = (tip[0] - ux * q * 62 * s, tip[1] - uy * q * 62 * s + 0)
                        b = (a[0] + side * (6 + 20 * q) * s, a[1] + rng.uniform(-4, 10) * s)
                        d.line([a, b], fill=c + (255,), width=max(1, s))
                        d.ellipse((b[0] - 3.4 * s, b[1] - 2 * s, b[0] + 3.4 * s, b[1] + 13 * s), fill=e + (255,))
                    continue
                ax, ay = tip
                n = 10 if kind == "Wheat" else 9
                for k in range(n):                                                          # grains in two rows, the ear bowing over
                    t2 = math.atan2(uy, ux) + droop * 0.16 * k
                    vx, vy = math.cos(t2), math.sin(t2)
                    ax, ay = ax + vx * 6.4 * s, ay + vy * 6.4 * s
                    for side in (-1, 1):
                        r = (4.6 if kind == "Wheat" else 3.8) * s * (1.0 - 0.45 * abs(k / n - 0.4))
                        px, py = ax - vy * side * 3.4 * s, ay + vx * side * 3.4 * s
                        d.ellipse((px - r, py - r * 1.35, px + r, py + r * 1.35), fill=shade(e, 0.86 if side < 0 else 1.06) + (255,))
                        if kind == "Barley" or k > n - 3:                                   # awns
                            reach = (46 if kind == "Barley" else 14) * s
                            d.line([(px, py), (px + vx * reach - vy * side * 9 * s, py + vy * reach + vx * side * 9 * s)], fill=shade(e, 1.05) + (255,), width=max(1, s))
                rng.setstate(state)
    card("T_Farm_" + kind, 1024, 1024, draw, np.mean(np.array(straw), 0))


def leaves(seed):
    """Left half: a cabbage leaf. Right half: onion and kale blades."""
    def draw(d, w, h, s):
        rng = random.Random(seed)
        cx, cy = w * 0.25, h * 0.47
        rim = [(cx + math.cos(a) * w * 0.225 * r, cy + math.sin(a) * h * 0.44 * r) for a, r in ((k * math.pi / 40, 1.0 + 0.045 * math.sin(k * 1.9) + rng.uniform(-0.025, 0.025)) for k in range(80))]
        d.polygon(rim, fill=(92, 116, 74, 255))
        for k in range(1500):
            a, r = rng.uniform(0, 6.283), math.sqrt(rng.random()) * 0.92
            x, y, q = cx + math.cos(a) * w * 0.225 * r, cy + math.sin(a) * h * 0.44 * r, rng.uniform(4, 15) * s
            d.ellipse((x - q, y - q, x + q, y + q), fill=shade((88 + 26 * r, 112 + 22 * r, 72 + 18 * r), rng.uniform(0.86, 1.1)) + (255,))
        d.polygon([(cx - 9 * s, h * 0.93), (cx + 9 * s, h * 0.93), (cx + 2 * s, h * 0.08), (cx - 2 * s, h * 0.08)], fill=(168, 178, 138, 255))
        for k in range(7):
            y = h * (0.8 - k * 0.1)
            for side in (-1, 1):
                ln = w * 0.19 * math.sin(math.pi * min(1.0, 0.25 + k * 0.12))
                d.line([(cx, y), (cx + side * ln * 0.6, y - h * 0.06), (cx + side * ln, y - h * 0.14)], fill=(150, 164, 122, 255), width=4 * s)
        for i in range(34):
            t = i / 34
            x, top, lean = w * rng.uniform(0.58, 0.92), h * rng.uniform(0.05, 0.4), rng.uniform(-0.08, 0.08) * w
            c = shade(rng.choice(((96, 124, 66), (112, 134, 78), (84, 112, 62), (142, 138, 84))), 0.6 + 0.45 * t)
            pts = [(x + lean * q * q, h - (h - top) * q) for q in (0, 0.25, 0.5, 0.75, 1.0)]
            half = [6 * s, 7 * s, 6 * s, 4 * s, 1]
            d.polygon([(p[0] - r, p[1]) for p, r in zip(pts, half)] + [(p[0] + r, p[1]) for p, r in zip(pts[::-1], half[::-1])], fill=c + (255,))
            d.line(pts, fill=shade(c, 1.16) + (255,), width=2 * s)
    card("T_Farm_Leaf", 1024, 512, draw, (92, 114, 72))


def litter(seed):
    """Loose straw on the ground, thinning out to nothing before the picture's edge."""
    def draw(d, w, h, s):
        rng = random.Random(seed)
        knots = [(rng.uniform(0.28, 0.72), rng.uniform(0.28, 0.72), rng.uniform(0.1, 0.2)) for _ in range(7)]
        for i in range(2300):
            t, k = i / 2300, rng.choice(knots)
            x, y = rng.gauss(k[0], k[2]), rng.gauss(k[1], k[2])
            a, ln = rng.uniform(0, math.pi), rng.uniform(0.025, 0.085)
            dx, dy = math.cos(a) * ln, math.sin(a) * ln * 1.0
            if min(x, y, x + dx, y + dy) < 0.02 or max(x, y, x + dx, y + dy) > 0.98:
                continue
            c = shade(rng.choice(((198, 168, 108), (212, 184, 126), (172, 140, 84), (150, 122, 74), (222, 198, 144))), 0.62 + 0.4 * t)
            d.line((x * w, y * h, (x + dx * 0.5) * w + rng.uniform(-6, 6), (y + dy * 0.5) * h + rng.uniform(-6, 6), (x + dx) * w, (y + dy) * h), fill=c + (255,), width=rng.choice((5, 6, 8)))
    card("T_Farm_Litter", 1024, 1024, draw, (186, 156, 98))


def fringe(seed):
    """The cut ends of a thatch's course: straws hanging from a full top to a ragged foot, wrapping left to right."""
    def draw(d, w, h, s):
        rng = random.Random(seed)
        d.rectangle((0, 0, w, h * 0.3), fill=(96, 86, 66, 255))
        for i in range(1500):
            t = i / 1500
            x, y0, y1 = rng.uniform(0, w), h * rng.uniform(-0.3, 0.25), h * (0.98 - 0.55 * rng.random() ** 1.6)
            lean, c = rng.gauss(0.0, 0.02) * w, shade(rng.choice(((150, 138, 108), (168, 154, 120), (126, 114, 88), (108, 98, 78), (182, 166, 128))), 0.5 + 0.55 * t)
            for ox in (-w, 0, w):
                d.line((x + ox, y0, x + ox + lean, y1), fill=c + (255,), width=rng.choice((4, 5, 7)))
    card("T_Farm_Fringe", 1024, 256, draw, (138, 126, 98))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    strands("T_Farm_Straw", 1024, 5200, ((198, 166, 104), (212, 182, 122), (180, 146, 86), (222, 196, 140), (164, 132, 80)), 3.0, (260, 900), (4, 8), 3)
    strands("T_Farm_Hay", 1024, 6500, ((140, 132, 84), (156, 146, 96), (122, 118, 70), (170, 156, 108), (112, 104, 66)), 90.0, (70, 240), (2, 5), 5)
    grain("T_Farm_Grain", 512, 7)
    crop("Wheat", 150, ((196, 164, 98), (180, 148, 84), (208, 178, 112)), ((206, 166, 92), (190, 148, 76), (216, 180, 108)), 11)
    crop("Barley", 140, ((190, 170, 112), (172, 154, 98), (164, 158, 92)), ((204, 182, 122), (188, 166, 104)), 13)
    crop("Oats", 120, ((164, 156, 96), (178, 166, 108), (140, 142, 82)), ((196, 180, 126), (182, 166, 110)), 17)
    leaves(19)
    litter(23)
    fringe(29)
