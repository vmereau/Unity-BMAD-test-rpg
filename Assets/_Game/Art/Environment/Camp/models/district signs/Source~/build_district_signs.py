"""The camp districts' landmarks and the Company buildings' trade signs (docs/World/Areas/area-001/camp-districts.md):
poles, the rags and the ox skull they carry, the rope that ties them, washing, and four signs: iron on pale boards (scales, horseshoe), tin on tarred boards (cup), a cloth.

blender -b --factory-startup -P build_district_signs.py

Writes ../DistrictSigns.fbx (one object each) and DistrictSigns.blend; same files every run. Placed by
Tools/World/Place Area 1 Camp Marks from camp-marks.json, which also gives each slot its camp material.
Frame: metres, y up. Poles: the hut's floor is y 0, the gable they are lashed to lies toward -z. Tops, washing and signs: the
front is +z; a top's origin is the pole's tip, washing's the line it hangs on, a sign's the middle of its back.
"""
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
Base, norm, cross, export, to_blender = (_LIB[n] for n in ("Mesh", "norm", "cross", "export", "to_blender"))

SLOTS = ("Ds_Pole", "Ds_Bone", "Ds_Dark", "Ds_Rag", "Ds_Rope", "Ds_Iron", "Ds_Board", "Ds_Wood", "Ds_Sack", "Ds_Tin")
POLE, BONE, DARK, RAG, ROPE, IRON, BOARD, WOOD, SACK, TIN = range(len(SLOTS))
BUTT = 2.62           # the poles' lower end: nothing hangs lower than 2.6 m over a way (some stand before a door)
TIE = 2.78            # where a pole is lashed: a chock on the gable's boards, and the ridge pole (build_worker_hut.py)
RIDGE = 3.36


