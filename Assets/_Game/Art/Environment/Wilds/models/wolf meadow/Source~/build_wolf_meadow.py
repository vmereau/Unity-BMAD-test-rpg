"""
The wolf meadow (spec-area-1-wolf-meadow; look and brief: Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md): the den's torn
roots, burrow (passage and chamber, spec-wolf-den-interior) and spoil, the kill's bones and pale hair, the farmhand's pack, the hilltop cairn, and the flat and
standing plants of the designed forest (straw clump, leaf patch, moss patch). It also says where every piece goes, the
pack rocks and the den's fir included.

Run headless:        blender -b -P build_wolf_meadow.py
or from a session:   runpy.run_path(r"...\\build_wolf_meadow.py", run_name="__main__")

Writes ../WolfMeadow.fbx (one object per mesh), ../WolfMeadow.json (the parts file Area1WolfMeadow builds from) and
WolfMeadow.blend beside this script. This script is the only source of the sizes and of each piece's first pose. The
body is its own model (build_meadow_body.py).

Frame (Unity's, converted per vertex by the library): y up. Each mesh is modelled round its piece's origin. `den_slab.json` is
the den slab's surface as measured in Unity with the pose below: measure it again when SLAB changes. The ground's own
shapes (den cut, bowl, trail) are the `wood` block of docs/World/Areas/area-001/wilds.json.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))


def _find_up(start, name):
    path = start
    while os.path.basename(path) != name:
        parent = os.path.dirname(path)
        if parent == path:
            raise RuntimeError("no '%s' folder above %s" % (name, start))
        path = parent
    return path


_LIB = runpy.run_path(os.path.join(_find_up(_HERE, "Environment"), "Camp", "models", "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
Mesh, materials, export, to_blender, normal = (_LIB[n] for n in ("Mesh", "materials", "export", "to_blender", "_normal"))
norm, cross = _LIB["norm"], _LIB["cross"]
_N = len(_LIB["MATERIALS"])
ROOT, SPOIL, DARK, BONE, HAIR, STRAW, LEAVES, MOSS, STONE, CLOTH, STRAP, DEN_EARTH, DEN_ROOT, DEN_ROCK, DEN_STRAW, DEN_BONE = range(_N, _N + 16)
OWN = (("Wm_Root", (0.16, 0.11, 0.08, 1)), ("Wm_Earth", (0.2, 0.15, 0.11, 1)), ("Wm_Dark", (0, 0, 0, 1)), ("Wm_Bone", (0.5, 0.44, 0.34, 1)),
       ("Wm_Hair", (0.75, 0.68, 0.55, 1)), ("Wm_Straw", (0.7, 0.58, 0.32, 1)),
       ("Wm_Leaves", (0.35, 0.22, 0.12, 1)), ("Wm_Moss", (0.2, 0.25, 0.1, 1)), ("Wm_Stone", (0.4, 0.4, 0.4, 1)),
       ("Wm_Cloth", (0.35, 0.31, 0.24, 1)), ("Wm_Strap", (0.17, 0.11, 0.07, 1)),
       # the burrow's inside: the same surfaces without the sky's light on them (occluded materials in Unity)
       ("Wm_DenEarth", (0.12, 0.09, 0.07, 1)), ("Wm_DenRoot", (0.1, 0.07, 0.05, 1)), ("Wm_DenRock", (0.2, 0.2, 0.2, 1)), ("Wm_DenStraw", (0.4, 0.33, 0.18, 1)),
       ("Wm_DenBone", (0.6, 0.55, 0.45, 1)))
_LIB["TILE_OF"].update({SPOIL: 1.6, STONE: 1.2, CLOTH: 0.7})

SEED = 6121
DEN = (85.0, 5.0, -131.5)         # the den piece's origin: the middle of its mouth, on the cut floor
# Pack rocks of the den: prefab, centre, euler (Unity), scale.
SLAB = ("SM_Small_Rock_E", (2.6, 2.8, 0.0), (0, 73, 4), 3.0)
BOULDERS = (("SM_bigRockA_a1", (1.9, 0.9, 2.9), (0, 75, 8), 1.05), ("SM_bigRockA_a1", (1.6, 0.8, -2.9), (10, 110, 0), 1.0),
            ("SM_bigRockB_a1", (0.3, 0.3, 3.9), (0, 20, 0), 0.8), ("SM_bigRockA_a1", (3.6, 1.6, -4.2), (0, 30, 20), 1.2))
# Flat stones of the slab's own rock, leaning against the earth on both sides of the hole.
JAMBS = (("SM_Small_Rock_E", (1.85, 0.3, 1.62), (20, 20, 48), 0.6), ("SM_Small_Rock_E", (1.75, 0.2, -1.72), (-8, 200, -40), 0.5))
FIR = ("Wood_Fir_L_02", (3.9, 3.3, 0.6), (0, 40, 0), 1.0)


# ------------------------------------------------------------------------------------------------- helpers

def path_tube(mesh, points, radii, mat, sides=6, tile=0.6):
    """A bent round piece through `points` (y up), one radius per point, closed to a point where the radius is 0."""
    n = len(points)
    rings = []
    ref = (0.0, 1.0, 0.0)
    length = 0.0
    lengths = [0.0]
    for i in range(1, n):
        length += math.dist(points[i - 1], points[i])
        lengths.append(length)
    for i in range(n):
        a, b = points[max(0, i - 1)], points[min(n - 1, i + 1)]
        ax = norm([b[k] - a[k] for k in range(3)])
        # The frame is carried along the path, so a bend never twists the piece.
        side = cross(ax, ref) if i == 0 else [last[k] - ax[k] * sum(last[j] * ax[j] for j in range(3)) for k in range(3)]
        if sum(c * c for c in side) < 1e-4:
            side = cross(ax, (1.0, 0.0, 0.0))
        side = last = norm(side)
        up = cross(side, ax)
        base = len(mesh.verts)
        for s in range(sides):
            ang = 2 * math.pi * s / sides
            r = max(radii[i], 0.002)
            mesh.verts.append(to_blender([points[i][k] + (side[k] * math.cos(ang) + up[k] * math.sin(ang)) * r for k in range(3)]))
        rings.append(base)
    girth = 2 * math.pi * max(radii)
    for i in range(n - 1):
        mid = to_blender([(points[i][k] + points[i + 1][k]) * 0.5 for k in range(3)])
        for s in range(sides):
            t = (s + 1) % sides
            quad = [rings[i] + s, rings[i] + t, rings[i + 1] + t, rings[i + 1] + s]
            uv = [(s / sides * girth / tile, lengths[i] / tile), ((s + 1) / sides * girth / tile, lengths[i] / tile),
                  ((s + 1) / sides * girth / tile, lengths[i + 1] / tile), (s / sides * girth / tile, lengths[i + 1] / tile)]
            p = [mesh.verts[k] for k in quad]
            nn = normal(p[0], p[1], p[2])
            if sum(nn[k] * (p[0][k] - mid[k]) for k in range(3)) < 0:
                quad.reverse()
                uv.reverse()
            mesh.faces.append(quad)
            mesh.uvs.append(uv)
            mesh.mats.append(mat)
            mesh.smooth.append(True)


def lump(mesh, centre, size, mat, rng, tile=0.8, rough=0.15):
    """A clod or a stone: a rough ball of 64 triangles."""
    rows, cols = 5, 8
    base = len(mesh.verts)
    pts = []
    for r in range(rows):
        lat = math.pi * r / (rows - 1)
        for c in range(cols):
            lon = 2 * math.pi * c / cols
            k = rng.uniform(1.0 - rough, 1.0 + rough)
            p = [centre[0] + size[0] * k * math.sin(lat) * math.cos(lon), centre[1] + size[1] * k * math.cos(lat),
                 centre[2] + size[2] * k * math.sin(lat) * math.sin(lon)]
            pts.append(p)
            mesh.verts.append(to_blender(p))
    mid = to_blender(centre)
    for r in range(rows - 1):
        for c in range(cols):
            d = (c + 1) % cols
            quad = [r * cols + c, r * cols + d, (r + 1) * cols + d, (r + 1) * cols + c]
            uv = [(pts[i][0] / tile + pts[i][2] / tile * 0.5, pts[i][1] / tile + pts[i][2] / tile * 0.5) for i in quad]
            p = [mesh.verts[base + i] for i in quad]
            nn = [normal(p[0], p[1], p[2])[k] + normal(p[0], p[2], p[3])[k] for k in range(3)]
            if sum(nn[k] * (sum(q[k] for q in p) / 4 - mid[k]) for k in range(3)) < 0:
                quad.reverse()
                uv.reverse()
            mesh.faces.append([base + i for i in quad])
            mesh.uvs.append(uv)
            mesh.mats.append(mat)
            mesh.smooth.append(True)


def card(mesh, foot, yaw, half, height, rect, lean, mat, rows=3):
    """One upright card with `rows` steps, leaning outward; rect = (u0, u1, v0, v1) of the atlas."""
    base = len(mesh.verts)
    dx, dz = math.cos(yaw), math.sin(yaw)
    ox, oz = -dz, dx
    for r in range(rows + 1):
        t = r / rows
        out = lean * height * t * t
        for s in (-1, 1):
            mesh.verts.append(to_blender([foot[0] + dx * s * half + ox * out, foot[1] + height * t, foot[2] + dz * s * half + oz * out]))
    for r in range(rows):
        a = base + r * 2
        mesh.faces.append([a, a + 1, a + 3, a + 2])
        v0 = rect[2] + (rect[3] - rect[2]) * r / rows
        v1 = rect[2] + (rect[3] - rect[2]) * (r + 1) / rows
        mesh.uvs.append([(rect[0], v0), (rect[1], v0), (rect[1], v1), (rect[0], v1)])
        mesh.mats.append(mat)
        mesh.smooth.append(True)


# --------------------------------------------------------------------------------------------- undergrowth

# Tufts of the straw atlas (T_Wilds_Straw_D): u0, u1, v0, v1, the foot's u.
# The boxes stop short of their neighbours: the tall tuft's dark foot sits right above the seed heads, at v 0.594.
SEEDED, TALL, DENSE, THIN = (0.19, 0.625, 0.012, 0.59, 0.435), (0.0, 0.405, 0.597, 1.0, 0.217), (0.655, 0.985, 0.66, 0.985, 0.805), (0.65, 0.985, 0.012, 0.625, 0.865)


def straw(rng):
    """A thick clump about 0.9 m high: a dense foot, long blades, seed heads. Bent by the shader, never here."""
    m = Mesh(rng)
    for i, (rect, height, width) in enumerate(((DENSE, 0.5, 0.62), (DENSE, 0.55, 0.66), (DENSE, 0.46, 0.6), (TALL, 0.74, 0.8), (TALL, 0.8, 0.84),
                                               (SEEDED, 0.95, 0.7), (THIN, 0.9, 0.52))):
        yaw = math.pi * (i * 0.382) + rng.uniform(-0.2, 0.2)
        shift = ((rect[0] + rect[1]) * 0.5 - rect[4]) / (rect[1] - rect[0]) * width   # the card's middle off the tuft's foot
        x, z = rng.uniform(-0.16, 0.16), rng.uniform(-0.16, 0.16)
        card(m, (x + math.cos(yaw) * shift, -0.03, z + math.sin(yaw) * shift), yaw, width * 0.5, height, rect[:4], rng.uniform(-0.12, 0.12), STRAW)
    return m


def patch(rng, size, crown, mat, cells=4):
    """Leaves or moss lying on the ground: a loose square, a little higher in the middle, its rim under the surface."""
    m = Mesh(rng)
    base = 0
    for r in range(cells + 1):
        for c in range(cells + 1):
            u, v = c / cells, r / cells
            d = min(1.0, math.hypot(u - 0.5, v - 0.5) * 2.0)
            y = crown * (1.0 - d * d) - 0.012 * d + rng.uniform(-0.006, 0.006)
            m.verts.append(to_blender([(u - 0.5) * size, y + 0.012, (v - 0.5) * size]))
    for r in range(cells):
        for c in range(cells):
            i = r * (cells + 1) + c
            quad = [i, i + 1, i + cells + 2, i + cells + 1]
            uv = [(c / cells, r / cells), ((c + 1) / cells, r / cells), ((c + 1) / cells, (r + 1) / cells), (c / cells, (r + 1) / cells)]
            p = [m.verts[k] for k in quad]
            if normal(p[0], p[1], p[2])[2] < 0:
                quad.reverse()
                uv.reverse()
            m.faces.append(quad)
            m.uvs.append(uv)
            m.mats.append(mat)
            m.smooth.append(True)
    return m


# ------------------------------------------------------------------------------------------------- the den

class Slab:
    def __init__(self):
        with open(os.path.join(_HERE, "den_slab.json")) as f:
            d = json.load(f)
        self.d = d

    def _at(self, grid, a, z, a0):
        i = int(round((a - a0) / self.d["step"]))
        j = int(round((z - self.d["z0"]) / self.d["step"]))
        g = self.d[grid]
        return g[i][j] if 0 <= i < len(g) and 0 <= j < len(g[0]) else None

    def smooth(self, grid, a, z, a0):
        vals = [v for da in (-0.2, 0, 0.2) for dz in (-0.2, 0, 0.2) for v in [self._at(grid, a + da, z + dz, a0)] if v is not None]
        return sum(vals) / len(vals) if vals else None

    def top(self, x, z):
        return self.smooth("top", x, z, self.d["x0"])

    def front(self, y, z):
        return self.smooth("front", y, z, self.d["y0"])

    def under(self, x, z):
        return self.smooth("under", x, z, self.d["x0"])


def den_roots(rng):
    """The fir's roots: over the slab from its foot, down the west face, and hanging loose in front of the hole."""
    m = Mesh(rng)
    slab = Slab()
    fx, fy, fz = FIR[1]
    # Where each root crosses the lip, how thick it is, how far it wanders on the way down and how much hangs free below.
    # Uneven on purpose: two bundles, a gap, a few strays. Evenly spaced roots read as a fringe.
    for z1, r0, slant, drop in ((-2.15, 0.07, 0.12, 0.35), (-1.72, 0.14, -0.05, 0.7), (-1.5, 0.06, 0.1, 1.05), (-1.28, 0.08, 0.22, 0.5),
                                (-0.6, 0.05, 0.05, 0.2), (0.0, 0.16, 0.12, 0.85), (0.24, 0.06, 0.2, 1.2), (0.5, 0.1, 0.3, 0.55),
                                (0.62, 0.045, 0.1, 0.95), (1.4, 0.12, -0.12, 0.4), (1.62, 0.05, 0.02, 0.75), (2.2, 0.09, -0.1, 0.25)):
        lip = slab.front(2.9, z1)
        if lip is None:
            continue
        pts, rad = [], []
        bend = rng.uniform(-0.55, 0.55)
        for i in range(9):
            t = i / 8
            x = fx + (lip + 0.18 - fx) * t
            z = fz + (z1 - fz) * t ** 0.8 + math.sin(t * math.pi) * bend + rng.uniform(-0.07, 0.07)
            y = slab.top(x, z)
            if y is None:
                continue
            pts.append([x, y - r0 * 0.45 * (1 - t), z])   # sunk in moss and soil on top, free at the lip
            rad.append(r0 * (1.05 - 0.15 * t) * rng.uniform(0.85, 1.15))
        if len(pts) < 3:
            continue
        # over the lip and down the face, slanting across it
        z = z1
        for y in (3.1, 2.8, 2.5, 2.2, 1.95):
            if y > pts[-1][1] - 0.12:
                continue
            z += slant * 0.24 + rng.uniform(-0.05, 0.05)
            x = slab.front(y, z)
            if x is None:
                continue
            pts.append([x - 0.02, y, z])
            rad.append(r0 * (0.95 - 0.16 * (3.1 - y)) * rng.uniform(0.85, 1.15))
        held = len(pts) - 1
        # and free below it: over the upper half of the hole only
        x, y, z = pts[-1]
        for i in range(1, 6):
            t = i / 5
            z += slant * 0.1 * (1 - t) + rng.uniform(-0.1, 0.1)
            pts.append([x + 0.22 * t + rng.uniform(-0.09, 0.09), y - drop * t, z])
            rad.append(r0 * 0.68 * (1 - t) + 0.005)
        path_tube(m, pts, rad, ROOT, sides=6)
        if r0 > 0.07:   # a thinner root leaves it on the face
            a = pts[max(1, held - 2)]
            side = rng.choice((-1, 1))
            path_tube(m, [a, [a[0] - 0.02, a[1] - 0.25, a[2] + side * 0.07], [a[0] + 0.02, a[1] - 0.55, a[2] + side * 0.12],
                          [a[0] + 0.1, a[1] - 0.55 - drop * 0.6, a[2] + side * rng.uniform(0.12, 0.25)]], [r0 * 0.5, r0 * 0.42, r0 * 0.3, 0.004], ROOT, sides=5)
    # thin rootlets from the slab's underside
    for k in range(14):
        z = rng.uniform(-2.2, 2.1)
        face = slab.front(2.2, z)
        if face is None:
            continue
        x = face + rng.uniform(0.05, 0.5)
        y = slab.under(x, z) or 1.85
        n = rng.uniform(0.3, 0.95)
        pts = [[x, y + 0.08, z]]
        for i in range(1, 5):
            pts.append([x + rng.uniform(-0.05, 0.05) * i, y + 0.08 - n * i / 4, z + rng.uniform(-0.05, 0.05) * i])
        path_tube(m, pts, [0.017, 0.014, 0.011, 0.007, 0.003], ROOT, sides=4)
    # and a few that run down the earth of the funnel into the ground
    noise = Wobble(5)            # den_burrow's
    for a0, a1, s0, s1, r0 in ((1.05, 0.2, 0.1, 0.5, 0.06), (1.3, 0.55, 0.15, 0.62, 0.035), (2.0, 2.75, 0.1, 0.55, 0.05), (2.3, 3.0, 0.05, 0.3, 0.07)):
        pts, rad = [], []
        for i in range(9):
            t = i / 8
            r = r0 * (1.0 - 0.7 * t)
            sway = 0.06 * math.sin(i * 1.9 + a0 * 7)
            pts.append(funnel_skin(s0 + (s1 - s0) * t + sway * 0.4, a0 + (a1 - a0) * t + sway, slab, noise, r * (0.5 if i < 8 else -1.0)))
            rad.append(r)
        path_tube(m, pts, rad, ROOT, sides=5)
    # roots gripping the rest of the slab, east and to the sides: they go into the hill
    for ang, reach in ((-2.0, 0.9), (-1.2, 1.5), (-0.5, 0.8), (0.55, 1.3), (1.3, 0.7), (2.05, 1.2)):
        pts, rad = [], []
        r0 = rng.uniform(0.06, 0.1)
        turn = rng.uniform(-0.5, 0.5)
        for i in range(6):
            t = i / 5
            a = ang + turn * t
            x, z = fx + math.cos(a) * reach * t, fz + math.sin(a) * reach * t
            y = slab.top(x, z)
            pts.append([x, (y if y is not None else pts[-1][1] - 0.3) - r0 * (0.4 + 0.8 * t), z])
            rad.append(r0 * (1.3 - 0.7 * t))
        path_tube(m, pts, rad, ROOT, sides=6)
    return m


