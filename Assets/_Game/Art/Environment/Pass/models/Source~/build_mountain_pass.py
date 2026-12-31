"""Area 1, the mountain pass: its bridges, gates, tunnel mouth, ruins and dry stone walls, built piece by piece.

Run in Blender (5.x):  blender -b --factory-startup -P build_mountain_pass.py
Reads   docs/World/Areas/area-001/pass-ground.bin (Tools/World/pass_plan.py --export): the heights Unity's own terrain tool writes.
Writes  ../MountainPass.fbx, ../MountainPass.json (parts file: pieces with their meshes, leaves with hinge and poses, terrain holes, the
        ways and spots the check walks) and MountainPass.blend (the built objects only: this script is the source).
Check   check_mountain_pass.py (same way); previews: view_mountain_pass.py.

Frame: the world's. The prefab's origin is the world's origin, unturned; every piece has an origin of its own and its geometry is written
here in **world coordinates** (x east, y up, z north). A `Frame` turns a stretch into a (right), y, c (forward).
Every piece has a `Solid` mesh beside what is seen: closed boxes, wedges and ramps, one MeshCollider in Unity, no renderer.
Only the leaves of the two gates carry a BoxCollider, in the parts file.
"""
import json
import math
import os
import random
import runpy
import struct
import zlib

import bpy
import numpy as np

_HERE = os.path.dirname(os.path.abspath(__file__))
_ENV = os.path.dirname(os.path.dirname(os.path.dirname(_HERE)))                       # Art/Environment
_ROOT = os.path.abspath(os.path.join(_ENV, "..", "..", "..", ".."))
_F = runpy.run_path(os.path.join(_ENV, "Fort", "models", "fort walls", "Source~", "build_fort_walls.py"), run_name="fort_walls_lib")
Mesh, Frame, export, to_blender, _normal = (_F[n] for n in ("Mesh", "Frame", "export", "to_blender", "_normal"))
_TILE = _F["_LIB"]["TILE_OF"]
_R = runpy.run_path(os.path.join(_HERE, "pass_rocks.py"), run_name="pass_rocks_lib")   # the rock arch and the broken ledge
NAME = "MountainPass"

SLOTS = (("Ps_Masonry", (0.36, 0.37, 0.37)), ("Ps_Dressed", (0.42, 0.42, 0.41)), ("Ps_Ancient", (0.17, 0.2, 0.25)), ("Ps_Worn", (0.3, 0.32, 0.34)),
         ("Ps_Cracked", (0.27, 0.29, 0.29)), ("Ps_Cut", (0.42, 0.45, 0.5)), ("Ps_Dark", (0.02, 0.02, 0.02)), ("Ps_Rubble", (0.24, 0.21, 0.18)),
         ("Ps_Wood", (0.27, 0.19, 0.12)), ("Ps_Frame", (0.17, 0.12, 0.08)), ("Ps_Iron", (0.1, 0.1, 0.11)), ("Ps_Rock", (0.3, 0.28, 0.25)), ("Ps_RockFresh", (0.5, 0.47, 0.42)))
MASONRY, DRESSED, ANCIENT, WORN, CRACKED, CUT, DARK, STONE, WOOD, FRAME, IRON, ROCK, FRESH = range(100, 100 + len(SLOTS))   # past the library's own numbers
_TILE.update({MASONRY: 2.5, DRESSED: 1.5, ANCIENT: 2.0, WORN: 2.0, CRACKED: 2.0, CUT: 2.0, DARK: 1.0, STONE: 2.0})
SOLID = "Solid"
NOT_WALKABLE = ("Parapet", "Roof", "Kerbs", "Frame")          # what a bake must not walk on: see Prefabs/World/MountainPass/CLAUDE.md

# --- Sizes the game depends on --------------------------------------------------------------------
BRIDGE = ((-606.0, 130.0), (-590.0, 86.0), 58.0)              # the Company's bridge: ends (x, z), roadway
ROADWAY, PARAPET = 2.6, (0.6, 1.0)                            # half the roadway; a parapet's thickness and height
OLD = ((-664.0, 152.0), (-669.0, 78.0), 60.0)                 # where the ancient bridge stood: the ruins' arch stands on its line
GATE_T = 11.0                                                 # the bridge gate, along the road from the bridge's end
GATE_HALF = 1.8
PORTAL = (-766.0, 162.6, 64.0)                                # the tunnel mouth's face
PORTAL_HALF, TUNNEL_HALF, TUNNEL_LONG = 2.0, 2.3, 11.0
CELL = 1000.0 / 1024
HOLES = [(-1500 + 748 * CELL, -500 + 676 * CELL, -1500 + 751 * CELL, -500 + 681 * CELL, 63.4)]   # x, z from, x, z to; what a bake sinks it to
DEN = (-676.5, -669.5, 45.6, 51.6)                            # inside: x, x, z, z
DEN_DOOR = (-673.9, -672.1)
Y_RUIN = 60.0


class Ground:
    """The two terrains' heights, as Unity reads them."""

    def __init__(self):
        with open(os.path.join(_ROOT, "docs", "World", "Areas", "area-001", "pass-ground.bin"), "rb") as f:
            data = f.read()
        magic, n, bx, bz, w, d = struct.unpack("<6i", data[:24])
        if magic != 0x53534150 or n != 1025:
            raise ValueError("pass-ground.bin is not what pass_plan.py --export writes")
        west = np.frombuffer(data, "<u2", n * n, 24).reshape(n, n)
        box = np.frombuffer(data, "<u2", w * d, 24 + 2 * n * n).reshape(d, w)
        self.h = np.zeros((n, n - 1 + bx + w), np.float64)
        self.h[:, :n] = west
        self.h[bz:bz + d, n - 1 + bx:] = box
        self.h = self.h / 65535.0 * 600.0 - 30.0

    def at(self, x, z):
        j, i = (x + 1500.0) / CELL, (z + 500.0) / CELL
        j0, i0 = int(j), int(i)
        u, v, h = j - j0, i - i0, self.h
        return float((h[i0, j0] * (1 - u) + h[i0, j0 + 1] * u) * (1 - v) + (h[i0 + 1, j0] * (1 - u) + h[i0 + 1, j0 + 1] * u) * v)


def way(points):
    """A frame along a stretch: a to the right, c forward."""
    (x0, z0), (x1, z1) = points
    return Frame(x0, z0, (x1 - x0, z1 - z0))


def arcs_floor(arcs, bottoms):
    """The lower edge of a wall with arch openings: `arcs` (middle, spring, radius), `bottoms` (from, to, y or function) between them."""
    def y(c):
        for m, s, r in arcs:
            if abs(c - m) < r:
                return s + math.sqrt(r * r - (c - m) ** 2)
        for c0, c1, b in bottoms:
            if c0 - 1e-6 <= c <= c1 + 1e-6:
                return b(c) if callable(b) else b
        return 1e9
    return y


