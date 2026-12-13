"""Placeholder parchment map of Area 1 (spec-map-tab, UX pick 23A) and the map item's icon.

Usage: python Tools/UI/build_map_art.py

A Pillow port of valley_svg(..., "parch") in
_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.working/build_map_sheet.py:
ink on parchment, hatched mountains outside the valley rim, trees as small rings, dashed roads, river and lake in
map-water over map-water-fill, names in IM Fell English Italic. Shapes and names come from that sheet, itself drawn
from docs/World/Areas/area-001/spatial.json (landmarks and targets, x / z in metres). No hero mark (25A).
Sizes are written in the units of the sheet's 24A frame (880 px wide) and scaled up, so the whole map shown in the
880 px frame of the tab looks like the accepted mockup; zoomed in, the drawing stays sharp.

Writes:
  Assets/_Game/Art/UI/Maps/Map_Area1_Valley.png       2816 x 2208, RGB
  Assets/_Game/Art/UI/Items/Item_MapOfTheValley_Icon.png  1024 x 1024 on the icons' flat grey
This is not final art (final art is a later task).
"""
import math
import pathlib
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parents[2]
GAME = ROOT / "Assets" / "_Game"
FONT = GAME / "Art" / "UI" / "Fonts" / "IMFellEnglish-Italic.ttf"
OUT_MAP = GAME / "Art" / "UI" / "Maps" / "Map_Area1_Valley.png"
OUT_ICON = GAME / "Art" / "UI" / "Items" / "Item_MapOfTheValley_Icon.png"

# DESIGN.md colours (parchment-map) and the sheet's wood tone.
PAPER, INK, WATER, WFILL, WOOD = (0xD8, 0xC7, 0xA0), (0x3B, 0x2F, 0x22), (0x3B, 0x4F, 0x63), (0x9F, 0xB0, 0xB4), (0x5D, 0x52, 0x32)
ICON_BG = (132, 130, 126)  # the flat grey of the other item icons

W, H = 2816, 2208          # final size: 3.2 x the sheet's 880 x 690 frame
SS = 2                     # supersampling (PIL lines are not antialiased)
UNIT = W / 880.0           # one sheet pixel in final pixels
X0, X1 = -430.0, 430.0
Z1 = (X1 - X0) * H / W / 2.0  # same scale on both axes (about 337 m)
Z0 = -Z1

RIM = [(-330, 290), (-100, 305), (200, 295), (385, 255), (402, 110), (398, 20), (392, -200), (360, -300), (60, -312),
       (-250, -300), (-335, -220), (-340, 40), (-430, 55), (-430, 135), (-345, 150), (-350, 250)]
RIVER = [(-430, 128), (-260, 120), (-130, 102), (-40, 80), (20, 74), (90, 80), (180, 84), (300, 78), (408, 74)]
LAKE = [(70, 58), (140, 60), (165, 28), (140, 0), (90, 3), (62, 26)]
CAMP = [(-50, 70), (62, 70), (78, 10), (42, -58), (-30, -60), (-58, 2)]
FIELDS = [(-40, -68), (45, -68), (50, -130), (-35, -135)]
QUARRY = [(180, -52), (298, -58), (322, -168), (224, -186), (178, -122)]
ROADS = [[(-38, 36), (-150, 52), (-280, 78), (-400, 90)], [(-150, 52), (-200, 20), (-224, -8)],
         [(40, -40), (120, -70), (180, -90), (226, -96)], [(1, -60), (1, -84)],
         [(50, 70), (70, 96), (110, 130), (127, 148), (80, 200), (32, 222)]]
LABELS = [("Fort", 0.8, -31, 0), ("Alderath Camp", -62, 40, 2), ("Tithe barn", 1, -84, 0),
          ("Quarry", 240, -110, 0), ("Ruins", 127, 148, 0), ("Hunting camp", 32, 222, 0), ("Wood camp", -224, -8, 0),
          ("West pass", -390, 105, 0), ("East falls", 395, 74, 2), ("Old watchtower", -334, 218, 0), ("Lake", 100, 30, 0)]
SPOTS = [(0.8, -31), (127, 148), (-334, 218), (395, 74)]
TITLE = ("The Valley of Alderath", -300, -260)


class Canvas:
    """The supersampled drawing: every size is given in sheet pixels (u)."""

    def __init__(self):
        self.w, self.h = W * SS, H * SS
        self.k = UNIT * SS
        self.img = Image.new("RGB", (self.w, self.h), PAPER)

    def p(self, x, z):
        return (x - X0) / (X1 - X0) * self.w, (Z1 - z) / (Z1 - Z0) * self.h

    def pts(self, pts):
        return [self.p(x, z) for x, z in pts]

    def mask(self):
        return Image.new("L", (self.w, self.h), 0)

    def paint(self, mask, colour, opacity=1.0):
        if opacity < 1.0:
            mask = mask.point(lambda v: int(v * opacity))
        self.img.paste(Image.new("RGB", self.img.size, colour), (0, 0), mask)


