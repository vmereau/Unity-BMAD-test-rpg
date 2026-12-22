"""Area 1 garrison: the guards' closed quarter. Barracks with the stone armoury, the chiefs' raised staff house with its
porch and pay hatch, the Short Measure (the alehouse in the wall), the grain store on stilts, the gate tower with the
sergeant's room, both gates, the log walls between the buildings, and the yard (mess under canvas, arms bench, well,
pells, butts, queue rail).

Run in Blender (5.x):  blender -b -P build_garrison.py [-- <another output folder>]
or from a session:      runpy.run_path(r"...\\build_garrison.py", run_name="garrison_run")["main"]()

Reads   garrison_ground.json (Tools/World/Capture Garrison Ground: the terrain's heights under the plot).
Writes  ../Garrison.fbx, ../Garrison.json (pieces with their colliders, walk surfaces, Not Walkable volumes, lamps,
        lights and ladders; the anchors GarrisonBuilder and the tests read) and Garrison.blend (the built objects only:
        this script is the source).

The helpers come from the forge and store's script, loaded as a library, which loads the Stoneworks', the fishery's and
the warehouse's (Camp/CLAUDE.md -> One wood, by construction). In Unity Wh_Earth is charcoal and Wh_Tarp sackcloth, as
in the forge; the Ga_* slots are this model's own (GarrisonBuilder.Slots).

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z), the layout's `garrison-barracks`.
Every piece is modelled round its own origin: a building's on its floor, the rest on the captured ground. Sizes the
game depends on are the constants of the first block (GARRISON_CONCEPTS.md -> Build brief).
"""
import json
import math
import os
import runpy
import sys

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_FORGE = runpy.run_path(os.path.join(_MODELS, "forge store", "Source~", "build_forge_store.py"), run_name="forge_store_lib")
ForgeStore, Stoneworks, Frame, I, _Meshes, _LIB = (_FORGE[n] for n in ("ForgeStore", "Stoneworks", "Frame", "I", "_Meshes", "_LIB"))
norm, materials, export, to_blender, Ground = (_FORGE[n] for n in ("norm", "materials", "export", "to_blender", "Ground"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
COAL, CLOTH = EARTH, TARP
OWN_SLOTS = (("Ga_Log", (0.42, 0.33, 0.25, 1.0)), ("Ga_LogTip", (0.72, 0.6, 0.44, 1.0)), ("Ga_Straw", (0.62, 0.53, 0.3, 1.0)),
             ("Ga_Canvas", (0.6, 0.57, 0.48, 1.0)), ("Ga_Linen", (0.7, 0.68, 0.62, 1.0)))
LOG, TIP, STRAW, CANVAS, LINEN = range(10, 15)

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
CENTRE = (-23.0, -41.7)               # the layout's garrison-barracks: the prefab's origin
ALEHOUSE_FEATURE = (-17.0, -25.6)     # the layout's short-measure, which the same prefab covers
DOOR_HEAD = 2.15

BARRACKS = (-23.0, -41.7, 17.2, 0.77)          # x, z, yaw, floor
BAR_HALF = (7.5, 2.75)
BAR_WALL, BAR_PEAK, BAR_TAN, BAR_OVER = 3.0, 5.0, 0.691, 0.42
BAR_DOOR = (-6.3, -4.9)
BAR_WINDOWS = ((-2.8, -2.0), (0.6, 1.4))
ARMOURY = (3.45, 4.9, 6.0)                      # its west wall's west face, its door
BED_X, BED_STEP, BED_Z = -6.3, 1.6, -1.5        # six beds along the back wall, heads to it
BARREL, CRATE = (7.0, 3.75), (2.8, 3.4)         # the user's own, out of the front wall's way (the barracks' frame)

STAFF = (-39.0, -22.62, 180.7, 1.12)
STAFF_HALF = (6.0, 2.75)
STAFF_WALL, STAFF_PEAK, STAFF_TAN = 2.9, 5.0, 0.727
STAFF_DOOR = (-2.6, -1.4)
STAFF_WINDOWS = ((-5.0, -4.1), (0.4, 1.3), (3.5, 4.4))
OFFICE, LEDGER = -2.9, 2.2                      # the two partitions
PART_DOOR = (0.85, 1.95)
HATCH = (-1.25, 0.05, 0.95, 1.95)               # in the pay office's gable: z, z, y, y
PORCH = (4.95, 4.8)                             # deck edge, post line
PORCH_POSTS = (-5.8, -3.0, -0.2, 1.8, 3.8, 5.8)
STEPS_X = -1.6

ALE = (-17.0, -25.6, 180.0, 0.62)
ALE_HALF = (5.5, 3.25)
ALE_WALL, ALE_PEAK, ALE_TAN = 3.0, 5.3, 0.677
ALE_ROAD_DOOR = (-0.1, 1.1)                     # in the road gable: z, z
ALE_YARD_DOOR = (-2.6, -1.4)                    # in the yard wall: x, x

GRAIN = (-24.96, -24.66, 86.0, 0.62)
GRAIN_HALF = (2.5, 2.0)
GRAIN_FLOOR, GRAIN_WALL, GRAIN_PEAK, GRAIN_TAN = 1.31, 3.2, 4.6, 0.65

TOWER = (-12.4, -31.6, 0.0, 0.16)
TOWER_HALF = 1.6
RUNG_FIRST, RUNG = 0.2, 0.245                   # where the climb clips put hands and feet (build_camp_gates.py)
TOWER_RUNGS = 16                                # deck = the ladder's foot + 0.2 + 0.245 * 16
TOWER_LADDER = (-2.02, 0.8)                     # its rungs' plane and middle, outside the yard wall, climbed facing +x
LADDER_HALF, LADDER_OVER = 0.3, 1.05
TOWER_DOOR = (-1.2, -0.2)                       # z, z in the yard wall
TOWER_ROOM = 0.12
DECK_HALF = 1.86

MAIN_GATE = (-12.4, -35.0, 0.0)
MAIN_HALF = 1.55                                # post to post / 2
MAIN_POST = 0.17
SECOND_GATE = (-30.0, -25.4, 0.0)
SECOND_HALF, SECOND_POST = 1.16, 0.16
LOG_WALLS = (                                   # name, from, to, height, the yard's side
    ("Wall_Front", (-12.45, -36.86), (-15.0, -41.4), 3.2, (-1.0, 0.0)),
    ("Wall_Alley_W", (-32.85, -25.4), (-31.45, -25.4), 3.1, (0.0, -1.0)),
    ("Wall_Alley_E", (-28.55, -25.4), (-27.1, -25.4), 3.1, (0.0, -1.0)),
    ("Wall_Bank", (-45.2, -25.0), (-49.3, -25.0), 3.1, (0.0, -1.0)),
    ("Wall_Armoury", (-16.2, -46.3), (-16.9, -47.2), 3.1, (-1.0, 0.0)),
    ("Wall_Tower", (-11.42, -28.78), (-11.3, -29.97), 3.1, (-1.0, 0.0)),
)
MESS = (-21.65, -35.75)
GRINDSTONE = (-17.6, -37.6, 0.0)
ARMS_RACK = (-14.15, -38.75, 29.3)              # along the front log wall, its back to it
QUEUE_RAIL = (-31.3, -21.9, 0.0)
WELL = (-26.63, -32.55, 0.0)
PELLS = ((-34.16, -36.1, 130.6), (-35.1, -38.62, 23.5), (-33.46, -40.33, 49.6), (-31.26, -39.87, -44.3), (-30.34, -37.48, -21.5))
BUTTS = ((-43.78, -34.43, 90.0), (-43.69, -32.49, 90.0), (-43.69, -30.89, 90.0))

# The restricted ground: area, name, piece whose frame it is in ("" = the world: x, z, yaw), then x, x, y, y, z, z.
# Boxes of one area may overlap at a turned wall; the two areas never do.
YARD, STORES = "RA_Garrison", "RA_GarrisonStores"
RESTRICTED = (
    (YARD, "Yard", "", (0.0, 0.0, 0.0), (-33.0, -14.1, 0.0, 3.0, -36.8, -28.95)),
    (YARD, "Gate", "", (0.0, 0.0, 0.0), (-14.1, -12.6, -0.2, 3.0, -36.5, -33.35)),
    (YARD, "TowerCorner", "", (0.0, 0.0, 0.0), (-14.1, -11.6, -0.2, 3.0, -29.95, -28.95)),
    (YARD, "Drill", "", (0.0, 0.0, 0.0), (-46.4, -33.0, 0.0, 3.0, -36.8, -27.7)),
    (YARD, "DrillSouth", "", (0.0, 0.0, 0.0), (-38.5, -29.0, 0.0, 3.0, -39.2, -36.8)),
    (YARD, "Palisade", "", (-46.0, -37.0, 23.5), (0.4, 16.1, 0.0, 3.0, 0.3, 4.2)),
    (YARD, "Bank", "", (0.0, 0.0, 0.0), (-47.4, -45.0, 0.0, 4.5, -32.0, -25.2)),
    (YARD, "BankEnd", "", (0.0, 0.0, 0.0), (-49.3, -47.4, 0.0, 5.0, -28.4, -25.2)),
    (YARD, "SecondGate", "", (0.0, 0.0, 0.0), (-33.0, -27.0, 0.0, 3.0, -28.95, -25.6)),
    (YARD, "StoreSteps", "", (0.0, 0.0, 0.0), (-27.2, -22.65, 0.0, 3.0, -28.95, -27.3)),
    (YARD, "BarracksFront", "Barracks", None, (-7.4, 7.3, -0.8, 2.3, 2.6, 7.3)),
    (YARD, "BarracksBack", "Barracks", None, (-7.4, 7.2, -0.8, 2.3, -3.9, -2.85)),
    (YARD, "FrontWall", "Wall_Front", None, None),
    (YARD, "BarracksRoom", "Barracks", None, (-7.3, 3.4, -0.3, 3.0, -2.6, 2.6)),
    (YARD, "StaffRooms", "StaffHouse", None, (-5.8, 2.1, -0.3, 2.9, -2.6, 2.6)),
    (YARD, "Porch", "StaffHouse", None, (-6.0, 6.0, -0.3, 2.6, 2.6, 5.0)),
    (YARD, "TowerRoom", "Tower", None, (-1.7, 1.45, -0.1, 3.7, -1.45, 1.45)),
    (YARD, "TowerDeck", "Tower", None, (-1.85, 1.85, 4.1, 6.3, -1.85, 1.85)),
    (YARD, "TowerLadder", "Tower", None, (-2.75, -1.86, 2.85, 6.3, 0.2, 1.4)),   # from the yard's box up to the deck's
    (STORES, "Armoury", "Barracks", None, (3.8, 7.05, -0.3, 3.0, -2.3, 2.58)),
    (STORES, "LedgerRoom", "StaffHouse", None, (2.3, 5.75, -0.3, 2.9, -2.5, 2.5)),
)

NOT_WALKABLE = ("Roof", "Props", "Furniture")
IGNORED = ("Iron", "Rope", "Straw", "Coal", "Cloth", "Under", "Ladder", "Banner", "Canvas")   # the rest is baked as it is


class Garrison(ForgeStore):
    def __init__(self, seed=91):
        Stoneworks.__init__(self, seed)
        self.g = Ground(os.path.join(_HERE, "garrison_ground.json"))

    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "ladders": [], "lamps": [],
                   "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def slope(self, *args, **kw):
        kw.setdefault("wide", (0.31, 0.5))
        super().slope(*args, **kw)
        self.fillet(*args, clip=kw.get("clip"))

    def fillet(self, ridge, c0, peak, tan, side, r0, r1, length, clip=None):
        """The tilting batten along the eave under the lowest shingles, which have no underside: without it the sky shows there."""
        C, S = 1.0 / math.hypot(1.0, tan), tan / math.hypot(1.0, tan)
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        down, normal, axis = P(side * C, -S, 0.0), P(side * S, C, 0.0), P(0.0, 0.0, 1.0)
        if clip:                                                          # a hip: the batten ends where the eave does
            runs = [r0 + (r1 - r0) * k / 40.0 for k in range(41)]
            runs = [r for r in runs if clip(r)[0] < length - 0.05 and clip(r)[1] > length - 0.02]
            if not runs:
                return
            r0, r1 = runs[0], runs[-1]
        s = length / C - 0.045
        o = P(c0, peak, (r0 + r1) * 0.5)
        o = [o[k] + down[k] * s + normal[k] * 0.019 for k in range(3)]
        self.m("Roof").framed(o, axis, normal, down, ((r1 - r0) * 0.5, 0.019, 0.05), 0, FRAME, skip=((1, 0),))

    # -- walls -------------------------------------------------------------------------------------
    def rubble(self, m, a, b, y0, y1, out, holes=()):
        """Coarse random rubble on the upright face a -> b (x, z): larger stones than Stoneworks.face, about half its cost."""
        rng = self.rng
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz)
        ux, uz = dx / length, dz / length
        y = y0
        while y < y1 - 0.06:
            h = min(rng.uniform(0.25, 0.42), y1 - y)
            if y1 - (y + h) < 0.16:
                h = y1 - y
            spans = [(0.0, length)]
            for s0, s1, ya, yb in holes:
                if y + h > ya + 0.02 and y < yb - 0.02:
                    spans = [p for lo, hi in spans for p in ((lo, min(hi, s0)), (max(lo, s1), hi)) if p[1] - p[0] > 0.05]
            for lo, hi in spans:
                s = lo
                while s < hi - 0.01:
                    w = rng.uniform(0.42, 0.98)
                    if hi - (s + w) < 0.26:
                        w = hi - s
                    mid, back = s + w * 0.5, 0.13 + rng.uniform(-0.05, 0.03)
                    c = (a[0] + ux * mid - out[0] * back, y + h * 0.5, a[1] + uz * mid - out[1] * back)
                    along = norm((ux + out[0] * rng.uniform(-0.07, 0.07), rng.uniform(-0.05, 0.05), uz + out[1] * rng.uniform(-0.07, 0.07)))
                    m.framed(c, along, (0.0, 1.0, 0.0), (out[0], 0.0, out[1]), (w * 0.5 + 0.045, h * 0.5 + 0.015, 0.15), 0, RUBBLE,
                             skip=((2, 0),), mode="stone", jitter=0.16)
                    s += w
            y += h

    def stone_box(self, m, x0, x1, z0, z1, y0, y1, sides, holes=()):
        """A rubble mass: its core, and stones on each of `sides`; `holes` (side, from, to, y, y) stay bare."""
        m.box((x0 + 0.07, y0, z0 + 0.07), (x1 - 0.07, y1 - 0.02, z1 - 0.07), 1, RUBBLE, skip=((1, 0),), mode="stone")
        for side in sides:
            a, b, out = {"S": ((x0, z0), (x1, z0), (0.0, -1.0)), "N": ((x0, z1), (x1, z1), (0.0, 1.0)),
                         "W": ((x0, z0), (x0, z1), (-1.0, 0.0)), "E": ((x1, z0), (x1, z1), (1.0, 0.0))}[side]
            start = a[0] if side in "SN" else a[1]
            self.rubble(m, a, b, y0, y1, out, [(h[1] - start, h[2] - start, h[3], h[4]) for h in holes if h[0] == side])

    def courses(self, m, along_x, line, a, b, y0, y1, holes=(), thick=0.1, posts=(), mat=WOOD, size=(0.21, 0.29), rough=0.012):
        """A wall of thick planks lying one on another from `a` to `b`, cut at the `posts` they are let into and round the
        `holes` (from, to, y from, y to)."""
        rng = self.rng
        levels = sorted({y0, y1, *(y for h in holes for y in h[2:4] if y0 < y < y1)})
        for lo, hi in zip(levels, levels[1:]):
            n = max(1, int(round((hi - lo) / rng.uniform(*size))))
            for k in range(n):
                ya, yb = lo + (hi - lo) * k / n, lo + (hi - lo) * (k + 1) / n
                spans = [(a, b)]
                for h0, h1, u0, u1 in holes:
                    if yb > u0 + 0.01 and ya < u1 - 0.01:
                        spans = [p for s0, s1 in spans for p in ((s0, min(s1, h0)), (max(s0, h1), s1)) if p[1] - p[0] > 0.02]
                for p in posts:
                    spans = [q for s0, s1 in spans for q in (((s0, p + 0.01), (p - 0.01, s1)) if s0 < p < s1 else ((s0, s1),))]
                for s0, s1 in spans:
                    d = rng.uniform(-rough, rough)
                    box = ((s0, ya - 0.004, line - thick * 0.5 + d), (s1, yb, line + thick * 0.5 + d)) if along_x else \
                          ((line - thick * 0.5 + d, ya - 0.004, s0), (line + thick * 0.5 + d, yb, s1))
                    run = 0 if along_x else 2
                    hidden = ((1, 0),) if yb < 0.7 else ((1, 1),) if ya > 2.25 and not any(abs(yb - h[2]) < 0.01 for h in holes) else ()
                    m.box(*box, grain=run, mat=mat, skip=((run, 0), (run, 1)) + hidden)   # no slit between courses, no face nobody can see

    def gable_courses(self, m, line, mid, y0, under, half, thick=0.1, size=0.27):
        """The gable over a plank wall across x at `line`: courses cut to the roof's slope. `under(z)`: the roof there."""
        reach = lambda y: max((i * 0.01 for i in range(int(half * 100) + 1) if under(mid + i * 0.01) >= y), default=0.0)
        y = y0
        while reach(y + 0.05) > 0.05:
            top = y + size
            r0, r1 = reach(y), reach(top)
            d = self.rng.uniform(-0.01, 0.01)
            if r1 < 0.03:
                top, r1 = under(mid) - 0.004, 0.02
            m.box((line - thick * 0.5 + d, y - 0.004, mid - r0), (line + thick * 0.5 + d, top, mid + r0), 2, WOOD,
                  skew=lambda c: (c[0], c[1], mid + math.copysign(r1 if c[1] > y + 0.05 else r0, c[2] - mid)))
            y = top

    def footing(self, a, b, out, foot, top, thick=0.34, face=True):
        """A rubble footing under a wall on the line a -> b, its outer face looking `out`."""
        m = self.m("Stone")
        c0 = (a[0] - out[0] * 0.06, foot, a[1] - out[1] * 0.06)
        c1 = (b[0] - out[0] * thick, top, b[1] - out[1] * thick)
        m.box(c0, c1, 0, RUBBLE, skip=((1, 0),), mode="stone")
        if face:
            self.rubble(m, a, b, foot, top - 0.01, out)

    def floorboards(self, x0, x1, z0, z1, top=0.0, part="Floor", thick=0.05, along_x=True, under=False):
        m, rng = self.m(part), self.rng
        for r0, r1 in m.rows(*((z0, z1) if along_x else (x0, x1)), 0.175):
            for a, b in m.pieces(*((x0, x1) if along_x else (z0, z1)), 2.6, 4.4):
                y = top + rng.uniform(-0.006, 0.0)
                box = ((a + 0.003, top - thick, r0 + 0.003), (b - 0.003, y, r1 - 0.003)) if along_x else ((r0 + 0.003, top - thick, a + 0.003), (r1 - 0.003, y, b - 0.003))
                m.box(*box, grain=0 if along_x else 2, mat=WOOD, skip=() if under or part == "Deck" else ((1, 0), (0 if along_x else 2, 0), (0 if along_x else 2, 1)))

    def trim(self, along_x, line, a, b, y0, y1, thick=0.17, w=0.09, sill=True):
        """Timbers round an opening."""
        m = self.m("Frame")

        def bar(s0, s1, lo, hi, run):
            m.box(*(((s0, lo, line - thick * 0.5), (s1, hi, line + thick * 0.5)) if along_x else ((line - thick * 0.5, lo, s0), (line + thick * 0.5, hi, s1))),
                  grain=(0 if along_x else 2) if run else 1, mat=FRAME)
        bar(a - w, a, y0, y1, False)
        bar(b, b + w, y0, y1, False)
        bar(a - w - 0.05, b + w + 0.05, y1, y1 + 0.13, True)
        if sill:
            bar(a - w - 0.04, b + w + 0.04, y0 - 0.08, y0, True)

    def shutter(self, x, y0, y1, z, w, side, out=1.0):
        """A plank shutter folded back against a wall across z: it stands beside the window's `x`, on `side`."""
        m = self.m("Props")
        a, b = sorted((x + side * 0.1, x + side * (0.1 + w)))
        for r0, r1 in m.rows(a, b, 0.14):
            m.box((r0 + 0.003, y0, z), (r1 - 0.003, y1, z + out * 0.03), 1, WOOD)
        for y in (y0 + 0.12, y1 - 0.18):
            m.box((a + 0.02, y, z + out * 0.03), (b - 0.02, y + 0.07, z + out * 0.05), 0, FRAME)

    def wall_box(self, name, along_x, line, half, a, b, y0, y1, holes=()):
        self.hung(name, along_x, line - half, line + half, a, b, y0, y1, holes)

    def gable_box(self, name, line, half, mid, reach, y0, under):
        self.gable(name, False, line - half, line + half, mid - reach, mid + reach, y0, under)

    # -- small things ------------------------------------------------------------------------------
    def lamp(self, name, p, out=(0.0, 0.0, 0.0), chain=0.12):
        """An iron lantern hanging under a point `p` (its hook), and where its night light goes."""
        m = self.m("Iron")
        x, y, z = p[0], p[1] - chain, p[2]
        m.log((x, y - 0.02, z), (x, p[1], z), 0.007, IRON, sides=4, rings=2, wobble=0.0)
        m.log((x, y - 0.09, z), (x, y - 0.02, z), 0.03, IRON, sides=6, rings=2, wobble=0.0)
        m.log((x, y - 0.115, z), (x, y - 0.085, z), 0.085, IRON, sides=6, rings=2, wobble=0.0)
        m.log((x, y - 0.35, z), (x, y - 0.325, z), 0.08, IRON, sides=6, rings=2, wobble=0.0)
        for k in range(6):
            t = math.pi * k / 3.0
            q = (x + 0.066 * math.cos(t), z + 0.066 * math.sin(t))
            m.box((q[0] - 0.006, y - 0.33, q[1] - 0.006), (q[0] + 0.006, y - 0.1, q[1] + 0.006), 1, IRON, mode="iron", skip=((1, 0), (1, 1)))
        self.m("Cloth").log((x, y - 0.325, z), (x, y - 0.23, z), 0.024, LINEN, sides=6, rings=2, wobble=0.0)
        self._p["lamps"].append({"name": name, "position": [round(c, 3) for c in (x, y - 0.21, z)], "out": list(out)})

    def bracket(self, name, x, y, z, ox, oz, reach=0.34):
        """A lantern on an iron arm out of a post or a wall at (x, y, z)."""
        m = self.m("Iron")
        m.beam((x, y, z), (x + ox * reach, y, z + oz * reach), 0.02, 0.03, IRON)
        m.beam((x, y - 0.2, z), (x + ox * reach * 0.7, y, z + oz * reach * 0.7), 0.016, 0.02, IRON)
        self.lamp(name, (x + ox * reach * 0.92, y - 0.01, z + oz * reach * 0.92), (ox, 0.0, oz), 0.07)

    def seat(self, name, x, z, y, half, along_x=True, h=0.45, w=0.15, m=None, block=0.05):
        """A plain plank bench."""
        m = self.m("Props") if m is None else m
        run = 0 if along_x else 2
        P = (lambda s, c, d: (x + s, y + c, z + d)) if along_x else (lambda s, c, d: (x + d, y + c, z + s))
        m.box(P(-half, h - 0.06, -w), P(half, h, w), run, WOOD)
        for s in (-half + 0.2, half - 0.2):
            m.box(P(s - 0.04, -0.12, -w + 0.02), P(s + 0.04, h - 0.06, w - 0.02), 1, FRAME)
        lo, hi = P(-half, 0.0, -w), P(half, h, w)
        self.solid(name, lo, hi, block=block)

    def desk(self, part, name, x, z, hx, hz, top=0.76, y=0.0):
        """A plank table on four legs, long along x or z."""
        m = self.m(part)
        run = 0 if hx >= hz else 2
        for r0, r1 in m.rows(*((z - hz, z + hz) if run == 0 else (x - hx, x + hx)), 0.17):
            m.box(*(((x - hx, y + top - 0.05, r0 + 0.002), (x + hx, y + top, r1 - 0.002)) if run == 0 else ((r0 + 0.002, y + top - 0.05, z - hz), (r1 - 0.002, y + top, z + hz))),
                  grain=run, mat=WOOD)
        for sx in (-1, 1):
            for sz in (-1, 1):
                a, b = x + sx * (hx - 0.1), z + sz * (hz - 0.08)
                m.box((a - 0.04, y, b - 0.04), (a + 0.04, y + top - 0.05, b + 0.04), 1, FRAME)
        self.solid(name, (x - hx, y, z - hz), (x + hx, y + top, z + hz), block=0.05)

    def chest(self, part, name, x, y, z, hx, hz, h=0.5):
        """An iron-bound chest."""
        m, iron = self.m(part), self.m("Iron")
        m.box((x - hx, y, z - hz), (x + hx, y + h * 0.7, z + hz), 0, WOOD, skip=((1, 0),))
        m.box((x - hx - 0.015, y + h * 0.7, z - hz - 0.015), (x + hx + 0.015, y + h, z + hz + 0.015), 0, FRAME)
        for s in (-0.6, 0.6):
            iron.box((x + hx * s - 0.025, y, z - hz - 0.02), (x + hx * s + 0.025, y + h + 0.006, z + hz + 0.02), 1, IRON, mode="iron", skip=((1, 0),))
        self.solid(name, (x - hx, y, z - hz), (x + hx, y + h, z + hz), block=0.05)

    def mug(self, m, x, y, z, r=0.04, h=0.11, mat=WOOD):
        m.log((x, y, z), (x, y + h, z), r, mat, sides=6, rings=2, wobble=0.0)

    def blades(self, x, y, z, rx, rz, count, length=(0.16, 0.34)):
        """Loose straw: thin strips lying flat, seen from above only."""
        m, rng = self.m("Straw"), self.rng
        for _ in range(count):
            a, r, t = rng.uniform(0, 2 * math.pi), math.sqrt(rng.random()), rng.uniform(0, math.pi)
            cx, cz = x + rx * r * math.cos(a), z + rz * r * math.sin(a)
            ln, w = rng.uniform(*length) * 0.5, rng.uniform(0.012, 0.024)
            u, v = (math.cos(t), math.sin(t)), (-math.sin(t), math.cos(t))
            h = y + rng.uniform(0.006, 0.03)
            pts = [(cx + u[0] * i * ln + v[0] * j * w, h + (0.012 if i > 0 else 0.0), cz + u[1] * i * ln + v[1] * j * w) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            base = len(m.verts)
            m.verts.extend(to_blender(p) for p in pts)
            quad = [base, base + 1, base + 2, base + 3]
            p0, p1, p2 = (m.verts[i] for i in quad[:3])
            if (p1[0] - p0[0]) * (p2[1] - p0[1]) - (p1[1] - p0[1]) * (p2[0] - p0[0]) < 0.0:
                quad.reverse()
            m.faces.append(quad)
            su, sv = rng.random(), rng.uniform(0.4, 0.62)                      # the upper part of the hay texture: the rest is empty
            m.uvs.append([(su + j * w / 0.6, sv + (i + 1) * ln / 0.6) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
            m.mats.append(STRAW)
            m.smooth.append(False)

    def shirt(self, x, y, z, scale=1.0):
        """A linen shirt hanging by its neck under a peg, against a wall behind it (-z)."""
        m, rng = self.m("Cloth"), self.rng
        grid = []
        for t, w in ((0.0, 0.1), (0.1, 0.22), (0.5, 0.19), (1.0, 0.23)):
            grid.append([(x + s * w * scale, y - t * 0.68 * scale, z + 0.05 * (1 - abs(s)) + rng.uniform(-0.012, 0.012)) for s in (-1.0, 0.0, 1.0)])
        m.sheet(grid, LINEN)
        for s in (-1, 1):
            m.sheet([[(x + s * 0.2 * scale, y - 0.05, z + 0.012), (x + s * 0.21 * scale, y - 0.2, z + 0.022)],
                     [(x + s * 0.34 * scale, y - 0.4 * scale, z + 0.012), (x + s * 0.24 * scale, y - 0.44 * scale, z + 0.03)]], LINEN)

    def spear(self, a, b):
        """A spear from its butt `a` to its point `b`."""
        self.m("Props").log(a, b, 0.019, WOOD, sides=5, rings=2, wobble=0.0)
        d = norm([b[i] - a[i] for i in range(3)])
        c = [b[i] + d[i] * 0.09 for i in range(3)]
        side = norm((d[1], -d[0], 0.0)) if abs(d[0]) + abs(d[1]) > 1e-4 else (1.0, 0.0, 0.0)
        self.m("Iron").framed(c, d, side, norm([d[1] * side[2] - d[2] * side[1], d[2] * side[0] - d[0] * side[2], d[0] * side[1] - d[1] * side[0]]),
                              (0.13, 0.032, 0.008), 0, IRON, mode="iron", ends=[0.0] * 8)

    def shield(self, x, y, z, normal, r=0.38):
        """A round plank shield, its face looking along `normal`: planks, an iron rim and a boss."""
        m, iron = self.m("Props"), self.m("Iron")
        n = norm(normal)
        end = [(x, y, z)[i] + n[i] * 0.03 for i in range(3)]
        m.log((x, y, z), end, r, WOOD, sides=14, rings=2, wobble=0.0, smooth=False)
        iron.log([(x, y, z)[i] + n[i] * 0.004 for i in range(3)], [(x, y, z)[i] + n[i] * 0.026 for i in range(3)], r + 0.012, IRON, sides=14, rings=2, wobble=0.0)
        iron.log(end, [end[i] + n[i] * 0.05 for i in range(3)], 0.075, IRON, sides=8, rings=2, wobble=0.0)

    def fireplace(self, name, x, z, out, w, depth, stack, light=None, fire=False):
        """A rubble hearth against a wall at (x, z), facing `out`: hearthstone, cheeks, a beam, the breast drawing in to the
        chimney. `stack`: (half width, back, front, top), back and front along `out` from the wall."""
        stone, frame, coal = self.m("Stone"), self.m("Frame"), self.m("Coal")
        ax = (-out[1], out[0]) if out[0] else (1.0, 0.0)
        pt = lambda s, d: (x + ax[0] * s + out[0] * d, z + ax[1] * s + out[1] * d)

        def box(m, s0, s1, d0, d1, y0, y1, mat=RUBBLE, mode="stone", grain=1):
            a, b = pt(s0, d0), pt(s1, d1)
            m.box((a[0], y0, a[1]), (b[0], y1, b[1]), grain, mat, mode=mode)

        def solid(tag, s0, s1, d0, d1, y0, y1, block=None):
            a, b = pt(s0, d0), pt(s1, d1)
            self.solid(name + tag, (a[0], y0, a[1]), (b[0], y1, b[1]), block=block)

        def side(s, d0, d1, y0, y1, way):
            self.rubble(stone, pt(s, d0), pt(s, d1), y0, y1, (ax[0] * way, ax[1] * way))
        half, mouth, beam = w * 0.5, w * 0.5 - 0.34, 1.32
        box(stone, -half - 0.05, half + 0.05, 0.0, depth + 0.3, -0.05, 0.1)
        box(stone, -mouth, mouth, 0.02, 0.12, 0.1, beam + 0.3, TAR, "plank")                     # sooted back
        for s in (-1, 1):
            a, b = sorted((s * half, s * mouth))
            box(stone, a + 0.05, b - 0.05, 0.0, depth - 0.06, 0.1, beam + 0.05)
            self.rubble(stone, pt(a, depth), pt(b, depth), 0.1, beam, out)
            side(s * half, 0.0, depth, 0.1, beam, s)
            side(s * mouth, 0.0, depth, 0.1, beam, -s)
            solid("_Cheek_%s" % ("A" if s < 0 else "B"), a, b, 0.0, depth, 0.0, beam)
        box(frame, -half - 0.06, half + 0.06, depth - 0.3, depth + 0.06, beam, beam + 0.24, TAR, "plank", 0 if ax[0] else 2)
        sw, back, front, top = stack
        y, y0, shoulder = beam + 0.22, beam + 0.22, 2.75
        while y < shoulder - 0.05:
            h = (shoulder - y0) / 4.0
            t = (y - y0) / (shoulder - y0)
            hw, d = half + (sw - half) * t, depth + (max(front, 0.12) - depth) * t
            box(stone, -hw + 0.06, hw - 0.06, min(back, 0.0), d - 0.06, y, y + h)
            self.rubble(stone, pt(-hw, d), pt(hw, d), y, y + h, out)
            for s in (-1, 1):
                side(s * hw, 0.0, d, y, y + h, s)
            y += h
        solid("_Breast", -half, half, 0.0, depth, beam, 2.2)
        self.stack(name, pt, ax, out, sw, back, front, shoulder - 0.02, top)
        solid("", -half, half, 0.0, depth, 0.0, 0.12, block=0.1)
        for k in range(4):                                                                       # what is left of the fire
            t = self.rng.uniform(-0.5, 0.5)
            a, b = pt(-0.26 + k * 0.05, depth * 0.5 - 0.15 + t * 0.2), pt(0.24 - k * 0.04, depth * 0.5 + 0.05 - t * 0.3)
            coal.log((a[0], 0.15 + k * 0.035, a[1]), (b[0], 0.17 + k * 0.04, b[1]), 0.045, TAR, sides=6, rings=2, wobble=0.0)
        c = pt(0.0, depth * 0.5)
        self.lumps(coal, c[0], 0.1, c[1], 0.26, 0.2, 0.06, 10, size=(0.06, 0.13))
        if light:
            q = pt(0.0, depth * 0.62)
            self.light(light, (q[0], 0.5, q[1]))

    def stack(self, name, pt, ax, out, sw, back, front, y0, top, y_back=None):
        """A chimney from y0 to `top`: rubble on four sides, a rim, a dark mouth."""
        stone = self.m("Stone")
        a, b = pt(-sw, back), pt(sw, front)
        x0, x1, z0, z1 = min(a[0], b[0]), max(a[0], b[0]), min(a[1], b[1]), max(a[1], b[1])
        self.stone_box(stone, x0, x1, z0, z1, y0, top, "SNWE")
        for lo, hi in (((x0 - 0.05, z0 - 0.05), (x1 + 0.05, z0 + 0.2)), ((x0 - 0.05, z1 - 0.2), (x1 + 0.05, z1 + 0.05)),
                       ((x0 - 0.05, z0 + 0.18), (x0 + 0.2, z1 - 0.18)), ((x1 - 0.2, z0 + 0.18), (x1 + 0.05, z1 - 0.18))):
            stone.box((lo[0], top - 0.04, lo[1]), (hi[0], top + 0.1, hi[1]), 0, RUBBLE, mode="stone")
        stone.box((x0 + 0.18, top - 0.03, z0 + 0.18), (x1 - 0.18, top, z1 - 0.18), 0, TAR, skip=((1, 0),))
        self.solid(name + "_Chimney", (x0, y0, z0), (x1, top + 0.1, z1))

    def roof(self, name, half_x, peak, tan, length, over, rafters, pale=(), south=None):
        """A shingled roof along x over the piece's middle line; `south`: another length for the +z slope."""
        r0, r1 = -half_x - over, half_x + over
        runs = [r0 + 0.35 + i * (r1 - r0 - 0.7) / (rafters - 1) for i in range(rafters)]
        for side, ln in ((-1, length), (1, south or length)):
            self.slope("x", 0.0, peak, tan, side, r0, r1, ln, rafters=runs, pale=pale if side > 0 else ())
            self.pitched("%s_%s" % (name, "N" if side > 0 else "S"), "x", 0.0, peak, tan, side, r0, r1, ln)
        self.cap("x", 0.0, peak, tan, r0, r1)

    def timbers(self, half_x, half_z, top, posts_front, posts_back, ties, foot=-0.02, size=0.24, plate=0.2):
        """The squared frame of a plank house: posts in both long walls, plates on them, tie beams across."""
        m = self.m("Frame")
        for side, posts in ((1, posts_front), (-1, posts_back)):
            z = side * (half_z - 0.1)
            for x in posts:
                m.box((x - size * 0.5, foot, z - size * 0.5), (x + size * 0.5, top - plate, z + size * 0.5), 1, FRAME)
            m.box((-half_x, top - plate, z - 0.125), (half_x, top, z + 0.125), 0, FRAME)   # its top just under the roof's boards
        for x in ties:
            m.box((x - 0.1, top - 0.22, -half_z + 0.02), (x + 0.1, top - 0.02, half_z - 0.02), 2, FRAME)

    # -- the buildings -----------------------------------------------------------------------------
    def barracks(self):
        rng = self.rng
        self.piece("Barracks", BARRACKS[0], BARRACKS[1], BARRACKS[2], BARRACKS[3])
        walls, frame, stone, props, furn = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props", "Furniture"))
        hx, hz = BAR_HALF
        top, arm = BAR_WALL, ARMOURY[0]
        line, foot = hz - 0.1, -1.0
        holes = [(BAR_DOOR[0], BAR_DOOR[1], 0.0, DOOR_HEAD)] + [(a, b, 1.2, 1.9) for a, b in BAR_WINDOWS]
        # rubble footing, floor, the timber room
        self.footing((-hx - 0.12, hz + 0.1), (arm + 0.05, hz + 0.1), (0.0, 1.0), foot, -0.04)
        self.footing((-hx - 0.12, -hz - 0.1), (arm + 0.05, -hz - 0.1), (0.0, -1.0), foot, -0.04, face=False)
        self.footing((-hx - 0.12, -hz - 0.1), (-hx - 0.12, hz + 0.1), (-1.0, 0.0), foot, -0.04)
        self.floorboards(-hx + 0.02, arm, -hz + 0.02, hz - 0.02)
        self.walk("Floor_Walk", ((-hx + arm) * 0.5, -0.1, 0.0), (arm + hx, 0.2, hz * 2.0))
        front, back = (-7.38, -4.68, -3.3, -1.3, 0.1, 1.9, 3.38), (-7.38, -5.2, -3.0, -0.8, 1.4, 3.38)
        self.courses(walls, True, line, -hx + 0.02, arm + 0.02, -0.04, top + 0.02, holes, posts=front)
        self.courses(walls, True, -line, -hx + 0.02, arm + 0.02, -0.04, top + 0.02, posts=back)
        self.courses(walls, False, -hx + 0.1, -hz + 0.02, hz - 0.02, -0.04, top + 0.02, posts=(0.0,))
        self.timbers(arm, hz, top, front[:-1], back[:-1], ())
        for z in (-line, line):                                           # the plates run on over the west end and the armoury
            frame.box((-hx, top - 0.2, z - 0.125), (-arm + 0.02, top, z + 0.125), 0, FRAME)
            frame.box((arm - 0.02, top - 0.2, z - 0.125), (hx, top, z + 0.125), 0, FRAME)
        frame.box((-hx - 0.02, -0.02, -0.11), (-hx + 0.22, top + 0.1, 0.11), 1, FRAME)
        for x in (-5.5, -2.75, 0.0, 2.6):
            frame.box((x - 0.1, top - 0.22, -hz + 0.02), (x + 0.1, top - 0.02, hz - 0.02), 2, FRAME)
        under = lambda z: BAR_PEAK - abs(z) * BAR_TAN - 0.03
        for x in (-hx + 0.1, arm + 0.15, hx - 0.12):                      # the middle one shuts the armoury off over the hearth wall
            self.gable_courses(walls, x, 0.0, top + 0.02, under, hz)
        self.trim(True, line, BAR_DOOR[0], BAR_DOOR[1], -0.02, DOOR_HEAD, sill=False)
        for a, b in BAR_WINDOWS:
            self.trim(True, line, a, b, 1.2, 1.9)
            self.shutter(b, 1.18, 1.92, hz + 0.03, 0.72, 1.0)
        self.leaf("Leaf_Door", (BAR_DOOR[0] - 0.03, 0.02, hz + 0.09), 180.0 + 14.0, 1.3, DOOR_HEAD - 0.05)
        self.wall_box("Wall_Front", True, line, 0.11, -hx, arm, -0.3, top + 0.05, holes)
        self.wall_box("Wall_Back", True, -line, 0.11, -hx, arm, -0.3, top + 0.05)
        self.wall_box("Wall_West", False, -hx + 0.11, 0.11, -hz, hz, -0.3, top)
        for tag, x in (("W", -hx + 0.11), ("M", arm + 0.15), ("E", hx - 0.12)):
            self.gable_box("Gable" + tag, x, 0.09, 0.0, hz, top, under)
        # the armoury: rubble all round, one door of its own on the yard
        a0, a1 = ARMOURY[1:]
        t = 0.4
        self.stone_box(stone, arm, arm + 0.3, -hz + 0.1, hz - 0.1, -0.1, top + 0.02, "W", holes=(("W", -0.75, 1.15, -0.1, 1.6),))
        for x0, x1, y0, y1 in ((arm + 0.02, a0, foot, top), (a1, hx + 0.06, foot, top), (a0, a1, DOOR_HEAD, top)):
            stone.box((x0, y0, hz - t), (x1, y1, hz - 0.01), 0, RUBBLE, mode="stone")
            self.rubble(stone, (x0, hz + 0.06), (x1, hz + 0.06), y0, y1, (0.0, 1.0))
        stone.box((a0, foot, hz - t), (a1, -0.03, hz + 0.04), 0, RUBBLE, mode="stone")
        stone.box((hx - t, foot, -hz), (hx - 0.01, top, hz - 0.02), 2, RUBBLE, mode="stone")
        self.rubble(stone, (hx + 0.06, -hz - 0.06), (hx + 0.06, hz + 0.06), foot, top, (1.0, 0.0))
        stone.box((arm + 0.02, foot, -hz - 0.04), (hx, top, -hz + t), 0, RUBBLE, mode="stone")     # its back, against the palisade
        self.trim(True, hz - 0.17, a0, a1, -0.02, DOOR_HEAD, thick=0.44, w=0.11, sill=False)
        self.leaf("Leaf_Armoury", (a1 + 0.05, 0.02, hz + 0.1), 180.0 - 166.0, 1.05, DOOR_HEAD - 0.05)
        self.floorboards(arm + 0.3, hx - t, -hz + t, hz - 0.05)
        self.walk("Armoury_Walk", ((arm + 0.3 + hx - t) * 0.5, -0.1, 0.18), (hx - t - arm - 0.3, 0.2, hz * 2.0 - 0.36))
        self.wall_box("Wall_Hearth", False, arm + 0.15, 0.15, -hz, hz, -0.3, top)
        self.wall_box("Armoury_Front", True, hz - 0.17, 0.23, arm, hx, -0.3, top, ((a0, a1, -0.3, DOOR_HEAD),))
        self.solid("Armoury_Sill", (a0, -0.3, hz - t), (a1, -0.01, hz + 0.05))
        self.solid("Armoury_Back", (arm, -0.3, -hz - 0.05), (hx, top, -hz + t))
        self.solid("Armoury_End", (hx - t, -0.3, -hz), (hx + 0.06, top, hz))
        rack = -hz + t + 0.05
        for y in (0.55, 1.5):
            furn.box((arm + 0.5, y, rack), (hx - t - 0.2, y + 0.09, rack + 0.1), 0, FRAME)
        for k in range(9):
            x = arm + 0.65 + k * 0.33
            self.spear((x, 0.02, rack + 0.3), (x + rng.uniform(-0.03, 0.03), 2.05, rack + 0.08))
        for k in range(3):
            self.shield(hx - t - 0.04, 1.35, -0.9 + k * 0.85, (-1.0, 0.0, 0.0), 0.36)
        self.chest("Furniture", "ArmsChest", hx - t - 0.42, 0.0, 1.35, 0.32, 0.55, 0.52)
        self.solid("SpearRack", (arm + 0.45, 0.0, -hz + t), (hx - t - 0.15, 2.0, rack + 0.35), block=0.05)
        # hearth, table, what hangs on the walls
        self.fireplace("Hearth", arm, 0.2, (-1.0, 0.0), 1.9, 0.8, (0.45, -0.28, 0.5, 6.05), light="HearthFire")
        self.desk("Furniture", "Table", 0.45, 1.2, 0.95, 0.4)
        self.seat("TableBench", 0.45, 0.6, 0.0, 0.85, m=furn)
        self.jar(furn, 1.22, 0.76, 1.44, 0.075, 0.22)                      # the trade goods stand between these (anchors)
        self.mug(furn, -0.38, 0.76, 1.0)
        self.mug(furn, 0.16, 0.76, 1.45, 0.085, 0.045)
        for i in range(6):
            x = BED_X + i * BED_STEP + 0.72
            props.box((x - 0.36, 1.66, -hz + 0.15), (x + 0.36, 1.74, -hz + 0.18), 0, FRAME)
            for s in (-0.22, 0.02, 0.26):
                props.box((x + s - 0.012, 1.68, -hz + 0.18), (x + s + 0.012, 1.71, -hz + 0.26), 2, WOOD)
            self.shirt(x - 0.1 + rng.uniform(-0.1, 0.12), 1.66, -hz + 0.2, rng.uniform(0.92, 1.05))
            self.blades(BED_X + i * BED_STEP + 0.05, 0.0, -0.55, 0.62, 0.42, 16)
        rail = hz - 0.2
        for y in (0.6, 1.55):
            props.box((-4.35, y, rail - 0.06), (-3.1, y + 0.08, rail), 0, FRAME)
        for k in range(4):
            x = -4.2 + k * 0.3
            self.spear((x, 0.02, rail - 0.3), (x + 0.02, 1.95, rail - 0.09))
        self.solid("SpearRail", (-4.4, 0.0, rail - 0.34), (-3.05, 1.9, rail + 0.02), block=0.05)
        self.shield(-1.75, 1.6, hz - 0.17, (0.0, 0.0, -1.0), 0.37)
        self.lamp("BarracksLantern", (0.0, top - 0.22, 0.35), chain=0.14)
        # the step at each door
        # the armoury's step is short of the user's table, and lower: the ground there lies 0.5 under the floor
        for name, x0, x1, y, deep in (("Step_Door", BAR_DOOR[0] - 0.1, BAR_DOOR[1] + 0.1, -0.12, 0.62), ("Step_Armoury", a0 - 0.05, a1 + 0.05, -0.28, 0.5)):
            stone.box((x0, foot, hz + 0.02), (x1, y, hz + deep), 0, RUBBLE, mode="stone")
            self.solid(name, (x0, foot, hz + 0.02), (x1, y, hz + deep))
        self.roof("Roof", hx, BAR_PEAK, BAR_TAN, hz + BAR_OVER, 0.45, 12, pale=((3, -3.2, 2, 1.7), (6, 1.0, 1, 1.0)))
        for i in range(6):
            self.anchor("bed%d" % i, BED_X + i * BED_STEP, 0.0, BED_Z, 90.0)
        self.anchor("gateGuardChest", -4.7, 0.0, -0.05, 90.0)                # each at the foot of its owner's bed
        self.anchor("footlocker", -1.5, 0.0, -0.18, 180.0)
        for name, x, y, z, yaw in (("jug", 0.369, 0.89, 0.972, -17.2), ("goblet", -0.15, 0.85, 1.335, 12.8),
                                   ("tallowCandle", 0.63, 0.85, 1.42, -17.2), ("tinMug", 1.02, 0.83, 1.02, -177.2)):
            self.anchor(name, x, y, z, yaw)                                 # their pivots over the table's top, 0.76
        self.anchor("barrel", BARREL[0], BARREL[1])
        self.anchor("crate", CRATE[0], CRATE[1])
        self.anchor("roomBarracks", -hx + 0.25, arm - 0.05, -0.3, top, -hz + 0.25, hz - 0.25)
        self.anchor("roomArmoury", arm + 0.35, hx - t - 0.05, -0.3, top, -hz + t + 0.05, hz - 0.45)
        self.anchor("doorBarracks", BAR_DOOR[0], BAR_DOOR[1], 0.0, DOOR_HEAD, hz - 0.21, hz + 0.01)
        self.anchor("doorArmoury", a0, a1, 0.0, DOOR_HEAD, hz - t, hz + 0.06)
        self.end()

    def staff_house(self):
        rng = self.rng
        self.piece("StaffHouse", STAFF[0], STAFF[1], STAFF[2], STAFF[3])
        walls, frame, stone, floor, props, furn = (self.m(n) for n in ("Walls", "Frame", "Stone", "Floor", "Props", "Furniture"))
        hx, hz = STAFF_HALF
        top, line, foot = STAFF_WALL, hz - 0.1, -1.0
        front = [(STAFF_DOOR[0], STAFF_DOOR[1], 0.0, DOOR_HEAD)] + [(a, b, 1.1, 1.9) for a, b in STAFF_WINDOWS]
        self.footing((-hx - 0.12, -hz - 0.1), (hx + 0.12, -hz - 0.1), (0.0, -1.0), foot, -0.04)
        self.footing((-hx - 0.12, -hz - 0.1), (-hx - 0.12, hz + 0.1), (-1.0, 0.0), foot, -0.04)
        self.footing((hx + 0.12, -hz - 0.1), (hx + 0.12, hz + 0.1), (1.0, 0.0), foot, -0.04)
        self.floorboards(-hx + 0.02, hx - 0.02, -hz + 0.02, hz - 0.02)
        self.walk("Floor_Walk", (0.0, -0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        fp = (-5.88, -2.9, -1.2, 0.2, 2.2, 5.88)
        bp = (-5.88, -2.9, -0.8, 1.2, 2.2, 5.88)
        self.courses(walls, True, line, -hx + 0.02, hx - 0.02, -0.04, top + 0.02, front, posts=fp)
        self.courses(walls, True, -line, -hx + 0.02, hx - 0.02, -0.04, top + 0.02, posts=bp)
        self.courses(walls, False, -hx + 0.1, -hz + 0.02, hz - 0.02, -0.04, top + 0.02, (HATCH,), posts=(0.9,))
        self.courses(walls, False, hx - 0.1, -hz + 0.02, hz - 0.02, -0.04, top + 0.02, posts=(0.0,))
        self.timbers(hx, hz, top, fp, bp, (-0.9, 1.2))
        under = lambda z: STAFF_PEAK - abs(z) * STAFF_TAN - 0.03
        for x in (-hx + 0.1, hx - 0.1):
            self.gable_courses(walls, x, 0.0, top + 0.02, under, hz)
        # partitions, each with a doorway by the front wall
        head = DOOR_HEAD
        for tag, x in (("Office", OFFICE), ("Ledger", LEDGER)):
            hole = (PART_DOOR[0], PART_DOOR[1], 0.0, head)
            self.planks(walls, False, x, -hz + 0.2, hz - 0.2, 0.0, under, holes=(hole,), thick=0.05)
            self.trim(False, x, PART_DOOR[0], PART_DOOR[1], 0.0, head, thick=0.13, sill=False)
            self.wall_box("Part_" + tag, False, x, 0.05, -hz, hz, 0.0, top + 0.1, (hole,))
        self.leaf("Leaf_Office", (OFFICE - 0.06, 0.02, PART_DOOR[0] - 0.02), 90.0, 1.06, head - 0.05)
        self.leaf("Leaf_Ledger", (LEDGER + 0.16, 0.02, PART_DOOR[0] - 0.02), 90.0, 1.06, head - 0.05)
        self.trim(True, line, STAFF_DOOR[0], STAFF_DOOR[1], -0.02, DOOR_HEAD, sill=False)
        self.leaf("Leaf_Door", (STAFF_DOOR[0] - 0.05, 0.02, hz + 0.1), 180.0, 1.2, DOOR_HEAD - 0.05)
        for k, (a, b) in enumerate(STAFF_WINDOWS):
            self.trim(True, line, a, b, 1.1, 1.9)
            self.shutter(b if k else a, 1.08, 1.92, hz + 0.03, 0.42 if k == 0 else 0.7, 1.0 if k else -1.0)
        self.wall_box("Wall_Front", True, line, 0.11, -hx, hx, -0.3, top + 0.05, front)
        self.wall_box("Wall_Back", True, -line, 0.11, -hx, hx, -0.3, top + 0.05)
        self.wall_box("Wall_East", False, -hx + 0.11, 0.11, -hz, hz, -0.3, top, (HATCH,))
        self.wall_box("Wall_West", False, hx - 0.11, 0.11, -hz, hz, -0.3, top)
        for tag, x in (("E", -hx + 0.11), ("W", hx - 0.11)):
            self.gable_box("Gable" + tag, x, 0.09, 0.0, hz, top, under)
        # the pay hatch: frame, counter board on two brackets, the shutter propped up over it
        z0, z1, y0, y1 = HATCH
        self.trim(False, -hx + 0.1, z0, z1, y0, y1)
        for a, b in ((-hx - 0.42, -hx - 0.2), (-hx - 0.195, -hx + 0.24)):
            props.box((a, y0 - 0.02, z0 - 0.12), (b, y0 + 0.03, z1 + 0.12), 2, WOOD)
        for z in (z0 + 0.1, z1 - 0.1):
            props.beam((-hx + 0.02, y0 - 0.42, z), (-hx - 0.34, y0 - 0.03, z), 0.06, 0.07, FRAME)
        f = Frame((-hx - 0.06, y1 + 0.1, 0.0), roll=-20.0)
        for a, b in ((-0.95, -0.645), (-0.64, -0.325), (-0.32, 0.0)):
            f.box(props, (a, -0.02, z0 - 0.04), (b, 0.015, z1 + 0.04), 2, WOOD)
        for z in (z0 + 0.2, z1 - 0.2):
            f.box(props, (-0.93, -0.05, z - 0.05), (-0.03, -0.02, z + 0.05), 0, FRAME)
        props.beam((-hx - 0.05, y0 + 0.06, z1 + 0.04), (-hx - 0.72, y1 + 0.3, z1 + 0.04), 0.03, 0.04, FRAME)
        self.solid("PayCounter", (-hx - 0.42, y0 - 0.05, z0 - 0.12), (-hx, y0 + 0.03, z1 + 0.12), block=0.05)
        # porch: rubble under its edge, deck, six posts with braces, plate, rails, two steps
        ze, zp = PORCH
        self.footing((-hx - 0.12, ze), (hx + 0.12, ze), (0.0, 1.0), foot, -0.09)
        self.footing((-hx - 0.12, hz + 0.1), (-hx - 0.12, ze), (-1.0, 0.0), foot, -0.09)
        self.footing((hx + 0.12, hz + 0.1), (hx + 0.12, ze), (1.0, 0.0), foot, -0.09)
        self.floorboards(-hx - 0.1, hx + 0.1, hz - 0.02, ze + 0.06, top=0.0, part="Deck", thick=0.07, along_x=False)
        self.walk("Porch_Walk", (0.0, -0.1, (hz + ze) * 0.5), (hx * 2.0 + 0.2, 0.2, ze - hz + 0.1))
        self.solid("PorchFill", (-hx - 0.1, foot, hz), (hx + 0.1, -0.2, ze - 0.05))
        roof_y = lambda z: 2.8 - (z - 2.7) * 0.16
        plate = roof_y(zp) - 0.14
        for k, x in enumerate(PORCH_POSTS):
            frame.box((x - 0.1, -0.02, zp - 0.1), (x + 0.1, plate, zp + 0.1), 1, FRAME)
            self.solid("PorchPost_%d" % k, (x - 0.1, 0.0, zp - 0.1), (x + 0.1, plate, zp + 0.1), block=0.05)
            for s in (-1, 1):
                if -hx < x + s * 0.6 < hx:
                    frame.beam((x + s * 0.06, plate - 0.55, zp), (x + s * 0.55, plate - 0.02, zp), 0.09, 0.09, FRAME)
        frame.box((-hx - 0.1, plate, zp - 0.1), (hx + 0.1, plate + 0.17, zp + 0.1), 0, FRAME)
        for a, b in ((-5.7, -3.1), (-0.1, 1.7), (1.9, 3.7), (3.9, 5.7)):
            props.log((a - 0.05, 0.95, zp), (b + 0.05, 0.97, zp), 0.045, FRAME, sides=7, rings=3, wobble=0.006)
            self.solid("PorchRail_%d" % int(a * 10), (a, 0.0, zp - 0.05), (b, 1.02, zp + 0.05), block=0.05)
        for name, x in (("E", -5.8), ("W", 5.8)):              # the ends too: the drop there is 0.47, and nobody should step up it
            props.log((x, 0.95, hz - 0.05), (x, 0.97, zp + 0.05), 0.045, FRAME, sides=7, rings=3, wobble=0.006)
            self.solid("PorchRail_" + name, (x - 0.05, 0.0, hz), (x + 0.05, 1.02, zp), block=0.05)
        for k, (y, z0_, z1_) in enumerate(((-0.17, ze + 0.0, ze + 0.42), (-0.34, ze + 0.36, ze + 0.8))):
            for a, b in ((z0_, (z0_ + z1_) * 0.5 - 0.003), ((z0_ + z1_) * 0.5 + 0.003, z1_)):
                self.m("Deck").box((STEPS_X - 1.3, y - 0.06, a), (STEPS_X + 1.3, y, b), 0, WOOD)
            for x in (STEPS_X - 1.1, STEPS_X + 1.1):
                frame.box((x - 0.06, foot, z0_ + 0.05), (x + 0.06, y - 0.06, z1_ - 0.04), 1, FRAME)
            self.solid("PorchStep_%d" % k, (STEPS_X - 1.3, foot, z0_), (STEPS_X + 1.3, y, z1_))
        runs = [-6.0 + i * 1.2 for i in range(11)]
        self.slope("x", 2.7, 2.8, 0.16, 1, -hx - 0.4, hx + 0.4, 2.55, rafters=runs)
        self.pitched("Roof_Porch", "x", 2.7, 2.8, 0.16, 1, -hx - 0.4, hx + 0.4, 2.55)
        self.seat("PorchBench", 2.4, hz + 0.32, 0.0, 0.95)
        self.barrel(props, 5.35, hz + 0.45, y=0.0, name="PorchCask")
        self.bracket("PorchLantern", -1.05, 2.12, hz + 0.02, 0.0, 1.0)
        # the hall: a hearth on the back wall, the long table; the pay office; the ledger room
        self.fireplace("Hearth", 0.2, -hz + 0.2, (0.0, 1.0), 1.7, 0.62, (0.5, -0.95, -0.2, 7.3))
        self.stone_box(stone, -0.45, 0.85, -hz - 0.75, -hz - 0.02, foot, STAFF_WALL + 0.1, "SWE")
        self.solid("ChimneyFoot", (-0.45, foot, -hz - 0.75), (0.85, STAFF_WALL + 0.1, -hz))
        self.desk("Furniture", "HallTable", -0.1, 0.0, 1.1, 0.4)
        self.seat("HallBench_S", -0.1, -0.68, 0.0, 1.0, m=furn)
        self.seat("HallBench_N", 0.35, 0.68, 0.0, 0.8, m=furn)
        self.jar(furn, 0.55, 0.76, 0.1, 0.09, 0.26)
        self.mug(furn, -0.4, 0.76, 0.18)
        self.mug(furn, 0.15, 0.76, -0.2)
        self.mug(furn, -0.75, 0.76, -0.1, 0.11, 0.05)
        self.desk("Furniture", "PayDesk", -hx + 0.62, -0.6, 0.36, 0.8, 0.78)
        self.box_book(furn, -hx + 0.62, 0.78, -0.75, 0.0)
        self.mug(furn, -hx + 0.55, 0.78, -0.15, 0.03, 0.08, TAR)
        self.stool("PayStool", -4.7, -0.6)
        self.chest("Furniture", "Strongbox", -3.5, 0.0, -hz + 0.62, 0.42, 0.28, 0.55)
        self.shelves("Shelf_Ledgers", 3.2, 5.0, -hz + 0.22, True)
        self.desk("Furniture", "LedgerDesk", hx - 0.62, 0.6, 0.36, 0.7, 0.78)
        self.box_book(furn, hx - 0.62, 0.78, 0.55, 90.0)
        self.stool("LedgerStool", hx - 1.35, 0.6)
        self.chest("Furniture", "LedgerChest", hx - 0.5, 0.0, -1.5, 0.28, 0.44, 0.52)
        self.roof("Roof", hx, STAFF_PEAK, STAFF_TAN, hz + 0.42, 0.45, 11, south=hz + 0.2)
        self.anchor("roomStaff", -hx + 0.25, LEDGER - 0.1, -0.3, top, -hz + 0.25, hz - 0.25)
        self.anchor("roomLedger", LEDGER + 0.1, hx - 0.25, -0.3, top, -hz + 0.25, hz - 0.25)
        self.anchor("porch", -hx - 0.1, hx + 0.1, -0.3, top, hz + 0.05, ze + 0.05)
        self.anchor("doorStaff", STAFF_DOOR[0], STAFF_DOOR[1], 0.0, DOOR_HEAD, hz - 0.21, hz + 0.01)
        self.anchor("doorLedger", LEDGER - 0.05, LEDGER + 0.05, 0.0, head, PART_DOOR[0], PART_DOOR[1])
        self.anchor("hatch", -hx - 0.1, -hx + 0.21, y0, y1, z0, z1)
        self.anchor("porchSteps", STEPS_X, -0.5, ze + 1.3, 180.0)
        self.end()

    def stool(self, name, x, z, y=0.0):
        self.m("Furniture").log((x, y, z), (x, y + 0.44, z), 0.17, FRAME, sides=9, rings=2, wobble=0.0)
        self.solid(name, (x - 0.15, y, z - 0.15), (x + 0.15, y + 0.44, z + 0.15), block=0.05)

    def box_book(self, m, x, y, z, yaw):
        """An open ledger: two pale leaves on a dark cover."""
        f = Frame((x, y, z), yaw)
        f.box(m, (-0.17, 0.0, -0.24), (0.17, 0.012, 0.24), 0, TAR)
        for s in (-1, 1):
            f.box(m, (-0.155, 0.012, s * 0.005 if s > 0 else -0.225), (0.155, 0.035, 0.225 if s > 0 else -0.005), 0, LINEN, mode="stone")

    def shelves(self, name, a, b, line, books):
        """Shelves of bound ledgers and boxes against the back wall, from a to b along x."""
        m, rng = self.m("Furniture"), self.rng
        for y in (0.12, 0.62, 1.12, 1.62):
            m.box((a, y, line - 0.02), (b, y + 0.035, line + 0.32), 0, WOOD)
            x = a + 0.08
            while x < b - 0.2:
                if rng.random() < 0.3:
                    x += rng.uniform(0.1, 0.3)
                    continue
                n = rng.uniform(0.12, 0.3)
                m.box((x, y + 0.035, line + 0.02), (x + n, y + rng.uniform(0.24, 0.36), line + 0.27), 1, rng.choice((TAR, CLOTH, FRAME)), mode="stone")
                x += n + 0.02
        for x in (a, b):
            m.box((x - 0.025, 0.0, line - 0.02), (x + 0.025, 2.0, line + 0.33), 1, FRAME)
        self.solid(name, (a - 0.03, 0.0, line - 0.02), (b + 0.03, 2.0, line + 0.33), block=0.05)

    def short_measure(self):
        rng = self.rng
        self.piece("ShortMeasure", ALE[0], ALE[1], ALE[2], ALE[3])
        walls, frame, stone, props, furn = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props", "Furniture"))
        hx, hz = ALE_HALF
        top, foot = ALE_WALL, -0.95
        road, yard = (ALE_ROAD_DOOR[0], ALE_ROAD_DOOR[1], 0.0, DOOR_HEAD), (ALE_YARD_DOOR[0], ALE_YARD_DOOR[1], 0.0, DOOR_HEAD)
        window, yard_window = (-1.95, -1.1, 1.1, 1.85), (1.6, 2.6, 1.1, 1.85)
        for a, b, out, face in (((-hx - 0.1, hz + 0.1), (hx + 0.1, hz + 0.1), (0.0, 1.0), True), ((-hx - 0.1, -hz - 0.1), (-hx - 0.1, hz + 0.1), (-1.0, 0.0), True),
                                ((-hx - 0.1, -hz - 0.1), (hx + 0.1, -hz - 0.1), (0.0, -1.0), True), ((hx + 0.1, -hz - 0.1), (hx + 0.1, hz + 0.1), (1.0, 0.0), False)):
            self.footing(a, b, out, foot, -0.04, face=face)
        self.floorboards(-hx + 0.02, hx - 0.02, -hz + 0.02, hz - 0.02)
        self.walk("Floor_Walk", (0.0, -0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        # upright boards on a light frame: the public house, not the guards' work
        lz, lx = hz - 0.05, hx - 0.05
        self.planks(walls, True, lz, -hx, hx, -0.05, top + 0.05, holes=(yard, yard_window))
        self.planks(walls, True, -lz, -hx, hx, -0.05, top + 0.05)
        under = lambda z: ALE_PEAK - abs(z) * ALE_TAN - 0.03
        self.planks(walls, False, -lx, -hz + 0.05, hz - 0.05, -0.05, under, holes=(road, window))
        self.planks(walls, False, lx, -hz + 0.05, hz - 0.05, -0.05, under)
        posts = (-5.33, -2.75, -1.25, 1.45, 2.75, 5.33)
        for side in (-1, 1):
            z = side * (hz - 0.18)
            for x in posts:
                frame.box((x - 0.09, -0.02, z - 0.09), (x + 0.09, top - 0.18, z + 0.09), 1, FRAME)
            frame.box((-hx + 0.05, top - 0.18, z - 0.1), (hx - 0.05, top + 0.02, z + 0.1), 0, FRAME)
        for x in (-2.75, 0.0, 2.75):
            frame.box((x - 0.1, top - 0.2, -hz + 0.1), (x + 0.1, top, hz - 0.1), 2, FRAME)
            frame.box((x - 0.08, top, -0.08), (x + 0.08, ALE_PEAK - 0.18, 0.08), 1, FRAME)
        for x in (-lx + 0.1, lx - 0.1):
            for z in (-1.0, 1.35):
                frame.box((x - 0.08, -0.02, z - 0.08), (x + 0.08, under(z) - 0.03, z + 0.08), 1, FRAME)
            frame.box((x - 0.08, 2.3, -hz + 0.2), (x + 0.08, 2.44, hz - 0.2), 2, FRAME)
        self.trim(False, -lx, road[0], road[1], -0.02, DOOR_HEAD, sill=False)
        self.trim(True, lz, yard[0], yard[1], -0.02, DOOR_HEAD, sill=False)
        self.trim(False, -lx, *window)
        self.trim(True, lz, *yard_window)
        self.shutter(yard_window[1], 1.08, 1.87, hz + 0.0, 0.8, 1.0)
        for s, z in ((-1, window[0]), (1, window[1])):                     # the road window's two shutters
            a, b = sorted((z + s * 0.1, z + s * 0.52))
            for r0, r1 in props.rows(a, b, 0.14):
                props.box((-hx - 0.03, 1.08, r0 + 0.003), (-hx - 0.0, 1.87, r1 - 0.003), 1, WOOD)
            for y in (1.2, 1.68):
                props.box((-hx - 0.05, y, a + 0.02), (-hx - 0.03, y + 0.07, b - 0.02), 2, FRAME)
        self.leaf("Leaf_Road", (-hx + 0.24, 0.02, road[1] + 0.02), 270.0, 1.15, DOOR_HEAD - 0.05)
        self.leaf("Leaf_Yard", (yard[0] - 0.02, 0.02, hz - 0.3), 180.0, 1.15, DOOR_HEAD - 0.05)
        self.wall_box("Wall_Yard", True, lz - 0.02, 0.07, -hx, hx, -0.3, top + 0.05, (yard, yard_window))
        self.wall_box("Wall_North", True, -lz + 0.02, 0.07, -hx, hx, -0.3, top + 0.05)
        self.wall_box("Wall_Road", False, -lx + 0.02, 0.07, -hz, hz, -0.3, top, (road, window))
        self.wall_box("Wall_West", False, lx - 0.02, 0.07, -hz, hz, -0.3, top)
        for tag, x in (("Road", -lx), ("West", lx)):
            self.gable_box("Gable" + tag, x, 0.07, 0.0, hz, top, under)
        # the road front: step, hood on two posts, the blank board, the lantern
        self.porch_step(-hx - 0.52, 0.5, 0.48, 0.95)
        zc = 0.5
        for z in (zc - 0.85, zc + 0.85):
            gx = -hx - 0.95
            frame.box((gx - 0.07, self.gl(gx, z) - 0.3, z - 0.07), (gx + 0.07, 2.36, z + 0.07), 1, FRAME)
            self.solid("HoodPost_%s" % ("S" if z > zc else "N"), (gx - 0.07, foot, z - 0.07), (gx + 0.07, 2.36, z + 0.07), block=0.05)
        frame.box((-hx - 1.03, 2.34, zc - 1.0), (-hx - 0.87, 2.46, zc + 1.0), 2, FRAME)
        self.slope("z", -hx + 0.0, 2.84, 0.36, -1, zc - 1.1, zc + 1.1, 1.25, rafters=(zc - 0.9, zc, zc + 0.9))
        self.pitched("Roof_Hood", "z", -hx, 2.84, 0.36, -1, zc - 1.1, zc + 1.1, 1.25)
        frame.box((-hx - 1.35, 3.1, 2.23), (-hx + 0.1, 3.22, 2.35), 0, FRAME)
        for x in (-hx - 1.2, -hx - 0.6):
            self.m("Rope").log((x, 2.72, 2.29), (x, 3.11, 2.29), 0.012, ROPE, sides=5, rings=2, wobble=0.0)
        for y0, y1 in ((2.2, 2.385), (2.39, 2.56), (2.565, 2.74)):
            props.box((-hx - 1.3, y0, 2.265), (-hx - 0.5, y1, 2.315), 0, WOOD)
        self.bracket("AlehouseLantern", -hx - 0.0, 2.25, 1.65, -1.0, 0.0)
        self.porch_step(-2.0, hz + 0.5, 0.8, 0.42, tag="Yard")
        # the bar in the corner by the road, casks on their stillage behind it
        for y, z0, z1 in ((0.98, -1.62, -1.32), (0.98, -1.315, -1.02)):
            furn.box((-4.3, y, z0), (-1.2, y + 0.06, z1), 0, WOOD)
        self.planks(furn, True, -1.12, -4.2, -1.3, 0.0, 0.98)
        for x in (-4.2, -1.3):
            furn.box((x - 0.05, 0.0, -1.55), (x + 0.05, 0.98, -1.1), 1, FRAME)
        self.solid("Counter", (-4.3, 0.0, -1.62), (-1.2, 1.04, -1.02), block=0.05)
        for z in (-2.9, -2.55):
            furn.box((-4.9, 0.24, z - 0.05), (-1.9, 0.34, z + 0.05), 0, FRAME)
            for x in (-4.6, -2.2):
                furn.box((x - 0.05, 0.0, z - 0.05), (x + 0.05, 0.24, z + 0.05), 1, FRAME)
        for k, x in enumerate((-4.5, -3.75, -3.0, -2.3)):
            for a, b, r in ((-0.38, -0.16, 0.28), (-0.16, 0.16, 0.3), (0.16, 0.38, 0.28)):
                furn.log((x, 0.62, -2.72 + a), (x, 0.62, -2.72 + b), r, FRAME, sides=10, rings=2, wobble=0.0)
            for a in (-0.2, 0.2):
                furn.log((x, 0.62, -2.72 + a - 0.015), (x, 0.62, -2.72 + a + 0.015), 0.296, TAR, sides=10, rings=2, wobble=0.0)
        self.solid("Stillage", (-4.95, 0.0, -hz), (-1.85, 0.95, -2.3), block=0.05)
        furn.box((-4.7, 1.55, -hz + 0.1), (-2.0, 1.585, -hz + 0.36), 0, WOOD)
        for k in range(9):
            self.mug(furn, -4.55 + k * 0.3, 1.585, -hz + 0.24, rng.uniform(0.04, 0.06), rng.uniform(0.1, 0.2), rng.choice((WOOD, TAR)))
        for x in (-3.9, -3.7, -1.7):
            self.mug(furn, x, 1.04, -1.3 + rng.uniform(-0.12, 0.12))
        # two tables, the hearth
        self.desk("Furniture", "Table_0", 0.55, 1.35, 0.95, 0.4)
        self.seat("Bench_0S", 0.55, 0.68, 0.0, 0.85, m=furn)
        self.seat("Bench_0N", 0.55, 2.02, 0.0, 0.85, m=furn)
        self.desk("Furniture", "Table_1", 4.0, 0.9, 0.4, 0.95)
        self.seat("Bench_1W", 4.68, 0.9, 0.0, 0.85, along_x=False, m=furn)
        self.seat("Bench_1E", 3.32, 0.9, 0.0, 0.85, along_x=False, m=furn)
        for x, z in ((0.2, 1.2), (0.9, 1.5), (4.0, 0.5), (3.9, 1.3)):
            self.mug(furn, x, 0.76, z)
        self.jar(furn, 0.55, 0.76, 1.42, 0.085, 0.25)
        self.fireplace("Hearth", 2.6, -hz + 0.15, (0.0, 1.0), 1.7, 0.65, (0.5, -1.0, -0.15, 7.1), light="AlehouseHearth")
        self.stone_box(stone, 1.95, 3.25, -hz - 0.82, -hz - 0.02, foot, top + 0.1, "SWE")
        self.solid("ChimneyFoot", (1.95, foot, -hz - 0.82), (3.25, top + 0.1, -hz))
        self.roof("Roof", hx, ALE_PEAK, ALE_TAN, hz + 0.45, 0.45, 9, pale=((5, 1.2, 1, 0.9),))
        self.anchor("roomAlehouse", -hx + 0.2, hx - 0.2, -0.3, top, -hz + 0.2, hz - 0.2)
        self.anchor("doorRoad", -hx, -hx + 0.1, 0.0, DOOR_HEAD, road[0], road[1])
        self.anchor("doorYard", yard[0], yard[1], 0.0, DOOR_HEAD, hz - 0.1, hz)
        self.anchor("roadSpot", -hx - 1.5, -0.45, 2.7, 270.0)
        self.end()

    def porch_step(self, x, z, half_x, half_z, tag="Road"):
        """A plank step at a door; long along z or x."""
        m, frame = self.m("Deck"), self.m("Frame")
        y = -0.2
        run = 0 if half_x > half_z else 2
        a, b = (z - half_z, z + half_z) if run == 0 else (x - half_x, x + half_x)
        for r0, r1 in m.rows(a, b, 0.18):
            m.box(*(((x - half_x, y - 0.06, r0 + 0.003), (x + half_x, y, r1 - 0.003)) if run == 0 else ((r0 + 0.003, y - 0.06, z - half_z), (r1 - 0.003, y, z + half_z))),
                  grain=run, mat=WOOD)
        for s in (-1, 1):
            c = (x + s * (half_x - 0.15), z) if run == 0 else (x, z + s * (half_z - 0.15))
            w = (0.07, half_z - 0.04) if run == 0 else (half_x - 0.04, 0.07)
            frame.box((c[0] - w[0], -0.95, c[1] - w[1]), (c[0] + w[0], y - 0.06, c[1] + w[1]), 1, FRAME)
        self.solid("Step_" + tag, (x - half_x, -0.95, z - half_z), (x + half_x, y, z + half_z))

    def grain_store(self):
        self.piece("GrainStore", GRAIN[0], GRAIN[1], GRAIN[2], GRAIN[3])
        walls, frame, stone, props = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props"))
        hx, hz = GRAIN_HALF
        top, fl = GRAIN_WALL, GRAIN_FLOOR
        for x in (-2.2, 0.0, 2.2):
            for z in (-1.7, 1.7):
                g = self.gl(x, z)
                stone.log((x, g - 0.35, z), (x, 0.98, z), 0.17, RUBBLE, sides=8, rings=2, wobble=0.0)
                stone.box((x - 0.3, 0.97, z - 0.3), (x + 0.3, 1.07, z + 0.3), 0, RUBBLE, mode="stone")
                self.solid("Stilt_%d_%d" % (x * 10, z), (x - 0.17, g - 0.2, z - 0.17), (x + 0.17, 1.07, z + 0.17))
        for z in (-1.7, 1.7):
            frame.box((-hx - 0.05, 1.06, z - 0.1), (hx + 0.05, 1.24, z + 0.1), 0, FRAME)
        self.floorboards(-hx, hx, -hz, hz, fl, part="Props", thick=0.07, along_x=False, under=True)
        # closed: upright boards, a plank door with a bar, nothing inside to see
        door = (-1.8, -0.7)                         # west in the gable: the user's food rack stands before the rest of it
        self.planks(walls, True, hz - 0.06, -hx + 0.05, hx - 0.05, fl, top + 0.05)
        self.planks(walls, True, -hz + 0.06, -hx + 0.05, hx - 0.05, fl, top + 0.05)
        under = lambda z: GRAIN_PEAK - abs(z) * GRAIN_TAN - 0.03
        self.planks(walls, False, hx - 0.06, -hz + 0.05, hz - 0.05, fl, under, holes=((door[0], door[1], fl, 3.05),))
        self.planks(walls, False, -hx + 0.06, -hz + 0.05, hz - 0.05, fl, under)
        for sx in (-1, 1):
            for sz in (-1, 1):
                frame.box((sx * hx - 0.09, fl - 0.02, sz * hz - 0.09), (sx * hx + 0.09, top, sz * hz + 0.09), 1, FRAME)
        for z in (-hz + 0.06, hz - 0.06):
            frame.box((-hx, top - 0.13, z - 0.09), (hx, top + 0.02, z + 0.09), 0, FRAME)
        self.trim(False, hx - 0.06, door[0], door[1], fl, 3.05, sill=False)
        self.planks(walls, False, hx - 0.05, door[0], door[1], fl + 0.01, 3.04, thick=0.045)
        for y in (fl + 0.35, 2.65):
            props.box((hx - 0.02, y, door[0] + 0.05), (hx + 0.02, y + 0.11, door[1] - 0.05), 2, FRAME)
        props.box((hx + 0.02, 2.08, door[0] - 0.2), (hx + 0.09, 2.2, door[1] + 0.2), 2, FRAME)
        for z in (door[0] - 0.12, door[1] + 0.12):
            self.m("Iron").box((hx + 0.0, 2.02, z - 0.03), (hx + 0.11, 2.26, z + 0.03), 1, IRON, mode="iron")
        self.solid("Store", (-hx, 1.06, -hz), (hx, top + 0.1, hz), block=0.1)
        for tag, x in (("N", -hx + 0.06), ("S", hx - 0.06)):
            self.gable_box("Gable" + tag, x, 0.07, 0.0, hz, top, under)
        # steps on the yard side
        for k, (x, y) in enumerate(((hx + 0.25, 0.98), (hx + 0.55, 0.65), (hx + 0.85, 0.32))):
            for a, b in ((x - 0.17, x - 0.003), (x + 0.003, x + 0.17)):
                props.box((a, y - 0.06, door[0]), (b, y, door[1]), 2, WOOD)
            self.solid("Step_%d" % k, (x - 0.17, y - 0.33, door[0]), (x + 0.17, y, door[1]))
        for z in (door[0] + 0.05, door[1] - 0.05):
            frame.beam((hx + 0.02, 1.12, z), (hx + 1.12, self.gl(hx + 1.1, z) - 0.05, z), 0.06, 0.2, FRAME)
        # boarded up underneath on the alley and the north, so the space under it is no way in
        ground = lambda x, z: self.gl(x, z) - 0.15
        for r0, r1 in walls.rows(-hx - 0.05, hx, 0.17):
            walls.box((r0 + 0.004, ground((r0 + r1) * 0.5, -hz), -hz - 0.03), (r1 - 0.004, 1.1, -hz + 0.02), 1, WOOD)
        for r0, r1 in walls.rows(-hz, hz + 0.42, 0.17):
            high = 1.1 if r1 < hz + 0.02 else 1.95
            walls.box((-hx - 0.03, ground(-hx, (r0 + r1) * 0.5), r0 + 0.004), (-hx + 0.02, high, r1 - 0.004), 1, WOOD)
        for y in (0.3, 0.8):
            props.box((-hx, y, -hz + 0.02), (hx, y + 0.1, -hz + 0.07), 0, FRAME)
            props.box((-hx + 0.02, y, -hz), (-hx + 0.07, y + 0.1, hz + 0.4), 2, FRAME)
        self.solid("Under_Alley", (-hx, -0.4, -hz - 0.04), (hx, 1.1, -hz + 0.07))
        self.solid("Under_North", (-hx - 0.04, -0.4, -hz), (-hx + 0.07, 1.1, hz + 0.02))
        self.solid("Under_Gap", (-hx - 0.04, -0.4, hz), (-hx + 0.07, 1.95, hz + 0.42))
        self.keep_out("Under", (-hx, -0.5, -hz), (hx, 1.4, hz))
        self.roof("Roof", hx, GRAIN_PEAK, GRAIN_TAN, hz + 0.35, 0.35, 4)
        self.end()

    # -- the tower ---------------------------------------------------------------------------------
    def tower(self):
        rng = self.rng
        self.piece("Tower", TOWER[0], TOWER[1], TOWER[2], TOWER[3])
        walls, frame, stone, under, props, furn, iron = (self.m(n) for n in ("Walls", "Frame", "Stone", "Under", "Props", "Furniture", "Iron"))
        h, c = TOWER_HALF, TOWER_HALF - 0.1
        lx, lz = TOWER_LADDER
        ladder_foot = round(self.gl(lx - 0.1, lz) + 0.01, 3)
        deck = round(ladder_foot + RUNG_FIRST + RUNG * TOWER_RUNGS, 4)
        foot = -0.6
        for a, b, out in (((-h - 0.08, -h - 0.08), (h + 0.08, -h - 0.08), (0.0, -1.0)), ((-h - 0.08, h + 0.08), (h + 0.08, h + 0.08), (0.0, 1.0)),
                          ((-h - 0.08, -h - 0.08), (-h - 0.08, h + 0.08), (-1.0, 0.0)), ((h + 0.08, -h - 0.08), (h + 0.08, h + 0.08), (1.0, 0.0))):
            self.footing(a, b, out, foot, 0.07, thick=0.4)
        self.floorboards(-h + 0.02, h - 0.02, -h + 0.02, h - 0.02, TOWER_ROOM, thick=0.06)
        self.walk("Room_Walk", (0.0, TOWER_ROOM - 0.1, 0.0), (h * 2.0, 0.2, h * 2.0))
        # squared logs, one on another between the corner posts
        dz0, dz1 = TOWER_DOOR
        head = TOWER_ROOM + DOOR_HEAD
        window = (-0.5, 0.4, 1.75, 2.25)
        high = deck - 0.3
        size, kw = (0.22, 0.27), {"thick": 0.2, "mat": WOOD, "rough": 0.022}
        self.courses(walls, True, -c, -h + 0.05, h - 0.05, 0.05, high, size=size, **kw)
        self.courses(walls, True, c, -h + 0.05, h - 0.05, 0.05, high, size=size, **kw)
        self.courses(walls, False, c, -h + 0.05, h - 0.05, 0.05, high, (window,), size=size, **kw)
        self.courses(walls, False, -c, -h + 0.05, h - 0.05, 0.05, high, ((dz0, dz1, 0.0, head),), size=size, **kw)
        eave = deck + 2.02
        for sx in (-1, 1):
            for sz in (-1, 1):
                frame.box((sx * c - 0.15, 0.0, sz * c - 0.15), (sx * c + 0.15, eave, sz * c + 0.15), 1, FRAME)
                self.solid("CornerPost_%d%d" % (sx > 0, sz > 0), (sx * c - 0.15, deck, sz * c - 0.15), (sx * c + 0.15, eave, sz * c + 0.15), block=0.05)
        self.trim(False, -c, dz0, dz1, 0.05, head, thick=0.27, sill=False)
        self.trim(False, c, window[0], window[1], window[2], window[3], thick=0.27)
        for k in range(5):
            z = window[0] + 0.15 * (k + 1)
            iron.log((c, window[2], z), (c, window[3], z), 0.014, IRON, sides=5, rings=2, wobble=0.0)
        self.wall_box("Wall_S", True, -c, 0.11, -h, h, -0.3, deck - 0.05)
        self.wall_box("Wall_N", True, c, 0.11, -h, h, -0.3, deck - 0.05)
        self.wall_box("Wall_E", False, c, 0.11, -h, h, -0.3, deck - 0.05, (window,))   # half a metre high: nobody climbs through the bars
        self.wall_box("Wall_W", False, -c, 0.11, -h, h, 0.0, deck - 0.05, ((dz0, dz1, 0.0, head),))
        self.leaf("Leaf_Room", (-c + 0.16, TOWER_ROOM + 0.02, dz0 - 0.03), 0.0, 0.96, DOOR_HEAD - 0.06)
        # the deck on the logs that jut out under it
        for k in range(9):
            z = -DECK_HALF + 0.1 + k * (DECK_HALF * 2.0 - 0.2) / 8.0
            under.box((-DECK_HALF - 0.04, deck - 0.3, z - 0.1), (DECK_HALF + 0.04, deck - 0.065, z + 0.1), 0, FRAME)
        self.floorboards(-DECK_HALF, DECK_HALF, -DECK_HALF, DECK_HALF, deck, part="Deck", thick=0.06, along_x=False, under=True)
        self.walk("Deck_Walk", (0.0, deck - 0.1, 0.0), (DECK_HALF * 2.0, 0.2, DECK_HALF * 2.0))
        gap = (lz - LADDER_HALF - 0.12, lz + LADDER_HALF + 0.12)
        e = DECK_HALF - 0.05
        for k in range(3):
            y0, y1 = deck - 0.07 + k * 0.38, deck - 0.07 + (k + 1) * 0.38 - 0.006
            for z in (-e, e):
                walls.box((-e - 0.03, y0, z - 0.03 + rng.uniform(-0.006, 0.006)), (e + 0.03, y1, z + 0.03), 0, WOOD)
            walls.box((e - 0.03, y0, -e + 0.03), (e + 0.03 + rng.uniform(-0.006, 0.006), y1, e - 0.03), 2, WOOD)
            for a, b in ((-e + 0.03, gap[0]), (gap[1], e - 0.03)):
                walls.box((-e - 0.03, y0, a), (-e + 0.03, y1, b), 2, WOOD)
        rail = deck + 1.07
        for x in (-0.6, 0.6):
            for z in (-e + 0.06, e - 0.06):
                frame.box((x - 0.05, deck, z - 0.04), (x + 0.05, rail, z + 0.04), 1, FRAME)
        for z in (-0.6, 0.6):
            frame.box((e - 0.1, deck, z - 0.05), (e - 0.02, rail, z + 0.05), 1, FRAME)
        for z in gap:
            frame.box((-e - 0.05, deck - 0.06, z - 0.05), (-e + 0.05, rail + 0.03, z + 0.05), 1, FRAME)
        self.solid("Breast_S", (-e - 0.03, deck - 0.05, -e - 0.04), (e + 0.03, rail, -e + 0.04), block=0.05)
        self.solid("Breast_N", (-e - 0.03, deck - 0.05, e - 0.04), (e + 0.03, rail, e + 0.04), block=0.05)
        self.solid("Breast_E", (e - 0.04, deck - 0.05, -e), (e + 0.04, rail, e), block=0.05)
        self.solid("Breast_W0", (-e - 0.04, deck - 0.05, -e), (-e + 0.04, rail, gap[0]), block=0.05)
        self.solid("Breast_W1", (-e - 0.04, deck - 0.05, gap[1]), (-e + 0.04, rail, e), block=0.05)
        # the ladder up the yard wall
        m = self.m("Ladder")
        for s in (-1, 1):
            m.log((lx, ladder_foot - 0.08, lz + s * LADDER_HALF), (lx, deck + LADDER_OVER, lz + s * LADDER_HALF), 0.042, FRAME, sides=7, rings=5, wobble=0.004)
        for k in range(TOWER_RUNGS):
            y = ladder_foot + RUNG_FIRST + RUNG * k
            m.log((lx, y, lz - LADDER_HALF - 0.05), (lx, y + rng.uniform(-0.004, 0.004), lz + LADDER_HALF + 0.05), 0.022, WOOD, sides=6, rings=2, wobble=0.0)
        self._p["ladders"].append({"name": "Ladder_Tower", "mesh": "Ladder", "position": [lx, ladder_foot, lz], "yaw": 90.0,
                                   "height": round(deck - ladder_foot, 4), "half": LADDER_HALF})
        self.keep_out("Behind_Ladder", (lx, -0.4, lz - 0.42), (-h, 1.6, lz + 0.42))
        # plates, the hip roof, the bell under its peak
        R, tan = 2.2, 0.47
        peak = eave + 0.17 + c * tan
        for s in (-1, 1):
            frame.box((-c - 0.35, eave, s * c - 0.1), (c + 0.35, eave + 0.17, s * c + 0.1), 0, FRAME)
            frame.box((s * c - 0.1, eave + 0.002, -c - 0.35), (s * c + 0.1, eave + 0.168, c + 0.35), 2, FRAME)
        for ridge in "zx":
            for side in (-1, 1):
                self.slope(ridge, 0.0, peak + 0.14, tan, side, -R, R, R, clip=lambda r: (abs(r), R), rafters=(-1.0, 0.0, 1.0), ends=(False, False))
        roof = self.m("Roof")
        for sx in (-1, 1):
            for sz in (-1, 1):                                             # a board over each hip
                d = norm((sx, -tan, sz))
                n = norm((sx * tan, 2.0, sz * tan))
                a = norm((-sz, 0.0, sx))
                ln = R * math.sqrt(2.0 + tan * tan)
                roof.framed([d[0] * ln * 0.5, peak + 0.14 + d[1] * ln * 0.5 + 0.06, d[2] * ln * 0.5], d, n, a, (ln * 0.5 + 0.03, 0.014, 0.1), 0, FRAME)
        for s in (-1, 1):
            roof.box((-R, peak + 0.14 - R * tan - 0.1, s * R - 0.02), (R, peak + 0.14 - R * tan + 0.01, s * R + 0.02), 0, FRAME)
            roof.box((s * R - 0.02, peak + 0.14 - R * tan - 0.1, -R), (s * R + 0.02, peak + 0.14 - R * tan + 0.01, R), 2, FRAME)
        for k, (r, y) in enumerate(((R, 0.0), (R * 0.62, R * 0.38 * tan), (R * 0.28, R * 0.72 * tan))):
            y0 = peak + 0.14 - R * tan + y
            self.solid("Roof_%d" % k, (-r, y0 - 0.06, -r), (r, y0 + 0.12, r))
        frame.box((-c, eave + 0.17, -0.08), (c, eave + 0.32, 0.08), 0, FRAME)
        y = eave + 0.17
        for y0, y1, r in ((y - 0.1, y, 0.03), (y - 0.17, y - 0.1, 0.1), (y - 0.36, y - 0.17, 0.15), (y - 0.43, y - 0.36, 0.2)):
            iron.log((0.0, y0, 0.0), (0.0, y1, 0.0), r, IRON, sides=10, rings=2, wobble=0.0)
        self.m("Rope").log((0.0, y - 0.95, 0.0), (0.0, y - 0.42, 0.0), 0.011, ROPE, sides=5, rings=2, wobble=0.0)
        # the sergeant's room: cot, desk under the window, stool, pegs, the armoury's key hook
        y = TOWER_ROOM
        furn.box((-0.55, y + 0.24, 0.62), (1.32, y + 0.36, 1.34), 0, FRAME)
        for x in (-0.47, 1.24):
            for z in (0.68, 1.28):
                furn.box((x - 0.05, y, z - 0.05), (x + 0.05, y + 0.52, z + 0.05), 1, FRAME)
        furn.box((-0.5, y + 0.36, 0.65), (1.27, y + 0.48, 1.31), 0, CLOTH, mode="stone")
        furn.box((-0.52, y + 0.47, 0.6), (0.6, y + 0.51, 1.33), 0, CLOTH, mode="stone")
        furn.box((0.85, y + 0.47, 0.72), (1.22, y + 0.58, 1.24), 2, LINEN, mode="stone")
        self.solid("Cot", (-0.57, y, 0.6), (1.34, y + 0.5, 1.36), block=0.05)
        self.desk("Furniture", "SergeantDesk", 1.05, -0.72, 0.3, 0.55, 0.74, y=y)
        self.box_book(furn, 1.02, y + 0.74, -0.85, 90.0)
        self.candle(1.12, y + 0.74, -0.35, "SergeantCandle")
        self.stool("SergeantStool", 0.5, -0.6, y)
        props.box((-0.3, y + 1.6, -c + 0.11), (0.3, y + 1.7, -c + 0.14), 0, FRAME)
        for x in (-0.18, 0.18):
            props.box((x - 0.012, y + 1.63, -c + 0.14), (x + 0.012, y + 1.66, -c + 0.21), 2, WOOD)
        iron.ring((-0.18, y + 1.61, -c + 0.18), 0.035, 0.006, IRON, segs=8, sides=4)
        iron.box((-0.19, y + 1.44, -c + 0.172), (-0.17, y + 1.58, -c + 0.186), 1, IRON, mode="iron")
        self.anchor("roomTower", -c + 0.12, c - 0.12, TOWER_ROOM - 0.2, 3.6, -c + 0.12, c - 0.12)
        self.anchor("deckTower", -DECK_HALF, DECK_HALF, deck - 0.1, deck + 2.0, -DECK_HALF, DECK_HALF)
        self.anchor("doorTower", -c - 0.1, -c + 0.1, TOWER_ROOM, head, dz0, dz1)
        self.anchor("watchman", 0.9, deck, 0.0, 90.0)
        self.anchor("sergeant", 0.1, TOWER_ROOM, 0.05, 270.0)
        self.end()

    # -- gates and log walls -----------------------------------------------------------------------
    def main_gate(self):
        rng = self.rng
        self.piece("MainGate", MAIN_GATE[0], MAIN_GATE[1])
        frame, banner = self.m("Frame"), self.m("Banner")
        r, H = MAIN_POST, MAIN_HALF
        for z in (-H, H):
            g = self.gl(0.0, z)
            frame.log((0.0, g - 0.6, z), (0.0, 4.2, z), r, LOG, sides=10, rings=5, wobble=0.012)
            self.solid("Post_%s" % ("S" if z < 0 else "N"), (-r, g - 0.3, z - r), (r, 4.2, z + r), block=0.1)
        frame.box((-0.16, 3.72, -H - 0.42), (0.16, 4.02, H + 0.02), 2, FRAME)
        for z in (-H, H):
            for s in (-1, 1):
                if abs(z + s * 0.6) < H:
                    frame.beam((0.0, 3.2, z + s * 0.12), (0.0, 3.74, z + s * 0.62), 0.12, 0.12, FRAME, up=(0.0, 0.5, s))
        r0, r1 = -H - 0.42, H + 0.02
        for side in (-1, 1):
            self.slope("z", 0.0, 4.52, 0.5, side, r0, r1, 0.62, rafters=(-H, 0.0, H - 0.1))
            self.pitched("Roof_%s" % ("W" if side < 0 else "E"), "z", 0.0, 4.52, 0.5, side, r0, r1, 0.62)
        self.cap("z", 0.0, 4.52, 0.5, r0, r1)
        for z in (-H, 0.0, H - 0.1):
            frame.box((-0.5, 4.02, z - 0.06), (0.5, 4.13, z + 0.06), 0, FRAME)
        _GATES["_banner"](banner, 0.27, 3.86, 0.0, 1.1, 1.6, rng)
        for z in (-0.52, 0.0, 0.52):
            self.m("Rope").ring((0.14, 3.86, z), 0.14, 0.01, ROPE, segs=8, sides=4)
        self.bracket("GateLantern", r - 0.02, 2.62, -H, 1.0, 0.0)
        self.anchor("mainGate", 0.0, 0.0, -H + r, H - r)
        self.anchor("mainGateHead", 3.72)
        self.end()
        for tag, z, side in (("N", H - 0.06, 1.0), ("S", -H + 0.06, -1.0)):
            wx, wz = MAIN_GATE[0] - 0.24, MAIN_GATE[1] + z
            self.gate_leaf("MainGate_Leaf_" + tag, wx, wz, 180.0 + (4.0 if side > 0 else -9.0), H - r - 0.03, 3.05, side)

    def gate_leaf(self, name, wx, wz, yaw, w, h, face, piece=True):
        """A gate leaf of thick boards on two ledges and a brace, hung at its origin, running along +x; `face`: the
        side (z) its ledges are on."""
        rng = self.rng
        if piece:
            self.piece(name, wx, wz, yaw)
        m, iron = self.m("Leaf"), self.m("Iron")
        low = max(self.gl(w * k / 4.0, 0.0) for k in range(5)) + 0.07
        for a, b in m.rows(0.0, w, 0.19):
            m.box((a + 0.004, low + rng.uniform(0.0, 0.02), -0.035), (b - 0.004, low + h + rng.uniform(-0.03, 0.03), 0.035), 1, WOOD)
        for y in (low + 0.45, low + h - 0.5):
            m.box((-0.03, y - 0.09, face * 0.035), (w - 0.02, y + 0.09, face * 0.105), 0, FRAME)
            iron.box((-0.06, y - 0.03, -face * 0.047), (w * 0.62, y + 0.03, -face * 0.035), 0, IRON, mode="iron")
        m.beam((0.12, low + 0.52, face * 0.07), (w - 0.12, low + h - 0.57, face * 0.07), 0.065, 0.16, FRAME, up=(0.0, 0.0, 1.0))
        self.solid("Leaf_Board" if piece else name, (0.0, low, -0.05), (w, low + h, 0.05), block=0.1)
        if piece:
            self.end()

    def second_gate(self):
        self.piece("SecondGate", SECOND_GATE[0], SECOND_GATE[1])
        frame = self.m("Frame")
        r, H = SECOND_POST, SECOND_HALF
        for x in (-H, H):
            g = self.gl(x, 0.0)
            frame.log((x, g - 0.6, 0.0), (x, 3.3, 0.0), r, LOG, sides=10, rings=4, wobble=0.012)
            self.solid("Post_%s" % ("W" if x < 0 else "E"), (x - r, g - 0.3, -r), (x + r, 3.3, r), block=0.1)
        frame.box((-H - 0.3, 3.0, -0.13), (H + 0.3, 3.24, 0.13), 0, FRAME)
        for x in (-H, H):
            for z in (-0.17, 0.17):
                self.m("Rope").box((x - 0.2, 2.98, z - 0.012), (x + 0.2, 3.26, z + 0.012), 0, ROPE)
        self.bracket("SecondGateLantern", -H, 2.45, r - 0.02, 0.0, 1.0)
        self.anchor("secondGate", -H + r, H - r, 0.0, 0.0)
        self.anchor("secondGateHead", 3.0)
        self.end()
        self.gate_leaf("SecondGate_Leaf", SECOND_GATE[0] + H - 0.06, SECOND_GATE[1] - 0.24, 90.0 - 6.0, 1.86, 2.7, 1.0)

    def log_wall(self, name, a, b, height, inside):
        """Upright logs side by side, bark on, their tips cut paler; one rail lashed along the yard's side."""
        rng = self.rng
        mid = ((a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5)
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        yaw = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))
        self.piece(name, mid[0], mid[1], round(yaw, 3))
        m = self.m("Logs")
        n = max(3, int(round(length / 0.265)))
        ix = self.loc(mid[0] + inside[0], mid[1] + inside[1])
        side = 1.0 if ix[1] > 0 else -1.0
        lows, tops = [], []
        for k in range(n):
            x = -length * 0.5 + (k + 0.5) * length / n
            g = min(self.gl(x, -0.15), self.gl(x, 0.15))
            r = length / n * 0.5 * rng.uniform(1.0, 1.08)
            top = g + height + rng.uniform(-0.12, 0.1)
            point = rng.uniform(0.24, 0.34)
            z = rng.uniform(-0.02, 0.02)
            m.log((x, g - 0.5, z), (x + rng.uniform(-0.01, 0.01), top - point, z + rng.uniform(-0.01, 0.01)), r, LOG, sides=8, rings=3, wobble=0.008)
            _CONE(m, x, z, top - point - 0.004, top, r * 0.98, TIP, sides=8, lean=(rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03)))
            lows.append(g)
            tops.append(top - point)
        half = length / n * 0.5
        y0, y1 = lows[0] + height * 0.68, lows[-1] + height * 0.68
        z = side * (half + 0.06)
        self.m("Rail").log((-length * 0.5 + 0.03, y0, z), (length * 0.5 - 0.03, y1, z), 0.055, LOG, sides=6, rings=3, wobble=0.008)
        rope = self.m("Rope")
        for k in range(1, n, 5):
            x = -length * 0.5 + (k + 0.5) * length / n
            y = y0 + (y1 - y0) * (k + 0.5) / n
            for j in range(3):
                rope.box((x - half - 0.02, y - 0.06 + j * 0.045, -half - 0.012), (x + half + 0.02, y - 0.035 + j * 0.045, z + side * 0.065), 0, ROPE)
        # colliders in short runs, so a wall climbing the bank has none in the air and none below the ground
        runs = max(1, int(round(length / 1.3)))
        for i in range(runs):
            ks = range(n * i // runs, n * (i + 1) // runs)
            lo, hi = min(lows[k] for k in ks), min(tops[k] for k in ks)
            self.solid("Logs_%d" % i, (-length * 0.5 + length * i / runs, lo - 0.3, -half), (-length * 0.5 + length * (i + 1) / runs, hi + 0.1, half), block=0.05)
        self.end()

    # -- the yard ----------------------------------------------------------------------------------
    def yard(self):
        rng = self.rng
        # the mess: patched canvas on four rough poles over a trestle table
        self.piece("MessShelter", *MESS)
        frame, furn, rope, canvas = self.m("Frame"), self.m("Furniture"), self.m("Rope"), self.m("Canvas")
        px, pz = 1.75, 1.35
        tops = {}
        for x in (-px, px):
            for z in (-pz, pz):
                g = self.gl(x, z)
                top = g + (2.75 if z > 0 else 2.3)
                tops[(x, z)] = top
                frame.log((x, g - 0.4, z), (x + rng.uniform(-0.05, 0.05), top + 0.12, z + rng.uniform(-0.05, 0.05)), 0.06, FRAME, sides=7, rings=4, wobble=0.014)
                self.solid("Pole_%d%d" % (x > 0, z > 0), (x - 0.07, g, z - 0.07), (x + 0.07, top, z + 0.07), block=0.05)
                s = (1 if x > 0 else -1, 1 if z > 0 else -1)
                peg = (x + s[0] * 0.55, z + s[1] * 0.75)
                gp = self.gl(*peg)
                rope.log((x, top, z), (peg[0], gp + 0.12, peg[1]), 0.012, ROPE, sides=4, rings=2, wobble=0.0)
                frame.log((peg[0], gp - 0.2, peg[1]), (peg[0] + s[0] * 0.04, gp + 0.18, peg[1] + s[1] * 0.04), 0.025, WOOD, sides=5, rings=2, wobble=0.0)
        rows, cols = 8, 10
        grid = []
        for i in range(rows + 1):
            v = i / rows
            row = []
            for j in range(cols + 1):
                u = j / cols
                x, z = -px - 0.12 + (2 * px + 0.24) * u, -pz - 0.12 + (2 * pz + 0.24) * v
                y = (tops[(-px, -pz)] * (1 - u) + tops[(px, -pz)] * u) * (1 - v) + (tops[(-px, pz)] * (1 - u) + tops[(px, pz)] * u) * v
                sag = 0.27 * math.sin(math.pi * u) * math.sin(math.pi * v) + 0.1 * math.sin(math.pi * u) * (1 - math.sin(math.pi * v)) + 0.05 * math.sin(math.pi * v)
                row.append((x, y - sag + rng.uniform(-0.018, 0.018), z))
            grid.append(row)
        canvas.sheet(grid, CANVAS)
        for (i0, i1), (j0, j1) in (((1, 3), (1, 4)), ((4, 7), (6, 8))):   # two patches
            canvas.sheet([[(p[0], p[1] + 0.012, p[2]) for p in grid[i][j0:j1 + 1]] for i in range(i0, i1 + 1)], CLOTH)
        g = self.gl(0.0, 0.0)
        f = Frame((0.0, g, -0.05))
        self.bench(furn, f, 1.3, 0.42, 0.76, thick=0.06)
        self.solid("Table", (-1.3, g, -0.47), (1.3, g + 0.76, 0.37), block=0.05)
        self.seat("MessBench_S", 0.0, -0.8, g, 1.2, m=furn)
        self.seat("MessBench_N", 0.0, 0.72, g, 1.2, m=furn)
        for x, z in ((-0.8, 0.12), (-0.2, -0.25), (0.45, 0.1)):
            self.mug(furn, x, g + 0.76, z)
        for x, z in ((-0.5, -0.1), (0.8, -0.2)):
            self.mug(furn, x, g + 0.76, z, 0.1, 0.045)
        self.jar(furn, 0.1, g + 0.76, 0.05, 0.09, 0.25)
        self.barrel(self.m("Props"), -1.36, -0.98, name="MessCask")
        self.anchor("mess", 0.0, g, 0.0, 0.0)
        self.end()

        # the arms bench: grindstone with its trough, the rack along the front wall; the user's own table is the bench
        self.piece("Grindstone", *GRINDSTONE)
        g = self.gl(0.0, 0.0)
        props, stone, iron = self.m("Props"), self.m("Stone"), self.m("Iron")
        stone.log((-0.055, g + 0.78, 0.0), (0.055, g + 0.78, 0.0), 0.38, RUBBLE, sides=18, rings=2, wobble=0.0)
        iron.log((-0.33, g + 0.78, 0.0), (0.3, g + 0.78, 0.0), 0.018, IRON, sides=6, rings=2, wobble=0.0)
        iron.beam((0.3, g + 0.78, 0.0), (0.3, g + 0.56, 0.1), 0.02, 0.03, IRON)
        iron.log((0.3, g + 0.56, 0.1), (0.46, g + 0.56, 0.1), 0.02, IRON, sides=6, rings=2, wobble=0.0)
        for x in (-0.22, 0.22):
            props.beam((x, g - 0.1, -0.42), (x, g + 0.8, -0.04), 0.09, 0.1, FRAME, up=(0.0, 0.0, 1.0))
            props.beam((x, g - 0.1, 0.42), (x, g + 0.8, 0.04), 0.09, 0.1, FRAME, up=(0.0, 0.0, 1.0))
            props.box((x - 0.045, g + 0.24, -0.34), (x + 0.045, g + 0.34, 0.34), 2, FRAME)
        for z0, z1 in ((-0.34, -0.29), (0.29, 0.34)):
            props.box((-0.17, g + 0.3, z0), (0.17, g + 0.5, z1), 0, WOOD)
        for x in (-0.17, 0.14):
            props.box((x, g + 0.3, -0.3), (x + 0.03, g + 0.5, 0.3), 2, WOOD)
        props.box((-0.15, g + 0.36, -0.29), (0.15, g + 0.42, 0.29), 2, TAR, skip=((1, 0),))
        self.solid("Grindstone", (-0.3, g, -0.42), (0.3, g + 1.16, 0.42), block=0.1)
        self.end()

        self.piece("ArmsRack", *ARMS_RACK)
        frame = self.m("Frame")
        g0, g1 = self.gl(0.0, -1.0), self.gl(0.0, 1.0)
        for z, g in ((-1.0, g0), (1.0, g1)):
            frame.box((-0.05, g - 0.3, z - 0.05), (0.05, g + 1.32, z + 0.05), 1, FRAME)
        frame.box((-0.06, (g0 + g1) * 0.5 + 1.1, -1.15), (0.06, (g0 + g1) * 0.5 + 1.2, 1.15), 2, FRAME)
        frame.box((-0.14, (g0 + g1) * 0.5 + 0.1, -1.1), (0.0, (g0 + g1) * 0.5 + 0.18, 1.1), 2, FRAME)
        g = (g0 + g1) * 0.5
        for k in range(5):
            z = -0.8 + k * 0.27
            self.spear((-0.34, g + 0.02, z), (-0.03, g + 2.0, z + rng.uniform(-0.04, 0.04)))
        for z in (0.62, 1.32):
            g = self.gl(-0.2, z)
            self.shield(-0.28, g + 0.38, z, (-0.9, 0.42, 0.0), 0.38)
        self.solid("Rack", (-0.4, g0 - 0.05, -1.15), (0.08, g0 + 1.5, 1.7), block=0.05)
        self.end()

        self.piece("Well", *WELL)
        self.anchor("wellBench", 3.03, 0.0, -0.05, 180.0)                 # the scene's own bench and the guards' spots round the well
        self.anchor("yardEdwy", 1.43, 0.033, 1.15, 229.4)
        self.anchor("yardFarmWatch", -2.07, 0.04, 0.95, 180.0)
        self.anchor("yardQuarryRoad", -2.07, 0.046, -1.05, 0.0)
        stone, frame, props, rope = self.m("Stone"), self.m("Frame"), self.m("Props"), self.m("Rope")
        g = 0.0
        for ring in range(4):
            y, n = -0.18 + ring * 0.24, 11
            for k in range(n):
                t = 2.0 * math.pi * (k + 0.5 * (ring % 2)) / n
                r = 0.62 + rng.uniform(-0.015, 0.02)
                stone.framed((r * math.cos(t), y + 0.12, r * math.sin(t)), (-math.sin(t), 0.0, math.cos(t)), (0.0, 1.0, 0.0), (math.cos(t), 0.0, math.sin(t)),
                             (0.2, 0.125, 0.13), 0, RUBBLE, mode="stone", jitter=0.1)
        stone.log((0.0, 0.05, 0.0), (0.0, 0.3, 0.0), 0.52, TAR, sides=12, rings=2, wobble=0.0)
        for s in (-1, 1):
            frame.box((s * 0.84 - 0.07, self.gl(s * 0.84, 0.0) - 0.35, -0.07), (s * 0.84 + 0.07, 2.05, 0.07), 1, FRAME)
            frame.beam((s * 0.84, 0.75, 0.0), (s * 0.84, 0.05, 0.5), 0.08, 0.08, FRAME)
            self.solid("Post_%s" % ("W" if s < 0 else "E"), (s * 0.84 - 0.07, -0.2, -0.07), (s * 0.84 + 0.07, 2.05, 0.07), block=0.05)
        frame.box((-1.0, 2.05, -0.08), (1.0, 2.19, 0.08), 0, FRAME)
        props.log((-0.98, 1.45, 0.0), (0.98, 1.45, 0.0), 0.085, FRAME, sides=9, rings=2, wobble=0.0)
        for t in (0.3, 1.87):
            props.beam((0.99, 1.45 - 0.3 * math.cos(t), -0.3 * math.sin(t)), (0.99, 1.45 + 0.3 * math.cos(t), 0.3 * math.sin(t)), 0.035, 0.04, WOOD, up=(1.0, 0.0, 0.0))
        for k in range(5):
            rope.log((-0.12 + k * 0.05, 1.45, 0.0), (-0.09 + k * 0.05, 1.45, 0.0), 0.1, ROPE, sides=9, rings=2, wobble=0.0)
        rope.log((0.0, 0.95, 0.09), (0.0, 1.45, 0.09), 0.012, ROPE, sides=5, rings=2, wobble=0.0)
        for y0, y1, r in ((0.62, 0.78, 0.13), (0.78, 0.9, 0.145)):
            props.log((0.0, y0, 0.09), (0.0, y1, 0.09), r, WOOD, sides=9, rings=2, wobble=0.0)
        for w, d in ((0.72, 0.3), (0.55, 0.55), (0.3, 0.72)):
            self.solid("Ring_%d" % int(w * 100), (-w, -0.2, -d), (w, 0.78, d), block=0.05 if w == 0.55 else None)
        self.end()

        # the queue rail in the alley, the alehouse's bench and casks on the road
        self.piece("QueueRail", *QUEUE_RAIL)
        frame = self.m("Frame")
        gs = [self.gl(0.0, z) for z in (-1.6, 0.0, 1.6)]
        for z, g in zip((-1.6, 0.0, 1.6), gs):
            frame.log((0.0, g - 0.35, z), (0.0, g + 1.06, z), 0.065, FRAME, sides=7, rings=2, wobble=0.0)
        frame.log((0.0, gs[0] + 0.98, -1.75), (0.0, gs[2] + 0.99, 1.75), 0.05, FRAME, sides=7, rings=4, wobble=0.008)
        self.solid("Rail", (-0.07, min(gs), -1.7), (0.07, max(gs) + 1.05, 1.7), block=0.05)
        self.end()

        wx, wz = -11.12, -22.75
        self.piece("AlehouseBench", wx, wz)
        self.seat("Bench", 0.0, 0.0, 0.0, 0.62, along_x=False)
        self.end()

        self.piece("Casks", -11.05, -23.95)
        props = self.m("Props")
        self.barrel(props, 0.0, -0.32, name="Cask_0")
        self.barrel(props, 0.04, 0.34, radius=0.27, height=0.76, name="Cask_1")
        self.end()

        for k, (x, z, yaw) in enumerate(PELLS):
            self.piece("Pell_%d" % k, x, z, yaw)
            if k == 0:                                                    # the two men who drill stand either side of it
                self.anchor("drillNorthPost", -1.015, 0.052, -1.581, 357.56)
                self.anchor("drillNightPatrol", -1.091, 0.232, 0.197, 177.56)
            frame, rope, props = self.m("Frame"), self.m("Rope"), self.m("Props")
            lean = rng.uniform(-0.04, 0.04)
            frame.log((0.0, -0.5, 0.0), (lean, 1.9, rng.uniform(-0.03, 0.03)), 0.13, FRAME, sides=9, rings=5, wobble=0.01)
            props.log((-0.46, 1.36 + lean, 0.13), (0.46, 1.36 - lean, 0.13), 0.05, WOOD, sides=6, rings=2, wobble=0.0)
            for y in (0.98, 1.3):
                for j in range(3):
                    rope.ring((lean * y / 1.9, y + j * 0.045, 0.0), 0.145, 0.02, ROPE, segs=8, sides=3)
            if k % 2:                                                       # some wear a sack of straw for a body
                self.sack_body(props, 0.0, 0.95, 0.02)
            self.solid("Pell", (-0.16, 0.0, -0.16), (0.16, 1.9, 0.16), block=0.1)
            self.end()

        for k, (x, z, yaw) in enumerate(BUTTS):
            self.piece("Butt_%d" % k, x, z, yaw)
            g = min(self.gl(0.0, 0.0), self.gl(0.0, -0.3), 0.0)
            straw, frame, rope = self.m("Butt"), self.m("Frame"), self.m("Rope")
            y = g + 0.28
            for j in range(6):                                              # straw ropes laid one on another
                straw.log((-0.66, y + 0.11 + j * 0.215, rng.uniform(-0.015, 0.015)), (0.66, y + 0.11 + j * 0.215, rng.uniform(-0.015, 0.015)), 0.125, STRAW,
                          sides=7, rings=6, wobble=0.012)
            straw.box((-0.64, y, -0.13), (0.64, y + 1.3, 0.13), 0, STRAW, mode="stone")
            # the hay texture's strands run along V and its lowest third is empty: strands along the ropes, inside the straw
            fold = lambda t: 0.38 + 0.58 * abs(((t / 0.58) % 2.0) - 1.0)
            straw.uvs = [[(v * 5.0, fold(u * 2.8)) for u, v in uv] if mat == STRAW else uv for uv, mat in zip(straw.uvs, straw.mats)]
            for R, n in ((0.42, 14), (0.18, 9)):                            # the mark: two rings of rope sewn on
                for i in range(n):
                    t = 2.0 * math.pi * (i + 0.5) / n
                    u = (math.cos(t), math.sin(t), 0.0)
                    rope.framed((R * u[0], y + 0.65 + R * u[1], 0.135), (-u[1], u[0], 0.0), u, (0.0, 0.0, 1.0), (R * math.tan(math.pi / n) + 0.004, 0.02, 0.016), 0, ROPE,
                                skip=((2, 0), (0, 0), (0, 1)))
            for s in (-0.42, 0.42):
                rope.box((s - 0.025, y - 0.02, -0.15), (s + 0.025, y + 1.32, 0.15), 1, ROPE)
                frame.beam((s, g - 0.25, -0.22), (s, y + 1.42, -0.17), 0.07, 0.07, FRAME)
                frame.beam((s, g - 0.15, -0.85), (s, y + 0.95, -0.2), 0.06, 0.06, FRAME)
                frame.box((s - 0.05, g - 0.2, -0.22), (s + 0.05, y, 0.16), 2, FRAME)
            for t in range(rng.randint(1, 3)):                              # arrows left in
                ax_, ay_ = rng.uniform(-0.35, 0.35), y + rng.uniform(0.35, 0.95)
                self.m("Props").log((ax_, ay_, 0.1), (ax_ + 0.05, ay_ + 0.08, 0.62), 0.007, WOOD, sides=4, rings=2, wobble=0.0)
            self.solid("Butt", (-0.68, g, -0.24), (0.68, y + 1.32, 0.17), block=0.1)
            self.end()

    def sack_body(self, m, x, y, z):
        rings, sides = ((0.0, 0.12), (0.08, 0.2), (0.3, 0.22), (0.46, 0.17), (0.52, 0.1)), 8
        for (t0, r0), (t1, r1) in zip(rings, rings[1:]):
            m.log((x, y + t0, z), (x, y + t1, z), (r0 + r1) * 0.5, CLOTH, sides=sides, rings=2, wobble=0.0)

    def build(self):
        self.barracks()
        self.staff_house()
        self.short_measure()
        self.grain_store()
        self.tower()
        self.main_gate()
        self.second_gate()
        for wall in LOG_WALLS:
            self.log_wall(*wall)
        self.yard()
        self.anchor("alehouseFeature", *ALEHOUSE_FEATURE)                   # world x, z: the layout's short-measure

    def restricted(self):
        out = []
        for area, name, piece, frame, box in RESTRICTED:
            if name == "FrontWall":                                         # along the log wall, on the yard's side of it
                a, b = LOG_WALLS[0][1], LOG_WALLS[0][2]
                half = math.hypot(b[0] - a[0], b[1] - a[1]) * 0.5
                p = self.pieces[piece]
                t, dx, dz = math.radians(p["yaw"]), LOG_WALLS[0][4][0], LOG_WALLS[0][4][1]
                inner = 1.0 if dx * math.sin(t) + dz * math.cos(t) > 0.0 else -1.0
                z = sorted((inner * 0.25, inner * 1.4))
                box = (-half + 0.1, half - 0.4, -0.3, 3.0, z[0], z[1])
            if piece and piece not in self.pieces:
                raise RuntimeError("restricted box '%s': no piece '%s'" % (name, piece))
            out.append({"area": area, "name": name, "piece": piece, "frame": list(frame or (0.0, 0.0, 0.0)), "box": [round(v, 3) for v in box]})
        return out


_GATES = runpy.run_path(os.path.join(_MODELS, "camp gates", "Source~", "build_camp_gates.py"), run_name="camp_gates_lib")
_CONE = _GATES["cone"]


def slots():
    out = materials()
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
    site = Garrison()
    site.build()

    name = "Garrison"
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
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors, "restricted": site.restricted()}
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
    print("garrison:", json.dumps(result["pieces"]), "total", result["total"])
    print("largest parts:", sorted(result["parts"].items(), key=lambda p: -p[1])[:24])
