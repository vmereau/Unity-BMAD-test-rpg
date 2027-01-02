"""The mountain pass's natural way to the ruins: the rock arch, the storm-broken ledge and its loose rock (spec-area-1-rock-bridge).

A library of build_mountain_pass.py, which runs it and calls `build(p)`. Each rock is a few closed lofts merged into one skin (voxel remesh), given
beds and breaks by moving that skin, thinned to its share of the triangles, then levelled where it is walked on. World coordinates (x east, y up, z north).
"""
import math

import bpy
import numpy as np

BED = 0.85                                                     # metres, about: how thick the rock's beds are
TOP = 60.0
ARCH = dict(z=(141.0, 85.0), x=-709.0, bow=2.4, y=(57.3, 60.0), half=((0, 2.2), (.1, 1.9), (.2, 1.5), (.3, 1.75), (.42, 1.4), (.55, 1.45), (.66, 1.75), (.76, 1.45), (.88, 1.75), (1, 2.0)))
# along x, seen from the gorge: the near ledge's broken end, the loose rock, two stones, the ruins' end
NEAR_END, LOOSE, STONES, FAR_END = -698.1, (-697.2, -694.6), ((-694.0, -691.4), (-689.0, -686.4)), -684.0
LEDGE_Z = (84.2, 87.4)                                         # the stones' tops, from the rock face to the drop
NEAR = ((-709.2, 85.9), (-704.0, 85.9), (NEAR_END, 85.8))
FAR = ((FAR_END, 85.8), (-683.0, 85.8), (-681.8, 84.0), (-681.5, 79.5), (-681.5, 74.4))
SHARE = dict(RockArch=6400, LedgeFace=5200, LedgeNear=2300, LedgeFar=1900, LedgeStone_1=1300, LedgeStone_2=1300, LooseRock=900)


def lerp(table, t):
    return float(np.interp(t, *zip(*table)))


def value_noise(p, size, seed):
    """Smooth noise in [-1, 1] at points (n, 3)."""
    q = p / size + seed * 17.31
    i = np.floor(q).astype(np.int64)
    f = q - i
    f = f * f * (3 - 2 * f)
    out = np.zeros(len(p))
    for k in range(8):
        o = np.array([(k >> b) & 1 for b in range(3)])
        c = (i + o) & 0xFFFFF
        h = (c[:, 0] * 374761393 + c[:, 1] * 668265263 + c[:, 2] * 1274126177 + seed * 1442695041) & 0xFFFFFFFF
        h = ((h ^ (h >> 13)) * 1103515245) & 0xFFFFFFFF
        h = ((h ^ (h >> 16)) & 0xFFFF) / 32767.5 - 1
        out += h * np.prod(np.where(o, f, 1 - f), 1)
    return out


def arch_axis(s):
    """Middle of the way over the arch at s (0: the rim, 1: the ledge): x, y, z."""
    z0, z1 = ARCH["z"]
    ends = min(1.0, 8 * s, 8 * (1 - s))                                    # its top rolls a little, but meets both rims level
    y = ARCH["y"][0] + (ARCH["y"][1] - ARCH["y"][0]) * s + ends * (.2 * math.sin(11 * s + .6) + .13 * math.sin(27 * s))
    return ARCH["x"] - ARCH["bow"] * math.sin(math.pi * s) + ends * .45 * math.sin(9 * s), y, z0 + (z1 - z0) * s


def ring(points, y):
    return [(x, y(x, z) if callable(y) else y, z) for x, z in points]


def rounded(x0, x1, z0, z1, cut=0.45):
    return [(x0 + cut, z0), (x1 - cut, z0), (x1, z0 + cut), (x1, z1 - cut * 1.6), (x1 - cut, z1), (x0 + cut * 1.4, z1), (x0, z1 - cut), (x0, z0 + cut)]