class Pass:
    def __init__(self):
        self.g, self.rng, self.pieces, self.leaves = Ground(), random.Random(1), {}, []
        self.gate, self.old, self.to_blender = {}, way(OLD[:2]), to_blender

    # ---- pieces -----------------------------------------------------------------------------------
    def piece(self, name, x, y, z):
        self.rng.seed(zlib.crc32(name.encode()))              # changing one piece leaves the others' stones where they are
        self.o = (round(x, 3), round(y, 3), round(z, 3))
        self.now = {"name": name, "position": list(self.o), "yaw": 0.0, "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "meshes": {}}
        self.pieces[name] = self.now

    def m(self, part):
        if part not in self.now["meshes"]:
            self.now["meshes"][part] = Mesh(self.rng)
        return self.now["meshes"][part]

    def P(self, p):
        return (p[0] - self.o[0], p[1] - self.o[1], p[2] - self.o[2])

    # ---- faces ------------------------------------------------------------------------------------
    def poly(self, part, pts, uvs, mat, out):
        """A flat convex face looking along `out`; corners that fall together are dropped."""
        keep = [k for k in range(len(pts)) if sum((pts[k][i] - pts[k - 1][i]) ** 2 for i in range(3)) > 1e-6]
        if len(keep) < 3:
            return
        m, pts, uvs = self.m(part), [pts[k] for k in keep], [uvs[k] for k in keep]
        base = len(m.verts)
        m.verts.extend(to_blender(self.P(p)) for p in pts)
        n = [0.0, 0.0, 0.0]                                   # Newell: safe with three corners in a line
        q = m.verts[base:]
        for k in range(len(q)):
            a, b = q[k - 1], q[k]
            n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1])
        idx, o = list(range(base, base + len(pts))), to_blender(out)
        if sum(n[k] * o[k] for k in range(3)) < 0:
            idx.reverse(); uvs = uvs[::-1]
        m.faces.append(idx); m.uvs.append(uvs); m.mats.append(mat); m.smooth.append(False)

    @staticmethod
    def side(fr, a, sign):
        """The face at `a` of a frame, looking right (+1) or left (-1): u runs forward, v up."""
        def at(u, v, w):
            x, z = fr.w(a + sign * w, u)
            return (x, v, z)
        return at

    @staticmethod
    def end(fr, c, sign):
        def at(u, v, w):
            x, z = fr.w(u, c + sign * w)
            return (x, v, z)
        return at

    @staticmethod
    def flat(fr, y, sign):
        """A floor (+1) or a ceiling (-1): u forward, v to the right."""
        def at(u, v, w):
            x, z = fr.w(v, u)
            return (x, (y(u) if callable(y) else y) + sign * w, z)
        return at

    @staticmethod
    def out(at, u, v):
        a, b = at(u, v, 1.0), at(u, v, 0.0)
        return [a[k] - b[k] for k in range(3)]

    def plain(self, part, at, us, bottom, top, mat, tile=2.5):
        """A face whose stones are drawn: mapped on from stretch to stretch. `us`: where it is cut; bottom and top may be functions."""
        lo = bottom if callable(bottom) else lambda u: bottom
        hi = top if callable(top) else lambda u: top
        for a, b in zip(us, us[1:]):
            e = (b - a) * 1e-4
            la, lb, ha, hb = lo(a + e), lo(b - e), hi(a + e), hi(b - e)
            if ha - la < 0.01 and hb - lb < 0.01:
                continue
            la, lb = min(la, ha), min(lb, hb)
            q = [(a, la), (b, lb), (b, hb), (a, ha)]
            self.poly(part, [at(u, v, 0.0) for u, v in q], [(u / tile, v / tile) for u, v in q], mat, self.out(at, (a + b) / 2, (la + ha) / 2))

    def rows(self, y0, y1, lo, hi, must=()):
        """Course heights between y0 and y1, with a joint at every `must`."""
        out, stops = [y0], sorted({y1, *[m for m in must if y0 < m < y1]})
        for stop in stops:
            n = max(1, int(round((stop - out[-1]) / ((lo + hi) / 2))))
            y = out[-1]
            cuts = [y + (stop - y) * (k + (self.rng.uniform(-0.16, 0.16) if 0 < k < n else 0)) / n for k in range(1, n + 1)]
            out += cuts
        return out

    def ashlar(self, part, at, u0, u1, courses, mat, bottom=None, top=None, breaks=(), holes=(), size=(2.0, 3.4), groove=0.05, depth=0.09, jitter=0.025, tile=2.0, worn=None):
        """Great blocks on a face, each with its own stone and a groove round it. `bottom` / `top`: functions that cut the wall (arches,
        ground, slopes); `holes` (u, u, v, v) are left open; `worn`: another material for one block in five."""
        rng = self.rng
        lo = bottom or (lambda u: -1e9)
        hi = top or (lambda u: 1e9)
        for va, vb in zip(courses, courses[1:]):
            if vb - va < 0.05:
                continue
            here = [h for h in holes if h[2] < vb - 0.01 and h[3] > va + 0.01]
            stops = sorted({u0, u1, *[b for b in breaks if u0 < b < u1], *[u for h in here for u in h[:2] if u0 < u < u1]})
            cuts = []
            for s, e in zip(stops, stops[1:]):
                n = max(1, int(round((e - s) / rng.uniform(*size))))
                shift = rng.uniform(-0.3, 0.3)
                cuts += [s + (e - s) * min(max((k + (shift + rng.uniform(-0.12, 0.12) if 0 < k < n else 0)) / n, 0), 1) for k in range(n)]
            cuts.append(u1)
            for ua, ub in zip(cuts, cuts[1:]):
                if any(h[0] < (ua + ub) / 2 < h[1] for h in here) or ub - ua < 0.02:
                    continue
                n = max(1, int((ub - ua) / 0.45))
                e = (ub - ua) * 1e-3
                us = [ua + (ub - ua) * k / n for k in range(n + 1)]
                ins = lambda u: min(max(u, ua + e), ub - e)
                L, H = [max(va, lo(ins(u))) for u in us], [min(vb, hi(ins(u))) for u in us]
                if max(h - l for h, l in zip(H, L)) < 0.06:
                    continue
                cut_low, cut_high = max(L) > va + 1e-6, min(H) < vb - 1e-6
                if not cut_low and not cut_high:
                    us, L, H = [ua, ub], [va, va], [vb, vb]
                g = min(groove, (ub - ua) * 0.2)
                w = rng.uniform(-jitter, jitter)
                off = (rng.random(), rng.random())
                k_mat = worn if worn is not None and rng.random() < 0.2 else mat
                uv = lambda u, v: (off[0] + u / tile, off[1] + v / tile)
                iu = [ua + g + (u - ua) * (ub - ua - 2 * g) / (ub - ua) for u in us]
                iL = [l + g if l == va else l for l in L]
                iH = [h - g if h == vb else h for h in H]
                iL = [min(l, h) for l, h in zip(iL, iH)]
                L = [min(l, h) for l, h in zip(L, H)]
                face = lambda q, i=1, j=1: self.poly(part, [at(*p) for p in q], [uv(p[0] + p[2] * 0.7 * i, p[1] + p[2] * 0.7 * j) for p in q], k_mat, self.out(at, ua, va))     # i, j: -1 where the edge turns away, or the stone smears
                for k in range(len(us) - 1):
                    if H[k] - L[k] < 0.01 and H[k + 1] - L[k + 1] < 0.01:
                        continue
                    face([(iu[k], iL[k], w), (iu[k + 1], iL[k + 1], w), (iu[k + 1], iH[k + 1], w), (iu[k], iH[k], w)])
                    face([(us[k], H[k], -depth), (us[k + 1], H[k + 1], -depth), (iu[k + 1], iH[k + 1], w), (iu[k], iH[k], w)], 1, -1)
                    if not cut_low:
                        face([(us[k], L[k], -depth), (us[k + 1], L[k + 1], -depth), (iu[k + 1], iL[k + 1], w), (iu[k], iL[k], w)])
                for k in (0, -1):
                    if H[k] - L[k] > 0.03:
                        face([(us[k], L[k], -depth), (us[k], H[k], -depth), (iu[k], iH[k], w), (iu[k], iL[k], w)], -1 if k else 1)

    def box(self, part, fr, a0, a1, y0, y1, c0, c1, mat, skip=("y-",), jitter=0.0, tilt=0.0, turn=0.0, grain=None):
        """One block (box-projected, its own offset) or, with `grain` (0 across, 1 up, 2 forward), one timber."""
        names = {"a-": (0, 0), "a+": (0, 1), "y-": (1, 0), "y+": (1, 1), "c-": (2, 0), "c+": (2, 1)}
        x, z = fr.w((a0 + a1) / 2, (c0 + c1) / 2)
        ax, az, up = (fr.rx[0], 0.0, fr.rx[1]), (fr.az[0], 0.0, fr.az[1]), (0.0, 1.0, 0.0)
        if turn:
            k, s = math.cos(turn), math.sin(turn)
            ax, az = tuple(ax[i] * k + az[i] * s for i in range(3)), tuple(az[i] * k - ax[i] * s for i in range(3))
        if tilt:
            k, s = math.cos(tilt), math.sin(tilt)
            ax, up = tuple(ax[i] * k + up[i] * s for i in range(3)), tuple(up[i] * k - ax[i] * s for i in range(3))
        half = (abs(a1 - a0) / 2, abs(y1 - y0) / 2, abs(c1 - c0) / 2)
        mode = "iron" if mat == IRON else "stone" if grain is None else "plank"
        self.m(part).framed(self.P((x, (y0 + y1) / 2, z)), ax, up, az, half, grain or 0, mat, skip=[names[s] for s in skip], mode=mode, jitter=jitter)

    # ---- what the body meets ------------------------------------------------------------------------
    def shexa(self, corners):
        """A closed solid on eight world corners, ordered by bits (a, y, c)."""
        self.m(SOLID).hexa([self.P(c) for c in corners], [self.P(c) for c in corners], 0, DARK, mode="stone")

    def solid(self, fr, a0, a1, y0, y1, c0, c1):
        """A box; y0 and y1 may be pairs: the height at c0 and at c1."""
        lo, hi = [y if isinstance(y, tuple) else (y, y) for y in (y0, y1)]
        out = []
        for i in range(8):
            f = (i >> 2) & 1
            x, z = fr.w(a1 if i & 1 else a0, c1 if f else c0)
            out.append((x, (hi if (i >> 1) & 1 else lo)[f], z))
        self.shexa(out)

    def solid_under(self, fr, a0, a1, us, bottom, top):
        """The mass over arches or ground: a run of wedges between two edges."""
        lo, hi = [f if callable(f) else (lambda u, f=f: f) for f in (bottom, top)]
        for a, b in zip(us, us[1:]):
            e = (b - a) * 1e-3
            q = (lo(a + e), lo(b - e)), (hi(a + e), hi(b - e))
            if q[1][0] - q[0][0] > 0.02 or q[1][1] - q[0][1] > 0.02:
                self.solid(fr, a0, a1, (min(q[0][0], q[1][0] - 0.01), min(q[0][1], q[1][1] - 0.01)), q[1], a, b)

    # ---- arches and piers --------------------------------------------------------------------------
    def ring(self, part, fr, mid, spring, r, t, a0, a1, n, mat, th0=0.0, th1=180.0, proud=0.05, across=3, jitter=0.02):
        """The arch's own stones, from angle th0 to th1 (0: forward, 180: back). Its top is hidden by what stands on it."""
        rng, m = self.rng, self.m(part)
        for k in range(n):
            t0, t1 = (math.radians(th0 + (th1 - th0) * (k + e) / n) for e in (0, 1))
            p, low, off = proud * rng.uniform(0.4, 1.5), r - rng.uniform(0, jitter), rng.random()
            cuts = [a0 - p] + sorted(a0 + (a1 - a0) * (j + rng.uniform(-0.18, 0.18)) / across for j in range(1, across)) + [a1 + p]
            for j in range(across):
                corners, local = [], []
                for i in range(8):
                    a, rad, th = cuts[j + 1] if i & 1 else cuts[j], r + t if (i >> 1) & 1 else low, t1 if (i >> 2) & 1 else t0
                    x, z = fr.w(a, mid + rad * math.cos(th))
                    corners.append(self.P((x, spring + rad * math.sin(th), z)))
                    local.append([a, rad, th * r + off])
                ends = [(2, 0)] * (k > 0) + [(2, 1)] * (k < n - 1)
                m.hexa(corners, local, 0, mat, skip=[(1, 1)] + ends * (j not in (0, across - 1)) + [(0, 0)] * (j > 0) + [(0, 1)] * (j < across - 1), mode="stone")

    def pier(self, part, fr, a0, a1, c0, c1, y0, y1, mat, batter=0.03, row=(1.1, 1.7), size=(1.8, 3.4), worn=None, ground=True):
        """A tapering pier of great blocks, from under the ground up to y1."""
        am, ah, cm, ch = (a0 + a1) / 2, (a1 - a0) / 2, (c0 + c1) / 2, (c1 - c0) / 2
        g = lambda v: max(y1 - v, 0) * batter
        courses = self.rows(y0, y1, *row)
        for sign in (1, -1):
            def side(u, v, w, s=sign):
                x, z = fr.w(am + s * (ah + g(v) + w), cm + u / ch * (ch + g(v)))
                return (x, v, z)

            def end(u, v, w, s=sign):
                x, z = fr.w(am + u / ah * (ah + g(v)), cm + s * (ch + g(v) + w))
                return (x, v, z)
            for at, h in ((side, ch), (end, ah)):
                def under(u, at=at):
                    p = at(u, y0, 0)
                    return min(self.g.at(p[0], p[2]) for p in (at(u, y0, 0), at(u, y1, 0))) - 1.0
                self.ashlar(part, at, -h, h, courses, mat, bottom=under if ground else None, size=size, worn=worn)
        b, out = g(y0), []
        for i in range(8):
            k = 0 if (i >> 1) & 1 else b
            x, z = fr.w(am + (1 if i & 1 else -1) * (ah + k), cm + (1 if (i >> 2) & 1 else -1) * (ch + k))
            out.append((x, y1 if (i >> 1) & 1 else y0, z))
        self.shexa(out)

    def low(self, fr, a0, a1, c0, c1):
        """The lowest ground under a footprint."""
        return min(self.g.at(*fr.w(a0 + (a1 - a0) * i / 4, c0 + (c1 - c0) * k / 4)) for i in range(5) for k in range(5))

    def drywall(self, points, height, thick, mat=STONE, base=None, length=(0.7, 1.25), rows=2, bury=0.35, gaps=0.0):
        """A low wall of loose stones along points (x, z), standing on the ground (or on `base`)."""
        rng = self.rng
        for p, q in zip(points, points[1:]):
            fr = way((p, q))
            total = math.hypot(q[0] - p[0], q[1] - p[1])
            n = max(1, int(round(total / 1.6)))
            y = [base if base is not None else self.g.at(*fr.w(0, total * k / n)) for k in range(n + 1)]
            for k in range(n):
                self.solid(fr, -thick / 2, thick / 2, (y[k] - bury, y[k + 1] - bury), (y[k] + height, y[k + 1] + height), total * k / n, total * (k + 1) / n)
            for r in range(rows):
                c = -0.1
                while c < total:
                    n_ = min(rng.uniform(*length), max(total + 0.1 - c, 0.3))
                    s = c + n_ / 2
                    i = min(max(s / total * n, 0), n - 0.001)
                    g = y[int(i)] + (y[int(i) + 1] - y[int(i)]) * (i - int(i))
                    lo = -bury if r == 0 else height * r / rows
                    hi = height * (r + 1) / rows + rng.uniform(-0.05, 0.03)
                    if not (r == rows - 1 and rng.random() < gaps):
                        w = thick / 2 * rng.uniform(0.86, 1.08)
                        self.box("Parapet", fr, -w, w, g + lo, g + hi, c + 0.01, c + n_ - 0.01, mat, jitter=0.05, turn=rng.uniform(-0.04, 0.04))
                    c += n_

    # ================================================================================ 1. the Company's bridge
    def stone_bridge(self):
        A, B, Y = BRIDGE
        fr = way((A, B))
        L = math.hypot(B[0] - A[0], B[1] - A[1])
        self.bridge, self.bridge_long = fr, L
        mid, r, t = 23.5, 18.0, 1.15
        spring, foot, out = 37.5, 37.5, ROADWAY + PARAPET[0]
        self.piece("StoneBridge", *(lambda p: (p[0], Y, p[1]))(fr.w(0, mid)))
        gr = lambda a: (lambda c: max(self.g.at(*fr.w(a, c)) - 1.2, foot))
        c0, c1 = -3.5, 48.6
        under_top = 57.45
        arc = [mid + r * math.sin(math.radians(d)) for d in range(-90, 91, 6)]
        cuts = [-3.5, -2, -0.5, 1, 2.5, 4] + arc + [43, 44.5, 46, 47.3, 48.6]
        # the roadway, a little proud of the road where they overlap and sunk into it at its ends
        prof = [(-4.2, Y - 0.06), (-2.6, Y + 0.06), (0, Y + 0.04), (3, Y + 0.03), (15, Y + 0.03), (31, Y + 0.03), (46.5, Y + 0.03)]
        for (p, yp), (q, yq) in zip(prof, prof[1:]):
            at = self.flat(fr, lambda u, p=p, q=q, yp=yp, yq=yq: yp + (yq - yp) * (u - p) / (q - p), 1)
            n = max(1, int((q - p) / 5))
            self.plain("Floor", at, [p + (q - p) * k / n for k in range(n + 1)], -ROADWAY, ROADWAY, MASONRY, 2.2)
            self.solid(fr, -ROADWAY, ROADWAY, (yp - 0.4, yq - 0.4), (yp, yq), p, q)
        for s in (1, -1):
            floor = arcs_floor([(mid, spring, r + t * 0.5)], [(c0, mid - r, gr(s * out)), (mid + r, c1, gr(s * out))])
            self.plain("Masonry", self.side(fr, s * out, s), cuts, floor, under_top, MASONRY)
            for k in range(26):                               # a string course under the parapet
                a, b = c0 + (c1 - c0) * k / 26, c0 + (c1 - c0) * (k + 1) / 26
                self.box("Dressed", fr, *sorted((s * (out - 0.2), s * (out + 0.13))), under_top, under_top + 0.24, a, b, DRESSED, skip=())
            a = sorted((s * ROADWAY, s * out))
            self.plain("Parapet", self.side(fr, s * ROADWAY, -s), [c0 + (c1 - c0) * k / 10 for k in range(11)], Y - 0.3, Y + 0.86, MASONRY)
            self.plain("Parapet", self.side(fr, s * out, s), [c0 + (c1 - c0) * k / 10 for k in range(11)], under_top, Y + 0.86, MASONRY)
            c = c0
            while c < c1 - 0.05:
                n = min(self.rng.uniform(1.3, 2.0), c1 - c)
                n = c1 - c if c1 - c - n < 0.6 else n
                self.box("Parapet", fr, a[0] - 0.07, a[1] + 0.07, Y + 0.86, Y + 1.03 + self.rng.uniform(-0.015, 0.015), c + 0.01, c + n - 0.01, DRESSED, skip=())
                c += n
            self.solid(fr, a[0] - 0.05, a[1] + 0.05, under_top, Y + 1.03, c0, c1)
            for c, wide in ((c0 - 0.1, 0.5), (c1 + 0.05, 0.5)):   # a post closes each end of a parapet
                m = (a[0] + a[1]) / 2
                x, z = fr.w(m, c)
                g = min(self.g.at(x, z), Y) - 1.0
                self.box("Dressed", fr, m - wide, m + wide, g, Y + 1.35, c - wide, c + wide, DRESSED)
                self.box("Dressed", fr, m - wide - 0.08, m + wide + 0.08, Y + 1.35, Y + 1.53, c - wide - 0.08, c + wide + 0.08, DRESSED, skip=())
                self.solid(fr, m - wide, m + wide, g, Y + 1.53, c - wide, c + wide)
        self.ring("Dressed", fr, mid, spring, r, t, -out, out, 31, DRESSED, across=4)
        low = lambda c: min(self.g.at(*fr.w(a, c)) for a in (-out, 0, out)) - 1.2
        self.solid_under(fr, -out, out, cuts, arcs_floor([(mid, spring, r)], [(c0, mid - r, lambda c: max(low(c), foot)), (mid + r, c1, lambda c: max(low(c), foot))]), Y - 0.35)
        # the far older footings the Company built on: bigger, darker, wider than the bridge
        for a, b in ((0.6, mid - r + 1.0), (mid + r - 1.0, 47.2)):
            y0 = self.low(fr, -4.6, 4.6, a - (0.6 if a > 20 else 0), b + (0 if a > 20 else 0.6)) - 1.0
            self.pier("Ancient", fr, -4.0, 4.0, a, b, y0, foot, ANCIENT, batter=0.05, row=(1.3, 2.0), size=(2.2, 4.0), worn=WORN)
            self.ashlar("Ancient", self.flat(fr, foot, 1), a, b, [-4.0, -1.4, 1.4, 4.0], ANCIENT, size=(2, 3))
            self.box("Ancient", fr, -4.25, 4.25, foot - 0.55, foot + 0.02, *((b - 0.4, b + 0.3) if a < 20 else (a - 0.3, a + 0.4)), CUT, skip=())

    # ================================================================================ 2. the gate past the bridge
    def approach(self):
        """From the bridge's far end to the gate: paving over the broken rim, the wall along the drop, a low wall at the rim."""
        _, B, Y = BRIDGE
        fr, road = self.bridge, Frame(B[0], B[1], (0.6, -0.8))
        self.road = road
        ry = lambda t: Y - 0.032 * t
        self.road_y = ry
        self.piece("BridgeApproach", B[0], Y, B[1])
        g = lambda x, z: self.g.at(x, z)
        rows = []
        for c, right in ((46.5, 2.6), (47.8, 2.6)):
            rows.append([(*fr.w(a, c), None) for a in (-2.75, 0.0, right)])
        for t in (3.2, 5.0, 7.0, 9.0, GATE_T + 1.2):
            rows.append([(*road.w(a, t), t) for a in (-2.75, -0.6, 0.5)])
        pts = []
        for k, row in enumerate(rows):
            line = []
            for j, (x, z, t) in enumerate(row):
                y = Y + 0.03 if t is None else ry(t) + 0.03
                if j == 2 and k > 0:
                    y = g(x, z) - 0.06                        # its inner edge dives under the road
                line.append((x, y, z))
            pts.append(line)
        pts[-1] = [(x, min(y, g(x, z) - 0.05) if j else y, z) for j, (x, y, z) in enumerate(pts[-1])]
        for p, q in zip(pts, pts[1:]):
            for j in range(2):
                quad = [p[j], p[j + 1], q[j + 1], q[j]]
                for tri in ((quad[0], quad[1], quad[2]), (quad[0], quad[2], quad[3])):
                    self.poly("Floor", list(tri), [(v[0] / 2.2, v[2] / 2.2) for v in tri], MASONRY, (0, 1, 0))
                corners = [None] * 8
                for i, v in zip((0, 1, 5, 4), quad):
                    corners[i], corners[i | 2] = (v[0], v[1] - 0.5, v[2]), v
                self.shexa(corners)
        # along the drop
        a_in, a_out, t0, t1 = -2.6, -3.2, 0.9, GATE_T - 0.6
        us = [t0 + (t1 - t0) * k / 9 for k in range(10)]
        under = lambda a: (lambda t: self.low(road, a - 0.8, a, t - 0.4, t + 0.4) - 1.2)
        self.plain("Masonry", self.side(road, a_out, -1), us, under(a_out), lambda t: ry(t) + 0.86, MASONRY)
        self.plain("Parapet", self.side(road, a_in, 1), us, lambda t: ry(t) - 0.3, lambda t: ry(t) + 0.86, MASONRY)
        self.solid_under(road, a_out - 0.05, a_in + 0.02, us, under(a_out), lambda t: ry(t) + 1.02)
        for a, b in zip(us, us[1:]):
            self.box("Parapet", road, a_out - 0.07, a_in + 0.07, ry((a + b) / 2) + 0.84, ry((a + b) / 2) + 1.02, a + 0.01, b - 0.01, DRESSED, skip=())
        # the broken rim beside the bridge's parapet: a short low wall, level, and deep
        p0, e = fr.w(ROADWAY + 0.3, 48.9), (-12 / 15.62, -10 / 15.62)
        self.drywall([p0, (-588 + e[0] * 3.6 + e[1] * 1.75, 80 + e[1] * 3.6 - e[0] * 1.75)], 1.05, 0.55, mat=DRESSED, base=Y - 0.1, length=(1.1, 1.6), rows=3, bury=2.6)

    def bridge_gate(self):
        road, ry = self.road, self.road_y
        T, y = GATE_T, self.road_y(GATE_T)
        x, z = road.w(0, T)
        self.piece("BridgeGate", x, y, z)
        front, back, top = T - 0.6, T + 0.45, y + 4.0
        for s in (1, -1):
            a = sorted((s * (GATE_HALF + 0.28), s * (GATE_HALF + 1.35)))
            lo = self.low(road, a[0] - 0.3, a[1] + 0.3, front - 0.3, back + 0.3) - 0.8
            courses = self.rows(lo, top, 0.5, 0.75)
            for at, u0, u1 in ((self.side(road, s * (GATE_HALF + 0.28), -s), front, back), (self.side(road, s * (GATE_HALF + 1.35), s), front, back),
                               (self.end(road, front, -1), a[0], a[1]), (self.end(road, back, 1), a[0], a[1])):
                self.ashlar("Dressed", at, u0, u1, courses, DRESSED, size=(0.6, 1.0), groove=0.025, depth=0.04, jitter=0.012, tile=1.5)
            self.box("Dressed", road, a[0] - 0.12, a[1] + 0.12, top, top + 0.25, front - 0.12, back + 0.12, DRESSED, skip=())
            self.solid(road, a[0], a[1], lo, top + 0.25, front, back)
            # the timber frame
            p = sorted((s * GATE_HALF, s * (GATE_HALF + 0.3)))
            self.box("Frame", road, p[0], p[1], y - 0.6, top + 0.55, T - 0.15, T + 0.15, FRAME, grain=1)
            self.solid(road, p[0], p[1], y - 0.6, top + 0.55, T - 0.15, T + 0.15)
            self.m("Frame").beam(self.P(self._up(road, s * GATE_HALF, y + 2.95, T)), self.P(self._up(road, s * (GATE_HALF - 0.85), y + 3.75, T)), 0.16, 0.16, FRAME)
            # the wing: into the rock on the ledge's side, out over the drop on the other
            stretches = ((GATE_HALF + 1.35, 6.8, 3.7),) if s > 0 else ((GATE_HALF + 1.35, 5.0, 3.7), (5.0, 7.0, 2.9))
            for w0, w1, high in stretches:
                w = sorted((s * w0, s * w1))
                f, b = T - 0.42, T + 0.3
                und = lambda c: (lambda u: min(self.g.at(*road.w(u, c + d)) for d in (-0.5, 0, 0.5)) - 1.0)
                us = [w[0] + (w[1] - w[0]) * k / 6 for k in range(7)]
                self.plain("Masonry", self.end(road, f, -1), us, und(f), y + high, MASONRY)
                self.plain("Masonry", self.end(road, b, 1), us, und(b), y + high, MASONRY)
                low_end = min(und(f)(s * w1), und(b)(s * w1))
                self.plain("Masonry", self.side(road, s * w1, s), [f, b], low_end, y + high, MASONRY)
                lo2 = min(min(und(f)(u), und(b)(u)) for u in us)
                self.solid(road, w[0], w[1], lo2, y + high + 0.16, f - 0.05, b + 0.05)
                n = max(1, int((w[1] - w[0]) / 1.2))
                for k in range(n):
                    self.box("Dressed", road, w[0] + (w[1] - w[0]) * k / n + 0.01, w[0] + (w[1] - w[0]) * (k + 1) / n - 0.01, y + high, y + high + 0.16, f - 0.08, b + 0.08, DRESSED, skip=())
        self.box("Frame", road, -GATE_HALF - 0.75, GATE_HALF + 0.75, y + 3.75, y + 4.05, T - 0.17, T + 0.17, FRAME, grain=0, skip=())
        self.solid(road, -GATE_HALF - 0.75, GATE_HALF + 0.75, y + 3.75, y + 4.05, T - 0.17, T + 0.17)
        self.box("Floor", road, -GATE_HALF, GATE_HALF, y - 0.35, y + 0.03, T - 0.3, T + 0.3, DRESSED)      # a worn sill
        self.solid(road, -GATE_HALF, GATE_HALF, y - 0.35, y + 0.03, T - 0.3, T + 0.3)
        for s, name in ((-1, "Leaf_L"), (1, "Leaf_R")):
            self.leaf("BridgeGate", name, road, s * (GATE_HALF - 0.02), T + 0.3, y + 0.07, -s, GATE_HALF - 0.03, 2.95, "open")

    @staticmethod
    def _up(fr, a, y, c):
        x, z = fr.w(a, c)
        return (x, y, z)

    def leaf(self, piece, name, fr, a, c, y, look, width, height, start):
        """A leaf modelled shut, on its hinge line at its foot: it runs `look` across the frame, its boards on the far side of the hinge
        line, and opens forward (along the frame) by a quarter turn."""
        keep = self.now
        x, z = fr.w(a, c)
        self.piece(piece + "_" + name, x, y, z)
        leaf = self.pieces.pop(self.now["name"])
        n, t = 9, 0.07
        q = lambda s0, s1: sorted((a + look * s0, a + look * s1))
        for k in range(n):
            s0, s1 = 0.01 + (width - 0.01) * k / n, 0.01 + (width - 0.01) * (k + 1) / n
            self.box("Leaf", fr, *q(s0 + 0.003, s1 - 0.003), y + self.rng.uniform(0, 0.02), y + height - self.rng.uniform(0, 0.03), c - t, c, WOOD, grain=1, skip=())
        for h in (0.42, height * 0.5, height - 0.42):         # ledges at the back, straps at the front
            self.box("Leaf", fr, *q(0.05, width - 0.05), y + h - 0.11, y + h + 0.11, c - t - 0.07, c - t, FRAME, grain=0, skip=("c+",))
            self.box("Leaf", fr, *q(0.0, width * 0.86), y + h - 0.045, y + h + 0.045, c, c + 0.014, IRON, skip=("c-",))
        self.m("Leaf").beam(self.P(self._up(fr, a + look * 0.12, y + 0.5, c - t - 0.035)), self.P(self._up(fr, a + look * (width - 0.12), y + height - 0.5, c - t - 0.035)), 0.07, 0.18, FRAME)
        centre = fr.w(a + look * width / 2, c - t / 2 - 0.03)
        shut, opened = math.atan2(fr.ax[0] * look, fr.ax[1] * look), math.atan2(fr.az[0], fr.az[1])
        turn = (math.degrees(opened - shut) + 180.0) % 360.0 - 180.0
        leaf["leaf"] = {"piece": piece, "name": name, "object": piece + "_" + name, "hinge": [round(v, 4) for v in self.o], "closedYaw": 0.0, "openYaw": round(turn, 2), "start": start,
                        "width": round(width, 3), "height": height,
                        "collider": {"centre": [round(centre[0] - self.o[0], 4), round(height / 2, 4), round(centre[1] - self.o[2], 4)], "size": [round(width, 4), height, 0.16], "euler": [0.0, round(fr.yaw, 3), 0.0]}}
        self.leaves.append(leaf)
        self.now, self.o = keep, tuple(keep["position"])

    # ================================================================================ 3. the passage mouth
    def portal(self):
        X, Z, Y = PORTAL
        fr = Frame(X, Z, (-1.0, 0.0))                         # c runs into the rock, a to the north
        self.portal_frame = fr
        self.piece("PassPortal", X, Y, Z)
        H, W, T, y = PORTAL_HALF, TUNNEL_HALF, TUNNEL_LONG, Y + 0.03
        f0, f1, top, head = -0.5, 1.0, Y + 7.9, Y + 3.45
        a0, a1 = -4.4, 4.2
        # the face: dressed stone, an opening for the gate, a blind arch over it
        ring = lambda u: Y + 4.3 + math.sqrt(max(2.55 ** 2 - u * u, 0)) if abs(u) < 2.55 else 1e9
        base = Y - 1.0
        courses = self.rows(base, top, 0.5, 0.8, must=(head, Y + 4.05))
        face = self.end(fr, f0, -1)
        holes = [(-H, H, base, head), (-2.9, 2.9, head, Y + 4.05)]
        low_at = lambda u: self.g.at(*fr.w(u, f0)) - 1.0
        keep = lambda u: min(ring(u), top)
        # outside the blind arch, then the wall set back inside it
        self.ashlar("Dressed", face, a0, -2.55, courses, DRESSED, holes=holes, bottom=low_at, size=(0.8, 1.5), groove=0.03, depth=0.05, jitter=0.02, tile=1.5)
        self.ashlar("Dressed", face, 2.55, a1, courses, DRESSED, holes=holes, bottom=low_at, size=(0.8, 1.5), groove=0.03, depth=0.05, jitter=0.02, tile=1.5)
        self.ashlar("Dressed", face, -2.55, 2.55, courses, DRESSED, holes=holes, bottom=lambda u: ring(u) if ring(u) < 1e8 else top, breaks=(0,), size=(0.8, 1.5), groove=0.03, depth=0.05, jitter=0.02, tile=1.5)
        for s in (1, -1):
            self.ashlar("Dressed", face, *sorted((s * H, s * 2.55)), courses, DRESSED, holes=[h for h in holes if h[2] > base], top=lambda u: head, size=(0.8, 1.5), groove=0.03, depth=0.05, jitter=0.02, tile=1.5)
        self.plain("Masonry", self.end(fr, f0 + 0.3, -1), [-2.55 + 5.1 * k / 12 for k in range(13)], Y + 4.0, keep, MASONRY)
        self.ring("Dressed", fr_side(fr), 0.0, Y + 4.3, 2.3, 0.5, f0 - 0.1, f0 + 0.4, 15, DRESSED, across=1, proud=0.04)
        self.box("Dressed", fr, -2.9, 2.9, head, Y + 4.05, f0 - 0.12, f1, DRESSED, skip=())                    # one great lintel
        self.box("Dressed", fr, a0 - 0.15, a1 + 0.15, top, top + 0.3, f0 - 0.2, f1 + 0.1, DRESSED, skip=())
        for s in (1, -1):                                     # the jambs
            self.ashlar("Dressed", self.side(fr, s * H, -s), f0, f1, self.rows(Y - 0.2, head, 0.5, 0.8), DRESSED, size=(0.7, 1.0), groove=0.025, depth=0.04, jitter=0.012, tile=1.5)
            self.plain("Tunnel", self.end(fr, f1, 1), sorted((s * H, s * W)), Y - 0.2, Y + 2.7, MASONRY)
            self.solid(fr, *sorted((s * H, s * (a1 if s > 0 else -a0))), base, top + 0.3, f0, f1)
            self.box("Dressed", fr, *sorted((s * (H + 0.05), s * (H + 0.75))), Y - 0.6, Y + 0.55, f0 - 0.45, f0 + 0.05, DRESSED)     # guard stones for the carts' hubs
            self.solid(fr, *sorted((s * (H + 0.05), s * (H + 0.75))), Y - 0.6, Y + 0.55, f0 - 0.45, f0)
        self.solid(fr, -H, H, head, top + 0.3, f0, f1)
        for a, s in ((a0, -1), (a1, 1)):
            self.ashlar("Dressed", self.side(fr, a, s), f0, f1, courses, DRESSED, size=(0.7, 1.0), groove=0.03, depth=0.05, jitter=0.02, tile=1.5)
        # the tunnel
        vault = lambda u: Y + 2.7 + math.sqrt(max(W * W - u * u, 0))
        cs = [f1 + (T - f1) * k / 4 for k in range(5)]
        for s in (1, -1):
            self.plain("Tunnel", self.side(fr, s * W, -s), cs, Y - 0.2, Y + 2.7, MASONRY)
            self.solid(fr, *sorted((s * W, s * (W + 0.7))), Y - 0.3, Y + 5.6, f1, T)
        n = 10
        for k in range(n):
            t0, t1 = math.pi * k / n, math.pi * (k + 1) / n
            p, q = (W * math.cos(t0), Y + 2.7 + W * math.sin(t0)), (W * math.cos(t1), Y + 2.7 + W * math.sin(t1))
            for a, b in zip(cs, cs[1:]):
                pts = [self._up(fr, p[0], p[1], a), self._up(fr, p[0], p[1], b), self._up(fr, q[0], q[1], b), self._up(fr, q[0], q[1], a)]
                out = (-(p[0] + q[0]) / 2 * fr.ax[0], -math.sin((t0 + t1) / 2) * W, -(p[0] + q[0]) / 2 * fr.ax[1])
                self.poly("Tunnel", pts, [(a / 2.5, t0 * W / 2.5), (b / 2.5, t0 * W / 2.5), (b / 2.5, t1 * W / 2.5), (a / 2.5, t1 * W / 2.5)], MASONRY, out)
        self.plain("Tunnel", self.end(fr, f1, 1), [-W + 2 * W * k / 10 for k in range(11)], head, vault, MASONRY)
        self.solid(fr, -W, W, Y + 5.02, Y + 5.6, f1, T)
        for a, b in ((-0.75, 0.2), (0.2, 6.0), (6.0, T)):     # paving; its first strip dives under the shelf
            at = self.flat(fr, lambda u, a=a: y if a > 0 else y - 0.09 * (0.2 - u) / 0.95, 1)
            self.plain("Floor", at, [a, b], -H if a < f1 else -W, H if a < f1 else W, MASONRY, 2.2)
        self.plain("Floor", self.flat(fr, y, 1), [f1, 6.0], -W, -H, MASONRY, 2.2)
        self.plain("Floor", self.flat(fr, y, 1), [f1, 6.0], H, W, MASONRY, 2.2)
        self.solid(fr, -W - 0.3, W + 0.3, y - 0.5, y, 0.2, T)
        self.solid(fr, -H, H, y - 0.5, (y - 0.09, y), -0.75, 0.2)
        # the end: a fall of rock against the dark
        self.plain("Dark", self.end(fr, T, -1), [-W, 0, W], Y - 0.2, Y + 5.1, DARK)
        rng = self.rng
        for row in range(6):
            h, n, shift = 0.62 * row, 4 if row % 2 else 5, rng.uniform(-0.15, 0.15)
            for k in range(n):
                a, s = (-W + 2 * W * (k + 0.5) / n) * 0.97 + shift, rng.uniform(1.0, 1.35)
                c = T - 2.45 + h * 0.42 + rng.uniform(-0.15, 0.15)
                self.box("Rocks", fr, max(a - s * 0.6, -W - 0.2), min(a + s * 0.6, W + 0.2), Y + h - 0.25, Y + h + 0.62 * rng.uniform(0.9, 1.25), c - 0.35, c + 1.2, STONE, skip=("c+",), jitter=0.13,
                         tilt=rng.uniform(-0.16, 0.16), turn=rng.uniform(-0.25, 0.25))
        self.solid(fr, -W, W, Y - 0.2, Y + 5.1, T - 1.5, T)
        self.solid(fr, -W, W, Y - 0.2, (Y + 0.6, Y + 3.0), T - 2.7, T - 1.5)
        # over the tunnel where the hillside is still too low, and the wings into the rock
        self.box("Rocks", fr, a0, a1, Y + 5.2, top - 0.1, f1, 4.8, STONE, jitter=0.03, skip=("y-", "c-"))
        self.solid(fr, a0, a1, Y + 5.2, top - 0.1, f1, 4.8)
        self.box("Rocks", fr, a0, -W - 0.05, Y - 3.0, Y + 5.4, f1 - 0.05, 4.6, STONE, jitter=0.02, skip=("y-", "c-"))
        self.solid(fr, a0, -W - 0.05, Y - 3.0, Y + 5.4, f1 - 0.05, 4.6)
        # north: into the hill; south: along the shelf's west edge, which falls away outside, then a wall over the drop
        self.rockwall([(X + 0.1, Z + a1 - 0.4), (X + 0.3, Z + a1 + 1.6), (X + 0.6, Z + a1 + 3.6)], [7.0, 6.4, 8.0], 1.7)
        self.rockwall([(X - 0.95, Z + a0 - 0.3), (X - 1.1, Z + a0 - 1.8), (X - 1.1, Z + a0 - 3.4), (X - 0.9, Z + a0 - 5.2)], [6.0, 4.6, 3.3, 2.2], 1.8)
        self.drywall([(X - 0.5, 154.1), (X + 5.0, 154.0), (X + 12.0, 154.0)], 0.9, 0.6, mat=STONE)
        for s, name in ((-1, "Leaf_L"), (1, "Leaf_R")):
            self.leaf("PassPortal", name, fr, s * (H - 0.03), 0.62, Y + 0.08, -s, H - 0.05, 3.3, "closed")

    def rockwall(self, points, heights, thick):
        """Rough rock along points (x, z): stacked, leaning blocks over a solid that stays inside them. Heights over the ground."""
        rng = self.rng
        for (p, q), (h0, h1) in zip(zip(points, points[1:]), zip(heights, heights[1:])):
            fr = way((p, q))
            L = math.hypot(q[0] - p[0], q[1] - p[1])
            lo = self.low(fr, -thick / 2, thick / 2, -0.2, L + 0.2) - 1.0
            g0, g1 = max(self.g.at(*p), lo + 1), max(self.g.at(*q), lo + 1)
            self.solid(fr, -thick / 2, thick / 2, lo, (g0 + h0, g1 + h1), -0.35, L + 0.35)
            n = max(1, int(round(L / 1.5)))
            for k in range(n):
                c0, c1 = -0.4 + (L + 0.8) * k / n, -0.4 + (L + 0.8) * (k + 1) / n
                e = (c0 + c1) / 2 / L
                y, stop = lo, g0 + (g1 - g0) * e + h0 + (h1 - h0) * e
                while y < stop - 0.1:
                    n_ = rng.uniform(1.1, 1.9)
                    n_ = stop - y if stop - y - n_ < 0.7 else n_
                    w = thick / 2 * rng.uniform(1.03, 1.25)
                    self.box("Rocks", fr, -w, w, y - 0.1, y + n_, c0 - 0.12, c1 + 0.12, STONE, skip=(), jitter=0.07, tilt=rng.uniform(-0.04, 0.04), turn=rng.uniform(-0.1, 0.1))
                    y += n_

    # ================================================================================ 4. the ruins
    def blocks(self, part, fr, a0, a1, c0, c1, y0, top, mat, row=(0.75, 1.05), size=(1.3, 2.3), along=2, holes=(), worn=None, jitter=0.012):
        """A wall of whole blocks: `along` 0 runs across the frame, 2 forward. `top` (function of the way along) breaks it off by steps."""
        rng = self.rng
        s0, s1 = (a0, a1) if along == 0 else (c0, c1)
        most = max(top(s0 + (s1 - s0) * k / 20) for k in range(21))
        courses = self.rows(y0, most, *row, must=[h[k] for h in holes for k in (2, 3)])
        for va, vb in zip(courses, courses[1:]):
            here = [h for h in holes if h[2] < vb - 0.01 and h[3] > va + 0.01]
            stops = sorted({s0, s1, *[u for h in here for u in h[:2]]})
            for s, e in zip(stops, stops[1:]):
                if any(h[0] < (s + e) / 2 < h[1] for h in here):
                    continue
                n = max(1, int(round((e - s) / rng.uniform(*size))))
                cuts = [s] + [s + (e - s) * (k + rng.uniform(-0.2, 0.2)) / n for k in range(1, n)] + [e]
                for a, b in zip(cuts, cuts[1:]):
                    if (va + vb) / 2 > top((a + b) / 2):
                        continue
                    g, j = 0.008, rng.uniform(-jitter, jitter)
                    box = (a + g, b - g, va + g, vb - g, c0 + j, c1 + j) if along == 0 else (a0 + j, a1 + j, va + g, vb - g, a + g, b - g)
                    self.box(part, fr, *box, worn if worn is not None and rng.random() < 0.22 else mat, skip=())
                    self.solid(fr, *((a, b, va, vb, c0, c1) if along == 0 else (a0, a1, va, vb, a, b)))

    def ruins(self):
        W, Y, y = Frame(0.0, 0.0, (0.0, 1.0)), Y_RUIN, Y_RUIN + 0.04
        fr, rng = self.old, self.rng
        steps = lambda pts: (lambda s: next((h for e, h in pts if s <= e), pts[-1][1]))
        base = Y - 0.7

        # the broken arch at the bridge's end
        c0, c1, spring = 80.3, 82.0, Y + 6.6
        self.piece("RuinsArch", *(lambda p: (p[0], Y, p[1]))(fr.w(0, 81.1)))
        for a0, a1, h in ((-4.2, -2.6, Y + 8.4), (2.6, 4.3, Y + 11.6)):
            self.blocks("Stone", fr, a0, a1, c0, c1, base, steps([(1e9, h)]), WORN, row=(0.95, 1.35), size=(1.6, 1.8), worn=CRACKED)
        across = fr_side(fr)
        self.ring("Stone", across, 0.0, spring, 2.6, 1.0, c0 - 0.0, c1 + 0.0, 9, ANCIENT, 0.0, 104.0, across=1, proud=0.05)
        self.ring("Stone", across, 0.0, spring, 2.6, 1.0, c0 - 0.0, c1 + 0.0, 3, ANCIENT, 146.0, 180.0, across=1, proud=0.05)
        self.arch_cap(across, spring, 2.6, 1.0, c0, c1, 0.0, 104.0, 9)
        self.arch_cap(across, spring, 2.6, 1.0, c0, c1, 146.0, 180.0, 3)
        self.box("Stone", fr, 2.6, 3.9, Y + 11.6, Y + 12.5, c0 + 0.1, c1 - 0.3, CRACKED, skip=(), jitter=0.05, tilt=0.05)

        # the hall, open to the sky
        dx0, dx1, dz0, dz1 = DEN
        t = 0.9
        hx0, hx1, hz1 = -678.0, -668.0, 66.0
        zb = dz1 + t                                          # the den's front wall is the hall's back wall
        self.piece("RuinsHall", -673.0, Y, 59.0)
        west = steps([(54.5, Y + 5.2), (57, Y + 4.3), (60, Y + 2.6), (62.5, Y + 3.4), (64.5, Y + 1.8), (99, Y + 3.0)])
        east = steps([(54.5, Y + 3.6), (56.8, Y + 2.6), (58.6, Y + 1.9), (62.4, Y + 1.0), (64.3, Y + 2.7), (99, Y + 3.5)])
        north = steps([(-676.5, Y + 3.0), (-674.5, Y + 4.4), (-670, Y + 3.7), (-668.8, Y + 1.7), (99, Y + 3.5)])
        self.blocks("Stone", W, hx0 - t, hx0, zb, hz1 + t, base, west, WORN, worn=CRACKED)
        self.blocks("Stone", W, hx1, hx1 + t, zb, hz1 + t, base, east, WORN, holes=[(58.6, 61.4, base, Y + 9)], worn=CRACKED)
        self.blocks("Stone", W, hx0, hx1, hz1, hz1 + t, base, north, WORN, along=0, holes=[(-674.6, -671.4, base, Y + 9)], worn=CRACKED)
        for x, z, h in ((-675.7, 55.4, 4.8), (-670.3, 55.4, 2.1), (-675.7, 59.3, 1.1), (-675.7, 63.2, 4.8), (-670.3, 63.2, 3.3)):
            self.pillar(W, x, z, h)
        for x0, x1, z0, z1 in ((-674.8, -671.2, 52.6, 66.4), (-671.2, -667.4, 58.4, 61.6), (-677.8, -674.8, 60.6, 65.6), (-677.6, -674.8, 53.0, 57.0)):
            self.ashlar("Floor", self.flat(W, y - 0.005, 1), z0, z1, [x0 + (x1 - x0) * k / 2 for k in range(3)], ANCIENT, size=(1.4, 2.4), jitter=0.01, groove=0.04, depth=0.09, worn=WORN)
        self.solid(W, -674.8, -671.2, Y - 0.4, y, 52.5, 66.4)
        self.solid(W, -671.2, -667.4, Y - 0.4, y, 58.4, 61.6)
        self.solid(W, -677.8, -674.8, Y - 0.4, y, 60.6, 65.6)
        self.solid(W, -677.6, -674.8, Y - 0.4, y, 53.0, 57.0)
        for x, z, s in ((-669.6, 57.0, 0.9), (-669.0, 64.9, 0.7), (-677.0, 58.3, 0.8), (-664.9, 63.2, 1.1), (-680.6, 61.5, 1.2), (-676.0, 69.4, 0.9)):
            self.box("Stone", W, x - s * 0.75, x + s * 0.75, Y - 0.2, Y + s * 0.62, z - s * 0.5, z + s * 0.5, CRACKED, skip=(), jitter=0.08, tilt=rng.uniform(-0.12, 0.12), turn=rng.uniform(-0.7, 0.7))
            self.solid(W, x - s * 0.6, x + s * 0.6, Y - 0.2, Y + s * 0.58, z - s * 0.5, z + s * 0.5)

        # the den: the one roof left, over the back room
        self.piece("RuinsDen", (dx0 + dx1) / 2, Y, (dz0 + dz1) / 2)
        head, lid = Y + 2.45, Y + 3.5
        wall = steps([(1e9, lid)])
        self.blocks("Stone", W, dx0 - t, dx0, dz0 - t, dz1 + t, base, wall, WORN, worn=CRACKED)
        self.blocks("Stone", W, dx1, dx1 + t, dz0 - t, dz1 + t, base, wall, WORN, worn=CRACKED)
        self.blocks("Stone", W, dx0, dx1, dz0 - t, dz0, base, wall, WORN, along=0, worn=CRACKED)
        back = steps([(-676.8, Y + 6.2), (-674.4, Y + 5.4), (-671.6, Y + 4.6), (99, Y + 3.5)])
        self.blocks("Stone", W, dx0, dx1, dz1, dz1 + t, base, back, WORN, along=0, holes=[(*DEN_DOOR, base, head), (DEN_DOOR[0] - 0.6, DEN_DOOR[1] + 0.6, head, head + 0.75)], worn=CRACKED)
        self.box("Stone", W, DEN_DOOR[0] - 0.6, DEN_DOOR[1] + 0.6, head, head + 0.74, dz1 - 0.08, dz1 + t + 0.1, ANCIENT, skip=())
        self.solid(W, DEN_DOOR[0] - 0.6, DEN_DOOR[1] + 0.6, head, head + 0.75, dz1, dz1 + t)
        x = dx0 - t + 0.1
        for k, wide in enumerate((1.75, 1.7, 1.8, 1.65, 1.6)):
            z1 = dz1 + (t if k > 5 else 0.02)
            z0 = dz0 - t + (0.95 if k == 3 else 0.1)          # one has slid: daylight comes in over the back wall
            self.box("Roof", W, x + 0.015, x + wide - 0.015, lid, lid + 0.55 + rng.uniform(-0.05, 0.05), z0, z1, CRACKED if k == 3 else ANCIENT, skip=())
            self.solid(W, x, x + wide, lid, lid + 0.55, z0, z1)
            x += wide
        self.ashlar("Floor", self.flat(W, y, 1), dz0, dz1 + t, [dx0 + (dx1 - dx0) * k / 4 for k in range(5)], ANCIENT, size=(1.4, 2.4), jitter=0.01, groove=0.04, depth=0.07, worn=WORN)
        self.solid(W, dx0, dx1, Y - 0.4, y, dz0, dz1 + t)

        # slabs left standing, away from the lanes
        self.piece("RuinsSlabs", -673.0, Y, 62.0)
        for x, z, h, w, turn, lean in ((-685.0, 70.5, 4.6, 1.5, 0.3, 0.05), (-687.2, 63.5, 5.6, 1.7, 1.2, -0.04), (-684.0, 56.5, 3.3, 1.4, 0.8, 0.09), (-659.6, 69.5, 4.1, 1.4, -0.4, -0.06),
                                      (-660.6, 52.5, 5.0, 1.6, 0.9, 0.04), (-679.5, 72.8, 2.4, 1.3, -0.2, -0.1)):
            self.box("Stone", W, x - w / 2, x + w / 2, Y - 0.9, Y + h, z - 0.26, z + 0.26, CRACKED if h < 4 else ANCIENT, skip=(), jitter=0.05, tilt=lean, turn=turn)
            f = Frame(x, z, (-math.sin(turn), math.cos(turn)))
            self.solid(f, -w / 2, w / 2, Y - 0.9, Y + h, -0.26, 0.26)

    def arch_cap(self, fr, spring, r, t, a0, a1, th0, th1, n):
        """The outside of a free-standing ring, and its body."""
        for k in range(n):
            q = [math.radians(th0 + (th1 - th0) * (k + e) / n) for e in (0, 1)]
            pts = [self._up(fr, a, spring + (r + t) * math.sin(th), (r + t) * math.cos(th)) for a, th in ((a0, q[0]), (a1, q[0]), (a1, q[1]), (a0, q[1]))]
            m = sum(q) / 2
            self.poly("Stone", pts, [(0, k * 0.4), (0.8, k * 0.4), (0.8, k * 0.4 + 0.5), (0, k * 0.4 + 0.5)], ANCIENT, (fr.az[0] * math.cos(m), math.sin(m), fr.az[1] * math.cos(m)))
            self.shexa([self._up(fr, a1 if i & 1 else a0, spring + (r + t if (i >> 1) & 1 else r) * math.sin(q[(i >> 2) & 1]), (r + t if (i >> 1) & 1 else r) * math.cos(q[(i >> 2) & 1])) for i in range(8)])

    def pillar(self, fr, x, z, h):
        rng, y, w = self.rng, Y_RUIN - 0.4, 0.46
        self.box("Stone", fr, x - 0.62, x + 0.62, y, Y_RUIN + 0.3, z - 0.62, z + 0.62, ANCIENT)
        self.solid(fr, x - 0.62, x + 0.62, y, Y_RUIN + 0.3, z - 0.62, z + 0.62)
        self.solid(fr, x - w, x + w, y, Y_RUIN + h, z - w, z + w)
        y = Y_RUIN + 0.3
        while y < Y_RUIN + h - 0.05:
            n = min(rng.uniform(1.0, 1.5), Y_RUIN + h - y)
            self.box("Stone", fr, x - w, x + w, y + 0.006, y + n - 0.006, z - w, z + w, WORN if rng.random() < 0.6 else CRACKED, skip=(), turn=rng.uniform(-0.05, 0.05))
            y += n
        if h > 4.5:
            self.box("Stone", fr, x - 0.66, x + 0.66, y, y + 0.4, z - 0.6, z + 0.6, ANCIENT, skip=(), turn=rng.uniform(-0.06, 0.06))

    # ================================================================================ 5. the road's walls and the corner
    def walls(self):
        road = [((-590, 86), (-575, 66)), ((-545, 48), (-500, 34)), ((-380, 26), (-342, 26))]

        def edge(seg, t, off):
            f = way(road[seg])
            return f.w(-off, t)
        runs = {"RetainingWall_A": [edge(0, 12.0, 2.85), edge(0, 24.5, 2.85), (edge(0, 24.5, 2.85)[0] + 5.2, edge(0, 24.5, 2.85)[1] - 3.3)],
                "RetainingWall_B": [edge(1, t, 2.85) for t in (13.0, 27.0, 41.0)], "RetainingWall_C": [edge(2, t, 2.85) for t in (13.5, 25.0, 36.5)]}
        for name, pts in runs.items():
            m = pts[len(pts) // 2]
            self.piece(name, m[0], self.g.at(*m), m[1])
            self.drywall(pts, 0.5, 0.45, gaps=0.12)
        y = 48.9
        self.piece("CornerWall", -325.4, y, 34.0)
        for pts in ([(-331.6, 26.55), (-325.75, 26.9), (-325.45, 27.3), (-325.4, 32.9)], [(-325.4, 37.1), (-325.45, 40.6), (-326.0, 41.1), (-328.4, 41.35)]):
            self.drywall(pts, 0.8, 0.5, length=(0.8, 1.4), gaps=0.05)
        self.piece("VistaRock", -323.4, 49.5, 35.0)
        n, top = 11, 49.5
        cx, cz = -323.2, 35.0
        r0 = [2.25 * self.rng.uniform(0.9, 1.08) for _ in range(n)]
        level = lambda k, r, y: (cx + r * r0[k % n] * math.cos(2 * math.pi * k / n), y, cz + r * r0[k % n] * math.sin(2 * math.pi * k / n))
        rings = [(1.0, top), (1.1, top - 0.5), (1.32, top - 2.4), (1.2, top - 4.6), (1.42, top - 7.6), (1.5, top - 9.5)]
        jig = [[self.rng.uniform(-0.16, 0.16) if i else 0.0 for _ in range(n)] for i in range(len(rings))]
        pt = lambda i, k: (lambda p: (p[0], p[1] + jig[i][k % n], p[2]))(level(k, rings[i][0] * (1 + jig[i][k % n] * 0.5), rings[i][1]))
        self.poly("Floor", [pt(0, k) for k in range(n)], [(p[0] / 2, p[2] / 2) for p in (pt(0, k) for k in range(n))], STONE, (0, 1, 0))
        for i in range(len(rings) - 1):
            for k in range(n):
                q = [pt(i, k), pt(i, k + 1), pt(i + 1, k + 1), pt(i + 1, k)]
                m = 2 * math.pi * (k + 0.5) / n
                out = (math.cos(m), 0.05, math.sin(m))
                for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
                    self.poly("Rock", list(tri), [(k * 0.65 + (0 if p in (q[0], q[3]) else 0.65), p[1] / 2) for p in tri], STONE, out)
                a, b = (cx, q[0][1], cz), (cx, q[3][1], cz)
                self.shexa([b, q[3], (cx, max(q[0][1], q[1][1]), cz), q[0], b, q[2], (cx, max(q[0][1], q[1][1]), cz), q[1]])
        W = Frame(0.0, 0.0, (0.0, 1.0))
        rows = [(x, h, 33.5 - 0.3 * k, 36.5 + 0.3 * k) for k, (x, h) in enumerate(((-328.0, y - 0.05), (-325.55, top), (-324.6, top)))]     # the tongue up from the shelf
        for (xa, ya, a0, a1), (xb, yb, b0, b1) in zip(rows, rows[1:]):
            q = [self._up(W, xa, ya, a0), self._up(W, xa, ya, a1), self._up(W, xb, yb, b1), self._up(W, xb, yb, b0)]
            self.poly("Floor", q, [(v[0] / 2, v[2] / 2) for v in q], STONE, (0, 1, 0))
            low = [(v[0], y - 0.9, v[2]) for v in q]
            for i, j, o in ((0, 3, -1), (1, 2, 1)):
                quad = [q[i], q[j], low[j], low[i]]
                self.poly("Rock", quad, [(v[0] / 2, v[1] / 2) for v in quad], STONE, (0, 0, o))
            self.shexa([low[0], low[3], q[0], q[3], low[1], low[2], q[1], q[2]])
        self.piece("StoneSeat", -327.2, y, 30.3)
        self.box("Seat", W, -327.45, -326.95, y + 0.36, y + 0.48, 29.4, 31.2, DRESSED, skip=())
        self.box("Seat", W, -327.4, -327.02, y - 0.2, y + 0.36, 29.55, 29.9, WORN)
        self.box("Seat", W, -327.4, -327.02, y - 0.2, y + 0.36, 30.7, 31.05, WORN)
        self.solid(W, -327.45, -326.95, y - 0.2, y + 0.48, 29.4, 31.2)

    # ------------------------------------------------------------------------------------------------
    def build(self):
        self.stone_bridge()
        self.approach()
        self.bridge_gate()
        self.portal()
        _R["build"](self, ROCK, FRESH)
        self.ruins()
        self.walls()

    def ways(self):
        """What the check walks: (x, z, about how high) along each way."""
        f, r, p = self.bridge, self.road, self.portal_frame
        P = lambda fr, a, h, c: [round(v, 3) for v in self._up(fr, a, h, c)]
        return {
            "stoneBridge": [P(f, 0, 58.1, -8), P(f, 0, 58, 47.5), P(r, 0, 57.9, 3), P(r, 0, 57.6, GATE_T), P(r, 0, 57.2, 22)],
            **{k: [[round(v, 3) for v in q] for q in line] for k, line in _R["ways"]().items()},
            "vistaRock": [[-331, 48.8, 34.9], [-326.7, 48.9, 35.0], [-324.6, 49.5, 35.0], [-322.4, 49.5, 35.0]],
            "portalInside": [P(p, 0, 64, -5), P(p, 0, 64, 0), P(p, 0, 64, 7.4)],
        }


def fr_side(fr):
    """The same place looked at across: its `c` is the frame's a, its `a` the frame's c (for an arch that spans the way)."""
    turned = Frame(fr.o[0], fr.o[1], fr.ax)
    turned.ax = fr.az
    turned.rx = fr.az
    return turned


def materials():
    out = []
    for name, tint in SLOTS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = m.node_tree.nodes.get("Principled BSDF")
        b.inputs["Base Color"].default_value = (*tint, 1.0)
        b.inputs["Roughness"].default_value = 0.9
        out.append(m)
    return out


def main():
    p = Pass()
    p.build()
    out = os.path.dirname(_HERE)
    col = bpy.data.collections.new(NAME)
    bpy.context.scene.collection.children.link(col)
    mats, objects, triangles, solid = materials(), [], {}, 0

    def emit(name, mesh):
        nonlocal solid
        mesh.mats = [k - MASONRY for k in mesh.mats]
        used = sorted(set(mesh.mats))
        mesh.mats = [used.index(k) for k in mesh.mats]        # an object carries only the slots it uses
        o = mesh.to_object(name, [mats[k] for k in used], col)
        if any(k + MASONRY in (ROCK, FRESH) for k in used):
            o.data.set_sharp_from_angle(angle=math.radians(38))
        objects.append(o)
        if name.endswith("_" + SOLID):
            solid += mesh.triangles()
        else:
            triangles[name] = mesh.triangles()

    for piece in p.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if mesh.faces:
                emit(piece["name"] + "_" + part, mesh)
                listed.append({"object": piece["name"] + "_" + part, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "walk"})
        piece["meshes"] = listed
    leaves = []
    for leaf in p.leaves:
        emit(leaf["leaf"]["object"], leaf["meshes"]["Leaf"])
        leaves.append(leaf["leaf"])
    export(objects, os.path.join(out, NAME + ".fbx"))
    road = p.road
    parts = {"version": 1, "total": sum(triangles.values()), "solidTriangles": solid, "triangles": triangles, "slots": [s for s, _ in SLOTS],
             "holes": [list(h) for h in HOLES], "leaves": leaves, "pieces": list(p.pieces.values()), "ways": p.ways(),
             "gates": {"BridgeGate": {"centre": [round(v, 3) for v in p._up(road, 0, p.road_y(GATE_T), GATE_T)], "forward": [0.6, 0.0, -0.8], "clear": 2 * GATE_HALF},
                       "PassPortal": {"centre": list(PORTAL[:1]) + [PORTAL[2], PORTAL[1]], "forward": [-1.0, 0.0, 0.0], "clear": 2 * PORTAL_HALF}}}
    with open(os.path.join(out, NAME + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = NAME + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, NAME + ".blend"), set(objects) | set(mats), fake_user=True)
    by = {}
    for k, v in triangles.items():
        by[k.rsplit("_", 1)[0]] = by.get(k.rsplit("_", 1)[0], 0) + v
    return {"pieces": len(p.pieces), "total": parts["total"], "solid": solid, "by": by}


if __name__ == "__main__":
    print("mountain pass:", main())
