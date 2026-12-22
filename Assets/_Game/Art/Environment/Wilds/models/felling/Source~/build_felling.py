"""
The Felling and the Black Firs' own models (spec-area-1-design-felling-black-firs; look and brief:
Art/Environment/Wilds/BLACK_FIRS_CONCEPTS.md): a fresh stump, a felled log, a brush pile, a root plate torn up by a
storm, the marks put on standing firs (the woodcutters' blaze, a half-cut notch with its axe, claw marks) and the
needle patch of the firs' floor.

Run headless:   blender -b -P build_felling.py
Writes ../Felling.fbx (one object per mesh and detail level, <Name>_LOD<n>) and Felling.blend beside this script.
This script is the only source of the sizes. WoodModelBuilder (Tools/World/Build Area 1 Wood Models) makes the terrain
tree and undergrowth prefabs from the FBX; they lie or stand on y 0, which the terrain puts on the ground.

Frame (Unity's, converted per vertex by the library): y up. The marks are laid on the real bark of Wood_Fir_L_01
at scale 1 (its pack model is read, never written).
"""
import math
import os
import random
import runpy

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

_HERE = os.path.dirname(os.path.abspath(__file__))
_ENV = os.environ.get("FELLING_ENV") or os.path.abspath(os.path.join(_HERE, "..", "..", "..", ".."))   # Art/Environment
_LIB = runpy.run_path(os.path.join(_ENV, "Wilds", "models", "wolf meadow", "Source~", "build_wolf_meadow.py"), run_name="meadow_lib")
Mesh, materials, export, to_blender, normal, path_tube, lump, card, patch = (_LIB[n] for n in (
    "Mesh", "materials", "export", "to_blender", "normal", "path_tube", "lump", "card", "patch"))
norm = _LIB["norm"]
_N = len(_LIB["_LIB"]["MATERIALS"])
BARK, CUT, NEEDLES, SOIL, ROOT, FLOOR, IRON = range(_N, _N + 7)
OWN = (("Fl_Bark", (0.30, 0.26, 0.22, 1)), ("Fl_Cut", (0.66, 0.56, 0.42, 1)), ("Fl_Needles", (0.22, 0.20, 0.12, 1)), ("Fl_Soil", (0.20, 0.15, 0.11, 1)),
       ("Fl_Root", (0.16, 0.11, 0.08, 1)), ("Fl_Floor", (0.26, 0.18, 0.11, 1)), ("Fl_Iron", (0.3, 0.3, 0.3, 1)))
SEED = 7307
_FIR = os.path.join(_ENV, "..", "..", "..", "Hivemind", "CastleOfEternalMists", "HDRP(Default)", "Art", "Scanned_Foliage", "SilverFir", "SM_SilverFir_L_01.fbx")
RINGS = (0.25, 0.25, 0.235)                       # middle and radius of the trunk's end in T_Wilds_CutWood_D
SPLIT = (0.52, 0.98, 0.02, 0.98)                  # split wood, grain along v
ROUGH = (0.02, 0.48, 0.52, 0.98)                  # rough, across the grain
# Branches of the pack's fir atlas: the foot and the tip of each, and half its width, in the atlas.
SPRAYS = (((0.05, 0.585), (0.42, 0.93), 0.17), ((0.705, 0.555), (0.18, 0.375), 0.17), ((0.42, 0.065), (0.87, 0.30), 0.15), ((0.88, 0.525), (0.62, 0.95), 0.15))


# ------------------------------------------------------------------------------------------------- helpers

def face(m, pts, uv, mat, out, smooth=False):
    """One polygon whose front looks along `out` (y up)."""
    p = [to_blender(q) for q in pts]
    n = normal(p[0], p[1], p[2])
    o = to_blender(out)
    idx = list(range(len(pts)))
    if sum(n[k] * o[k] for k in range(3)) < 0:
        idx.reverse()
    base = len(m.verts)
    m.verts.extend(p)
    m.faces.append([base + i for i in idx])
    m.uvs.append([uv[i] for i in idx])
    m.mats.append(mat)
    m.smooth.append(smooth)