class Rock:
    """Closed lofts in world coordinates, then one skin."""

    def __init__(self, seed):
        self.v, self.f, self.seed = [], [], seed

    def loft(self, rings):
        b, n = len(self.v), len(rings[0])
        self.v += [p for r in rings for p in r]
        for k in range(len(rings) - 1):
            self.f += [(b + k * n + i, b + k * n + (i + 1) % n, b + (k + 1) * n + (i + 1) % n, b + (k + 1) * n + i) for i in range(n)]
        self.f += [tuple(b + i for i in range(n)), tuple(b + (len(rings) - 1) * n + i for i in range(n))]

    def skin(self, voxel, triangles, rough, ways, sheer=None, under=None):
        """World vertices and triangles. rough: how far beds stand in and out (metres, or a function of the points); ways: (points x, z), half width, height(x, z): what is walked on.
        sheer: up to this height (or a function of the points) the face has no foothold: it bends from side to side but not with height. under: below this height nothing stands out, or it would catch a fall."""
        me = bpy.data.meshes.new("rock")
        me.from_pydata([(x, -z, y) for x, y, z in self.v], [], self.f)      # right-handed: x, -z, y
        o = bpy.data.objects.new("rock", me)
        bpy.context.scene.collection.objects.link(o)
        m = o.modifiers.new("skin", "REMESH")
        m.mode, m.voxel_size, m.adaptivity = "VOXEL", voxel, 0.0
        me = self.applied(o)
        p, n = np.empty(len(me.vertices) * 3), np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", p)
        me.vertices.foreach_get("normal", n)
        p, n = p.reshape(-1, 3), n.reshape(-1, 3)
        q = np.stack([p[:, 0], p[:, 2], -p[:, 1]], 1)                       # world x, y, z
        rough = rough(q) if callable(rough) else rough
        free = np.ones(len(p))
        if sheer is not None:
            sheer = sheer(q) if callable(sheer) else sheer
            q[:, 1] = np.maximum(q[:, 1], sheer)
            free = np.clip((p[:, 2] - sheer) / 1.5, 0, 1)                   # 0 where a foot could find a hold
        flat = np.clip((np.abs(n[:, 2]) - .35) / .4, 0, 1)                  # tops and undersides keep their place
        bend = q[:, 1] + .5 * value_noise(q, 7.0, self.seed) + .05 * q[:, 0]
        bed = bend / BED + .35 * np.sin(bend * .9)
        k = np.floor(bed).astype(np.int64)
        cell = np.stack([k * 9.7, np.floor(q[:, 0] / 2.3 + k * .37) * 3.1, np.floor(q[:, 2] / 2.3 + k * .61) * 5.3], 1)
        step = value_noise(cell, 1.7, self.seed + 3)                         # each bed breaks off at its own line
        groove = np.clip(1 - np.minimum(bed - k, 1 - (bed - k)) / .16, 0, 1)
        big = value_noise(q * np.array([1, .6, 1]), 5.5, self.seed + 7)
        move = rough * (.8 * step + .5 * value_noise(q, 2.6, self.seed + 5) + 1.0 * big - .3 * groove * free) * (1 - flat)
        split = (q[:, 0] + q[:, 2] * .35) / 2.1 + .9 * value_noise(q * np.array([1, .22, 1]), 4.0, self.seed + 21)      # it breaks up and down, in uneven widths
        move -= .75 * rough * np.clip(1 - np.minimum(split - np.floor(split), np.ceil(split) - split) / .13, 0, 1) * (1 - flat)
        if under is not None:
            move = np.where(p[:, 2] < under(q[:, 0], q[:, 2]), np.minimum(move, .06), move)
        side = n * np.stack([np.ones(len(p)), np.ones(len(p)), .25 * free], 1)
        p += side * move[:, None] + n * (.09 * value_noise(q, .7, self.seed + 9) * (1 - .5 * flat))[:, None]
        me.vertices.foreach_set("co", p.ravel())
        me.update()
        count = len(me.loop_triangles) or sum(len(f.vertices) - 2 for f in me.polygons)
        if count > triangles:
            d = o.modifiers.new("thin", "DECIMATE")
            d.ratio, d.use_collapse_triangulate = triangles / count, True
            me = self.applied(o)
        p = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", p)
        p = p.reshape(-1, 3)
        q = np.stack([p[:, 0], p[:, 2], -p[:, 1]], 1)
        faces = [tuple(t.vertices) for t in me.polygons]
        for points, half, high in ways:
            d = np.min([segment(q[:, 0], q[:, 2], a, b) for a, b in zip(points, points[1:])], 0)
            y = np.array([high(x, z) for x, z in q[:, [0, 2]]])
            on = (d < half) & (np.abs(q[:, 1] - y) < .55)
            q[on, 1] = (y + .05 * value_noise(q, 1.1, self.seed + 11))[on]
            lip = (d >= half) & (d < half + 1.6) & (np.abs(q[:, 1] - y) < .3)      # past what is walked on the edge is broken down
            q[lip, 1] -= (np.minimum((d - half) / .5, 1) * np.maximum(.16 + .4 * value_noise(q, 1.0, self.seed + 13), 0))[lip]
        bpy.data.objects.remove(o)
        return q, faces

    @staticmethod
    def applied(o):
        got = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        o.modifiers.clear()
        o.data = got
        return got


