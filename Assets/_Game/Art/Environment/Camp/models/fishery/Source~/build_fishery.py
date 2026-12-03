"""Area 1 docks fishery: the smokehouse (one room, the only one the player enters), the salting lean-to, the cart
shed, the drying racks, the gutting station, the net yard, the two skiffs, and the pier that continues the warehouse
quay (landing stage, finger, T-head, stair, float), built piece by piece.

Run in Blender (5.x):  blender -b -P build_fishery.py
or from a session:      runpy.run_path(r"...\\build_fishery.py", run_name="__main__")

Reads   fishery_ground.json (Tools/World/Capture Fishery Ground: the terrain's heights under the beach and the pier).
Writes  ../Fishery.fbx, ../Fishery.json (pieces with their colliders, walk surfaces, Not Walkable volumes, lights;
        the anchors FisheryBuilder and the tests read) and Fishery.blend (the built objects only: this script is
        the source).

The mesh helpers, the materials and the FBX export are the warehouse's: this script loads
../../warehouse/Source~/build_warehouse.py as a library (Camp/CLAUDE.md -> One wood, by construction). In Unity the
cloth slot (Wh_Tarp) is remapped to sackcloth for this model.

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z), so y 0 is the quay's deck. The
beach slopes (up to 0.45 m per metre near the water): every beach piece stands on the captured ground at its own
origin, its posts and legs reach down to the ground round it, and a piece that must be level (the smokehouse floor,
a table) is set on the highest ground under it. Each piece is modelled round its own origin, unturned: the parts
file gives its position and yaw. Sizes the game depends on are the constants of the first block
(FISHERY_CONCEPTS.md -> Build brief).
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
Mesh, norm, cross, materials, export = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
CLOTH = TARP                          # remapped to sackcloth in the model importer

# --- Build brief (world x, z) ---------------------------------------------------------------------
CENTRE = (-24.0, 65.5)               # the layout's staging-yard: the prefab's origin
WATER = -2.0
SMOKE = (-36.5, 65.0)                # smokehouse centre; 3 x 3.5 m, ridge along z, door in the south gable
SMOKE_HALF = (1.5, 1.75)
SMOKE_WALL = 2.6                     # top of the wall plates above the floor
SMOKE_DOOR = (-0.5, 0.5, 2.1)        # south gable: x from, x to, head
SMOKE_PIT = (0.0, 0.7)               # fire pit, in the smokehouse's frame
LEANTO = (-36.95, 69.3)              # salting lean-to centre; 2.5 (x) x 4 (z), back to the fence (west), open east
LEANTO_HALF = (1.25, 2.0)
LEANTO_BACK, LEANTO_FRONT = 2.0, 2.6 # underside of its roof
BARRELS = (-34.5, 70.5)
FIREWOOD = (-34.72, 65.0)            # against the smokehouse's east wall, 2.4 m along z
BLOCK = (-34.2, 62.8)
SHED = (-29.0, 65.5)                 # cart shed centre; 6 (x) x 5 (z), open south
SHED_HALF = (3.0, 2.5)
SHED_FRONT, SHED_BACK = 3.15, 2.45   # underside of its roof above the ground at its centre
CART = (-30.5, 65.6, 180.0)          # x, z, yaw: shafts toward the road
BROKEN_CART = (-24.6, 61.6, 30.0)
LOOSE_WHEEL = (-23.3, 62.9)
RACKS = ((-22.0, 62.8), (-20.6, 64.6), (-22.0, 66.4))   # 4 m along x, rails at 1.3 and 1.9
RACK_LEN = 4.0
GUTTING = (-21.0, 70.0)
NET_RACKS = ((-15.5, 64.2, 0.0), (-12.6, 65.7, 25.0))   # 3 m wide, 1.8 m high (under 2 m east of x -12)
BENCH = (-14.2, 66.9, 10.0)
TRAPS = (-11.2, 64.5)
SKIFF_SLIP = (-12.3, 68.6, 0.0)      # on rollers, bow toward the water
SKIFF_TAR = (-16.2, 68.6, 80.0)      # keel-up on trestles
TAR_POT = (-16.6, 69.7)
SKIFF = (4.2, 0.675, 0.5)            # length, half beam, depth
# The pier: deck top at world y 0, the quay's
DECK_Y = 0.0
STAGE = (-2.8, 6.5, 62.0, 65.5)      # min x, max x (the quay's west end), min z, max z
BEACH_RAMP = (-4.5, 62.5, 65.0)      # planks from the stage's west end down to the beach: its foot's x, min z, max z
FINGER = (-1.2, 1.2, 65.5, 73.5)
HEAD = (-5.0, 6.0, 73.5, 76.0)
STAIR = (74.2, 75.2, 7, 0.25, 0.4)   # min z, max z, steps, rise, going: down to the west from the head's west edge
FLOAT_SIZE = 2.3
FLOAT_TOP = -1.75                    # 0.25 m over the water
POST_TOP = 0.9                       # mooring posts above the deck
WAYPOINTS = ((0.9, 64.6), (-4.0, 74.6), (5.2, 74.6))   # the Dock Guard's WP_0_Shore, WP_1_WestTip, WP_2_EastTip
BOAT = (6.88, 75.30, 282.0)          # the Sites tool's punt, where it was moored at the old pier head
PIER_AREA = (-10.2, 6.5, 63.5, 77.3, -2.6, 3.4)   # the restricted box over the pier and the float: x, x, z, z, y, y

# --- Construction ---------------------------------------------------------------------------------
PLANK = 0.05
WALL_BOX = 0.2
NOT_WALKABLE = ("Roof", "Props", "Hull")
IGNORED = ("Fish", "Net", "Iron", "Cloth")     # everything else (Frame, Walls, Floor, Deck) is baked as it is:
# a scene bake collects render meshes, not the walk boxes, so the deck planks are what agents walk on


class Ground:
    def __init__(self, path):
        with open(path) as f:
            d = json.load(f)
        self.h, self.min_x, self.min_z, self.step = d["heights"], d["minX"], d["minZ"], d["step"]
        self.columns, self.rows = d["columns"], d["rows"]

    def at(self, x, z):
        fx, fz = (x - self.min_x) / self.step, (z - self.min_z) / self.step
        if not (0.0 <= fx <= self.columns - 1 and 0.0 <= fz <= self.rows - 1):
            raise ValueError("ground asked at (%.2f, %.2f), outside the capture" % (x, z))
        ix, iz = min(int(fx), self.columns - 2), min(int(fz), self.rows - 2)
        tx, tz = fx - ix, fz - iz
        a = self.h[iz][ix] * (1 - tx) + self.h[iz][ix + 1] * tx
        b = self.h[iz + 1][ix] * (1 - tx) + self.h[iz + 1][ix + 1] * tx
        return a * (1 - tz) + b * tz


class Frame:
    """A frame inside a piece: origin `o`, turned yaw (about y, Unity's sense), pitch (about x: +z rises) and roll
    (about z: +x rises)."""

    def __init__(self, o=(0.0, 0.0, 0.0), yaw=0.0, pitch=0.0, roll=0.0):
        y, p, r = (math.radians(a) for a in (yaw, pitch, roll))

        def rot(v):
            x, h, z = v
            x, h = x * math.cos(r) - h * math.sin(r), x * math.sin(r) + h * math.cos(r)
            h, z = h * math.cos(p) - z * math.sin(p), h * math.sin(p) + z * math.cos(p)
            x, z = x * math.cos(y) + z * math.sin(y), -x * math.sin(y) + z * math.cos(y)
            return (x, h, z)

        self.o = list(o)
        self.ax, self.ay, self.az = rot((1.0, 0.0, 0.0)), rot((0.0, 1.0, 0.0)), rot((0.0, 0.0, 1.0))

    def vec(self, x, y, z):
        return [self.ax[k] * x + self.ay[k] * y + self.az[k] * z for k in range(3)]

    def pt(self, x, y, z):
        v = self.vec(x, y, z)
        return [self.o[k] + v[k] for k in range(3)]

    def sub(self, o, yaw=0.0, pitch=0.0, roll=0.0):
        inner, out = Frame((0.0, 0.0, 0.0), yaw, pitch, roll), Frame()
        out.o = self.pt(*o)
        out.ax, out.ay, out.az = self.vec(*inner.ax), self.vec(*inner.ay), self.vec(*inner.az)
        return out

    def box(self, m, lo, hi, grain, mat, **kw):
        lo, hi = [min(lo[i], hi[i]) for i in range(3)], [max(lo[i], hi[i]) for i in range(3)]
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        m.framed(self.pt(*mid), self.ax, self.ay, self.az, [(hi[i] - lo[i]) * 0.5 for i in range(3)], grain, mat, **kw)

    def log(self, m, a, b, radius, mat, **kw):
        m.log(self.pt(*a), self.pt(*b), radius, mat, **kw)

    def beam(self, m, a, b, width, depth, mat, up=(0.0, 1.0, 0.0), extend=0.0):
        m.beam(self.pt(*a), self.pt(*b), width, depth, mat, up=self.vec(*up), extend=extend)


I = Frame()


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


class Fishery:
    def __init__(self, ground, seed=83):
        self.g = ground
        self.rng = random.Random(seed)
        self.pieces = {}
        self._p = None
        self.anchors = {}

    # -- pieces and the parts file -----------------------------------------------------------------
    def piece(self, name, wx, wz, yaw=0.0, base=None):
        """Starts a piece at world (wx, wz), turned `yaw`, its y 0 at `base` (None: the ground there)."""
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def end(self):
        self._p = None

    def m(self, part):
        return self._p["meshes"][part]

    def world(self, x, z):
        wx, _, wz, a = self._w
        return (wx + x * math.cos(a) + z * math.sin(a), wz - x * math.sin(a) + z * math.cos(a))

    def loc(self, wx, wz):
        ox, _, oz, a = self._w
        dx, dz = wx - ox, wz - oz
        return (dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a))

    def gl(self, x, z):
        """The ground under the piece's (x, z), in its frame."""
        return self.g.at(*self.world(x, z)) - self._w[1]

    def _box(self, name, centre, size, euler):
        return {"name": name, "centre": [round(c, 4) for c in centre], "size": [round(abs(c), 4) for c in size], "euler": [round(c, 3) for c in euler]}

    def solid(self, name, lo, hi, euler=(0.0, 0.0, 0.0), block=None, collide=True):
        """A box of the piece's frame: a collider, and a Not Walkable volume grown by `block` (None: none)."""
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        size = [abs(hi[i] - lo[i]) for i in range(3)]
        if collide:
            self._p["colliders"].append(self._box(name, mid, size, euler))
        if block is not None:
            self._p["notWalkable"].append(self._box(name, (mid[0], mid[1], mid[2]), (size[0] + block, max(size[1], 1.2) + 0.6, size[2] + block), euler))

    def turned(self, name, centre, size, euler):
        self._p["colliders"].append(self._box(name, centre, size, euler))

    def walk(self, name, centre, size, euler=(0.0, 0.0, 0.0)):
        self._p["walk"].append(self._box(name, centre, size, euler))

    def anchor(self, name, *values):
        self.anchors[name] = [round(v, 3) for v in values]

    # -- small things ------------------------------------------------------------------------------
    def boards(self, m, runs_x, a, b, line, top, foot, thick=0.03, skip=None):
        """Upright boards from `a` to `b` on `line`; `top` and `foot` are heights or functions of the place along."""
        k = 0
        for r0, r1 in m.rows(a, b, 0.15):
            mid = (r0 + r1) * 0.5
            t = (top(mid) if callable(top) else top) - self.rng.uniform(0.0, 0.03)
            f = foot(mid) if callable(foot) else foot
            if skip and skip[0] < mid < skip[1]:
                f = skip[2]
            if t - f < 0.05:
                continue
            d = 0.012 if k % 2 else 0.0
            lo, hi = ((r0 + 0.003, f, line - thick * 0.5 + d), (r1 - 0.003, t, line + thick * 0.5 + d)) if runs_x else \
                     ((line - thick * 0.5 + d, f, r0 + 0.003), (line + thick * 0.5 + d, t, r1 - 0.003))
            m.box(lo, hi, 1, WOOD)
            k += 1

    def barrel(self, m, x, z, y=None, radius=0.29, height=0.82, name=None, f=I):
        """A stave barrel standing at (x, z) of frame `f`: three rings of staves and two hoops."""
        y = self.gl(x, z) - 0.03 if y is None else y
        for y0, y1, r in ((0.0, height * 0.3, radius * 0.93), (height * 0.3, height * 0.7, radius), (height * 0.7, height, radius * 0.93)):
            f.log(m, (x, y + y0, z), (x, y + y1, z), r, FRAME, sides=10, rings=2, wobble=0.0)
        for h in (height * 0.22, height * 0.78):
            f.log(m, (x, y + h - 0.016, z), (x, y + h + 0.016, z), radius * 0.985, TAR, sides=10, rings=2, wobble=0.0)
        if name:
            self.solid(name, (x - radius, y, z - radius), (x + radius, y + height, z + radius), block=0.1)

    def lying_barrel(self, m, x, z, yaw, radius=0.29, height=0.82, name=None):
        f = Frame((x, self.gl(x, z) + radius - 0.03, z), yaw)
        for z0, z1, r in ((-height * 0.5, -height * 0.2, radius * 0.93), (-height * 0.2, height * 0.2, radius), (height * 0.2, height * 0.5, radius * 0.93)):
            f.log(m, (0.0, 0.0, z0), (0.0, 0.0, z1), r, FRAME, sides=10, rings=2, wobble=0.0)
        if name:
            self.solid(name, (x - 0.42, self.gl(x, z), z - 0.42), (x + 0.42, self.gl(x, z) + radius * 2.0, z + 0.42), block=0.1)

    def crate(self, m, x, y, z, s, yaw=0.0):
        f = Frame((x, y, z), yaw)
        h = s * 0.5
        f.box(m, (-h + 0.02, 0.0, -h + 0.02), (h - 0.02, s * 0.82, h - 0.02), 0, WOOD)
        for sz in (-1, 1):
            for yy in (0.06, s * 0.82 - 0.14):
                f.box(m, (-h, yy, sz * h - 0.02), (h, yy + 0.08, sz * h + 0.02), 0, FRAME)
                f.box(m, (sz * h - 0.02, yy, -h), (sz * h + 0.02, yy + 0.08, h), 2, FRAME)

    def sack(self, m, x, y, z, yaw=0.0, flat=False):
        f = Frame((x, y, z), yaw)
        size = (0.3, 0.11, 0.2) if flat else (0.22, 0.3, 0.17)
        m.framed(f.pt(0.0, size[1], 0.0), f.ax, f.ay, f.az, size, 0, CLOTH, mode="stone", jitter=0.14)

    def trap(self, m, x, y, z, yaw=0.0, lying=True):
        """A wicker fish trap: three hoops and six withies, narrowed to its mouth. Open basket work."""
        f = Frame((x, y, z), yaw)
        r, n = 0.21, 0.56
        g = f.sub((0.0, r, 0.0)) if lying else f.sub((0.0, n * 0.5, 0.0), pitch=90.0)   # its axis along g's z
        hoops = ((-n * 0.5, r * 0.8), (0.0, r), (n * 0.5, r * 0.55))
        for hz, hr in hoops:
            for k in range(6):
                a = 2.0 * math.pi * k / 6
                m.framed(g.pt(hr * math.cos(a), hr * math.sin(a), hz), g.vec(-math.sin(a), math.cos(a), 0.0), g.vec(math.cos(a), math.sin(a), 0.0), g.az,
                         (hr * math.tan(math.pi / 6) + 0.006, 0.011, 0.011), 0, ROPE)
        for k in range(6):
            a = 2.0 * math.pi * (k + 0.5) / 6
            for (z0, r0), (z1, r1) in zip(hoops, hoops[1:]):
                g.beam(m, (r0 * math.cos(a), r0 * math.sin(a), z0), (r1 * math.cos(a), r1 * math.sin(a), z1), 0.016, 0.016, ROPE, up=(math.cos(a), math.sin(a), 0.0))

    def fish(self, m, x, top, z, along):
        """A split fish hung by the tail from (x, top, z): `along` is the axis its flat side runs on (0 or 2)."""
        rng = self.rng
        ln, w, t = rng.uniform(0.34, 0.46), rng.uniform(0.1, 0.15), 0.028
        lean = rng.uniform(-0.02, 0.02)
        belly = top - ln * 0.62
        for y0, y1, narrow_top, narrow_bottom in ((belly, top, 0.2, 1.0), (top - ln, belly, 1.0, 0.5)):
            half = [t * 0.5, (y1 - y0) * 0.5, t * 0.5]
            half[along] = w * 0.5
            mid = [x, (y0 + y1) * 0.5, z]
            mid[along] += lean * (1.0 if y0 == belly else 0.3)

            def skew(c, mid=mid, a=narrow_top, b=narrow_bottom):
                c = list(c)
                c[along] = mid[along] + (c[along] - mid[along]) * (a if c[1] > mid[1] else b)
                return c

            m.box([mid[i] - half[i] for i in range(3)], [mid[i] + half[i] for i in range(3)], 1, ROPE, skew=skew, mode="stone")

    def wheel(self, m, f, c, radius=0.42):
        """A spoked cart wheel in frame `f`, its axle along f's x, its centre at `c`."""
        n = 10
        for k in range(n):
            a = 2.0 * math.pi * k / n
            o = f.pt(c[0], c[1] + radius * math.cos(a), c[2] + radius * math.sin(a))
            m.framed(o, f.vec(0.0, -math.sin(a), math.cos(a)), f.vec(0.0, math.cos(a), math.sin(a)), f.ax,
                     (radius * math.sin(math.pi / n) + 0.012, 0.035, 0.03), 0, FRAME)
        for k in range(6):
            a = 2.0 * math.pi * (k + 0.5) / 6
            m.beam(f.pt(*c), f.pt(c[0], c[1] + (radius - 0.03) * math.cos(a), c[2] + (radius - 0.03) * math.sin(a)), 0.04, 0.04, WOOD, up=f.ax)
        f.log(m, (c[0] - 0.09, c[1], c[2]), (c[0] + 0.09, c[1], c[2]), 0.075, FRAME, sides=6, rings=2, wobble=0.0)

    def cart(self, m, f, wheels=(True, True)):
        """A two-wheeled handcart in frame `f` (origin on the axle's middle, shafts toward +z)."""
        for x0, x1 in m.rows(-0.5, 0.5, 0.17):
            f.box(m, (x0 + 0.003, 0.09, -0.8), (x1 - 0.003, 0.125, 0.8), 2, WOOD)
        for sx in (-1, 1):
            for k, y in enumerate((0.125, 0.3)):
                f.box(m, (sx * 0.5 - 0.016, y + 0.004, -0.8), (sx * 0.5 + 0.016, y + 0.165, 0.8), 2, WOOD)
            for z in (-0.72, 0.0, 0.72):
                f.box(m, (sx * 0.535 - 0.02, 0.02, z - 0.03), (sx * 0.535 + 0.02, 0.5, z + 0.03), 1, FRAME)
            f.beam(m, (sx * 0.46, 0.05, -0.8), (sx * 0.4, 0.05, 2.3), 0.07, 0.07, FRAME)
        f.box(m, (-0.5, 0.125, -0.816), (0.5, 0.46, -0.784), 0, WOOD)
        f.log(m, (-0.72, 0.0, 0.0), (0.72, 0.0, 0.0), 0.045, FRAME, sides=6, rings=2, wobble=0.0)
        for sx, on in zip((-1, 1), wheels):
            if on:
                self.wheel(m, f, (sx * 0.64, 0.0, 0.0))

    def hull(self, m, f):
        """A small double-ended skiff in frame `f`: origin under the keel amidships, +z the bow."""
        length, beam, depth = SKIFF
        rows, edge = [], []
        n = 9
        for i in range(n):
            t = -1.0 + 2.0 * i / (n - 1)
            z = t * length * 0.5
            b = max(beam * (1.0 - abs(t) ** 2.3), 0.025)
            y0, h = 0.14 * t * t, depth + 0.13 * t * t
            sect = [(-b, h), (-b * 0.86, y0 + (h - y0) * 0.48), (-b * 0.48, y0 + (h - y0) * 0.1), (0.0, y0),
                    (b * 0.48, y0 + (h - y0) * 0.1), (b * 0.86, y0 + (h - y0) * 0.48), (b, h)]
            rows.append([f.pt(x, y, z) for x, y in sect])
            edge.append((b, h, z))
        m.sheet(rows, TAR)
        for (b0, h0, z0), (b1, h1, z1) in zip(edge, edge[1:]):
            for s in (-1, 1):
                f.beam(m, (s * b0, h0, z0), (s * b1, h1, z1), 0.035, 0.05, FRAME)
        f.box(m, (-0.03, -0.035, -length * 0.5 + 0.45), (0.03, 0.03, length * 0.5 - 0.45), 2, FRAME)
        for s in (-1, 1):
            f.beam(m, (0.0, 0.1, s * (length * 0.5 - 0.12)), (0.0, depth + 0.3, s * (length * 0.5 + 0.03)), 0.06, 0.08, FRAME, up=(0.0, 0.0, 1.0))
        for z in (-1.05, 0.0, 1.05):
            t = z / (length * 0.5)
            b = beam * (1.0 - abs(t) ** 2.3) * 0.9
            f.box(m, (-b, depth * 0.56, z - 0.1), (b, depth * 0.56 + 0.03, z + 0.1), 0, WOOD)

    def table(self, m, hx, hz, top, legs_to):
        """A heavy table of split planks round the piece's origin; `legs_to(x, z)` is where each leg ends."""
        for z0, z1 in m.rows(-hz, hz, 0.17):
            ln = hx + self.rng.uniform(-0.03, 0.03)
            m.box((-ln, top - 0.06, z0 + 0.003), (ln, top, z1 - 0.003), 0, WOOD)
        for sx in (-1, 1):
            x = sx * (hx - 0.25)
            m.box((x - 0.04, top - 0.15, -hz + 0.05), (x + 0.04, top - 0.06, hz - 0.05), 2, FRAME)
            for sz in (-1, 1):
                z = sz * (hz - 0.1)
                m.box((x - 0.045, legs_to(x, z), z - 0.045), (x + 0.045, top - 0.06, z + 0.045), 1, FRAME)
        m.box((-hx + 0.25, top - 0.5, -0.03), (hx - 0.25, top - 0.43, 0.03), 0, FRAME)

    def trough(self, m, f, half, y):
        """A wash trough hollowed from a log, along f's x."""
        f.box(m, (-half, y, -0.2), (half, y + 0.08, 0.2), 0, FRAME)
        for s in (-1, 1):
            f.box(m, (-half, y + 0.08, s * 0.2 - 0.045), (half, y + 0.34, s * 0.2 + 0.045), 0, FRAME)
            f.box(m, (s * half - 0.06, y + 0.08, -0.16), (s * half + 0.06, y + 0.34, 0.16), 2, FRAME)

    def fire_ring(self, m, x, z, radius, y=0.0):
        rng = self.rng
        stones = 10
        for i in range(stones):
            a = 2.0 * math.pi * i / stones + rng.uniform(-0.08, 0.08)
            r = radius + rng.uniform(-0.03, 0.03)
            m.stone((x + r * math.cos(a), y + 0.07, z + r * math.sin(a)), (rng.uniform(0.2, 0.28), rng.uniform(0.14, 0.19), rng.uniform(0.16, 0.2)), yaw=a + math.pi * 0.5)
        m.log((x, y - 0.02, z), (x, y + 0.035, z), radius - 0.08, TAR, sides=10, rings=2, wobble=0.0)   # ash
        for i in range(4):   # half-burnt logs
            a = rng.uniform(0.0, math.pi)
            m.log((x - 0.22 * math.cos(a), y + 0.06 + i * 0.02, z - 0.22 * math.sin(a)), (x + 0.22 * math.cos(a), y + 0.09 + i * 0.03, z + 0.22 * math.sin(a)),
                  0.04, TAR, sides=6, rings=2, wobble=0.0)

    # -- the smokehouse ----------------------------------------------------------------------------
    def smokehouse(self):
        rng = self.rng
        (cx, cz), (hx, hz), wall = SMOKE, SMOKE_HALF, SMOKE_WALL
        steps = [i / 6.0 for i in range(-6, 7)]
        floor = max(self.g.at(cx + a * hx, cz + b * hz) for a in steps for b in steps) + 0.04   # level, on the highest ground under it
        self.piece("Smokehouse", cx, cz, 0.0, base=floor)
        frame, walls, roof, fl, props, fish, iron = (self.m(n) for n in ("Frame", "Walls", "Roof", "Floor", "Props", "Fish", "Iron"))
        d0, d1, head = SMOKE_DOOR
        P = 0.14
        px, pz = hx - 0.04 - P * 0.5, hz - 0.04 - P * 0.5
        posts = [(sx * px, sz * pz) for sx in (-1, 1) for sz in (-1, 1)] + [(sx * px, 0.0) for sx in (-1, 1)] + \
                [(d0 - P * 0.5, -pz), (d1 + P * 0.5, -pz), (0.0, pz)]
        for x, z in posts:
            frame.box((x - P * 0.5, self.gl(x, z) - 0.35, z - P * 0.5), (x + P * 0.5, wall - 0.14, z + P * 0.5), 1, FRAME)
        for sx in (-1, 1):   # plates and girts along the long walls
            frame.box((sx * px - P * 0.5, wall - 0.14, -hz + 0.02), (sx * px + P * 0.5, wall, hz - 0.02), 2, FRAME)
            frame.box((sx * px - 0.04, 1.2, -pz), (sx * px + 0.04, 1.31, pz), 2, FRAME)
        for sz in (-1, 1):   # tie beams on the gables, a girt where there is no door
            frame.box((-px, wall - 0.14, sz * pz - P * 0.5), (px, wall, sz * pz + P * 0.5), 0, FRAME)
        frame.box((-px, 1.2, pz - 0.04), (px, 1.31, pz + 0.04), 0, FRAME)
        for a, b in ((-px, d0 - P), (d1 + P, px)):
            frame.box((a, 1.2, -pz - 0.04), (b, 1.31, -pz + 0.04), 0, FRAME)
        frame.box((d0 - P, head, -pz - 0.06), (d1 + P, head + 0.13, -pz + 0.06), 0, FRAME)   # the door's lintel
        for z in (-0.9, 0.9):   # ties across the room: the high pole rests on them
            frame.box((-px, wall - 0.14, z - 0.05), (px, wall - 0.02, z + 0.05), 0, FRAME)

        def gable(x):
            return wall + (hx - abs(x)) - 0.06     # 45 degrees

        for sx in (-1, 1):
            self.boards(walls, False, -hz, hz, sx * (hx - 0.02), wall - 0.01, lambda z, sx=sx: self.gl(sx * hx, z) - 0.12)
        self.boards(walls, True, -hx, hx, hz - 0.02, gable, lambda x: self.gl(x, hz) - 0.12)
        self.boards(walls, True, -hx, hx, -hz + 0.02, gable, lambda x: self.gl(x, -hz) - 0.12, skip=(d0, d1, head + 0.12))
        # the floor: packed earth, level, a slab that fills the fall of the ground under it
        fl.box((-hx + 0.06, -1.1, -hz + 0.06), (hx - 0.06, 0.0, hz - 0.06), 0, EARTH, skip=((1, 0),), mode="stone")
        self.walk("Floor_Walk", (0.0, -0.1, 0.0), (hx * 2.0 - 0.12, 0.2, hz * 2.0 - 0.12))
        out = self.gl(0.0, -hz - 0.4)
        fl.box((d0 - 0.1, out - 0.1, -hz - 0.5), (d1 + 0.1, -0.02, -hz + 0.02), 0, FRAME)   # a plank threshold
        self.walk("Step_Door", (0.0, -0.12, -hz - 0.24), (d1 - d0 + 0.2, 0.2, 0.52))
        # the roof: boards down the slope, board on board, short of the ridge so the smoke gets out; a raised cap
        K = math.sqrt(0.5)
        slope = (hx + 0.32) / K
        peak_y = wall + hx
        for side in (-1, 1):
            down, normal = (side * K, -K, 0.0), (side * K, K, 0.0)
            k = 0
            for za, zb in roof.rows(-hz - 0.28, hz + 0.28, 0.16):
                lift = 0.024 if k % 2 else 0.0
                rag = rng.uniform(-0.05, 0.06)
                a, b = 0.07, slope + rag
                o = [0.0 + down[i] * (a + b) * 0.5 + normal[i] * (0.012 + lift) for i in range(3)]
                o[1] += peak_y
                o[2] = (za + zb) * 0.5
                roof.framed(o, down, normal, (0.0, 0.0, 1.0), ((b - a) * 0.5, 0.012, (zb - za) * 0.5 + (0.012 if k % 2 else -0.003)), 0, WOOD)
                k += 1
            for t in (0.3, 0.72):   # battens across the boards
                o = [down[i] * slope * t + normal[i] * 0.065 for i in range(3)]
                o[1] += peak_y
                roof.framed(o, (0.0, 0.0, 1.0), normal, down, (hz + 0.3, 0.02, 0.035), 0, FRAME)
            o = [down[i] * 0.13 + normal[i] * 0.11 for i in range(3)]   # the cap, lifted off the boards
            o[1] += peak_y
            roof.framed(o, (0.0, 0.0, 1.0), normal, down, (hz + 0.33, 0.014, 0.15), 0, FRAME)
            for z in (-pz, -0.9, 0.0, 0.9, pz):   # pole rafters
                frame.log((side * 0.02, peak_y - 0.07, z), (side * (hx + 0.2), wall - 0.2 + 0.07, z), 0.045, FRAME, sides=6, rings=2, wobble=0.0)
            self.turned("Roof_%s" % ("West" if side < 0 else "East"), (side * hx * 0.5, wall + hx * 0.5, 0.0), (hx / K + 0.6, 0.16, hz * 2.0 + 0.5),
                        (0.0, 0.0, -side * 45.0))
        frame.box((-0.05, peak_y - 0.2, -hz - 0.2), (0.05, peak_y - 0.06, hz + 0.2), 2, FRAME)   # ridge pole
        # walls' colliders
        low = -1.1
        for sx, name in ((-1, "Wall_West"), (1, "Wall_East")):
            self.solid(name, (sx * hx - (WALL_BOX if sx > 0 else 0.0), low, -hz), (sx * hx + (WALL_BOX if sx < 0 else 0.0), wall, hz))
        self.solid("Wall_North", (-hx, low, hz - WALL_BOX), (hx, wall, hz))
        self.solid("Wall_South_W", (-hx, low, -hz), (d0, wall, -hz + WALL_BOX))
        self.solid("Wall_South_E", (d1, low, -hz), (hx, wall, -hz + WALL_BOX))
        self.solid("Wall_South_Header", (d0, head, -hz), (d1, wall, -hz + WALL_BOX))
        for sz, name in ((-1, "Gable_South"), (1, "Gable_North")):
            self.solid(name, (-hx + 0.7, wall, sz * hz - (WALL_BOX if sz > 0 else 0.0)), (hx - 0.7, wall + 0.75, sz * hz + (WALL_BOX if sz < 0 else 0.0)))
        # the door: a ledged plank leaf standing open against the gable, east of the doorway
        leaf = Frame((d1 + 0.03, 0.02, -hz - 0.03), yaw=14.0)
        w, h = d1 - d0 - 0.04, head - 0.05
        for x0, x1 in walls.rows(0.0, w, 0.17):
            leaf.box(walls, (x0 + 0.003, rng.uniform(0.0, 0.015), -0.04), (x1 - 0.003, h + rng.uniform(-0.01, 0.01), -0.005), 1, WOOD)
        for y in (0.3, h - 0.3):
            leaf.box(walls, (0.03, y - 0.06, -0.075), (w - 0.03, y + 0.06, -0.04), 0, FRAME)
            leaf.box(iron, (0.0, y - 0.022, -0.083), (0.34, y + 0.022, -0.075), 0, IRON, mode="iron")
        leaf.beam(walls, (0.08, 0.38, -0.058), (w - 0.08, h - 0.38, -0.058), 0.035, 0.1, FRAME, up=(0.0, 0.0, 1.0))
        c = leaf.pt(w * 0.5, h * 0.5, -0.04)
        self.turned("Leaf_Door", c, (w, h, 0.09), (0.0, 14.0, 0.0))
        # the fire pit and the poles of fish
        fx, fz = SMOKE_PIT
        self.fire_ring(props, fx, fz, 0.42)
        self.solid("FirePit", (fx - 0.52, 0.0, fz - 0.52), (fx + 0.52, 0.22, fz + 0.52), block=0.1)
        self._p["lights"].append({"name": "SmokeFire", "position": [fx, 0.4, fz]})
        inner = hx - 0.04 - P
        for sx in (-1, 1):
            x = sx * (inner - 0.2)
            for y in (1.9, 2.3):
                frame.log((x, y, -pz + 0.02), (x, y, pz - 0.02), 0.026, FRAME, sides=6, rings=3, wobble=0.004)
                for z in (-pz + 0.1, 0.0, pz - 0.1):   # pegs
                    frame.box((x, y - 0.045, z - 0.015), (sx * inner, y - 0.02, z + 0.015), 0, FRAME)
                z = -pz + 0.28 + (0.1 if y > 2.0 else 0.0)
                while z < pz - 0.2:
                    self.fish(fish, x, y - 0.02, z, 2)
                    z += rng.uniform(0.2, 0.27)
        frame.log((0.0, wall + 0.01, -1.1), (0.0, wall + 0.01, 1.1), 0.026, FRAME, sides=6, rings=3, wobble=0.004)
        z = -0.95
        while z < 1.0:
            self.fish(fish, 0.0, wall - 0.01, z, 2)
            z += rng.uniform(0.2, 0.27)
        self.end()
        self.anchor("smokeDoor", d0, d1, head, -hz + WALL_BOX * 0.5)             # the smokehouse's frame: x from, x to, head, z
        self.anchor("smokeRoom", -hx + WALL_BOX, hx - WALL_BOX, -hz + WALL_BOX, hz - WALL_BOX, wall)
        self.anchor("smokeFloorWorldY", floor)
        self.anchor("smokeRidgeWorldY", floor + peak_y + 0.15)

    # -- the salting lean-to -----------------------------------------------------------------------
    def lean_roof_x(self, m, x_low, x_high, y_low, y_high, z0, z1, name):
        """Boards on pole rafters rising from x_low to x_high (undersides y_low, y_high), from z0 to z1."""
        rng = self.rng
        run = math.hypot(x_high - x_low, y_high - y_low)
        d = ((x_high - x_low) / run, (y_high - y_low) / run, 0.0)
        n = (-d[1], d[0], 0.0) if d[0] > 0 else (d[1], -d[0], 0.0)
        over = 0.25
        count = max(2, int((z1 - z0) / 0.85) + 1)
        for i in range(count + 1):
            z = z0 + 0.1 + i * (z1 - z0 - 0.2) / count
            a = [x_low - d[0] * over - n[0] * 0.05, y_low - d[1] * over - n[1] * 0.05, z]
            b = [x_high + d[0] * over - n[0] * 0.05, y_high + d[1] * over - n[1] * 0.05, z]
            m.log(a, b, 0.045, FRAME, sides=6, rings=2, wobble=0.0)
        k = 0
        for za, zb in m.rows(z0 - 0.18, z1 + 0.18, 0.16):
            lift = 0.024 if k % 2 else 0.0
            ln = run + over * 2.0 + rng.uniform(-0.08, 0.06)
            mid = [(x_low + x_high) * 0.5 + n[0] * (0.012 + lift), (y_low + y_high) * 0.5 + n[1] * (0.012 + lift), (za + zb) * 0.5]
            m.framed(mid, d, n, (0.0, 0.0, 1.0), (ln * 0.5, 0.012, (zb - za) * 0.5 + (0.012 if k % 2 else -0.003)), 0, WOOD)
            k += 1
        for t in (0.25, 0.75):
            c = [x_low + (x_high - x_low) * t + n[0] * 0.09, y_low + (y_high - y_low) * t + n[1] * 0.09]
            m.log((c[0], c[1], z0 - 0.28), (c[0], c[1], z1 + 0.28), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        self.turned(name, ((x_low + x_high) * 0.5, (y_low + y_high) * 0.5 + 0.04, (z0 + z1) * 0.5), (run + over * 2.0, 0.14, z1 - z0 + 0.36),
                    (0.0, 0.0, math.degrees(math.atan2(y_high - y_low, x_high - x_low))))

    def lean_roof_z(self, m, z_high, z_low, y_high, y_low, x0, x1, name):
        """Boards on pole rafters falling from z_high to z_low, from x0 to x1."""
        rng = self.rng
        run = math.hypot(z_low - z_high, y_low - y_high)
        d = (0.0, (y_low - y_high) / run, (z_low - z_high) / run)
        n = norm(cross(d, (1.0, 0.0, 0.0)))
        if n[1] < 0:
            n = [-c for c in n]
        over = 0.28
        count = max(2, int((x1 - x0) / 0.85) + 1)
        for i in range(count + 1):
            x = x0 + 0.1 + i * (x1 - x0 - 0.2) / count
            a = [x, y_high - d[1] * over - n[1] * 0.05, z_high - d[2] * over - n[2] * 0.05]
            b = [x, y_low + d[1] * over - n[1] * 0.05, z_low + d[2] * over - n[2] * 0.05]
            m.log(a, b, 0.05, FRAME, sides=6, rings=2, wobble=0.0)
        k = 0
        for xa, xb in m.rows(x0 - 0.22, x1 + 0.22, 0.16):
            lift = 0.024 if k % 2 else 0.0
            ln = run + over * 2.0 + rng.uniform(-0.1, 0.06)
            mid = [(xa + xb) * 0.5, (y_high + y_low) * 0.5 + n[1] * (0.012 + lift), (z_high + z_low) * 0.5 + n[2] * (0.012 + lift)]
            m.framed(mid, d, n, (1.0, 0.0, 0.0), (ln * 0.5, 0.012, (xb - xa) * 0.5 + (0.012 if k % 2 else -0.003)), 0, WOOD)
            k += 1
        for t in (0.25, 0.75):
            c = [y_high + (y_low - y_high) * t + n[1] * 0.09, z_high + (z_low - z_high) * t + n[2] * 0.09]
            m.log((x0 - 0.3, c[0], c[1]), (x1 + 0.3, c[0], c[1]), 0.045, FRAME, sides=6, rings=4, wobble=0.008)
        pitch = math.degrees(math.atan2(y_high - y_low, abs(z_high - z_low))) * (1.0 if z_low > z_high else -1.0)
        self.turned(name, ((x0 + x1) * 0.5, (y_high + y_low) * 0.5 + 0.04, (z_high + z_low) * 0.5), (x1 - x0 + 0.44, 0.14, run + over * 2.0), (pitch, 0.0, 0.0))

    def leanto(self):
        (cx, cz), (hx, hz) = LEANTO, LEANTO_HALF
        self.piece("SaltingLeanTo", cx, cz)
        frame, walls, roof, props, cloth = (self.m(n) for n in ("Frame", "Walls", "Roof", "Props", "Cloth"))
        back, front = LEANTO_BACK, LEANTO_FRONT
        for i, z in enumerate((-hz + 0.09, 0.0, hz - 0.09)):
            for x, top in ((-hx + 0.09, back), (hx - 0.09, front)):
                frame.log((x, self.gl(x, z) - 0.4, z), (x, top - 0.02, z), 0.075, FRAME, sides=7, rings=3, wobble=0.006)
            self.solid("Post_%d" % i, (hx - 0.17, self.gl(hx, z), z - 0.08), (hx - 0.01, front, z + 0.08))
        for x, top in ((-hx + 0.09, back), (hx - 0.09, front)):
            frame.log((x, top + 0.03, -hz - 0.1), (x, top + 0.03, hz + 0.1), 0.06, FRAME, sides=6, rings=3)
        rise = (front - back) / (2.0 * hx)
        self.lean_roof_x(roof, -hx, hx, back + 0.1, front + 0.1, -hz, hz, "Roof")
        for y in (0.55, 1.45):
            frame.box((-hx + 0.13, y, -hz + 0.1), (-hx + 0.19, y + 0.08, hz - 0.1), 2, FRAME)
            for sz in (-1, 1):
                frame.box((-hx + 0.1, y, sz * (hz - 0.16) - 0.03), (hx - 0.6, y + 0.08, sz * (hz - 0.16) + 0.03), 0, FRAME)
        self.boards(walls, False, -hz, hz, -hx + 0.02, back - 0.02, lambda z: self.gl(-hx, z) - 0.1)
        for sz in (-1, 1):   # the ends are boarded for two thirds of their depth
            self.boards(walls, True, -hx, hx - 0.55, sz * (hz - 0.02), lambda x: back + (x + hx) * rise - 0.03, lambda x, sz=sz: self.gl(x, sz * hz) - 0.1)
            self.solid("Wall_%s" % ("South" if sz < 0 else "North"), (-hx, -0.3, sz * hz - (0.14 if sz > 0 else 0.0)), (hx - 0.55, back, sz * hz + (0.14 if sz < 0 else 0.0)))
        self.solid("Wall_Back", (-hx, -0.3, -hz), (-hx + 0.14, back, hz))
        # the salt bin against the back wall: a plank box, its lid leaning beside it
        bx0, bx1, bz0, bz1 = -hx + 0.2, -hx + 0.85, -1.75, -0.6
        g = self.gl(-hx + 0.5, -1.2)
        props.box((bx0, g, bz0), (bx1, g + 0.72, bz1), 2, WOOD)
        for x in (bx0 - 0.015, bx1 + 0.015):
            for z in (bz0 + 0.05, bz1 - 0.05):
                props.box((x - 0.03, g - 0.05, z - 0.04), (x + 0.03, g + 0.76, z + 0.04), 1, FRAME)
        props.box((bx0 + 0.03, g + 0.6, bz0 + 0.03), (bx1 - 0.03, g + 0.7, bz1 - 0.03), 0, PALE, mode="stone")   # salt
        lid = Frame((bx1 + 0.08, g, -0.5), pitch=-72.0)
        lid.box(props, (-0.35, 0.0, 0.0), (0.35, 0.03, 1.1), 2, WOOD)
        self.solid("SaltBin", (bx0, g, bz0), (bx1, g + 0.76, bz1), block=0.1)
        g = self.gl(-hx + 0.5, 1.0)
        self.trough(props, Frame((-hx + 0.5, 0.0, 1.0), yaw=90.0), 0.75, g)   # the brine trough
        self.solid("BrineTrough", (-hx + 0.25, g, 0.25), (-hx + 0.75, g + 0.34, 1.75), block=0.1)
        for i, (x, z) in enumerate(((0.15, -0.5), (0.72, -1.35), (0.6, 0.85))):
            self.barrel(props, x, z, name="Cask_%d" % i)
        self.sack(cloth, -0.35, self.gl(-0.35, 1.6), 1.62, 20.0)
        self.sack(cloth, 0.12, self.gl(0.12, 1.55), 1.58, -35.0, flat=True)
        self.end()
        self.anchor("leanto", cx - hx, cx + hx, cz - hz, cz + hz, front)   # world

    def barrels(self):
        self.piece("BarrelStack", *BARRELS)
        m = self.m("Props")
        for i, (x, z) in enumerate(((-0.36, -0.3), (0.34, -0.26), (0.0, 0.42))):
            self.barrel(m, x, z, name="Barrel_%d" % i)
        self.lying_barrel(m, 0.95, 0.35, 15.0, name="Barrel_Lying")
        self.end()

    # -- firewood and the chopping block -----------------------------------------------------------
    def firewood(self):
        rng = self.rng
        self.piece("Firewood", FIREWOOD[0], FIREWOOD[1], 90.0)   # the stack runs along world z
        m = self.m("Props")
        length, x, top = 2.4, -1.2, -9.0
        while x < 1.15:
            r = rng.uniform(0.055, 0.08)
            h = self.gl(x, 0.0) - 0.02
            for _ in range(7 + rng.randrange(-1, 2)):
                rr = r * rng.uniform(0.85, 1.1)
                dz = rng.uniform(-0.04, 0.04)
                m.log((x + rr, h + rr, -0.22 + dz), (x + rr + rng.uniform(-0.01, 0.01), h + rr, 0.22 + dz), rr, FRAME, sides=5, rings=2, wobble=0.0)
                h += rr * 1.75
            top = max(top, h)
            x += r * 2.0
        for sx in (-1, 1):
            m.log((sx * (length * 0.5 + 0.04), self.gl(sx * 1.24, 0.0) - 0.3, 0.0), (sx * (length * 0.5 + 0.05), top + 0.1, 0.0), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
        low = min(self.gl(-1.2, 0.0), self.gl(1.2, 0.0))
        self.solid("Firewood", (-length * 0.5, low, -0.24), (length * 0.5, top, 0.24), block=0.15)
        self.end()
        self.piece("ChoppingBlock", *BLOCK)
        m = self.m("Props")
        m.log((0.0, -0.08, 0.0), (0.0, 0.5, 0.0), 0.24, FRAME, sides=10, rings=2, wobble=0.0)
        self.solid("ChoppingBlock", (-0.22, 0.0, -0.22), (0.22, 0.5, 0.22), block=0.15)
        for _ in range(5):   # split billets lying round it
            a = rng.uniform(0.0, math.pi)
            x, z = rng.uniform(-0.75, 0.75), rng.uniform(0.38, 0.7)
            y = self.gl(x, z) + 0.05
            m.log((x - 0.2 * math.cos(a), y, z - 0.2 * math.sin(a)), (x + 0.2 * math.cos(a), y, z + 0.2 * math.sin(a)), 0.055, FRAME, sides=5, rings=2, wobble=0.0)
        m.beam((0.05, 0.5, 0.0), (0.4, 0.95, 0.12), 0.035, 0.035, WOOD)   # the axe, left in the block
        self.m("Iron").box((0.0, 0.46, -0.02), (0.14, 0.58, 0.02), 0, IRON, mode="iron")
        self.end()

    # -- the cart shed and the carts ---------------------------------------------------------------
    def shed(self):
        (cx, cz), (hx, hz) = SHED, SHED_HALF
        self.piece("CartShed", cx, cz)
        frame, walls, roof, props, iron = (self.m(n) for n in ("Frame", "Walls", "Roof", "Props", "Iron"))
        front, back = SHED_FRONT, SHED_BACK
        fall = (front - back) / (2.0 * hz)
        P = 0.16

        def under(z):
            return front - (z + hz) * fall

        for i, x in enumerate((-hx + 0.1, 0.0, hx - 0.1)):
            for z in (-hz + 0.1, hz - 0.1):
                frame.box((x - P * 0.5, self.gl(x, z) - 0.4, z - P * 0.5), (x + P * 0.5, under(z) - 0.02, z + P * 0.5), 1, FRAME)
            self.solid("Post_%d" % i, (x - P * 0.5, self.gl(x, -hz) - 0.1, -hz + 0.02), (x + P * 0.5, front, -hz + 0.18))
            for s in (-1, 1):   # knee braces under the front plate
                if abs(x + s * 0.5) < hx:
                    frame.beam((x, front - 0.6, -hz + 0.1), (x + s * 0.5, front - 0.06, -hz + 0.1), 0.08, 0.08, FRAME, up=(0.0, 0.0, 1.0))
        for sx in (-1, 1):
            x = sx * (hx - 0.1)
            frame.box((x - P * 0.5, self.gl(x, 0.0) - 0.4, -P * 0.5), (x + P * 0.5, under(0.0) - 0.02, P * 0.5), 1, FRAME)
            frame.box((x - 0.04, 1.25, -hz + 0.18), (x + 0.04, 1.36, hz - 0.18), 2, FRAME)
        for z in (-hz + 0.1, hz - 0.1):
            frame.box((-hx - 0.1, under(z) - 0.02, z - 0.08), (hx + 0.1, under(z) + 0.12, z + 0.08), 0, FRAME)
        frame.box((-hx + 0.18, 1.25, hz - 0.14), (hx - 0.18, 1.36, hz - 0.06), 0, FRAME)
        self.lean_roof_z(roof, -hz, hz, front + 0.17, back + 0.17, -hx, hx, "Roof")
        self.boards(walls, True, -hx, hx, hz - 0.02, back + 0.1, lambda x: self.gl(x, hz) - 0.1)
        for sx in (-1, 1):
            self.boards(walls, False, -hz + 0.02, hz, sx * (hx - 0.02), lambda z: under(z) + 0.1, lambda z, sx=sx: self.gl(sx * hx, z) - 0.1)
            self.solid("Wall_%s" % ("West" if sx < 0 else "East"), (sx * hx - (0.16 if sx > 0 else 0.0), -0.6, -hz), (sx * hx + (0.16 if sx < 0 else 0.0), back, hz))
        self.solid("Wall_Back", (-hx, -0.6, hz - 0.16), (hx, back, hz))
        # the lantern on an iron bracket, on the west front post's road face
        x, z = -hx + 0.1, -hz + 0.1 - P * 0.5
        by = self.gl(x, -hz) + 2.3
        iron.box((x - 0.012, by - 0.012, z - 0.42), (x + 0.012, by + 0.012, z), 2, IRON, mode="iron")
        iron.beam((x, by - 0.24, z), (x, by - 0.01, z - 0.27), 0.018, 0.018, IRON, up=(1.0, 0.0, 0.0))
        iron.box((x - 0.008, by - 0.07, z - 0.386), (x + 0.008, by, z - 0.37), 1, IRON, mode="iron")
        self._p["lanterns"].append({"name": "ShedLantern", "position": [round(x, 3), round(by - 0.34, 3), round(z - 0.378, 3)], "out": [0.0, 0.0, -1.0]})
        # crates in the north-east corner
        g = self.gl(2.1, 1.7)
        self.crate(props, 2.2, g - 0.03, 1.8, 0.8, 6.0)
        self.crate(props, 1.35, self.gl(1.35, 1.9) - 0.03, 1.9, 0.65, -14.0)
        self.crate(props, 2.15, g - 0.03 + 0.66, 1.78, 0.5, 24.0)
        self.solid("Crates", (0.98, g - 0.1, 1.4), (2.62, g + 0.7, 2.25), block=0.1)
        self.end()
        self.anchor("shed", cx - hx, cx + hx, cz - hz, cz + hz, front)   # world

    def carts(self):
        x, z, yaw = CART
        self.piece("Cart", x, z, yaw)
        m = self.m("Props")
        g0, tip = self.gl(0.0, 0.0), self.gl(0.0, 2.3)
        pitch = math.degrees(math.asin(max(-0.5, min(0.5, (tip + 0.06 - g0 - 0.42 - 0.05) / 2.3))))
        self.cart(m, Frame((0.0, g0 + 0.42, 0.0), pitch=pitch))
        self.solid("Cart", (-0.68, g0, -0.85), (0.68, g0 + 0.95, 0.85), block=0.15)
        self.end()
        # the broken one: a wheel off, the axle's bare end on the ground
        x, z, yaw = BROKEN_CART
        self.piece("BrokenCart", x, z, yaw)
        m = self.m("Props")
        g0 = self.gl(0.64, 0.0)
        tipped = Frame((0.64, g0, 0.0), roll=math.degrees(math.atan2(0.42, 1.28)))
        self.cart(m, tipped.sub((-0.64, 0.42, 0.0), pitch=-7.0), wheels=(False, True))
        self.solid("BrokenCart", (-0.6, g0 - 0.1, -0.85), (0.72, g0 + 0.9, 0.85), block=0.15)
        wx, wz = self.loc(*LOOSE_WHEEL)
        self.wheel(m, Frame((wx, self.gl(wx, wz) + 0.06, wz), roll=90.0), (0.0, 0.0, 0.0))   # lying flat
        self.solid("LooseWheel", (wx - 0.44, self.gl(wx, wz) - 0.05, wz - 0.44), (wx + 0.44, self.gl(wx, wz) + 0.15, wz + 0.44), block=0.05)
        self.end()

    # -- the beach ---------------------------------------------------------------------------------
    def racks(self):
        rng = self.rng
        half = RACK_LEN * 0.5
        for i, (x, z) in enumerate(RACKS):
            self.piece("Rack_%d" % i, x, z)
            m, fish = self.m("Props"), self.m("Fish")
            for px in (-half + 0.12, 0.0, half - 0.12):
                g = self.gl(px, 0.0)
                m.box((px - 0.045, g, -0.045), (px + 0.045, 2.02, 0.045), 1, FRAME)
                m.box((px - 0.05, g, -0.5), (px + 0.05, g + 0.09, 0.5), 2, FRAME)        # the crossed foot
                m.box((px - 0.4, g + 0.02, -0.05), (px + 0.4, g + 0.1, 0.05), 0, FRAME)
                for s in (-1, 1):
                    m.beam((px, g + 0.07, s * 0.44), (px, g + 0.62, s * 0.04), 0.05, 0.05, FRAME, up=(1.0, 0.0, 0.0))
            for y, dz in ((1.9, 0.07), (1.3, -0.07)):
                m.log((-half - 0.1, y, dz), (half + 0.1, y + rng.uniform(-0.02, 0.02), dz), 0.03, FRAME, sides=6, rings=4, wobble=0.006)
                px = -half + 0.25 + rng.uniform(0.0, 0.1)
                while px < half - 0.2:
                    if rng.random() > 0.08:
                        self.fish(fish, px, y - 0.025, dz, 0)
                    px += rng.uniform(0.22, 0.3)
            low = min(self.gl(-half, 0.0), self.gl(half, 0.0))
            self.solid("Rack_%d" % i, (-half, low, -0.12), (half, 2.0, 0.12), block=0.3)
            self.end()

    def gutting(self):
        rng = self.rng
        self.piece("GuttingStation", *GUTTING)
        m, fish, iron, fl = self.m("Props"), self.m("Fish"), self.m("Iron"), self.m("Floor")
        top = sum(self.gl(x, z) for x in (-0.9, 0.9) for z in (-0.3, 0.3)) * 0.25 + 0.8
        self.table(m, 1.1, 0.4, top, lambda x, z: self.gl(x, z) - 0.2)
        low = min(self.gl(x, z) for x in (-1.1, 1.1) for z in (-0.4, 0.4))
        self.solid("Table", (-1.1, low, -0.4), (1.1, top, 0.4), block=0.15)
        for x, z, yaw in ((-0.45, 0.05, 20.0), (0.1, -0.12, -8.0), (0.55, 0.1, 35.0)):   # the catch on the boards
            f = Frame((x, top, z), yaw)
            f.box(fish, (-0.2, 0.0, -0.05), (0.2, 0.05, 0.05), 0, CLOTH, mode="stone")
        Frame((-0.05, top, 0.22), 60.0).box(iron, (-0.12, 0.0, -0.012), (0.12, 0.008, 0.012), 0, IRON, mode="iron")
        for i, (wx, wz) in enumerate(((-22.7, 69.6), (-23.1, 70.2))):   # offal barrels
            x, z = self.loc(wx, wz)
            self.barrel(m, x, z, name="OffalBarrel_%d" % i)
        g = self.gl(0.0, 1.2)
        self.trough(m, Frame((0.0, 0.0, 1.2)), 0.8, g - 0.04)
        self.solid("Trough", (-0.8, g - 0.1, 0.95), (0.8, g + 0.3, 1.45), block=0.1)
        for x in (-0.5, -0.12, 0.3):   # planks over the mud, toward the racks: they lie on the slope
            z0, z1 = -2.6 + rng.uniform(-0.1, 0.1), -0.9 + rng.uniform(-0.1, 0.1)
            a, b = self.gl(x, z0), self.gl(x, z1)
            f = Frame((x, (a + b) * 0.5 + 0.05, (z0 + z1) * 0.5), yaw=rng.uniform(-4.0, 4.0), pitch=math.degrees(math.atan2(b - a, z1 - z0)))
            f.box(fl, (-0.15, 0.0, -(z1 - z0) * 0.5), (0.15, 0.04, (z1 - z0) * 0.5), 2, WOOD)
        self.end()
        self.anchor("gutting", GUTTING[0], GUTTING[1], top)

    def net_rack(self, name, x, z, yaw):
        rng = self.rng
        self.piece(name, x, z, yaw)
        m, net = self.m("Props"), self.m("Net")
        a, b, bar = -1.4, 1.4, 1.72
        for px in (a, b):
            for lean in (-0.32, 0.32):
                m.log((px, self.gl(px, lean) - 0.15, lean), (px, bar + 0.08, -lean * 0.1), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
        m.log((a - 0.15, bar, 0.0), (b + 0.15, bar, 0.0), 0.035, FRAME, sides=6, rings=3, wobble=0.004)
        g = max(self.gl(a, 0.0), self.gl(b, 0.0))
        for side in (-1, 1):
            for i in range(11):
                px = a + 0.14 + i * (b - a - 0.28) / 10.0
                low = g + (0.3 if side > 0 else 0.7) + rng.uniform(0.0, 0.12)
                net.beam((px, bar + 0.03, 0.0), (px + rng.uniform(-0.03, 0.03), low, side * 0.17), 0.014, 0.014, ROPE, up=(1.0, 0.0, 0.0))
            for k in range(5):
                t = (k + 1) / 6.0
                y = bar + 0.03 + (g + (0.35 if side > 0 else 0.75) - bar) * t
                net.beam((a + 0.12, y, side * 0.17 * t), (b - 0.12, y, side * 0.17 * t), 0.014, 0.014, ROPE)
        self.solid(name, (a - 0.1, min(self.gl(a, 0.0), self.gl(b, 0.0)), -0.25), (b + 0.1, 1.8, 0.25), block=0.2)
        self.end()

    def net_yard(self):
        for i, (x, z, yaw) in enumerate(NET_RACKS):
            self.net_rack("NetRack_%d" % i, x, z, yaw)
        x, z, yaw = BENCH
        self.piece("MendingBench", x, z, yaw)
        m = self.m("Props")
        m.box((-0.8, 0.42, -0.16), (0.8, 0.47, 0.16), 0, WOOD)
        for px in (-0.55, 0.55):
            m.box((px - 0.06, self.gl(px, 0.0) - 0.1, -0.14), (px + 0.06, 0.42, 0.14), 1, FRAME)
        self.m("Net").ring((0.3, 0.5, 0.0), 0.11, 0.03, ROPE, segs=8, sides=4)   # a coil of twine
        self.solid("MendingBench", (-0.8, min(self.gl(-0.8, 0.0), self.gl(0.8, 0.0)), -0.16), (0.8, 0.47, 0.16), block=0.15)
        self.end()
        self.piece("FishTraps", *TRAPS)
        m = self.m("Props")
        for x, z, yaw, lying in ((-0.35, -0.2, 20.0, True), (0.3, -0.25, 80.0, True), (0.0, 0.3, -30.0, True), (0.55, 0.3, 0.0, False), (-0.5, 0.4, 0.0, False)):
            self.trap(m, x, self.gl(x, z) - 0.02, z, yaw, lying)
        self.trap(m, 0.0, self.gl(0.0, 0.0) + 0.36, 0.02, 55.0, True)
        g = min(self.gl(-0.7, 0.0), self.gl(0.7, 0.0))
        self.solid("FishTraps", (-0.7, g, -0.5), (0.8, g + 0.75, 0.65), block=0.1)
        self.end()

    def skiffs(self):
        rng = self.rng
        length, beam, depth = SKIFF
        # hauled up on log rollers, bow toward the water: it lies on the slope
        x, z, yaw = SKIFF_SLIP
        self.piece("SkiffOnRollers", x, z, yaw)
        m, hull = self.m("Props"), self.m("Hull")
        a, b = self.gl(0.0, -1.4), self.gl(0.0, 1.4)
        pitch = math.degrees(math.atan2(b - a, 2.8))
        for rz in (-1.3, 0.0, 1.3):
            g = self.gl(0.0, rz)
            m.log((-0.85, g + 0.07, rz), (0.85, g + 0.07 + rng.uniform(-0.02, 0.02), rz + rng.uniform(-0.06, 0.06)), 0.09, FRAME, sides=7, rings=3, wobble=0.008)
        mid = (a + b) * 0.5 + 0.17
        self.hull(hull, Frame((0.0, mid, 0.0), pitch=pitch))
        self.turned("Skiff", (0.0, mid + depth * 0.5, 0.0), (beam * 2.0, depth + 0.1, length), (-pitch, 0.0, 0.0))
        self.solid("SkiffOnRollers", (-0.9, min(a, b), -length * 0.5), (0.9, max(a, b) + 0.8, length * 0.5), block=0.1, collide=False)
        self.end()
        self.anchor("slip", x, z, pitch)
        # keel-up on two trestles, being tarred
        x, z, yaw = SKIFF_TAR
        self.piece("SkiffKeelUp", x, z, yaw)
        m, hull = self.m("Props"), self.m("Hull")
        rest = max(self.gl(sx * 0.6, sz * 1.1) for sx in (-1, 1) for sz in (-1, 1)) + 0.72
        for tz in (-1.1, 1.1):
            m.box((-0.75, rest - 0.09, tz - 0.045), (0.75, rest, tz + 0.045), 0, FRAME)
            for sx in (-1, 1):
                for s in (-1, 1):
                    m.beam((sx * 0.55, rest - 0.09, tz), (sx * 0.62, self.gl(sx * 0.62, tz + s * 0.28) - 0.05, tz + s * 0.28), 0.06, 0.05, FRAME, up=(1.0, 0.0, 0.0))
        top = rest + depth + 0.13 * (1.1 / (length * 0.5)) ** 2
        self.hull(hull, Frame((0.0, top, 0.0), roll=180.0))
        low = min(self.gl(0.0, -2.0), self.gl(0.0, 2.0))
        self.solid("SkiffKeelUp", (-beam, low, -length * 0.5), (beam, top + 0.05, length * 0.5), block=0.1)
        px, pz = self.loc(*TAR_POT)
        g = self.gl(px, pz)
        m.log((px, g - 0.02, pz), (px, g + 0.22, pz), 0.15, TAR, sides=8, rings=2, wobble=0.0)   # the tar pot, a brush across it
        m.beam((px - 0.2, g + 0.24, pz), (px + 0.22, g + 0.24, pz + 0.05), 0.025, 0.025, WOOD)
        self.solid("TarPot", (px - 0.15, g, pz - 0.15), (px + 0.15, g + 0.22, pz + 0.15), block=0.05)
        for ox, tilt in ((1.05, 4.0), (1.25, -6.0)):   # two oars on the ground beside it
            f = Frame((ox, self.gl(ox, 0.0) + 0.04, 0.0), yaw=tilt, pitch=math.degrees(math.atan2(self.gl(ox, 1.2) - self.gl(ox, -1.2), 2.4)))
            f.log(m, (0.0, 0.0, -1.3), (0.0, 0.0, 0.7), 0.022, WOOD, sides=5, rings=2, wobble=0.0)
            f.box(m, (-0.07, -0.012, 0.7), (0.07, 0.012, 1.4), 2, WOOD)
        self.end()
        self.anchor("keelUpTopWorldY", self.g.at(x, z) + top + 0.05)

    # -- the pier ----------------------------------------------------------------------------------
    def deck(self, m, x0, x1, z0, z1, along_z, top=DECK_Y):
        """Planks laid along z (rows along x) or along x (rows along z)."""
        rng = self.rng
        if along_z:
            for a, b in m.rows(x0, x1, 0.16):
                m.box((a + 0.004, top - PLANK, z0 + rng.uniform(-0.02, 0.02)), (b - 0.004, top - rng.uniform(0.0, 0.006), z1 + rng.uniform(-0.03, 0.03)), 2, WOOD)
        else:
            for a, b in m.rows(z0, z1, 0.16):
                m.box((x0 + rng.uniform(-0.03, 0.03), top - PLANK, a + 0.004), (x1 + rng.uniform(-0.03, 0.03), top - rng.uniform(0.0, 0.006), b - 0.004), 0, WOOD)

    def pile(self, m, f, wx, wz, top, radius=0.11):
        f.log(m, (wx, self.g.at(wx, wz) - 0.6, wz), (wx + self.rng.uniform(-0.02, 0.02), top, wz), radius, TAR, sides=8, rings=3, wobble=0.006)

    def mooring(self, m, f, wx, wz, name):
        self.pile(m, f, wx, wz, DECK_Y + POST_TOP, 0.12)
        for y in (0.5, 0.57):
            m.ring(f.pt(wx, DECK_Y + y, wz), 0.14, 0.025, ROPE, segs=8, sides=4)
        lo, hi = f.pt(wx - 0.12, DECK_Y, wz - 0.12), f.pt(wx + 0.12, DECK_Y + POST_TOP, wz + 0.12)
        self.solid(name, lo, hi, block=0.1)

    def pier(self):
        sx0, sx1, sz0, sz1 = STAGE
        fx0, fx1, fz0, fz1 = FINGER
        hx0, hx1, hz0, hz1 = HEAD
        ox, oz = sx1, sz0                         # the piece's origin: the stage's corner on the quay
        self.piece("Pier", ox, oz, 0.0, base=DECK_Y)
        f = Frame((-ox, 0.0, -oz))                # speaks in world x, z
        deck, frame, props = self.m("Deck"), self.m("Frame"), self.m("Props")

        def wbox(mesh, lo, hi, grain, mat, **kw):
            f.box(mesh, lo, hi, grain, mat, **kw)

        def walk(name, x0, x1, z0, z1):
            c = f.pt((x0 + x1) * 0.5, DECK_Y - 0.1, (z0 + z1) * 0.5)
            self.walk(name, c, (x1 - x0, 0.2, z1 - z0))

        self.deck(deck, sx0 - ox, sx1 - ox, sz0 - oz, sz1 - oz, True)
        self.deck(deck, fx0 - ox, fx1 - ox, fz0 - oz, fz1 - oz, False)
        self.deck(deck, hx0 - ox, hx1 - ox, hz0 - oz, hz1 - oz, True)
        walk("Stage_Walk", sx0, sx1, sz0, sz1)
        walk("Finger_Walk", fx0, fx1, fz0, fz1)
        walk("Head_Walk", hx0, hx1, hz0, hz1)
        under = DECK_Y - PLANK
        for z in (sz0 + 0.3, (sz0 + sz1) * 0.5, sz1 - 0.3):     # bearers
            wbox(frame, (sx0 + 0.05, under - 0.16, z - 0.07), (sx1 - 0.02, under, z + 0.07), 0, FRAME)
        for x in (fx0 + 0.3, fx1 - 0.3):
            wbox(frame, (x - 0.07, under - 0.16, fz0), (x + 0.07, under, fz1 + 0.3), 2, FRAME)
        for z in (hz0 + 0.3, (hz0 + hz1) * 0.5, hz1 - 0.3):
            wbox(frame, (hx0 + 0.05, under - 0.16, z - 0.07), (hx1 - 0.05, under, z + 0.07), 0, FRAME)
        for z in (67.2, 69.6, 72.0):                            # the finger's bents: two piles and a cap
            wbox(frame, (fx0 - 0.1, under - 0.32, z - 0.08), (fx1 + 0.1, under - 0.16, z + 0.08), 0, FRAME)
            for x in (fx0 + 0.15, fx1 - 0.15):
                self.pile(frame, f, x, z, under - 0.16)
        for x in (hx0 + 0.4, -2.2, 0.6, 3.4):
            wbox(frame, (x - 0.08, under - 0.32, hz0 + 0.05), (x + 0.08, under - 0.16, hz1 - 0.05), 2, FRAME)
            for z in (hz0 + 0.4, hz1 - 0.4):
                self.pile(frame, f, x, z, under - 0.16)
        for x in (0.2, 3.3):                                    # under the stage's river edge
            self.pile(frame, f, x, sz1 - 0.25, under - 0.16)
        posts = ((hx0 + 0.15, hz1 - 0.15), (hx1 - 0.15, hz1 - 0.15), (hx0 + 0.15, hz0 + 0.15), (hx1 - 0.15, hz0 + 0.15), (0.5, hz1 - 0.15),
                 (sx0 + 0.2, sz1 - 0.2), (4.6, sz1 - 0.2))
        for i, (x, z) in enumerate(posts):
            self.mooring(props, f, x, z, "MooringPost_%d" % i)
        # planks from the stage's west end down onto the beach
        rx, rz0, rz1 = BEACH_RAMP
        foot = self.g.at(rx, (rz0 + rz1) * 0.5) + 0.02
        run = sx0 - rx
        roll = math.degrees(math.atan2(DECK_Y - foot, run))
        ramp = f.sub(((sx0 + rx) * 0.5, (DECK_Y + foot) * 0.5, (rz0 + rz1) * 0.5), roll=roll)
        length = math.hypot(run, DECK_Y - foot) + 0.3
        for a, b in deck.rows(-(rz1 - rz0) * 0.5, (rz1 - rz0) * 0.5, 0.17):
            ramp.box(deck, (-length * 0.5 + self.rng.uniform(-0.05, 0.05), -PLANK, a + 0.004), (length * 0.5, 0.0, b - 0.004), 0, WOOD)
        self.walk("BeachRamp_Walk", ramp.pt(0.0, -0.1, 0.0), (length, 0.2, rz1 - rz0), (0.0, 0.0, roll))
        # the fish stair: down to the west from the head's west edge to the float
        tz0, tz1, steps, rise, going = STAIR
        for i in range(steps):
            y = DECK_Y - rise * (i + 1)
            x1 = hx0 - going * i
            wbox(deck, (x1 - going - 0.03, y - 0.045, tz0), (x1, y, tz1), 2, WOOD)
        bottom_x, bottom_y = hx0 - going * steps, DECK_Y - rise * steps
        for z in (tz0 + 0.03, tz1 - 0.03):
            f.beam(frame, (hx0, DECK_Y - 0.2, z), (bottom_x, bottom_y - 0.2, z), 0.07, 0.2, FRAME)
        for x in (hx0 - going * 3.0,):
            for z in (tz0 + 0.03, tz1 - 0.03):
                self.pile(frame, f, x, z, DECK_Y - rise * 3.0 - 0.25, 0.08)
        angle = math.degrees(math.atan2(rise, going))
        run = math.hypot(going * steps, rise * steps)
        mid = f.pt((hx0 + bottom_x) * 0.5, (DECK_Y + bottom_y) * 0.5 - 0.1 * math.cos(math.radians(angle)), (tz0 + tz1) * 0.5)
        self.walk("Stair_Walk", mid, (run, 0.2, tz1 - tz0), (0.0, 0.0, angle))
        # a little cargo: a crate and wicker traps on the head, a barrel and a crate on the stage's river edge
        self.crate(props, *f.pt(4.7, DECK_Y, 74.25), 0.7, 12.0)
        self.solid("Head_Crate", f.pt(4.35, DECK_Y, 73.9), f.pt(5.05, DECK_Y + 0.6, 74.6), block=0.1)
        for x, z, yaw, lying in ((2.9, 75.45, 30.0, True), (3.5, 75.55, -50.0, True), (-3.6, 75.5, 0.0, False), (-3.05, 75.6, 70.0, True)):
            self.trap(props, *f.pt(x, DECK_Y, z), yaw, lying)
        self.solid("Head_Traps_E", f.pt(2.6, DECK_Y, 75.2), f.pt(3.8, DECK_Y + 0.45, 75.8), block=0.05)
        self.solid("Head_Traps_W", f.pt(-3.85, DECK_Y, 75.25), f.pt(-2.75, DECK_Y + 0.45, 75.85), block=0.05)
        b = f.pt(5.5, DECK_Y, 64.95)
        self.barrel(props, b[0], b[2], y=DECK_Y, name="Stage_Barrel")
        self.crate(props, *f.pt(3.9, DECK_Y, 64.9), 0.65, -8.0)
        self.solid("Stage_Crate", f.pt(3.57, DECK_Y, 64.57), f.pt(4.23, DECK_Y + 0.55, 65.23), block=0.1)
        self.end()
        for i, (x, z) in enumerate(WAYPOINTS):
            self.anchor("waypoint%d" % i, x - ox, 0.0, z - oz)              # the pier's frame
        self.anchor("pier", ox, oz, DECK_Y)                                  # world: the origin of the Pier piece
        self.anchor("stage", sx0, sx1, sz0, sz1)                             # world
        self.anchor("finger", fx0, fx1, fz0, fz1)
        self.anchor("head", hx0, hx1, hz0, hz1)
        self.anchor("stairFoot", bottom_x, bottom_y, tz0, tz1)
        # the float at the stair's foot, with a skiff moored on its river side
        size = FLOAT_SIZE
        cx, cz = bottom_x + 0.2 - size * 0.5, (tz0 + tz1) * 0.5
        self.piece("Float", cx, cz, 0.0, base=FLOAT_TOP)
        deck, frame, props, hull = self.m("Deck"), self.m("Frame"), self.m("Props"), self.m("Hull")
        h = size * 0.5
        self.deck(deck, -h, h, -h, h, True, top=0.0)
        for z in (-h + 0.3, 0.0, h - 0.3):
            frame.log((-h - 0.05, -0.24, z), (h + 0.05, -0.24, z), 0.2, FRAME, sides=8, rings=3, wobble=0.01)
        self.walk("Float_Walk", (0.0, -0.1, 0.0), (size, 0.2, size))
        frame.log((-h + 0.15, self.g.at(cx - h + 0.15, cz + h - 0.15) - FLOAT_TOP - 0.6, h - 0.15), (-h + 0.15, 0.8, h - 0.15), 0.1, TAR, sides=8, rings=3, wobble=0.006)
        self.solid("Float_Post", (-h + 0.05, 0.0, h - 0.25), (-h + 0.25, 0.8, h - 0.05), block=0.1)
        sk = Frame((0.0, WATER - 0.13 - FLOAT_TOP, h + 0.85), yaw=90.0)
        self.hull(hull, sk)
        self.turned("Float_Skiff", (0.0, WATER - FLOAT_TOP + 0.15, h + 0.85), (SKIFF[1] * 2.0, 0.6, SKIFF[0]), (0.0, 90.0, 0.0))
        props.beam((-h + 0.15, 0.55, h - 0.15), (-1.6, WATER - FLOAT_TOP + 0.4, h + 0.85), 0.02, 0.02, ROPE)
        self.end()
        self.anchor("float", cx - h, cx + h, cz - h, cz + h, FLOAT_TOP)       # world

    def build(self):
        self.smokehouse()
        self.leanto()
        self.barrels()
        self.firewood()
        self.shed()
        self.carts()
        self.racks()
        self.gutting()
        self.net_yard()
        self.skiffs()
        self.pier()
        self.anchor("boat", *BOAT)                # world: x, z, yaw
        self.anchor("pierArea", *PIER_AREA)       # world: min x, max x, min z, max z, bottom, top


def main():
    out = os.path.dirname(_HERE)
    site = Fishery(Ground(os.path.join(_HERE, "fishery_ground.json")))
    site.build()

    name = "Fishery"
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
    mats = materials()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "yaw": 0.0, "floorWorldY": 0.0, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("fishery:", result)