def disc(m, ring, out, mat=CUT):
    """The sawn end of a trunk: a fan with the rings of the texture round its middle."""
    n = len(ring)
    mid = [sum(p[k] for p in ring) / n for k in range(3)]
    uv = [(RINGS[0] + RINGS[2] * math.cos(2 * math.pi * i / n), RINGS[1] + RINGS[2] * math.sin(2 * math.pi * i / n)) for i in range(n)]
    for i in range(n):
        j = (i + 1) % n
        face(m, [mid, ring[i], ring[j]], [RINGS[:2], uv[i], uv[j]], mat, out)


def tube(m, rings, mat, tile=1.1, around=2):
    """A skin over rings of points (each a closed loop of the same length). `around`: times the bark repeats round it."""
    n = len(rings[0])
    base = len(m.verts)
    for r in rings:
        m.verts.extend(to_blender(p) for p in r)
    mids = [[sum(p[k] for p in r) / n for k in range(3)] for r in rings]
    run = [0.0]
    for a, b in zip(mids, mids[1:]):
        run.append(run[-1] + math.dist(a, b))
    for i in range(len(rings) - 1):
        mid = to_blender([(mids[i][k] + mids[i + 1][k]) / 2 for k in range(3)])
        for s in range(n):
            t = (s + 1) % n
            quad = [base + i * n + s, base + i * n + t, base + (i + 1) * n + t, base + (i + 1) * n + s]
            u0, u1 = s / n * around, (s + 1) / n * around
            uv = [(u0, run[i] / tile), (u1, run[i] / tile), (u1, run[i + 1] / tile), (u0, run[i + 1] / tile)]
            p = [m.verts[q] for q in quad]
            nn = normal(p[0], p[1], p[2])
            if sum(nn[k] * (sum(q[k] for q in p) / 4 - mid[k]) for k in range(3)) < 0:
                quad.reverse()
                uv.reverse()
            m.faces.append(quad)
            m.uvs.append(uv)
            m.mats.append(mat)
            m.smooth.append(True)


def spray(m, foot, along, across, length, which, mat=NEEDLES, droop=0.0):
    """A cut branch: one bent card along `along`, its width along `across`."""
    (u0, v0), (u1, v1), half = SPRAYS[which % len(SPRAYS)]
    du, dv = u1 - u0, v1 - v0
    size = math.hypot(du, dv)
    nu, nv = -dv / size * half, du / size * half
    width = length * half / size
    for k in range(2):
        pts, uv = [], []
        for t, s in ((k / 2, -1), (k / 2, 1), ((k + 1) / 2, 1), ((k + 1) / 2, -1)):
            pts.append([foot[i] + along[i] * length * t + across[i] * width * s - (droop * length * t * t if i == 1 else 0) for i in range(3)])
            uv.append((min(0.89, max(0.004, u0 + du * t + nu * s)), min(0.996, max(0.004, v0 + dv * t + nv * s))))   # the atlas has bark from u 0.9 on
        face(m, pts, uv, mat, [0, 1, 0], True)


# ------------------------------------------------------------------------------------------------- the pieces