def segment(x, z, a, b):
    vx, vz = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * vx + (z - a[1]) * vz) / (vx * vx + vz * vz), 0, 1)
    return np.hypot(x - a[0] - t * vx, z - a[1] - t * vz)


def add(p, part, q, faces, rock, fresh, new, tile=6.0):
    """The skin into a part of the piece being built, box-mapped, and the same skin as what a body meets."""
    for name in (part, "Solid"):
        m = p.m(name)
        b = len(m.verts)
        m.verts.extend(p.to_blender(p.P(v)) for v in q)
        for t in faces:
            A, B, C = (q[i] for i in t)
            n = np.cross(B - A, C - A)                                      # outwards
            n = n / max(np.linalg.norm(n), 1e-9)
            c = (A + B + C) / 3
            a = int(np.argmax(np.abs(n)))
            uv = {0: lambda v: (v[2], v[1]), 1: lambda v: (v[0], v[2]), 2: lambda v: (v[0], v[1])}[a]
            t = t[::-1]                                                     # the export's axes are a mirror of the world's
            m.faces.append([b + i for i in t])
            m.uvs.append([(uv(q[i])[0] / tile, uv(q[i])[1] / tile) for i in t])
            m.mats.append(new if fresh and fresh(c, n) else rock)
            m.smooth.append(True)


def arch(rng):
    r = Rock(41)
    rings, n = [], 46
    for k in range(n + 1):
        s = k / n
        x, y, z = arch_axis(s)
        w = lerp(ARCH["half"], s) * (1 + .1 * rng.uniform(-1, 1))
        under = y - 2.9 - .9 * rng.random() - (abs(z - 107.8 - 1.5 * math.sin(k * .7)) / 20.5) ** 2.1 * 25
        d, foot = y - under, max(0.0, (z - 127) / 14) * .8                 # it spreads at the rim only: elsewhere its sides are cut back
        out = w * (1.06 + .8 * foot)
        rings.append([(x - w, y, z), (x + w, y, z), (x + out, y - .3 * d, z), (x + out * (.85 + .5 * foot), y - .7 * d, z), (x + w * (.55 + foot), under, z),
                      (x - w * (.55 + foot), under, z), (x - out * (.85 + .5 * foot), y - .7 * d, z), (x - out, y - .3 * d, z)])
    r.loft(rings)
    r.loft([ring(rounded(-711.0 + t, -707.0 - t, 77.0, 86.6 - 2 * t, .9), y) for y, t in ((18.0, 0), (34.0, .1), (46.0, .3), (56.0, .5))])      # its foot, let into the cliff
    for k in range(26):                                                     # beds that broke off further out than the rest
        s = rng.uniform(.05, .95)
        x, y, z = arch_axis(s)
        w, a, long = lerp(ARCH["half"], s), 1 if k % 2 else -1, rng.uniform(1.8, 5.0)
        y1 = y - rng.uniform(.06, .4)                                     # only at its top: lower down they would catch a fall
        y0, out = y1 - rng.uniform(.4, .9), w + rng.uniform(.2, .6)
        x0, x1 = sorted((x + a * w * .3, x + a * out))
        q = rounded(x0, x1, z - long / 2, z + long / 2, .3)
        r.loft([ring(q, y0), ring(q, y1)])
    middle = [(arch_axis(k / 20)[0], arch_axis(k / 20)[2]) for k in range(21)]
    high = lambda x, z: arch_axis(min(max((ARCH["z"][0] - z) / (ARCH["z"][0] - ARCH["z"][1]), 0), 1))[1]
    return r.skin(.24, SHARE["RockArch"], .55, [(middle, 1.0, high)], under=lambda x, z: np.where(z < 127, 56.2 + (141 - z) * .048, -99))