# The burrow (spec-wolf-den-interior), in the den's frame, floor at y 0. The passage runs east under the slab, over the hole
# of the terrain (wilds.json, den.hole), and opens into a chamber that lies wholly under the hill.
MOUTH_X, NECK_X, BACK_X = 2.3, 6.3, 11.3
THROAT_X = 3.4                   # where the funnel of the mouth has narrowed to the passage
PASSAGE_Z, PASSAGE_HALF, PASSAGE_HIGH = -0.34, 0.86, 1.48
CHAMBER_Z, CHAMBER_HALF, CHAMBER_HIGH = -1.0, 2.25, 2.3
ARCH, FLOOR = 26, 8               # segments of one section: roof and walls, floor
FUNNEL = 9                       # rows of the mouth's funnel
SQUARE = 0.6                      # superellipse power of a section: lower = squarer


def ease(v, a, b):
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def den_section(x):
    """(middle z, half width, height, floor) of the burrow at x."""
    into = ease(x, NECK_X - 0.1, NECK_X + 0.9)
    z = PASSAGE_Z + (CHAMBER_Z - PASSAGE_Z) * ease(x, NECK_X - 1.0, NECK_X + 1.0)
    half = PASSAGE_HALF + (CHAMBER_HALF - PASSAGE_HALF) * into
    high = PASSAGE_HIGH + (CHAMBER_HIGH - PASSAGE_HIGH) * into
    end = max(0.0, (x - 9.3) / (BACK_X + 0.12 - 9.3))
    round_off = (1.0 - end ** 3) ** 0.5
    # the floor comes up out of the trodden ground inside the mouth, over the edge of the terrain's hole
    floor = -0.16 + 0.21 * ease(x, MOUTH_X, 2.9) - 0.03 * ease(x, 3.6, 5.0)
    return z, half * round_off, high * (0.45 + 0.55 * round_off), floor