class Mesh(Base):
    def quad(self, idx, uv, mat, smooth):
        self.faces.append(idx)
        self.uvs.append(uv)
        self.mats.append(mat)
        self.smooth.append(smooth)

    def tube(self, points, radii, mat, sides=8, closed=False, tile=2.0, v=(0.3, 0.5)):
        """A round thing along a bent line; `radii` one per point, or (across, deep) pairs."""
        n, base, along = len(points), len(self.verts), 0.0
        u = None
        rings = []
        for i, p in enumerate(points):
            a, b = points[(i - 1) % n if closed else max(i - 1, 0)], points[(i + 1) % n if closed else min(i + 1, n - 1)]
            d = norm([b[k] - a[k] for k in range(3)])
            if u is None:
                u = norm(cross(d, (0.0, 0.0, 1.0) if abs(d[2]) < 0.9 else (1.0, 0.0, 0.0)))
            else:                                            # carried along the line, so the tube never twists
                dot = sum(u[k] * d[k] for k in range(3))
                u = norm([u[k] - d[k] * dot for k in range(3)])
            w = cross(d, u)
            rx, ry = radii[i] if isinstance(radii[i], tuple) else (radii[i], radii[i])
            if i:
                along += math.dist(points[i - 1], p)
            rings.append(along / tile)
            for s in range(sides):
                t = 2.0 * math.pi * s / sides
                self.verts.append(to_blender([p[k] + u[k] * math.cos(t) * rx + w[k] * math.sin(t) * ry for k in range(3)]))
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            end = rings[j] if j else along / tile + 0.05
            for s in range(sides):
                e = (s + 1) % sides
                v0, v1 = v[0] + (v[1] - v[0]) * s / sides, v[0] + (v[1] - v[0]) * (s + 1) / sides
                self.quad([base + i * sides + s, base + i * sides + e, base + j * sides + e, base + j * sides + s],
                          [(rings[i], v0), (rings[i], v1), (end, v1), (end, v0)], mat, True)
        if not closed:
            for i, order in ((0, -1), (n - 1, 1)):
                self.quad([base + i * sides + s for s in range(sides)][::order],
                          [(0.5 + 0.03 * math.cos(2 * math.pi * s / sides), 0.4 + 0.03 * math.sin(2 * math.pi * s / sides)) for s in range(sides)], mat, False)

    def ball(self, centre, half, mat, sides=10, rings=5):
        """A squashed ball, long along y."""
        pts, rad = [], []
        for i in range(rings + 1):
            t = -1.0 + 2.0 * i / rings
            t *= 0.98
            k = math.sqrt(1.0 - t * t)
            pts.append((centre[0], centre[1] + half[1] * t, centre[2]))
            rad.append((half[0] * k, half[2] * k))
        self.tube(pts, rad, mat, sides)

    def cloth(self, place, width, length, mat, cols=5, rows=8, tile=1.4):
        """Two-sided cloth. `place(s, t)`: the point at s (-1..1 across) and t (0..1 down)."""
        for flip in (False, True):
            base = len(self.verts)
            for r in range(rows + 1):
                for c in range(cols + 1):
                    self.verts.append(to_blender(place(-1.0 + 2.0 * c / cols, r / rows)))
            for r in range(rows):
                for c in range(cols):
                    cells = [(r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c)]
                    idx = [base + i * (cols + 1) + j for i, j in cells]
                    uv = [(j / cols * width / tile, i / rows * length / tile) for i, j in cells]
                    self.quad(idx[::-1] if flip else idx, uv[::-1] if flip else uv, mat, True)

    def plate(self, outline, z0, z1, mat):
        """A flat piece cut to a convex outline (x, y) and as thick as z0..z1."""
        n, mid = len(outline), (sum(p[0] for p in outline) / len(outline), sum(p[1] for p in outline) / len(outline))
        u0, v0, du, dv = _LIB["IRON_UV"]
        at = lambda p: (u0 + du * min(1.0, max(0.0, 0.5 + p[0])), v0 + dv * min(1.0, max(0.0, 0.5 + p[1])))
        if sum(outline[i][0] * outline[(i + 1) % n][1] - outline[(i + 1) % n][0] * outline[i][1] for i in range(n)) < 0:
            outline = outline[::-1]
        for z, order in ((z1, 1), (z0, -1)):
            base = len(self.verts)
            self.verts.extend(to_blender((p[0], p[1], z)) for p in outline)
            self._facing([base + i for i in range(n)][::order], [at(p) for p in outline][::order], mat, (0.0, 0.0, 1.0 if order > 0 else -1.0))
        for i in range(n):
            p, q = outline[i], outline[(i + 1) % n]
            base = len(self.verts)
            self.verts.extend(to_blender(c) for c in ((p[0], p[1], z0), (q[0], q[1], z0), (q[0], q[1], z1), (p[0], p[1], z1)))
            out = ((p[0] + q[0]) * 0.5 - mid[0], (p[1] + q[1]) * 0.5 - mid[1], 0.0)
            self._facing([base, base + 1, base + 2, base + 3], [at(p), at(q), at(q), at(p)], mat, out)

    def _facing(self, idx, uv, mat, out):
        """One flat face, turned to look toward `out`."""
        a, b, c = (self.verts[i] for i in idx[:3])
        n = cross([b[k] - a[k] for k in range(3)], [c[k] - a[k] for k in range(3)])
        o = to_blender(out)
        if sum(n[k] * o[k] for k in range(3)) < 0:
            idx, uv = idx[::-1], uv[::-1]
        self.quad(idx, uv, mat, False)


def pole(m, height, radius, bends, twigs=(), gap=0.33):
    """A bark pole lashed upright before a hut's gable, off the ground, so nobody's way changes; `bends`: (height, x, z)
    it passes through. `gap`: from the pole to the gable, which a chock fills (the ridge pole reaches further out)."""
    pts = [(0.0, BUTT, 0.0), (0.0, TIE, 0.0)] + [(x, y, z) for y, x, z in bends]
    m.tube(pts, [radius * (1.12 - 0.5 * p[1] / height) for p in pts], POLE, sides=9)
    for a, b, r in twigs:
        m.tube([a, [(a[k] + b[k]) * 0.5 + (0.03 if k == 1 else 0.0) for k in range(3)], b], [r, r * 0.8, r * 0.55], POLE, sides=6)
    m.box((-0.07, TIE - 0.07, -gap - 0.08), (0.07, TIE + 0.05, -radius * 0.5), 2, WOOD)
    for y, turns, back in ((TIE - 0.07, 5, 0.12), (RIDGE - 0.06, 5, 0.16)):       # round the chock, round the ridge pole
        for k in range(turns):
            loop = [(math.cos(t) * (radius + 0.03), y + k * 0.031 + 0.014 * math.sin(t + k * 2.1), -back * 0.5 + math.sin(t) * (radius + 0.03 + back * 0.5)) for t in (2 * math.pi * i / 12 for i in range(12))]
            m.tube(loop, [0.016] * 12, ROPE, sides=5, closed=True)