# the rib's crest: broken slabs, highest where the arch meets the cliff. Over a jump's reach along the ledge; each slab: x where it starts, its height there and at its other end, how far back it stands
SLABS = ((-714.3, 58.6, 61.4, .2), (-712.9, 62.9, 65.3, .7), (-710.2, 65.6, 64.6, 1.0), (-705.4, 64.2, 63.6, .4), (-701.2, 62.9, 63.1, 1.1),
         (-698.2, 64.0, 63.4, 1.5), (-694.4, 63.0, 62.9, .5), (-690.4, 63.5, 64.0, 1.3), (-687.6, 63.1, 62.9, .4), (-683.2, 63.0, 63.0, .6))


def slab(x):
    """Height and setback of the crest at x: the slabs break off steeply, one against the next."""
    k = max(i for i, s in enumerate(SLABS) if s[0] <= max(x, SLABS[0][0]))
    a, b = SLABS[k], SLABS[min(k + 1, len(SLABS) - 1)]
    t = (x - a[0]) / max(b[0] - a[0], .1)
    return a[1] + (a[2] - a[1]) * min(max(t, 0), 1), a[3]


def face():
    """The rib of rock the ledge runs along: broken slabs over the reach of a jump, so that nobody passes the gaps behind the stones, and set back below, so that a fall is free.
    Behind it the ground falls away: the cliff and the ruins are seen over it."""
    r = Rock(43)
    front = ((-714.2, 73.0), (-713.6, 79.0), (-712.3, 83.0), (-709.0, 83.9), (-704.0, 83.8), (-699.0, 83.9), (-691.0, 83.9), (-686.0, 83.7), (-683.7, 81.6), (-683.3, 77.4))
    rows = []
    for x in np.arange(-714.2, -683.29, .31):
        z = lerp(front, x)
        top, back = slab(x)
        deep = 1.5 + .5 * math.sin(x * .55 + 2) if x < -686 else .9
        end = min(1.0, (x + 714.7) / 2.5, (-683.0 - x) / 2.5 + .3)
        shelf = min(62.3, top - .5)                                          # where the slab stands back from the face
        rows.append([(x, 24.0, z - 4.5 * end), (x, 40.0, z - 3.2 * end), (x, 49.0, z - 2.1 * end), (x, 55.0, z - end), (x, 58.2, z - .15), (x, min(60.6, top - .9), z - .05), (x, shelf, z - .15),
                     (x, shelf + .25, z - back * .8), (x, top, z - back - .2), (x, top - .35, z - back - deep), (x, top - 3.0, z - back - deep - .9), (x, 56.0, z - back - deep - 2.4), (x, 49.0, z - 8.5),
                     (x, 38.0, z - 11.5), (x, 24.0, z - 12.0)])
    r.loft(rows)
    return r.skin(.25, SHARE["LedgeFace"], .55, [], sheer=62.2)


def tongue(line, half, seed, share, ends):
    """A stretch of the ledge: level on top, undercut towards the rock face. ends: metres it goes on past its first and last point."""
    r = Rock(seed)
    pts = [np.array(p, float) for p in line]
    d0, d1 = pts[1] - pts[0], pts[-1] - pts[-2]
    pts[0], pts[-1] = pts[0] - d0 / np.linalg.norm(d0) * ends[0], pts[-1] + d1 / np.linalg.norm(d1) * ends[1]
    rows = []
    for k, q in enumerate(pts):
        a, b = pts[max(k - 1, 0)], pts[min(k + 1, len(pts) - 1)]
        t = (b - a) / np.linalg.norm(b - a)
        rows.append((q, np.array([-t[1], t[0]])))                           # to the left of the way: the drop, going east
    r.loft([[(*(q + n * half)[[0]], TOP, (q + n * half)[1]), (*(q + n * (half + .1))[[0]], TOP - 1.3, (q + n * (half + .1))[1]), (*(q + n * half * .55)[[0]], TOP - 4.2, (q + n * half * .55)[1]),
             (*(q - n * half * .5)[[0]], TOP - 7.8, (q - n * half * .5)[1]), (*(q - n * half * 1.5)[[0]], TOP - 9.0, (q - n * half * 1.5)[1]), (*(q - n * half * 1.35)[[0]], TOP, (q - n * half * 1.35)[1])] for q, n in rows])
    way = [tuple(q) for q in pts]
    return r.skin(.24, share, .42, [(way, half - .15, lambda x, z: TOP)], under=lambda x, z: np.full(len(x), TOP - .9))