def stump(rng, lod):
    """A fresh stump, 0.62 m high: flared roots, the saw cut and the torn hinge across it."""
    m = Mesh(rng)
    sides = (14, 8)[lod]
    lobes = [rng.uniform(0, 2 * math.pi) for _ in range(5)]
    tilt = 0.03

    def ring(y, r, flare):
        out = []
        for i in range(sides):
            a = 2 * math.pi * i / sides
            lobe = max(math.exp(-(((a - l + math.pi) % (2 * math.pi) - math.pi) / 0.33) ** 2) for l in lobes)
            q = r * (1 + 0.03 * math.sin(3 * a + 1)) + flare * lobe
            out.append([math.cos(a) * q, y + tilt * math.cos(a) * (y > 0.4), math.sin(a) * q])
        return out
    levels = ((-0.22, 0.45, 0.34), (0.0, 0.41, 0.22), (0.14, 0.365, 0.08), (0.36, 0.335, 0.02), (0.6, 0.325, 0.0)) if lod == 0 else ((-0.22, 0.45, 0.3), (0.12, 0.37, 0.1), (0.6, 0.325, 0.0))
    rings = [ring(*l) for l in levels]
    tube(m, rings, BARK, around=2)
    top = rings[-1]
    if lod:
        disc(m, top, [0, 1, 0])
        return m
    disc(m, top, [0, 1, 0])
    # One low torn ridge, thick at its foot: loose spikes read as an iron comb from a few metres off.
    y, foot, n = 0.6 + tilt * 0.3, 0.028, 13
    crest = [[0.1 + rng.uniform(-0.012, 0.012), y + rng.uniform(0.012, 0.03) + (rng.uniform(0.02, 0.045) if i % 3 == 1 else 0), -0.28 + 0.56 * i / (n - 1)] for i in range(n)]
    crest[0][1] = crest[-1][1] = y - 0.005
    for i in range(n - 1):
        a, c = crest[i], crest[i + 1]
        u = SPLIT[0] + (SPLIT[1] - SPLIT[0] - 0.04) * i / (n - 1)
        for side in (-1, 1):
            face(m, [[0.1 + side * foot, y - 0.02, a[2]], [0.1 + side * foot, y - 0.02, c[2]], c, a],
                 [(u, 0.1), (u + 0.04, 0.1), (u + 0.04, 0.12 + c[1] - y), (u, 0.12 + a[1] - y)], CUT, [side, 0.5, 0])
    for i in range(7):   # chips round it
        a, d = rng.uniform(0, 6.28), rng.uniform(0.55, 1.0)
        c, t = [math.cos(a) * d, 0.02, math.sin(a) * d], rng.uniform(0, 3.14)
        l, w = rng.uniform(0.05, 0.1), rng.uniform(0.02, 0.04)
        ax, az = (math.cos(t), math.sin(t)), (-math.sin(t), math.cos(t))
        face(m, [[c[0] + ax[0] * l * s + az[0] * w * q, c[1] + 0.012 * s, c[2] + ax[1] * l * s + az[1] * w * q] for s, q in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
             [(0.55, 0.1), (0.62, 0.1), (0.62, 0.2), (0.55, 0.2)], CUT, [0, 1, 0])
    return m


def log(rng, lod):
    """A felled trunk of 5.6 m, its branches cut close, the butt with the notch's slant, lying along x and pressed into the soil."""
    m = Mesh(rng)
    sides, n = ((10, 7), (6, 3))[lod]
    length = 5.6

    def middle(t):
        return [(t - 0.5) * length, 0.255 - 0.09 * t + 0.02 * math.sin(t * 5), 0.05 * math.sin(t * 3.4)]
    rings = []
    for i in range(n):
        t = i / (n - 1)
        r, c = 0.335 - 0.12 * t, middle(t)
        slant = 0.1 if i == 0 else 0.0
        rings.append([[c[0] + slant * math.sin(2 * math.pi * s / sides), c[1] + r * math.sin(2 * math.pi * s / sides) * (1 + 0.03 * math.sin(s * 2 + i)),
                       c[2] + r * math.cos(2 * math.pi * s / sides)] for s in range(sides)])
    tube(m, rings, BARK, around=2)
    disc(m, rings[0], [-1, 0, 0])
    disc(m, rings[-1], [1, 0, 0])
    if lod:
        return m
    for i in range(13):   # branch stubs, pale where they were cut
        t, a = 0.16 + 0.8 * i / 13 + rng.uniform(-0.02, 0.02), rng.uniform(0.0, math.pi)
        c, r = middle(t), 0.335 - 0.12 * t
        d = norm([0.35, math.sin(a), math.cos(a)])
        foot = [c[k] + d[k] * r * 0.85 for k in range(3)]
        l, w = rng.uniform(0.07, 0.2), rng.uniform(0.018, 0.034)
        side = norm([-d[1], d[0], 0.0])
        up = [d[1] * side[2] - d[2] * side[1], d[2] * side[0] - d[0] * side[2], d[0] * side[1] - d[1] * side[0]]
        loops = [[[foot[k] + d[k] * l * e + (side[k] * math.cos(q * 2.094) + up[k] * math.sin(q * 2.094)) * w for k in range(3)] for q in range(3)] for e in (0, 1)]
        tube(m, loops, BARK, around=1)
        face(m, loops[1], [(0.6, 0.6), (0.65, 0.6), (0.62, 0.65)], CUT, d)
    return m


def brush(rng, lod):
    """A pile of cut fir branches, 3 m by 2.4 m, 1.2 m high: butts to one side, needles browning, sticks through it."""
    m = Mesh(rng)
    # A dark heart, so the pile is not seen through.
    lump(m, [0, 0.12, 0], [0.95, 0.5, 0.72], ROOT, random.Random(3), tile=0.5, rough=0.3)
    count = (78, 24)[lod]
    for i in range(count):
        layer = i / count
        a = i * 2.4 + rng.uniform(-0.4, 0.4)
        top = layer > 0.62
        r = rng.uniform(0.0, 0.5) if top else rng.uniform(0.35, 0.95)
        mid = [math.cos(a) * r * 1.15, (0.62 + 0.42 * (layer - 0.62) / 0.38) * (1 - r * 0.5) if top else 0.1 + 0.62 * layer / 0.62 * (1.15 - r * 0.6), math.sin(a) * r * 0.9]
        # The flanks follow the pile's slope, the top lies any way it was thrown.
        yaw = rng.uniform(0, 2 * math.pi) if top else a + rng.choice((-1.0, 1.0)) * rng.uniform(0.2, 1.7)
        pitch = rng.uniform(-0.18, 0.3) if top else rng.uniform(-0.55, 0.05) * math.cos(yaw - a)
        d = norm([math.cos(yaw) * math.cos(pitch), math.sin(pitch), math.sin(yaw) * math.cos(pitch)])
        flat = [-math.sin(yaw), 0, math.cos(yaw)]
        roll = rng.uniform(-0.5, 0.5) if top else -0.75 * (1 if flat[0] * math.cos(a) + flat[2] * math.sin(a) > 0 else -1) + rng.uniform(-0.3, 0.3)
        across = norm([flat[0] * math.cos(roll), math.sin(roll), flat[2] * math.cos(roll)])
        length = rng.uniform(0.95, 1.5) * (1.0, 1.3)[lod]
        spray(m, [mid[k] - d[k] * length * 0.5 for k in range(3)], d, across, length, rng.randrange(4), droop=rng.uniform(0.05, 0.2))
    for i in range((15, 5)[lod]):
        yaw = rng.uniform(0, 2 * math.pi)
        l = rng.uniform(0.9, 1.7)
        y0 = rng.uniform(0.15, 0.75)
        a = [math.cos(yaw) * -l * 0.5 + rng.uniform(-0.3, 0.3), y0, math.sin(yaw) * -l * 0.5 + rng.uniform(-0.3, 0.3)]
        b = [a[0] + math.cos(yaw) * l, max(0.05, y0 + rng.uniform(-0.35, 0.4)), a[2] + math.sin(yaw) * l]
        w = rng.uniform(0.018, 0.034)
        path_tube(m, [a, [(a[k] + b[k]) / 2 + (0.05 if k == 1 else 0) for k in range(3)], b], [w, w * 0.8, w * 0.3], BARK, sides=(4, 3)[lod])
        if lod == 0:
            d = norm([a[k] - b[k] for k in range(3)])
            q = [[a[k] + d[k] * 0.004 + (0.9 * w * math.cos(s * 2.094) if k == 1 else (w * 0.9 * math.sin(s * 2.094) * (-math.sin(yaw) if k == 0 else math.cos(yaw)))) for k in range(3)] for s in range(3)]
            face(m, q, [(0.6, 0.6), (0.66, 0.6), (0.63, 0.66)], CUT, d)
    return m


def root_plate(rng, lod):
    """A fir thrown by a storm: its plate of roots and earth on edge (2.5 m high), 3.4 m of trunk lying behind it, the pit in front."""
    m = Mesh(rng)
    sides, rings_n = ((26, 5), (12, 2))[lod]
    lean = 0.16
    bump = random.Random(11)
    torn = [bump.uniform(-0.16, 0.14) for _ in range(26)]

    def rim(a):   # torn, not round: longer where a big root held the soil
        k = a / (2 * math.pi) * 26 % 26
        i = int(k)
        return 1.2 + 0.16 * math.sin(3 * a + 0.6) + 0.1 * math.sin(5 * a + 2.0) + (torn[i % 26] * (1 - k + i) + torn[(i + 1) % 26] * (k - i)) * (1.0 if lod == 0 else 0.5)

    def at(x, a, r):   # the plate stands across x, leaning back over the trunk; its foot is in the ground
        y = 1.0 + math.sin(a) * r
        return [x + lean * y, y, math.cos(a) * r * 1.08]
    front, back = [], []
    for k in range(rings_n + 1):
        f = 1 - k / (rings_n + 0.6)
        thick = math.sqrt(max(0.0, 1 - f * f))
        rough = (0.0 if k == 0 else 0.09)
        front.append([at(-0.04 - 0.42 * thick + bump.uniform(-rough, rough), 2 * math.pi * s / sides, rim(2 * math.pi * s / sides) * (f + bump.uniform(-0.04, 0.04) * (k > 0))) for s in range(sides)])
        back.append([at(0.06 + 0.34 * thick + bump.uniform(-rough, rough) * 0.6, 2 * math.pi * s / sides, rim(2 * math.pi * s / sides) * f) for s in range(sides)])

    def skin(a, b, out, mat):
        for s in range(sides):
            t = (s + 1) % sides
            q = [a[s], a[t], b[t], b[s]]
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):   # broken faces, flat: torn soil, not a shield
                face(m, tri, [(p[2] / 1.1, p[1] / 1.1) for p in tri], mat, out)
    for k in range(rings_n):
        skin(front[k], front[k + 1], [-1, 0, 0], SOIL)
        skin(back[k], back[k + 1], [1, 0, 0], SOIL)
    for loop, out in ((front[-1], [-1, 0, 0]), (back[-1], [1, 0, 0])):
        mid = [sum(p[k] for p in loop) / sides + (out[0] * 0.04 if k == 0 else 0) for k in range(3)]
        for s in range(sides):
            q = [mid, loop[s], loop[(s + 1) % sides]]
            face(m, q, [(p[2] / 1.1, p[1] / 1.1) for p in q], SOIL, out)
    for s in range(sides):   # the rim
        t = (s + 1) % sides
        a = 2 * math.pi * (s + 0.5) / sides
        q = [front[0][s], front[0][t], back[0][t], back[0][s]]
        face(m, q, [(s * 0.25, 0), (s * 0.25 + 0.25, 0), (s * 0.25 + 0.25, 0.1), (s * 0.25, 0.1)], SOIL, [0, math.sin(a), math.cos(a)])
    count = (30, 11)[lod]
    for i in range(count):   # roots over the plate's face, bent and torn off past its rim
        a = 2 * math.pi * i / count + rng.uniform(-0.1, 0.1)
        big = i % 3 == 0
        reach = rim(a) + (rng.uniform(0.2, 0.6) if big else rng.uniform(0.05, 0.4))
        w = rng.uniform(0.075, 0.12) if big else rng.uniform(0.025, 0.05)
        turn, pts = rng.uniform(-0.55, 0.55), []
        for f in (0.08, 0.35, 0.62, 0.84, 1.0):
            r = reach * f
            q = min(1.0, r / rim(a))
            depth = -0.06 - 0.42 * math.sqrt(max(0.0, 1 - q * q)) - w * 0.4 - 0.1 * max(0.0, f - 0.8) / 0.2 * rng.uniform(-1.0, 1.6)
            p = at(depth, a + turn * f * f + 0.08 * math.sin(i + f * 9), r)
            p[1] = max(p[1], -0.1)
            pts.append(p)
        path_tube(m, pts, [w, w * 0.95, w * 0.7, w * 0.42, 0.008], ROOT, sides=(5, 3)[lod], tile=0.5)
        if big and lod == 0:   # a side root off each big one
            p, q = pts[2], pts[3]
            d = rng.choice((-1, 1)) * rng.uniform(0.18, 0.34)
            end = [q[0] - 0.12, max(-0.05, q[1] + (q[2] - p[2]) * d * 1.6 + 0.05), q[2] - (q[1] - p[1]) * d * 1.6]
            path_tube(m, [p, [(p[k] + end[k]) / 2 for k in range(3)], end], [w * 0.5, w * 0.35, 0.006], ROOT, sides=4, tile=0.5)
    # The trunk behind, sinking onto the ground, snapped off at its end.
    n, ts = ((9, 5), (6, 3))[lod]
    rings = []
    for i in range(ts):
        t = i / (ts - 1)
        r = 0.36 - 0.1 * t
        rings.append([[0.3 + 3.4 * t, 1.0 - 0.74 * t + r * math.sin(2 * math.pi * s / n), 0.06 * t + r * math.cos(2 * math.pi * s / n)] for s in range(n)])
    tube(m, rings, BARK, around=2)
    end = rings[-1]
    mid = [end[0][0] + 0.05, 0.26, 0.06]
    for s in range(n):   # a torn end, not a cut one
        a, b = end[s], end[(s + 1) % n]
        tip = [mid[0] + rng.uniform(0.05, 0.32), (a[1] + b[1] + mid[1]) / 3, (a[2] + b[2] + mid[2]) / 3]
        for p, q in ((a, b), (b, mid), (mid, a)):
            c = [(p[k] + q[k]) / 2 - mid[k] for k in range(3)]
            face(m, [p, q, tip], [(0.56, 0.1), (0.7, 0.1), (0.63, 0.5)], ROOT, [0.4, c[1], c[2]])
    if lod == 0:   # clods fallen in front, at the pit's edge
        for i in range(7):
            s = rng.uniform(0.09, 0.24)
            lump(m, [-0.75 - rng.uniform(0, 0.55), 0.03, rng.uniform(-1.1, 1.1)], [s * 1.2, s * 0.6, s], SOIL, rng, rough=0.25)
    return m