def rags(m, rng):
    """Strips of old linen tied along a crosspiece and the pole's last metre and a half (origin: the pole's tip)."""
    m.tube([(-0.95, -0.50, 0.05), (0.0, -0.36, 0.06), (0.88, -0.20, 0.04)], [0.024, 0.032, 0.02], POLE, sides=6)
    ties = [(-0.90, -0.49, 0.05), (-0.62, -0.45, 0.05), (-0.33, -0.41, 0.06), (0.27, -0.31, 0.06), (0.55, -0.26, 0.05), (0.82, -0.21, 0.04),
            (0.07, -0.08, 0.0), (-0.07, -0.12, 0.02), (0.08, -0.75, 0.03), (-0.08, -0.95, -0.02), (0.06, -1.25, 0.04)]
    for i, (x, y, z) in enumerate(ties):
        width, length = rng.uniform(0.18, 0.27), rng.uniform(1.0, 1.75)
        ph, turn, out = rng.uniform(0, 6), rng.uniform(-0.7, 0.7), 0.08 + rng.uniform(0.0, 0.12)

        def place(s, t, x=x, y=y, z=z, width=width, length=length, ph=ph, turn=turn, out=out):
            w = width * (0.25 + 0.75 * min(1.0, t * 4.0)) * (1.0 - 0.45 * max(0.0, t - 0.8) * (1.0 + s) * 2.0)     # knotted at the tie, torn at the foot
            a = turn + 0.7 * math.sin(ph + t * 3.0)
            drift = out * math.sin(t * math.pi * 0.6) + 0.05 * math.sin(ph + t * 7.0)
            return (x + s * w * 0.5 * math.cos(a) + drift, y - t * length, z + s * w * 0.5 * math.sin(a) + 0.04 * math.cos(ph + t * 5.0))
        m.cloth(place, width, length, RAG if i % 3 else SACK, cols=2, rows=9)
        m.ball((x, y, z), (0.03, 0.035, 0.035), ROPE, sides=6, rings=3)


def skull(m):
    """An ox skull, muzzle down (origin: the pole's tip, behind its forehead)."""
    k = 1.6
    at = lambda x, y, z: (x * k, y * k + 0.2, z * k + 0.15)
    rows = ((-0.40, 0.055, 0.035, 0.085), (-0.37, 0.088, 0.055, 0.08), (-0.27, 0.080, 0.070, 0.065), (-0.14, 0.086, 0.088, 0.045), (-0.05, 0.110, 0.105, 0.03),
            (0.03, 0.152, 0.115, 0.01), (0.10, 0.150, 0.115, 0.0), (0.18, 0.128, 0.100, -0.01), (0.235, 0.085, 0.06, -0.02))
    m.tube([at(0.0, y, z) for y, _, _, z in rows], [(w * k, d * k) for _, w, d, _ in rows], BONE, sides=14, tile=1.0)
    for s in (-1, 1):
        m.ball(at(s * 0.118, 0.035, 0.068), (0.040 * k, 0.046 * k, 0.044 * k), DARK)                                 # the eye
        m.tube([at(s * 0.045, 0.10, 0.105), at(s * 0.115, 0.105, 0.088), at(s * 0.165, 0.055, 0.04)], [0.02 * k, 0.028 * k, 0.018 * k], BONE, sides=6)   # the brow
        m.ball(at(s * 0.030, -0.275, 0.122), (0.017 * k, 0.06 * k, 0.016 * k), DARK, sides=8)                          # the nose
        horn = ((0.105, 0.185, -0.015, 0.050), (0.20, 0.215, -0.02, 0.050), (0.32, 0.225, -0.01, 0.044), (0.44, 0.25, 0.01, 0.037), (0.535, 0.32, 0.03, 0.029),
                (0.585, 0.42, 0.035, 0.020), (0.59, 0.52, 0.02, 0.011), (0.575, 0.58, 0.005, 0.003))
        m.tube([at(s * x, y, z) for x, y, z, _ in horn], [r * k for *_, r in horn], BONE, sides=9)
    for y in (-0.10, -0.02):                                                                                            # a thong round the pole
        m.tube([(math.cos(t) * 0.15, y + 0.01 * math.sin(3 * t), 0.06 + math.sin(t) * 0.12) for t in (2 * math.pi * i / 12 for i in range(12))], [0.011] * 12, ROPE, sides=5, closed=True)