def arch_point(x, a, z, half, high, floor):
    c, s = math.cos(a), math.sin(a)
    return [x, floor + (high - floor) * abs(s) ** SQUARE, z + half * math.copysign(abs(c) ** SQUARE, c)]


class Wobble:
    """Smooth noise in space from a few sines: the same everywhere, so neighbouring pieces meet."""

    def __init__(self, seed):
        rng = random.Random(seed)
        self.waves = [([rng.uniform(-1, 1) * f for _ in range(3)], rng.uniform(0, 6.28), 1.0 / f) for f in (1.6, 2.3, 3.1, 4.4, 6.0, 8.5)]

    def at(self, p):
        return sum(math.sin(sum(w[k] * p[k] for k in range(3)) * 1.7 + ph) * amp for w, ph, amp in self.waves) / 1.6


def bulge(p, floor):
    """How far the passage's wall is dug out beyond its section: uneven near the mouth, never inward (a body needs the room)."""
    near = 1.0 - (ease(p[0], 3.3, 3.9) if p[2] > PASSAGE_Z else ease(p[0], 3.8, 4.7))   # the hill stands right behind the north wall
    return 0.03 + 0.2 * near * max(0.0, math.sin(p[2] * 2.1 + p[1] * 1.7 + 0.6) * 0.6 + math.sin(p[1] * 3.3 - p[2] * 1.3 + p[0] * 1.9) * 0.5) * min(1.0, max(0.0, p[1] - floor - 0.1) / 0.4)


