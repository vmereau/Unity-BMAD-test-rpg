"""What the four farm sites share (tithe barn, working yard, manager's house, fields): their material slots, the shapes of a
farm at harvest (sheaves, stooks, thatch, wattle, grain bins, scythes, a harvest cart) and the writing of a site's files.

    _LIB = runpy.run_path(os.path.join(_HERE, "farm_lib.py"), run_name="farm_lib")
    Farm, run = _LIB["Farm"], _LIB["run"]
    class Barn(Farm): def build(self): ...
    run(Barn, "TitheBarn", __file__)

The helpers come from the garrison's script, loaded as a library, which loads the forge's, the Stoneworks', the fishery's and the
warehouse's (Camp/CLAUDE.md -> One wood, by construction). The Ga_* slots are the garrison's, the Fa_* slots the farm's
(FarmBuilder.Slots), the In_* slots the interior kit's.

Frame (every farm prefab's): the world's axes and origin, so a piece's position in the parts file is its place in the world. Every
piece is modelled round its own origin: a building's on its floor, the rest on the captured ground (farm_ground.json).
"""
import json
import math
import os
import runpy
import sys

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_GARRISON = runpy.run_path(os.path.join(_MODELS, "garrison", "Source~", "build_garrison.py"), run_name="garrison_lib")
Garrison, Stoneworks, Frame, _Meshes = (_GARRISON[n] for n in ("Garrison", "Stoneworks", "Frame", "_Meshes"))
norm, export, to_blender, Ground, _garrison_slots = (_GARRISON[n] for n in ("norm", "export", "to_blender", "Ground", "slots"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, COAL, CLOTH, LOG, TIP, STRAW, CANVAS, LINEN = range(15)
OWN_SLOTS = (("Fa_Thatch", (0.4, 0.36, 0.28, 1.0)), ("Fa_Sheaf", (0.75, 0.6, 0.3, 1.0)), ("Fa_Grain", (0.8, 0.62, 0.3, 1.0)),
             ("Fa_Earth", (0.3, 0.22, 0.15, 1.0)), ("Fa_Dung", (0.16, 0.11, 0.07, 1.0)), ("Fa_Hay", (0.5, 0.48, 0.26, 1.0)),
             ("Fa_Wheat", (0.8, 0.65, 0.3, 1.0)), ("Fa_Barley", (0.72, 0.62, 0.36, 1.0)), ("Fa_Oats", (0.62, 0.6, 0.36, 1.0)),
             ("Fa_Leaf", (0.2, 0.32, 0.12, 1.0)), ("Fa_Clay", (0.45, 0.3, 0.22, 1.0)),
             ("Fa_Litter", (0.72, 0.6, 0.36, 1.0)), ("Fa_Fringe", (0.5, 0.45, 0.35, 1.0)))
THATCH, SHEAF, GRAIN, EARTH, DUNG, HAY, WHEAT, BARLEY, OATS, LEAF, CLAY, LITTER, FRINGE = range(15, 28)
_DRESSING = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
Room = _DRESSING["Room"]
SiteDressing, IN = _DRESSING["bind"](first=28, centre=(0.0, 0.0), lib=_GARRISON)

NOT_WALKABLE = ("Roof", "Thatch", "Props", "Furniture", "Logs", "Sheaves", "Hay", "Grain", "Wattle", "Hedge", "Sacks")
IGNORED = ("Iron", "Rope", "Straw", "Cloth", "Under", "Marks", "Hang", "LeafW", "LeafE", "LoadS", "LoadN", "BarShut", "BarOpen", "Crop", "Litter", "Fringe")   # the rest is baked as it is


def slots():
    out = _garrison_slots()
    for name, tint in OWN_SLOTS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Roughness"].default_value = 0.9
            bsdf.inputs["Base Color"].default_value = tint
        out.append(m)
    return out + SiteDressing.materials(bpy)


class Farm(SiteDressing, Garrison):
    SEED = 41

    def __init__(self):
        Stoneworks.__init__(self, self.SEED)
        self.containers, self.split, self.restricted, self.doors, self.plots = [], {}, [], [], {}
        self.g = Ground(os.path.join(_HERE, "farm_ground.json"))

    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        if name in self.pieces:
            raise RuntimeError("two pieces called '%s'" % name)
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx, 4), round(base, 4), round(wz, 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "ladders": [], "lamps": [],
                   "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def plot(self, feature, x, z):
        """The place the layout must still give `feature`: the model was built for it."""
        self.plots[feature] = [x, z]

    def area(self, area, name, piece, box, hours=None):
        self.restricted.append({"area": area, "name": name, "piece": piece, "box": [round(v, 3) for v in box], "hours": hours})

    # -- faces -------------------------------------------------------------------------------------
    def quad(self, m, pts, uv, mat, away=None, smooth=True, both=False):
        """A face of prefab-frame points, wound to look away from the point `away` (or up without one)."""
        base = len(m.verts)
        m.verts.extend(to_blender(p) for p in pts)
        idx, uv = list(range(base, base + len(pts))), list(uv)
        p = [m.verts[i] for i in idx[:3]]
        u, v = [p[1][i] - p[0][i] for i in range(3)], [p[2][i] - p[0][i] for i in range(3)]
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        look = (0.0, 0.0, 1.0) if away is None else [p[0][i] - to_blender(away)[i] for i in range(3)]
        if sum(n[i] * look[i] for i in range(3)) < 0.0:
            idx.reverse(), uv.reverse()
        m.faces.append(idx), m.uvs.append(uv), m.mats.append(mat), m.smooth.append(smooth)
        if both:
            m.verts.extend(to_blender(q) for q in pts)
            m.faces.append([i + len(pts) for i in reversed(idx)]), m.uvs.append(uv[::-1]), m.mats.append(mat), m.smooth.append(smooth)

    def skin(self, m, grid, mat, away, uv, closed=False):
        """A smooth surface through rows of points (shared corners, so its shading runs on), looking away from `away`; `uv(row, column)`."""
        rows, cols = len(grid), len(grid[0])
        base = len(m.verts)
        for row in grid:
            m.verts.extend(to_blender(p) for p in row)
        far = to_blender(away)
        for r in range(rows - 1):
            for c in range(cols if closed else cols - 1):
                cells = ((r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c))
                idx = [base + i * cols + j % cols for i, j in cells]
                p = [m.verts[i] for i in idx]
                u, v = [p[2][i] - p[0][i] for i in range(3)], [p[3][i] - p[1][i] for i in range(3)]
                n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
                q = [uv(i, j) for i, j in cells]
                if sum(n[i] * (p[0][i] - far[i]) for i in range(3)) < 0.0:
                    idx.reverse(), q.reverse()
                m.faces.append(idx), m.uvs.append(q), m.mats.append(mat), m.smooth.append(True)

    def flat(self, m, x0, x1, z0, z1, y, mat, tile=2.0, bumps=0.0, step=1.2):
        """Level ground of a room: earth or trodden straw, seen from above only."""
        nx, nz = max(1, int(round((x1 - x0) / step))), max(1, int(round((z1 - z0) / step)))
        rng = self.rng
        grid = [[(x0 + (x1 - x0) * i / nx, y + (rng.uniform(-bumps, bumps) if 0 < i < nx and 0 < j < nz else 0.0), z0 + (z1 - z0) * j / nz) for i in range(nx + 1)] for j in range(nz + 1)]
        self.skin(m, grid, mat, (0.0, y - 500.0, 0.0), lambda r, c: (grid[r][c][0] / tile, grid[r][c][2] / tile))

    # -- the harvest -------------------------------------------------------------------------------
    def sheaf(self, m, f, length=1.05, r=0.17, mat=SHEAF, sides=7, open_=1.0, ears=None):
        """A bound sheaf in frame `f`: its butts at the origin, its ears up the frame's y. `ears`: the crop whose cut-out cards
        stand out of its top (WHEAT, BARLEY, OATS), for one that is seen from near."""
        rng = self.rng
        shape = ((0.0, 1.0), (0.24, 0.9), (0.44, 0.66), (0.51, 0.66), (0.78, 0.98), (1.0, 1.22 * open_))
        turn = rng.random()
        grid = []
        for i, (t, w) in enumerate(shape):
            row = []
            for k in range(sides):
                a = 2.0 * math.pi * (k + turn) / sides
                q = r * w * rng.uniform(0.9, 1.1)
                up = t * length + (rng.uniform(-0.09, 0.05) if i == len(shape) - 1 else 0.0)
                row.append(f.pt(q * math.cos(a), up, q * math.sin(a)))
            grid.append(row)
        mid, shift = f.pt(0.0, length * 0.5, 0.0), rng.random()
        v = lambda t: 0.4 + 0.54 * t
        for i in range(len(shape) - 1):
            band = i == 2
            t0, t1 = shape[i][0], shape[i + 1][0]
            for k in range(sides):
                n = (k + 1) % sides
                u0, u1 = shift + k * 0.16, shift + (k + 1) * 0.16
                self._side(m, (grid[i][k], grid[i][n], grid[i + 1][n], grid[i + 1][k]),
                           ((u0, v(t0)), (u1, v(t0)), (u1, v(t1)), (u0, v(t1))), ROPE if band else mat, mid)
        for ring, y, sink in ((grid[0], 0.0, 0.0), (grid[-1], length, -0.12)):          # the butts, and the ears round a hollow
            c = f.pt(0.0, y + sink, 0.0)
            far = f.pt(0.0, y + (5.0 if y == 0.0 else -5.0), 0.0)
            for k in range(sides):
                n = (k + 1) % sides
                self._side(m, (ring[k], ring[n], c), ((shift + k * 0.11, 0.92), (shift + k * 0.11 + 0.11, 0.92), (shift + k * 0.11 + 0.05, 0.7)), mat, far)

        if ears is not None:
            crop, w = self.m("Crop"), r * 2.5
            for k in range(3):
                a = math.pi * (k + turn) / 3.0
                c, d, u = math.cos(a) * w, math.sin(a) * w, rng.random()
                lo, hi = length * 0.62, length * 1.12
                crop.verts.extend(to_blender(f.pt(*q)) for q in ((-c * 0.55, lo, -d * 0.55), (c * 0.55, lo, d * 0.55), (c, hi, d), (-c, hi, -d)))
                n = len(crop.verts) - 4
                crop.faces.append([n, n + 1, n + 2, n + 3]), crop.uvs.append([(u, 0.45), (u + 0.5, 0.45), (u + 0.6, 0.93), (u - 0.1, 0.93)])
                crop.mats.append(ears), crop.smooth.append(False)

    def _side(self, m, pts, uv, mat, away):
        self.quad(m, pts, uv, mat, away, smooth=True)

    def stook(self, name, x, z, yaw, pairs=4, mat=SHEAF, part="Sheaves", ears=WHEAT):
        """Sheaves stood up in two leaning rows to dry, ears together."""
        m, rng = self.m(part), self.rng
        f = Frame((x, self.gl(x, z), z), yaw)
        for i in range(pairs):
            along = (i - (pairs - 1) * 0.5) * 0.34
            for s in (-1, 1):
                p = f.pt(along + rng.uniform(-0.04, 0.04), 0.0, s * 0.36)
                g = Frame((p[0], self.gl(p[0], p[2]) - 0.02, p[2]), yaw + rng.uniform(-8.0, 8.0), pitch=-s * rng.uniform(17.0, 22.0), roll=rng.uniform(-4.0, 4.0))
                self.sheaf(m, g, rng.uniform(1.0, 1.15), 0.15, mat, ears=ears)
        half = pairs * 0.17 + 0.05
        self.turned(name, f.pt(0.0, 0.45, 0.0), (half * 2.0, 0.9, 0.62), (0.0, yaw, 0.0))
        self._p["notWalkable"].append(self._box(name, f.pt(0.0, 0.45, 0.0), (half * 2.0 + 0.1, 1.6, 0.9), (0.0, yaw, 0.0)))

    def litter(self, x, z, rx, rz, level=None, lift=0.02):
        """Loose straw lying flat: one cut-out picture, on a floor at `level` or draped on the ground."""
        m, rng = self.m("Litter"), self.rng
        n, a = (1 if level is not None else max(2, int(round(max(rx, rz) * 2.0 / 0.6)))), rng.uniform(0.0, 6.283)
        lift += rng.uniform(0.0, 0.008)
        flip = rng.random() < 0.5
        grid = []
        for j in range(n + 1):
            row = []
            for i in range(n + 1):
                p, q = (2.0 * i / n - 1.0) * rx, (2.0 * j / n - 1.0) * rz
                px, pz = x + p * math.cos(a * 0.06) - q * math.sin(a * 0.06), z + p * math.sin(a * 0.06) + q * math.cos(a * 0.06)
                row.append((px, (self.gl(px, pz) if level is None else level) + lift, pz))
            grid.append(row)
        self.skin(m, grid, LITTER, (x, -500.0, z), lambda i, j: (((n - j) if flip else j) / n, i / n))

    def blades(self, x, y, z, rx, rz, n=0, **kw):
        """The library's loose straws are too coarse on a harvest floor: a drift of litter instead."""
        self.litter(x, z, rx * 1.15, rz * 1.15, level=y)

    def heap(self, m, x, z, rx, rz, h, mat, level=None, rings=5, sides=14, tile=1.1, power=1.3, rough=0.06):
        """A soft heap (grain, hay, dung) on the ground or on `level`, thrown up in the middle, its foot running out."""
        rng = self.rng
        lift = self.gl if level is None else (lambda px, pz: level)
        edge = [rng.uniform(0.88, 1.1) for _ in range(sides)]
        grid = [[(x, lift(x, z) + h, z)] * sides]
        for i in range(1, rings + 1):
            t = i / rings
            row = []
            for k in range(sides):
                a = 2.0 * math.pi * k / sides
                px, pz = x + rx * t * edge[k] * math.cos(a), z + rz * t * edge[k] * math.sin(a)
                row.append((px, lift(px, pz) + (-0.03 if i == rings else h * (1.0 - t ** power) * rng.uniform(1.0 - rough, 1.0 + rough)), pz))
            grid.append(row)
        s = lambda i, j: ((grid[i][j % sides][0] + grid[i][j % sides][1] * 0.6) / tile, (grid[i][j % sides][2] + grid[i][j % sides][1] * 0.4) / tile)
        uv = s
        if mat in (STRAW, SHEAF, HAY):                                               # inside the full part of the hay texture
            fold = lambda q: 0.4 + 0.54 * abs(((q / 0.54) % 2.0) - 1.0)
            uv = lambda i, j: (s(i, j)[0], fold(s(i, j)[1]))
        self.skin(m, grid, mat, (x, lift(x, z) - 50.0, z), uv, closed=True)

    def bin(self, name, x0, x1, z0, z1, h, fill, y=0.0, open_side=None):
        """A boarded grain bin between corner posts, `fill` high with grain (None: empty)."""
        furn, rng = self.m("Furniture"), self.rng
        for x in (x0, x1):
            for z in (z0, z1):
                furn.box((x - 0.05, y, z - 0.05), (x + 0.05, y + h + 0.05, z + 0.05), 1, FRAME, skip=((1, 0),))
        for y0, y1 in furn.rows(y + 0.02, y + h, 0.17):
            for z in (z0, z1):
                furn.box((x0 + 0.04, y0 + 0.003, z - 0.02), (x1 - 0.04, y1 - 0.003, z + 0.02), 0, WOOD)
            for x in (x0, x1):
                furn.box((x - 0.02, y0 + 0.003, z0 + 0.04), (x + 0.02, y1 - 0.003, z1 - 0.04), 2, WOOD)
        if fill:
            m = self.m("Grain")
            nx, nz = 5, 4
            cx, cz = rng.uniform(0.35, 0.65), rng.uniform(0.35, 0.65)
            grid = [[(x0 + 0.02 + (x1 - x0 - 0.04) * i / nx, y + fill + 0.16 * (1.0 - min(1.0, 1.6 * math.hypot(i / nx - cx, j / nz - cz))) + rng.uniform(-0.012, 0.012),
                      z0 + 0.02 + (z1 - z0 - 0.04) * j / nz) for i in range(nx + 1)] for j in range(nz + 1)]
            self.skin(m, grid, GRAIN, (0.0, -500.0, 0.0), lambda r, c: (grid[r][c][0] / 0.8, grid[r][c][2] / 0.8))
        self.solid(name, (x0 - 0.05, y, z0 - 0.05), (x1 + 0.05, y + h, z1 + 0.05), block=0.05)

    # -- thatch, poles and wattle ------------------------------------------------------------------
    def thatch(self, ridge, c0, peak, tan, side, r0, r1, length, thick=0.24, name=None, ends=(True, True), step=0.7, tile=1.6):
        """One thatched slope, as `slope`: a thick soft skin over the rafters, its eave cut round and ragged, its underside straw.
        `peak` is the underside at the ridge."""
        m, rng = self.m("Thatch"), self.rng
        t = math.atan(tan)
        C, S = math.cos(t), math.sin(t)
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        nr, ns = max(2, int(round((r1 - r0) / step))), max(3, int(round(length / C / step)))
        total = length / C
        sag = [rng.uniform(-0.035, 0.035) for _ in range(nr + 1)]
        droop = [rng.uniform(-0.05, 0.07) for _ in range(nr + 1)]

        def pt(s, lift, r):
            return P(c0 + side * (C * s + S * lift), peak - S * s + C * lift, r)
        courses = max(2, int(round(total / 0.62)))
        fringe, mid = self.m("Fringe"), pt(total * 0.5, -40.0, (r0 + r1) * 0.5)
        u = lambda k: (r0 + (r1 - r0) * k / nr) / tile
        for c in range(courses):                                                          # laid from the eave up, each course proud of the one under it
            s0, s1 = total * c / courses, total * (c + 1) / courses
            last = c == courses - 1
            lo = [thick * 0.72 + sag[k] * 0.5 + rng.uniform(-0.012, 0.012) for k in range(nr + 1)]
            hi = [thick * 1.08 + sag[k] + rng.uniform(-0.025, 0.03) for k in range(nr + 1)]
            end = [s1 + (droop[k] if last else rng.uniform(-0.05, 0.05)) for k in range(nr + 1)]
            row = lambda s, h, dr=0.0: [pt((s[k] if isinstance(s, list) else s) + dr, h[k] if isinstance(h, list) else h, r0 + (r1 - r0) * k / nr) for k in range(nr + 1)]
            half = [(s0 + e) * 0.5 for e in end]
            rows = [row(s0, lo), row(half, [(p + q) * 0.5 + 0.025 for p, q in zip(lo, hi)]), row(end, hi)]
            shift = c * 0.37
            self.skin(m, rows, THATCH, mid, lambda i, k: (u(k) + shift, -(s0 + (s1 - s0) * (0.0, 0.5, 1.0)[i]) / tile))
            lip = [rows[2], row(end, [0.0] * (nr + 1) if last else [h - 0.13 for h in hi], -0.06)]   # its cut edge, which looks down the slope
            self.skin(m, lip, THATCH, pt(-30.0, 0.0, (r0 + r1) * 0.5), lambda i, k: (u(k) + shift, -(s1 + 0.1 * i) / tile))
            self.skin(fringe, [row([e - 0.16 for e in end], [h + 0.012 for h in hi]), row([e + 0.17 for e in end], [h - (0.12 if last else 0.05) for h in hi])], FRINGE, mid,
                      lambda i, k: ((r0 + (r1 - r0) * k / nr) / 1.3 + shift, 0.98 - 0.96 * i))
        low = [[pt(total * i / ns, 0.0, r0 + (r1 - r0) * k / nr) for k in range(nr + 1)] for i in range(ns + 1)]
        self.skin(m, low, THATCH, pt(total * 0.5, 40.0, (r0 + r1) * 0.5), lambda i, k: (u(k), -total * i / ns / tile))
        for on, r, away in ((ends[0], r0, r1), (ends[1], r1, r0)):                         # the cut ends up the gables
            if on:
                self.skin(m, [[pt(total * i / ns, thick * 0.95, r) for i in range(ns + 1)], [pt(total * i / ns, 0.0, r) for i in range(ns + 1)]], THATCH,
                          pt(total * 0.5, 0.0, away), lambda i, j: (total * j / ns / tile, 0.12 * i))
        if name:
            self.pitched(name, ridge, c0, peak + thick * 0.6, tan, side, r0, r1, length)

    def thatch_cone(self, x, z, eave, peak, radius, courses=6, sides=26, thick=0.26, tile=1.6, name=None, rag=0.05, inner=0.0):
        """A round thatched roof over (x, z): `eave` and `peak` are its underside's heights at `radius` and at the middle."""
        m, fringe, rng = self.m("Thatch"), self.m("Fringe"), self.rng
        tan = (peak - eave) / radius
        C, S = math.cos(math.atan(tan)), math.sin(math.atan(tan))
        away = (x, eave - 60.0, z)

        def ring(r, lift, jag=0.0):
            out = []
            for k in range(sides):
                a, q = 2.0 * math.pi * k / sides, max(0.02, r + (rng.uniform(-jag, jag) if jag else 0.0))
                out.append((x + (q + S * lift) * math.cos(a), peak - q * tan + C * lift, z + (q + S * lift) * math.sin(a)))
            return out
        for c in range(courses):
            q0, q1 = radius * c / courses, radius * (c + 1) / courses
            last = c == courses - 1
            around = max(2, int(round(2.0 * math.pi * q1 / tile)))
            rows = [ring(q0, thick * 0.7), ring((q0 + q1) * 0.5, thick * 0.95, rag * 0.4), ring(q1, thick * 1.1, rag)]
            lip = [(p[0] * 0.985 + x * 0.015, p[1] - (thick * 1.1 if last else 0.14), p[2] * 0.985 + z * 0.015) for p in rows[2]]
            uv = lambda i, k: (k * around / sides + c * 0.37, -(q0 + (q1 - q0) * (0.0, 0.5, 1.0)[i]) / C / tile)
            self.skin(m, rows, THATCH, away, uv, closed=True)
            self.skin(m, [rows[2], lip], THATCH, (x, rows[2][0][1] - 0.05, z), lambda i, k: (k * around / sides + c * 0.37, -(q1 + 0.1 * i) / C / tile), closed=True)
            hang = [[(p[0] - (p[0] - x) / q1 * 0.14, p[1] + 0.14 * tan + 0.012, p[2] - (p[2] - z) / q1 * 0.14) for p in rows[2]],
                    [(p[0] + (p[0] - x) / q1 * 0.15, p[1] - 0.15 * tan - (0.1 if last else 0.045), p[2] + (p[2] - z) / q1 * 0.15) for p in rows[2]]]
            turns = max(2, int(round(2.0 * math.pi * q1 / 1.3)))
            self.skin(fringe, hang, FRINGE, away, lambda i, k: (k * turns / sides + c * 0.23, 0.98 - 0.96 * i), closed=True)
        under = [ring(radius * i / 3.0, 0.0) for i in range(4)] if inner == 0.0 else [ring(inner, 0.0), ring(radius, 0.0)]
        self.skin(m, under, THATCH, (x, peak + 60.0, z), lambda i, k: (k * 12.0 / sides, i * 0.9), closed=True)
        if name:                                                                           # eight sloped boxes and a cap
            w = 2.0 * radius * math.tan(math.pi / 8.0)
            for k in range(8):
                a = 360.0 * k / 8.0
                r = radius * 0.5
                rad = math.radians(a)
                self.turned("%s_%d" % (name, k), (x + r * math.sin(rad), (eave + peak) * 0.5 + thick * 0.5, z + r * math.cos(rad)), (w * 0.62, thick, radius / C), (math.degrees(math.atan(tan)), a, 0.0))

    def thatch_ridge(self, ridge, c0, peak, tan, r0, r1, thick=0.24, wide=0.42):
        """The ridge: a saddle of straw pegged down with crossed hazel rods."""
        m, rope, rng = self.m("Thatch"), self.m("Frame"), self.rng
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        n = max(2, int((r1 - r0) / 0.7))
        C = math.cos(math.atan(tan))
        up = thick / C + 0.05
        rows = []
        for k in range(n + 1):
            r = r0 - 0.03 + (r1 - r0 + 0.06) * k / n
            bump = rng.uniform(-0.015, 0.02)
            rows.append([P(c0 + c, peak + up + bump - abs(c) * tan - (0.0 if abs(c) > 0.01 else 0.05) + e, r) for c, e in ((-wide, -0.06), (-wide * 0.96, 0.02), (-wide * 0.5, 0.03), (0.0, 0.03), (wide * 0.5, 0.03), (wide * 0.96, 0.02), (wide, -0.06))])
        self.skin(m, rows, THATCH, P(c0, peak - 30.0, (r0 + r1) * 0.5), lambda i, j: (i * 0.45, j * 0.2))
        for k in range(n):
            a, b = r0 + (r1 - r0) * k / n, r0 + (r1 - r0) * (k + 1) / n
            for s in (-1, 1):
                for c, d in ((wide * 0.35, wide * 0.85), (wide * 0.85, wide * 0.35)):
                    rope.beam(P(c0 + s * c, peak + up + 0.045 - c * tan, a), P(c0 + s * d, peak + up + 0.045 - d * tan, b), 0.022, 0.018, FRAME)

    def pole(self, m, a, b, r=0.055, mat=LOG, sides=7, rings=4, wobble=0.014):
        """A bark-on pole."""
        m.log(a, b, r, mat, sides=sides, rings=rings, wobble=wobble)

    def wattle(self, a, b, height, foot=None, part="Wattle", rods=None, gap=0.5, name=None, tilt=0.0, daub=False, thick=0.05):
        """A woven hurdle from a to b (x, z): stakes, and rods in and out between them. `foot`: the height of the ground along (default: the ground)."""
        m, rng = self.m(part), self.rng
        dx, dz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dz)
        ux, uz = dx / ln, dz / ln
        n = max(1, int(round(ln / gap)))
        foot = foot or (lambda x, z: self.gl(x, z))
        base = [foot(a[0] + dx * i / n, a[1] + dz * i / n) for i in range(n + 1)]
        at = lambda i, out, y: (a[0] + dx * i / n - uz * (out + tilt * y), base[i] + y, a[1] + dz * i / n + ux * (out + tilt * y))
        for i in range(n + 1):
            m.log(at(i, 0.0, -0.15), at(i, rng.uniform(-0.02, 0.02), height + rng.uniform(0.03, 0.16)), 0.022, FRAME, sides=5, rings=2, wobble=0.0)
        rods = rods or max(3, int(height / 0.14))
        for k in range(rods):
            y0 = height * k / rods
            y1 = y0 + height / rods * 1.12
            row = rng.randrange(10) / 10.0 + 0.05
            pts = []
            for i in range(n + 1):
                s = thick if (i + k) % 2 else -thick
                j = rng.uniform(-0.012, 0.012)
                pts.append((at(i, s, y0 + j), at(i, s * 0.8, y1 + j)))
            for i in range(n):
                q = [pts[i][0], pts[i + 1][0], pts[i + 1][1], pts[i][1]]
                u0, u1 = i * gap / 2.0 + k * 0.37, (i + 1) * gap / 2.0 + k * 0.37
                self.quad(m, q, ((u0, row - 0.035), (u1, row - 0.035), (u1, row + 0.035), (u0, row + 0.035)), WOOD if (k * 7 + i) % 5 else FRAME,
                          (q[0][0] - uz * 50.0, 0.0, q[0][2] + ux * 50.0), smooth=False, both=True)
        if name:
            for lo in range(0, n, 6):
                hi = min(n, lo + 6)
                p, q = at(lo, 0.0, 0.0), at(hi, 0.0, 0.0)
                y0, y1 = min(base[lo:hi + 1]), max(base[lo:hi + 1])
                c = ((p[0] + q[0]) * 0.5, (y0 + y1 + height) * 0.5, (p[2] + q[2]) * 0.5)
                yaw = -math.degrees(math.atan2(uz, ux))
                size = (ln * (hi - lo) / n, y1 - y0 + height, 0.12)
                self._p["colliders"].append(self._box("%s_%d" % (name, lo // 6), c, size, (0.0, yaw, 0.0)))
                self._p["notWalkable"].append(self._box("%s_%d" % (name, lo // 6), c, (size[0], size[1] + 0.8, 0.2), (0.0, yaw, 0.0)))

    # -- tools and carts ---------------------------------------------------------------------------
    def scythe(self, m, iron, f, length=1.55):
        """A scythe in frame `f`: the snath up its y from the origin, the blade at its foot running along x."""
        pts = [(0.0, 0.0, 0.0), (0.03, length * 0.35, 0.05), (-0.02, length * 0.7, 0.03), (0.0, length, -0.04)]
        for a, b in zip(pts, pts[1:]):
            f.log(m, a, b, 0.019, WOOD, sides=6, rings=2, wobble=0.0)
        for y, z in ((length * 0.5, 0.05), (length * 0.88, -0.01)):
            f.log(m, (0.0, y, z), (0.0, y + 0.02, z + 0.16), 0.013, FRAME, sides=5, rings=2, wobble=0.0)
        blade = [(0.0, 0.02, 0.05), (0.2, 0.035, 0.045), (0.42, 0.03, 0.03), (0.62, 0.0, 0.0)]
        for (a, b) in zip(blade, blade[1:]):
            f.beam(iron, a, b, 0.05 * (1.0 - a[0] * 0.9), 0.006, IRON, up=(0.0, 0.0, 1.0), extend=0.01)

    def fork(self, m, a, b, tines=2):
        """A wooden pitchfork from its foot `a` to its tines at `b`."""
        d = norm([b[i] - a[i] for i in range(3)])
        side = norm((d[2] + 1e-4, 0.0, -d[0] + 1e-4)) if abs(d[1]) > 0.98 else norm((-d[2], 0.0, d[0]))
        neck = [a[i] + (b[i] - a[i]) * 0.8 for i in range(3)]
        m.log(a, neck, 0.018, WOOD, sides=6, rings=3, wobble=0.004)
        for k in range(tines):
            s = (k - (tines - 1) * 0.5) * 0.13
            m.log(neck, [b[i] + side[i] * s for i in range(3)], 0.011, WOOD, sides=5, rings=3, wobble=0.0)

    def harvest_cart(self, m, f, load=0, sheaves=None, wheels=0.62):
        """A two-wheeled ox cart in frame `f` (origin on the axle's middle, pole toward +z): plank bed, open ladder sides, `load` sheaves."""
        L, W = 1.45, 0.72
        for x0, x1 in m.rows(-W, W, 0.17):
            f.box(m, (x0 + 0.003, 0.12, -L), (x1 - 0.003, 0.16, L), 2, WOOD)
        for s in (-1, 1):
            f.box(m, (s * (W - 0.06) - 0.05, 0.02, -L - 0.12), (s * (W - 0.06) + 0.05, 0.12, L + 0.12), 2, FRAME)
            for z in (-L + 0.06, -L * 0.36, L * 0.36, L - 0.06):
                f.beam(m, (s * (W - 0.02), 0.1, z), (s * (W + 0.14), 0.82, z), 0.05, 0.05, FRAME, up=(0.0, 0.0, 1.0))
            for t in (0.42, 0.95):
                x = W - 0.02 + 0.16 * t
                f.beam(m, (s * x, 0.1 + 0.72 * t, -L), (s * x, 0.1 + 0.72 * t, L), 0.045, 0.06, FRAME)
            self.wheel(m, f, (s * (W + 0.18), 0.0, 0.0), radius=wheels)
        for z in (-L - 0.06, L + 0.06):                                                    # the end frames
            for s in (-1, 1):
                f.beam(m, (s * W * 0.8, 0.12, z), (s * W * 0.9, 0.98, z * 1.05), 0.05, 0.05, FRAME, up=(0.0, 0.0, 1.0))
            f.beam(m, (-W * 0.92, 0.92, z * 1.05), (W * 0.92, 0.92, z * 1.05), 0.05, 0.05, FRAME)
        f.log(m, (-W - 0.27, 0.0, 0.0), (W + 0.27, 0.0, 0.0), 0.055, FRAME, sides=6, rings=2, wobble=0.0)
        f.beam(m, (0.0, 0.05, L), (0.0, -0.04, L + 2.3), 0.09, 0.09, FRAME)                 # the draught pole
        f.box(m, (-0.5, -0.02, L + 2.05), (0.5, 0.06, L + 2.13), 0, FRAME)
        straw, rng, n = sheaves, self.rng, 0
        for layer in range(4):
            for k in range(5 - layer // 2):
                for s in (-1, 1):
                    if n >= load:
                        return
                    x = s * (1.02 - layer * 0.03)
                    z = (k - (4 - layer // 2) * 0.5) * 0.56 + rng.uniform(-0.05, 0.05)
                    g = f.sub((x, 0.33 + layer * 0.26, z), yaw=rng.uniform(-7.0, 7.0), roll=s * 86.0 + rng.uniform(-5.0, 5.0))
                    self.sheaf(straw, g, 1.0, 0.18)
                    n += 1


def run(site_class, name, script):
    """Builds the site and writes ../<name>.fbx, ../<name>.json and <name>.blend beside the script (or into the folder after `--`)."""
    out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None
    source = _HERE if out is None else out
    out = os.path.dirname(_HERE) if out is None else out
    site = site_class()
    site.build()
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in site.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            obj = piece["name"] + "_" + part
            meshes[obj] = mesh
            listed.append({"object": obj, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        piece["meshes"] = listed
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
    mats = slots()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    lit = (WHEAT, BARLEY, OATS, LITTER, LEAF)                                                # cut-outs are lit from above, not card by card
    for o in objects:
        me = o.data
        if any(p.material_index in lit for p in me.polygons):
            normals = [tuple(n.vector) for n in me.corner_normals]
            for p in me.polygons:
                if p.material_index in lit:
                    for k in p.loop_indices:
                        normals[k] = (0.0, 0.0, 1.0)
            me.normals_split_custom_set(normals)
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    parts = {"version": 1, "plots": site.plots, "triangles": triangles, "total": sum(triangles.values()), "pieces": list(site.pieces.values()),
             "anchors": site.anchors, "restricted": site.restricted, "doors": site.doors, "containers": site.containers}
    # written out in full first, so nothing can fail between the FBX and its parts file: the two must never be a version apart
    text = json.dumps(parts, indent=1)
    export(objects, os.path.join(out, name + ".fbx"))
    with open(os.path.join(out, name + ".json"), "w") as f:
        f.write(text)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(source, name + ".blend"), set(objects) | set(mats), fake_user=True)
    print("%s:" % name, json.dumps(per_piece), "total", parts["total"])
    print("largest parts:", sorted(triangles.items(), key=lambda p: -p[1])[:14])
    return parts