def board(m, width, height, planks, mat=BOARD):
    """The pale boards behind a sign: upright planks on two battens, nailed."""
    x = -width * 0.5
    w = width / planks
    for i in range(planks):
        a, b = m.rng.uniform(-0.025, 0.025), m.rng.uniform(-0.025, 0.025)
        m.box((x + i * w + 0.003, -height * 0.5 + a, 0.03), (x + (i + 1) * w - 0.003, height * 0.5 + b, 0.055), 1, mat)
        for y in (-1, 1):
            m.box((x + (i + 0.5) * w - 0.012, y * height * 0.36 - 0.012, 0.055), (x + (i + 0.5) * w + 0.012, y * height * 0.36 + 0.012, 0.063), 1, IRON, mode="iron")
    for y in (-1, 1):
        m.box((-width * 0.44, y * height * 0.36 - 0.045, 0.0), (width * 0.44, y * height * 0.36 + 0.045, 0.03), 0, WOOD)


FACE = 0.055          # the boards' front


def bar(m, a, b, width, mat=IRON, z=FACE, deep=0.03):
    """A flat bar on the boards from a to b (x, y)."""
    d = norm((b[0] - a[0], b[1] - a[1], 0.0))
    sx, sy = -d[1] * width * 0.5, d[0] * width * 0.5
    m.plate([(a[0] + sx, a[1] + sy), (b[0] + sx, b[1] + sy), (b[0] - sx, b[1] - sy), (a[0] - sx, a[1] - sy)], z, z + deep, mat)


def scales(m):
    board(m, 1.0, 0.86, 6)
    bar(m, (0.0, -0.30), (0.0, 0.33), 0.05)
    bar(m, (-0.15, -0.31), (0.15, -0.31), 0.06)
    bar(m, (-0.37, 0.20), (0.37, 0.26), 0.05, z=FACE + 0.02)
    m.ball((0.0, 0.35, FACE + 0.03), (0.035, 0.035, 0.035), IRON, sides=8)
    for s, top in ((-1, 0.20), (1, 0.26)):
        low = top - 0.33
        for t in (-1, 1):
            bar(m, (s * 0.35, top), (s * 0.35 + t * 0.105, low), 0.017, deep=0.02)
        m.plate([(s * 0.35 + 0.135 * math.cos(a), low + 0.10 * math.sin(a)) for a in (math.pi + math.pi * i / 10 for i in range(11))], FACE, FACE + 0.05, IRON)


def horseshoe(m):
    board(m, 0.9, 0.9, 5)
    pts = [(0.0 + r * math.sin(a), 0.13 + 1.12 * r * math.cos(a)) for r, a in ((0.215 - 0.03 * max(0.0, abs(t) - 0.75) * 4, t * math.pi * 0.86) for t in (-1.0 + 2.0 * i / 16 for i in range(17)))]
    for a, b in zip(pts, pts[1:]):
        bar(m, a, b, 0.085, deep=0.035)
    for p in pts[2:-2:2]:                                                      # the nail holes show the pale board's colour
        m.plate([(p[0] - 0.011, p[1] - 0.011), (p[0] + 0.011, p[1] - 0.011), (p[0] + 0.011, p[1] + 0.011), (p[0] - 0.011, p[1] + 0.011)], FACE + 0.03, FACE + 0.037, BOARD)
    m.box((-0.36, -0.315, FACE), (0.28, -0.265, FACE + 0.04), 0, WOOD)            # the hammer
    m.plate([(0.17, -0.40), (0.27, -0.42), (0.30, -0.40), (0.30, -0.18), (0.27, -0.16), (0.17, -0.18)], FACE, FACE + 0.075, IRON)


