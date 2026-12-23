"""Area 1 fort walls: the stone curtain wall with its wall-walk, the keep, three low open-backed towers, the cart
gatehouse, the postern bridge, two stairs and the breach, built piece by piece.

Run in Blender (5.x):  blender -b -P build_fort_walls.py
or from a session:      runpy.run_path(r"...\\build_fort_walls.py", run_name="__main__")

Reads   fort_ground.json (Tools/World/Capture Fort Ground: world heights of the hill) and the layout's fort lines
        (docs/World/Areas/area-001/layout.json: fort-wall-north / -east / -west, hill-palisade, fort-tower,
        fort-cart-gate).
Writes  ../FortWalls.fbx, ../FortWalls.json (pieces with their meshes, colliders, Not Walkable volumes, lanterns,
        lights and windows; the lines the model stands on; the anchors FortWallsBuilder and the tests read) and
        FortWalls.blend (the built objects only: this script is the source).

The mesh helpers, the timber and iron materials and the FBX export are the warehouse's: this script loads
../../../../Camp/models/warehouse/Source~/build_warehouse.py as a library. The stone is its own: Ft_* materials,
mapped in Unity to M_Fort_* (FortWallsBuilder.OwnMaterials). The keep, the underkeep and their furniture are fort_keep.py's. Masonry is mapped continuously along a wall
(MASONRY_TILE metres per tile, as make_fort_textures.py), so courses run on from stretch to stretch.

Frame: the prefab's is the world's, its origin at CENTRE on the plateau (BASE). Every piece stands unturned, its
origin on the plateau at a point of its own; its geometry is written in world coordinates and moved there. Sizes
the game depends on are the constants of the first block. Look: Camp/FORT_WALLS_CONCEPTS.md.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))


def _find_up(start, name):
    d = start
    while True:
        if os.path.isdir(os.path.join(d, name)) or os.path.isfile(os.path.join(d, name)):
            return os.path.join(d, name)
        up = os.path.dirname(d)
        if up == d:
            return None
        d = up


_ASSETS = _find_up(_HERE, "Assets")
_LIB = runpy.run_path(os.path.join(_ASSETS, "_Game", "Art", "Environment", "Camp", "models", "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
Mesh, norm, cross, materials, export, to_blender, _normal = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender", "_normal"))
WOOD, FRAME, SHINGLE, IRON, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "IRON", "ROPE", "TAR", "TARP"))
SACK = ROPE                          # sacking: the rope's straw colour
OLD, NEW, DRESSED, DRESSED_NEW, ANCIENT, BAND, DARK, WORN = range(len(_LIB["MATERIALS"]), len(_LIB["MATERIALS"]) + 8)
OWN = (("Ft_Old", (0.36, 0.37, 0.37, 1.0)), ("Ft_New", (0.5, 0.46, 0.38, 1.0)), ("Ft_Dressed", (0.36, 0.37, 0.37, 1.0)),
       ("Ft_DressedNew", (0.52, 0.48, 0.4, 1.0)), ("Ft_Ancient", (0.2, 0.24, 0.3, 1.0)), ("Ft_Band", (0.16, 0.19, 0.25, 1.0)),
       ("Ft_Dark", (0.02, 0.02, 0.02, 1.0)), ("Ft_Worn", (0.3, 0.32, 0.34, 1.0)))
NEW, DRESSED_NEW = OLD, DRESSED      # one stone all round (user, 2026-12-15); the paler back of artwork C4 is dropped
_LIB["TILE_OF"].update({DRESSED: 1.5, DRESSED_NEW: 1.5, ANCIENT: 2.0, BAND: 2.5, DARK: 1.0, WORN: 2.0})   # box projection, metres per tile
MASONRY_TILE = 2.5

# --- Build brief ----------------------------------------------------------------------------------
CENTRE = (25.0, -52.0)               # world x, z of the prefab's origin: the plateau's middle
BASE = 10.0                          # the plateau
WALK = 14.5                          # the wall-walk
HALF = 0.9                           # the curtain wall is 1.8 m thick
PARAPET = (0.45, 0.9)                # across the wall: its inner and outer face (1.3 m of walk is left)
PARAPET_TOP = 15.4
MERLON_TOP = 16.3
MERLON = 0.95
MERLON_STEP = 1.9
RAIL_AT = -0.82                      # the inner pole rail, across the wall
RAIL_TOP = 15.45
BASE_TOP_OLD = 11.5                  # the ancient base under the older walls: 1.5 m shows inside the bailey
BASE_TOP_NEW = BASE_TOP_OLD          # the back has the same base as the rest (user, 2026-12-15: one stone, one base all round)
BREACH_BASE = 10.0                   # in the breach the base is broken down to the plateau, so the stubs stay two low steps
BASE_PROUD = 0.18
COURSE = 0.5                         # an ancient course
BURY = 0.6
KEEP_HALF = 4.0                      # its rooms, floors and openings: fort_keep.py
KEEP_FLOOR = 24.8
KEEP_TOP = 25.7                      # its parapet; merlons to 26.6 (landmark L1's height)
KEEP_MERLON = 26.6
KEEP_GALLERY = 1.3                   # the plank walk round the keep's bailey corner
TOWER_HALF = 2.5
TOWER_OUT = 1.2                      # a tower's centre stands this far outside the line
TOWER_WALL_TOP = 17.6
TOWER_MERLON = 18.5
TOWER_DECK = 17.5
TOWER_AT = {"Tower_NE": (47.5, -36.5), "Tower_SE": (43.6, -65.0), "Tower_S": (26.0, -69.5)}
GATE_HALF = 2.75                     # the passage is 5.5 m wide
GATE_PIER = 2.5                      # a pier, along the gate line
GATE_DEPTH = 2.1
GATE_JOIN_BODY = 1.6       # the last back stretch's body stops this far along: inside the pier, 0.3 m short of the passage
GATE_JOIN_RAIL = 1.05      # the back walk's rail runs this far along the last stretch, to the platform rail's start                     # half the gatehouse's depth
GATE_HEAD = 13.4                     # underside of the lintel beams
GATE_PLINTH = 11.0
GATE_WALL_TOP = 17.2
POSTERN_ENDS = ((19.2, -35.0), (26.6, -33.4))   # the two wall ends the timber gallery joins
STEP = (0.25, 0.42, 1.4)             # a stair step: rise, going, width
STEPS = 18
STAIR_WEST = (1.1, -46.5)            # foot of the west stair (its middle), climbing north
STAIR_SOUTH_TOP = 28.94              # world x where the south stair reaches the walk, climbing west
LANDING = 1.44
BREACH = (48.8, -45.4, -40.6)        # world x, z from, z to
BREACH_LOW = 10.5                    # the lowest stub: two steps under 0.3 m from the bailey (the rubble's box tops at 10.25), under the scaffold's first deck
HOARDING = 1                         # the north line's segment that carries the timber hoarding

# --- Construction ---------------------------------------------------------------------------------
NOT_WALKABLE = ("Parapet", "Timber", "Tower", "Roof", "Rubble", "Doors", "Furniture", "Cloth")
IGNORED = ("Iron", "Joists", "Gate", "Marks", "Straw", "Hang")          # Joists: timber right under a walked deck (a Not Walkable modifier there would cut the deck in the bake)


class Ground:
    def __init__(self, path):
        with open(path) as f:
            d = json.load(f)
        self.h, self.x0, self.z0, self.step, self.columns, self.rows = d["heights"], d["minX"], d["minZ"], d["step"], d["columns"], d["rows"]

    def at(self, x, z):
        fx, fz = (x - self.x0) / self.step, (z - self.z0) / self.step
        if not (0.0 <= fx <= self.columns - 1 and 0.0 <= fz <= self.rows - 1):
            raise ValueError("ground asked at (%.2f, %.2f), outside the capture: widen the grid in FortWallsBuilder" % (x, z))
        ix, iz = min(int(fx), self.columns - 2), min(int(fz), self.rows - 2)
        tx, tz = fx - ix, fz - iz
        a = self.h[iz][ix] * (1 - tx) + self.h[iz][ix + 1] * tx
        b = self.h[iz + 1][ix] * (1 - tx) + self.h[iz + 1][ix + 1] * tx
        return a * (1 - tz) + b * tz

    def low(self, points):
        return min(self.at(x, z) for x, z in points)


class Frame:
    """A level frame in the world: origin (x, z), `az` its outward unit direction, `ax` to its right as Unity turns
    it (yaw = atan2(az.x, az.z)). A wall line whose outward side is on the right of its direction asks for
    `flip`: `ax` then runs along the line (a mirrored frame), while `rx` stays the true right for box axes."""

    def __init__(self, x, z, az, flip=False):
        l = math.hypot(az[0], az[1])
        self.o = (x, z)
        self.az = (az[0] / l, az[1] / l)
        self.rx = (self.az[1], -self.az[0])
        self.ax = (-self.rx[0], -self.rx[1]) if flip else self.rx
        self.yaw = math.degrees(math.atan2(self.az[0], self.az[1]))

    def w(self, a, c):
        return (self.o[0] + self.ax[0] * a + self.az[0] * c, self.o[1] + self.ax[1] * a + self.az[1] * c)

    def local(self, x, z):
        dx, dz = x - self.o[0], z - self.o[1]
        return (dx * self.ax[0] + dz * self.ax[1], dx * self.az[0] + dz * self.az[1])


class Line:
    """A wall line: plan points, each segment's direction and outward normal, each vertex's mitre."""

    def __init__(self, points, free_start=False, free_end=False):
        self.p = [tuple(q) for q in points]
        n = len(self.p) - 1
        self.d, self.n, self.len, self.s = [], [], [], [0.0]
        for i in range(n):
            dx, dz = self.p[i + 1][0] - self.p[i][0], self.p[i + 1][1] - self.p[i][1]
            l = math.hypot(dx, dz)
            self.d.append((dx / l, dz / l))
            self.len.append(l)
            self.s.append(self.s[-1] + l)
        votes = sum(1 if (d[1] * ((a[0] + b[0]) * 0.5 - CENTRE[0]) - d[0] * ((a[1] + b[1]) * 0.5 - CENTRE[1])) > 0 else -1
                    for d, a, b in zip(self.d, self.p, self.p[1:]))
        side = 1.0 if votes >= 0 else -1.0
        self.side = side
        self.n = [(d[1] * side, -d[0] * side) for d in self.d]
        self.m = []
        for j in range(n + 1):
            if j == 0:
                self.m.append(self.n[0])
            elif j == n:
                self.m.append(self.n[-1])
            else:
                a, b = self.n[j - 1], self.n[j]
                k = max(1.0 + a[0] * b[0] + a[1] * b[1], 0.45)
                self.m.append(((a[0] + b[0]) / k, (a[1] + b[1]) / k))

    def shift(self, i, end):
        """How far along segment i a mitred corner lies from the square foot, per metre across."""
        m = self.m[i + (1 if end else 0)]
        return m[0] * self.d[i][0] + m[1] * self.d[i][1]

    def on(self, i, t, c):
        """The point at distance t along segment i, c across (mitred at the segment's own ends)."""
        if t <= 1e-6:
            return (self.p[i][0] + self.m[i][0] * c, self.p[i][1] + self.m[i][1] * c)
        if t >= self.len[i] - 1e-6:
            return (self.p[i + 1][0] + self.m[i + 1][0] * c, self.p[i + 1][1] + self.m[i + 1][1] * c)
        return (self.p[i][0] + self.d[i][0] * t + self.n[i][0] * c, self.p[i][1] + self.d[i][1] * t + self.n[i][1] * c)

    def square(self, i, t, c):
        return (self.p[i][0] + self.d[i][0] * t + self.n[i][0] * c, self.p[i][1] + self.d[i][1] * t + self.n[i][1] * c)

    def frame(self, i, t=0.0):
        x, z = self.square(i, t, 0.0)
        return Frame(x, z, self.n[i], flip=self.side > 0)

    def vertex(self, point):
        for j, q in enumerate(self.p):
            if math.hypot(q[0] - point[0], q[1] - point[1]) < 0.05:
                return j
        raise ValueError("no vertex at %s" % (point,))


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


_KEEP = runpy.run_path(os.path.join(_HERE, "fort_keep.py"), init_globals={n: globals()[n] for n in (
    "Frame", "WOOD", "FRAME", "IRON", "TAR", "TARP", "SACK", "OLD", "DRESSED", "WORN", "DARK", "MASONRY_TILE", "HALF", "WALK", "BURY",
    "KEEP_HALF", "KEEP_FLOOR", "KEEP_TOP", "KEEP_MERLON", "KEEP_GALLERY", "MERLON", "MERLON_STEP")}, run_name="fort_keep")


SEED = 83                            # the walls' jitter; the keep and the underkeep have their own (see build)


class Fort(_KEEP["KeepRooms"]):
    def __init__(self, ground, layout):
        self.rng = random.Random(SEED)
        self.ground = ground
        self.pieces = {}
        self._piece = None
        self.o, self.o_y = (0.0, 0.0), BASE
        self.restricted = []                 # boxes of the Company's own ground, world (fort_keep.py)
        self.anchors = {}
        north, east, west, hill = (layout[k] for k in ("fort-wall-north", "fort-wall-east", "fort-wall-west", "hill-palisade"))
        self.tower_at, self.gate_at = layout["fort-tower"], layout["fort-cart-gate"]
        b0, b1 = (BREACH[0], BREACH[2]), (BREACH[0], BREACH[1])
        cut = next(j for j, q in enumerate(hill) if q[1] < b0[1] - 0.01 and abs(q[0] - BREACH[0]) < 0.01)   # first point south of the breach
        if not (abs(hill[cut - 1][0] - BREACH[0]) < 0.01 and hill[cut - 1][1] > b0[1] and hill[cut][1] < b1[1]):
            raise ValueError("the breach does not lie on one straight stretch of hill-palisade")
        if math.hypot(east[-1][0] - hill[0][0], east[-1][1] - hill[0][1]) > 0.05:
            raise ValueError("fort-wall-east no longer ends where hill-palisade starts")
        self.north = Line(list(north) + [POSTERN_ENDS[0]], free_end=True)
        self.west = Line(west)
        self.east = Line([POSTERN_ENDS[1]] + list(east) + list(hill[1:cut]) + [b0], free_start=True, free_end=True)
        self.back = Line([b1] + list(hill[cut:]), free_start=True)
        self.old_east = len(east)            # segments 0 .. old_east - 1 of `east` are the older masonry
        self.lines = {"fort-wall-north": self.north.p, "fort-wall-west": self.west.p, "fort-wall-east": self.east.p[:len(east) + 1],
                      "hill-palisade": [hill[0]] + self.east.p[len(east) + 1:] + self.back.p}

    def resume(self, words):
        """The jitter goes on from a fixed place of the seed's stream, whatever the pieces before it drew: a change to the
        keep must not reshuffle every stone of the fort."""
        self.rng.seed(SEED)
        for _ in range(words):
            self.rng.getrandbits(32)

    # ---- pieces and the parts file ----------------------------------------------------------------
    parts = property(lambda self: self._piece["meshes"])

    def piece(self, name, wx, wz, y=BASE):
        """Starts a piece, its origin on the plateau (or at world `y`: a floor of the keep)."""
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        self.o, self.o_y = (wx, wz), y
        self._piece = {"name": name, "position": [round(wx - CENTRE[0], 4), round(y - BASE, 4), round(wz - CENTRE[1], 4)], "yaw": 0.0, "walk": [], "colliders": [],
                       "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "windows": [], "ladders": [], "links": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece

    def end_piece(self):
        self._piece = None

    def P(self, x, y, z):
        """A world point in the current piece's frame."""
        return [x - self.o[0], y - self.o_y, z - self.o[1]]

    def V(self, v):
        return (v[0], 0.0, v[1])

    def collider(self, name, fr, a0, a1, y0, y1, c0, c1, lst="colliders", pitch=0.0):
        x, z = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        self._piece[lst].append({"name": name, "centre": [round(v, 4) for v in self.P(x, (y0 + y1) * 0.5, z)],
                                 "size": [round(abs(a1 - a0), 4), round(abs(y1 - y0), 4), round(abs(c1 - c0), 4)],
                                 "euler": [round(pitch, 3), round(fr.yaw, 3), 0.0]})

    def light(self, name, x, y, z):
        self._piece["lights"].append({"name": name, "position": [round(v, 3) for v in self.P(x, y, z)]})

    def lantern(self, name, x, y, z, out, all_hours=False):
        """A kit lantern lit at night, or at every hour where no daylight comes."""
        self._piece["lanterns"].append({"name": name, "position": [round(v, 3) for v in self.P(x, y, z)], "out": [round(out[0], 3), 0.0, round(out[1], 3)],
                                        **({"allHours": True} if all_hours else {})})

    # ---- stone ------------------------------------------------------------------------------------
    def quad(self, mesh, pts, uvs, mat, inside):
        base = len(mesh.verts)
        mesh.verts.extend(to_blender(self.P(*p)) for p in pts)
        idx = list(range(base, base + len(pts)))
        pb = [mesh.verts[i] for i in idx]
        n = _normal(pb[0], pb[1], pb[2])
        c = to_blender(self.P(*inside))
        mid = [sum(q[k] for q in pb) / len(pb) for k in range(3)]
        uvs = list(uvs)
        if sum(n[k] * (mid[k] - c[k]) for k in range(3)) < 0:
            idx.reverse()
            uvs.reverse()
        mesh.faces.append(idx)
        mesh.uvs.append(uvs)
        mesh.mats.append(mat)
        mesh.smooth.append(False)

    def mbox(self, mesh, fr, a0, a1, y0, y1, c0, c1, mat, skip=("y-",), tile=MASONRY_TILE):
        """A box of a frame, mapped continuously from the world (so neighbours share their courses)."""
        ua, uc = fr.o[0] * fr.ax[0] + fr.o[1] * fr.ax[1], fr.o[0] * fr.az[0] + fr.o[1] * fr.az[1]
        ix, iz = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        inside = (ix, (y0 + y1) * 0.5, iz)

        def pt(a, y, c):
            x, z = fr.w(a, c)
            return (x, y, z)
        faces = {"a-": [(a0, y0, c0), (a0, y0, c1), (a0, y1, c1), (a0, y1, c0)], "a+": [(a1, y0, c0), (a1, y0, c1), (a1, y1, c1), (a1, y1, c0)],
                 "c-": [(a0, y0, c0), (a1, y0, c0), (a1, y1, c0), (a0, y1, c0)], "c+": [(a0, y0, c1), (a1, y0, c1), (a1, y1, c1), (a0, y1, c1)],
                 "y-": [(a0, y0, c0), (a1, y0, c0), (a1, y0, c1), (a0, y0, c1)], "y+": [(a0, y1, c0), (a1, y1, c0), (a1, y1, c1), (a0, y1, c1)]}
        for key, corners in faces.items():
            if key in skip:
                continue
            if key[0] == "a":
                uv = [((c + uc) / tile, y / tile) for a, y, c in corners]
            elif key[0] == "c":
                uv = [((a + ua) / tile, y / tile) for a, y, c in corners]
            else:
                uv = [((a + ua) / tile, (c + uc) / tile) for a, y, c in corners]
            self.quad(mesh, [pt(*q) for q in corners], uv, mat, inside)

    def strip(self, mesh, line, i, t0, t1, c0, c1, y0, y1, mat, faces=("out", "in", "top"), tile=MASONRY_TILE):
        """A length of wall along segment i, between c0 (inner) and c1 (outer) across it, mitred at the segment's ends."""
        q = {(t, c): line.on(i, t, c) for t in (t0, t1) for c in (c0, c1)}
        u0, u1 = (line.s[i] + t0) / tile, (line.s[i] + t1) / tile
        mx, mz = line.square(i, (t0 + t1) * 0.5, (c0 + c1) * 0.5)
        inside = (mx, (y0 + y1) * 0.5, mz)

        def pt(t, c, y):
            return (q[(t, c)][0], y, q[(t, c)][1])
        if "out" in faces:
            self.quad(mesh, [pt(t0, c1, y0), pt(t1, c1, y0), pt(t1, c1, y1), pt(t0, c1, y1)], [(u0, y0 / tile), (u1, y0 / tile), (u1, y1 / tile), (u0, y1 / tile)], mat, inside)
        if "in" in faces:
            self.quad(mesh, [pt(t0, c0, y0), pt(t1, c0, y0), pt(t1, c0, y1), pt(t0, c0, y1)], [(u0, y0 / tile), (u1, y0 / tile), (u1, y1 / tile), (u0, y1 / tile)], mat, inside)
        for key, y in (("top", y1), ("bot", y0)):
            if key in faces:
                self.quad(mesh, [pt(t0, c0, y), pt(t1, c0, y), pt(t1, c1, y), pt(t0, c1, y)], [(u0, c0 / tile), (u1, c0 / tile), (u1, c1 / tile), (u0, c1 / tile)], mat, inside)
        for key, t in (("start", t0), ("end", t1)):
            if key in faces:
                self.quad(mesh, [pt(t, c0, y0), pt(t, c1, y0), pt(t, c1, y1), pt(t, c0, y1)], [(c0 / tile, y0 / tile), (c1 / tile, y0 / tile), (c1 / tile, y1 / tile), (c0 / tile, y1 / tile)], mat, inside)

    def block(self, mesh, fr, a0, a1, y0, y1, c0, c1, mat, skip=(), jitter=0.0):
        """One dressed or ancient block (box-projected, its own offset): `skip` as the library's (axis, 0 | 1)."""
        x, z = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        mesh.framed(self.P(x, (y0 + y1) * 0.5, z), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az),
                    (abs(a1 - a0) * 0.5, abs(y1 - y0) * 0.5, abs(c1 - c0) * 0.5), 0, mat, skip=skip, mode="stone", jitter=jitter)

    def courses(self, mesh, fr, a0, a1, y_top, y_bot, c_face, out, band_row=1, depth=0.14, clip=None):
        """Ancient blocks on a face: rows of COURSE from y_top down past y_bot, the face at c_face looking along
        `out` (+1 / -1 across the frame). One row carries the band of signs. `clip`: nothing is built before that a."""
        rng = self.rng
        row, y = 0, y_top
        while y > y_bot + 0.05:
            a = a0
            while a < a1 - 0.05:
                n = rng.uniform(0.9, 1.7)
                if a1 - (a + n) < 0.6:
                    n = a1 - a
                d = rng.uniform(-0.012, 0.012)
                c_in, c_out = c_face - out * depth, c_face + out * d
                from_a = a if clip is None else max(a, clip)
                if from_a > a + n - 0.05:
                    a += n
                    continue
                self.block(mesh, fr, from_a + 0.008, a + n - 0.008, y - COURSE + 0.008, y - 0.008, min(c_in, c_out), max(c_in, c_out),
                           BAND if row == band_row else ANCIENT, skip=((2, 0 if out > 0 else 1),))
                a += n
            y -= COURSE
            row += 1

    def quoins(self, mesh, fr, a, c, sa, sc, y0, y1, mat, proud=0.035):
        """Corner stones at (a, c) of a frame, the body lying toward -sa along and -sc across."""
        y, k = y0, 0
        while y < y1 - 0.1:
            h = min(self.rng.uniform(0.3, 0.38), y1 - y)
            la, lc = (0.72, 0.42) if k % 2 == 0 else (0.42, 0.72)
            self.block(mesh, fr, a - sa * la, a + sa * proud, y + 0.006, y + h - 0.006, c - sc * lc, c + sc * proud, mat)
            y += h
            k += 1

    def merlons(self, mesh, fr, a0, a1, c0, c1, y0, y1, mat, cap):
        """Merlons spread over a run of parapet, each with a worn cap."""
        run = a1 - a0
        if run < MERLON:
            return
        n = max(1, int((run + (MERLON_STEP - MERLON)) / MERLON_STEP))
        gap = (run - n * MERLON) / n
        for k in range(n):
            s = a0 + gap * 0.5 + k * (MERLON + gap)
            self.mbox(mesh, fr, s, s + MERLON, y0, y1 - 0.1, c0, c1, mat, skip=("y-", "y+"))
            self.block(mesh, fr, s - 0.03, s + MERLON + 0.03, y1 - 0.1, y1, c0 - 0.03, c1 + 0.03, cap)

    # ---- timber -----------------------------------------------------------------------------------
    def log(self, mesh, a, b, radius, mat=FRAME, sides=6, rings=2):
        mesh.log(self.P(*a), self.P(*b), radius, mat, sides=sides, rings=rings, wobble=0.0)

    def timber(self, mesh, fr, a0, a1, y0, y1, c0, c1, grain, mat=WOOD, skip=()):
        """A squared timber or a board of a frame: grain 0 along, 1 up, 2 across."""
        x, z = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        mesh.framed(self.P(x, (y0 + y1) * 0.5, z), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az),
                    (abs(a1 - a0) * 0.5, abs(y1 - y0) * 0.5, abs(c1 - c0) * 0.5), grain, mat, skip=skip)

    def boards(self, mesh, fr, a0, a1, y0, y1, c0, c1, along=True, mat=WOOD, width=0.2):
        """Boards laid side by side: each runs across the frame (`along` False) or along it, `width` wide."""
        rng = self.rng
        lo, hi = (c0, c1) if along else (a0, a1)
        x = lo
        while x < hi - 0.02:
            w = min(rng.uniform(width * 0.8, width), hi - x)
            d = rng.uniform(0.0, 0.006)
            if along:
                self.timber(mesh, fr, a0, a1, y0, y1 - d, x + 0.003, x + w - 0.003, 0, mat)
            else:
                self.timber(mesh, fr, x + 0.003, x + w - 0.003, y0, y1 - d, c0, c1, 2, mat)
            x += w

    def rail(self, name, fr, a0, a1, c, y0, top=None, posts=2.3):
        """A pole rail of a frame along a, at c across: posts and two poles, with its thin collider."""
        top = y0 + (RAIL_TOP - WALK) if top is None else top
        if a1 - a0 < 0.4:
            return
        timber = self.parts["Timber"]
        n = max(1, int(math.ceil((a1 - a0) / posts)))
        for k in range(n + 1):
            x, z = fr.w(a0 + (a1 - a0) * k / n, c)
            self.log(timber, (x, y0 - 0.05, z), (x, top + 0.07, z), 0.055)
        for h in (y0 + (top - y0) * 0.52, top - 0.03):
            (xa, za), (xb, zb) = fr.w(a0 - 0.1, c), fr.w(a1 + 0.1, c)
            self.log(timber, (xa, h, za), (xb, h, zb), 0.04)
        self.collider(name, fr, a0 - 0.15, a1 + 0.15, y0, top + 0.1, c - 0.06, c + 0.06)

    def ladder(self, mesh, a, b, width_dir, width=0.5):
        """A ladder from world point a up to b; `width_dir` the level direction across it."""
        hx, hz = width_dir[0] * width * 0.5, width_dir[1] * width * 0.5
        for s in (-1, 1):
            self.log(mesh, (a[0] + s * hx, a[1], a[2] + s * hz), (b[0] + s * hx, b[1], b[2] + s * hz), 0.035)
        n = int(math.dist(a, b) / 0.3)
        for k in range(1, n):
            t = k / n
            m = [a[i] + (b[i] - a[i]) * t for i in range(3)]
            self.log(mesh, (m[0] - hx, m[1], m[2] - hz), (m[0] + hx, m[1], m[2] + hz), 0.022, sides=5)

    def basket(self, name, fr, a, y, c):
        """An iron fire basket on a bracket standing out of a face (out = the frame's az), with its light."""
        iron = self.parts["Iron"]
        x, z = fr.w(a, c)
        xw, zw = fr.w(a, c - 0.45)
        iron.framed(self.P((x + xw) * 0.5, y - 0.2, (z + zw) * 0.5), self.V(fr.az), (0.0, 1.0, 0.0), self.V(fr.rx), (0.24, 0.02, 0.02), 0, IRON, mode="iron")
        for ring_y, r in ((y - 0.18, 0.13), (y + 0.02, 0.19), (y + 0.2, 0.22)):
            iron.ring(self.P(x, ring_y, z), r, 0.012, IRON, segs=8, sides=4)
        for k in range(6):
            ang = 2.0 * math.pi * k / 6
            self.log(iron, (x + 0.13 * math.cos(ang), y - 0.18, z + 0.13 * math.sin(ang)), (x + 0.22 * math.cos(ang), y + 0.2, z + 0.22 * math.sin(ang)), 0.01, IRON, sides=4)
        self.light(name, x, y + 0.3, z)

    # ---- the curtain wall -------------------------------------------------------------------------
    def foot(self, line, i):
        pts = [line.square(i, line.len[i] * k / 6.0, c) for k in range(7) for c in (-1.2, 0.0, 1.2)]
        return self.ground.low(pts) - BURY

    def wall(self, tag, line, i, old, open_from=0.0, open_to=0.0, merlons=True, rail_gaps=(), rail_from=None, rail_to=None,
             start_face=False, end_face=False, sink=0.0, body_to=None, body_from=0.0):
        """One segment of curtain wall in the current piece. `open_from` / `open_to`: metres at each end where
        the parapet and the rail are left out (a tower, the keep or the gatehouse stands there). `rail_gaps`:
        (from, to) along the segment where the rail is open (a stair's landing). `sink`: the body's top that much under the walk (a stretch that runs
        into the gatehouse's pier, whose own top is the walk there); `body_to`: the stretch's body stops that far along (inside the pier, short of
        the cart passage); `body_from`: it starts that far along (inside the keep's wall, whose rooms it must not reach into)."""
        stone, parapet = self.parts["Stone"], self.parts["Parapet"]
        L = line.len[i]
        fr = line.frame(i)
        mat, dressed = (OLD, DRESSED) if old else (NEW, DRESSED_NEW)
        base_top = BASE_TOP_OLD if old else BASE_TOP_NEW
        foot = self.foot(line, i)
        B = L if body_to is None else body_to           # where the body stops
        cut = body_to is not None
        ends = (("start",) if start_face else ()) + (("end",) if end_face or cut else ())
        proud = HALF + BASE_PROUD
        # the body, and the ancient base under it
        self.strip(stone, line, i, body_from, B, -HALF, HALF, base_top, WALK - sink, mat, ("out", "in", "top") + ends)
        self.strip(stone, line, i, body_from, B, -proud + 0.12, proud - 0.12, foot, base_top - 0.01, ANCIENT, ("out", "in", "top") + ends, tile=2.0)
        outer_low = self.ground.low([line.square(i, L * k / 6.0, proud + 0.3) for k in range(7)]) - 0.4
        self.courses(stone, fr, proud * line.shift(i, False), B if cut else L + proud * line.shift(i, True), base_top, max(foot, outer_low), proud, 1, clip=body_from or None)
        if old:
            self.courses(stone, fr, -proud * line.shift(i, False), B if cut else L - proud * line.shift(i, True), base_top, BASE - 0.3, -proud, -1, clip=body_from or None)
            self.collider("%s_Base_%d" % (tag, i), fr, body_from or -0.3, B if cut else L + 0.3, foot, base_top, -proud, proud)
        self.collider("%s_Body_%d" % (tag, i), fr, body_from or -0.3, B if cut else L + 0.3, foot if not old else base_top - 0.1, WALK, -HALF, HALF)
        # the parapet, its string course and merlons
        p0, p1 = open_from, L - open_to
        if p1 - p0 > 0.3:
            self.strip(parapet, line, i, p0, p1, PARAPET[0], PARAPET[1], WALK, PARAPET_TOP, mat, ("out", "in", "top", "start", "end"))
            self.strip(parapet, line, i, p0, p1, HALF, HALF + 0.06, WALK - 0.2, WALK, dressed, ("out", "top", "bot", "start", "end"), tile=1.5)
            if merlons:
                a0 = p0 + (PARAPET[1] * line.shift(i, False) if p0 <= 0.0 else 0.0)
                a1 = p1 + (PARAPET[1] * line.shift(i, True) if open_to <= 0.0 else 0.0)
                self.merlons(parapet, fr, max(a0, p0 - 0.4), min(a1, p1 + 0.4), PARAPET[0], PARAPET[1], PARAPET_TOP, MERLON_TOP, mat, dressed)
            self.collider("%s_Parapet_%d" % (tag, i), fr, p0 - 0.2, p1 + 0.2, WALK, MERLON_TOP if merlons else PARAPET_TOP + 1.2, PARAPET[0], PARAPET[1])
        # the inner pole rail
        r0 = open_from if rail_from is None else rail_from
        r1 = L - (open_to if rail_to is None else rail_to)
        r0 += RAIL_AT * line.shift(i, False) if r0 <= 0.0 else 0.0       # a rail that reaches a corner is mitred with the next
        r1 += RAIL_AT * line.shift(i, True) if r1 >= L else 0.0
        runs, at = [], r0
        for g0, g1 in sorted(rail_gaps):
            runs.append((at, g0))
            at = g1
        runs.append((at, r1))
        for k, (a, b) in enumerate(runs):
            self.rail("%s_Rail_%d_%d" % (tag, i, k), fr, a, b, RAIL_AT, WALK)

    def anchor(self, name, *values):
        self.anchors[name] = [round(v, 3) for v in values]

    # ---- a low tower ------------------------------------------------------------------------------
    def tower(self, name, line, j):
        px, pz = line.p[j]
        m = line.m[j]
        fr = Frame(px, pz, m)
        cx, cz = fr.w(0.0, TOWER_OUT)
        fr = Frame(cx, cz, m)
        self.piece(name, cx, cz)
        t, stone, timber = self.parts["Tower"], self.parts["Stone"], self.parts["Timber"]
        h = TOWER_HALF
        foot = self.ground.low([fr.w(a, c) for a in (-h - 0.3, 0.0, h + 0.3) for c in (-h, 0.0, h + 0.3)]) - BURY
        self.mbox(t, fr, -h - 0.04, h + 0.04, foot, BASE_TOP_NEW - 0.01, -h, h + 0.04, ANCIENT, tile=2.0)
        for face, a0, a1, c in ((fr, -h - 0.16, h + 0.16, h + 0.16), (Frame(cx, cz, fr.ax), -h - 0.16, h, h + 0.16), (Frame(cx, cz, (-fr.ax[0], -fr.ax[1])), -h, h + 0.16, h + 0.16)):
            low = self.ground.low([face.w(a, c + 0.3) for a in (a0, 0.0, a1)]) - 0.4
            self.courses(t, face, a0, a1, BASE_TOP_NEW, max(foot, low), c, 1)
        self.mbox(stone, fr, -h, h, BASE_TOP_NEW, WALK, -h, h, NEW)                                   # its floor is the walk's
        w = 0.5
        self.mbox(t, fr, -h, h, WALK, TOWER_WALL_TOP, h - w, h, NEW, skip=("y-",))                       # front
        self.merlons(t, fr, -h, h, h - w, h, TOWER_WALL_TOP, TOWER_MERLON, NEW, DRESSED_NEW)
        for s in (-1, 1):                                                                              # sides, clear of the walk
            a0, a1 = (h - w, h) if s > 0 else (-h, -h + w)
            self.mbox(t, fr, a0, a1, WALK, TOWER_WALL_TOP, -0.6, h - w, NEW, skip=("y-",))
            side = Frame(cx, cz, (fr.ax[0] * s, fr.ax[1] * s))
            self.merlons(t, side, -h + w if s < 0 else -0.6, 0.6 if s < 0 else h - w, h - w, h, TOWER_WALL_TOP, TOWER_MERLON, NEW, DRESSED_NEW)
            self.quoins(t, fr, s * h, h, s, 1, BASE_TOP_NEW, TOWER_WALL_TOP, DRESSED_NEW)
            self.collider("%s_Side_%d" % (name, s), fr, a0, a1, WALK, TOWER_MERLON, -0.6, h - w)
        self.collider(name + "_Front", fr, -h, h, WALK, TOWER_MERLON, h - w, h)
        self.collider(name + "_Body", fr, -h, h, foot, WALK, -h, h + 0.16)
        # the timber deck under the merlons, on joists, with a ladder from the walk
        for c in (-h + 0.25, -1.0, 0.4, h - w - 0.15):
            self.timber(timber, fr, -h + w - 0.1, h - w + 0.1, TOWER_DECK - 0.24, TOWER_DECK - 0.06, c - 0.08, c + 0.08, 0, FRAME)
        hatch = (-h + w + 0.1, -h + w + 0.9, 0.3, 1.3)                                                 # a from, to, c from, to
        self.boards(timber, fr, -h + w, hatch[1], TOWER_DECK - 0.06, TOWER_DECK, -h + 0.1, hatch[2], along=False)
        self.boards(timber, fr, -h + w, hatch[1], TOWER_DECK - 0.06, TOWER_DECK, hatch[3], h - w, along=False)
        self.boards(timber, fr, hatch[1], h - w, TOWER_DECK - 0.06, TOWER_DECK, -h + 0.1, h - w, along=False)
        for s in (-1, 1):                                # braces from the side walls' ends carry the deck's back: no post stands in the walk
            p0, p1 = fr.w(s * (h - w - 0.1), -0.7), fr.w(s * (h - w - 0.1), -h + 0.3)
            self.log(timber, (p0[0], TOWER_DECK - 1.3, p0[1]), (p1[0], TOWER_DECK - 0.24, p1[1]), 0.07)
            self.timber(timber, fr, s * (h - w - 0.1) - 0.08, s * (h - w - 0.1) + 0.08, TOWER_DECK - 0.42, TOWER_DECK - 0.24, -h + 0.15, -0.6, 2, FRAME)
        la, lb = fr.w((hatch[0] + hatch[1]) * 0.5, hatch[3] + 0.5), fr.w((hatch[0] + hatch[1]) * 0.5, hatch[2] + 0.05)
        self.ladder(timber, (la[0], WALK, la[1]), (lb[0], TOWER_DECK + 0.6, lb[1]), fr.ax)             # inside the tower, up through the hatch
        self.collider(name + "_Deck", fr, -h + w, h - w, TOWER_DECK - 0.1, TOWER_DECK, -h + 0.1, h - w)
        self.end_piece()

    # ---- the cart gatehouse -----------------------------------------------------------------------
    def gatehouse(self):
        a, b = self.west.p[-1], self.back.p[-1]
        gx, gz = (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5
        if math.hypot(gx - self.gate_at[0], gz - self.gate_at[1]) > 0.6:
            raise ValueError("the layout's fort-cart-gate is not between the west wall's end and the hill line's end")
        d = norm((b[0] - a[0], 0.0, b[2 - 1] - a[1]))
        out = (d[2], -d[0]) if (d[2] * (gx - CENTRE[0]) - d[0] * (gz - CENTRE[1])) > 0 else (-d[2], d[0])
        fr = Frame(gx, gz, out)
        self.piece("Gatehouse", gx, gz)
        stone, t, timber, roof, doors = self.parts["Stone"], self.parts["Tower"], self.parts["Timber"], self.parts["Roof"], self.parts["Doors"]
        H, D, end = GATE_HALF, GATE_DEPTH, GATE_HALF + GATE_PIER
        for s in (-1, 1):
            a0, a1 = (H, end) if s > 0 else (-end, -H)
            foot = self.ground.low([fr.w(x, c) for x in (a0, a1) for c in (-D - 0.3, 0.0, D + 0.3)]) - BURY
            self.mbox(t, fr, a0 + 0.12, a1 - 0.12, foot, GATE_PLINTH - 0.01, -D + 0.12, D - 0.12, ANCIENT, tile=2.0)
            for face, f0, f1, c in ((fr, a0, a1, D), (Frame(gx, gz, (-out[0], -out[1])), -a1, -a0, D),
                                    (Frame(gx, gz, (fr.ax[0] * s, fr.ax[1] * s)), -D, D, end),
                                    (Frame(gx, gz, (-fr.ax[0] * s, -fr.ax[1] * s)), -D, D, -H)):
                low = self.ground.low([face.w(x, c + 0.3) for x in (f0, (f0 + f1) * 0.5, f1)]) - 0.4
                self.courses(t, face, f0, f1, GATE_PLINTH, max(foot, low), c, 1)
            inner = 0.14                                    # the masonry stands back from the plinth's face
            self.mbox(stone, fr, a0 + inner * (1 if s > 0 else 1), a1 - inner, GATE_PLINTH, WALK, -D + inner, D - inner, OLD)
            for sc in (-1, 1):
                self.quoins(t, fr, s * (H + inner), sc * (D - inner), -s, sc, GATE_PLINTH, GATE_HEAD + 0.3, DRESSED)
                self.quoins(t, fr, s * (end - inner), sc * (D - inner), s, sc, GATE_PLINTH, WALK - 0.2, DRESSED)
            self.collider("Pier_%d_Plinth" % s, fr, a0, a1, foot, GATE_PLINTH, -D, D)
            self.collider("Pier_%d" % s, fr, a0 + inner, a1 - inner, GATE_PLINTH - 0.1, WALK, -D + inner, D - inner)
            self.basket("Basket_%d" % s, fr, s * (H + 0.75), 12.7, D + 0.42)
        # over the passage: three lintel beams, then masonry up to the walk
        for c in (-D + 0.4, 0.0, D - 0.4):
            self.timber(timber, fr, -H - 0.3, H + 0.3, GATE_HEAD, GATE_HEAD + 0.32, c - 0.17, c + 0.17, 0, FRAME)
        self.boards(timber, fr, -H - 0.14, H + 0.14, GATE_HEAD + 0.32, GATE_HEAD + 0.38, -D + 0.2, D - 0.2, along=False, mat=FRAME, width=0.3)
        self.mbox(stone, fr, -H - 0.14, H + 0.14, GATE_HEAD + 0.38, WALK, -D + 0.14, D - 0.14, OLD, skip=("y-", "a-", "a+"))
        self.block(t, fr, -end, end, WALK - 0.2, WALK, D - 0.14, D - 0.08, DRESSED, skip=((2, 0),))
        self.collider("Passage_Head", fr, -H - 0.2, H + 0.2, GATE_HEAD, WALK, -D + 0.14, D - 0.14)
        # the platform over it: an outer wall with a door onto the gallery, two end walls on the outer side, open to the bailey
        w, top = 0.4, GATE_WALL_TOP
        o0, o1 = D - 0.14 - w, D - 0.14
        for a0, a1 in ((-end + 0.14, -0.55), (0.55, end - 0.14)):
            self.mbox(t, fr, a0, a1, WALK, top, o0, o1, OLD, skip=("y-",))
            self.collider("Platform_Outer", fr, a0, a1, WALK, top, o0, o1)
        self.mbox(t, fr, -0.55, 0.55, WALK + 2.1, top, o0, o1, OLD)
        self.block(t, fr, -0.75, 0.75, WALK + 2.1, WALK + 2.3, o1, o1 + 0.05, DRESSED, skip=((2, 0),))
        for s, c_from in ((1, 0.2), (-1, -1.2)):          # +a is the west end: the west walk comes in across it; the back walk round the east end's inner corner
            a0, a1 = (end - 0.14 - w, end - 0.14) if s > 0 else (-end + 0.14, -end + 0.14 + w)
            self.mbox(t, fr, a0, a1, WALK, top, c_from, o0, OLD, skip=("y-",))
            self.collider("Platform_End_%d" % s, fr, a0, a1, WALK, top, c_from, o0)
        # the timber gallery on the outer face, under a roof of its own (C1)
        g0, g1, gc = -2.4, 2.4, o1 + 1.15
        for a in (g0 + 0.1, -0.8, 0.8, g1 - 0.1):
            self.timber(timber, fr, a - 0.09, a + 0.09, WALK - 0.24, WALK - 0.06, o1 - 0.3, gc, 2, FRAME)
            ba, bb = fr.w(a, gc - 0.15), fr.w(a, o1 + 0.02)
            self.log(timber, (ba[0], WALK - 0.24, ba[1]), (bb[0], WALK - 1.15, bb[1]), 0.07)
        self.boards(timber, fr, g0, g1, WALK - 0.06, WALK, o1, gc, along=True)
        for a in (g0 + 0.08, 0.0, g1 - 0.08):
            self.timber(timber, fr, a - 0.07, a + 0.07, WALK, WALK + 2.15, gc - 0.14, gc, 1, FRAME)
        self.boards(timber, fr, g0, g1, WALK + 0.1, WALK + 1.05, gc - 0.05, gc - 0.01, along=False, width=0.22)
        for s in (-1, 1):
            self.boards(timber, fr, s * g1 - 0.02, s * g1 + 0.02, WALK + 0.1, WALK + 1.05, o1, gc, along=True, width=0.22)
            self.collider("Gallery_End_%d" % s, fr, s * g1 - 0.05, s * g1 + 0.05, WALK, WALK + 1.1, o1, gc)
        self.timber(timber, fr, g0 - 0.1, g1 + 0.1, WALK + 2.15, WALK + 2.29, gc - 0.16, gc + 0.02, 0, FRAME)
        self.collider("Gallery_Floor", fr, g0, g1, WALK - 0.2, WALK, o1, gc)
        self.collider("Gallery_Front", fr, g0, g1, WALK, WALK + 1.1, gc - 0.1, gc)
        # posts on the bailey side and the roof: two slopes of boards over the platform, running on over the gallery
        posts = (-end + 0.3, -2.0, 2.0, end - 0.3)
        for a in posts:
            self.timber(timber, fr, a - 0.09, a + 0.09, WALK, top - 0.16, -D + 0.3, -D + 0.48, 1, FRAME)
        self.timber(timber, fr, -end + 0.1, end - 0.1, top - 0.16, top, -D + 0.28, -D + 0.5, 0, FRAME)
        ridge, pitch = top + 0.85, None
        for side, c_eave in ((1, gc + 0.3), (-1, -D - 0.05)):
            run = abs(c_eave)
            drop = (ridge - (top - 0.05)) * run / (D - 0.2) if side < 0 else (ridge - (WALK + 2.25)) * 1.0
            y_eave = ridge - (drop if side < 0 else (ridge - (WALK + 2.3)))
            slope = math.hypot(run, ridge - y_eave)
            dn = (side * run / slope, (y_eave - ridge) / slope)        # down the slope: (across, y)
            for k in range(int((2 * end + 0.8) / 0.22) + 1):
                a0 = -end - 0.4 + k * 0.22
                a1 = min(a0 + 0.214, end + 0.4)
                if a1 - a0 < 0.03:
                    break
                rag = self.rng.uniform(0.0, 0.1)
                mid_c, mid_y = dn[0] * (slope - rag) * 0.5, ridge + dn[1] * (slope - rag) * 0.5
                x, z = fr.w((a0 + a1) * 0.5, mid_c)
                az3 = (fr.az[0] * dn[0], dn[1], fr.az[1] * dn[0])
                up = (-fr.az[0] * dn[1] * side, abs(dn[0]), -fr.az[1] * dn[1] * side)
                roof.framed(self.P(x, mid_y + self.rng.uniform(0.0, 0.008), z), az3, up, self.V(fr.rx), ((slope - rag) * 0.5, 0.014, (a1 - a0) * 0.5), 0, WOOD)
            for a in (-end - 0.2, -2.6, 0.0, 2.6, end + 0.2):                                  # rafters
                x, z = fr.w(a, dn[0] * slope * 0.5)
                az3 = (fr.az[0] * dn[0], dn[1], fr.az[1] * dn[0])
                up = (-fr.az[0] * dn[1] * side, abs(dn[0]), -fr.az[1] * dn[1] * side)
                roof.framed(self.P(x, ridge + dn[1] * slope * 0.5 - 0.09, z), az3, up, self.V(fr.rx), (slope * 0.5 - 0.05, 0.06, 0.05), 0, FRAME)
            cm, ym = dn[0] * slope * 0.5, (ridge + y_eave) * 0.5
            self.collider("Roof_%s" % ("Out" if side > 0 else "In"), fr, -end - 0.4, end + 0.4, ym - 0.03, ym + 0.03, cm - slope * 0.5, cm + slope * 0.5,
                          pitch=side * math.degrees(math.atan2(ridge - y_eave, run)))
        self.timber(roof, fr, -end - 0.4, end + 0.4, ridge - 0.2, ridge - 0.04, -0.07, 0.07, 0, FRAME)
        self.rail("Platform_Rail", fr, -end + 1.7, end - 0.4, -D + 0.25, WALK)
        # the leaves, standing open into the bailey along the passage's sides
        for s in (-1, 1):
            leaf = Frame(*fr.w(s * (H - 0.07), -D), (fr.ax[0] * s, fr.ax[1] * s))     # its face looks into the passage's wall
            self.boards(doors, leaf, -2.7, 0.0, BASE - 0.05 + 0.12, BASE + 3.4, -0.045, 0.045, along=False, width=0.24) if s > 0 else \
                self.boards(doors, leaf, 0.0, 2.7, BASE - 0.05 + 0.12, BASE + 3.4, -0.045, 0.045, along=False, width=0.24)
            l0, l1 = (-2.7, 0.0) if s > 0 else (0.0, 2.7)
            for y in (BASE + 0.5, BASE + 1.75, BASE + 3.0):
                self.timber(doors, leaf, l0 + 0.03, l1 - 0.03, y - 0.09, y + 0.09, -0.1, -0.045, 0, FRAME)
                x, z = leaf.w((l0 + l1) * 0.5, 0.05)
                doors.framed(self.P(x, y, z), self.V(leaf.rx), (0.0, 1.0, 0.0), self.V(leaf.az), (1.3, 0.04, 0.008), 0, IRON, mode="iron")
            self.collider("Leaf_%d" % s, leaf, l0, l1, BASE - 0.1, BASE + 3.4, -0.1, 0.06)
            self.collider("Leaf_%d" % s, leaf, l0 - 0.2, l1 + 0.2, BASE - 0.3, BASE + 2.0, -0.4, 0.3, lst="notWalkable")
        self.anchor("gate", gx, gz, GATE_HALF, GATE_HEAD, out[0], out[1])
        self.end_piece()
        return fr

    # ---- the postern ------------------------------------------------------------------------------
    def postern(self):
        a, b = POSTERN_ENDS
        mx, mz = (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5
        d = ((b[0] - a[0]), (b[1] - a[1]))
        out = (-d[1], d[0]) if (-d[1] * (mx - CENTRE[0]) + d[0] * (mz - CENTRE[1])) > 0 else (d[1], -d[0])
        fr = Frame(mx, mz, out)
        half = math.hypot(*d) * 0.5
        sign = 1.0 if fr.local(*b)[0] > 0 else -1.0
        self.piece("PosternBridge", mx, mz)
        deck, timber = self.parts["Deck"], self.parts["Timber"]
        for c in (-0.55, 0.55):
            self.timber(self.parts["Joists"], fr, -half - 0.5, half + 0.5, WALK - 0.36, WALK - 0.06, c - 0.11, c + 0.11, 0, FRAME)
        self.boards(deck, fr, -half - 0.15, half + 0.15, WALK - 0.06, WALK, -0.8, 0.8, along=False, width=0.24)
        for a_leg in (-half + 0.5, half - 0.5):
            for c in (-0.6, 0.6):
                x, z = fr.w(a_leg, c)
                g = self.ground.at(x, z)
                self.log(timber, (x, g - 0.4, z), (x, WALK - 0.3, z), 0.1, sides=7, rings=3)
                self.collider("Leg", fr, a_leg - 0.1, a_leg + 0.1, g - 0.3, WALK - 0.3, c - 0.1, c + 0.1)
            p0, p1 = fr.w(a_leg, -0.6), fr.w(a_leg, 0.6)
            self.log(timber, (p0[0], BASE + 0.6, p0[1]), (p1[0], WALK - 0.6, p1[1]), 0.05)
            self.timber(self.parts["Joists"], fr, a_leg - 0.1, a_leg + 0.1, WALK - 0.56, WALK - 0.36, -0.85, 0.85, 2, FRAME)
        self.collider("Deck", fr, -half - 0.15, half + 0.15, WALK - 0.3, WALK, -0.8, 0.8)
        for c in (-0.74, 0.74):
            self.rail("Bridge_Rail_%s" % ("In" if c < 0 else "Out"), fr, -half + 0.2, half - 0.2, c, WALK)
        # one lantern under the bridge's outer side, over the lane
        hx, hz = fr.w(-half + 0.5, 0.95)
        arm = fr.w(-half + 0.5, 0.6)
        self.parts["Iron"].framed(self.P((hx + arm[0]) * 0.5, WALK - 0.62, (hz + arm[1]) * 0.5), self.V(fr.az), (0.0, 1.0, 0.0), self.V(fr.rx), (0.2, 0.015, 0.015), 0, IRON, mode="iron")
        self.lantern("Lantern_Postern", hx, WALK - 0.72, hz, fr.az)
        self.anchor("postern", mx, mz, WALK - 0.56, WALK - 0.06)       # the lane's middle, the lowest timber over it, the deck boards' underside
        self.end_piece()

    # ---- a stair ----------------------------------------------------------------------------------
    def stair(self, name, fr, old):
        """A straight stone stair of a frame: its foot's middle at the origin, climbing along +a, the wall on the
        +c side. Solid masonry under it, a landing at the top, a lantern post at its head."""
        rise, going, width = STEP
        self.piece(name, *fr.o)
        steps, timber = self.parts["Steps"], self.parts["Timber"]
        mat, dressed = (OLD, DRESSED) if old else (NEW, DRESSED_NEW)
        c0, c1 = -width * 0.5, width * 0.5 + 0.5          # under the wall's face on the wall side
        foot = self.ground.low([fr.w(a, c) for a in (0.0, STEPS * going * 0.5, STEPS * going + LANDING) for c in (c0, c1)]) - 0.4
        for k in range(STEPS):
            a0, top = k * going, BASE + (k + 1) * rise
            self.mbox(steps, fr, a0, a0 + going, foot, top - 0.07, c0, c1, mat, skip=("y-", "y+", "a+") if k < STEPS - 1 else ("y-", "y+"))
            self.block(steps, fr, a0 - 0.02, a0 + going, top - 0.07, top, c0 - 0.02, c1, dressed)
        run = STEPS * going
        self.mbox(steps, fr, run, run + LANDING, foot, WALK - 0.07, c0, c1, mat, skip=("y-", "y+", "a-"))
        self.block(steps, fr, run, run + LANDING + 0.02, WALK - 0.07, WALK, c0 - 0.02, c1, dressed)
        # what the player stands on: a ramp through the treads' middles (local x up the stair), the landing, and
        # solid boxes that stay under the ramp
        slope = math.atan2(STEPS * rise, run)
        lo, hi = -going * 0.5 - 0.1, run - going * 0.5
        length = (hi - lo) / math.cos(slope)
        mid_a, mid_y = (lo + hi) * 0.5, BASE + ((lo + hi) * 0.5 + going * 0.5) * rise / going
        x, z = fr.w(mid_a + math.sin(slope) * 0.075, 0.0)
        self._piece["walk"].append({"name": "Stair_Walk", "centre": [round(v, 4) for v in self.P(x, mid_y - math.cos(slope) * 0.075, z)],
                                    "size": [round(length, 4), 0.15, round(width, 4)], "euler": [0.0, round(fr.yaw, 3), round(math.degrees(slope), 3)]})
        self.collider("Landing", fr, run - going * 0.5 - 0.05, run + LANDING, WALK - 0.3, WALK, c0, c1 - 0.5)
        for k in range(1, 6):
            a0 = run * k / 6.0
            self.collider("Stair_Body_%d" % k, fr, a0, run + LANDING, foot, BASE + (a0 - going * 0.5) * rise / going - 0.12, c0, c1 - 0.5)
        px, pz = fr.w(run + LANDING - 0.12, c0 + 0.12)
        self.log(timber, (px, WALK - 0.05, pz), (px, WALK + 2.25, pz), 0.07, sides=7)
        ex, ez = fr.w(run + LANDING - 0.12, c0 + 0.5)
        self.log(timber, (px, WALK + 2.15, pz), (ex, WALK + 2.15, ez), 0.04)
        self.lantern("Lantern_" + name, ex, WALK + 2.05, ez, fr.az)
        fx, fz = fr.w(0.0, 0.0)
        tx, tz = fr.w(run, 0.0)
        self.anchor(name[0].lower() + name[1:].replace("_", ""), fx, fz, tx, tz, width)
        self.end_piece()

    # ---- the breach -------------------------------------------------------------------------------
    def breach(self):
        x, z0, z1 = BREACH
        mz = (z0 + z1) * 0.5
        fr = Frame(x, mz, (1.0, 0.0))                     # az east (outward); ax north... as Unity turns it: ax = (0, -1) south
        half = (z1 - z0) * 0.5
        self.piece("Breach", x, mz)
        stone, rubble, timber, deck = self.parts["Tower"], self.parts["Rubble"], self.parts["Timber"], self.parts["Deck"]
        rng = self.rng
        foot = self.ground.low([(x + c, mz + a) for a in (-half, 0.0, half) for c in (-1.2, 0.0, 1.2)]) - BURY
        self.mbox(stone, fr, -half, half, foot, BREACH_BASE - 0.01, -HALF - 0.06, HALF + 0.06, ANCIENT, tile=2.0)
        low = self.ground.low([(x + HALF + 0.5, mz + a) for a in (-half, 0.0, half)]) - 0.4
        self.courses(stone, fr, -half, half, BREACH_BASE, max(foot, low), HALF + BASE_PROUD, 1)
        # the low stub lies between two scaffold poles (a 0 and half + 0.35), so the way over is 1.4 m wide
        stubs = ((-half, -half + 0.45, 13.3), (-half + 0.45, -half + 1.5, 12.6), (-half + 1.5, 0.3, 11.4), (0.3, 1.7, BREACH_LOW), (1.7, half - 0.35, 11.8), (half - 0.35, half, 13.0))
        for a0, a1, top in stubs:
            self.mbox(stone, fr, a0, a1, BREACH_BASE, top, -HALF, HALF, NEW)
            self.collider("Stub", fr, a0, a1, BREACH_BASE - 0.2, top, -HALF, HALF)
        for k in range(34):                                # fallen stone, inside and outside
            inside = k % 2 == 0
            c = -rng.uniform(1.0, 3.6) if inside else rng.uniform(1.0, 3.2)
            a = rng.uniform(-half - 0.6, half + 0.6)
            wx, wz = fr.w(a, c)
            s = rng.uniform(0.22, 0.6)
            g = self.ground.at(wx, wz)
            lift = max(0.0, 0.5 - abs(abs(c) - 1.2) * 0.35) * rng.uniform(0.3, 1.0)     # heaped against the stubs
            ax = norm((math.cos(rng.uniform(0, 6.28)), rng.uniform(-0.2, 0.2), math.sin(rng.uniform(0, 6.28))))
            az = norm(cross(ax, (0.0, 1.0, 0.0)))
            rubble.framed(self.P(wx, g + s * 0.3 + lift, wz), ax, cross(az, ax), az, (s * 0.5, s * rng.uniform(0.3, 0.4), s * rng.uniform(0.3, 0.45)), 0,
                          NEW if rng.random() < 0.7 else DRESSED_NEW, mode="stone", jitter=0.18)
        self.collider("Rubble_In", fr, -half, half, BASE - 0.1, BASE + 0.25, -2.2, -HALF)
        # the scaffold inside: poles, two plank decks, a ladder; the upper deck meets both ends of the walk
        s0, s1 = -2.6, -0.95
        for a in (-half - 0.35, 0.0, half + 0.35):
            for c in (s0, s1 - 0.25):
                wx, wz = fr.w(a, c)
                self.log(timber, (wx, BASE - 0.3, wz), (wx + rng.uniform(-0.05, 0.05), 15.6, wz), 0.06, sides=6, rings=3)
                self.collider("Pole", fr, a - 0.07, a + 0.07, BASE, 15.6, c - 0.07, c + 0.07)
        for y in (12.5, 14.4):
            for a in (-half - 0.35, 0.0, half + 0.35):
                p0, p1 = fr.w(a, s0 - 0.2), fr.w(a, s1 - 0.05)
                self.log(timber, (p0[0], y - 0.1, p0[1]), (p1[0], y - 0.1, p1[1]), 0.05)
            for c in (s0, s1 - 0.25):
                p0, p1 = fr.w(-half - 0.6, c), fr.w(half + 0.6, c)
                self.log(timber, (p0[0], y + 0.9, p0[1]), (p1[0], y + 0.9, p1[1]), 0.04) if c == s0 else None
            self.boards(deck, fr, -half - 0.5, half + 0.5, y - 0.05, y, s0, s1, along=True, width=0.26)
            self.collider("Scaffold_Deck_%d" % int(y * 10), fr, -half - 0.5, half + 0.5, y - 0.12, y, s0, s1)
        self.collider("Scaffold_Rail", fr, -half - 0.5, half + 0.5, 14.4, 15.4, s0 - 0.06, s0 + 0.04)
        la, lb = fr.w(-half + 0.6, s0 - 1.3), fr.w(-half + 0.6, s0 - 0.08)
        self.ladder(timber, (la[0], BASE, la[1]), (lb[0], 12.9, lb[1]), fr.ax)
        bx, bz = 44.0, -46.5                              # dressed blocks waiting
        stack = Frame(bx, bz, (0.3, 1.0))
        for k, (a, c, y) in enumerate(((0.0, 0.0, 0), (0.75, 0.05, 0), (0.35, 0.02, 1), (-0.1, 0.62, 0), (1.5, 0.3, 0))):
            self.block(rubble, stack, a - 0.33, a + 0.33, BASE + y * 0.36, BASE + y * 0.36 + 0.36, c - 0.24, c + 0.24, DRESSED_NEW)
        self.collider("Blocks", stack, -0.45, 1.85, BASE, BASE + 0.72, -0.3, 0.9)
        self.collider("Breach_NoAgents", fr, -half - 0.8, half + 0.8, BASE - 1.5, 15.6, -3.8, 3.4, lst="notWalkable")
        self.anchor("breach", x, z0, z1, BREACH_LOW)
        self.end_piece()

    # ---- the hoarding -----------------------------------------------------------------------------
    def hoarding(self):
        line, i = self.north, HOARDING
        fr = line.frame(i, line.len[i] * 0.5)
        half = line.len[i] * 0.5
        self.piece("Wall_NorthHoarding", *fr.o)
        timber, roof = self.parts["Timber"], self.parts["Roof"]
        out, floor, top = HALF + 0.62, WALK - 0.05, WALK + 2.25
        for a in (-half + 0.15, -half * 0.33, half * 0.33, half - 0.15):
            self.timber(self.parts["Joists"], fr, a - 0.09, a + 0.09, floor - 0.2, floor, 0.2, out + 0.1, 2, FRAME)   # bearers through the parapet's foot
            p0, p1 = fr.w(a, out), fr.w(a, HALF + 0.02)
            self.log(timber, (p0[0], floor - 0.2, p0[1]), (p1[0], floor - 1.1, p1[1]), 0.07)                   # brackets
            self.timber(timber, fr, a - 0.07, a + 0.07, floor, top - 0.25, out - 0.14, out, 1, FRAME)           # outer posts
            self.timber(timber, fr, a - 0.07, a + 0.07, WALK, top + 0.1, RAIL_AT - 0.07, RAIL_AT + 0.07, 1, FRAME)   # inner posts
        self.boards(timber, fr, -half, half, floor, floor + 0.04, HALF + 0.06, out, along=True)
        self.boards(timber, fr, -half, half, floor + 0.04, WALK + 0.95, out - 0.04, out, along=False, width=0.22)   # plank wall, a watching slot, then boards again
        self.boards(timber, fr, -half, half, WALK + 1.35, top - 0.3, out - 0.04, out, along=False, width=0.22)
        for s in (-1, 1):
            self.boards(timber, fr, s * half - 0.02, s * half + 0.02, floor + 0.04, top - 0.3, HALF + 0.06, out, along=True, width=0.22)
        self.timber(timber, fr, -half - 0.1, half + 0.1, top - 0.3, top - 0.16, out - 0.16, out + 0.02, 0, FRAME)
        self.timber(timber, fr, -half - 0.1, half + 0.1, top + 0.1, top + 0.24, RAIL_AT - 0.09, RAIL_AT + 0.09, 0, FRAME)
        c0, c1, y0, y1 = RAIL_AT - 0.35, out + 0.3, top + 0.3, top - 0.12
        slope = math.hypot(c1 - c0, y1 - y0)
        dn = ((c1 - c0) / slope, (y1 - y0) / slope)
        a = -half - 0.25
        while a < half + 0.25 - 0.02:
            w = min(self.rng.uniform(0.17, 0.22), half + 0.25 - a)
            rag = self.rng.uniform(0.0, 0.08)
            x, z = fr.w(a + w * 0.5, c0 + dn[0] * (slope - rag) * 0.5)
            roof.framed(self.P(x, y0 + dn[1] * (slope - rag) * 0.5, z), (fr.az[0] * dn[0], dn[1], fr.az[1] * dn[0]), (-fr.az[0] * dn[1], dn[0], -fr.az[1] * dn[1]),
                        self.V(fr.rx), ((slope - rag) * 0.5, 0.014, w * 0.5 - 0.003), 0, WOOD)
            a += w
        self.collider("Hoarding_Roof", fr, -half - 0.25, half + 0.25, (y0 + y1) * 0.5 - 0.03, (y0 + y1) * 0.5 + 0.03,
                      (c0 + c1 - slope) * 0.5, (c0 + c1 + slope) * 0.5, pitch=math.degrees(math.atan2(y0 - y1, c1 - c0)))
        self.collider("Hoarding_Wall", fr, -half, half, floor, top - 0.2, out - 0.08, out)
        self.collider("Hoarding_Floor", fr, -half, half, floor - 0.1, floor + 0.04, HALF, out)
        self.end_piece()

    # ---- everything -------------------------------------------------------------------------------
    def build(self):
        N, W, E, B = self.north, self.west, self.east, self.back
        k = KEEP_HALF
        join = k - 0.12                     # a wall's end lies this far from the keep's middle: inside its 1 m of masonry
        self.rng.seed(8301)
        self.keep()
        self.resume(8008)
        # north: out of the keep's east face, to the postern
        mid = lambda line, a, b: ((line.p[a][0] + line.p[b][0]) * 0.5, (line.p[a][1] + line.p[b][1]) * 0.5)
        self.piece("Wall_North", *mid(N, 0, len(N.p) - 1))
        for i in range(len(N.len)):
            if i == 1:
                self.resume(8833)
            self.wall("North", N, i, True, open_from=(k + 0.1) / abs(N.d[0][0]) if i == 0 else 0.0, merlons=i != HOARDING,
                      end_face=i == len(N.len) - 1, rail_gaps=((0.0, N.len[i]),) if i == HOARDING else (),
                      **({"rail_from": (k + KEEP_GALLERY + 0.15) / abs(N.d[0][0]), "body_from": join / abs(N.d[0][0])} if i == 0 else {}))   # the keep's gallery comes in here
        self.end_piece()
        self.hoarding()
        # west: its first stretch lies inside the keep; the stair's landing opens the rail
        rise, going, width = STEP
        stair_w = Frame(STAIR_WEST[0], STAIR_WEST[1], (-1.0, 0.0))        # climbing north (ax), the wall to the west (az)
        if abs(stair_w.ax[1] - 1.0) > 1e-6:
            raise ValueError("the west stair's frame does not climb north")
        land0 = (STAIR_WEST[1] + STEPS * going) - W.p[1][1]                # world z of the landing, as a distance along segment 1 (it runs south)
        gap_w = (-(land0 + LANDING), -land0)
        self.piece("Wall_West_A", *mid(W, 1, 2))
        self.wall("West", W, 1, True, open_from=abs(W.p[1][1] - (self.tower_at[1] - k)) + 0.1, rail_gaps=(gap_w,),
                  rail_from=abs(W.p[1][1] - (self.tower_at[1] - k)) + KEEP_GALLERY + 0.15,             # the keep's gallery leaves here
                  body_from=abs(W.p[1][1] - (self.tower_at[1] - join)))
        self.end_piece()
        self.resume(15657)
        self.piece("Wall_West_B", *mid(W, 2, len(W.p) - 1))
        for i in range(2, len(W.len)):
            self.wall("West", W, i, True, open_to=2.3 if i == len(W.len) - 1 else 0.0)
        self.end_piece()
        # east (older) and the first stretch of the new back, up to the breach
        tne, tse, ts = E.vertex(TOWER_AT["Tower_NE"]), B.vertex(TOWER_AT["Tower_SE"]), B.vertex(TOWER_AT["Tower_S"])
        T = TOWER_HALF - 0.3

        def run(tag, line, i, old, towers, **kw):
            a = dict(open_from=T if i in towers else 0.0, open_to=T if i + 1 in towers else 0.0)
            if i in towers:
                a["rail_from"] = 0.0       # the walk's rail runs on behind a tower: its back is open
            if i + 1 in towers:
                a["rail_to"] = 0.0
            a.update(kw)
            self.wall(tag, line, i, old, **a)
        self.piece("Wall_East", *mid(E, 0, self.old_east + 1))
        for i in range(self.old_east + 1):
            run("East", E, i, True, (), start_face=i == 0)
        self.end_piece()
        self.piece("Wall_Back_1", *mid(E, self.old_east + 1, len(E.p) - 1))
        for i in range(self.old_east + 1, len(E.len)):
            last = i == len(E.len) - 1
            run("Back1", E, i, True, (tne,), end_face=last, **({"rail_to": 1.2} if last else {}))
        self.end_piece()
        # the new back, from the breach round to the gatehouse; the south stair's landing opens the rail
        s_seg = next(i for i in range(len(B.len)) if min(B.p[i][0], B.p[i + 1][0]) < STAIR_SOUTH_TOP < max(B.p[i][0], B.p[i + 1][0]) and abs(B.d[i][0]) > 0.9)
        s_t = (B.p[s_seg][0] - STAIR_SOUTH_TOP) / abs(B.d[s_seg][0])       # along the segment (it runs west)
        gap_s = (s_t, s_t + LANDING)
        last_b = len(B.len) - 1
        groups = (("Wall_Back_2", 0, tse), ("Wall_Back_3", tse, ts), ("Wall_Back_4", ts, len(B.len)))
        for name, i0, i1 in groups:
            self.piece(name, *mid(B, i0, i1))
            for i in range(i0, i1):
                if i == last_b:
                    # the last stretch runs into the gatehouse's pier at an angle: its body fills the wedge between
                    # the two, its parapet is the platform's end wall, its rail stops where the platform's starts
                    run("Back", B, i, True, (tse, ts), open_from=B.len[i], rail_from=0.0, rail_to=B.len[i] - GATE_JOIN_RAIL, sink=0.004, body_to=GATE_JOIN_BODY)
                    continue
                run("Back", B, i, True, (tse, ts), start_face=i == 0, rail_gaps=(gap_s,) if i == s_seg else (), **({"rail_from": 1.2} if i == 0 else {}))
            self.end_piece()
        self.tower("Tower_NE", E, tne)
        self.tower("Tower_SE", B, tse)
        self.tower("Tower_S", B, ts)
        self.gatehouse()
        self.postern()
        self.stair("Stair_West", Frame(STAIR_WEST[0], STAIR_WEST[1], (-1.0, 0.0)), True)
        top = B.square(s_seg, s_t, -HALF - width * 0.5)
        d = B.d[s_seg]
        foot = (top[0] - d[0] * STEPS * going, top[1] - d[1] * STEPS * going)
        self.stair("Stair_South", Frame(foot[0], foot[1], B.n[s_seg]) if abs(Frame(foot[0], foot[1], B.n[s_seg]).ax[0] - d[0]) < 0.01
                   else Frame(foot[0], foot[1], B.n[s_seg]), True)
        self.breach()
        self.rng.seed(8302)
        self.underkeep()
        self.furniture()
        self.anchor("walk", WALK, PARAPET[0] - RAIL_AT - 0.06)
        self.anchor("towerTop", TOWER_MERLON)


def read_layout():
    path = os.path.join(os.path.dirname(_ASSETS), "docs", "World", "Areas", "area-001", "layout.json")
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    features = {f["id"]: f for f in (data["features"] if isinstance(data, dict) else data) if isinstance(f, dict) and "id" in f}
    out = {k: [tuple(p) for p in features[k]["points"]] for k in ("fort-wall-north", "fort-wall-east", "fort-wall-west", "hill-palisade")}
    for k in ("fort-tower", "fort-cart-gate"):
        out[k] = (features[k]["x"], features[k]["z"])
    return out


def own_materials(mats):
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = tint
            bsdf.inputs["Roughness"].default_value = 0.9
        mats.append(m)
    return mats


def _site():
    """The fort with the keep's and the dungeon's insides, for this script's own `main` only (west_cliff.py and the side entrance take what
    they need from the rest). interior_dressing.py names prefabs (`goods`) and real chests (`containers`); interior_surfaces.py gives the
    faces that look into a floor of the keep the interior kit's slots: planks, joists and the Company's masonry. The old blocks, the
    openings' reveals and everything outside stay as they were."""
    models = os.path.join(_ASSETS, "_Game", "Art", "Environment", "Camp", "models")
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(_LIB["MATERIALS"]) + len(OWN)
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=ROPE))
    STONE_IN = 4                                                      # interior_surfaces' own number for In_Stone
    IN.rules["Tower"] = {OLD: STONE_IN}
    for part in ("Deck", "Joists", "Furniture", "Timber", "Floor", "Iron"):   # OLD and NEW have the numbers of the garrison's logs
        IN.rules.setdefault(part, {}).update({OLD: None, NEW: None})
    K = _KEEP
    X0, X1, Z0, Z1 = K["IX0"], K["IX1"], K["IZ0"], K["IZ1"]
    LOW, STORE, GUARD, UPPER, WATCH, TOP_ = (K[n] for n in ("UNDERCROFT", "STORE", "GUARDROOM", "UPPER", "WATCH", "ROOF"))
    CELLAR, CELL = K["FLOOR"], K["ROOM"]
    CX, CZ = 0.8, -31.0
    AIR = [Room(X0 - 0.12, X1 + 0.12, y, top - 0.03, Z0 - 0.12, Z1 + 0.12) for y, top in ((LOW, STORE), (STORE, GUARD), (GUARD, UPPER), (UPPER, WATCH), (WATCH, TOP_))]
    ANYWHERE = [Room(-50.0, 50.0, -1.0, 9.0, -50.0, 50.0)]
    RESLOT = ("Keep_WatchTable", "Keep_WatchBench", "Keep_GuardTable", "Keep_ArmsRack", "Keep_StoreCasks", "Keep_StoreCrates", "Keep_UndercroftCask", "Underkeep_Bench", "Underkeep_Bucket", "Underkeep_Bedding")

    class FortSite(SiteDressing, Fort):
        def __init__(self, ground, layout):
            super().__init__(ground, layout)
            self.containers = []

        _p = property(lambda self: self._piece)

        def m(self, part):
            return self._piece["meshes"][part]

        def solid(self, name, *box, **kw):
            """Both the fort's own (world x0, x1, y0, y1, z0, z1) and the dressing's (two corners in the piece's frame)."""
            if len(box) >= 6:
                return super().solid(name, *box, **kw)
            lo, hi = box
            self._piece["colliders"].append({"name": name, "centre": [round((a + b) * 0.5, 4) for a, b in zip(lo, hi)],
                                             "size": [round(b - a, 4) for a, b in zip(lo, hi)], "euler": [0.0, 0.0, 0.0]})

        cask, lying = Fort.cask, SiteDressing.cask

        def end_piece(self):
            name = self._piece["name"]
            if name == "Keep":
                shell = {k: v for k, v in self._piece["meshes"].items()}
                rooms = [Room(r[0] - self.o[0], r[1] - self.o[0], r[2] - self.o_y, r[3] - self.o_y, r[4] - self.o[1], r[5] - self.o[1]) for r in
                         ((X0 - 0.12, X1 + 0.12, y, top - 0.03, Z0 - 0.12, Z1 + 0.12) for y, top in ((LOW, STORE), (STORE, GUARD), (GUARD, UPPER), (UPPER, WATCH), (WATCH, TOP_)))]
                IN.piece(shell, rooms, cut=())
            elif name in RESLOT:
                IN.piece(self._piece["meshes"], ANYWHERE, cut=())
            super().end_piece()

        def table(self, name, x, z, y, along_x, stools, lantern=None, half=(0.65, 0.36), all_hours=False):
            super().table(name, x, z, y, along_x, stools, lantern, half, all_hours)   # the modelled stools too: the jitter after them must not move
            self.pieces[name]["colliders"][:] = [c for c in self.pieces[name]["colliders"] if c["name"] != "Stool"]
            for sx, sz in stools:
                self.pieces[name]["goods"].append({"kit": "Seat_KitStool", "position": [round(sx - x, 4), 0.0, round(sz - z, 4)],
                                                   "euler": [0.0, round(math.degrees(math.atan2(x - sx, z - sz)) % 360.0, 2), 0.0], "scale": 1.0, "solid": False, "by": "pivot"})
            for mesh in self.pieces[name]["meshes"].values():        # the stools, the bowl and the mug turned from logs: real ones stand there
                keep = [k for k, f in enumerate(mesh.faces) if min(mesh.verts[v][2] for v in f) < 0.75999
                        and not any(all(math.hypot(-mesh.verts[v][0] - sx + x, -mesh.verts[v][1] - sz + z) < 0.22 for v in f) for sx, sz in stools)]
                mesh.faces, mesh.uvs, mesh.mats, mesh.smooth = ([l[k] for k in keep] for l in (mesh.faces, mesh.uvs, mesh.mats, mesh.smooth))

        # -- writing in world coordinates ---------------------------------------------------------------
        def put(self, y, things):
            """Goods on the floor at `y`: (kit, world x, height over the floor, world z, yaw[, scale[, tilt]])."""
            for kit, x, h, z, *more in things:
                p = self.P(x, y + h, z)
                self.good(kit, p[0], p[1], p[2], *more)

        def worn(self, slot, a, b, half, y, v=(0.0, 1.0)):
            o = self.o
            self.mark(slot, (a[0] - o[0], a[1] - o[1]), (b[0] - o[0], b[1] - o[1]), half, y - self.o_y, v)

        def straw(self, x, y, z, rx, rz, count):
            self.rushes(x - self.o[0], y - self.o_y, z - self.o[1], rx, rz, count)

        def box(self, m, lo, hi, grain, mat):
            m.box(self.P(*lo), self.P(*hi), grain, mat)

        def pegs(self, x, y, z, yaw, cloak=None):
            self.put(y, (("PegRail", x, 1.72, z, yaw),))
            if cloak is not None:
                a = math.radians(yaw)
                self.put(y, (("Cloak_Hung", x + math.cos(a) * cloak + math.sin(a) * 0.03, 1.7, z - math.sin(a) * cloak + math.cos(a) * 0.03, yaw),))

        def crate(self, x, y, z, yaw, w, d, h, name=None):
            p = self.P(x, y, z)
            self.packing(self.m("Furniture"), p[0], p[1], p[2], yaw, w, d, h, name=name)

        def stand(self, name, x, y, z, top=0.44):
            self.side_stool(name, x - self.o[0], z - self.o[1], y=y - self.o_y, top=top)

        def chest_at(self, *a, **kw):
            name, kind, room, x, y, z = a[:6]
            self.container(name, kind, room, x, z, y, *a[6:], **kw)

        def furniture(self):
            super().furniture()
            with self.drawing(0):
                self.rng.seed(5512)
                for old in ("Keep_WatchChest", "Keep_UpperChestA", "Keep_UpperChestB", "Keep_BeddingA", "Keep_BeddingB"):
                    del self.pieces[old]
                for floor in (self.watch_room, self.upper_room, self.guardroom, self.store_room, self.undercroft, self.dungeon):
                    floor()

        def watch_room(self):
            y = WATCH
            self.piece("Keep_WatchThings", CX, CZ, y)
            tx, tz, t = -1.72, -32.75, 0.76
            self.put(y, (("Paper_03", tx + 0.02, t, tz - 0.02, 80.0), ("Scroll_01", tx - 0.2, t, tz + 0.28, 100.0), ("Meal_Mug", tx + 0.22, t, tz + 0.2, 30.0), ("Meal_Bowl", tx + 0.14, t, tz + 0.45, 0.0),
                         ("Inkpot_01", tx - 0.22, t, tz - 0.12, 0.0), ("Bucket_01", 3.5, 0.0, -33.68, 20.0), ("SM_Rope_Bundle_01", 1.3, 0.0, -33.66, 0.0), ("SM_WickedBasket_01a", 0.55, 0.0, -33.66, 40.0)))
            self.pegs(X0, y, -29.45, 90.0, cloak=0.2)
            self.chest_at("KeepWatchChest", "Container_CompanyChest", "KeepWatch", 3.44, y, -29.35, 270.0, (("Item_Arrow", 20), ("Item_Torch", 3), ("Item_Gold", 14)), "Expert", None)
            self.solid("Basket", self.P(0.36, y, -33.86), self.P(1.55, y + 0.35, -33.46))
            self.worn(self.LANE, (2.4, -31.3), (-0.75, -32.3), 0.42, y + 0.006, (0.0, 2.0))
            self.worn(self.LANE, (0.2, -31.95), (-0.9, -29.9), 0.4, y + 0.007, (0.0, 1.5))
            self.end_piece()

        def upper_room(self):
            """Two of the garrison sleep here: a bed, a locker and a stand each."""
            y = UPPER
            self.piece("Keep_UpperThings", CX, CZ, y)
            self.put(y, (("Bed_WorkerPallet", 1.15, 0.0, Z1 - 0.56, 0.0), ("Bed_WorkerPallet", X0 + 0.56, 0.0, -32.3, 270.0)))
            self.stand("BedStand_A", 2.45, y, Z1 - 0.24)
            self.stand("BedStand_B", X0 + 0.24, y, -33.72)
            self.put(y, (("Candle_Dish", 2.45, 0.44, Z1 - 0.24, 0.0), ("Meal_Mug", X0 + 0.26, 0.44, -33.66, 0.0), ("Seat_KitStool", 1.75, 0.0, -33.62, 0.0),
                         ("SM_WickedBasket_01a", -0.75, 0.0, -33.66, 0.0), ("Bucket_01", 3.55, 0.0, -33.68, 0.0)))
            self.pegs(X1, y, -31.75, 270.0, cloak=-0.2)
            self.pegs(-0.35, y, Z0, 0.0)
            self.solid("Basket", self.P(-0.95, y, -33.86), self.P(-0.55, y + 0.3, -33.46))
            self.chest_at("KeepLocker_East", "Container_Footlocker", "KeepUpper", 3.52, y, -29.35, 270.0, (("Item_Bread", 1), ("Item_BoneDice", 1), ("Item_Gold", 6)), "Beginner", None)
            self.chest_at("KeepLocker_South", "Container_Footlocker", "KeepUpper", 0.75, y, -33.72, 0.0, (("Item_TinMug", 1), ("Item_BoneComb", 1), ("Item_Gold", 5)), "Beginner", None)
            self.straw(0.9, y, -29.4, 0.9, 0.2, 14)
            self.straw(-0.85, y, -32.0, 0.2, 0.8, 12)
            self.worn(self.LANE, (2.4, -31.3), (0.0, -30.6), 0.42, y + 0.006, (0.0, 2.0))
            self.end_piece()

        def guardroom(self):
            y = GUARD
            self.piece("Keep_GuardThings", CX, CZ, y)
            tx, tz, t = 2.45, -33.35, 0.76
            self.put(y, (("Meal_Mug", tx - 0.22, t, tz + 0.2, 0.0), ("Meal_Mug", tx + 0.2, t, tz - 0.18, 130.0), ("Meal_Jug", tx - 0.5, t, tz - 0.12, 60.0), ("Meal_BreadChunk", tx - 0.02, t, tz - 0.02, 20.0), ("Meal_Plate", tx - 0.42, t, tz + 0.18, 0.0),
                         ("Seat_Settle", 0.25, 0.0, Z1 - 0.29, 180.0), ("Bucket_01", -1.25, 0.0, -28.24, 60.0), ("SM_Rope_Bundle_01", -1.9, 0.0, -31.1, 10.0)))
            furn = self.m("Furniture")
            for a, b, h in ((0.12, 0.1, 0.2), (0.05, 0.15, 0.9)):       # dice
                p = self.P(tx + a, y + t + 0.008, tz + b)
                furn.framed(p, (math.cos(h), 0.0, math.sin(h)), (0.0, 1.0, 0.0), (-math.sin(h), 0.0, math.cos(h)), (0.008, 0.008, 0.008), 0, self.TOP)
            p = self.P(-1.82, y, -28.38)                                # the water butt
            self.standing(furn, p[0], p[2], p[1], 0.29, 0.8, name="WaterButt")
            self.pegs(1.15, y, Z0, 0.0, cloak=0.25)
            self.pegs(X1, y, -28.75, 270.0, cloak=0.1)
            self.worn(self.MUD, (-0.31, -33.9), (-0.31, -32.7), 0.5, y + 0.008)
            self.worn(self.MUD, (3.7, -31.58), (2.4, -31.58), 0.5, y + 0.008)
            self.worn(self.LANE, (-0.31, -32.9), (0.4, -30.9), 0.45, y + 0.006, (0.0, 1.5))
            self.worn(self.LANE, (2.7, -31.58), (-0.9, -30.4), 0.42, y + 0.007, (0.0, 2.0))
            self.end_piece()

        def store_room(self):
            y = STORE
            self.piece("Keep_StoreThings", CX, CZ, y)
            f = self.m("Furniture")
            z0, z1 = -31.3, -29.55                                      # a rack on the west wall
            for z in (z0 + 0.03, z1 - 0.03):
                for x in (X0 + 0.04, X0 + 0.42):
                    self.box(f, (x - 0.03, y, z - 0.03), (x + 0.03, y + 1.62, z + 0.03), 1, self.OAK)
            for h in (0.28, 0.86, 1.44):
                self.box(f, (X0 + 0.01, y + h - 0.035, z0), (X0 + 0.45, y + h, z1), 2, self.BOARD)
            self.solid("Rack", self.P(X0, y, z0), self.P(X0 + 0.45, y + 1.62, z1))
            x = X0 + 0.23
            self.put(y, (("Jug_01", x, 0.28, -31.0, 0.0), ("Jug_02", x, 0.28, -30.68, 80.0), ("SM_WickedBasket_01a", x, 0.28, -30.2, 90.0), ("Jug_03", x, 0.28, -29.8, 200.0),
                         ("SM_FoodKitBread_01a", x, 0.86, -31.0, 90.0), ("Glass_Jar_01", x, 0.86, -30.55, 0.0), ("Glass_Jar_02", x - 0.05, 0.86, -30.3, 0.0), ("SM_Bottle_01a", x + 0.04, 0.86, -30.1, 0.0), ("SM_Bottle_03a", x - 0.06, 0.86, -29.95, 0.0),
                         ("SM_Rope_Bundle_01", x, 1.44, -30.9, 0.0, 0.5), ("SM_WickedBasket_01a", x, 1.44, -30.1, 80.0),
                         ("SM_Sack_02", 0.55, 0.0, -33.55, 5.0), ("SM_Sack_02", 1.3, 0.0, -33.57, 175.0), ("SM_Sack_02", 0.9, 0.23, -33.6, 12.0), ("SM_Sack_01", 3.4, 0.0, -30.95, 80.0)))
            self.solid("Sacks", self.P(0.15, y, -33.95), self.P(1.75, y + 0.42, -33.25))
            self.solid("Sack", self.P(3.12, y, -31.2), self.P(3.75, y + 0.45, -30.7))
            self.chest_at("KeepSupplyChest", "Container_CompanyChest", "KeepStore", 3.44, y, -32.05, 270.0, (("Item_SaltPork", 2), ("Item_TallowCandle", 3), ("Item_Arrow", 10)), "Beginner", None)
            self.worn(self.LANE, (2.6, -30.2), (0.0, -31.9), 0.42, y + 0.006, (0.0, 2.0))
            self.end_piece()

        def undercroft(self):
            """Bare, as its artwork: what nobody came down for again."""
            y = LOW
            self.piece("Keep_UndercroftThings", CX, CZ, y)
            self.crate(-1.72, y, -28.5, 8.0, 0.72, 0.6, 0.54, name="Crate_A")
            self.crate(-1.74, y + 0.54, -28.52, -9.0, 0.5, 0.42, 0.36)
            self.put(y, (("SM_Rope_Bundle_01", -0.95, 0.0, -28.4, 0.0), ("SM_Sack_02", 1.75, 0.0, -33.6, 172.0)))
            self.worn(self.LANE, (-1.0, -32.1), (2.0, -30.6), 0.6, y + 0.012, (0.0, 2.0))
            self.end_piece()

        def dungeon(self):
            y = CELLAR
            self.piece("Underkeep_Things", 4.7, -40.0, y)
            # the watch's corner by the ladder's corridor, a prisoner's straw in the far one
            self.crate(1.72, y, -42.95, 4.0, 0.7, 0.62, 0.6, name="Crate")
            self.put(y, (("Seat_KitStool", 2.55, 0.0, -42.75, 280.0), ("Meal_Mug", 1.62, 0.6, -42.82, 0.0), ("Candle_Dish", 1.86, 0.6, -43.06, 0.0), ("Book_06", 1.62, 0.6, -43.08, 70.0),
                         ("Meal_Bowl", 6.0, 0.0, -37.35, 0.0), ("Meal_Jug", 6.02, 0.0, -37.0, 40.0)))
            for k, (rx, rz, n) in enumerate(((0.75, 0.42, 110), (0.6, 0.32, 110), (0.95, 0.6, 40))):
                self.straw(7.35, y + 0.012 * (k % 2) + 0.004, -37.05, rx, rz, n)
            self.straw(5.4, y + 0.004, -37.4, 0.8, 0.3, 10)
            for a, b, half in (((1.3, -40.1), (4.6, -39.5), 0.75), ((4.1, -39.7), (2.75, -36.7), 0.65), ((4.0, -39.9), (7.6, -40.0), 0.6)):
                self.worn(self.LANE, a, b, half, y + 0.012, (0.0, 2.0))
            self.end_piece()
            self.pallet("Underkeep_Bedding", 7.15, CELL[3] - 0.5, y, True)   # a prisoner's

    return FortSite


def main():
    out = os.path.dirname(_HERE)
    FortSite = _site()
    fort = FortSite(Ground(os.path.join(_HERE, "fort_ground.json")), read_layout())
    fort.build()

    name = "FortWalls"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in fort.pieces.values():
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
    mats = own_materials(list(materials())) + FortSite.materials(bpy)
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "baseWorldY": BASE, "lines": {k: [list(p) for p in v] for k, v in fort.lines.items()},
             "replacedPalisade": "hill-palisade", "tower": list(fort.tower_at), "cartGate": list(fort.gate_at),
             "triangles": triangles, "total": sum(triangles.values()), "pieces": list(fort.pieces.values()), "anchors": fort.anchors,
             "holes": [list(h) for h in _KEEP["HOLES"]], "restricted": fort.restricted,
             "containers": fort.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(fort.pieces), "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("fort walls:", result)