_trunk = None


def radius(y, a):
    """How far the fir's bark is from its pivot at height y, looking in along angle a (its own detail level 0)."""
    global _trunk
    if _trunk is None:
        before = set(bpy.data.objects)
        path = os.environ.get("FELLING_FIR") or _FIR
        bpy.ops.import_scene.fbx(filepath=path)
        new = set(bpy.data.objects) - before
        o = next(o for o in new if o.name.startswith("SM_SilverFir_L_01_LOD0"))
        verts = [o.matrix_world @ v.co for v in o.data.vertices]
        faces = [p.vertices[:] for p in o.data.polygons if "Bark" in o.data.materials[p.material_index].name and all(math.hypot(verts[i].x, verts[i].y) < 1.2 for i in p.vertices)]
        _trunk = BVHTree.FromPolygons(verts, faces)
        for x in new:
            bpy.data.objects.remove(x, do_unlink=True)
    for start in (0.62, 0.9):   # from close by, so a branch or a root further out is not taken for the trunk
        foot = Vector(to_blender([math.cos(a) * start, y, math.sin(a) * start]))
        hit = _trunk.ray_cast(foot, Vector(to_blender([-math.cos(a), 0, -math.sin(a)])), start)
        if hit[0] is not None:
            return math.hypot(hit[0].x, hit[0].y)
    raise RuntimeError("no bark at height %.2f, angle %.2f" % (y, a))


