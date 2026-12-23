"""The Short Measure, the Area 1 tavern: a tall hall and the old alehouse raised by a floor, joined under two ridges.
Common room open to the roof with a gallery, guards' corner, kitchen, ration store, cask room, cellar with a barrel hatch,
three guest rooms, a dormitory, the keeper's room, a balcony on the road and a lean-to roof under the yard window.

Run in Blender (5.x):  blender -b -P build_short_measure.py [-- <another output folder>]

Reads   short_measure_ground.json (Tools/World/Capture Short Measure Ground: the terrain's heights round the plot).
Writes  ../ShortMeasure.fbx, ../ShortMeasure.json (pieces with their colliders, walk surfaces, Not Walkable volumes, lamps,
        lights and ladder; the terrain cells the cellar opens; the anchors and restricted boxes ShortMeasureBuilder and the
        tests read) and ShortMeasure.blend (the built objects only: this script is the source).

The helpers come from the garrison's script, loaded as a library, which loads the forge's, the Stoneworks', the fishery's
and the warehouse's (Camp/CLAUDE.md -> One wood, by construction).

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z), the layout's `short-measure`. `House` and
`Cellar` are written here in world x, z with y over the ground floor (FLOOR), then brought to the origin (`end_range`); every
other piece is modelled round its own origin, on the floor it stands on. Sizes the game depends on are the constants of
the first block (SHORT_MEASURE_CONCEPTS.md -> Build brief).
"""
import contextlib
import json
import math
import os
import random
import runpy
import sys

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_GARRISON = runpy.run_path(os.path.join(_MODELS, "garrison", "Source~", "build_garrison.py"), run_name="garrison_lib")
Garrison, Frame, _Meshes, _Ground = (_GARRISON[n] for n in ("Garrison", "Frame", "_Meshes", "Ground"))
norm, export, slots = (_GARRISON[n] for n in ("norm", "export", "slots"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, COAL, CLOTH, LOG, STRAW, LINEN = (
    _GARRISON[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "COAL", "CLOTH", "LOG", "STRAW", "LINEN"))
OWN_SLOTS = (("Sm_Wool", (0.36, 0.26, 0.19, 1.0)), ("Sm_Clay", (0.56, 0.28, 0.16, 1.0)), ("Sm_Earth", (0.4, 0.36, 0.3, 1.0)))
WOOL, CLAY, EARTH = range(15, 18)

# --- Build brief (world x, z; y over the ground floor) ---------------------------------------------
CENTRE = (-19.5, -21.25)              # the layout's short-measure: the prefab's origin
FLOOR = 0.85                          # world y of the ground floor
UP = 3.2                              # the upper floor
X0, X1 = -27.4, -11.6                 # both houses, west to east
Z0, ZP, Z1 = -28.9, -22.4, -13.6      # south wall, the wall they share, north wall
WL, EL, SL, NL = X0 + 0.1, X1 - 0.1, Z0 + 0.1, Z1 - 0.1   # the outer walls' lines
TAN = 0.67                            # one pitch, so both roofs meet in a level valley over the shared wall
N_RIDGE, N_PEAK = -18.0, 8.55
S_RIDGE, S_PEAK = -25.465, 7.65
VALLEY = N_PEAK - (N_RIDGE - ZP) * TAN
S_EAVE = S_PEAK - (S_RIDGE - Z0) * TAN
OVER_X, OVER_N, OVER_S = 0.42, 0.45, 0.3
HEAD = 2.15                           # over the floor, every inner door

MAIN_DOOR = (-20.35, -18.85, 2.2)     # in the east wall: z, z, head
BOARDED = (-25.9, -24.5)
GUARDS_DOOR = (-14.9, -13.3)          # in the shared wall: x, x
YARD_DOOR = (-15.6, -14.5)            # in the south wall: x, x
CASK_DOOR = (-21.5, -20.5)
STORE_DOOR = (-25.6, -24.5)
SERVICE_DOOR = (-15.7, -14.6)         # kitchen to common room, in x = KX: z, z
ALLEY_DOOR = (-20.7, -19.6)
DORM_DOOR = (-19.0, -17.9)
KX, CX, GX = -21.9, -22.3, -19.0      # partitions: kitchen | hall, ration store | cask room, cask room | guards' corner
R1, R2, R3 = -22.3, -18.7, -15.1      # west walls of the guest rooms
ROOM_DOORS = ((-20.9, -19.8), (-18.55, -17.45), (-14.6, -13.5))
KEEPER_DOOR = (-25.6, -24.5)
COUNTER_HATCH = (-25.9, -24.5, 1.05, 1.95)      # cask room to guards' corner: z, z, y, y
HEARTH_X = -16.55
STACK = (0.6, -0.5, 0.33)             # the shared chimney: half width, back and front from the shared wall
CHIMNEY_TOP = 9.35
KITCHEN_FIRE = (-23.8, 8.2)           # x, chimney top
BAR = (-20.1, -19.4, -20.0, -16.1)
GALLERY_W, GALLERY_S, LANDING = -20.3, -20.8, (-17.7, -15.0)
RISERS = 14
STAIR = (-12.9, -17.7)                # foot, top, along the north wall
SERVICE = (-19.3, -15.3)              # foot, top, along the west wall
SERVICE_X = (WL + 0.1, -26.2)
CELLAR_STAIR = (-22.2, -21.2, -24.0, -27.2)     # x, x, top, foot
CELLAR_FLOOR = -2.55
CELLAR = (-27.05, -20.65, -28.1, -22.6)         # the room, inside its walls
CELLAR_WALL = 0.35
HATCH = (-28.25, X0, -24.2, -22.65)             # the barrel hatch's shaft, inside its walls
HATCH_SPLIT = -23.45                            # its south half is shut
HATCH_SILL = -0.145
LADDER_X, LADDER_Z, LADDER_HALF, RUNG_FIRST, RUNG, RUNGS = -28.2, -23.04, 0.28, 0.2, 0.245, 9
BALCONY = (-10.2, -27.2, -23.9)                 # edge x, z, z
BALCONY_DOOR = (-26.1, -25.0)
YARD_WINDOW = (-17.4, -16.5, 4.15, 4.9)         # over the lean-to's roof: a window only, nobody gets through it
YARD_ROOF = (-19.1, -15.7, 3.1, 0.4, 1.72)      # x, x, height at the wall, tan, length
ALLEY_ROOF = (-21.75, -15.9, 2.95, 0.38, 1.38)
HOOD = (-21.2, -18.0, 2.95, 0.36, 1.5)

TERRAIN_MIN, TERRAIN_CELL = -500.0, 1000.0 / 1024.0       # the terrain's corner and one hole cell
HOLES = ((-27.36, -28.33, -20.5, -22.45), (-28.33, -24.42, -27.33, -22.45))   # min x, min z, max x, max z

HOUSE_AREA, GUARDS_AREA = "RA_ShortMeasure", "RA_ShortMeasureGuards"
RESTRICTED = (                                            # area, name, piece, then x, x, y, y, z, z
    (HOUSE_AREA, "Kitchen", "House", (WL + 0.05, KX - 0.05, -0.3, 3.0, ZP + 0.05, NL - 0.05)),
    (HOUSE_AREA, "RationStore", "House", (WL + 0.05, CX - 0.05, -0.3, 3.0, SL + 0.05, ZP - 0.05)),
    (HOUSE_AREA, "CaskRoom", "House", (CX - 0.05, GX - 0.05, -0.3, 3.0, SL + 0.05, ZP - 0.05)),
    (HOUSE_AREA, "KeepersRoom", "House", (WL + 0.05, R1 - 0.05, 3.1, 5.6, SL + 0.05, ZP - 0.05)),
    (HOUSE_AREA, "Cellar", "Cellar", (CELLAR[0], CELLAR[1], -2.7, -0.3, CELLAR[2], CELLAR[3])),
    (HOUSE_AREA, "BarrelHatch", "Cellar", (HATCH[0], CELLAR[0], -2.7, -0.4, HATCH[2], HATCH[3])),
    (GUARDS_AREA, "GuardsCorner", "House", (GX + 0.05, EL - 0.05, -0.3, 3.0, SL + 0.05, ZP - 0.05)),
)

NOT_WALKABLE = ("Roof", "Props", "Furniture")
IGNORED = ("Iron", "Rope", "Straw", "Coal", "Cloth", "Under", "Ladder")   # the rest is baked as it is


def north(z):
    return N_PEAK - abs(z - N_RIDGE) * TAN


def south(z):
    return S_PEAK - abs(z - S_RIDGE) * TAN


def under(z):
    """The underside of the roofs' boards."""
    return (north(z) if z > ZP else south(z)) - 0.03


class ShortMeasure(Garrison):
    def __init__(self, seed=107):
        super().__init__(seed)
        self.g = _Ground(os.path.join(_HERE, "short_measure_ground.json"))

    # -- pieces ------------------------------------------------------------------------------------
    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "ladders": [], "lamps": [],
                   "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def range(self, name):
        """A piece written in world x, z and in heights over the ground floor."""
        self.piece(name, CENTRE[0], CENTRE[1], base=FLOOR)
        self._w = (0.0, FLOOR, 0.0, 0.0)

    def end_range(self):
        cx, cz = CENTRE
        p = self._p
        for mesh in p["meshes"].values():
            mesh.verts = [(v[0] + cx, v[1] + cz, v[2]) for v in mesh.verts]     # Blender's x, y are Unity's -x, -z
        for key, field in (("walk", "centre"), ("colliders", "centre"), ("notWalkable", "centre"), ("lights", "position"), ("lamps", "position"), ("ladders", "position")):
            for entry in p[key]:
                c = entry[field]
                entry[field] = [round(c[0] - cx, 4), c[1], round(c[2] - cz, 4)]
        self.end()

    def at(self, name, x, y, z, *more):
        self.anchor(name, x - CENTRE[0], y, z - CENTRE[1], *more)

    def area(self, name, x0, x1, y0, y1, z0, z1):
        self.anchor(name, x0 - CENTRE[0], x1 - CENTRE[0], y0, y1, z0 - CENTRE[1], z1 - CENTRE[1])

    # -- walls -------------------------------------------------------------------------------------
    def clad(self, m, along_x, line, a, b, foot, top, holes=(), old=False, thick=0.035):
        """Upright boards on `line`. The hall's are broad and straight; the old house's (`old`) narrower, weathered
        silver, warped. `top`: a height or a function of the place along; `holes`: (from, to, y from, y to)."""
        rng = self.rng
        cuts = sorted({a, b, *(c for h in holes for c in h[:2] if a < c < b)})
        k = 0
        for s0, s1 in zip(cuts, cuts[1:]):
            n = max(1, int(round((s1 - s0) / (0.152 if old else 0.215))))
            w = (s1 - s0) / n
            edges = [s0] + [s0 + w * i + rng.uniform(-0.16, 0.16) * w for i in range(1, n)] + [s1]
            for r0, r1 in zip(edges, edges[1:]):
                k += 1
                mid = (r0 + r1) * 0.5
                t0, t1 = (top(r0), top(r1)) if callable(top) else (top, top)
                t = (t0 + t1) * 0.5
                spans = [(foot, t)]
                for h0, h1, y0, y1 in holes:
                    if h0 - 1e-6 <= mid <= h1 + 1e-6:
                        spans = [s for lo, hi in spans for s in ((lo, min(hi, y0)), (max(lo, y1), hi)) if s[1] - s[0] > 0.04]
                gap = rng.uniform(0.002, 0.006) if old else 0.003
                d = rng.uniform(-0.012, 0.016) if old else (0.012 if k % 2 else 0.0)
                lean = [rng.uniform(-0.011, 0.011) for _ in range(4)] if old else None
                mat = (SHINGLE if rng.random() < 0.62 else LOG) if old else WOOD
                axis = 0 if along_x else 2
                for lo_y, hi_y in spans:
                    lo, hi = ((r0 + gap, lo_y, line - thick * 0.5 + d), (r1 - gap, hi_y, line + thick * 0.5 + d)) if along_x else \
                             ((line - thick * 0.5 + d, lo_y, r0 + gap), (line + thick * 0.5 + d, hi_y, r1 - gap))

                    def skew(c, hi_y=hi_y):
                        c = list(c)
                        low = abs(c[axis] - r0) < abs(c[axis] - r1)
                        high = abs(c[1] - hi_y) < 1e-6
                        if high and hi_y == t and abs(t0 - t1) > 1e-6:
                            c[1] = max(t0 if low else t1, foot + 0.002)
                        if lean:
                            c[2 - axis] += lean[(1 if low else 0) + (2 if high else 0)]
                        return c
                    m.box(lo, hi, 1, mat, skew=skew, skip=((1, 0), (1, 1)))

    def shell(self, name, along_x, line, a, b, foot, top, holes=(), old=False, half=0.09, solid_to=None):
        """A boarded wall with its colliders, floor by floor (a door may stand over another)."""
        self.clad(self.m("Walls"), along_x, line, a, b, foot, top, holes, old)
        high = solid_to if solid_to is not None else top
        for tag, y0, y1 in (("", -0.3, UP), ("_Up", UP, high)):
            if y1 - y0 < 0.1:
                continue
            here = [(h[0], h[1], max(h[2], y0), min(h[3], y1)) for h in holes if h[2] < y1 - 0.01 and h[3] > y0 + 0.01]
            here = [(h0, h1, y0 if ya < 0.02 or abs(ya - UP) < 0.02 else ya, yb) for h0, h1, ya, yb in here]
            self.hung(name + tag, along_x, line - half, line + half, a, b, y0, y1, here)

    def studs(self, along_x, line, stations, y0, y1, size=0.2):
        m = self.m("Frame")
        for s in stations:
            t = y1(s) - 0.02 if callable(y1) else y1
            m.box(*(((s - size * 0.5, y0, line - size * 0.5), (s + size * 0.5, t, line + size * 0.5)) if along_x else
                    ((line - size * 0.5, y0, s - size * 0.5), (line + size * 0.5, t, s + size * 0.5))), grain=1, mat=FRAME, skip=((1, 0),))

    def rail_beam(self, along_x, line, a, b, y0, y1, size=0.19):
        self.m("Frame").box(*(((a, y0, line - size * 0.5), (b, y1, line + size * 0.5)) if along_x else ((line - size * 0.5, y0, a), (line + size * 0.5, y1, b))),
                            grain=0 if along_x else 2, mat=FRAME)

    def flap(self, along_x, face, a, b, y0, y1, out, drop=0.0):
        """A plank shutter folded back flat against a wall's face."""
        m = self.m("Props")
        put = lambda s0, s1, lo, hi, d0, d1, run, mat: m.box(*(((s0, lo, face + out * d0), (s1, hi, face + out * d1)) if along_x else ((face + out * d0, lo, s0), (face + out * d1, hi, s1))),
                                                            grain=1 if run is None else run, mat=mat)
        n = max(2, int(round((b - a) / 0.15)))
        for i in range(n):
            put(a + (b - a) * i / n + 0.003, a + (b - a) * (i + 1) / n - 0.003, y0, y1, 0.0, 0.028, None, WOOD)
        for y in (y0 + 0.1, y1 - 0.17):
            put(a + 0.02, b - 0.02, y, y + 0.07, 0.028, 0.05, 0 if along_x else 2, FRAME)

    def window(self, along_x, line, a, b, y0, y1, out, flaps=(1.0, 1.0)):
        """Trimmed opening with two shutters folded back outside; `flaps`: their widths as a share of half the window."""
        self.trim(along_x, line, a, b, y0, y1, thick=0.2)
        w = (b - a) * 0.5
        for s, share in zip((-1, 1), flaps):
            if share:
                e = a - 0.1 if s < 0 else b + 0.1
                lo, hi = sorted((e, e + s * w * share))
                self.flap(along_x, line + out * 0.045, lo, hi, y0 - 0.03, y1 + 0.03, out)

    def patch(self, along_x, face, s, y, half, out, tilt=0.0):
        """A board nailed over a split in the old wall."""
        ax = norm((1.0, tilt, 0.0) if along_x else (0.0, tilt, 1.0))
        az = (0.0, 0.0, out) if along_x else (out, 0.0, 0.0)
        ay = (-ax[1], ax[0], 0.0) if along_x else (0.0, ax[2], -ax[1])
        self.m("Props").framed((s, y, face + out * 0.02) if along_x else (face + out * 0.02, y, s), ax, ay, az, (half, 0.085, 0.014), 0, self.rng.choice((WOOD, PALE, SHINGLE)))

    def sill_run(self, a, b, out, holes=(), foot=-1.0, top=0.2):
        """The rubble sill under an outer wall, low at the doorways `holes` (from, to along a -> b, foot there)."""
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        ux, uz = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        at = 0.0
        pt = lambda s: (a[0] + ux * s, a[1] + uz * s)
        for s0, s1, ft, tp in list(holes) + [(length, length, foot, top)]:
            if s0 - at > 0.05:
                self.footing(pt(at), pt(s0), out, foot, top, thick=0.3)
            if s1 - s0 > 0.05:
                self.footing(pt(s0), pt(s1), out, ft, tp, thick=0.3)
            at = s1

    # -- floors, rails, stairs -----------------------------------------------------------------------
    def storey(self, tag, rects, top, along_x=True, part="Floor", under_=False, thick=0.05):
        for k, (x0, x1, z0, z1) in enumerate(rects):
            self.floorboards(x0, x1, z0, z1, top, part=part, thick=thick, along_x=along_x, under=under_)
            self.walk("%s_Walk%s" % (tag, "_%d" % k if k else ""), ((x0 + x1) * 0.5, top - 0.1, (z0 + z1) * 0.5), (x1 - x0, 0.2, z1 - z0))

    def ramp(self, name, along_x, s0, y0, s1, y1, lo, hi):
        """A walk box whose top runs from (s0, y0) to (s1, y1), between lo and hi across."""
        if s0 > s1:
            s0, y0, s1, y1 = s1, y1, s0, y0
        t = math.atan2(y1 - y0, s1 - s0)
        s, y = (s0 + s1) * 0.5 + 0.1 * math.sin(t), (y0 + y1) * 0.5 - 0.1 * math.cos(t)
        length = math.hypot(s1 - s0, y1 - y0)
        mid = (lo + hi) * 0.5
        if along_x:
            self.walk(name, (s, y, mid), (length, 0.2, hi - lo), (0.0, 0.0, math.degrees(t)))
        else:
            self.walk(name, (mid, y, s), (hi - lo, 0.2, length), (-math.degrees(t), 0.0, 0.0))

    def flight(self, along_x, s0, going, rise, count, y0, lo, hi, way, open_=True, part="Steps"):
        """`count` plank treads from `s0`, each `going` further along `way` and `rise` higher; two stringers under them."""
        m, frame = self.m(part), self.m("Frame")
        for k in range(count):
            a, b = sorted((s0 + way * going * k, s0 + way * (going * (k + 1) + 0.03)))
            y = y0 + rise * (k + 1) if rise > 0 else y0 + rise * (k + 1)
            m.box(*(((a, y - 0.05, lo), (b, y, hi)) if along_x else ((lo, y - 0.05, a), (hi, y, b))), grain=2 if along_x else 0, mat=WOOD)
        e = s0 + way * going * count
        y1 = y0 + rise * count
        drop = 0.17
        for c in (lo + 0.05, hi - 0.05):
            p, q = (s0 + way * 0.04, y0 - drop + 0.06), (e, y1 - drop - 0.02)
            frame.beam(*(((p[0], p[1], c), (q[0], q[1], c)) if along_x else ((c, p[1], p[0]), (c, q[1], q[0]))), width=0.075, depth=0.24, mat=FRAME)

    def balustrade(self, name, a, b, y0, y1, height=1.05, every=0.24, base=0.0):
        """A rail with square balusters from a to b (x, z), its foot at y0 there and y1 here, and its collider."""
        m = self.m("Frame")
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        ux, uz = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        slope = (y1 - y0) / length
        P = lambda s, y: (a[0] + ux * s, y0 + slope * s + y, a[1] + uz * s)
        m.beam(P(0.0, height - 0.05), P(length, height - 0.05), 0.12, 0.1, FRAME)
        m.beam(P(0.0, base + 0.11), P(length, base + 0.11), 0.07, 0.08, FRAME)
        n = max(1, int(round(length / every)))
        for k in range(1, n):
            c = P(length * k / n + self.rng.uniform(-0.012, 0.012), 0.0)
            w = 0.032
            m.box((c[0] - w, c[1] + base + 0.13, c[2] - w), (c[0] + w, c[1] + height - 0.09, c[2] + w), 1, WOOD, skip=((1, 0), (1, 1)))
        mid = P(length * 0.5, height * 0.5)
        t = math.degrees(math.atan(slope))
        run = math.hypot(length, y1 - y0)
        along_x = abs(ux) > 0.5
        size = (run, height * math.cos(math.radians(t)), 0.12) if along_x else (0.12, height * math.cos(math.radians(t)), run)
        euler = (0.0, 0.0, t * (1 if ux > 0 else -1)) if along_x else (-t * (1 if uz > 0 else -1), 0.0, 0.0)
        self.turned(name, mid, size, euler)
        self._p["notWalkable"].append(self._box(name, mid, (size[0] + 0.05, height + 0.3, size[2] + 0.05), euler))

    def newel(self, x, z, foot, top, name=None, size=0.24, straps=()):
        m, iron = self.m("Frame"), self.m("Iron")
        h = size * 0.5
        m.box((x - h, foot, z - h), (x + h, top, z + h), 1, FRAME, skip=((1, 0),))
        for y in straps:
            iron.box((x - h - 0.008, y, z - h - 0.008), (x + h + 0.008, y + 0.055, z + h + 0.008), 0, IRON, mode="iron")
        if name:
            self.solid(name, (x - h, foot, z - h), (x + h, top, z + h), block=0.05)

    # -- the two houses ----------------------------------------------------------------------------
    @contextlib.contextmanager
    def drawing(self, draws):
        """Leaves the random sequence `draws` numbers further, whatever is drawn inside: what is built after it keeps its shape."""
        after = random.Random()
        after.setstate(self.rng.getstate())
        if draws:
            after.getrandbits(32 * draws)
        yield
        self.rng.setstate(after.getstate())

    def house(self):
        self.range("House")
        self.walls()
        self.floors()
        self.roofs()
        self.common_room()
        self.gallery()
        self.guards_corner()
        self.behind()
        self.upstairs()
        self.outside()
        self.house_anchors()
        self.end_range()

    def walls(self):
        kitchen_window, guards_window = (-15.0, -14.3, 1.1, 1.8), (-13.5, -12.6, 1.1, 1.85)
        # east: the road
        road = [(-16.6, -15.1, 1.05, 2.0), (MAIN_DOOR[0], MAIN_DOOR[1], 0.0, MAIN_DOOR[2]), (-23.6, -23.1, 1.15, 1.85), (-27.65, -27.05, 1.15, 1.85)]
        road_up = [(-19.1, -17.2, 4.15, 5.0), (BALCONY_DOOR[0], BALCONY_DOOR[1], UP, UP + HEAD), (-24.45, -23.75, 4.1, 4.85)]
        foot = 0.18
        ground = lambda holes: [h for h in holes]
        cut = lambda holes, lo, hi: [h for h in holes if lo <= h[0] and h[1] <= hi]
        door_low = lambda holes: [(h[0], h[1], -0.05 if h[2] == 0.0 else h[2], h[3]) for h in holes]
        for tag, line, holes in (("East", EL, ground(road + road_up)), ("West", WL, [(ALLEY_DOOR[0], ALLEY_DOOR[1], 0.0, HEAD), kitchen_window, (-21.6, -21.0, 4.2, 4.85), (-26.0, -25.4, 4.2, 4.85)])):
            self.shell("Wall_%s_N" % tag, False, line, ZP, NL, foot, under, door_low(cut(holes, ZP, NL)), solid_to=VALLEY)
            self.shell("Wall_%s_S" % tag, False, line, SL, ZP, foot, under, cut(holes, SL, ZP), old=True, solid_to=S_EAVE)
            self.gable("Gable_%s_N" % tag, False, line - 0.08, line + 0.08, ZP, NL, VALLEY, under)
            self.gable("Gable_%s_S" % tag, False, line - 0.08, line + 0.08, SL, ZP, S_EAVE, under)
        # north: the lane; south: the garrison's yard
        north_holes = [(-26.1, -25.3, 1.1, 1.8), (-21.0, -20.0, 1.15, 1.9), (-25.8, -25.0, 4.15, 4.85), (-20.9, -19.8, 4.15, 4.95)]
        self.shell("Wall_North", True, NL, WL, EL, foot, VALLEY - 0.18, north_holes, solid_to=VALLEY)
        south_holes = [(YARD_DOOR[0], YARD_DOOR[1], 0.0, HEAD), guards_window, YARD_WINDOW, (-21.0, -20.4, 4.15, 4.8)]
        with self.drawing(2717):    # as many as when the yard window went down to the floor
            self.shell("Wall_South", True, SL, WL, EL, foot, S_EAVE - 0.18, door_low(south_holes), old=True, solid_to=S_EAVE)
        # the shared wall
        doors = [(STORE_DOOR[0], STORE_DOOR[1], 0.0, HEAD), (CASK_DOOR[0], CASK_DOOR[1], 0.0, HEAD), (HEARTH_X - 1.1, HEARTH_X + 1.1, 0.0, 2.9), (GUARDS_DOOR[0], GUARDS_DOOR[1], 0.0, HEAD)]
        doors_up = [(KEEPER_DOOR[0], KEEPER_DOOR[1], UP, UP + HEAD), (HEARTH_X - 0.55, HEARTH_X + 0.55, UP, VALLEY - 0.1)] + [(a, b, UP, UP + HEAD) for a, b in ROOM_DOORS]
        self.clad(self.m("Walls"), True, ZP, WL, EL, 0.0, VALLEY - 0.18, doors + doors_up)
        self.hung("Wall_Shared", True, ZP - 0.09, ZP + 0.09, WL, EL, -0.3, UP, [(h[0], h[1], -0.3, h[3]) for h in doors])
        self.hung("Wall_Shared_Up", True, ZP - 0.09, ZP + 0.09, WL, EL, UP, VALLEY, doors_up)
        # partitions
        service = [(SERVICE_DOOR[0], SERVICE_DOOR[1], 0.0, HEAD), (DORM_DOOR[0], DORM_DOOR[1], UP, UP + HEAD)]
        self.shell("Part_Kitchen", False, KX, ZP, NL, 0.0, under, service, solid_to=VALLEY + 1.0)
        self.shell("Part_Store", False, CX, SL, ZP, 0.0, under, old=True, solid_to=S_EAVE)
        self.clad(self.m("Walls"), False, GX, SL, ZP, 0.0, UP - 0.05, [COUNTER_HATCH], old=True)
        self.hung("Part_Guards", False, GX - 0.09, GX + 0.09, SL, ZP, -0.3, UP - 0.2, [COUNTER_HATCH])
        for tag, x in (("A", R2), ("B", R3)):
            self.clad(self.m("Walls"), False, x, SL, ZP, UP, under, old=True)
            self.hung("Part_Room" + tag, False, x - 0.07, x + 0.07, SL, ZP, UP, S_EAVE + 0.6)
        # the squared frame: posts through both floors, a belt at the upper floor, plates under the roofs
        posts_x = (WL, -24.4, KX, R2 - 0.05, R3, EL)
        self.studs(True, NL, posts_x, 0.0, VALLEY - 0.2, 0.22)
        self.studs(True, ZP, (WL, -24.2, KX - 0.02, R2 - 0.05, R3 - 0.02, EL), 0.0, VALLEY - 0.2, 0.18)
        self.studs(True, SL, (WL, CX, GX + 0.05, -15.85, EL), 0.0, S_EAVE - 0.2, 0.22)
        for line in (EL, WL):
            self.studs(False, line, (NL, ), 0.0, VALLEY - 0.2, 0.24)
            self.studs(False, line, (ZP, ), 0.0, VALLEY, 0.26)
            self.studs(False, line, (N_RIDGE, S_RIDGE), VALLEY, under, 0.18)
            self.rail_beam(False, line, SL, NL, UP - 0.24, UP - 0.02)
            self.rail_beam(False, line, ZP, NL, VALLEY - 0.2, VALLEY)
            self.rail_beam(False, line, SL, ZP, S_EAVE - 0.18, S_EAVE + 0.02)
        self.studs(False, EL, (-17.85, -14.25), 0.0, UP - 0.24, 0.18)
        self.studs(False, EL, (-20.2, -16.3), UP - 0.02, VALLEY - 0.2, 0.18)
        self.studs(False, WL, (-17.2,), 0.0, VALLEY - 0.2, 0.18)
        for line in (EL, WL):                                             # braces in the gables, as in the artworks
            m = self.m("Frame")
            m.beam((line, VALLEY + 0.05, ZP + 0.5), (line, north(-19.6) - 0.35, -19.6), 0.13, 0.13, FRAME, up=(1.0, 0.0, 0.0))
            m.beam((line, VALLEY + 0.05, NL - 0.4), (line, north(-16.4) - 0.35, -16.4), 0.13, 0.13, FRAME, up=(1.0, 0.0, 0.0))
        for line, y0, y1 in ((NL, VALLEY - 0.2, VALLEY - 0.03), (ZP, VALLEY - 0.2, VALLEY - 0.05), (SL, S_EAVE - 0.2, S_EAVE - 0.03)):
            self.rail_beam(True, line, WL - 0.1, EL + 0.1, y0, y1, 0.24)
        self.rail_beam(True, NL, WL, EL, UP - 0.24, UP - 0.02)
        self.rail_beam(True, SL, WL, EL, UP - 0.24, UP - 0.02)
        # openings
        self.window(False, EL, -16.6, -15.1, 1.05, 2.0, 1.0, (0.85, 0.85))
        self.window(False, EL, -19.1, -17.2, 4.15, 5.0, 1.0, (0.75, 0.95))
        self.window(False, EL, -23.6, -23.1, 1.15, 1.85, 1.0, (1.4, 0.0))
        self.window(False, EL, -27.65, -27.05, 1.15, 1.85, 1.0, (0.0, 1.3))
        self.window(False, EL, -24.45, -23.75, 4.1, 4.85, 1.0, (0.0, 1.0))
        self.window(False, WL, -15.0, -14.3, 1.1, 1.8, -1.0, (0.0, 0.0))
        self.window(False, WL, -21.6, -21.0, 4.2, 4.85, -1.0, (0.0, 0.0))
        self.window(False, WL, -26.0, -25.4, 4.2, 4.85, -1.0, (1.0, 0.0))
        self.window(True, NL, -26.1, -25.3, 1.1, 1.8, 1.0)
        self.window(True, NL, -21.0, -20.0, 1.15, 1.9, 1.0)
        self.window(True, NL, -25.8, -25.0, 4.15, 4.85, 1.0, (0.0, 1.0))
        self.window(True, NL, -20.9, -19.8, 4.15, 4.95, 1.0)
        self.window(True, SL, -13.5, -12.6, 1.1, 1.85, -1.0)
        self.window(True, SL, -21.0, -20.4, 4.15, 4.8, -1.0, (0.0, 1.4))
        for along_x, line, a, b, y0, head, thick in ((False, EL, MAIN_DOOR[0], MAIN_DOOR[1], -0.02, MAIN_DOOR[2], 0.24), (False, WL, ALLEY_DOOR[0], ALLEY_DOOR[1], -0.02, HEAD, 0.24),
                                                     (True, SL, YARD_DOOR[0], YARD_DOOR[1], -0.02, HEAD, 0.24), (True, ZP, STORE_DOOR[0], STORE_DOOR[1], 0.0, HEAD, 0.2),
                                                     (True, ZP, CASK_DOOR[0], CASK_DOOR[1], 0.0, HEAD, 0.2), (True, ZP, GUARDS_DOOR[0], GUARDS_DOOR[1], 0.0, HEAD, 0.2),
                                                     (False, KX, SERVICE_DOOR[0], SERVICE_DOOR[1], 0.0, HEAD, 0.17), (False, KX, DORM_DOOR[0], DORM_DOOR[1], UP, UP + HEAD, 0.17),
                                                     (False, EL, BALCONY_DOOR[0], BALCONY_DOOR[1], UP, UP + HEAD, 0.22), (True, ZP, KEEPER_DOOR[0], KEEPER_DOOR[1], UP, UP + HEAD, 0.2)):
            self.trim(along_x, line, a, b, y0, head, thick=thick, sill=False)
        with self.drawing(35):      # as many as the frame of the old opening
            self.window(True, SL, *YARD_WINDOW, -1.0, (0.95, 0.95))
        for a, b in ROOM_DOORS:
            self.trim(True, ZP, a, b, UP, UP + HEAD, thick=0.2, sill=False)
        self.trim(False, GX, COUNTER_HATCH[0], COUNTER_HATCH[1], COUNTER_HATCH[2], COUNTER_HATCH[3])
        # the rubble sill
        e, w, s, n = X1 + 0.1, X0 - 0.1, Z0 - 0.1, Z1 + 0.1
        gap = lambda a, b, base, foot_=-1.0: (a - base, b - base, foot_, -0.04)
        self.sill_run((e, s), (e, n), (1.0, 0.0), (gap(MAIN_DOOR[0] - 0.09, MAIN_DOOR[1] + 0.09, s),))
        self.sill_run((w, s), (w, n), (-1.0, 0.0), ((HATCH[2] - 0.05 - s, HATCH[3] + 0.05 - s, -0.45, 0.2), gap(ALLEY_DOOR[0] - 0.09, ALLEY_DOOR[1] + 0.09, s)))
        self.sill_run((w, n), (e, n), (0.0, 1.0))
        self.sill_run((w, s), (e, s), (0.0, -1.0), (gap(YARD_DOOR[0] - 0.09, YARD_DOOR[1] + 0.09, w),))
        # what the years did to the old house
        for s_, y, half, tilt in ((-26.9, 1.55, 0.42, 0.05), (-24.05, 2.25, 0.36, -0.08), (-27.0, 4.3, 0.4, 0.03), (-24.9, 6.0, 0.45, -0.1), (-26.4, 6.3, 0.3, 0.12)):
            self.patch(False, EL + 0.02, s_, y, half, 1.0, tilt)
        for s_, y, half, tilt in ((-26.2, 1.7, 0.45, -0.04), (-23.8, 2.3, 0.35, 0.07), (-20.2, 1.4, 0.4, 0.05), (-24.6, 4.4, 0.42, -0.06), (-14.2, 4.5, 0.4, 0.04)):
            self.patch(True, SL - 0.02, s_, y, half, -1.0, tilt)

    def floors(self):
        sx0, sx1, st, sf = CELLAR_STAIR
        self.storey("Hall", ((KX, X1, ZP, NL),), 0.0)
        self.storey("Kitchen", ((WL, KX, ZP, NL),), 0.0, along_x=False)
        self.storey("South", ((CELLAR[1], X1, SL, ZP),), 0.0)
        self.storey("OverCellar", ((WL, sx0, SL, ZP), (sx0, sx1, SL, sf), (sx0, sx1, st, ZP), (sx1, CELLAR[1], SL, ZP)), 0.0, along_x=False, under_=True)
        # upstairs, seen from below too
        stack = (HEARTH_X - STACK[0], HEARTH_X + STACK[0], ZP + STACK[1], ZP + STACK[2])
        kx, kw = KITCHEN_FIRE[0], 0.44
        over = "Upper"
        self.storey("Dormitory", ((SERVICE_X[1], KX, ZP, NL - 0.98), (WL, SERVICE_X[1], ZP, SERVICE[0] + 0.55), (WL, SERVICE_X[1], SERVICE[1], NL - 0.98),
                                  (WL, kx - kw, NL - 0.98, NL), (kx + kw, KX, NL - 0.98, NL)), UP, along_x=False, part=over, under_=True)
        self.storey("Rooms", ((WL, stack[0], SL, ZP), (stack[1], EL, SL, ZP), (stack[0], stack[1], SL, stack[2 - 0])), UP, along_x=True, part=over, under_=True)
        self.storey("Gallery", ((KX, GALLERY_W, GALLERY_S, NL), (KX, stack[0], ZP, GALLERY_S), (stack[1], EL, ZP, GALLERY_S), (stack[0], stack[1], stack[3], GALLERY_S),
                                (GALLERY_W, LANDING[0] + 0.02, LANDING[1], NL)), UP, along_x=True, part=over, under_=True)
        # joists and trimmers
        m = self.m("Under")
        y0, y1 = UP - 0.21, UP - 0.05
        for z in (-21.4, -20.3, -18.9, -14.9):
            m.box((SERVICE_X[1] if SERVICE[0] + 0.55 < z < SERVICE[1] else WL, y0, z - 0.06), (KX, y1, z + 0.06), 0, FRAME)
        for z in (-17.8, -16.6):
            m.box((SERVICE_X[1], y0, z - 0.06), (KX, y1, z + 0.06), 0, FRAME)
        m.box((SERVICE_X[1], y0 - 0.03, SERVICE[0] + 0.5), (SERVICE_X[1] + 0.12, y1, SERVICE[1] + 0.1), 2, FRAME)
        for x in (-26.1, -24.9, -23.6, -21.2, -20.1, -17.9, -14.0, -12.8):
            m.box((x - 0.06, y0, SL), (x + 0.06, y1, ZP), 2, FRAME)
        for x in (-19.75, -14.2, -13.0):
            m.box((x - 0.05, y0 + 0.02, ZP), (x + 0.05, y1, GALLERY_S), 2, FRAME)
        for z in (-19.7, -18.6, -17.4, -16.4, -14.3):
            m.box((KX, y0 + 0.02, z - 0.05), (GALLERY_W, y1, z + 0.05), 0, FRAME)
        for x in (-19.4, -18.5):
            m.box((x - 0.05, y0 + 0.02, LANDING[1]), (x + 0.05, y1, NL), 2, FRAME)
        for x in (-26.4, -25.3, -23.2, -20.9):                             # over the cellar
            m.box((x - 0.07, -0.25, CELLAR[2] - 0.1), (x + 0.07, -0.05, CELLAR[3] + 0.1), 2, FRAME)
        for x in (sx0 - 0.06, sx1 + 0.06):
            m.box((x - 0.06, -0.25, CELLAR[2] - 0.1), (x + 0.06, -0.05, CELLAR[3] + 0.1), 2, FRAME)
        for z in (st + 0.06, sf - 0.06):
            m.box((sx0, -0.25, z - 0.06), (sx1, -0.05, z + 0.06), 0, FRAME)

    def roofs(self):
        r0, r1 = X0 - OVER_X, X1 + OVER_X
        n_run, n_low, s_run, s_low = N_RIDGE - ZP, NL + 0.1 - N_RIDGE + OVER_N, ZP - S_RIDGE, S_RIDGE - Z0 + OVER_S
        rafters = [r0 + 0.3 + i * (r1 - r0 - 0.6) / 13.0 for i in range(14)]
        for tag, c0, peak, side, length, pale in (("N_N", N_RIDGE, N_PEAK, 1, n_low, ((4, -18.6, 1, 1.0), (9, -23.4, 2, 1.2))), ("N_S", N_RIDGE, N_PEAK, -1, n_run, ((5, -20.4, 1, 0.8),)),
                                                  ("S_N", S_RIDGE, S_PEAK, 1, s_run, ()), ("S_S", S_RIDGE, S_PEAK, -1, s_low, ((3, -24.8, 2, 1.0), (7, -14.6, 1, 0.8)))):
            self.slope("x", c0, peak, TAN, side, r0, r1, length, rafters=rafters, pale=pale)
            self.pitched("Roof_" + tag, "x", c0, peak, TAN, side, r0, r1, length)
        self.cap("x", N_RIDGE, N_PEAK, TAN, r0, r1)
        self.cap("x", S_RIDGE, S_PEAK, TAN, r0, r1)
        roof = self.m("Roof")                                              # the valley's hewn trough, spouting at both ends
        for a, b in ((r0 - 0.35, HEARTH_X - STACK[0]), (HEARTH_X + STACK[0], r1 + 0.35)):
            roof.box((a, VALLEY + 0.015, ZP - 0.15), (b, VALLEY + 0.075, ZP + 0.15), 0, TAR)
            for s in (-1, 1):
                roof.box((a, VALLEY + 0.02, ZP + s * 0.17 - 0.03), (b, VALLEY + 0.13, ZP + s * 0.17 + 0.03), 0, FRAME)
        # trusses over the hall
        m = self.m("Frame")
        for x in (R2 - 0.05, R3):
            for s, foot in ((-1, ZP + 0.05), (1, NL - 0.05)):
                m.beam((x, north(foot) - 0.27, foot), (x, N_PEAK - 0.27, N_RIDGE + s * 0.02), 0.16, 0.2, FRAME)
            m.box((x - 0.09, 6.95, N_RIDGE - 2.05), (x + 0.09, 7.15, N_RIDGE + 2.05), 2, FRAME)
            m.box((x - 0.07, 7.15, N_RIDGE - 0.07), (x + 0.07, N_PEAK - 0.3, N_RIDGE + 0.07), 1, FRAME)
        for z in (N_RIDGE - 2.2, N_RIDGE + 2.2):                           # purlins
            m.box((KX, north(z) - 0.24, z - 0.07), (EL, north(z) - 0.12, z + 0.07), 0, FRAME)

    # -- inside, below -----------------------------------------------------------------------------
    def common_room(self):
        furn, props, rng = self.m("Furniture"), self.m("Props"), self.rng
        # hearths back to back, one chimney
        self.fireplace("HallHearth", HEARTH_X, ZP + 0.06, (0.0, 1.0), 2.3, 0.72, (STACK[0], STACK[1] - 0.06, STACK[2] - 0.06, CHIMNEY_TOP), light="HallHearthFire")
        self.fireplace("GuardsHearth", HEARTH_X, ZP - 0.06, (0.0, -1.0), 2.3, 0.66, (STACK[0], 0.0, 0.42, UP - 0.16), light="GuardsHearthFire")
        # the bar
        x0, x1, z0, z1 = BAR
        for a, b in ((x0 - 0.04, x0 + 0.32), (x0 + 0.325, x1 + 0.08)):
            furn.box((a, 1.04, z0 - 0.06), (b, 1.1, z1 + 0.06), 2, WOOD)
        self.clad(furn, False, x1 - 0.03, z0, z1, 0.0, 1.04)
        for z in (z0 + 0.02, z1 - 0.02):
            self.clad(furn, True, z, x0 + 0.05, x1 - 0.03, 0.0, 1.04)
        for z in (z0 + 0.04, (z0 + z1) * 0.5, z1 - 0.04):
            furn.box((x1 - 0.06, 0.0, z - 0.05), (x1 + 0.02, 1.04, z + 0.05), 1, FRAME)
        furn.box((x0 + 0.05, 0.5, z0 + 0.05), (x1 - 0.08, 0.535, z1 - 0.05), 2, WOOD)
        self.solid("Bar", (x0, 0.0, z0), (x1, 1.1, z1), block=0.05)
        for x, z, clay in ((-19.6, -19.5, True), (-19.75, -18.9, False), (-19.55, -17.4, False), (-19.8, -16.6, True)):
            self.jar(furn, x, 1.1, z, 0.08, 0.24, CLAY) if clay else self.mug(furn, x, 1.1, z)
        # casks on their stillage behind it, a shelf of jugs over them
        for x in (KX + 0.2, KX + 0.52):
            furn.box((x - 0.045, 0.22, -20.15), (x + 0.045, 0.31, -16.75), 2, FRAME)
            for z in (-19.9, -18.45, -17.0):
                furn.box((x - 0.045, 0.0, z - 0.045), (x + 0.045, 0.22, z + 0.045), 1, FRAME)
        for z in (-19.72, -18.88, -18.04, -17.2):
            self.cask(furn, KX + 0.4, 0.3, z, 0.0)
        self.solid("BarStillage", (KX, 0.0, -20.2), (KX + 0.72, 0.95, -16.7), block=0.05)
        furn.box((KX + 0.08, 1.55, -20.1), (KX + 0.33, 1.585, -16.8), 2, WOOD)
        for z in (-19.8, -18.45, -17.1):
            furn.box((KX + 0.08, 1.4, z - 0.025), (KX + 0.3, 1.55, z + 0.025), 0, FRAME)
        for k in range(9):
            z = -19.95 + k * 0.36 + rng.uniform(-0.04, 0.04)
            if k % 3 == 1:
                self.mug(furn, KX + 0.2, 1.585, z, 0.05, 0.13)
            else:
                self.jar(furn, KX + 0.2, 1.585, z, rng.uniform(0.06, 0.085), rng.uniform(0.17, 0.25), CLAY if k % 2 else TAR)
        # rushes trodden into the corners
        for x, z, rx, rz, n in ((-18.4, -21.0, 0.6, 0.3, 22), (-14.6, -21.6, 0.5, 0.35, 18), (-19.0, -14.9, 0.7, 0.4, 20), (-12.6, -18.2, 0.4, 0.6, 18), (-17.0, -15.9, 0.8, 0.35, 20)):
            self.blades(x, 0.0, z, rx, rz, n)
        # the main stair along the north wall, up to the landing
        foot, top = STAIR
        going, rise = (foot - top) / RISERS, UP / RISERS
        self.flight(True, foot, going, rise, RISERS, 0.0, LANDING[1], NL - 0.1, -1)
        self.ramp("Stair_Walk", True, foot, rise, foot - going * (RISERS - 1), UP, LANDING[1], NL)
        self.walk("Stair_Top_Walk", (top + going * 0.5, UP - 0.1, (LANDING[1] + NL) * 0.5), (going + 0.02, 0.2, NL - LANDING[1]))   # the last tread is level with the landing
        line = LANDING[1]
        self.newel(foot + 0.08, line, 0.0, 1.32, "Newel_Foot", 0.18)
        self.balustrade("StairRail", (foot, line), (top, line), rise, UP + 0.0, every=0.3)

    def cask(self, m, x, y, z, yaw, radius=0.3, length=0.72):
        """A cask on its side, its round head looking along +x of `yaw`; `y` is its underside."""
        f = Frame((x, y + radius, z), yaw)
        for a, b, r in ((-length * 0.5, -length * 0.22, 0.93), (-length * 0.22, length * 0.22, 1.0), (length * 0.22, length * 0.5, 0.93)):
            f.log(m, (a, 0.0, 0.0), (b, 0.0, 0.0), radius * r, FRAME, sides=10, rings=2, wobble=0.0)
        for a in (-0.28, 0.28):
            f.log(m, (a * length - 0.016, 0.0, 0.0), (a * length + 0.016, 0.0, 0.0), radius * 0.985, TAR, sides=10, rings=2, wobble=0.0)

    def gallery(self):
        m = self.m("Frame")
        gx, gz, (lx, lz) = GALLERY_W, GALLERY_S, LANDING
        y0, y1 = UP - 0.3, UP - 0.04
        m.box((gx - 0.1, y0, ZP), (gx + 0.1, y1, NL), 2, FRAME)
        m.box((KX, y0 + 0.004, gz - 0.1), (EL, y1 - 0.004, gz + 0.1), 0, FRAME)
        m.box((gx, y0 + 0.004, lz - 0.1), (lx + 0.1, y1 - 0.004, lz + 0.1), 0, FRAME)
        m.box((lx - 0.08, y0, lz), (lx + 0.02, y1, NL), 2, FRAME)
        rail = UP + 1.14
        for name, x, z in (("Corner", gx, gz), ("West", gx, -16.0), ("SouthW", R2 - 0.05, gz), ("SouthE", R3, gz), ("Stair", lx, lz)):
            self.newel(x, z, 0.0, rail, "GalleryPost_" + name, straps=(2.05, UP - 0.24))
        for name, x, z in (("Landing", gx, lz), ("End", EL - 0.12, gz)):
            self.newel(x, z, UP - 0.05, rail, None, 0.18)
        self.balustrade("GalleryRail_W", (gx, gz), (gx, lz), UP, UP)
        self.balustrade("GalleryRail_S", (gx, gz), (EL - 0.1, gz), UP, UP)
        self.balustrade("GalleryRail_Landing", (gx, lz), (lx, lz), UP, UP)
        self.lamp("HallLantern", (R3, 6.95, N_RIDGE), chain=2.9)
        furn = self.m("Furniture")
        furn.box((-19.5, UP + 1.3, ZP + 0.1), (-19.05, UP + 1.33, ZP + 0.32), 0, WOOD)
        self.candle(-19.28, UP + 1.33, ZP + 0.2, "GalleryCandle")

    def guards_corner(self):
        furn = self.m("Furniture")
        za, zb, y0, _ = COUNTER_HATCH
        for a, b in ((GX - 0.2, GX + 0.02), (GX + 0.025, GX + 0.36)):
            furn.box((a, y0 - 0.02, za - 0.1), (b, y0 + 0.03, zb + 0.1), 2, WOOD)
        for z in (za + 0.12, zb - 0.12):
            furn.beam((GX + 0.05, y0 - 0.38, z), (GX + 0.3, y0 - 0.03, z), 0.06, 0.07, FRAME)
        self.solid("HatchCounter", (GX - 0.2, y0 - 0.06, za - 0.1), (GX + 0.36, y0 + 0.03, zb + 0.1), block=0.05)
        self.mug(furn, GX + 0.2, y0 + 0.03, -25.4)
        self.mug(furn, GX + 0.12, y0 + 0.03, -24.85)
        for z in (-28.0, -27.0):
            self.shield(GX + 0.1, 1.65, z, (1.0, 0.0, 0.0), 0.36)
        self.lamp("GuardsLantern", (-14.0, UP - 0.22, -25.9), chain=0.16)
        self.blades(-14.6, 0.0, -28.2, 0.5, 0.3, 14)
        # doors standing open: to the common room, to the yard
        for tag, x, yaw in (("W", GUARDS_DOOR[0] - 0.02, 98.0), ("E", GUARDS_DOOR[1] + 0.02, 82.0)):
            self.leaf("Leaf_Guards_" + tag, (x, 0.02, ZP - 0.13), yaw, 0.79, HEAD - 0.05)
        self.leaf("Leaf_Yard", (YARD_DOOR[1] + 0.02, 0.02, SL + 0.14), -90.0, 1.06, HEAD - 0.05)

    def behind(self):
        """Kitchen, service stair, cask room."""
        furn, props = self.m("Furniture"), self.m("Props")
        x, top = KITCHEN_FIRE
        self.fireplace("KitchenHearth", x, NL - 0.12, (0.0, -1.0), 1.9, 0.72, (0.4, 0.02, 0.8, top), light="KitchenHearthFire")
        iron = self.m("Iron")                                              # a pot on its crane
        iron.log((x + 0.1, 0.42, NL - 0.6), (x + 0.1, 0.68, NL - 0.6), 0.17, IRON, sides=10, rings=2, wobble=0.0)
        iron.log((x + 0.1, 0.68, NL - 0.6), (x + 0.1, 1.3, NL - 0.6), 0.012, IRON, sides=4, rings=2, wobble=0.0)
        self.shelving(furn, True, ZP + 0.1, ZP + 0.42, -24.2, KX - 0.1, (0.5, 1.0, 1.5), 1.75, 0.0, (-24.15, KX - 0.15))
        for k in range(8):
            y = (0.535, 1.035, 1.535)[k % 3]
            sx = -24.0 + (k * 0.77) % 1.8
            if k % 3 == 0:
                self.jar(furn, sx, y, ZP + 0.26, 0.09, 0.24, CLAY)
            else:
                self.mug(furn, sx, y, ZP + 0.26, 0.09, 0.07)
        self.solid("KitchenShelves", (-24.2, 0.0, ZP), (KX, 1.8, ZP + 0.44), block=0.05)
        self.leaf("Leaf_Alley", (X0 - 0.08, 0.02, ALLEY_DOOR[1] + 0.02), 270.0, 1.06, HEAD - 0.05)
        # the service stair to the dormitory
        s0, s1 = SERVICE
        going, rise = (s1 - s0) / RISERS, UP / RISERS
        xa, xb = SERVICE_X[0] + 0.02, SERVICE_X[1]
        self.flight(False, s0, going, rise, RISERS, 0.0, xa, xb, 1)
        self.ramp("Service_Walk", False, s0, rise, s0 + going * (RISERS - 1), UP, xa - 0.05, xb)
        self.walk("Service_Top_Walk", ((xa - 0.05 + xb) * 0.5, UP - 0.1, s1 - going * 0.5), (xb - xa + 0.05, 0.2, going + 0.02))
        self.newel(xb, s0 - 0.02, 0.0, 1.3, "Newel_Service", 0.14)
        self.balustrade("ServiceRail", (xb, s0), (xb, s1), rise, UP, every=0.5)
        self.balustrade("ServiceWell_E", (xb, s0 + 0.55), (xb, s1), UP, UP, every=0.5)
        self.balustrade("ServiceWell_S", (WL + 0.1, s0 + 0.55), (xb, s0 + 0.55), UP, UP, every=0.5)
        self.newel(xb, s0 + 0.55, UP - 0.05, UP + 1.1, None, 0.13)
        self.newel(xb, s1, UP - 0.05, UP + 1.1, None, 0.13)
        # the way down to the cellar, railed off
        cx0, cx1, ct, cf = CELLAR_STAIR
        self.balustrade("CellarRail_E", (cx1 + 0.06, cf), (cx1 + 0.06, ct), 0.0, 0.0, every=0.4)
        self.balustrade("CellarRail_S", (cx0, cf - 0.06), (cx1 + 0.06, cf - 0.06), 0.0, 0.0, every=0.4)
        for z in (cf - 0.06, ct):
            self.newel(cx1 + 0.06, z, 0.0, 1.12, None, 0.13)

    # -- upstairs ----------------------------------------------------------------------------------
    def upstairs(self):
        props = self.m("Props")
        for x0, x1, off in ((R1 + 0.2, R2 - 0.2, 0.75), (R2 + 0.2, R3 - 0.2, 1.1), (R3 + 0.2, EL - 0.2, 0.75)):   # a peg rail by each door
            z = SL + 0.13
            c = (x0 + x1) * 0.5 + off
            props.box((c - 0.45, UP + 1.55, z), (c + 0.35, UP + 1.63, z + 0.03), 0, FRAME)
            for s in (-0.3, 0.0, 0.25):
                props.box((c + s - 0.012, UP + 1.57, z + 0.03), (c + s + 0.012, UP + 1.6, z + 0.11), 2, WOOD)
        self.shirt(-19.95, UP + 1.55, SL + 0.15)
        # the balcony door stands open into room 3
        self.leaf("Leaf_Balcony", (EL - 0.16, UP + 0.02, BALCONY_DOOR[1] + 0.02), 180.0 + 8.0, 1.06, HEAD - 0.07)
        with self.drawing(140):     # as many as the tall shutter that hung here
            pass

    # -- outside -----------------------------------------------------------------------------------
    def steps(self, tag, along_x, line, out, a, b, tops, deep, foot):
        """Plank steps at a door: `line` is the wall's outer face, `tops` from the door down."""
        m, frame = self.m("Deck"), self.m("Frame")
        for k, y in enumerate(tops):
            d0, d1 = line + out * deep * k, line + out * (deep * (k + 1) + (0.0 if k == len(tops) - 1 else 0.04))
            lo, hi = min(d0, d1), max(d0, d1)
            for r0, r1 in m.rows(lo, hi, 0.18):
                m.box(*(((a, y - 0.06, r0 + 0.003), (b, y, r1 - 0.003)) if along_x else ((r0 + 0.003, y - 0.06, a), (r1 - 0.003, y, b))), grain=0 if along_x else 2, mat=WOOD)
            for s in (a + 0.12, b - 0.12):
                frame.box(*(((s - 0.06, foot, lo + 0.03), (s + 0.06, y - 0.06, hi - 0.03)) if along_x else ((lo + 0.03, foot, s - 0.06), (hi - 0.03, y - 0.06, s + 0.06))), grain=1, mat=FRAME)
            self.solid("Step_%s_%d" % (tag, k), *(((a, foot, lo), (b, y, hi)) if along_x else ((lo, foot, a), (hi, y, b))))

    def outside(self):
        frame, props, iron = self.m("Frame"), self.m("Props"), self.m("Iron")
        rng = self.rng
        # the street door: steps, hood on two posts, the leaf folded back, the lantern, the blank board
        self.steps("Main", False, X1 + 0.02, 1.0, MAIN_DOOR[0] - 0.25, MAIN_DOOR[1] + 0.25, (-0.22, -0.445), 0.56, -1.0)
        z0, z1, peak, tan, length = HOOD
        px = X1 + 1.24
        for k, z in enumerate((z0 + 0.3, z1 - 0.3)):
            top = peak - (px - X1) * tan - 0.12
            frame.box((px - 0.08, self.gl(px, z) - 0.35, z - 0.08), (px + 0.08, top, z + 0.08), 1, FRAME)
            self.solid("HoodPost_%s" % "SN"[k], (px - 0.08, -0.95, z - 0.08), (px + 0.08, top, z + 0.08), block=0.05)
            frame.beam((px, top - 0.5, z + (0.08 if k == 0 else -0.08)), (px, top - 0.02, z + (0.5 if k == 0 else -0.5)), 0.08, 0.08, FRAME, up=(1.0, 0.0, 0.0))
        frame.box((px - 0.07, peak - (px - X1) * tan - 0.14, z0 + 0.05), (px + 0.07, peak - (px - X1) * tan - 0.02 - 0.03, z1 - 0.05), 2, FRAME)
        self.slope("z", X1 + 0.02, peak, tan, 1, z0, z1, length, rafters=(z0 + 0.25, (z0 + z1) * 0.5, z1 - 0.25))
        self.pitched("Roof_Hood", "z", X1 + 0.02, peak, tan, 1, z0, z1, length)
        self.leaf("Leaf_Main", (X1 + 0.09, 0.02, MAIN_DOOR[0] - 0.06), 85.0, 1.42, MAIN_DOOR[2] - 0.06)
        self.bracket("DoorLantern", px, 2.12, z1 - 0.22, 0.0, 1.0)
        bz = -21.85
        frame.box((X1 - 0.1, 4.05, bz - 0.06), (X1 + 1.3, 4.17, bz + 0.06), 0, FRAME)
        frame.beam((X1, 3.6, bz), (X1 + 0.55, 4.06, bz), 0.08, 0.08, FRAME)
        for x in (X1 + 0.4, X1 + 1.05):
            self.m("Rope").log((x, 3.86, bz), (x, 4.06, bz), 0.014, ROPE, sides=5, rings=2, wobble=0.0)
        for k in range(3):
            props.box((X1 + 0.3, 3.3 + k * 0.19, bz - 0.025), (X1 + 1.15, 3.485 + k * 0.19, bz + 0.025), 0, WOOD)
        # the old road door, boarded up
        a, b = BOARDED
        self.trim(False, EL, a, b, 0.2, HEAD, thick=0.22, sill=False)
        for k, y in enumerate((0.45, 0.82, 1.18, 1.5, 1.85)):
            t = rng.uniform(-0.09, 0.09)
            d = norm((0.0, t, 1.0))
            props.framed((X1 + 0.05, y, (a + b) * 0.5 + rng.uniform(-0.05, 0.05)), d, (0.0, d[2], -d[1]), (1.0, 0.0, 0.0), ((b - a) * 0.5 + rng.uniform(0.08, 0.16), 0.085, 0.016), 0, rng.choice((WOOD, SHINGLE, LOG)))
        # the balcony
        ex, bz0, bz1 = BALCONY
        self.floorboards(EL + 0.02, ex, bz0, bz1, UP, part="Upper", thick=0.05, along_x=False, under=True)
        self.walk("Balcony_Walk", ((EL + ex) * 0.5, UP - 0.1, (bz0 + bz1) * 0.5), (ex - EL, 0.2, bz1 - bz0))
        for z in (bz0 + 0.12, (bz0 + bz1) * 0.5, bz1 - 0.12):
            frame.box((X1 - 0.35, UP - 0.21, z - 0.07), (ex + 0.05, UP - 0.05, z + 0.07), 0, FRAME)
        for z in (bz0 + 0.12, bz1 - 0.12):
            frame.beam((X1, UP - 1.15, z), (ex - 0.15, UP - 0.2, z), 0.1, 0.1, FRAME)
        ln = ex - 0.07
        for z in (bz0 + 0.07, bz1 - 0.07):
            self.newel(ln, z, UP - 0.05, UP + 1.12, None, 0.12)
            self.balustrade("BalconyRail_%s" % ("S" if z < -25.0 else "N"), (X1 + 0.02, z), (ln, z), UP, UP)
        self.balustrade("BalconyRail_E", (ln, bz0 + 0.07), (ln, bz1 - 0.07), UP, UP)
        # the yard: steps, the lean-to under room 2's window
        self.steps("Yard", True, Z0 - 0.02, -1.0, YARD_DOOR[0] - 0.12, YARD_DOOR[1] + 0.12, (-0.2, -0.42), 0.45, -1.0)
        self.walk("YardSill_Walk", ((YARD_DOOR[0] + YARD_DOOR[1]) * 0.5, -0.1, Z0 + 0.04), (YARD_DOOR[1] - YARD_DOOR[0], 0.2, 0.14))
        x0, x1, peak, tan, length = YARD_ROOF
        pz = Z0 - length + 0.27
        for k, x in enumerate((x0 + 0.25, x1 - 0.18)):
            top = peak - (Z0 - pz) * tan - 0.12
            frame.box((x - 0.07, self.gl(x, pz) - 0.35, pz - 0.07), (x + 0.07, top, pz + 0.07), 1, FRAME)
            self.solid("YardPost_%s" % "WE"[k], (x - 0.07, -0.8, pz - 0.07), (x + 0.07, top, pz + 0.07), block=0.05)
        frame.box((x0 + 0.05, peak - (Z0 - pz) * tan - 0.15, pz - 0.06), (x1 - 0.05, peak - (Z0 - pz) * tan - 0.04, pz + 0.06), 0, FRAME)
        self.slope("x", Z0 - 0.02, peak, tan, -1, x0, x1, length, rafters=(x0 + 0.2, (x0 + x1) * 0.5, x1 - 0.2))
        self.pitched("Roof_Yard", "x", Z0 - 0.02, peak, tan, -1, x0, x1, length)
        # the alley: kitchen step, the long lean-to
        stone = self.m("Stone")
        a, b = ALLEY_DOOR
        stone.box((X0 - 0.75, -0.7, a - 0.15), (X0 - 0.02, -0.1, b + 0.15), 2, RUBBLE, mode="stone")
        self.solid("Step_Alley_0", (X0 - 0.75, -0.7, a - 0.15), (X0 - 0.02, -0.1, b + 0.15))
        self.walk("AlleySill_Walk", (X0 + 0.04, -0.1, (a + b) * 0.5), (0.14, 0.2, b - a))
        z0, z1, peak, tan, length = ALLEY_ROOF
        px = X0 - length + 0.2
        top = peak - (X0 - px) * tan - 0.12
        for k, z in enumerate((z0 + 0.13, -18.95, z1 - 0.13)):
            frame.box((px - 0.07, self.gl(px, z) - 0.35, z - 0.07), (px + 0.07, top, z + 0.07), 1, FRAME)
            self.solid("AlleyPost_%d" % k, (px - 0.07, -0.6, z - 0.07), (px + 0.07, top, z + 0.07), block=0.05)
        frame.box((px - 0.06, top - 0.02, z0 + 0.03), (px + 0.06, top + 0.08, z1 - 0.03), 2, FRAME)
        runs = [z0 + 0.2 + i * (z1 - z0 - 0.4) / 5.0 for i in range(6)]
        self.slope("z", X0 - 0.02, peak, tan, -1, z0, z1, length, rafters=runs)
        self.pitched("Roof_Alley", "z", X0 - 0.02, peak, tan, -1, z0, z1, length)
        self.bracket("KitchenLantern", X0 - 0.1, 2.2, ALLEY_DOOR[0] - 0.2, -1.0, 0.0)

    def house_anchors(self):
        top = UP - 0.2
        self.area("roomHall", KX + 0.1, EL - 0.1, -0.3, top, ZP + 0.1, NL - 0.1)
        self.area("roomGuards", GX + 0.1, EL - 0.1, -0.3, top, SL + 0.1, ZP - 0.1)
        self.area("roomKitchen", WL + 0.1, KX - 0.1, -0.3, top, ZP + 0.1, NL - 0.1)
        self.area("roomStore", WL + 0.1, CX - 0.1, -0.3, top, SL + 0.1, ZP - 0.1)
        self.area("roomCasks", CX + 0.1, GX - 0.1, -0.3, top, SL + 0.1, ZP - 0.1)
        self.area("roomKeeper", WL + 0.1, R1 - 0.1, UP - 0.1, S_EAVE, SL + 0.1, ZP - 0.1)
        self.area("roomDormitory", WL + 0.1, KX - 0.1, UP - 0.1, S_EAVE, ZP + 0.1, NL - 0.1)
        for k, (x0, x1) in enumerate(((R1, R2), (R2, R3), (R3, EL))):
            self.area("room%d" % (k + 1), x0 + 0.1, x1 - 0.1, UP - 0.1, S_EAVE, SL + 0.1, ZP - 0.1)
        self.area("doorMain", X1 - 0.2, X1, 0.0, MAIN_DOOR[2], MAIN_DOOR[0], MAIN_DOOR[1])
        self.area("doorAlley", X0, X0 + 0.2, 0.0, HEAD, *ALLEY_DOOR)
        self.area("doorYard", YARD_DOOR[0], YARD_DOOR[1], 0.0, HEAD, Z0, Z0 + 0.2)
        for name, (a, b) in (("doorGuards", GUARDS_DOOR), ("doorCasks", CASK_DOOR), ("doorStore", STORE_DOOR)):
            self.area(name, a, b, 0.0, HEAD, ZP - 0.1, ZP + 0.1)
        self.area("doorService", KX - 0.1, KX + 0.1, 0.0, HEAD, *SERVICE_DOOR)
        self.area("doorDormitory", KX - 0.1, KX + 0.1, UP, UP + HEAD, *DORM_DOOR)
        self.area("doorBalcony", X1 - 0.2, X1, UP, UP + HEAD, *BALCONY_DOOR)
        self.area("yardWindow", YARD_WINDOW[0], YARD_WINDOW[1], YARD_WINDOW[2], YARD_WINDOW[3], Z0, Z0 + 0.2)
        # the game's own doors: their hinges, and the openings they shut
        for name, (a, b) in zip(("Keeper", "Room1", "Room2", "Room3"), (KEEPER_DOOR,) + ROOM_DOORS):
            self.at("hinge" + name, a, UP, ZP, 0.0)
            self.area("door" + name, a, b, UP, UP + HEAD, ZP - 0.1, ZP + 0.1)
        self.at("stairFoot", STAIR[0] + 0.55, 0.0, (LANDING[1] + NL) * 0.5, 270.0)
        self.at("stairTop", LANDING[0] - 0.8, UP, (LANDING[1] + NL) * 0.5, 270.0)
        self.at("serviceFoot", (SERVICE_X[0] + SERVICE_X[1]) * 0.5, 0.0, SERVICE[0] - 0.5, 0.0)
        self.at("serviceTop", (SERVICE_X[0] + SERVICE_X[1]) * 0.5, UP, SERVICE[1] + 0.6, 0.0)
        self.at("cellarTop", (CELLAR_STAIR[0] + CELLAR_STAIR[1]) * 0.5, 0.0, CELLAR_STAIR[2] + 0.6, 180.0)
        self.at("cellarFoot", (CELLAR_STAIR[0] + CELLAR_STAIR[1]) * 0.5, CELLAR_FLOOR, CELLAR_STAIR[3] - 0.5, 0.0)
        self.at("barkeep", (KX + 0.72 + BAR[0]) * 0.5, 0.0, -18.0, 90.0)
        self.at("roadSpot", -10.0, self.gl(-10.0, -28.3), -28.3, 90.0)     # Harl's night place, on the road

    # -- the cellar --------------------------------------------------------------------------------
    def cellar(self):
        self.range("Cellar")
        stone, frame, floor = self.m("Stone"), self.m("Frame"), self.m("Floor")
        x0, x1, z0, z1 = CELLAR
        t, fl, top = CELLAR_WALL, CELLAR_FLOOR, -0.06
        hx0, hx1, hz0, hz1 = HATCH
        low = fl - 0.25
        soffit = -0.6

        def wall(name, lo, hi):
            stone.box(lo, hi, 0, RUBBLE, skip=((1, 0),), mode="stone")
            self.solid(name, lo, hi)
        wall("Wall_N", (hx1, low, z1 + 0.06), (x1 + t, top, z1 + t))
        wall("Wall_S", (x0 - t, low, z0 - t), (x1 + t, top, z0 - 0.06))
        wall("Wall_E", (x1 + 0.06, low, z0 - t), (x1 + t, top, z1 + t))
        wall("Wall_W", (x0 - t, low, z0 - t), (x0 - 0.06, top, hz0))
        wall("Wall_W_Over", (x0 - t, soffit + 0.16, hz0), (x0 - 0.06, top, hz1))
        self.rubble(stone, (hx1, z1), (x1, z1), fl, top, (0.0, -1.0))
        self.rubble(stone, (x0, z0), (x1, z0), fl, top, (0.0, 1.0))
        self.rubble(stone, (x1, z0), (x1, z1), fl, top, (-1.0, 0.0))
        self.rubble(stone, (x0, z0), (x0, hz0), fl, top, (1.0, 0.0))
        self.rubble(stone, (x0, hz0), (x0, hz1), soffit + 0.18, top, (1.0, 0.0))
        frame.box((x0 - t - 0.02, soffit, hz0 - 0.15), (x0 + 0.03, soffit + 0.18, hz1 + 0.02), 2, FRAME)
        # the hatch's shaft and its kerb in the alley
        w = 0.5
        kerb = 0.06
        wall("Shaft_W", (hx0 - w, low, hz0 - 0.4), (hx0 - 0.06, HATCH_SILL, hz1 + 0.4))
        wall("Shaft_S", (hx0 - 0.06, low, hz0 - 0.4), (hx1, kerb, hz0 - 0.06))
        wall("Shaft_N", (hx0 - 0.06, low, hz1 + 0.06), (hx1, kerb, hz1 + 0.4))
        self.rubble(stone, (hx0, hz0), (hx0, hz1), fl, HATCH_SILL, (1.0, 0.0))
        self.rubble(stone, (hx0, hz0), (x0, hz0), fl, soffit, (0.0, 1.0))
        self.rubble(stone, (hx0, hz0), (hx1, hz0), soffit, kerb, (0.0, 1.0))
        self.rubble(stone, (hx0, hz1), (x0, hz1), fl, soffit, (0.0, -1.0))
        self.rubble(stone, (hx0, hz1), (hx1, hz1), soffit, kerb, (0.0, -1.0))
        self.rubble(stone, (hx0 - w, hz0 - 0.4), (hx1, hz0 - 0.4), -0.5, kerb, (0.0, -1.0))
        self.rubble(stone, (hx0 - w, hz1 + 0.4), (hx1, hz1 + 0.4), -0.5, kerb, (0.0, 1.0))
        for za, zb in ((hz0 - 0.4, hz0 + 0.02), (hz1 - 0.02, hz1 + 0.4)):  # the kerb's ends, either side of the sill
            stone.box((hx0 - w, -0.5, za), (hx0, kerb, zb), 0, RUBBLE, mode="stone")
            self.solid("Kerb_%s" % ("S" if za < hz0 else "N"), (hx0 - w, -0.5, za), (hx0, kerb, zb), block=0.05)
        # its leaves: the south one shut, the other folded back over it, a little askew
        props = self.m("Props")
        frame.box((hx0 - 0.02, kerb - 0.13, HATCH_SPLIT - 0.05), (hx1 - 0.02, kerb - 0.01, HATCH_SPLIT + 0.05), 0, FRAME)
        for y, turn, dx in ((kerb, 0.0, 0.0), (kerb + 0.075, 9.0, -0.06)):
            f = Frame(((hx0 + hx1) * 0.5 - 0.06 + dx, y, (hz0 + HATCH_SPLIT) * 0.5 - 0.05), turn)
            hw, hd = (hx1 - hx0) * 0.5 + 0.03, (HATCH_SPLIT - hz0) * 0.5 + 0.09
            for r0, r1 in props.rows(-hw, hw, 0.17):
                f.box(props, (r0 + 0.003, 0.0, -hd), (r1 - 0.003, 0.035, hd), 2, WOOD)
            for z in (-hd + 0.12, hd - 0.12):
                f.box(props, (-hw + 0.03, 0.035, z - 0.05), (hw - 0.03, 0.07, z + 0.05), 0, FRAME)
        self.solid("HatchLeaf", (hx0 - 0.05, kerb - 0.12, hz0 - 0.1), (hx1, kerb + 0.14, HATCH_SPLIT + 0.05), block=0.05)
        # the ladder
        m = self.m("Ladder")
        for s in (-1, 1):
            m.log((LADDER_X, fl - 0.05, LADDER_Z + s * LADDER_HALF), (LADDER_X, HATCH_SILL + 0.75, LADDER_Z + s * LADDER_HALF), 0.038, FRAME, sides=7, rings=4, wobble=0.004)
        for k in range(RUNGS):
            y = fl + RUNG_FIRST + RUNG * k
            m.log((LADDER_X, y, LADDER_Z - LADDER_HALF - 0.05), (LADDER_X, y + self.rng.uniform(-0.004, 0.004), LADDER_Z + LADDER_HALF + 0.05), 0.02, WOOD, sides=6, rings=2, wobble=0.0)
        self._p["ladders"].append({"name": "Ladder_Hatch", "mesh": "Ladder", "position": [LADDER_X, fl, LADDER_Z], "yaw": 270.0,
                                   "height": round(HATCH_SILL - fl, 4), "half": LADDER_HALF})
        # floor, stair, posts
        floor.box((hx0 - 0.1, low, hz0 - 0.1), (x0, fl, hz1 + 0.1), 0, EARTH, mode="stone")
        floor.box((x0 - 0.1, low, z0 - 0.1), (x1 + 0.1, fl, z1 + 0.1), 0, EARTH, mode="stone")
        self.walk("Shaft_Walk", ((hx0 + x0) * 0.5, fl - 0.1, (hz0 + hz1) * 0.5), (x0 - hx0, 0.2, hz1 - hz0))
        self.walk("Cellar_Walk", ((x0 + x1) * 0.5, fl - 0.1, (z0 + z1) * 0.5), (x1 - x0, 0.2, z1 - z0))
        cx0, cx1, ct, cf = CELLAR_STAIR
        n = 12
        going, drop = (ct - cf) / n, fl / n
        self.flight(False, ct, going, drop, n - 1, 0.0, cx0 + 0.02, cx1 - 0.02, -1)
        self.ramp("CellarStair_Walk", False, ct, 0.0, cf, fl, cx0, cx1)
        self.newel(-24.3, -25.4, fl, -0.25, "CellarPost", 0.22)
        frame.box((x0, -0.42, -25.5), (cx0 - 0.12, -0.25, -25.3), 0, FRAME)
        # the ale on its stillage, the cold end's stores
        furn = self.m("Furniture")
        for z in (z0 + 0.25, z0 + 0.62):
            furn.box((-26.8, fl + 0.18, z - 0.05), (-23.7, fl + 0.28, z + 0.05), 0, FRAME)
            for x in (-26.6, -25.25, -23.9):
                furn.box((x - 0.06, fl, z - 0.05), (x + 0.06, fl + 0.18, z + 0.05), 1, FRAME)
        for k in range(4):   # clear of the stair's foot
            self.cask(furn, -26.42 + k * 0.78, fl + 0.27, z0 + 0.45, 270.0, 0.32, 0.8)
        self.solid("CellarStillage", (-26.85, fl, z0), (-23.6, fl + 0.95, z0 + 0.88), block=0.05)
        for x, z, s, yaw in ((-21.1, -23.1, 0.55, 4.0), (-21.05, -23.75, 0.5, -7.0), (-21.12, -23.15, 0.45, 15.0)):
            self.crate(props, x, fl + (0.45 if yaw > 10 else 0.0), z, s, yaw)
        self.solid("CellarCrates", (-21.42, fl, -24.05), (x1, fl + 0.85, -22.75), block=0.05)
        for x, z, yaw, flat in ((-25.9, -23.1, 0.0, True), (-25.2, -23.05, 8.0, True), (-25.55, -23.08, 2.0, True), (-24.5, -23.0, 0.0, False)):
            self.sack(self.m("Cloth"), x, fl + (0.22 if x == -25.55 else 0.0), z, yaw + 90.0 if flat else yaw, flat)
        self.solid("CellarSacks", (-26.25, fl, -23.45), (-24.25, fl + 0.6, z1), block=0.05)
        self.lamp("CellarLantern", (-23.2, -0.25, -25.0), chain=0.1)
        self.area("roomCellar", x0 + 0.1, x1 - 0.1, fl - 0.1, -0.3, z0 + 0.1, z1 - 0.1)
        self.area("hatchShaft", hx0 + 0.02, hx1 - 0.02, fl, kerb, HATCH_SPLIT + 0.05, hz1 - 0.02)
        self.at("ladderTop", hx0 - 0.78, self.gl(hx0 - 0.78, LADDER_Z), LADDER_Z, 270.0)
        self.end_range()

    # -- what stands in the rooms: one piece each ----------------------------------------------------
    def trestle(self, name, wx, wz, along_x, half, wide, things, benches=(-1, 1), base=FLOOR, reach=None):
        """A plank table with its benches (`benches`: the sides that have one), and what stands on it."""
        self.piece(name, wx, wz, base=base)
        furn = self.m("Furniture")
        P = (lambda s, d: (s, d)) if along_x else (lambda s, d: (d, s))
        hx, hz = P(half, wide)
        self.desk("Furniture", "Table", 0.0, 0.0, hx, hz)
        for s in benches:
            x, z = P(0.0, s * (wide + (reach or 0.27)))
            self.seat("Bench_%s" % ("A" if s < 0 else "B"), x, z, 0.0, half - 0.05, along_x=along_x, m=furn)
        for kind, s, d in things:
            x, z = P(s, d)
            if kind == "jug":
                self.jar(furn, x, 0.76, z, 0.085, 0.25, CLAY)
            elif kind == "mug":
                self.mug(furn, x, 0.76, z)
            elif kind == "bowl":
                self.mug(furn, x, 0.76, z, 0.1, 0.05)
            elif kind == "stool":
                self.stool("Stool_%d" % int(s * 100), x, z)
        self.end()

    def bed(self, m, x, z, along_x, head, wool=WOOL):
        """A plank bed 2 x 0.96 m with a straw tick, a blanket and a bolster; `head`: the end (-1 | 1) the bolster is at."""
        cloth = self.m("Cloth")
        P = (lambda s, d: (x + s, z + d)) if along_x else (lambda s, d: (x + d, z + s))

        def box(mesh, s0, s1, d0, d1, y0, y1, run, mat, mode="plank"):
            a, b = P(s0, d0), P(s1, d1)
            mesh.box((a[0], y0, a[1]), (b[0], y1, b[1]), {None: 1, "s": 0 if along_x else 2, "d": 2 if along_x else 0}[run], mat, mode=mode)
        for d in (-0.46, 0.46):
            box(m, -1.0, 1.0, d - 0.025, d + 0.025, 0.2, 0.42, "s", WOOD)
        for s in (-1.0, 1.0):
            box(m, s - 0.03, s + 0.03, -0.48, 0.48, 0.2, 0.72 if s == head else 0.46, "d", FRAME)
            for d in (-0.44, 0.44):
                box(m, s - 0.045, s + 0.045, d - 0.045, d + 0.045, 0.0, 0.78 if s == head else 0.5, None, FRAME)
        box(cloth, -0.97, 0.97, -0.43, 0.43, 0.26, 0.45, "s", CLOTH, "stone")
        a, b = sorted((head * 0.42, -head * 0.95))
        box(cloth, a, b, -0.47, 0.47, 0.3, 0.485, "s", wool, "stone")
        a, b = sorted((head * 0.62, head * 0.93))
        box(cloth, a, b, -0.36, 0.36, 0.44, 0.54, "d", LINEN, "stone")
        lo, hi = P(-1.03, -0.49), P(1.03, 0.49)
        self.solid("Bed", (lo[0], 0.0, lo[1]), (hi[0], 0.5, hi[1]), block=0.05)

    def furniture(self):
        rng = self.rng
        up = FLOOR + UP
        self.trestle("Table_Window", -12.35, -17.25, False, 0.85, 0.33, (("jug", 0.2, 0.05), ("mug", -0.3, 0.12), ("bowl", 0.5, -0.1)), benches=(-1, 1), reach=0.25)
        self.trestle("Table_Hearth", -19.15, -21.72, True, 0.85, 0.33, (("jug", -0.3, 0.0), ("mug", 0.1, 0.12), ("mug", 0.45, -0.1), ("stool", 1.08, 0.0)), benches=(1,), reach=0.25)
        self.trestle("Table_Bar", -18.95, -14.55, True, 0.75, 0.32, (("mug", -0.2, 0.05), ("bowl", 0.25, -0.05), ("mug", 0.5, 0.1)), reach=0.25)
        self.trestle("Table_Stair", -16.1, -16.0, True, 0.95, 0.35, (("jug", 0.35, 0.05), ("mug", 0.0, -0.12), ("mug", -0.5, 0.1), ("jug", -0.72, -0.05)))
        self.trestle("Table_Guards", -13.0, -26.3, False, 1.0, 0.4, (("jug", 0.0, 0.05), ("mug", 0.45, -0.15), ("mug", -0.4, 0.2), ("bowl", -0.65, -0.1), ("mug", 0.7, 0.15)))

        self.piece("Table_GuardsSmall", -16.6, -26.6, base=FLOOR)
        furn = self.m("Furniture")
        self.desk("Furniture", "Table", 0.0, 0.0, 0.42, 0.4)
        self.stool("Stool_A", -0.72, 0.05)
        self.stool("Stool_B", 0.1, 0.68)
        self.mug(furn, 0.15, 0.76, 0.1)
        for k in range(5):                                                 # dice and tallies: the guards' game
            f = Frame((-0.18 + rng.uniform(-0.08, 0.08), 0.76, rng.uniform(-0.16, 0.16)), rng.uniform(0.0, 90.0))
            f.box(furn, (-0.012, 0.0, -0.012), (0.012, 0.024, 0.012), 1, PALE)
        self.end()

        self.piece("SpearRail", -17.6, -28.55, base=FLOOR)
        props = self.m("Props")
        for y in (0.5, 1.45):
            props.box((-0.95, y, -0.1), (0.95, y + 0.08, -0.04), 0, FRAME)
        for k in range(6):
            x = -0.8 + k * 0.32
            self.spear((x, 0.02, 0.16), (x + rng.uniform(-0.03, 0.03), 1.95, -0.02))
        self.solid("Rail", (-0.98, 0.0, -0.14), (0.98, 1.95, 0.2), block=0.05)
        self.end()

        self.piece("GuardsCask", -18.5, -23.55, base=FLOOR)
        self.barrel(self.m("Props"), 0.0, 0.0, y=0.0, name="Cask")
        self.jar(self.m("Props"), 0.05, 0.82, 0.05, 0.08, 0.22, CLAY)
        self.end()

        self.piece("KitchenTable", -24.1, -18.0, base=FLOOR)
        furn = self.m("Furniture")
        self.desk("Furniture", "Table", 0.0, 0.0, 0.5, 1.15, 0.84)
        self.jar(furn, 0.2, 0.84, 0.6, 0.11, 0.28, CLAY)
        self.mug(furn, -0.15, 0.84, 0.75, 0.13, 0.07)
        self.mug(furn, 0.1, 0.84, -0.2, 0.12, 0.07)
        furn.box((-0.32, 0.84, -0.8), (0.05, 0.87, -0.3), 2, WOOD)
        for k in range(4):                                                 # loaves
            furn.log((0.12 + (k % 2) * 0.17, 0.9, -0.85 + (k // 2) * 0.2), (0.26 + (k % 2) * 0.17, 0.9, -0.85 + (k // 2) * 0.2), 0.065, CLAY, sides=7, rings=3, wobble=0.004)
        self.end()

        self.piece("StoreGoods", -25.0, -27.3, base=FLOOR)
        props, cloth = self.m("Props"), self.m("Cloth")
        for x, z, yaw in ((-1.85, -0.95, 0.0), (-1.15, -0.95, 5.0), (-0.45, -0.98, -4.0), (-1.5, -0.55, 3.0)):
            self.sack(cloth, x, 0.0, z, yaw, True)
        self.sack(cloth, -1.5, 0.23, -0.93, 2.0, True)
        self.sack(cloth, -0.8, 0.23, -0.95, -3.0, True)
        for x, z, yaw in ((0.3, -1.05, 10.0), (0.75, -1.0, -8.0)):
            self.sack(cloth, x, 0.0, z, yaw)
        self.solid("Sacks", (-2.2, 0.0, -1.35), (1.05, 0.6, -0.25), block=0.05)
        for x, y, z, s, yaw in ((2.2, 0.0, -0.85, 0.6, 3.0), (2.18, 0.49, -0.87, 0.45, 14.0), (2.25, 0.0, -0.15, 0.5, -5.0)):
            self.crate(props, x, y, z, s, yaw)
        self.solid("Crates", (1.88, 0.0, -1.2), (2.55, 0.9, 0.15), block=0.05)
        self.barrel(props, -1.95, 1.2, y=0.0, name="Salt")
        self.barrel(props, -1.9, 1.88, y=0.0, radius=0.26, height=0.74, name="Meal")
        self.end()

        self.piece("CaskRack", -19.5, -27.35, base=FLOOR)
        furn = self.m("Furniture")
        for y in (0.12, 0.92):
            for x in (-0.24, 0.24):
                furn.box((x - 0.045, y, -1.2), (x + 0.045, y + 0.1, 1.2), 2, FRAME)
        for z in (-1.15, 0.0, 1.15):
            for x in (-0.3, 0.3):
                furn.box((x - 0.05, 0.0, z - 0.05), (x + 0.05, 1.55, z + 0.05), 1, FRAME)
        for y in (0.2, 1.0):
            for z in (-0.82, -0.32, 0.32, 0.82):
                self.cask(furn, 0.0, y, z, 180.0, 0.235, 0.62)
        self.solid("Rack", (-0.36, 0.0, -1.22), (0.36, 1.55, 1.22), block=0.05)
        self.end()

        for name, wx, wz, along_x, head, chest in (("GuestBed_1", -21.1, -28.15, True, -1, (1.35, 0.05)), ("GuestBed_2", -18.1, -25.2, False, 1, (0.02, -1.4)), ("GuestBed_3", -13.0, -28.15, True, 1, (-1.4, 0.02))):
            self.piece(name, wx, wz, base=up)
            furn = self.m("Furniture")
            self.bed(furn, 0.0, 0.0, along_x, head)
            x, z = chest
            furn.box((x - 0.2, 0.0, z - 0.2), (x + 0.2, 0.42, z + 0.2), 1, WOOD)
            furn.box((x - 0.23, 0.42, z - 0.23), (x + 0.23, 0.46, z + 0.23), 0, FRAME)
            self.solid("Stand", (x - 0.23, 0.0, z - 0.23), (x + 0.23, 0.46, z + 0.23), block=0.05)
            self.mug(furn, x + 0.05, 0.46, z)
            self.end()

        self.piece("Pallets", -24.0, -18.0, base=up)
        cloth, straw = self.m("Cloth"), self.m("Straw")
        spots = ((0.1, -3.25, 90.0), (0.95, -3.22, 90.0), (1.72, -3.2, 90.0), (1.65, 1.45, 90.0), (1.65, 3.35, 90.0), (-1.72, 1.05, 90.0))
        for k, (x, z, yaw) in enumerate(spots):
            f = Frame((x, 0.0, z), yaw + rng.uniform(-3.0, 3.0))
            m = cloth
            m.framed(f.pt(0.0, 0.065, 0.0), f.ax, f.ay, f.az, (0.93, 0.065, 0.35), 0, CLOTH, mode="stone", jitter=0.05, skip=((1, 0),))
            head = 1 if z < 0 else -1
            m.framed(f.pt(-head * -0.72, 0.16, 0.0), f.ax, f.ay, f.az, (0.14, 0.045, 0.28), 2, LINEN if k % 2 else CLOTH, mode="stone", jitter=0.08, skip=((1, 0),))
            if k != 3:
                m.framed(f.pt(-head * 0.28, 0.14, 0.0), f.ax, f.ay, f.az, (0.6, 0.022, 0.37), 0, WOOL, mode="stone", jitter=0.06, skip=((1, 0),))
            self.blades(x, 0.0, z, 0.5, 1.0, 12)
            self.solid("Pallet_%d" % k, (x - 0.36, 0.0, z - 0.94), (x + 0.36, 0.15, z + 0.94), block=0.0)
        self.end()

        self.piece("KeeperBed", -26.65, -27.2, base=up)
        furn = self.m("Furniture")
        self.bed(furn, 0.0, 0.0, False, -1)
        self.desk("Furniture", "Desk", 2.6, -1.15, 0.6, 0.32, 0.76)
        self.box_book(furn, 2.6, 0.76, -1.15, 90.0)
        self.stool("DeskStool", 2.55, -0.5)
        self.chest("Furniture", "Strongbox", 1.25, 0.0, -1.2, 0.4, 0.26, 0.5)
        self.end()

        # the alley
        self.piece("WashTub", -28.02, -17.85)
        m = self.m("Props")
        n, r0, r1, h = 14, 0.4, 0.5, 0.52
        for k in range(n):
            t = 2.0 * math.pi * (k + 0.5) / n
            c, s = math.cos(t), math.sin(t)
            w = r1 * math.tan(math.pi / n) + 0.004
            high = h + (0.13 if k in (2, 9) else 0.0)
            tilt = norm((c * (r1 - r0), h, s * (r1 - r0)))
            out = norm((c * h, -(r1 - r0), s * h))
            m.framed(((r0 + r1) * 0.5 * c, high * 0.5 - 0.02, (r0 + r1) * 0.5 * s), tilt, (-s, 0.0, c), out, (high * 0.5, w, 0.016), 0, WOOD, skip=((0, 0),))
        for y in (0.12, 0.38):
            m.ring((0.0, y, 0.0), r0 + (r1 - r0) * y / h + 0.012, 0.014, TAR, segs=14, sides=4)
        m.log((0.0, 0.0, 0.0), (0.0, 0.4, 0.0), 0.44, TAR, sides=14, rings=2, wobble=0.0)
        self.solid("Tub", (-0.42, -0.05, -0.42), (0.42, 0.52, 0.42), block=0.1)
        self.end()

        self.piece("AlleyCasks", -27.85, -21.55)
        props = self.m("Props")
        self.barrel(props, 0.0, -0.33, name="Cask_0")
        self.barrel(props, 0.03, 0.32, radius=0.27, height=0.76, name="Cask_1")
        self.end()

        self.piece("Firewood", -27.8, -16.55)
        props = self.m("Props")
        for row in range(6):
            for k in range(6 - (row % 2)):
                z = -0.52 + (k + 0.5 * (row % 2)) * 0.2
                props.log((-0.24 + rng.uniform(-0.03, 0.03), 0.06 + row * 0.135, z), (0.26 + rng.uniform(-0.03, 0.03), 0.06 + row * 0.135, z + rng.uniform(-0.02, 0.02)),
                          rng.uniform(0.07, 0.088), LOG if (row + k) % 3 else FRAME, sides=6, rings=2, wobble=0.0)
        self.solid("Stack", (-0.27, -0.05, -0.62), (0.3, 0.9, 0.62), block=0.1)
        self.end()

    def build(self):
        self.house()
        self.cellar()
        self.furniture()
        self.anchor("feature", *CENTRE)                                    # world x, z: the layout's short-measure

    def restricted(self):
        cx, cz = CENTRE
        return [{"area": area, "name": name, "piece": piece, "box": [round(v, 3) for v in (b[0] - cx, b[1] - cx, b[2], b[3], b[4] - cz, b[5] - cz)]}
                for area, name, piece, b in RESTRICTED]


def hole_cells(rect):
    """The terrain cells lying wholly inside a world rectangle (min x, min z, max x, max z): their own rectangle."""
    x0 = math.ceil((rect[0] - TERRAIN_MIN) / TERRAIN_CELL - 1e-4)
    z0 = math.ceil((rect[1] - TERRAIN_MIN) / TERRAIN_CELL - 1e-4)
    x1 = math.floor((rect[2] - TERRAIN_MIN) / TERRAIN_CELL + 1e-4)
    z1 = math.floor((rect[3] - TERRAIN_MIN) / TERRAIN_CELL + 1e-4)
    return [TERRAIN_MIN + x0 * TERRAIN_CELL, TERRAIN_MIN + z0 * TERRAIN_CELL, TERRAIN_MIN + x1 * TERRAIN_CELL, TERRAIN_MIN + z1 * TERRAIN_CELL]


def check_holes():
    """The cut cells' edges must end inside the walls that hide them (the builder cuts whole cells only)."""
    room, hatch = (hole_cells(r) for r in HOLES)
    x0, x1, z0, z1 = CELLAR
    t = CELLAR_WALL
    problems = []
    if not (x0 - t < room[0] < x0 and x1 < room[2] < x1 + t and z0 - t < room[1] < z0 and z1 < room[3] < z1 + t):
        problems.append("the cellar's hole (%s) does not end inside its walls" % ", ".join("%.3f" % v for v in room))
    if not (HATCH[0] - 0.5 < hatch[0] < HATCH[0] and HATCH[2] - 0.4 < hatch[1] < HATCH[2] and HATCH[3] < hatch[3] < HATCH[3] + 0.4):
        problems.append("the hatch's hole (%s) does not end inside its walls" % ", ".join("%.3f" % v for v in hatch))
    if abs(hatch[2] - room[0]) > 1e-3:
        problems.append("the two holes do not meet (x %.3f and %.3f)" % (hatch[2], room[0]))
    if problems:
        raise RuntimeError("; ".join(problems))
    return [[round(v, 5) for v in r] for r in (room, hatch)]


def all_slots():
    out = slots()
    for name, tint in OWN_SLOTS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Roughness"].default_value = 0.9
            bsdf.inputs["Base Color"].default_value = tint
        out.append(m)
    return out


def main(out=None):
    source = _HERE if out is None else out
    out = os.path.dirname(_HERE) if out is None else out
    cells = check_holes()
    site = ShortMeasure()
    site.build()

    name = "ShortMeasure"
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
    mats = all_slots()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    parts = {"version": 1, "centre": list(CENTRE), "floor": FLOOR, "triangles": triangles, "total": sum(triangles.values()),
             "holes": cells, "pieces": list(site.pieces.values()), "anchors": site.anchors, "restricted": site.restricted()}
    # written out in full first, so nothing can fail between the FBX and its parts file: the two must never be a version apart
    text = json.dumps(parts, indent=1)
    export(objects, os.path.join(out, name + ".fbx"))
    with open(os.path.join(out, name + ".json"), "w") as f:
        f.write(text)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(source, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "parts": triangles, "total": parts["total"]}


if __name__ == "__main__":
    folder = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None
    result = main(folder)
    print("short measure:", json.dumps(result["pieces"]), "total", result["total"])
    print("largest parts:", sorted(result["parts"].items(), key=lambda p: -p[1])[:24])