def cup(m):
    board(m, 0.95, 0.92, 5, DARK)      # pale tin on tarred boards
    rows = ((-0.29, 0.165), (-0.28, 0.178), (0.24, 0.215), (0.29, 0.222))
    base, sides, cx = len(m.verts), 10, -0.05
    u0, v0, du, dv = _LIB["IRON_UV"]
    for y, r in rows:                                                          # half a cup, standing out of the boards
        m.verts.extend(to_blender((cx + r * math.cos(math.pi * i / sides), y, FACE + 0.55 * r * math.sin(math.pi * i / sides))) for i in range(sides + 1))
    for j in range(len(rows) - 1):
        for i in range(sides):
            idx = [base + j * (sides + 1) + i, base + (j + 1) * (sides + 1) + i, base + (j + 1) * (sides + 1) + i + 1, base + j * (sides + 1) + i + 1]
            a = math.pi * (i + 0.5) / sides
            m._facing(idx, [(u0 + du * (i + t) / sides, v0 + dv * h) for t, h in ((0, 0), (0, 1), (1, 1), (1, 0))], TIN, (math.cos(a), 0.0, math.sin(a)))
            m.smooth[-1] = True
    for y, r in ((-0.285, 0.18), (-0.06, 0.197), (0.10, 0.208), (0.285, 0.228)):       # its rims, and the marks of the measure
        m.tube([(cx + r * math.cos(math.pi * i / 10), y, FACE + 0.55 * r * math.sin(math.pi * i / 10)) for i in range(11)], [0.016] * 11, TIN, sides=5)
    m.plate([(cx + 0.215 * math.cos(2 * math.pi * i / 14), 0.285 + 0.028 * math.sin(2 * math.pi * i / 14)) for i in range(14)], FACE, FACE + 0.10, TIN)
    m.tube([(cx + x, y, FACE + 0.03) for x, y in ((0.19, 0.19), (0.29, 0.20), (0.35, 0.12), (0.35, -0.03), (0.30, -0.14), (0.175, -0.17))], [0.03, 0.03, 0.03, 0.028, 0.026, 0.026], TIN, sides=7)


def sick_cloth(m):
    """A square of white linen on a peg rail, nailed to a post."""
    m.tube([(-0.42, 0.40, 0.05), (0.0, 0.41, 0.055), (0.42, 0.40, 0.05)], [0.022, 0.026, 0.02], WOOD, sides=6)
    m.cloth(lambda s, t: (s * 0.36 * (1.0 - 0.06 * t) + 0.02 * math.sin(t * 5.0), 0.425 - t * (0.92 + 0.05 * s * s), 0.085 + 0.035 * math.sin(s * 5.2 + t * 1.5) * (0.4 + t) + 0.02 * t),
            0.72, 0.92, RAG, cols=12, rows=10)
    for x in (-0.33, 0.0, 0.33):
        m.tube([(x + 0.03 * math.cos(a), 0.405 + 0.035 * math.sin(a), 0.055 + 0.03 * math.sin(a)) for a in (2 * math.pi * i / 8 for i in range(8))], [0.007] * 8, ROPE, sides=4, closed=True)


def washing(m, width, length, mat, seed):
    """A cloth folded over the line: its front half hangs lower than its back half (origin: the line)."""
    fold = 0.22
    ph = seed * 1.7

    def place(s, t):
        d = (t - fold) * length
        z = (0.012 if t > fold else -0.012) * min(1.0, abs(d) * 12.0)
        wave = 0.045 * math.sin(s * 6.0 + ph + t * 2.0) * min(1.0, abs(d) * 1.6) + 0.03 * math.sin(ph + t * 3.0)
        return (s * width * 0.5 * (1.0 - 0.05 * max(0.0, d)) + 0.02 * math.sin(ph + d * 3.0), 0.012 - abs(d) - 0.03 * s * s * abs(d), z + wave)
    m.cloth(place, width, length, mat, cols=9, rows=14)