def shell(m, y0, y1, a0, a1, mat, rect, out=0.012, rows=4, cols=5, ragged=0.0, rng=None):
    """A patch wrapped on the fir's trunk, `out` metres off it, pointed at both ends when ragged."""
    def p(i, j):
        t, s = i / rows, j / cols
        y = y0 + (y1 - y0) * t
        half = (a1 - a0) / 2 * (1 - ragged * abs(2 * t - 1) ** 3)
        a = (a0 + a1) / 2 + half * (2 * s - 1)
        lift = out if 0 < i < rows and 0 < j < cols else -0.01   # the rim sinks into the bark
        r = radius(y, a) + lift
        return [math.cos(a) * r, y, math.sin(a) * r], (rect[0] + (rect[1] - rect[0]) * s, rect[2] + (rect[3] - rect[2]) * t)
    for i in range(rows):
        for j in range(cols):
            q = [p(i, j), p(i, j + 1), p(i + 1, j + 1), p(i + 1, j)]
            a = (a0 + a1) / 2
            face(m, [e[0] for e in q], [e[1] for e in q], mat, [math.cos(a), 0.05, math.sin(a)], True)


def blaze(rng, lod):
    """The woodcutters' mark: the bark sliced off to pale wood on two sides, at breast height."""
    m = Mesh(rng)
    for a, y in ((0.2, 1.22), (0.2 + math.pi, 1.3)):
        shell(m, y, y + 0.42, a - 0.85, a + 0.85, CUT, (0.55, 0.8, 0.1, 0.6), out=0.016, rows=(5, 2)[lod], cols=(6, 3)[lod], ragged=0.55)
    return m