def stone(k):
    x0, x1 = STONES[k]
    y = TOP - .2 * k
    z0, z1 = LEDGE_Z[0] - 1.5, LEDGE_Z[1]
    r = Rock(61 + k)
    r.loft([ring(rounded(x0 + .5, x1 - .4, z0 - 2.5, z0 + .4), y - 13), ring(rounded(x0 + .3, x1 - .3, z0 - 1.2, z0 + 1.9), y - 8), ring(rounded(x0 + .1, x1 - .15, z0 - .6, z1 - .7), y - 3.6),
            ring(rounded(x0 - .02, x1 + .02, z0, z1), y - 1.2), ring(rounded(x0, x1, z0, z1), y)])
    m = (x0 + x1) / 2
    return r.skin(.17, SHARE["LedgeStone_%d" % (k + 1)], .26, [(((m, LEDGE_Z[0] + .3), (m, LEDGE_Z[1] - .3)), 1.15, lambda x, z: y)], under=lambda x, z: np.full(len(x), TOP - 1.0))


def loose(rng):
    """Cracked through, tilted towards the drop; daylight on both sides."""
    x0, x1 = LOOSE
    z0, z1, tilt = LEDGE_Z[0] + .1, LEDGE_Z[1] + .15, math.radians(5)
    r = Rock(71)
    top = lambda x, z: TOP - .06 - math.tan(tilt) * (z - 85.8)
    crack = -695.75
    for a, b, deep in ((x0, crack - .13, 2.2), (crack + .13, x1, 1.9)):
        q = rounded(a, b, z0, z1, .3)
        small = rounded(a + .15, b - .15, z0 + .3, z1 - .7, .25)
        r.loft([ring(small, TOP - deep), ring(q, TOP - .9), ring(q, top)])
    r.loft([ring(rounded(x0 + .4, x1 - .4, z0 + .5, z1 - .9, .3), TOP - 1.9), ring(rounded(x0 + .3, x1 - .3, z0 + .4, z1 - .7, .3), TOP - .75)])     # still holds together inside
    m = (x0 + x1) / 2
    return r.skin(.1, SHARE["LooseRock"], .13, [(((m, z0 + .3), (m, z1 - .3)), 1.0, top)])


def build(p, rock, fresh):
    """Adds the pieces to the pass `p` (class Pass of build_mountain_pass.py)."""
    x, y, z = arch_axis(.5)
    p.piece("RockArch", x, y, z)
    add(p, "Rock", *arch(p.rng), rock, None, fresh)
    p.piece("LedgeFace", -695.0, TOP, 80.0)
    add(p, "Rock", *face(), rock, None, fresh)
    p.piece("LedgeNear", -704.0, TOP, 83.0)
    add(p, "Rock", *tongue(NEAR, 1.45, 51, SHARE["LedgeNear"], (2.0, 0.0)), rock, lambda c, n: c[0] > NEAR_END - .9 and n[0] > .35, fresh)
    p.piece("LooseRock", sum(LOOSE) / 2, TOP - .9, sum(LEDGE_Z) / 2)
    add(p, "Rock", *loose(p.rng), rock, lambda c, n: abs(n[1]) < .5 and abs(n[0]) > .3 or n[1] > .5 and abs(c[0] + 695.75 + .2 * math.sin(c[2] * 5)) < .3, fresh)     # pale breaks, pale chips along the crack
    for k in (0, 1):
        p.piece("LedgeStone_%d" % (k + 1), sum(STONES[k]) / 2, TOP - .2 * k, sum(LEDGE_Z) / 2)
        add(p, "Rock", *stone(k), rock, (lambda c, n: n[0] < -.35 and c[1] > TOP - 5) if k == 0 else None, fresh)
    p.piece("LedgeFar", -681.0, TOP, 81.0)
    add(p, "Rock", *tongue(FAR, 1.45, 53, SHARE["LedgeFar"], (0.0, 0.6)), rock, None, fresh)


def ways():
    line = [list(arch_axis(k / 8)) for k in range(9)]
    near = [[x, TOP, z] for x, z in NEAR[1:-1]] + [[NEAR_END - .5, TOP, 85.8]]
    far = [[FAR_END + .5, TOP, 85.8]] + [[x, TOP, z] for x, z in FAR[1:]] + [[-681.5, 60, 76.0], [-679.0, 60, 74.6], [-676.2, 60, 74.3], [-674.0, 60, 74.1]]
    return {"wayIn": [[-701.5, 61.3, 167.0], [-709, 60.2, 159.5], [-709, 58.7, 150], [-709, 57.4, 141.6]] + line + near, "ruinsSide": far}
