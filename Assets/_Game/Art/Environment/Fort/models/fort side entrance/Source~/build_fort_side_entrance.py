"""Area 1 fort side entrance: the treadwheel crane and its landing stage on the rock promontory, the wall hoist, the
foot path's risers and rail, the bench, cairn and lanterns at the bend, the sentry lean-to, brazier and lime corner by
the postern, the drop zone in the yard, props and a ladder against the rock, built piece by piece; and where every
kit rock of the cliff goes.

Run in Blender (5.x):  blender -b -P build_fort_side_entrance.py
or from a session:      runpy.run_path(r"...\\build_fort_side_entrance.py", run_name="__main__")

Writes  ../FortSideEntrance.fbx, ../FortSideEntrance.json (the pieces: pose, meshes, walk surfaces, colliders, Not
        Walkable volumes, lanterns, lights, kit rocks; and the anchors FortSideEntranceBuilder and the tests read) and
        FortSideEntrance.blend (the built objects only: this script is the source).

The mesh helpers, the timber materials and the FBX export are the warehouse's (loaded as a library); the dressed
stone is the fort's (slot Fs_Dressed, mapped to M_Fort_Dressed in Unity). The cliff's rocks are kit prefabs: their
plan comes from cliff_cladding.py, worked out from the ground capture fort_side_ground.json (written by
Tools/World/Capture Fort Side Ground: run it after any sculpt of the cliff, then this script).

Frame: the prefab's root stands on the world's origin, unturned, so a piece's position is its world position. Each
piece is modelled round its own origin (x right, y up, z forward before its yaw; Unity's sense). Look and facts:
Art/Environment/Camp/FORT_SIDE_ENTRANCE_CONCEPTS.md. Sizes the game depends on are the constants of the first block.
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
    while os.path.basename(d) != name:
        up = os.path.dirname(d)
        if up == d:
            return None
        d = up
    return d


_ASSETS = _find_up(_HERE, "Assets")
_LIB = runpy.run_path(os.path.join(_ASSETS, "_Game", "Art", "Environment", "Camp", "models", "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
_CLIFF = runpy.run_path(os.path.join(_HERE, "cliff_cladding.py"), run_name="cliff_lib")
Mesh, norm, cross, materials, export, to_blender = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender"))
WOOD, FRAME, RUBBLE, IRON, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "RUBBLE", "IRON", "ROPE", "TAR", "TARP"))
DRESSED = len(_LIB["MATERIALS"])
OWN = (("Fs_Dressed", (0.4, 0.41, 0.41, 1.0)),)
_LIB["TILE_OF"].update({DRESSED: 1.5})   # box projection, metres per tile
PATH_LOWER, PATH_UPPER, PATH_STAGE = (_CLIFF[n] for n in ("PATH_LOWER", "PATH_UPPER", "PATH_STAGE"))

# -- sizes and first poses (world x, z; x east, z north) ---------------------------------------------------------------
DECK_TOP = 9.26                         # the stage's deck (the promontory's top is at 9.0)
STAGE = (22.2, 26.7, -29.6, -24.1)      # min x, max x, min z, max z
CRANE = (24.7, -26.6)                   # the crane's origin on the deck: the wheel's axle is 0.3 m south of it
WHEEL_R, WHEEL_W, AXLE = 1.6, 0.7, 1.95
MAST_TOP = 4.9                          # above the deck
JIB_TIP = (6.3, 6.8)                    # above the deck, north of the crane's origin: world y 15.56, z -19.8
PARAPET_TOP = 16.3                      # the fort's merlons: the crane stays under them
LOAD_OVER_GROUND = 0.75                 # the hanging block's underside above the yard
HOIST = (35.056, -35.878, 20.556)       # the wall hoist's foot on the wall's outer face (x, z) and the wall's yaw there
HOIST_BASE = 11.5                       # the ancient base's top: the post stands on its ledge
HOIST_TOP = 6.0                         # the post's top above it (world 17.5)
HOIST_REACH = 2.3
LEAN_TO = (26.93, -32.11, -20.925)      # on the east wall end's outer face: x, z, yaw (z out of the wall)
LEAN_TO_X = (-0.8, 1.0)
LEAN_TO_DEPTH = 1.3
BRAZIER = (25.51, -32.17)
LIME = (29.12, -31.27, -20.925)       # east of the lean-to, on the same wall face
BENCH = (11.2, -27.6, 0.0)
CAIRN = (11.6, -25.4)
BEND_LANTERN = (13.9, -27.2)
RAIL_OFFSET = 1.05                      # the rail's line, north of the upper leg's middle
RAIL_HEIGHT = 0.95
RISER_STEP = 1.0                        # a log across the path every pace
RISER_PROUD = 0.06                      # how far a riser's top stands over the ground (the walk stays terrain)
DROP = (24.7, -19.8)                    # under the jib's tip
LADDER = ((23.1, -20.9), (23.5, -22.4), 3.6)     # foot, head (x, z) and the head's height over the foot
PROPS = (((28.9, -24.4), (27.7, -24.8), 3.0), ((29.0, -26.1), (27.8, -26.2), 3.4), ((28.8, -27.7), (27.7, -27.5), 2.8))  # foot, head, rise

NAV = {"Deck": "walk", "Timber": "notWalkable", "Stone": "notWalkable", "Goods": "notWalkable",
       "Rope": "ignore", "Iron": "ignore", "Cloth": "ignore", "Risers": "ignore", "Joists": "ignore", "Scenery": "ignore"}


class Frame:
    """A piece's own frame: origin (world x, y, z) and yaw (Unity's sense: +z turns toward +x)."""

    def __init__(self, x, y, z, yaw=0.0):
        self.o, self.yaw = (x, y, z), yaw
        a = math.radians(yaw)
        self.c, self.s = math.cos(a), math.sin(a)

    def world(self, lx, lz):
        return (self.o[0] + lx * self.c + lz * self.s, self.o[2] - lx * self.s + lz * self.c)

    def local(self, wx, wy, wz):
        dx, dz = wx - self.o[0], wz - self.o[2]
        return (dx * self.c - dz * self.s, wy - self.o[1], dx * self.s + dz * self.c)


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        if key not in NAV:
            raise KeyError("part '%s' has no NAV rule" % key)
        self[key] = Mesh(self.rng)
        return self[key]


class Site:
    def __init__(self, ground, seed=83):
        self.rng = random.Random(seed)
        self.ground = ground
        self.pieces = {}
        self._piece = None
        self.anchors = {}

    parts = property(lambda self: self._piece["meshes"])

    # -- pieces ------------------------------------------------------------------------------------
    def piece(self, name, x, z, yaw=0.0, y=None):
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        y = self.ground.at(x, z) if y is None else y
        self._piece = {"name": name, "position": [round(x, 4), round(y, 4), round(z, 4)], "yaw": round(yaw, 3), "walk": [], "colliders": [],
                       "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "rocks": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        self.f = Frame(x, y, z, yaw)
        return self.f

    def end_piece(self):
        self._piece = None

    def gl(self, lx, lz):
        """The ground under a point of the piece being built, in its frame."""
        wx, wz = self.f.world(lx, lz)
        return self.ground.at(wx, wz) - self.f.o[1]

    def collider(self, name, lo, hi, euler=(0.0, 0.0, 0.0), block=None, solid=True, into=None):
        """A box of the piece's frame: a solid collider, and a Not Walkable volume grown by `block` (None: none)."""
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        size = [abs(hi[i] - lo[i]) for i in range(3)]
        self.box_at(name, mid, size, euler, block, solid)

    def box_at(self, name, mid, size, euler=(0.0, 0.0, 0.0), block=None, solid=True):
        def entry(n, c, s):
            return {"name": n, "group": "", "centre": [round(v, 4) for v in c], "size": [round(abs(v), 4) for v in s], "euler": [round(v, 3) for v in euler]}
        if solid:
            self._piece["colliders"].append(entry(name, mid, size))
        if block is not None:
            self._piece["notWalkable"].append(entry(name + "_Nav", (mid[0], mid[1], mid[2]), (size[0] + block, max(size[1], 1.2), size[2] + block)))

    def walk(self, name, mid, size, euler=(0.0, 0.0, 0.0)):
        self._piece["walk"].append({"name": name, "group": "", "centre": [round(v, 4) for v in mid], "size": [round(v, 4) for v in size],
                                    "euler": [round(v, 3) for v in euler]})

    def lantern(self, name, p, out):
        self._piece["lanterns"].append({"name": name, "position": [round(c, 3) for c in p], "out": [round(c, 3) for c in out]})

    def light(self, name, p):
        self._piece["lights"].append({"name": name, "position": [round(c, 3) for c in p]})

    def anchor(self, name, *values):
        self.anchors[name] = [round(v, 3) for v in values]

    # -- shapes ------------------------------------------------------------------------------------
    def block(self, mesh, c, size, yaw=0.0, mat=DRESSED, jitter=0.012):
        """A dressed stone block: centre, size (x, y, z), turned `yaw` in the piece's frame."""
        a = math.radians(yaw)
        mesh.framed(c, (math.cos(a), 0.0, -math.sin(a)), (0.0, 1.0, 0.0), (math.sin(a), 0.0, math.cos(a)),
                    (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5), 0, mat, mode="stone", jitter=jitter)

    def rope(self, mesh, a, b, sag=0.0, radius=0.02, steps=1):
        pts = []
        for i in range(steps + 1):
            t = i / steps
            pts.append([a[k] + (b[k] - a[k]) * t - (sag * 4.0 * t * (1.0 - t) if k == 1 else 0.0) for k in range(3)])
        for p, q in zip(pts, pts[1:]):
            mesh.log(p, q, radius, ROPE, sides=5, rings=2, wobble=0.0)

    def barrel(self, mesh, name, x, z, y=0.0, radius=0.29, height=0.82, mat=FRAME):
        for y0, y1, r in ((0.0, height * 0.3, radius * 0.93), (height * 0.3, height * 0.7, radius), (height * 0.7, height, radius * 0.93)):
            mesh.log((x, y + y0, z), (x, y + y1, z), r, mat, sides=10, rings=2, wobble=0.0)
        for h in (height * 0.22, height * 0.78):
            self.parts["Iron"].ring((x, y + h, z), radius * 0.97, 0.014, IRON, segs=10, sides=4)
        self.collider(name, (x - radius, y, z - radius), (x + radius, y + height, z + radius), block=0.15)

    def post(self, mesh, x, z, top, radius=0.055, mat=FRAME, bury=0.4):
        """An upright round post from under the ground to `top` (piece frame)."""
        mesh.log((x, self.gl(x, z) - bury, z), (x + self.rng.uniform(-0.02, 0.02), top, z + self.rng.uniform(-0.02, 0.02)), radius, mat, sides=7, rings=3, wobble=0.006)

    # -- the stage ---------------------------------------------------------------------------------
    def stage(self):
        rng = self.rng
        x0, x1, z0, z1 = STAGE
        cx, cz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        hx, hz = (x1 - x0) * 0.5, (z1 - z0) * 0.5
        self.piece("Stage", cx, cz, y=DECK_TOP)
        deck, timber, joists = self.parts["Deck"], self.parts["Timber"], self.parts["Joists"]
        for a, b in deck.rows(-hz, hz):                 # boards across the stage
            d = rng.uniform(0.0, 0.006)
            deck.box((-hx + rng.uniform(-0.05, 0.03), -0.05 - d, a + 0.004), (hx + rng.uniform(-0.03, 0.05), -d, b - 0.004), 0, WOOD)
        for x in (-hx + 0.4, 0.0, hx - 0.4):            # bearers along it, their north ends showing
            joists.box((x - 0.11, -0.3, -hz + 0.1), (x + 0.11, -0.055, hz + 0.45), 2, FRAME)
        for z in (-hz + 0.5, 0.0, hz - 0.3):            # cross sills on the rock and posts down to it under the outer bearers
            joists.box((-hx - 0.2, -0.52, z - 0.1), (hx + 0.2, -0.3, z + 0.1), 0, FRAME)
            for x in (-hx + 0.4, hx - 0.4):
                foot = self.gl(x, z)
                if foot < -0.7:
                    timber.log((x, foot - 0.3, z), (x, -0.5, z), 0.11, FRAME, sides=8, rings=3, wobble=0.008)
        for s in (-1, 1):                               # props from the rock's face up to the north overhang
            x = s * (hx - 0.4)
            foot = self.gl(x, hz - 1.6)
            timber.log((x, min(foot, -1.2) - 0.2, hz - 1.7), (x, -0.32, hz + 0.3), 0.08, FRAME, sides=7, rings=2, wobble=0.0)
        # a boarded face under the outer edges: it hides the last bare ground under the deck
        skirt = self.parts["Timber"]
        for a, b in skirt.rows(-hx, hx, 0.14):
            skirt.box((a + 0.004, -1.15 - rng.uniform(0.0, 0.3), hz + 0.0), (b - 0.004, -0.05, hz + 0.03), 1, WOOD)
        for s in (-1, 1):
            for a, b in skirt.rows(-hz + 0.2, hz, 0.14):
                skirt.box((s * hx - 0.015, -1.05 - rng.uniform(0.0, 0.3), a + 0.004), (s * hx + 0.015, -0.05, b - 0.004), 1, WOOD)
        # pole rails: west and east edges, and the north edge with the loading gap under the jib
        runs = [((-hx + 0.06, -hz + 0.3), (-hx + 0.06, hz - 0.06)), ((hx - 0.06, -hz + 0.3), (hx - 0.06, hz - 0.06)),
                ((-hx + 0.06, hz - 0.06), (-0.9, hz - 0.06)), ((0.9, hz - 0.06), (hx - 0.06, hz - 0.06))]
        for i, (a, b) in enumerate(runs):
            length = math.hypot(b[0] - a[0], b[1] - a[1])
            n = max(1, int(round(length / 1.4)))
            for k in range(n + 1):
                t = k / n
                x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
                timber.log((x, -0.3, z), (x, 1.05, z), 0.05, FRAME, sides=6, rings=2, wobble=0.0)
            for h in (0.55, 1.0):
                timber.log((a[0], h, a[1]), (b[0], h + rng.uniform(-0.02, 0.02), b[1]), 0.035, FRAME, sides=6, rings=3, wobble=0.008)
            self.collider("Rail_%d" % i, (min(a[0], b[0]) - 0.06, 0.0, min(a[1], b[1]) - 0.06), (max(a[0], b[0]) + 0.06, 1.1, max(a[1], b[1]) + 0.06))
        self.walk("Deck_Walk", (0.0, -0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        # the lip: boards from the deck's south edge down to the rock
        low = min(self.gl(x, -hz - 0.8) for x in (-1.5, -0.5, 0.5, 1.5)) - 0.02
        run = 0.8
        for a, b in deck.rows(-hx + 0.1, hx - 0.1):
            deck.box((a + 0.004, -0.045, -hz - run), (b - 0.004, 0.0, -hz + 0.02), 2, WOOD,
                     skew=lambda c: [c[0], c[1] + low * (-hz + 0.02 - c[2]) / (run + 0.02), c[2]])
        pitch = math.degrees(math.atan2(-low, run))
        self.walk("Lip_Walk", (0.0, low * 0.5 - 0.1, -hz - run * 0.5), (hx * 2.0 - 0.2, 0.2, math.hypot(run, low) + 0.1), euler=(-pitch, 0.0, 0.0))
        # what waits on the deck: dressed blocks at the south-east corner, the sled and rollers at the north-west
        goods, stone = self.parts["Goods"], self.parts["Stone"]
        for i, (bx, bz, n) in enumerate(((hx - 0.55, -hz + 0.75, 3), (hx - 0.5, -hz + 1.75, 2))):
            for k in range(n):
                self.block(stone, (bx + rng.uniform(-0.04, 0.04), 0.2 + 0.4 * k, bz + rng.uniform(-0.04, 0.04)), (0.8, 0.39, 0.55), yaw=rng.uniform(-6.0, 6.0))
            self.collider("Blocks_%d" % i, (bx - 0.45, 0.0, bz - 0.33), (bx + 0.45, 0.4 * n, bz + 0.33))
        sx, sz = -hx + 0.65, hz - 0.95
        for s in (-1, 1):                               # the sled: two runners, three boards, a block on it
            goods.box((sx + s * 0.32 - 0.05, 0.0, sz - 0.75), (sx + s * 0.32 + 0.05, 0.14, sz + 0.75), 2, FRAME)
        for z in (-0.5, 0.0, 0.5):
            goods.box((sx - 0.42, 0.14, sz + z - 0.09), (sx + 0.42, 0.18, sz + z + 0.09), 0, WOOD)
        self.block(stone, (sx, 0.18 + 0.2, sz - 0.05), (0.7, 0.4, 0.5), yaw=4.0)
        self.collider("Sled", (sx - 0.42, 0.0, sz - 0.75), (sx + 0.42, 0.58, sz + 0.75))
        for k in range(3):                              # rollers, at the north-east corner: the west lane stays clear
            z = hz - 1.0 + k * 0.28
            goods.log((hx - 1.5, 0.07, z), (hx - 0.3, 0.07, z + rng.uniform(-0.05, 0.05)), 0.07, FRAME, sides=7, rings=2, wobble=0.0)
        self.end_piece()
        self.anchor("stage", x0, x1, z0, z1, DECK_TOP)

    # -- the great crane ---------------------------------------------------------------------------
    def crane(self):
        rng = self.rng
        f = self.piece("Crane", CRANE[0], CRANE[1], y=DECK_TOP)
        t, rope, iron = self.parts["Timber"], self.parts["Rope"], self.parts["Iron"]
        fx = WHEEL_W * 0.5 + 0.4                        # the A-frames stand this far either side of the wheel's middle
        wz = -0.3                                       # the axle
        for s in (-1, 1):
            x = s * fx
            t.box((x - 0.1, 0.0, -1.55), (x + 0.1, 0.2, 1.95), 2, FRAME)                 # sill
            for foot in (-1.4, 0.8):                                                       # the A's two legs
                t.beam((x, 0.2, foot), (x, AXLE + 0.25, wz), 0.16, 0.18, FRAME, up=(1.0, 0.0, 0.0), extend=0.05)
            t.box((x - 0.07, 1.05, wz - 0.62), (x + 0.07, 1.21, wz + 0.62), 2, FRAME)      # collar
            t.box((x - 0.13, AXLE - 0.17, wz - 0.17), (x + 0.13, AXLE + 0.17, wz + 0.17), 0, FRAME)   # bearing block
        for z in (-1.55, 1.95):
            t.box((-fx - 0.12, 0.0, z - 0.1), (fx + 0.12, 0.2, z + 0.1), 0, FRAME)
        # the wheel: two rims of curved planks, treads between them, spokes, the axle and its rope drum
        n = 14
        seg = 2.0 * WHEEL_R * math.sin(math.pi / n) * 0.5 + 0.03
        for k in range(n):
            a = 2.0 * math.pi * (k + 0.5) / n
            radial, tangent = (0.0, math.cos(a), math.sin(a)), (0.0, -math.sin(a), math.cos(a))
            for s in (-1, 1):
                c = (s * (WHEEL_W * 0.5 - 0.03), AXLE + radial[1] * (WHEEL_R - 0.09), wz + radial[2] * (WHEEL_R - 0.09))
                t.framed(c, tangent, radial, (1.0, 0.0, 0.0), (seg, 0.09, 0.03), 0, WOOD)
            c = (0.0, AXLE + radial[1] * (WHEEL_R - 0.2), wz + radial[2] * (WHEEL_R - 0.2))
            t.framed(c, (1.0, 0.0, 0.0), radial, tangent, (WHEEL_W * 0.5 - 0.06, 0.016, 0.26), 0, WOOD)   # a tread
        for s in (-1, 1):
            for k in range(2):
                a = math.radians(24.0 + 90.0 * k)
                d = (0.0, math.cos(a), math.sin(a))
                x = s * (WHEEL_W * 0.5 - 0.1)
                t.beam((x, AXLE - d[1] * (WHEEL_R - 0.12), wz - d[2] * (WHEEL_R - 0.12)), (x, AXLE + d[1] * (WHEEL_R - 0.12), wz + d[2] * (WHEEL_R - 0.12)),
                       0.07, 0.1, FRAME, up=(1.0, 0.0, 0.0))
        t.log((-fx - 0.2, AXLE, wz), (fx + 0.75, AXLE, wz), 0.11, FRAME, sides=10, rings=2, wobble=0.0)
        rope.log((fx + 0.18, AXLE, wz), (fx + 0.68, AXLE, wz), 0.15, ROPE, sides=10, rings=2, wobble=0.0)   # the rope wound on the drum
        # the mast, its struts and guy ropes, the jib and its ties
        mz = 1.75
        t.box((-0.14, 0.2, mz - 0.14), (0.14, MAST_TOP, mz + 0.14), 1, FRAME)
        for s in (-1, 1):
            t.beam((s * fx, 0.2, mz + 0.1), (s * 0.1, 2.9, mz), 0.12, 0.14, FRAME, up=(0.0, 0.0, 1.0))
            self.rope(rope, (s * 0.12, MAST_TOP - 0.25, mz - 0.1), (s * (fx + 0.15), 0.25, -1.5), radius=0.018)
        tip = (0.0, JIB_TIP[0], JIB_TIP[1])
        heel = (0.0, 0.45, mz + 0.26)
        t.beam(heel, tip, 0.2, 0.22, FRAME, up=(0.0, 1.0, 0.0), extend=0.1)
        t.box((-0.2, 0.2, mz + 0.14), (0.2, 0.62, mz + 0.5), 0, FRAME)                    # the jib's step
        along = [tip[k] - heel[k] for k in range(3)]
        for frac, radius in ((0.55, 0.022), (0.97, 0.022)):                                # topping ropes from the mast head
            self.rope(rope, (0.0, MAST_TOP - 0.15, mz + 0.14), [heel[k] + along[k] * frac + (0.12 if k == 1 else 0.0) for k in range(3)], radius=radius)
        t.beam((0.0, 2.9, mz + 0.14), [heel[k] + along[k] * 0.36 for k in range(3)], 0.1, 0.12, FRAME, up=(0.0, 1.0, 0.0))   # a tie from the mast to the jib
        for y in (1.6, 3.6):                                                                 # iron straps on the mast
            iron.box((-0.155, y, mz - 0.155), (0.155, y + 0.07, mz + 0.155), 0, IRON, mode="iron")
        # the fall: from the drum over the mast head to the block at the jib's tip, then down to the load
        self.rope(rope, (fx + 0.45, AXLE + 0.14, wz), (0.08, MAST_TOP - 0.1, mz - 0.14), radius=0.022)
        self.rope(rope, (0.08, MAST_TOP - 0.1, mz + 0.14), (0.0, tip[1] - 0.05, tip[2] - 0.1), radius=0.022)
        block_y = tip[1] - 0.42
        t.box((-0.07, block_y - 0.16, tip[2] - 0.1), (0.07, block_y + 0.16, tip[2] + 0.1), 1, FRAME)
        iron.box((-0.08, block_y + 0.14, tip[2] - 0.02), (0.08, tip[1] - 0.1, tip[2] + 0.02), 1, IRON, mode="iron")
        wx, wzw = f.world(tip[0], tip[2])
        load_bottom = self.ground.at(wx, wzw) + LOAD_OVER_GROUND - DECK_TOP
        load = (0.9, 0.5, 0.6)
        self.rope(rope, (0.0, block_y - 0.16, tip[2]), (0.0, load_bottom + load[1] + 0.5, tip[2]), radius=0.022)
        for s in (-1, 1):                                                                    # the sling
            self.rope(rope, (0.0, load_bottom + load[1] + 0.5, tip[2]), (s * (load[0] * 0.5 - 0.12), load_bottom + load[1], tip[2]), radius=0.018)
            self.rope(rope, (s * (load[0] * 0.5 - 0.12), load_bottom + load[1] + 0.01, tip[2] - load[2] * 0.5 - 0.01),
                      (s * (load[0] * 0.5 - 0.12), load_bottom + load[1] + 0.01, tip[2] + load[2] * 0.5 + 0.01), radius=0.018)
        self.block(self.parts["Stone"], (0.0, load_bottom + load[1] * 0.5, tip[2]), load)
        self.collider("Load", (-load[0] * 0.5, load_bottom, tip[2] - load[2] * 0.5), (load[0] * 0.5, load_bottom + load[1], tip[2] + load[2] * 0.5))
        # the signal bell on the mast and the lantern under the jib
        t.box((-0.42, 3.0, mz - 0.03), (-0.14, 3.06, mz + 0.03), 0, FRAME)
        iron.log((-0.36, 2.76, mz), (-0.36, 2.98, mz), 0.085, IRON, sides=8, rings=2, wobble=0.0, v=(0.19, 0.21))
        hang = [heel[k] + along[k] * 0.3 for k in range(3)]
        self.lantern("Lantern_Jib", (hang[0], hang[1] - 0.2, hang[2]), (0.0, 0.0, 1.0))
        self.collider("Frame", (-fx - 0.12, 0.0, -1.6), (fx + 0.12, AXLE + WHEEL_R, 1.35), block=0.2)
        self.collider("Mast", (-0.3, 0.0, mz - 0.2), (0.3, 2.4, mz + 0.55), block=0.2)
        self.end_piece()
        self.anchor("craneTop", DECK_TOP + max(MAST_TOP, JIB_TIP[0] + 0.15))
        self.anchor("jibTip", wx, DECK_TOP + JIB_TIP[0], wzw)

    # -- the wall hoist ----------------------------------------------------------------------------
    def wall_hoist(self):
        f = self.piece("WallHoist", HOIST[0], HOIST[1], HOIST[2], y=HOIST_BASE)
        t, rope, iron = self.parts["Scenery"], self.parts["Rope"], self.parts["Iron"]
        t.box((-0.1, 0.0, 0.0), (0.1, HOIST_TOP, 0.2), 1, FRAME)                           # the post against the wall's face
        t.box((-0.09, HOIST_TOP - 0.42, -0.55), (0.09, HOIST_TOP - 0.22, HOIST_REACH + 0.15), 2, FRAME)   # the jib, over the parapet and out
        t.beam((0.0, HOIST_TOP - 2.1, 0.2), (0.0, HOIST_TOP - 0.42, 1.55), 0.12, 0.14, FRAME, up=(1.0, 0.0, 0.0))
        for y in (1.2, 3.4):
            iron.box((-0.14, y, -0.02), (0.14, y + 0.07, 0.23), 0, IRON, mode="iron")
        py = HOIST_TOP - 0.62
        t.box((-0.06, py - 0.14, HOIST_REACH - 0.09), (0.06, py + 0.14, HOIST_REACH + 0.09), 1, FRAME)
        wx, wz = f.world(0.0, HOIST_REACH)
        tub = self.ground.at(wx, wz) + 0.6 - HOIST_BASE                                      # the tub's bottom
        self.rope(rope, (0.0, py - 0.14, HOIST_REACH), (0.0, tub + 0.75, HOIST_REACH))
        for s in (-1, 1):
            self.rope(rope, (0.0, tub + 0.75, HOIST_REACH), (s * 0.24, tub + 0.42, HOIST_REACH), radius=0.015)
        for y0, y1, r in ((0.0, 0.2, 0.25), (0.2, 0.44, 0.28)):
            t.log((0.0, tub + y0, HOIST_REACH), (0.0, tub + y1, HOIST_REACH), r, FRAME, sides=10, rings=2, wobble=0.0)
        iron.ring((0.0, tub + 0.3, HOIST_REACH), 0.285, 0.012, IRON, segs=10, sides=4)
        # the hauling end: back over the jib, down the post to a cleat, the rest coiled on it
        self.rope(rope, (0.05, py + 0.1, HOIST_REACH - 0.1), (0.05, HOIST_TOP - 0.2, 0.3))
        self.rope(rope, (0.05, HOIST_TOP - 0.2, 0.3), (0.12, 3.9, 0.22))
        t.box((0.1, 3.82, 0.05), (0.3, 3.88, 0.15), 0, FRAME)
        rope.log((0.2, 3.5, 0.1), (0.2, 3.84, 0.1), 0.07, ROPE, sides=7, rings=2, wobble=0.0)
        self.end_piece()
        self.anchor("wallHoist", wx, HOIST_BASE + HOIST_TOP, wz)

    # -- the foot path -----------------------------------------------------------------------------
    def _along(self, line, step, skip_ends):
        """Points every `step` along a polyline: (x, z, direction x, direction z)."""
        out, carry = [], skip_ends
        total = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(line, line[1:]))
        done = 0.0
        for a, b in zip(line, line[1:]):
            length = math.hypot(b[0] - a[0], b[1] - a[1])
            d = ((b[0] - a[0]) / length, (b[1] - a[1]) / length)
            at = carry
            while at < length:
                if done + at <= total - skip_ends:
                    out.append((a[0] + d[0] * at, a[1] + d[1] * at, d[0], d[1]))
                at += step
            carry = at - length
            done += length
        return out

    def risers(self, name, line):
        rng = self.rng
        f = self.piece(name, line[0][0], line[0][1])
        mesh = self.parts["Risers"]
        for x, z, dx, dz in self._along(line, RISER_STEP, 1.1):
            half = rng.uniform(0.75, 0.95)
            skew = rng.uniform(-0.12, 0.12)
            r = rng.uniform(0.075, 0.095)
            ends = []
            for s in (-1, 1):
                ex, ez = x + s * (-dz * half + dx * skew), z + s * (dx * half + dz * skew)
                ends.append(f.local(ex, self.ground.at(ex, ez) - r + RISER_PROUD, ez))
            mesh.log(ends[0], ends[1], r, FRAME, sides=7, rings=2, wobble=0.0)
        self.end_piece()

    def rail(self):
        rng = self.rng
        pts = [(x - dz * RAIL_OFFSET, z + dx * RAIL_OFFSET) for x, z, dx, dz in self._along(PATH_UPPER[:4], 1.9, 0.9)]   # the downhill side
        f = self.piece("PathRail", pts[0][0], pts[0][1])
        t = self.parts["Timber"]
        tops = []
        for x, z in pts:
            g = self.ground.at(x, z)
            lx, ly, lz = f.local(x, g, z)
            t.log((lx, ly - 0.4, lz), (lx + rng.uniform(-0.02, 0.02), ly + RAIL_HEIGHT + 0.08, lz + rng.uniform(-0.02, 0.02)), 0.055, FRAME, sides=7, rings=3, wobble=0.006)
            tops.append((lx, ly, lz))
        for i, (a, b) in enumerate(zip(tops, tops[1:])):
            for h in (0.5, RAIL_HEIGHT - 0.03):
                t.log((a[0], a[1] + h, a[2]), (b[0], b[1] + h + rng.uniform(-0.02, 0.02), b[2]), 0.035, FRAME, sides=6, rings=3, wobble=0.008)
            d = [b[k] - a[k] for k in range(3)]
            length = math.sqrt(sum(c * c for c in d))
            euler = (-math.degrees(math.asin(d[1] / length)), math.degrees(math.atan2(d[0], d[2])), 0.0)
            mid = [(a[k] + b[k]) * 0.5 + (RAIL_HEIGHT * 0.5 if k == 1 else 0.0) for k in range(3)]
            self._piece["colliders"].append({"name": "Span_%d" % i, "group": "", "centre": [round(v, 4) for v in mid],
                                             "size": [0.12, RAIL_HEIGHT + 0.1, round(length, 4)], "euler": [round(v, 3) for v in euler]})
            self._piece["notWalkable"].append({"name": "Span_%d_Nav" % i, "group": "", "centre": [round(v, 4) for v in mid],
                                               "size": [0.4, 1.4, round(length, 4)], "euler": [round(v, 3) for v in euler]})
        self.end_piece()
        self.anchor("railFrom", pts[0][0], pts[0][1])
        self.anchor("railTo", pts[-1][0], pts[-1][1])
        # the lantern post by the rail, a little past its middle
        x, z = pts[len(pts) // 2 + 1]
        self.lantern_post("RailLantern", x + 0.25, z + 0.3, 2.1, 45.0)

    def lantern_post(self, name, x, z, height, yaw):
        self.piece(name, x, z, yaw)
        t = self.parts["Timber"]
        self.post(t, 0.0, 0.0, height, radius=0.06)
        t.box((-0.03, height - 0.22, 0.0), (0.03, height - 0.15, 0.52), 2, FRAME)
        t.beam((0.0, height - 0.6, 0.05), (0.0, height - 0.2, 0.4), 0.05, 0.05, FRAME, up=(1.0, 0.0, 0.0))
        self.lantern("Lantern", (0.0, height - 0.24, 0.45), (0.0, 0.0, 1.0))
        self.collider("Post", (-0.07, 0.0, -0.07), (0.07, height, 0.07), block=0.25)
        self.end_piece()

    def bend(self):
        rng = self.rng
        self.piece("Bench", BENCH[0], BENCH[1], BENCH[2])
        t = self.parts["Timber"]
        for s in (-1, 1):
            g = self.gl(s * 0.6, 0.0)
            t.log((s * 0.6, g - 0.15, 0.0), (s * 0.6, 0.42, 0.0), 0.15, FRAME, sides=9, rings=2, wobble=0.0)
        t.box((-0.87, 0.42, -0.17), (0.87, 0.5, 0.17), 0, WOOD)
        self.collider("Bench", (-0.87, 0.0, -0.17), (0.87, 0.5, 0.17), block=0.2)
        self.end_piece()

        self.piece("Cairn", CAIRN[0], CAIRN[1])
        stone = self.parts["Stone"]
        y, size = self.gl(0.0, 0.0) - 0.1, 0.85
        while size > 0.2:
            h = rng.uniform(0.15, 0.22)
            stone.stone((rng.uniform(-0.04, 0.04), y + h * 0.5, rng.uniform(-0.04, 0.04)), (size * rng.uniform(0.85, 1.0), h, size * rng.uniform(0.75, 0.95)))
            y += h * 0.92
            size *= rng.uniform(0.78, 0.88)
        self.collider("Cairn", (-0.4, 0.0, -0.4), (0.4, y, 0.4), block=0.15)
        self.anchor("cairnTop", y)
        self.end_piece()
        self.lantern_post("BendLantern", BEND_LANTERN[0], BEND_LANTERN[1], 2.3, -100.0)

    # -- by the postern ----------------------------------------------------------------------------
    def lean_to(self):
        rng = self.rng
        self.piece("LeanTo", LEAN_TO[0], LEAN_TO[1], LEAN_TO[2])
        t = self.parts["Timber"]
        x0, x1 = LEAN_TO_X
        back, front = 2.32, 1.98

        def roof(z):
            return back + (front - back) * z / LEAN_TO_DEPTH

        low = min(self.gl(x, z) for x in (x0, x1) for z in (0.1, LEAN_TO_DEPTH))
        for x in (x0 + 0.08, x1 - 0.08):
            for z in (0.09, LEAN_TO_DEPTH - 0.08):
                t.log((x, self.gl(x, z) - 0.35, z), (x, roof(z) - 0.1, z), 0.07, FRAME, sides=7, rings=3, wobble=0.006)
        for z in (0.09, LEAN_TO_DEPTH - 0.08):                                              # plates
            t.box((x0 - 0.1, roof(z) - 0.1, z - 0.06), (x1 + 0.1, roof(z), z + 0.06), 0, FRAME)
        for a, b in t.rows(x0 - 0.15, x1 + 0.2):                                             # roof boards down the slope
            d = rng.uniform(0.0, 0.008)
            end = LEAN_TO_DEPTH + 0.25 + rng.uniform(-0.06, 0.06)
            t.box((a + 0.004, d, -0.02), (b - 0.004, 0.035 + d, end), 2, WOOD, skew=lambda c: [c[0], c[1] + roof(c[2]), c[2]])
        for a, b in t.rows(0.14, LEAN_TO_DEPTH - 0.12, 0.14):                                # the east side, boarded
            t.box((x1 - 0.1, low - 0.05, a + 0.004), (x1 - 0.07, 1.0, b - 0.004), 1, WOOD,
                  skew=lambda c: [c[0], roof(c[2]) - 0.1 if c[1] > 0.5 else c[1], c[2]])
        for s in (-0.35, 0.45):                                                              # the sentry's bench
            t.log((s, self.gl(s, 0.35) - 0.1, 0.35), (s, 0.4, 0.35), 0.11, FRAME, sides=8, rings=2, wobble=0.0)
        t.box((-0.6, 0.4, 0.2), (0.7, 0.46, 0.5), 0, WOOD)
        self.collider("Side", (x1 - 0.12, low, 0.05), (x1 - 0.02, back, LEAN_TO_DEPTH), block=None)
        self.collider("Bench", (-0.6, low, 0.2), (0.7, 0.46, 0.5))
        for i, x in enumerate((x0 + 0.08, x1 - 0.08)):
            self.collider("Post_%d" % i, (x - 0.08, low, LEAN_TO_DEPTH - 0.16), (x + 0.08, front, LEAN_TO_DEPTH))
        self.box_at("Floor", ((x0 + x1) * 0.5, 0.8, LEAN_TO_DEPTH * 0.5), (x1 - x0, 1.6, LEAN_TO_DEPTH), block=0.1, solid=False)
        self.anchor("leanToHead", front - 0.1)
        self.end_piece()

        self.piece("Brazier", BRAZIER[0], BRAZIER[1])
        iron, coal = self.parts["Iron"], self.parts["Goods"]
        for k in range(3):
            a = 2.0 * math.pi * k / 3
            iron.log((0.3 * math.cos(a), self.gl(0.3 * math.cos(a), 0.3 * math.sin(a)) - 0.05, 0.3 * math.sin(a)), (0.16 * math.cos(a), 0.5, 0.16 * math.sin(a)),
                     0.016, IRON, sides=5, rings=2, wobble=0.0, v=(0.19, 0.21))
        for y in (0.5, 0.66, 0.8):
            iron.ring((0.0, y, 0.0), 0.24, 0.014, IRON, segs=10, sides=4)
        for k in range(8):
            a = 2.0 * math.pi * k / 8
            iron.log((0.24 * math.cos(a), 0.5, 0.24 * math.sin(a)), (0.25 * math.cos(a), 0.82, 0.25 * math.sin(a)), 0.011, IRON, sides=4, rings=2, wobble=0.0, v=(0.19, 0.21))
        iron.box((-0.2, 0.49, -0.2), (0.2, 0.505, 0.2), 0, IRON, mode="iron")
        for k in range(7):
            a, r = rng.uniform(0.0, 6.28), rng.uniform(0.0, 0.15)
            coal.framed((r * math.cos(a), 0.56 + rng.uniform(0.0, 0.1), r * math.sin(a)), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0),
                        (rng.uniform(0.04, 0.07), rng.uniform(0.03, 0.05), rng.uniform(0.04, 0.07)), 0, TAR, jitter=0.25)
        self.light("Fire", (0.0, 0.95, 0.0))
        self.collider("Basket", (-0.27, 0.0, -0.27), (0.27, 0.85, 0.27), block=0.2)
        self.end_piece()

        self.piece("LimeCorner", LIME[0], LIME[1], LIME[2])
        g = self.parts["Goods"]
        self.barrel(g, "Barrel_0", -0.75, 0.34, y=self.gl(-0.75, 0.34) - 0.03)
        self.barrel(g, "Barrel_1", -0.15, 0.32, y=self.gl(-0.15, 0.32) - 0.03, radius=0.27, height=0.78)
        ty = self.gl(0.42, 0.42) - 0.03                                                      # the mortar tub
        g.log((0.42, ty, 0.42), (0.42, ty + 0.32, 0.42), 0.36, FRAME, sides=10, rings=2, wobble=0.0)
        self.parts["Iron"].ring((0.42, ty + 0.2, 0.42), 0.365, 0.012, IRON, segs=10, sides=4)
        self.collider("Tub", (0.06, ty, 0.06), (0.78, ty + 0.32, 0.78), block=0.15)
        cx, cz = -1.0, 0.9                                                                  # a tarp over sacks
        gy = self.gl(cx, cz)
        grid = []
        for r in range(5):
            row = []
            for c in range(5):
                u, v = r / 4.0 - 0.5, c / 4.0 - 0.5
                h = 0.5 * max(0.0, 1.0 - (u * u + v * v) * 3.2) + rng.uniform(-0.03, 0.03)
                row.append((cx + u * 0.8, gy + 0.02 + h * 0.8, cz + v * 0.6))
            grid.append(row)
        self.parts["Cloth"].sheet(grid, TARP)
        self.collider("Sacks", (cx - 0.32, gy, cz - 0.24), (cx + 0.32, gy + 0.36, cz + 0.24), block=0.15)
        self.end_piece()

    # -- the yard ----------------------------------------------------------------------------------
    def drop_zone(self):
        rng = self.rng
        f = self.piece("DropZone", DROP[0], DROP[1])
        t, stone, rope = self.parts["Timber"], self.parts["Stone"], self.parts["Rope"]
        for z in (-0.55, 0.0, 0.55):                                                         # bearers under the load
            a, b = (-1.25, self.gl(-1.25, z) + 0.09, z), (1.25, self.gl(1.25, z) + 0.09, z + rng.uniform(-0.06, 0.06))
            t.beam(a, b, 0.2, 0.18, FRAME)
        for i, (x, z, n, yaw) in enumerate(((2.9, 1.3, 2, 12.0), (3.9, 1.0, 1, -20.0), (3.2, 2.3, 1, 70.0))):   # waiting blocks
            g = self.gl(x, z)
            for k in range(n):
                self.block(stone, (x, g + 0.2 + 0.4 * k, z), (0.85, 0.4, 0.55), yaw=yaw + rng.uniform(-5.0, 5.0))
            self.collider("Blocks_%d" % i, (x - 0.45, g, z - 0.4), (x + 0.45, g + 0.4 * n, z + 0.4), block=0.15)
        x, z = -1.9, 0.6                                                                     # the cracked block: two halves
        g = self.gl(x, z)
        self.block(stone, (x - 0.24, g + 0.19, z), (0.42, 0.4, 0.55), yaw=-8.0, jitter=0.05)
        self.block(stone, (x + 0.27, g + 0.17, z + 0.06), (0.4, 0.4, 0.55), yaw=9.0, jitter=0.05)
        self.collider("Cracked", (x - 0.5, g, z - 0.3), (x + 0.5, g + 0.4, z + 0.35), block=0.15)
        for k in range(16):                                                                  # spalls under the jib
            a, r = rng.uniform(0.0, 6.28), rng.uniform(0.6, 3.0)
            sx, sz = r * math.cos(a), r * math.sin(a) * 0.7 - 0.3
            s = rng.uniform(0.08, 0.24)
            stone.stone((sx, self.gl(sx, sz) + s * 0.2, sz), (s * rng.uniform(1.0, 1.6), s * 0.5, s))
        rope.ring((1.9, self.gl(1.9, -0.9) + 0.04, -0.9), 0.3, 0.03, ROPE, segs=10, sides=5)   # a coil
        rope.ring((1.9, self.gl(1.9, -0.9) + 0.09, -0.9), 0.24, 0.03, ROPE, segs=10, sides=5)
        line = ((-2.6, 2.4), (-1.0, 2.75), (0.7, 2.95), (2.3, 3.0))                          # the rope on short posts, north of it
        heads = []
        for i, (x, z) in enumerate(line):
            g = self.gl(x, z)
            t.log((x, g - 0.35, z), (x, g + 0.95, z), 0.05, FRAME, sides=6, rings=2, wobble=0.0)
            heads.append((x, g + 0.85, z))
            self.collider("Post_%d" % i, (x - 0.06, g, z - 0.06), (x + 0.06, g + 0.95, z + 0.06))
        for a, b in zip(heads, heads[1:]):
            self.rope(rope, a, b, sag=0.14, radius=0.016, steps=4)
        self.box_at("Line", ((line[0][0] + line[-1][0]) * 0.5, self.gl(0.0, 2.8) + 0.6, 2.75), (line[-1][0] - line[0][0], 1.2, 0.3), euler=(0.0, -7.0, 0.0), block=0.0, solid=False)
        self.end_piece()
        self.anchor("dropZone", DROP[0], DROP[1])

    def against_the_rock(self):
        rng = self.rng
        (fx, fz), (hx, hz), rise = PROPS[1]
        f = self.piece("RockProps", fx, fz)
        t = self.parts["Scenery"]
        for (ax, az), (bx, bz), up in PROPS:
            g = self.ground.at(ax, az)
            a, b = f.local(ax, g - 0.3, az), f.local(bx, g + up, bz)
            t.log(a, b, 0.09, FRAME, sides=7, rings=3, wobble=0.01)
            d = norm([b[k] - a[k] for k in range(3)])
            side = norm(cross(d, (0.0, 1.0, 0.0)))
            t.framed(b, side, norm(cross(side, d)), d, (0.45, 0.16, 0.035), 0, WOOD)        # the head plank against the rock
        self.end_piece()

        (fx, fz), (hx, hz), rise = LADDER
        f = self.piece("Ladder", fx, fz)
        t = self.parts["Scenery"]
        g = self.ground.at(fx, fz)
        a, b = f.local(fx, g - 0.1, fz), f.local(hx, g + rise, hz)
        d = [b[k] - a[k] for k in range(3)]
        side = norm(cross(norm(d), (0.0, 1.0, 0.0)))
        for s in (-1, 1):
            t.log([a[k] + side[k] * s * 0.22 for k in range(3)], [b[k] + side[k] * s * 0.2 for k in range(3)], 0.04, FRAME, sides=6, rings=3, wobble=0.008)
        length = math.sqrt(sum(c * c for c in d))
        n = int(length / 0.3)
        for i in range(1, n):
            p = [a[k] + d[k] * i / n for k in range(3)]
            t.log([p[k] - side[k] * 0.25 for k in range(3)], [p[k] + side[k] * 0.25 for k in range(3)], 0.022, FRAME, sides=5, rings=2, wobble=0.0)
        self.end_piece()

    # -- the cliff ---------------------------------------------------------------------------------
    def cliff(self, ground_path):
        rocks = _CLIFF["plan"](ground_path) + _CLIFF["foot"](ground_path)
        groups = {}
        for r in rocks:
            groups.setdefault(r["group"], []).append(r)
        for name in sorted(groups):
            listed = groups[name]
            cx, cy, cz = (sum(r["position"][k] for r in listed) / len(listed) for k in range(3))
            self.piece(name, round(cx, 2), round(cz, 2), y=round(cy, 2))
            for r in listed:
                self._piece["rocks"].append({"kit": r["kit"], "position": [round(r["position"][k] - self.f.o[k], 3) for k in range(3)],
                                             "rotation": r["rotation"], "scale": r["scale"]})
            self.end_piece()
        return sum(_CLIFF["KIT"][r["kit"]][3] for r in rocks), len(rocks)

    def build(self, ground_path):
        self.stage()
        self.crane()
        self.wall_hoist()
        self.risers("Risers_Lower", PATH_LOWER)
        self.risers("Risers_Upper", PATH_UPPER[:4])
        self.rail()
        self.bend()
        self.lean_to()
        self.drop_zone()
        self.against_the_rock()
        self.rock_triangles, self.rock_count = self.cliff(ground_path)
        self.anchors["path"] = [[round(c, 3) for c in p] for p in PATH_LOWER + PATH_UPPER + PATH_STAGE]
        self.anchor("parapetTop", PARAPET_TOP)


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


def main():
    out = os.path.dirname(_HERE)
    ground_path = os.path.join(_HERE, "fort_side_ground.json")
    site = Site(_CLIFF["Ground"](ground_path))
    site.build(ground_path)

    name = "FortSideEntrance"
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
            listed.append({"object": obj, "part": part, "nav": NAV[part]})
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
    mats = own_materials(list(materials()))
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "triangles": triangles, "total": sum(triangles.values()), "rockTriangles": site.rock_triangles,
             "rockCount": site.rock_count, "pieces": list(site.pieces.values()), "anchors": site.anchors}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(site.pieces), "model": parts["total"], "rocks": site.rock_triangles}


if __name__ == "__main__":
    result = main()
    print("fort side entrance:", result)