def notch(rng, lod):
    """A felling notch cut a third through the trunk at knee height, chips under it, and the axe left standing in it."""
    m = Mesh(rng)
    half, y0, y1 = 1.05, 0.5, 0.82
    n = (8, 4)[lod]
    ym = 0.57
    for i in range(n):
        a0, a1 = -half + 2 * half * i / n, -half + 2 * half * (i + 1) / n
        def edge(a, y, out=0.012):
            r = radius(y, a) + out
            return [math.cos(a) * r, y, math.sin(a) * r]
        k0, k1 = math.cos(a0 / half * math.pi / 2), math.cos(a1 / half * math.pi / 2)
        lo0, lo1, hi0, hi1 = edge(a0, ym - (ym - y0) * k0), edge(a1, ym - (ym - y0) * k1), edge(a0, ym + (y1 - ym) * k0), edge(a1, ym + (y1 - ym) * k1)
        # Pale lips proud of the bark: the pack's trunk is whole, so the cut reads as a bright wedge painted on a shallow step.
        d0, d1 = edge(a0, ym, 0.004), edge(a1, ym, 0.004)
        u0, u1 = 0.03 + 0.42 * i / n, 0.03 + 0.42 * (i + 1) / n
        out = [math.cos((a0 + a1) / 2), 0, math.sin((a0 + a1) / 2)]
        face(m, [lo0, lo1, d1, d0], [(u0, 0.54), (u1, 0.54), (u1, 0.7), (u0, 0.7)], CUT, [out[0], 0.5, out[2]])
        face(m, [d0, d1, hi1, hi0], [(u0, 0.72), (u1, 0.72), (u1, 0.95), (u0, 0.95)], CUT, [out[0], -0.3, out[2]])
    if lod:
        return m
    for i in range(22):
        a, d = rng.uniform(-1.5, 1.5), rng.uniform(0.4, 1.15)
        c, t = [math.cos(a) * d, 0.025, math.sin(a) * d], rng.uniform(0, 3.14)
        l, w = rng.uniform(0.05, 0.12), rng.uniform(0.02, 0.05)
        ax, az = (math.cos(t), math.sin(t)), (-math.sin(t), math.cos(t))
        face(m, [[c[0] + ax[0] * l * s + az[0] * w * q, c[1] + 0.015 * s, c[2] + ax[1] * l * s + az[1] * w * q] for s, q in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
             [(0.55, 0.1), (0.62, 0.1), (0.62, 0.2), (0.55, 0.2)], CUT, [0, 1, 0])
    # The axe: its blade in the notch, the haft hanging out and down.
    r = radius(0.6, 0.0)
    head, tail = [r + 0.06, 0.62, 0.03], [r + 0.62, 0.36, 0.26]
    path_tube(m, [[head[k] + (head[k] - tail[k]) * 0.08 for k in range(3)], [(head[k] + tail[k]) / 2 + (0.025 if k == 1 else 0) for k in range(3)], tail], [0.017, 0.015, 0.021], CUT, sides=6, tile=1.0)
    for s in (-1, 1):
        w = 0.018 * s
        face(m, [[r - 0.03, 0.70, 0.02], [r + 0.10, 0.665, 0.03 + w], [r + 0.10, 0.575, 0.03 + w], [r - 0.03, 0.525, 0.02]], [(0.1, 0.1), (0.3, 0.12), (0.3, 0.28), (0.1, 0.3)], IRON, [0, 0, s])
    face(m, [[r + 0.10, 0.665, 0.012], [r + 0.10, 0.665, 0.048], [r + 0.10, 0.575, 0.048], [r + 0.10, 0.575, 0.012]], [(0.3, 0.1), (0.34, 0.1), (0.34, 0.3), (0.3, 0.3)], IRON, [1, 0, 0])
    return m


def claws(rng, lod):
    """Four long gouges down the trunk, higher than a man reaches, the bark hanging in strips."""
    m = Mesh(rng)
    for i in range(4):
        a = -0.42 + 0.28 * i
        top = 2.32 + 0.07 * math.sin(i * 1.4) + rng.uniform(-0.03, 0.03)
        shell(m, top - rng.uniform(0.75, 1.0), top, a - 0.095, a + 0.095, CUT, (0.55 + 0.05 * i, 0.59 + 0.05 * i, 0.1, 0.9), out=0.014, rows=(6, 2)[lod], cols=2, ragged=0.9)
    if lod == 0:
        for i in range(3):
            a = -0.28 + 0.28 * i
            y, r = 1.5, radius(1.5, a)
            x, z = math.cos(a), math.sin(a)
            face(m, [[x * r - z * 0.03, y, z * r + x * 0.03], [x * r + z * 0.03, y, z * r - x * 0.03], [x * (r + 0.09), y - rng.uniform(0.16, 0.3), z * (r + 0.09)]],
                 [(0.1, 0.1), (0.16, 0.1), (0.13, 0.4)], BARK, [x, 0.2, z])
    return m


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
    out = os.environ.get("FELLING_OUT") or os.path.dirname(_HERE)
    meshes = {}
    for name, make in (("Stump", stump), ("Log", log), ("Brush", brush), ("RootPlate", root_plate), ("Blaze", blaze), ("Notch", notch), ("Claws", claws)):
        for lod in (0, 1):
            meshes["%s_LOD%d" % (name, lod)] = make(random.Random(SEED + len(name)), lod)
    meshes["Needles"] = patch(random.Random(6), 2.1, 0.035, FLOOR)
    col = bpy.data.collections.new("Felling")
    bpy.context.scene.collection.children.link(col)
    mats = materials() + _LIB["own_materials"]()[:0] + own_materials()
    objects = [m.to_object(n, mats, col) for n, m in meshes.items()]
    export(objects, os.path.join(out, "Felling.fbx"))
    bpy.data.libraries.write(os.path.join(os.environ.get("FELLING_BLEND") or _HERE, "Felling.blend"), set(objects) | set(mats), fake_user=True)
    return {n: m.triangles() for n, m in meshes.items()}


if __name__ == "__main__":
    print("felling:", main())