def build():
    rng = random.Random(27)
    out = {}

    def new(name):
        out[name] = Mesh(rng)
        return out[name]
    pole(new("Pole_Crooked"), 7.0, 0.085, ((3.0, 0.02, 0.01), (3.5, 0.06, 0.05), (4.3, 0.06, 0.19), (5.2, -0.10, 0.24), (6.2, -0.17, 0.15), (7.0, -0.08, 0.10)),
         (((0.06, 3.8, 0.12), (0.38, 4.12, 0.26), 0.03), ((-0.12, 4.95, 0.2), (-0.38, 5.2, 0.32), 0.024)))
    pole(new("Pole_Tall"), 6.0, 0.08, ((3.4, 0.0, 0.0), (4.6, 0.02, 0.02), (6.0, 0.0, 0.0)))
    line = ((3.4, 0.0, 0.0), (4.7, 0.015, 0.01)), (((0.0, 4.5, 0.0), (0.05, 4.68, 0.17), 0.024),)
    pole(new("Pole_Line"), 4.7, 0.065, *line)
    pole(new("Pole_LineHome"), 4.7, 0.065, *line, gap=0.54)
    rags(new("Top_Rags"), rng)
    skull(new("Top_OxSkull"))
    washing(new("Wash_Sack"), 0.95, 1.05, SACK, 1)
    washing(new("Wash_Linen"), 0.62, 0.95, RAG, 2)
    scales(new("Sign_Scales"))
    horseshoe(new("Sign_Horseshoe"))
    cup(new("Sign_Cup"))
    sick_cloth(new("Sign_Cloth"))
    return out


def main():
    meshes = build()
    for name in meshes:                                        # a rerun in an open Blender replaces its own objects, no others
        old = bpy.data.objects.get(name)
        if old:
            data = old.data
            bpy.data.objects.remove(old, do_unlink=True)
            bpy.data.meshes.remove(data)
    mats = []
    look = ((0.42, 0.33, 0.24), (0.62, 0.56, 0.45), (0.04, 0.035, 0.03), (0.78, 0.76, 0.7), (0.5, 0.42, 0.3), (0.16, 0.16, 0.17), (0.72, 0.62, 0.47), (0.22, 0.17, 0.12), (0.55, 0.47, 0.34), (0.75, 0.71, 0.6))
    for name, tint in zip(SLOTS, look):
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.diffuse_color = (*tint, 1.0)
        mats.append(mat)
    objects = []
    for name, mesh in meshes.items():
        used = sorted(set(mesh.mats))                          # only the slots it uses, so the model's renderers name just those
        mesh.mats = [used.index(i) for i in mesh.mats]
        objects.append(mesh.to_object(name, [mats[i] for i in used], bpy.context.scene.collection))
    export(objects, os.path.join(os.path.dirname(_HERE), "DistrictSigns.fbx"))
    bpy.data.libraries.write(os.path.join(_HERE, "DistrictSigns.blend"), set(objects) | set(mats), fake_user=True)
    return {name: mesh.triangles() for name, mesh in meshes.items()}


if __name__ == "__main__":
    print("district signs:", main())
    preview = os.environ.get("DISTRICT_SIGNS_PREVIEW")
    if preview:                                                # one row of everything, for a look without Unity
        scene = bpy.context.scene
        x = 0.0
        for o in list(scene.objects):
            if not o.name.startswith(("Pole_", "Top_", "Wash_", "Sign_")):
                o.hide_render = True
                continue
            half = max(abs(c[0]) for c in o.bound_box) + 0.25
            x += half
            o.location = (-x, 0.0, 0.0 if o.name.startswith("Pole") else 2.0)
            x += half
        cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
        scene.collection.objects.link(cam)
        cam.data.type, cam.data.ortho_scale = 'ORTHO', x + 0.4
        cam.location, cam.rotation_euler = (-x * 0.5 + 4.0, -12.0, 5.0), (math.radians(82), 0.0, math.radians(18))
        scene.camera = cam
        scene.render.engine = 'BLENDER_WORKBENCH'
        scene.display.shading.light, scene.display.shading.color_type = 'STUDIO', 'MATERIAL'
        scene.display.shading.show_backface_culling = True
        scene.render.resolution_x, scene.render.resolution_y = 2000, 900
        scene.render.filepath = preview
        bpy.ops.render.render(write_still=True)