def funnel_point(s, a, slab):
    """The earth round the mouth: at s = 0 buried in the boulders and up in the slab, at s = 1 the passage's section."""
    up = max(0.0, math.sin(a))
    z, half, high, floor = den_section(THROAT_X)
    inner = arch_point(THROAT_X, a, z, half, high, floor)
    # outside: wide on the ground, further back at the top, so the slab overhangs and is the lintel
    side, c = (2.35 + 0.5 * up if math.cos(a) > 0 else 2.45 + 1.0 * up), math.cos(a)
    o = [1.0 + 1.1 * up ** 1.4 + 0.18 * math.sin(a * 5.0 + 1.0) * up,
         -0.3 + 2.5 * up ** 0.55, -0.05 + side * math.copysign(abs(c) ** 0.45, c)]      # square-shouldered: its corners stay in the boulders
    roof = None
    for step in range(9):         # behind the slab's lip, wherever it is at this z
        roof = slab.under(o[0], o[2])
        if roof is not None and slab.under(o[0] - 0.25, o[2]) is not None:
            break
        o[0] += 0.15
    if roof is not None:
        o[1] = min(o[1], roof + 0.22)
    if o[2] > 2.4:
        o[1] = min(o[1], 1.72)     # under the north boulder's shoulder
    r = (1.0 - s) ** 1.75        # steep at the outside, running along the passage at the end
    return [o[0] + (inner[0] - o[0]) * s, inner[1] + (o[1] - inner[1]) * r, inner[2] + (o[2] - inner[2]) * r]


def funnel_skin(s, a, slab, noise, lift=0.0):
    """The funnel's lumpy surface, `lift` metres off it."""
    p = funnel_point(s, a, slab)
    z, half, high, floor = den_section(THROAT_X)
    out = norm([0.0, p[1] - high * 0.45, p[2] - z])
    lumps = noise.at(p) * 0.17 * math.sin(math.pi * min(1.0, s * 1.15 + 0.12)) if s < 0.9 else 0.0
    if s > 0.45:                       # toward the throat only outward
        lumps = lumps + (abs(lumps) - lumps) * min(1.0, (s - 0.45) / 0.2)
    d = lumps * min(1.0, max(0.15, (p[1] + 0.3) / 0.6)) + bulge(p, floor) * s
    return [p[0] - 0.4 * lumps * (1 - s) - lift * 0.7, p[1] + out[1] * (d - lift * 0.4), p[2] + out[2] * (d - lift * 0.7)]