def smooth(q, close=False):
    """The sheet's smooth(): quadratic curves through the midpoints, sampled to a polyline."""
    if close:
        q = q + q[:2]
    out = [((q[0][0] + q[1][0]) / 2, (q[0][1] + q[1][1]) / 2)]
    for i in range(1, len(q) - 1):
        a = out[-1]
        c = q[i]
        b = ((q[i][0] + q[i + 1][0]) / 2, (q[i][1] + q[i + 1][1]) / 2)
        for s in range(1, 17):
            t = s / 16
            out.append(((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * b[0],
                        (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * b[1]))
    return out


def dashed(points, on, off):
    """Splits a polyline into dash polylines (lengths in canvas pixels)."""
    dashes, cur, pos, drawing = [], [points[0]], 0.0, True
    seg_left = on
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        length = math.hypot(bx - ax, by - ay)
        t = 0.0
        while length - t > 1e-6:
            step = min(seg_left, length - t)
            t += step
            seg_left -= step
            pt = (ax + (bx - ax) * t / length, ay + (by - ay) * t / length)
            if drawing:
                cur.append(pt)
            if seg_left <= 1e-6:
                if drawing and len(cur) > 1:
                    dashes.append(cur)
                drawing = not drawing
                seg_left = on if drawing else off
                cur = [pt]
    if drawing and len(cur) > 1:
        dashes.append(cur)
    return dashes


def line(c, points, width_u, colour, opacity=1.0, dash=None, close=False):
    if close:
        points = points + [points[0]]
    m = c.mask()
    d = ImageDraw.Draw(m)
    width = max(1, round(width_u * c.k))
    parts = dashed(points, dash[0] * c.k, dash[1] * c.k) if dash else [points]
    for part in parts:
        d.line(part, fill=255, width=width, joint="curve")
        if not dash:  # round ends like the sheet's linecap on the wide river
            r = width / 2
            for x, y in (part[0], part[-1]):
                d.ellipse((x - r, y - r, x + r, y + r), fill=255)
    c.paint(m, colour, opacity)


def hatch_mask(c, region):
    """35 degree hatch lines (the sheet's pattern: 8 u apart, 1.2 u wide) clipped to region."""
    m = c.mask()
    d = ImageDraw.Draw(m)
    spacing, width = 8 * c.k, max(1, round(1.2 * c.k))
    ang = math.radians(35)
    dx, dy = math.cos(ang), math.sin(ang)  # direction across the lines
    diag = math.hypot(c.w, c.h)
    n = int(diag / spacing) + 2
    for i in range(-n, n + 1):
        ox, oy = c.w / 2 + dx * i * spacing, c.h / 2 + dy * i * spacing
        d.line([(ox - dy * diag, oy + dx * diag), (ox + dy * diag, oy - dx * diag)], fill=255, width=width)
    return Image.fromarray((np.asarray(m, dtype=np.uint16) * np.asarray(region, dtype=np.uint16) // 255).astype(np.uint8))


def grain(img):
    """Paper grain and faint stains (the sheet's turbulence filter, approximated)."""
    rnd = np.random.default_rng(7)
    a = np.asarray(img, dtype=np.float32)
    h, w = a.shape[:2]
    fine = rnd.random((h, w), dtype=np.float32)
    stains = Image.fromarray((rnd.random((h // 160 + 2, w // 160 + 2)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    stains = np.asarray(stains, dtype=np.float32) / 255.0
    tone = np.array([0.3, 0.25, 0.15], dtype=np.float32) * 255
    alpha = (fine * 0.14 + stains * 0.10)[..., None]
    a = a * (1 - alpha) + tone * alpha
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def draw_map():
    c = Canvas()
    rim = smooth(c.pts(RIM), close=True)
    inside = c.mask()
    ImageDraw.Draw(inside).polygon(rim, fill=255)
    outside = inside.point(lambda v: 255 - v)
    c.paint(hatch_mask(c, outside), INK, 0.55)                      # mountains outside the rim
    line(c, rim, 2.2, INK)

    rnd = random.Random(3)                                            # woods: the sheet's seed and rules
    trees = c.mask()
    d = ImageDraw.Draw(trees)
    r, wt = 4.2 * 880 / 1500 * c.k, max(1, round(1.3 * c.k))
    for _ in range(1100):
        x, z = rnd.uniform(-330, 390), rnd.uniform(-300, 290)
        clear = (-70 < x < 90 and -140 < z < 80) or (170 < x < 330 and -190 < z < -45) or (60 < x < 170 and 10 < z < 75)
        if not clear and abs(z - (128 - (x + 430) * 0.065)) > 22:
            px, py = c.p(x, z)
            d.ellipse((px - r, py - r, px + r, py + r), outline=255, width=wt)
    c.paint(trees, WOOD, 0.75)

    lake = smooth(c.pts(LAKE), close=True)
    m = c.mask()
    ImageDraw.Draw(m).polygon(lake, fill=255)
    c.paint(m, WFILL)
    line(c, lake, 1.8, WATER)
    river = smooth(c.pts(RIVER))
    line(c, river, 24 * 880 / 1500, WFILL)
    line(c, river, 1.4, WATER, dash=(14, 6))

    for road in ROADS:
        q = c.pts(road)
        line(c, smooth(q) if len(road) > 2 else q, 1.6, INK, dash=(7, 5))
    line(c, c.pts(CAMP), 2.4, INK, close=True)
    fields = c.pts(FIELDS)
    m = c.mask()
    ImageDraw.Draw(m).polygon(fields, fill=255)
    c.paint(hatch_mask(c, m), INK, 0.55 * 0.7)
    line(c, fields, 1.2, INK, 0.7, close=True)
    line(c, c.pts(QUARRY), 2.0, INK, dash=(2, 4), close=True)

    m = c.mask()
    d = ImageDraw.Draw(m)
    half = 5 * math.sqrt(2) * c.k                                     # 10 u square turned 45 degrees
    for x, z in SPOTS:
        px, py = c.p(x, z)
        d.polygon([(px, py - half), (px + half, py), (px, py + half), (px - half, py)], fill=255)
    c.paint(m, INK)

    fs = max(20.0, 26 * 880 / 1500)
    font = ImageFont.truetype(str(FONT), round(fs * c.k))
    m = c.mask()
    d = ImageDraw.Draw(m)
    for text, x, z, a in LABELS:
        px, py = c.p(x, z)
        anchor = "rs" if a == 2 else "ls"
        dx = -12 if a == 2 else 12
        d.text((px + dx * c.k, py + fs * 0.35 * c.k), text, font=font, fill=255, anchor=anchor)
    c.paint(m, INK)
    m = c.mask()
    tx, ty = c.p(TITLE[1], TITLE[2])
    ImageDraw.Draw(m).text((tx, ty), TITLE[0], font=ImageFont.truetype(str(FONT), round(fs * 1.5 * c.k)), fill=255, anchor="ls")
    c.paint(m, INK, 0.85)

    out = c.img.resize((W, H), Image.LANCZOS)
    return grain(out)


def draw_icon(art):
    """A folded sheet of the map, turned on the diagonal, on the icons' flat grey."""
    size = 1024
    # The camp, lake and roads: the middle of the map.
    cw, ch = 1400, 1050
    crop = art.crop(((W - cw) // 2 - 120, (H - ch) // 2 - 60, (W + cw) // 2 - 120, (H + ch) // 2 - 60)).resize((620, 465), Image.LANCZOS)
    a = np.asarray(crop, dtype=np.float32)
    panels = 3                                                        # fold shading: alternate light / shade
    pw = a.shape[1] / panels
    for i in range(panels):
        x0, x1 = int(i * pw), int((i + 1) * pw)
        ramp = np.linspace(1.04, 0.90, x1 - x0) if i % 2 == 0 else np.linspace(0.90, 1.02, x1 - x0)
        a[:, x0:x1] *= ramp[None, :, None]
    sheet = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")
    d = ImageDraw.Draw(sheet)
    for i in range(1, panels):
        x = int(i * pw)
        d.line([(x, 0), (x, sheet.height)], fill=INK + (90,), width=3)
    d.rectangle((0, 0, sheet.width - 1, sheet.height - 1), outline=INK + (200,), width=5)
    sheet = sheet.rotate(32, resample=Image.BICUBIC, expand=True)
    icon = Image.new("RGBA", (size, size), ICON_BG + (255,))
    icon.alpha_composite(sheet, ((size - sheet.width) // 2, (size - sheet.height) // 2))
    return icon.convert("RGB")


def main():
    OUT_MAP.parent.mkdir(parents=True, exist_ok=True)
    art = draw_map()
    art.save(OUT_MAP, optimize=True)
    draw_icon(art).save(OUT_ICON, optimize=True)
    print(OUT_MAP)
    print(OUT_ICON)


if __name__ == "__main__":
    main()