def skin(m, rings, mat, toward, tile=1.6, closed=False, smooth=True, depth=0.0):
    """Quads between rows of points; each faces `toward(middle of the quad)`."""
    base = len(m.verts)
    n = len(rings[0])
    for ring in rings:
        m.verts.extend(to_blender(p) for p in ring)
    along = [depth]
    for i in range(1, len(rings)):
        along.append(along[-1] + max(math.dist(rings[i - 1][n // 3], rings[i][n // 3]), abs(rings[i][0][0] - rings[i - 1][0][0])))
    girth = []
    for ring in rings:
        g = [0.0]
        for k in range(1, n + 1):
            g.append(g[-1] + math.dist(ring[k - 1], ring[k % n]))
        girth.append(g)
    for i in range(len(rings) - 1):
        for k in range(n if closed else n - 1):
            q = (k + 1) % n
            pts = [rings[i][k], rings[i][q], rings[i + 1][q], rings[i + 1][k]]
            quad = [base + i * n + k, base + i * n + q, base + (i + 1) * n + q, base + (i + 1) * n + k]
            uv = [(along[i] / tile, girth[i][k] / tile), (along[i] / tile, girth[i][k + 1] / tile),
                  (along[i + 1] / tile, girth[i + 1][k + 1] / tile), (along[i + 1] / tile, girth[i + 1][k] / tile)]
            mid = [sum(p[a] for p in pts) / 4 for a in range(3)]
            want = toward(mid)
            p = [m.verts[v] for v in quad]
            nn = [normal(p[0], p[1], p[2])[a] + normal(p[0], p[2], p[3])[a] for a in range(3)]
            w = to_blender([want[a] - mid[a] for a in range(3)])
            if sum(nn[a] * w[a] for a in range(3)) < 0:
                quad.reverse()
                uv.reverse()
            m.faces.append(quad)
            m.uvs.append(uv)
            m.mats.append(mat)
            m.smooth.append(smooth)


def den_burrow():
    """The whole earth shell, walked on and collided with: one skin from the funnel under the slab to the chamber, and a hump
    of earth over the terrain's hole (seen and stood on from the hill). Its texture's u is the depth: the material fades the
    daylight along it, so the mouth has no edge between lit and dark earth."""
    m = Mesh(random.Random(11))
    noise = Wobble(5)
    slab = Slab()
    stations = [3.8, 4.3, 4.9, 5.4, 6.0, 6.25, 6.5, 6.75, 7.05, 7.5, 8.0, 8.5, 9.0, 9.5, 10.0, 10.4, 10.75, 11.0, 11.2, 11.3]
    rings = []
    for i in range(FUNNEL + 1):
        s = i / FUNNEL
        ring = []
        for k in range(ARCH + 1):
            ring.append(funnel_skin(s, math.pi * k / ARCH, slab, noise))
        for k in range(1, FLOOR):              # trodden earth, coming up out of the shelf in an uneven line
            t = k / FLOOR
            q = [ring[ARCH][c] + (ring[0][c] - ring[ARCH][c]) * t for c in range(3)]
            q[0] -= 0.25 * math.sin(math.pi * t) * (1 - s)
            q[1] = -0.13 + 0.18 * ease(q[0] + noise.at([q[2], 0.0, q[0]]) * 0.25, 1.2, 2.7) + noise.at([q[0] * 1.5, 0.0, q[2] * 1.5]) * 0.028 * math.sin(math.pi * t)
            ring.append(q)
        rings.append(ring)
    for x in stations:
        z, half, high, floor = den_section(x)
        into = ease(x, NECK_X, NECK_X + 1.0)
        rough = 0.05 + 0.13 * into
        ring = []
        for k in range(ARCH + 1):
            p = arch_point(x, math.pi * k / ARCH, z, half, high, floor)
            up = min(1.0, (p[1] - floor) / 0.5)
            d = noise.at(p) * rough * up
            out = norm([0.0, (p[1] - floor) - high * 0.45, p[2] - z])
            # never into the space a body needs in the passage: only outward there
            d = d if into > 0.5 else abs(d) * 0.8 + bulge(p, floor)
            ring.append([p[0] + noise.at([p[2] * 1.3, p[1], p[0]]) * 0.05 * into * up, p[1] + out[1] * d, p[2] + out[2] * d])
        for k in range(1, FLOOR):
            t = k / FLOOR
            q = [x, 0.0, z - half + 2 * half * t]
            q[1] = floor + noise.at([q[0] * 1.5, 0.0, q[2] * 1.5]) * 0.028 * math.sin(math.pi * t)
            ring.append(q)
        rings.append(ring)
    middle = lambda p: (p[0], den_section(p[0])[2] * 0.45, den_section(p[0])[0])
    skin(m, rings, DEN_EARTH, middle, closed=True)
    # the back wall
    last = rings[-1]
    mid = [BACK_X + 0.12, 0.45 * den_section(BACK_X)[2], den_section(BACK_X)[0]]
    half_way = [[(p[a] + mid[a]) / 2 for a in range(3)] for p in last]
    skin(m, [last, half_way], DEN_EARTH, lambda p: (8.0, 1.0, CHAMBER_Z), closed=True, depth=12.8)   # still deep underground
    first, tip = len(m.verts) - len(last), len(m.verts)
    m.verts.append(to_blender(mid))
    for k in range(len(last)):
        tri = [first + k, first + (k + 1) % len(last), tip]
        nn = normal(*[m.verts[v] for v in tri])
        if nn[0] < 0:          # Blender's x is Unity's -x: the wall faces west
            tri.reverse()
        m.faces.append(tri)
        m.uvs.append([(8.0 - m.verts[v][1] / 1.6, m.verts[v][2] / 1.6) for v in tri])      # u: deep underground
        m.mats.append(DEN_EARTH)
        m.smooth.append(True)

    # the funnel's back on the north side, where a gap between slab and hill looks at it from above
    back = [[[p[0] + 0.03, p[1] + 0.02, p[2] + 0.03] for p in ring[2:12]] for ring in rings[:4]]
    skin(m, back, SPOIL, lambda p: (p[0] + 3.0, p[1] + 3.0, p[2] + 3.0))
    # the hump over the hole
    hump = []
    for x, half, high in ((2.35, 2.2, 1.95), (3.2, 1.75, 2.05), (4.0, 1.7, 2.15), (4.7, 1.7, 2.3), (5.4, 1.7, 2.42), (6.15, 1.65, 2.45)):   # it ends in the hill, short of the chamber
        row = []
        for k in range(15):
            p = arch_point(x, math.pi * k / 14, PASSAGE_Z, half, high, -0.4)
            d = noise.at(p) * 0.07
            row.append([p[0], p[1] + d, p[2] + d])
        hump.append(row)
    skin(m, hump, SPOIL, lambda p: (p[0], p[1] + 8.0, PASSAGE_Z + (p[2] - PASSAGE_Z) * 6))
    # stones of the hill showing in the walls
    rng = random.Random(23)
    for x, a, size in ((5.2, 2.95, 0.26), (6.9, 0.5, 0.4), (7.2, 2.75, 0.45), (8.4, 0.12, 0.42), (9.7, 2.9, 0.5), (10.6, 0.4, 0.42), (9.0, 1.9, 0.38)):
        z, half, high, floor = den_section(x)
        sunk = 0.75 if x < NECK_X else 0.45      # how much of it is behind the wall
        p = arch_point(x, a, z, half + size * sunk, high + size * sunk, floor)
        lump(m, p, (size * 1.2, size * 0.8, size), DEN_ROCK, rng, 1.2, 0.22)
    return m


def den_burrow_roots():
    """Torn roots of the fir through the roof, and rootlets."""
    rng = random.Random(41)
    m = Mesh(rng)
    for x, a, r0, drop in ((3.0, 1.2, 0.03, 0.16), (4.4, 1.9, 0.035, 0.14), (5.6, 1.35, 0.03, 0.18), (6.7, 1.7, 0.05, 0.4), (7.1, 1.0, 0.075, 0.6), (7.5, 2.0, 0.04, 0.75),
                           (7.9, 1.45, 0.06, 0.4), (8.4, 0.85, 0.05, 0.85), (8.7, 2.25, 0.085, 0.7), (9.3, 1.3, 0.04, 0.5), (9.8, 1.9, 0.06, 0.65), (10.3, 1.0, 0.05, 0.8)):
        z, half, high, floor = den_section(x)
        top = arch_point(x, a, z, half + 0.12, high + 0.15, floor)
        lean = (rng.uniform(-0.35, 0.35), rng.uniform(-0.35, 0.35))
        pts, rad = [], []
        for i in range(6):
            t = i / 5
            pts.append([top[0] + lean[0] * drop * t + rng.uniform(-0.05, 0.05) * min(1, i), top[1] - (drop + 0.15) * t, top[2] + lean[1] * drop * t + rng.uniform(-0.05, 0.05) * min(1, i)])
            rad.append(r0 * (1 - t) ** 0.7 + 0.004)
        path_tube(m, pts, rad, DEN_ROOT, sides=5)
    # two thick ones that cross the wall and go back into it
    for line in (((7.0, 0.75, 1.1), (7.8, 1.05, 1.28), (8.6, 0.8, 1.32), (9.4, 1.15, 1.2)), ((8.2, 1.5, -3.1), (9.1, 1.2, -3.2), (9.9, 1.35, -2.95), (10.5, 1.0, -2.4))):
        path_tube(m, [list(p) for p in line], [0.05, 0.085, 0.07, 0.03], DEN_ROOT, sides=6)
    return m


NEST = (9.75, -0.35)             # the nest's middle, by the back wall, off the line of sight from the mouth


def den_nest():
    """Flattened straw with a low worn rim, loose stalks round it, old bones."""
    rng = random.Random(57)
    m = Mesh(rng)
    rows = []
    turns = 22
    for r, h in ((0.03, 0.075), (0.3, 0.08), (0.55, 0.11), (0.74, 0.17), (0.9, 0.12), (1.06, -0.02)):
        row = []
        for k in range(turns):
            a = 2 * math.pi * k / turns
            q = r * (1 + (rng.uniform(-0.09, 0.09) if r > 0.1 else 0))
            row.append([NEST[0] + math.cos(a) * q * 0.95, 0.02 + h * rng.uniform(0.75, 1.2), NEST[1] + math.sin(a) * q * 1.1])
        rows.append(row)
    skin(m, rows, DEN_STRAW, lambda p: (p[0], p[1] + 5, p[2]), tile=0.9, closed=True)
    for _ in range(34):
        a, r = rng.uniform(0, 6.28), rng.uniform(0.65, 1.3)
        x, z = NEST[0] + math.cos(a) * r * 0.95, NEST[1] + math.sin(a) * r * 1.1
        d, n = a + rng.uniform(1.0, 2.2), rng.uniform(0.14, 0.32)
        y = 0.16 if r < 0.95 else 0.05
        if x + math.cos(d) * n > 10.9:
            continue
        path_tube(m, [[x, y, z], [x + math.cos(d) * n * 0.5, y + 0.035, z + math.sin(d) * n * 0.5], [x + math.cos(d) * n, y - 0.01, z + math.sin(d) * n]],
                  [0.007, 0.008, 0.003], DEN_STRAW, sides=3, tile=0.3)
    for a, b, r in (((8.3, 0.07, 0.35), (8.62, 0.06, 0.6), 0.018), ((8.75, 0.06, -0.75), (9.0, 0.06, -1.05), 0.014), ((9.9, 0.17, -0.5), (10.15, 0.15, -0.2), 0.016),
                    ((7.35, 0.06, -2.2), (7.6, 0.06, -2.35), 0.013)):
        long_bone(m, a, b, r, DEN_BONE)
    for i in range(3):     # part of a rib cage against the wall
        x = 9.1 + i * 0.13
        path_tube(m, [[x, 0.05, 0.55], [x + 0.02, 0.2, 0.62], [x + 0.03, 0.27, 0.78], [x + 0.02, 0.18, 0.93]], [0.012, 0.013, 0.011, 0.005], DEN_BONE, sides=4, tile=0.3)
    return m


def den_spoil(rng):
    """Earth scraped out of the hole: low trodden heaps at the mouth's sides."""
    m = Mesh(rng)
    for x, z, s in ((0.2, 1.75, 0.55), (-0.3, 2.35, 0.42), (0.35, -1.75, 0.5), (-0.4, -2.2, 0.4), (-1.0, 1.9, 0.3), (0.75, 1.2, 0.35), (0.9, -1.2, 0.3)):
        lump(m, (x, -0.05, z), (s * 1.3, s * 0.42, s), SPOIL, rng, 1.2, 0.3)
    return m


# ---------------------------------------------------------------------------------------- kill, pack, cairn

def long_bone(m, a, b, r, mat=BONE):
    """A leg bone: thick, knuckled ends."""
    d = [b[k] - a[k] for k in range(3)]
    at = lambda t: [a[k] + d[k] * t for k in range(3)]
    path_tube(m, [at(0), at(0.06), at(0.18), at(0.5), at(0.82), at(0.94), at(1)], [r * 0.7, r * 1.7, r, r * 0.85, r, r * 1.8, r * 0.7], mat, sides=6, tile=0.4)


def rib_cage(rng):
    """An old deer's back and ribs, half sunk: the pieces that say what the shelf is for."""
    m = Mesh(rng)
    for i in range(9):
        x = -0.55 + i * 0.13
        lump(m, (x, 0.1 + 0.03 * math.sin(i), 0.0), (0.045, 0.028, 0.027), BONE, rng, 0.3, 0.25)
        lump(m, (x, 0.15 + 0.03 * math.sin(i), 0.0), (0.014, 0.05, 0.009), BONE, rng, 0.3)
    for i in range(7):
        x = -0.5 + i * 0.13
        size = 0.3 * math.sin(0.6 + i * 0.32)
        for side in (-1, 1):
            if (i, side) in ((1, 1), (4, -1), (5, 1)):   # some are gone
                continue
            pts = []
            for k in range(6):
                a = k / 5 * 2.3
                pts.append([x + 0.05 * k / 5, 0.1 + size * 0.75 * math.sin(a) * (1 if side > 0 else 0.45), side * (0.03 + size * (1 - math.cos(a)) * 0.62)])
            path_tube(m, pts, [0.013, 0.014, 0.013, 0.012, 0.01, 0.006], BONE, sides=4, tile=0.3)
    return m


def scattered(rng):
    m = Mesh(rng)
    long_bone(m, (-0.3, 0.03, 0.1), (0.08, 0.04, 0.22), 0.018)
    long_bone(m, (0.15, 0.025, -0.2), (0.42, 0.03, 0.05), 0.015)
    long_bone(m, (-0.35, 0.02, -0.25), (-0.12, 0.05, -0.12), 0.016)
    lump(m, (0.3, 0.03, 0.3), (0.05, 0.035, 0.04), BONE, rng, 0.3)
    lump(m, (-0.05, 0.03, -0.35), (0.04, 0.03, 0.045), BONE, rng, 0.3)
    return m


def skull(rng):
    """A deer's skull lying on its jaw, one antler stub, and a loose jaw bone beside it."""
    m = Mesh(rng)
    lump(m, (0.0, 0.1, 0.0), (0.085, 0.075, 0.07), BONE, rng, 0.3)
    path_tube(m, [[0.04, 0.095, 0], [0.13, 0.08, 0], [0.22, 0.055, 0], [0.3, 0.035, 0]], [0.055, 0.05, 0.036, 0.018], BONE, sides=8, tile=0.3)
    for s in (-1, 1):
        path_tube(m, [[-0.02, 0.15, 0.04 * s], [-0.05, 0.22, 0.07 * s], [-0.1, 0.27 if s > 0 else 0.24, 0.1 * s]], [0.016, 0.014, 0.006], BONE, sides=5, tile=0.3)
        lump(m, (0.06, 0.11, 0.05 * s), (0.02, 0.018, 0.012), DARK, rng, 0.3)
    path_tube(m, [[-0.2, 0.02, -0.25], [-0.05, 0.025, -0.28], [0.1, 0.02, -0.24], [0.13, 0.07, -0.23]], [0.012, 0.018, 0.02, 0.01], BONE, sides=5, tile=0.3)
    return m


def hair(rng):
    """Pale tufts of the calf's coat caught along the trail: a few strands each, flat to the ground."""
    m = Mesh(rng)
    for i in range(16):
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(0.0, 0.07)
        x, z = math.cos(a) * r, math.sin(a) * r
        d = rng.uniform(0, 2 * math.pi)
        n = rng.uniform(0.05, 0.12)
        path_tube(m, [[x, 0.01, z], [x + math.cos(d) * n * 0.5, 0.035, z + math.sin(d) * n * 0.5], [x + math.cos(d) * n, 0.012, z + math.sin(d) * n]],
                  [0.004, 0.0045, 0.001], HAIR, sides=3, tile=0.2)
    return m


def pack(rng):
    """The farmhand's sack on two straps, dropped on its side with a coil of rope for the calf."""
    m = Mesh(rng)
    rows, cols = 7, 10
    base = len(m.verts)
    pts = []
    for r in range(rows):
        t = r / (rows - 1)
        w = (0.05, 0.16, 0.2, 0.21, 0.19, 0.13, 0.045)[r]
        for c in range(cols):
            a = 2 * math.pi * c / cols
            k = 1 + 0.08 * math.sin(a * 3 + r) + rng.uniform(-0.03, 0.03)
            p = [-0.27 + 0.56 * t, max(0.0, 0.15 + math.sin(a) * w * 0.8 * k), math.cos(a) * w * k]
            pts.append(p)
            m.verts.append(to_blender(p))
    mid = to_blender((0, 0.14, 0))
    for r in range(rows - 1):
        for c in range(cols):
            d = (c + 1) % cols
            quad = [r * cols + c, r * cols + d, (r + 1) * cols + d, (r + 1) * cols + c]
            p = [m.verts[base + i] for i in quad]
            nn = normal(p[0], p[1], p[2])
            uv = [(r / 6 * 0.8, c / cols), (r / 6 * 0.8, (c + 1) / cols), ((r + 1) / 6 * 0.8, (c + 1) / cols), ((r + 1) / 6 * 0.8, c / cols)]
            if sum(nn[k] * (sum(q[k] for q in p) / 4 - mid[k]) for k in range(3)) < 0:
                quad.reverse()
                uv.reverse()
            m.faces.append([base + i for i in quad])
            m.uvs.append(uv)
            m.mats.append(CLOTH)
            m.smooth.append(True)
    path_tube(m, [[0.27, 0.15, 0.0], [0.32, 0.17, 0.02], [0.35, 0.12, 0.05]], [0.045, 0.07, 0.05], CLOTH, sides=7, tile=0.5)
    path_tube(m, [[0.255, 0.15, 0.05], [0.26, 0.2, 0.0], [0.255, 0.15, -0.05], [0.25, 0.1, 0.0], [0.255, 0.15, 0.05]], [0.009] * 5, STRAP, sides=5, tile=0.3)
    # Two shoulder straps lying on the sack from end to end, their slack fallen to the ground beside it.
    widths = ((-0.24, 0.1), (-0.17, 0.17), (-0.05, 0.205), (0.06, 0.21), (0.15, 0.185), (0.22, 0.13))
    for ang, slack in ((1.15, 0.16), (1.95, -0.15)):
        line = [[x, 0.15 + math.sin(ang) * (w * 0.8 + 0.012), math.cos(ang) * (w + 0.012)] for x, w in widths]
        path_tube(m, line, [0.013] * len(line), STRAP, sides=4, tile=0.3)
        side = 1 if slack > 0 else -1
        path_tube(m, [line[0], [-0.33, 0.1, line[0][2] + slack * 0.5], [-0.4, 0.015, line[0][2] + slack], [-0.3, 0.012, side * 0.3], [-0.16, 0.012, side * 0.29]],
                  [0.013, 0.012, 0.012, 0.012, 0.01], STRAP, sides=4, tile=0.3)
    for i in range(3):
        m.ring((-0.42, 0.02 + i * 0.022, 0.28), 0.13 - i * 0.008, 0.012, _LIB["ROPE"], segs=10, sides=4)
    return m


def cairn(rng):
    m = Mesh(rng)
    y = 0.0
    for i, (n, ring, s) in enumerate(((7, 0.42, 0.3), (6, 0.32, 0.26), (5, 0.21, 0.23), (3, 0.11, 0.2), (1, 0.0, 0.2))):
        for k in range(n):
            a = 2 * math.pi * (k + 0.5 * (i % 2)) / n
            z = s * rng.uniform(0.85, 1.15)
            lump(m, (math.cos(a) * ring, y + z * 0.32, math.sin(a) * ring), (z * 0.75, z * 0.38, z * 0.58), STONE, rng, 0.9, 0.24)
        y += s * 0.62
    return m


# -------------------------------------------------------------------------------------------------- layout

def layout():
    def mesh(name, bake="ignore", collider="none"):
        return {"name": name, "bake": bake, "collider": collider}

    def prop(prefab, at, euler=(0, 0, 0), scale=1.0, collider="keep", bake="notWalkable", centred=False):
        return {"prefab": prefab, "at": list(at), "euler": list(euler), "scale": scale, "collider": collider, "bake": bake, "centred": centred}

    pieces = [
        {"name": "Den", "x": DEN[0], "z": DEN[2], "yaw": 0.0, "seat": "level", "y": DEN[1],
         "meshes": [mesh("DenRoots"), mesh("DenBurrow", "notWalkable", "mesh"), mesh("DenBurrowRoots"), mesh("DenNest"), mesh("DenSpoil")],
         "props": [prop(SLAB[0], SLAB[1], SLAB[2], SLAB[3], collider="mesh", centred=True)]
         + [prop(n, c, e, s, collider="mesh", centred=True) for n, c, e, s in BOULDERS + JAMBS]
         + [prop(FIR[0], FIR[1], FIR[2], FIR[3], bake="ignore")]},
        {"name": "OldBeech", "x": 73.0, "z": -134.0, "yaw": 200.0, "seat": "ground", "y": -0.12, "props": [prop("Wood_Beech_XL_02", (0, 0, 0), scale=1.05)]},
        {"name": "Pack", "x": 56.5, "z": -126.3, "yaw": 35.0, "seat": "ground", "y": 0.0, "meshes": [mesh("Pack")]},
        # dragged into the burrow, along its south wall, out of sight from the mouth
        {"name": "Body", "x": DEN[0] + 8.35, "z": DEN[2] - 2.15, "yaw": 105.0, "seat": "level", "y": DEN[1] + 0.01, "meshes": [mesh("Body")]},
        {"name": "Bones_A", "x": 82.2, "z": -132.6, "yaw": 25.0, "seat": "slope", "y": -0.04, "meshes": [mesh("RibCage")]},
        {"name": "Bones_B", "x": 80.6, "z": -128.6, "yaw": 100.0, "seat": "slope", "y": 0.0, "meshes": [mesh("LongBones")]},
        {"name": "Bones_C", "x": 83.9, "z": -126.2, "yaw": 215.0, "seat": "slope", "y": 0.0, "meshes": [mesh("Skull")]},
        {"name": "Bones_D", "x": 84.2, "z": -132.9, "yaw": 310.0, "seat": "slope", "y": 0.0, "meshes": [mesh("LongBones")]},
        # on the den's shelf, out of the left boulder's noon shadow, broadside to the trail, between the two wolves; no collider
        {"name": "Calf", "x": 83.25, "z": -128.35, "yaw": -15.0, "seat": "slope", "y": -0.01, "meshes": [mesh("Calf")]},
        {"name": "Cairn", "x": 103.0, "z": -138.0, "yaw": 0.0, "seat": "ground", "y": -0.08, "meshes": [mesh("Cairn", "notWalkable", "box")]},
    ]
    for i, (x, z) in enumerate(((43.4, -125.6), (47.2, -125.6), (53.6, -126.5), (61.0, -128.4), (69.8, -130.4), (77.4, -128.9))):
        pieces.append({"name": "Hair_%d" % i, "x": x, "z": z, "yaw": 57.0 * i, "seat": "slope", "y": 0.0, "meshes": [mesh("HairTuft")]})
    return pieces


def own_materials():
    out = []
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = tint
            bsdf.inputs["Roughness"].default_value = 0.9
        out.append(m)
    return out


def main():
    out = os.path.dirname(_HERE)
    rng = random.Random(SEED)
    meshes = {"DenRoots": den_roots(rng), "DenBurrow": den_burrow(), "DenBurrowRoots": den_burrow_roots(), "DenNest": den_nest(), "DenSpoil": den_spoil(rng), "RibCage": rib_cage(rng), "LongBones": scattered(rng),
              "Skull": skull(rng), "HairTuft": hair(rng), "Pack": pack(rng), "Cairn": cairn(rng),
              "UnderStraw": straw(random.Random(3)), "UnderLeafLitter": patch(random.Random(4), 2.1, 0.05, LEAVES), "UnderMoss": patch(random.Random(5), 1.1, 0.06, MOSS)}
    pieces = layout()

    name = "WolfMeadow"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    for part in meshes:   # checked before anything is deleted
        clash = bpy.data.objects.get(part)
        if clash and clash not in kept:
            raise RuntimeError("An object called '%s' already exists in this Blender session; rename it first" % part)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    mats = materials() + own_materials()
    objects = [m.to_object(part, mats, col) for part, m in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: m.triangles() for part, m in meshes.items()}
    triangles["Body"] = 5200   # its own model (build_meadow_body.py TARGET)
    triangles["Calf"] = 2900   # the same (build_meadow_calf.py TARGET)
    parts = {"version": 1, "model": name + ".fbx", "body": "MeadowBody.fbx", "calf": "MeadowCalf.fbx", "triangles": triangles,
             "boxes": {"Cairn": {"centre": [0.0, 0.4, 0.0], "size": [1.1, 0.9, 1.1]}}, "pieces": pieces}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"triangles": triangles, "pieces": len(pieces)}


if __name__ == "__main__":
    result = main()
    print("wolf meadow:", result)
