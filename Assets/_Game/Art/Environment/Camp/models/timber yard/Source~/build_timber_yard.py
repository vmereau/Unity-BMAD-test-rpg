"""Area 1 timber yard and sick house: the raised saw stage under the bank, the carpenters' shop on the wood road, the drying
shed along the lane, the sick house with its porch and treatment room, the dead-house behind it, and the yard's pieces.

Run in Blender (5.x):  blender -b -P build_timber_yard.py [-- <another output folder>]
or from a session:      runpy.run_path(r"...\\build_timber_yard.py", run_name="timber_yard_run")["main"]()

Reads   timber_yard_ground.json (Tools/World/Capture Timber Yard Ground: the terrain's heights under the plot).
Writes  ../TimberYard.fbx, ../TimberYard.json (pieces with their colliders, walk surfaces, Not Walkable volumes, lamps,
        lights and kit rocks; the anchors TimberYardBuilder and the tests read) and TimberYard.blend (the built objects
        only: this script is the source).

The helpers come from the garrison's script, loaded as a library, which loads the forge's, the Stoneworks', the fishery's
and the warehouse's (Camp/CLAUDE.md -> One wood, by construction). The Ga_* slots are the garrison's, the Ty_* slots this
model's own (TimberYardBuilder.Slots).

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z), the layout's `timber-yard`. Every piece
is modelled round its own origin: a building's on its floor, the rest on the captured ground. Sizes the game depends on
are the constants of the first block (TIMBER_YARD_CONCEPTS.md -> Build brief).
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
OWN_SLOTS = (("Ty_Wool", (0.3, 0.28, 0.26, 1.0)), ("Ty_Sawdust", (0.72, 0.58, 0.38, 1.0)), ("Ty_Clay", (0.45, 0.3, 0.22, 1.0)))
WOOL, SAWDUST, CLAY = range(15, 18)
_DRESSING = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
Room = _DRESSING["Room"]

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
CENTRE = (-39.0, -3.0)                # the layout's timber-yard: the prefab's origin
DOOR_HEAD = 2.15

STAGE = (-49.25, -2.2)
STAGE_HALF = (3.25, 2.8)
DECK_WORLD = 2.6                      # the deck's height in the world: a little over the road beside it
SLOT = (-2.35, 2.05, -0.2, 0.5)       # the saw's slot in the deck
STAGE_ROOF = (3.6, 5.42, 0.1164)      # its high (east) edge, height in the world, fall to the west
STAGE_STEPS = (1.45, 2.75, 8)         # x, x, risers

SKID_X = (-0.05, 2.35)                # the two skids, in the stage's x
SHOP = (-38.9, -1.25, 0.55)           # x, z, floor
SHOP_HALF = (5.1, 2.75)
SHOP_WALL, SHOP_PEAK, SHOP_TAN = 2.8, 5.05, 0.782
TOOL_ROOM = -0.7                      # everything west of this is the closed tool room
TOOL_FLOOR = 0.13                     # over the bay's floor: the ground rises to the west
TOOL_DOOR = (-0.35, 0.75)             # z, z in the partition
YARD_DOOR = (0.5, 1.7)                # x, x in the south wall

SHED = (-34.65, -10.95)
SHED_HALF = (2.35, 3.25)
SHED_TOP, SHED_PEAK, SHED_TAN = 2.65, 4.25, 0.638

SICK = (-42.5, -15.3, 0.85)
SICK_HALF = (4.0, 3.0)
SICK_WALL, SICK_PEAK, SICK_TAN = 2.7, 4.9, 0.7
WARD_DOOR = (-0.1, 1.1)               # x, x in the north wall
WARD_WINDOW = (1.9, 2.9, 0.9, 1.8)
PARTITION = -0.8                      # the treatment room is west of it
ROOM_DOOR = (-0.3, 0.8)               # z, z in the partition
BACK_DOOR = (-2.4, -1.3)              # z, z in the west wall
PORCH = (4.8, 4.7)                    # deck edge, post line
PORCH_POSTS = (-3.85, -1.2, 1.4, 3.85)
STEP_EAST = 3.95                      # the porch step runs on to the east end: the ground falls 0.54 m below the deck there

DEAD = (-47.5, -21.5)
DEAD_HALF = (1.6, 2.3)
DEAD_ROOF = (-2.0, 2.92, 0.17)        # its high (west) edge, height, fall to the east
DEAD_DOOR = (-0.8, 0.8, 2.2)

BEAM, BLOCK = (-43.1, -7.9), (-43.6, -6.2)
SEAT_LOG = (-40.6, -5.0, 90.0)        # the scene's own log seat, along the shop's back wall

SICK_DRAWS = 4071                      # random numbers the first furniture took: the pieces after it keep their shape

# The restricted ground: area, name, piece whose frame it is in, x, x, y, y, z, z.
TREATMENT, TOOLS = "RA_SickHouseTreatment", "RA_CarpentersToolRoom"
RESTRICTED = (
    (TREATMENT, "Room", "SickHouse", (-3.85, -0.9, -0.3, 2.7, -2.85, 2.85)),
    (TOOLS, "Room", "CarpentersShop", (-4.95, -0.8, -0.2, 2.8, -2.6, 2.6)),
)

# Kit rocks at the bank's foot: kit, world x, z, how far its middle is over the ground, scale, yaw, tilt.
ROCKS = (
    ("SM_Rock_08", -53.85, -7.0, -0.05, 0.42, 65.0, 8.0),
    ("SM_Rock_09", -53.7, -5.7, 0.0, 0.3, 200.0, -10.0),
    ("SM_Rock_07", -52.1, -15.3, 0.0, 0.34, 20.0, 12.0),
    ("SM_Rock_08", -51.35, -17.3, -0.05, 0.36, 130.0, -6.0),
    ("SM_Rock_09", -50.15, -20.2, 0.0, 0.4, 310.0, 9.0),
    ("SM_Rock_07", -50.55, -18.8, -0.05, 0.22, 95.0, 0.0),
)

NOT_WALKABLE = ("Roof", "Props", "Furniture", "Logs")
IGNORED = ("Iron", "Rope", "Straw", "Coal", "Cloth", "Under", "Sawdust", "Chips", "Marks", "Hang")   # the rest is baked as it is


SiteDressing, IN = _DRESSING["bind"](first=18, centre=CENTRE, lib=_GARRISON)


# Night lights that need no mesh: a flame over a candle dish of the goods, or a kit lantern hung from a beam (piece, list, name, point in
# the piece's frame). In step with the goods: a candle that moves takes its light along.
NIGHT_LIGHTS = (
    ("SickHouse", "lights", "TreatmentCandle", (-2.66, 1.11, 0.08)),
)


class TimberYard(SiteDressing, Garrison):
    def __init__(self, seed=37):
        Stoneworks.__init__(self, seed)
        self.containers, self.split = [], {}
        self.g = Ground(os.path.join(_HERE, "timber_yard_ground.json"))
        self.rocks = []

    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "ladders": [], "lamps": [],
                   "rocks": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    # -- shapes this yard adds ---------------------------------------------------------------------
    def trunk(self, m, a, b, r, sides=9, rings=5, wobble=0.012, bark=LOG):
        """A felled log: bark round it, both ends cut pale."""
        m.log(a, b, r, bark, sides=sides, rings=rings, wobble=wobble)
        m.mats[-1] = m.mats[-2] = TIP

    def half_log(self, m, x0, x1, y, z, r, top):
        """A log along x with its upper side sawn flat at `top` over its middle: bark below, pale wood on the cut and the ends."""
        n, start = 9, math.asin(top / r)
        sweep = math.pi + 2.0 * start
        ring = lambda x, k: (x, y + r * math.sin(start - sweep * k / n), z + r * math.cos(start - sweep * k / n))
        xs = [x0 + (x1 - x0) * i / 4.0 for i in range(5)]
        base = len(m.verts)
        for x in xs:
            m.verts.extend(to_blender(ring(x, k)) for k in range(n + 1))
        mid = to_blender(((x0 + x1) * 0.5, y, z))
        shift = self.rng.random()

        def add(idx, uv, mat, smooth, away):
            p = [m.verts[i] for i in idx[:3]]
            u, v = [p[1][i] - p[0][i] for i in range(3)], [p[2][i] - p[0][i] for i in range(3)]
            nrm = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
            if sum(nrm[i] * (p[0][i] - away[i]) for i in range(3)) < 0.0:
                idx, uv = idx[::-1], uv[::-1]
            m.faces.append(idx)
            m.uvs.append(uv)
            m.mats.append(mat)
            m.smooth.append(smooth)
        for i in range(4):
            a, b = base + i * (n + 1), base + (i + 1) * (n + 1)
            u0, u1 = shift + (xs[i] - x0) / 1.6, shift + (xs[i + 1] - x0) / 1.6
            for k in range(n):
                v0, v1 = 0.3 + 0.2 * k / n, 0.3 + 0.2 * (k + 1) / n
                add([a + k, a + k + 1, b + k + 1, b + k], [(u0, v0), (u0, v1), (u1, v1), (u1, v0)], LOG, True, mid)
            add([a, b, b + n, a + n], [(u0, 0.32), (u1, 0.32), (u1, 0.44), (u0, 0.44)], TIP, False, mid)
        for i in (0, 4):
            idx = [base + i * (n + 1) + k for k in range(n + 1)]
            add(idx, [(0.5 + 0.1 * math.cos(k), 0.38 + 0.05 * math.sin(k)) for k in range(n + 1)], TIP, False, mid)

    def mound(self, m, x, z, rx, rz, h, mat, rings=6, sides=16, level=None):
        """A soft heap lying on the ground (or on `level`), its foot running out thin and ragged."""
        rng = self.rng
        lift = self.gl if level is None else (lambda px, pz: level)
        ragged = [rng.uniform(0.82, 1.14) for _ in range(sides)]
        ragged = [(ragged[k - 1] + ragged[k] * 2.0 + ragged[(k + 1) % sides]) * 0.25 for k in range(sides)]
        base = len(m.verts)
        m.verts.append(to_blender((x, lift(x, z) + h, z)))
        for i in range(1, rings + 1):
            t = i / rings
            for k in range(sides):
                a = 2.0 * math.pi * k / sides
                r = t * ragged[k]
                px, pz = x + rx * r * math.cos(a), z + rz * r * math.sin(a)
                y = lift(px, pz) + (h * (1.0 - t) ** 1.7 * rng.uniform(0.85, 1.12) + 0.014 * (1.0 - t) - (0.03 if i == rings else 0.0))
                m.verts.append(to_blender((px, y, pz)))

        def add(idx):
            p = [m.verts[i] for i in idx[:3]]
            if (p[1][0] - p[0][0]) * (p[2][1] - p[0][1]) - (p[1][1] - p[0][1]) * (p[2][0] - p[0][0]) < 0.0:
                idx = idx[::-1]
            m.faces.append(idx)
            m.uvs.append([(m.verts[i][0] / 1.3, m.verts[i][1] / 1.3) for i in idx])
            m.mats.append(mat)
            m.smooth.append(True)
        at = lambda i, k: base + 1 + (i - 1) * sides + k % sides
        for k in range(sides):
            add([base, at(1, k), at(1, k + 1)])
            for i in range(1, rings):
                add([at(i, k), at(i, k + 1), at(i + 1, k + 1), at(i + 1, k)])

    def slips(self, m, x, z, rx, rz, count, level=None, size=(0.09, 0.2)):
        """Hewn chips: thin pale slips lying where they fell, thicker toward the middle."""
        rng = self.rng
        for _ in range(count):
            a, r = rng.uniform(0.0, 2.0 * math.pi), rng.random() ** 0.8
            px, pz = x + rx * r * math.cos(a), z + rz * r * math.sin(a)
            y = (self.gl(px, pz) if level is None else level) + 0.012 + 0.06 * (1.0 - r) * rng.random()
            f = Frame((px, y, pz), rng.uniform(0.0, 360.0), rng.uniform(-14.0, 14.0), rng.uniform(-14.0, 14.0))
            f.box(m, (-rng.uniform(*size) * 0.5, -0.006, -rng.uniform(0.02, 0.05)), (rng.uniform(*size) * 0.5, 0.006, rng.uniform(0.02, 0.05)), 0,
                  TIP if rng.random() < 0.7 else PALE, skip=((1, 0),))

    def strap(self, m, x, y, z, half, h=0.07):
        """An iron strap round a squared post."""
        e = half + 0.012
        for s in (-1, 1):
            m.box((x - e, y, z + s * half - 0.012), (x + e, y + h, z + s * half + 0.012), 0, IRON, mode="iron", skip=((2, 0 if s > 0 else 1),))
            m.box((x + s * half - 0.012, y, z - half), (x + s * half + 0.012, y + h, z + half), 2, IRON, mode="iron", skip=((0, 0 if s > 0 else 1),))

    def cot(self, name, x, z, along_z, pillow, made=True):
        """A low plank cot with a straw mattress under one wool blanket; `pillow`: which end (-1 / +1) the head is."""
        furn, straw, cloth, rng = self.m("Furniture"), self.m("Straw"), self.m("Cloth"), self.rng
        P = (lambda s, y, d: (x + d, y, z + s)) if along_z else (lambda s, y, d: (x + s, y, z + d))
        L, W, run = 0.95, 0.42, 2 if along_z else 0
        for s in (-L + 0.07, L - 0.07):
            for d in (-W + 0.05, W - 0.05):
                furn.box(P(s - 0.05, 0.0, d - 0.05), P(s + 0.05, 0.26, d + 0.05), 1, FRAME, skip=((1, 0),))
        for d in (-W, W):
            furn.box(P(-L, 0.18, d - 0.025), P(L, 0.36, d + 0.025), run, WOOD)
        for s in (-L, L):
            furn.box(P(s - 0.025, 0.18, -W), P(s + 0.025, 0.36, W), 2 - run, WOOD)
        # the mattress: a sack of straw, its strands along the cot
        rows = [(-L + 0.03, 0.2), (-L + 0.1, 0.42), (-0.3, 0.45), (0.35, 0.44), (L - 0.1, 0.42), (L - 0.03, 0.2)]
        grid = [[P(s, h + (0.0 if abs(d) < 0.9 else -0.07) + rng.uniform(-0.012, 0.012), d * (W - 0.03)) for d in (-1.0, -0.6, 0.0, 0.6, 1.0)] for s, h in rows]
        start = len(straw.uvs)
        straw.sheet(grid, STRAW)
        fold = lambda t: 0.38 + 0.58 * abs(((t / 0.58) % 2.0) - 1.0)      # the hay texture's lowest third is empty
        straw.uvs[start:] = [[(u * 1.2, fold(v * 1.2)) for u, v in uv] for uv in straw.uvs[start:]]
        # the pillow, and the blanket over the rest, hanging a little over each side
        cloth.framed(P(pillow * (L - 0.2), 0.49, 0.0), *((((0, 0, 1), (0, 1, 0), (1, 0, 0)) if along_z else ((1, 0, 0), (0, 1, 0), (0, 0, 1)))), (0.14, 0.045, 0.27), 0, LINEN,
                     mode="stone", jitter=0.07)
        lo, hi = (-L - 0.01, 0.42) if made else (-0.75, 0.3)
        grid = []
        for i in range(5):
            s = -pillow * (lo + (hi - lo) * i / 4.0) * -1.0
            s = pillow * (lo + (hi - lo) * i / 4.0)
            row = []
            for d, y in ((-1.16, 0.3), (-1.04, 0.45), (-0.45, 0.49), (0.3, 0.485), (1.04, 0.45), (1.16, 0.27)):
                row.append(P(s + rng.uniform(-0.02, 0.02), y + rng.uniform(-0.012, 0.014) - (0.05 if i == 0 and abs(d) < 1.1 else 0.0), d * W))
            grid.append(row)
        cloth.sheet(grid, WOOL)
        self.solid(name, P(-L, 0.0, -W - 0.02), P(L, 0.5, W + 0.02), block=0.05)

    def coffin(self, m, x, y, z, along_z=True, length=2.1, mat=TIP, yaw=0.0, turn=False):
        """A plain plank coffin with its lid on, widest at the shoulders. Its foot is toward + of its length."""
        L, h = length * 0.5, 0.36
        f = Frame((x, y, z), (90.0 if along_z else 0.0) + (180.0 if turn else 0.0) + yaw)
        shoulder = -L + length * 0.28
        for s0, s1, w0, w1 in ((-L, shoulder, 0.2, 0.31), (shoulder, L, 0.31, 0.19)):
            for part, lo, hi, grow in ((0, 0.0, h, 0.0), (1, h, h + 0.035, 0.022)):
                wa, wb = w0 + grow, w1 + grow
                a, b = s0 - (grow if s0 == -L else 0.0), s1 + (grow if s1 == L else 0.0)
                mid = ((a + b) * 0.5, (lo + hi) * 0.5, 0.0)
                corners, local = [], []
                for i in range(8):
                    px = b if i & 1 else a
                    py = hi if i & 2 else lo
                    pz = (wb if i & 1 else wa) * (1 if i & 4 else -1)
                    local.append([px - mid[0], py - mid[1], pz])
                    corners.append(f.pt(px, py, pz))
                hidden = ((0, 1),) if s0 == -L else ((0, 0),)
                m.hexa(corners, local, 0, mat if part == 0 else (PALE if mat == TIP else mat), hidden + (((1, 0),) if part == 0 else ()))
        for s in (-L + 0.3, L - 0.35):                                    # two battens across the lid
            f.box(m, (s - 0.04, h + 0.035, -0.19), (s + 0.04, h + 0.055, 0.19), 2, WOOD, skip=((1, 0),))
        return h + 0.055

    def crutch(self, m, a, b, mat=WOOD):
        """A crutch from its foot `a` to its padded top `b`, leaning in the plane of a wall along x."""
        d = norm([b[i] - a[i] for i in range(3)])
        fork = [a[i] + (b[i] - a[i]) * 0.55 for i in range(3)]
        m.log(a, fork, 0.017, mat, sides=6, rings=2, wobble=0.0)
        for s in (-1, 1):
            m.log(fork, (b[0] + s * 0.075, b[1], b[2]), 0.013, mat, sides=5, rings=2, wobble=0.0)
        m.box((b[0] - 0.12, b[1] - 0.01, b[2] - 0.025), (b[0] + 0.12, b[1] + 0.03, b[2] + 0.025), 0, FRAME)
        g = [a[i] + d[i] * 0.98 for i in range(3)]
        m.box((g[0] - 0.05, g[1] - 0.012, g[2] - 0.014), (g[0] + 0.05, g[1] + 0.012, g[2] + 0.014), 0, mat)

    def trestle(self, m, x, z, top, spread=0.3, half=0.3, foot=None, along_x=True):
        """An A-legged trestle whose bar lies across z (the load runs along x)."""
        foot = foot or (lambda px, pz: 0.0)
        for s in (-1, 1):
            for t in (-1, 1):
                a = (x + t * spread * 0.45, foot(x, z + s * half) - 0.03, z + s * (half + 0.1))
                m.beam(a, (x, top - 0.05, z + s * (half - 0.12)), 0.075, 0.075, FRAME)
        m.box((x - 0.06, top - 0.11, z - half), (x + 0.06, top, z + half), 2, FRAME)

    def boarded(self, part, x0, x1, z0, z1, top, tone, thick=0.05):
        """Floorboards along x whose wood is chosen by `tone(x, z)`: worn pale where people walk, dark along the walls."""
        m, rng = self.m(part), self.rng
        for r0, r1 in m.rows(z0, z1, 0.175):
            for a, b in m.pieces(x0, x1, 1.6, 2.6):
                y = top + rng.uniform(-0.006, 0.0)
                m.box((a + 0.003, top - thick, r0 + 0.003), (b - 0.003, y, r1 - 0.003), 0, tone((a + b) * 0.5, (r0 + r1) * 0.5), skip=((1, 0),))

    # -- the saw stage -----------------------------------------------------------------------------
    def saw_stage(self):
        rng = self.rng
        self.piece("SawStage", *STAGE)
        frame, under, iron, logs, props = (self.m(n) for n in ("Frame", "Under", "Iron", "Logs", "Props"))
        d = round(DECK_WORLD - self._w[1], 4)
        hx, hz = STAGE_HALF
        s0, s1, t0, t1 = SLOT
        px, z_s, z_n = hx - 0.2, -hz + 0.2, hz - 0.3
        c0, peak_w, tan = STAGE_ROOF
        peak = peak_w - self._w[1]
        roof = lambda x: peak - (c0 - x) * tan
        # posts: four carry the roof, the others stop under the deck
        size = 0.13
        for x in (-px, 0.0, px):
            for z in (z_s, -0.45, 0.75, z_n):
                corner = x != 0.0 and z in (z_s, z_n)
                if x == 0.0 and z in (-0.45, 0.75):
                    continue                                              # the lower sawyer stands there
                top = roof(x) - 0.3 if corner else d - 0.25
                g = min(self.gl(x + a, z + b) for a in (-0.15, 0.15) for b in (-0.15, 0.15))
                e = size if corner else 0.11
                frame.box((x - e, g - 0.5, z - e), (x + e, top, z + e), 1, FRAME)
                self.solid("Post_%d_%d" % (int(x * 10), int(z * 10)), (x - e, g - 0.3, z - e), (x + e, top, z + e), block=0.05)
                if corner:
                    for y in (d - 0.52, d + 0.12, top - 0.35):
                        self.strap(iron, x, y, z, size)
        # beams along x under the boards, braces down to the posts
        for z in (z_s, -0.45, 0.75, z_n):
            under.box((-hx, d - 0.25, z - 0.1), (hx, d - 0.07, z + 0.1), 0, FRAME)
        for x in (-px, 0.0, px):
            under.box((x - 0.09, d - 0.42, -hz + 0.05), (x + 0.09, d - 0.25, hz - 0.05), 2, FRAME)
        for z in (z_s, z_n):
            for x, way in ((-px, 1), (0.0, -1), (0.0, 1), (px, -1)):
                under.beam((x + way * 0.08, d - 1.0, z), (x + way * 0.75, d - 0.26, z), 0.12, 0.13, FRAME)
        for x in (-px, px):
            under.beam((x, d - 1.0, z_s + 0.1), (x, d - 0.4, z_s + 0.8), 0.12, 0.13, FRAME)
        # the deck, cut open along the saw's slot
        boards = ((-hx, hx, -hz, t0), (-hx, hx, t1, hz), (-hx, s0, t0, t1), (s1, hx, t0, t1))
        for k, (a, b, c, e) in enumerate(boards):
            self.floorboards(a, b, c, e, d, part="Deck", thick=0.07, along_x=False, under=True)
            # as thin as the boards: 1.9 m under it, the player (1.83 m with his skin) must pass
            self.walk("Deck_Walk_%d" % k, ((a + b) * 0.5, d - 0.035, (c + e) * 0.5), (b - a, 0.07, e - c))
        # the log on two bearers over the slot, dogged down, half sawn; the frame saw stands in the cut
        z, r = (t0 + t1) * 0.5, 0.265
        for x in (-1.75, 1.45):
            props.box((x - 0.09, d, t0 - 0.35), (x + 0.09, d + 0.12, t1 + 0.35), 2, FRAME)
        y = d + 0.12 + r - 0.01
        self.half_log(logs, -2.75, 2.5, y, z, r, 0.13)
        logs.box((-2.752, y - r * 0.3, z - 0.006), (0.35, y + 0.1335, z + 0.006), 0, TAR, skip=((1, 0),))    # the kerf, up to the blade
        for x in (-1.75, 1.45):
            for s in (-1, 1):
                a, b = (x + 0.03, y - 0.05, z + s * (r + 0.004)), (x + 0.03, d + 0.1, z + s * (r + 0.13))
                iron.beam(a, b, 0.018, 0.022, IRON)
                iron.beam(a, (a[0], a[1] + 0.02, z + s * (r - 0.06)), 0.018, 0.022, IRON)
        self.solid("SawnLog", (-2.75, d, z - r), (2.5, y + 0.13, z + r), block=0.05)
        sx, low, high = 0.42, d - 1.15, d + 1.35
        for s in (-1, 1):
            props.box((sx - 0.035, low, z + s * 0.305 - 0.022), (sx + 0.035, high, z + s * 0.305 + 0.022), 1, WOOD)
        for yy in (low + 0.04, high - 0.1):
            props.box((sx - 0.04, yy, z - 0.4), (sx + 0.04, yy + 0.07, z + 0.4), 2, FRAME)
        for s in (-1, 1):                                                 # the handles, above and below
            props.log((sx - 0.22, high + 0.02, z + s * 0.26), (sx + 0.22, high + 0.02, z + s * 0.26), 0.02, WOOD, sides=6, rings=2, wobble=0.0)
        iron.box((sx - 0.075, low + 0.1, z - 0.003), (sx + 0.075, high - 0.1, z + 0.003), 1, IRON, mode="iron", skip=((1, 0), (1, 1)))
        self.solid("FrameSaw", (sx - 0.08, low, z - 0.33), (sx + 0.08, high, z + 0.33))
        # a rail along the yard's side and at the bank's end, and the steps down into the yard
        a, b, risers = STAGE_STEPS
        rail = d + 0.92
        props.log((-px, rail, -hz + 0.08), (a - 0.06, rail + 0.01, -hz + 0.08), 0.05, FRAME, sides=7, rings=4, wobble=0.008)
        props.log((-hx + 0.08, rail - 0.02, z_s), (-hx + 0.08, rail, z_n), 0.05, FRAME, sides=7, rings=4, wobble=0.008)
        for x in (-1.4, a - 0.12):
            frame.box((x - 0.055, d - 0.3, -hz + 0.02), (x + 0.055, rail + 0.04, -hz + 0.13), 1, FRAME)
        self.solid("Rail_S", (-hx, d, -hz + 0.02), (a - 0.05, rail + 0.05, -hz + 0.14), block=0.05)
        self.solid("Rail_W", (-hx + 0.02, d, -hz), (-hx + 0.14, rail + 0.05, hz - 0.2), block=0.05)
        foot = self.gl((a + b) * 0.5, -hz - 2.2)
        rise, going = (d - foot) / risers, 0.31
        steps = self.m("Steps")
        for k in range(1, risers):
            top, zz = d - rise * k, -hz - going * k
            for q0, q1 in ((zz, zz + going * 0.5), (zz + going * 0.5 + 0.004, zz + going + 0.06)):
                steps.box((a, top - 0.06, q0), (b, top + rng.uniform(-0.006, 0.0), q1), 0, WOOD)
            self.solid("Step_%d" % k, (a, top - rise * 0.9, zz), (b, top, zz + going + 0.08))
        for x in (a - 0.04, b + 0.04):
            under.beam((x, d - 0.2, -hz + 0.02), (x, foot + 0.02, -hz - going * risers + 0.1), 0.07, 0.26, FRAME)
        # plates, rafters and shingles: high over the road, low to the bank
        for x in (-px, px):
            top = roof(x) - 0.13
            frame.box((x - 0.12, top - 0.2, -hz - 0.05), (x + 0.12, top, hz + 0.05), 2, FRAME)
            self.knees(frame, x, z_s, top - 0.18, ((0, 1),), reach=0.75, size=0.13)
            self.knees(frame, x, z_n, top - 0.18, ((0, -1),), reach=0.75, size=0.13)
        for zz in (z_s, z_n):
            frame.beam((-px, roof(-px) - 0.4, zz), (px, roof(px) - 0.4, zz), 0.16, 0.18, FRAME)
            self.knees(frame, -px, zz, roof(-px) - 0.46, ((1, 0),), reach=0.75, size=0.13)
            self.knees(frame, px, zz, roof(px) - 0.46, ((-1, 0),), reach=0.75, size=0.13)
        r0, r1, length = -hz - 0.2, hz + 0.2, c0 + hx + 0.45
        runs = [r0 + 0.3 + i * (r1 - r0 - 0.6) / 7.0 for i in range(8)]
        self.slope("z", c0, peak, tan, -1, r0, r1, length, rafters=runs, pale=((4, -0.9, 2, 1.1),))
        self.pitched("Roof", "z", c0, peak, tan, -1, r0, r1, length)
        # sawdust under the cut
        self.mound(self.m("Sawdust"), -0.1, z, 2.1, 1.35, 0.62, SAWDUST)
        for h, w in ((0.2, 1.1), (0.4, 0.6)):
            self.solid("Sawdust_%d" % int(h * 10), (-0.1 - w, -0.1, z - w * 0.62), (-0.1 + w, h, z + w * 0.62))
        self.anchor("deck", -1.2, d, -1.4, 0.0)
        self.anchor("stageSteps", (a + b) * 0.5, foot, -hz - going * risers - 0.4, 0.0)
        self.anchor("slot", s0, s1, t0, t1)
        self.end()

        # the skids: two dark timbers from the road to the deck, one log chocked on them
        self.piece("Skid", STAGE[0] + 1.15, STAGE[1] + 4.2)
        props, logs = self.m("Props"), self.m("Logs")
        ox, oz = self._w[0], self._w[2]
        deck = DECK_WORLD - self._w[1]
        z_top, z_low = STAGE[1] + STAGE_HALF[1] - 0.22 - oz, 1.45
        xs = [STAGE[0] + x - ox for x in SKID_X]
        low = self.gl(xs[0], z_low) + 0.12
        for k, x in enumerate(xs):
            g = self.gl(x, z_low)
            props.log((x, low, z_low), (x, deck + 0.13, z_top), 0.125, TAR, sides=9, rings=4, wobble=0.008)
            if low - 0.12 - g > 0.1:                                       # the road falls to the east: that skid's foot is blocked up
                h = low - 0.12 - g
                for i in range(max(1, int(round(h / 0.2)))):
                    n = max(1, int(round(h / 0.2)))
                    y0 = g + h * i / n
                    if i % 2 == 0:
                        for s in (-0.22, 0.22):
                            props.box((x - 0.4, y0 - (0.15 if i == 0 else 0.0), z_low - 0.12 + s - 0.09), (x + 0.4, y0 + h / n, z_low - 0.12 + s + 0.09), 0, FRAME)
                    else:
                        for s in (-0.25, 0.25):
                            props.box((x + s - 0.09, y0, z_low - 0.5), (x + s + 0.09, y0 + h / n, z_low + 0.25), 2, FRAME)
                self.solid("Crib", (x - 0.4, g - 0.1, z_low - 0.45), (x + 0.4, low - 0.1, z_low + 0.2), block=0.05)
            mid = [(x, x)[0], (low + deck + 0.13) * 0.5, (z_low + z_top) * 0.5]
            run, rise_ = z_low - z_top, deck + 0.13 - low
            self.turned("Skid_%d" % k, mid, (0.24, 0.24, math.hypot(run, rise_)), (math.degrees(math.atan2(rise_, run)), 0.0, 0.0))
        zz = 0.05
        t = (z_low - zz) / (z_low - z_top)
        y = low + (deck + 0.13 - low) * t + 0.12 + 0.25
        self.trunk(logs, (xs[0] - 0.95, y, zz), (xs[1] + 0.8, y + 0.02, zz), 0.25, sides=11, rings=6)
        for x in xs:
            props.framed((x, y - 0.27, zz + 0.27), (1.0, 0.0, 0.0), norm((0.0, 1.0, 0.25)), norm((0.0, -0.25, 1.0)), (0.09, 0.07, 0.12), 0, WOOD)
        self.solid("SkidLog", (xs[0] - 0.95, y - 0.25, zz - 0.25), (xs[1] + 0.8, y + 0.25, zz + 0.25))
        self.keep_out("Under", (xs[0] - 0.4, -0.7, z_top), (xs[1] + 0.4, 1.2, z_low + 0.1))
        self.end()

    # -- the carpenters' shop ----------------------------------------------------------------------
    def shop(self):
        rng = self.rng
        self.piece("CarpentersShop", SHOP[0], SHOP[1], 0.0, SHOP[2])
        walls, frame, stone, props, furn, iron = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props", "Furniture", "Iron"))
        hx, hz = SHOP_HALF
        T, line, foot = SHOP_WALL, hz - 0.05, -0.75
        under = lambda z: SHOP_PEAK - abs(z) * SHOP_TAN - 0.03
        e = 0.1
        for x0, x1, top in ((-hx - e, TOOL_ROOM, 0.09), (TOOL_ROOM, hx + e, -0.03)):
            self.footing((x0, hz + e), (x1, hz + e), (0.0, 1.0), foot, top)
            self.footing((x0, -hz - e), (x1, -hz - e), (0.0, -1.0), foot, top)
        self.footing((-hx - e, -hz - e), (-hx - e, hz + e), (-1.0, 0.0), foot, 0.09)
        self.footing((hx + e, -hz - e), (hx + e, hz + e), (1.0, 0.0), foot, -0.03)
        self.floorboards(TOOL_ROOM, hx - 0.02, -hz + 0.02, hz - 0.02)
        self.floorboards(-hx + 0.02, TOOL_ROOM, -hz + 0.02, hz - 0.02, TOOL_FLOOR, thick=0.17)
        self.walk("Floor_Walk", ((TOOL_ROOM + hx) * 0.5, -0.1, 0.0), (hx - TOOL_ROOM, 0.2, hz * 2.0))
        self.walk("Tools_Walk", ((TOOL_ROOM - hx) * 0.5, TOOL_FLOOR - 0.1, 0.0), (hx + TOOL_ROOM, 0.2, hz * 2.0))
        # frame: squared posts showing at the corners and the openings
        front, back = (-hx + 0.12, TOOL_ROOM, 2.2, hx - 0.12), (-hx + 0.12, -2.9, TOOL_ROOM, YARD_DOOR[0] - 0.12, YARD_DOOR[1] + 0.12, hx - 0.12)
        self.timbers(hx, hz, T, front, back, (-2.9, TOOL_ROOM, 2.2))
        for x in (TOOL_ROOM, 2.2, hx - 0.12):
            self.solid("BayPost_%d" % int(x * 10), (x - 0.12, 0.0, hz - 0.22), (x + 0.12, T, hz + 0.02), block=0.05)
        self.knees(frame, 2.2, hz - 0.1, T - 0.18, ((1, 0), (-1, 0)))
        self.knees(frame, hx - 0.12, hz - 0.1, T - 0.18, ((-1, 0),))
        self.knees(frame, TOOL_ROOM, hz - 0.1, T - 0.18, ((1, 0),))
        # upright boards: the tool room's front, the back, the west end, a low wall and a gable to the east, the partition
        yard = (YARD_DOOR[0], YARD_DOOR[1], 0.0, DOOR_HEAD)
        room = (TOOL_DOOR[0], TOOL_DOOR[1], 0.0, DOOR_HEAD + TOOL_FLOOR)
        kw = {"thick": 0.04}
        self.planks(walls, True, line, -hx + 0.02, TOOL_ROOM, 0.05, T + 0.05, **kw)
        self.planks(walls, True, -line, -hx + 0.02, hx - 0.02, -0.06, T + 0.05, (yard,), **kw)
        self.planks(walls, False, -hx + 0.05, -hz + 0.05, hz - 0.05, 0.05, under, **kw)
        self.planks(walls, False, hx - 0.05, -hz + 0.05, hz - 0.05, -0.06, 0.95, **kw)
        self.planks(walls, False, hx - 0.05, -hz + 0.05, hz - 0.05, T, under, **kw)
        self.planks(walls, False, TOOL_ROOM, -hz + 0.1, hz - 0.1, 0.0, under, (room,), **kw)
        frame.box((hx - 0.12, 0.93, -hz + 0.1), (hx + 0.0, 1.02, hz - 0.1), 2, FRAME)
        frame.box((hx - 0.13, T - 0.18, -hz + 0.1), (hx + 0.01, T + 0.02, hz - 0.1), 2, FRAME)
        self.trim(True, -line, YARD_DOOR[0], YARD_DOOR[1], -0.02, DOOR_HEAD, sill=False)
        self.trim(False, TOOL_ROOM, TOOL_DOOR[0], TOOL_DOOR[1], 0.0, DOOR_HEAD + TOOL_FLOOR, thick=0.14, sill=False)
        self.leaf("Leaf_Yard", (YARD_DOOR[1] + 0.06, 0.02, -hz - 0.02), 0.0, 1.14, DOOR_HEAD - 0.05)
        self.leaf("Leaf_Tools", (TOOL_ROOM - 0.06, TOOL_FLOOR + 0.02, TOOL_DOOR[0] - 0.02), 90.0, 1.04, DOOR_HEAD - 0.06)
        w = 0.08
        self.wall_box("Wall_Front", True, line, w, -hx, TOOL_ROOM, -0.3, T + 0.1)
        self.wall_box("Wall_Back", True, -line, w, -hx, hx, -0.3, T + 0.1, ((yard[0], yard[1], -0.3, DOOR_HEAD),))
        self.wall_box("Wall_West", False, -hx + 0.06, w, -hz, hz, -0.3, T)
        self.wall_box("Wall_East", False, hx - 0.06, w, -hz, hz, -0.3, 1.0)
        self.wall_box("Wall_Tools", False, TOOL_ROOM, w, -hz, hz, -0.3, T, ((room[0], room[1], -0.3, room[3]),))
        for tag, x in (("W", -hx + 0.06), ("M", TOOL_ROOM), ("E", hx - 0.06)):
            self.gable_box("Gable" + tag, x, 0.07, 0.0, hz, T, under)
        # the tool room's window, its ledged shutter shut
        a, b, y0, y1 = -3.6, -2.55, 1.0, 1.85
        for r0, r1 in props.rows(a, b, 0.17):
            props.box((r0 + 0.003, y0, hz + 0.0), (r1 - 0.003, y1, hz + 0.03), 1, WOOD)
        for y in (y0 + 0.12, y1 - 0.2):
            props.box((a + 0.02, y, hz + 0.03), (b - 0.02, y + 0.08, hz + 0.055), 0, FRAME)
            iron.box((a - 0.04, y + 0.02, hz + 0.055), (a + 0.4, y + 0.06, hz + 0.062), 0, IRON, mode="iron")
        for p, q in (((a - 0.09, y0 - 0.08), (a, y1 + 0.09)), ((b, y0 - 0.08), (b + 0.09, y1 + 0.09)), ((a - 0.12, y1 + 0.0), (b + 0.12, y1 + 0.1)), ((a - 0.12, y0 - 0.1), (b + 0.12, y0))):
            frame.box((p[0], p[1], hz - 0.03), (q[0], q[1], hz + 0.04), 1 if q[0] - p[0] < 0.2 else 0, FRAME)
        # the bay: a heavy bench on the back wall, tools over it, shavings under the coffin
        f = Frame((3.75, 0.0, -hz + 0.56))
        self.bench(furn, f, 1.08, 0.4, 0.86, thick=0.09, leg=0.12)
        self.solid("Bench", (2.65, 0.0, -hz + 0.1), (4.85, 0.86, -hz + 0.98), block=0.05)
        self.tool_wall(3.0, 4.6, -hz + 0.09, 1.5)
        furn.log((3.1, 0.95, -hz + 0.45), (3.5, 0.95, -hz + 0.5), 0.045, TIP, sides=8, rings=2, wobble=0.0)       # a leg being turned round
        furn.box((3.9, 0.86, -hz + 0.35), (4.14, 0.95, -hz + 0.42), 0, FRAME)                                     # a plane
        iron.box((4.0, 0.95, -hz + 0.375), (4.03, 1.03, -hz + 0.395), 1, IRON, mode="iron")
        for i in range(3):
            furn.box((4.35 + i * 0.012, 0.86 + i * 0.035, -hz + 0.25), (4.75, 0.893 + i * 0.035, -hz + 0.75), 2, TIP)
        self.slips(self.m("Chips"), 1.75, 0.65, 1.1, 0.7, 34, level=0.0)
        self.mound(self.m("Sawdust"), 2.0, 0.6, 0.6, 0.45, 0.07, SAWDUST, rings=4, sides=12, level=0.0)
        self.bracket("ShopLantern", hx - 0.12, 2.12, hz + 0.02, 0.0, 1.0)
        # the tool room: a long bench, saws and planes over it, boards standing in the corner, a chest
        f = Frame((-2.9, TOOL_FLOOR, -hz + 0.55))
        self.bench(furn, f, 1.55, 0.38, 0.84, thick=0.08)
        self.solid("ToolBench", (-4.5, TOOL_FLOOR, -hz + 0.12), (-1.3, 0.84 + TOOL_FLOOR, -hz + 0.95), block=0.05)
        self.tool_wall(-4.3, -1.6, -hz + 0.09, 1.55 + TOOL_FLOOR)
        self.shelving(furn, False, -hx + 0.1, -hx + 0.46, -1.1, 0.9, (0.5, 1.0, 1.5), 1.85, TOOL_FLOOR, (-1.08, 0.88))
        for y in (0.535, 1.035, 1.535):
            z = -0.9
            while z < 0.7:
                s = rng.uniform(0.12, 0.3)
                furn.box((-hx + 0.14, y, z), (-hx + 0.4, y + rng.uniform(0.08, 0.2), z + s), 2, rng.choice((WOOD, FRAME, TAR)))
                z += s + rng.uniform(0.05, 0.25)
        self.solid("ToolShelf", (-hx + 0.08, TOOL_FLOOR, -1.15), (-hx + 0.48, 1.9, 0.95), block=0.05)
        self.chest("Furniture", "ToolChest", -3.6, TOOL_FLOOR, hz - 0.5, 0.45, 0.26, 0.48)
        for i in range(6):
            x = -2.4 + i * 0.2
            furn.beam((x, TOOL_FLOOR + 0.01, hz - 0.5 + rng.uniform(-0.05, 0.05)), (x + 0.04, TOOL_FLOOR + rng.uniform(2.0, 2.5), hz - 0.16), 0.17, 0.03, TIP if i % 3 else WOOD, up=(0.0, 0.2, 1.0))
        self.solid("ToolBoards", (-2.55, TOOL_FLOOR, hz - 0.55), (-1.25, 2.3, hz - 0.1), block=0.05)
        self.roof("Roof", hx, SHOP_PEAK, SHOP_TAN, hz + 0.42, 0.38, 12, pale=((3, -3.4, 1, 1.3), (6, 1.6, 2, 0.9)))
        self.anchor("doorYard", YARD_DOOR[0], YARD_DOOR[1], 0.0, DOOR_HEAD, -hz, -hz + 0.1)
        self.anchor("doorTools", TOOL_ROOM - 0.05, TOOL_ROOM + 0.05, TOOL_FLOOR, room[3], TOOL_DOOR[0], TOOL_DOOR[1])
        self.anchor("bay", TOOL_ROOM + 0.15, hx - 0.25, 0.0, T, -hz + 0.1, hz)
        self.anchor("roomTools", -hx + 0.12, TOOL_ROOM - 0.08, TOOL_FLOOR, T, -hz + 0.1, hz - 0.1)
        self.end()

        self.piece("ShopCoffin", -37.15, -0.55, 0.0, SHOP[2])
        furn, props = self.m("Furniture"), self.m("Props")
        for x in (-0.7, 0.7):
            self.trestle(props, x, 0.0, 0.6, half=0.33)
        self.coffin(furn, 0.0, 0.6, 0.0, along_z=False, length=2.15)
        self.solid("Coffin", (-1.1, 0.0, -0.36), (1.1, 1.02, 0.36), block=0.05)
        self.end()

        self.piece("ShopCrutches", -36.55, -3.75, 0.0, SHOP[2])
        props = self.m("Props")
        for i in range(4):
            x = -0.36 + i * 0.24
            self.crutch(props, (x, 0.01, 0.34 + rng.uniform(-0.04, 0.04)), (x + rng.uniform(-0.03, 0.03), rng.uniform(1.28, 1.42), -0.12))
        self.solid("Crutches", (-0.5, 0.0, -0.15), (0.5, 1.4, 0.36), block=0.05)
        self.end()

        self.piece("ShopCasks", -34.6, 0.6, 0.0, SHOP[2])
        props = self.m("Props")
        self.barrel(props, 0.12, 0.22, y=0.0, name="Cask_0")
        self.barrel(props, -0.1, -0.46, y=0.0, name="Cask_1")
        self.end()

        self.piece("ShopWheel", -33.42, 0.55, 90.0)                        # leaning on the outside of the bay's low wall
        props = self.m("Props")
        r = 0.6
        f = Frame((0.0, self.gl(0.0, 0.0) + r * 0.97, 0.0), 90.0, 0.0, 0.0).sub((0.0, 0.0, 0.0), roll=13.0)
        self.wheel(props, f, (0.0, 0.0, 0.0), r)
        self.solid("Wheel", (-0.6, 0.0, -0.3), (0.6, 1.2, 0.2), block=0.05)
        self.end()

        self.piece("LeanPlanks", -42.95, 1.95)
        props = self.m("Props")
        wall_z = SHOP[1] + SHOP_HALF[1] - self._w[2] + 0.03
        for i in range(4):
            x = -0.42 + i * 0.28
            g = self.gl(x, 0.34)
            top = rng.uniform(2.25, 2.55)
            lean = rng.uniform(-0.05, 0.05)
            half = rng.uniform(0.1, 0.125)
            edge = [rng.uniform(-0.03, 0.03) for _ in range(4)]          # waney edges: no two widths alike
            a, b = (x, g - 0.02, 0.36), (x + lean, g + top, wall_z + 0.03)
            for k in range(3):                                            # three lengths of one board, each its own width
                p = [a[j] + (b[j] - a[j]) * k / 3.0 for j in range(3)]
                q = [a[j] + (b[j] - a[j]) * (k + 1) / 3.0 for j in range(3)]
                props.beam(p, q, 2.0 * (half + (edge[k] + edge[k + 1]) * 0.5), 0.032, TIP, up=(0.0, 0.2, 1.0), extend=0.004)
        self.solid("Planks", (-0.58, 0.0, wall_z), (0.58, 2.2, 0.36), block=0.05)
        self.end()

        self.piece("BlankBoard", -44.25, 2.1)                              # the tally board nobody writes on any more
        frame = self.m("Frame")
        g = self.gl(0.0, 0.0)
        frame.box((-0.06, g - 0.5, -0.05), (0.06, g + 1.95, 0.05), 1, FRAME)
        for y0, y1 in ((0.85, 1.12), (1.125, 1.41), (1.415, 1.7)):
            frame.box((-0.56 + rng.uniform(-0.02, 0.02), g + y0, 0.05), (0.56 + rng.uniform(-0.02, 0.02), g + y1, 0.08), 0, WOOD)
        self.solid("Board", (-0.56, g, -0.06), (0.56, g + 1.95, 0.09), block=0.05)
        self.end()

    def tool_wall(self, a, b, line, y):
        """Saws, a brace, chisels and a mallet hung on pegs along a wall looking +z."""
        furn, iron, rng = self.m("Furniture"), self.m("Iron"), self.rng
        furn.box((a - 0.1, y + 0.28, line - 0.02), (b + 0.1, y + 0.36, line + 0.02), 0, FRAME)
        x = a
        k = 0
        while x < b - 0.2:
            kind = k % 4
            if kind == 0:                                                  # a hand saw
                n = min(0.62, b - x)
                iron.box((x, y - 0.02, line + 0.03), (x + n, y + 0.13, line + 0.034), 0, IRON, mode="iron",
                         skew=lambda c, x=x, n=n: (c[0], c[1] + (0.06 if c[0] > x + n * 0.5 and c[1] < y + 0.05 else 0.0), c[2]))
                furn.box((x - 0.11, y - 0.04, line + 0.02), (x + 0.02, y + 0.15, line + 0.045), 1, FRAME)
                x += n + 0.22
            elif kind == 1:                                                # chisels
                for i in range(4):
                    furn.log((x + i * 0.07, y + 0.12, line + 0.035), (x + i * 0.07, y + 0.26, line + 0.035), 0.013, WOOD, sides=5, rings=2, wobble=0.0)
                    iron.box((x + i * 0.07 - 0.008, y - 0.04, line + 0.03), (x + i * 0.07 + 0.008, y + 0.12, line + 0.036), 1, IRON, mode="iron")
                x += 0.42
            elif kind == 2:                                                # a mallet
                furn.box((x, y + 0.12, line + 0.02), (x + 0.2, y + 0.24, line + 0.12), 0, FRAME)
                furn.log((x + 0.1, y - 0.18, line + 0.07), (x + 0.1, y + 0.13, line + 0.07), 0.016, WOOD, sides=6, rings=2, wobble=0.0)
                x += 0.36
            else:                                                          # an axe head on its helve
                furn.log((x + 0.05, y - 0.3, line + 0.04), (x + 0.05, y + 0.26, line + 0.04), 0.016, WOOD, sides=6, rings=2, wobble=0.0)
                iron.box((x + 0.02, y + 0.12, line + 0.025), (x + 0.2, y + 0.25, line + 0.055), 0, IRON, mode="iron")
                x += 0.38
            k += 1

    # -- the drying shed ---------------------------------------------------------------------------
    def shed(self):
        rng = self.rng
        self.piece("DryingShed", *SHED)
        frame, stone, props = self.m("Frame"), self.m("Stone"), self.m("Props")
        hx, hz = SHED_HALF
        T = SHED_TOP
        px, pz = hx - 0.13, hz - 0.13
        for x in (-px, px):
            for z in (-pz, 0.0, pz):
                g = self.gl(x, z)
                stone.stone((x, g + 0.02, z), (0.46, 0.2, 0.46), yaw=rng.uniform(-0.3, 0.3))
                frame.box((x - 0.12, g + 0.02, z - 0.12), (x + 0.12, T - 0.2, z + 0.12), 1, FRAME)
                self.solid("Post_%d_%d" % (int(x * 10), int(z * 10)), (x - 0.13, g - 0.2, z - 0.13), (x + 0.13, T, z + 0.13), block=0.05)
            frame.box((x - 0.12, T - 0.2, -hz - 0.05), (x + 0.12, T, hz + 0.05), 2, FRAME)
            self.knees(frame, x, -pz, T - 0.18, ((0, 1),))
            self.knees(frame, x, 0.0, T - 0.18, ((0, 1), (0, -1)))
            self.knees(frame, x, pz, T - 0.18, ((0, -1),))
        for z in (-pz, 0.0, pz):                                          # tie beam, king post, two braces: the ends stay open to the wind
            frame.box((-hx + 0.02, T - 0.02, z - 0.1), (hx - 0.02, T + 0.17, z + 0.1), 0, FRAME)
            frame.box((-0.09, T + 0.17, z - 0.08), (0.09, SHED_PEAK - 0.16, z + 0.08), 1, FRAME)
            for s in (-1, 1):
                frame.beam((s * 0.08, T + 0.3, z), (s * 0.85, SHED_PEAK - 0.85 * SHED_TAN - 0.17, z), 0.09, 0.09, FRAME)
        for sx in (-1, 1):
            for sz, kind in ((-1, 0), (1, 1)):
                self.stack_planks("Stack_%d%d" % (sx > 0, sz > 0), sx * 1.25, sz * 1.62, 5 if kind != (sx > 0) else 6 - 2 * kind)
        r0, r1 = -hz - 0.35, hz + 0.35
        runs = [r0 + 0.35 + i * (r1 - r0 - 0.7) / 7.0 for i in range(8)]
        for side in (-1, 1):
            self.slope("z", 0.0, SHED_PEAK, SHED_TAN, side, r0, r1, hx + 0.38, rafters=runs, pale=((2, -1.5, 2, 1.0),) if side < 0 else ())
            self.pitched("Roof_%s" % ("E" if side > 0 else "W"), "z", 0.0, SHED_PEAK, SHED_TAN, side, r0, r1, hx + 0.38)
        self.cap("z", 0.0, SHED_PEAK, SHED_TAN, r0, r1)
        self.anchor("aisle", -0.6, 0.6, -hz, hz)
        self.end()

    def stack_planks(self, name, x, z, layers):
        """Sawn boards drying on stickers, a hand's gap between them."""
        props, rng = self.m("Props"), self.rng
        g = min(self.gl(x + a, z + b) for a in (-0.6, 0.6) for b in (-1.4, 1.4))
        y = g
        for dz in (-1.15, 0.0, 1.15):
            props.box((x - 0.62, g - 0.1, z + dz - 0.07), (x + 0.62, g + 0.16, z + dz + 0.07), 0, FRAME, skip=((1, 0),))
        y = g + 0.16
        for k in range(layers):
            for i in range(4):
                cx = x - 0.45 + i * 0.3 + rng.uniform(-0.012, 0.012)
                off, half = rng.uniform(-0.05, 0.05), rng.uniform(1.36, 1.46)
                mat = TIP if k >= layers - 2 else rng.choice((WOOD, PALE, WOOD))
                props.box((cx - 0.13, y, z - half + off), (cx + 0.13, y + 0.055, z + half + off), 2, mat)
            y += 0.055
            if k < layers - 1:
                for dz in (-1.15, 0.0, 1.15):
                    props.box((x - 0.6, y, z + dz - 0.03), (x + 0.6, y + 0.05, z + dz + 0.03), 0, WOOD, skip=((1, 0), (1, 1)))
                y += 0.05
        for s, dx in ((-1, 0.2), (1, -0.25)):                              # a stone holds the top boards flat
            self.m("Stone").stone((x + dx, y + 0.06, z + s * 0.8), (0.24, 0.14, 0.2))
        self.solid(name, (x - 0.62, g - 0.05, z - 1.45), (x + 0.62, y, z + 1.45), block=0.05)

    # -- the sick house ----------------------------------------------------------------------------
    def sick_house(self):
        rng = self.rng
        self.piece("SickHouse", SICK[0], SICK[1], 0.0, SICK[2])
        walls, frame, stone, props, furn, iron = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props", "Furniture", "Iron"))
        hx, hz = SICK_HALF
        T, line, foot = SICK_WALL, hz - 0.05, -0.9
        under = lambda z: SICK_PEAK - abs(z) * SICK_TAN - 0.03
        e = 0.1
        self.footing((-hx - e, -hz - e), (hx + e, -hz - e), (0.0, -1.0), foot, -0.04)
        self.footing((-hx - e, -hz - e), (-hx - e, hz + e), (-1.0, 0.0), foot, -0.04)
        self.footing((hx + e, -hz - e), (hx + e, hz + e), (1.0, 0.0), foot, -0.04)
        self.footing((-hx - e, hz + 0.02), (hx + e, hz + 0.02), (0.0, 1.0), foot, -0.14)
        # the ward's floor is scrubbed pale in the middle, dark along the walls
        pale = lambda x, z: PALE if -0.2 < x < 2.9 and -0.95 < z < 2.0 and rng.random() < 0.75 else WOOD if abs(z) < 2.4 else FRAME
        self.boarded("Floor", PARTITION, hx - 0.02, -hz + 0.02, hz - 0.02, 0.0, pale)
        self.boarded("Floor", -hx + 0.02, PARTITION, -hz + 0.02, hz - 0.02, 0.0, lambda x, z: WOOD if rng.random() < 0.7 else FRAME)
        self.dark_under(-hx + 0.1, hx - 0.1, -0.051, -hz + 0.1, hz - 0.1)
        self.walk("Floor_Walk", (0.0, -0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        front = (-hx + 0.12, PARTITION, WARD_DOOR[1] + 0.21, hx - 0.12)
        back = (-hx + 0.12, PARTITION, 1.5, hx - 0.12)
        self.timbers(hx, hz, T, front, back, (-2.4, PARTITION, 1.5))
        door = (WARD_DOOR[0], WARD_DOOR[1], 0.0, DOOR_HEAD)
        window = WARD_WINDOW
        rear = (BACK_DOOR[0], BACK_DOOR[1], 0.0, DOOR_HEAD)
        room = (ROOM_DOOR[0], ROOM_DOOR[1], 0.0, DOOR_HEAD)
        kw = {"thick": 0.04}
        self.planks(walls, True, line, -hx + 0.02, hx - 0.02, -0.1, T + 0.05, (door, window), **kw)
        self.planks(walls, True, -line, -hx + 0.02, hx - 0.02, -0.1, T + 0.05, **kw)
        self.planks(walls, False, -hx + 0.05, -hz + 0.05, hz - 0.05, -0.1, under, (rear,), **kw)
        self.planks(walls, False, hx - 0.05, -hz + 0.05, hz - 0.05, -0.1, under, **kw)
        self.planks(walls, False, PARTITION, -hz + 0.1, hz - 0.1, 0.0, under, (room,), **kw)
        frame.box((-hx + 0.0, T - 0.2, -hz + 0.1), (-hx + 0.2, T, hz - 0.1), 2, FRAME)
        frame.box((hx - 0.2, T - 0.2, -hz + 0.1), (hx, T, hz - 0.1), 2, FRAME)
        self.trim(True, line, door[0], door[1], -0.02, DOOR_HEAD, sill=False)
        self.trim(True, line, *window)
        self.trim(False, -hx + 0.05, rear[0], rear[1], -0.02, DOOR_HEAD, sill=False)
        self.trim(False, PARTITION, room[0], room[1], 0.0, DOOR_HEAD, thick=0.14, sill=False)
        self.leaf("Leaf_Ward", (door[0] - 0.05, 0.02, hz + 0.07), 180.0, 1.14, DOOR_HEAD - 0.05)
        self.leaf("Leaf_Room", (PARTITION - 0.06, 0.02, room[0] - 0.02), 90.0, 1.04, DOOR_HEAD - 0.05)
        self.leaf("Leaf_Back", (-hx + 0.17, 0.02, rear[1] + 0.06), -90.0, 1.04, DOOR_HEAD - 0.05)
        w = 0.08
        self.wall_box("Wall_Front", True, line, w, -hx, hx, -0.4, T + 0.1, ((door[0], door[1], -0.4, DOOR_HEAD), window))
        self.wall_box("Wall_Back", True, -line, w, -hx, hx, -0.6, T + 0.1)
        self.wall_box("Wall_West", False, -hx + 0.06, w, -hz, hz, -0.4, T, ((rear[0], rear[1], -0.4, DOOR_HEAD),))
        self.wall_box("Wall_East", False, hx - 0.06, w, -hz, hz, -0.6, T)
        self.wall_box("Wall_Room", False, PARTITION, w, -hz, hz, -0.1, T, ((room[0], room[1], -0.1, DOOR_HEAD),))
        for tag, x in (("W", -hx + 0.06), ("M", PARTITION), ("E", hx - 0.06)):
            self.gable_box("Gable" + tag, x, 0.07, 0.0, hz, T, under)
        # the porch: a deck on short posts, one low step, the shingles running on over it at an easier fall
        ze, zp = PORCH
        self.floorboards(-hx - 0.05, hx + 0.05, hz - 0.02, ze, top=0.0, part="Deck", thick=0.06, along_x=False)
        self.walk("Porch_Walk", (0.0, -0.1, (hz + ze) * 0.5), (hx * 2.0 + 0.1, 0.2, ze - hz + 0.04))
        under_ = self.m("Under")
        for z in (hz + 0.12, ze - 0.12):
            under_.box((-hx - 0.03, -0.24, z - 0.08), (hx + 0.03, -0.06, z + 0.08), 0, FRAME)
        self.solid("PorchFill", (-hx, foot, hz), (hx, -0.2, ze - 0.05))
        porch_y = lambda z: 2.745 - (z - 2.95) * 0.2
        plate = porch_y(zp) - 0.14
        for k, x in enumerate(PORCH_POSTS):
            g = self.gl(x, zp)
            stone.stone((x, g + 0.02, zp), (0.42, 0.2, 0.42), yaw=rng.uniform(-0.3, 0.3))
            frame.box((x - 0.1, g + 0.03, zp - 0.1), (x + 0.1, plate, zp + 0.1), 1, FRAME)
            self.solid("PorchPost_%d" % k, (x - 0.1, 0.0, zp - 0.1), (x + 0.1, plate, zp + 0.1), block=0.05)
        frame.box((-hx - 0.12, plate, zp - 0.1), (hx + 0.12, plate + 0.15, zp + 0.1), 0, FRAME)
        g0, g1 = self.gl(-0.5, ze + 0.25), self.gl(1.5, ze + 0.25)
        step = -0.27
        deck = self.m("Steps")
        for q0, q1 in ((ze + 0.02, ze + 0.2), (ze + 0.205, ze + 0.4)):
            deck.box((-0.55, step - 0.07, q0), (STEP_EAST, step, q1), 0, WOOD)
        for x in (-0.4, 1.3, STEP_EAST - 0.15):
            frame.box((x - 0.07, min(g0, g1, self.gl(x, ze + 0.25)) - 0.3, ze + 0.05), (x + 0.07, step - 0.07, ze + 0.36), 2, FRAME)
        self.solid("PorchStep", (-0.55, foot, ze - 0.02), (STEP_EAST, step, ze + 0.4))
        r0, r1 = -hx - 0.35, hx + 0.35
        runs = [r0 + 0.35 + i * (r1 - r0 - 0.7) / 8.0 for i in range(9)]
        self.slope("x", 2.95, 2.745, 0.2, 1, r0, r1, 2.2, rafters=runs)
        self.pitched("Roof_Porch", "x", 2.95, 2.745, 0.2, 1, r0, r1, 2.2)
        self.roof("Roof", hx, SICK_PEAK, SICK_TAN, hz + 0.3, 0.35, 10, south=hz + 0.1, pale=((2, 1.2, 2, 1.2), (5, -2.9, 1, 0.9)))
        self.bracket("PorchLantern", 1.5, 2.02, zp, 1.0, 0.0)
        # the hearth at the ward's east wall: the brazier the doctor cooks on (CookingStation_SickBrazier) stands in it
        self.fireplace("Hearth", hx - 0.12, 0.0, (-1.0, 0.0), 1.6, 0.62, (0.5, -0.92, -0.2, 6.0))
        self.stone_box(stone, hx + 0.02, hx + 0.8, -0.65, 0.65, foot, T + 0.1, "SNE")
        self.solid("ChimneyFoot", (hx, foot, -0.65), (hx + 0.8, T + 0.1, 0.65))
        with self.drawing(SICK_DRAWS):
            self.rng.seed(53)
            self.ward()
            self.treatment_room()
        # anchors
        self.anchor("doorWard", WARD_DOOR[0], WARD_DOOR[1], 0.0, DOOR_HEAD, hz - 0.1, hz)
        self.anchor("doorRoom", PARTITION - 0.05, PARTITION + 0.05, 0.0, DOOR_HEAD, ROOM_DOOR[0], ROOM_DOOR[1])
        self.anchor("doorBack", -hx, -hx + 0.1, 0.0, DOOR_HEAD, BACK_DOOR[0], BACK_DOOR[1])
        self.anchor("roomWard", PARTITION + 0.1, hx - 0.15, -0.3, T, -hz + 0.12, hz - 0.12)
        self.anchor("roomTreatment", -hx + 0.12, PARTITION - 0.08, -0.3, T, -hz + 0.12, hz - 0.12)
        self.anchor("porch", -hx, hx, 0.0, plate, hz, ze)
        self.anchor("ward", 1.6, 0.0, 0.9, 180.0)
        self.split["SickHouse"] = IN.piece(self._p["meshes"], [Room(-hx + 0.05, hx - 0.05, 0.0, 9.0, -line, line, roof=("x", 0.0, SICK_PEAK - 0.02, SICK_TAN))],
                                           hearths=[(hx - 0.8, hx + 0.1, 0.09, 1.34, -0.47, 0.47)])
        self.end()

        self.piece("PorchBench", -45.35, -12.0, 0.0, SICK[2])
        props = self.m("Props")
        self.seat("Bench", 0.0, 0.0, 0.0, 0.82, m=props)
        self.crutch(props, (1.02, 0.01, 0.12), (1.14, 1.34, -0.24))
        self.end()

        self.piece("RainCask", -38.05, -12.85)
        props = self.m("Props")
        self.barrel(props, 0.0, 0.0, radius=0.34, height=0.96, name="Cask")
        y = self.gl(0.0, 0.0) + 0.86
        props.log((0.0, y, 0.0), (0.0, y + 0.012, 0.0), 0.29, TAR, sides=10, rings=2, wobble=0.0)
        self.end()

    def ward(self):
        """What is built into the ward; its cots, screens and stand are pieces of their own (`ward_pieces`)."""
        rng = self.rng
        hx, hz = SICK_HALF
        frame, furn = self.m("Frame"), self.m("Furniture")
        # washed strips over a pole before the hearth
        pole = (2.72, 2.12)
        frame.log((pole[0], pole[1], -0.95), (pole[0], pole[1] + 0.01, 0.95), 0.022, WOOD, sides=6, rings=3, wobble=0.004)
        for z in (-0.95, 0.95):
            frame.beam((pole[0] - 0.05, pole[1] - 0.02, z), (hx - 0.05, pole[1] + 0.02, z), 0.05, 0.06, FRAME)
        cloth = self.m("Cloth")
        for i in range(6):                                                # bandages: narrow, uneven, thrown over it
            z, w_, long_ = -0.76 + i * 0.3 + rng.uniform(-0.04, 0.04), rng.uniform(0.045, 0.085), rng.uniform(0.32, 0.62)
            x = pole[0]
            rows = [(x - 0.028, pole[1] - long_), (x - 0.03, pole[1] - long_ * 0.45), (x - 0.02, pole[1] + 0.022), (x + 0.02, pole[1] + 0.024), (x + 0.03, pole[1] - long_ * 0.35), (x + 0.034, pole[1] - long_ * 0.7)]
            start = len(cloth.uvs)
            cloth.sheet([[(px, py, z + s * w_ + rng.uniform(-0.008, 0.008)) for s in (-1, 1)] for px, py in rows], LINEN)
            cloth.uvs[start:] = [[(v, k * 0.2 + u) for k, (u, v) in enumerate(uv)] for uv in cloth.uvs[start:]]
        # one shelf over the cots' heads, one over the wash stand: jars, bottles, folded linen
        y = 1.42
        furn.box((-0.45, y, -hz + 0.08), (2.05, y + 0.035, -hz + 0.34), 0, WOOD)
        for x in (-0.3, 0.85, 1.9):
            furn.beam((x, y - 0.24, -hz + 0.09), (x, y, -hz + 0.3), 0.04, 0.05, FRAME)
        s, z = y + 0.035, -hz + 0.22
        self.goods((("Jug_02", -0.2, s, z, 20.0, 0.42), ("Meal_Jug", 0.16, s, z, 150.0), ("Glass_Jar_01", 0.42, s, z - 0.02, 0.0), ("Jug_03", 1.0, s, z, 70.0, 0.36), ("Glass_Jar_02", 1.22, s, z, 0.0), ("Jug_02", 1.75, s, z, 200.0, 0.36), ("Meal_Bowl", 1.95, s, z, 0.0)))
        y, x0 = 1.5, PARTITION + 0.03
        furn.box((x0, y, 1.35), (x0 + 0.25, y + 0.035, 2.72), 2, WOOD)
        for z in (1.5, 2.55):
            furn.beam((x0 + 0.01, y - 0.22, z), (x0 + 0.21, y, z), 0.04, 0.05, FRAME)
        for k in range(4):                                                # folded linen, never quite square
            self.linen(x0 + 0.13 + rng.uniform(-0.008, 0.008), y + 0.035 + k * 0.042, 2.45 + rng.uniform(-0.012, 0.012), 0.1, 0.16, 0.04)
        for k in range(2):
            self.linen(x0 + 0.13, y + 0.035 + k * 0.042, 2.12, 0.095, 0.12, 0.04)
        self.goods((("Bottle_03", x0 + 0.12, y + 0.035, 1.45, 0.0), ("Glass_Jar_01", x0 + 0.13, y + 0.035, 1.66, 0.0), ("Meal_Bowl", x0 + 0.13, y + 0.035, 1.86, 0.0)))
        # herbs drying on the beam over the cots
        for z in (-2.35, -2.0, -1.62, -1.2):
            self.herbs(1.5 + rng.uniform(-0.03, 0.03), 2.47, z)
        self.side_stool("WardStool", 1.95, -0.52)
        self.candle(1.95, 0.44, -0.52, "WardCandle")
        self.good("Bucket_01", 3.5, 0.0, -1.12, 30.0)
        self.good("SM_Sack_02", 3.48, 0.0, -1.78, 84.0)
        self.solid("HearthSide", (3.2, 0.0, -2.15), (hx - 0.1, 0.35, -0.92), block=0.05)
        for x, z, n in ((-0.2, -0.75, 7), (1.2, -0.75, 9), (2.7, -0.78, 8), (1.75, 2.0, 7)):
            self.rushes(x, 0.0, z, 0.45, 0.25, n)
        # the floor is scrubbed in its middle; mud lies at the door, along the cots' feet and at the walls
        f = 0.005
        self.mark(self.MUD, (0.5, hz - 0.12), (0.25, 0.55), 0.95, f)
        self.mark(self.MUD, (-0.75, -1.2), (1.25, -1.05), 0.75, f + 0.001)
        self.mark(self.MUD, (3.2, -1.2), (1.1, -1.05), 0.75, f + 0.002)
        self.mark(self.MUD, (1.0, 1.9), (3.3, 1.75), 0.75, f + 0.001)
        self.mark(self.LANE, (0.1, 1.0), (-0.75, 0.25), 0.38, f + 0.003, (0.0, 0.5))
        self.mark(self.LANE, (-0.1, 0.25), (2.8, 0.05), 0.4, f + 0.004, (0.0, 1.2))
        self.mark(self.MARK_SOOT, (2.95, -0.62), (2.95, 0.62), 0.42, 0.108)

    def linen(self, x, y, z, hx, hz, h):
        """One folded cloth."""
        self.m("Cloth").framed((x, y + h * 0.5, z), (1, 0, 0), (0, 1, 0), (0, 0, 1), (hx, h * 0.5, hz), 0, LINEN, mode="stone", jitter=0.07)

    def treatment_room(self):
        """The table with its straps, the instruments, the medicine cupboard. The bed, the stool and the chest are pieces."""
        hx, hz = SICK_HALF
        furn, iron = self.m("Furniture"), self.m("Iron")
        # lengthways, so that a man walks from the ward's door past it to the back door
        tx, tz, top = -2.4, -0.62, 0.82
        first = len(furn.mats)
        self.desk("Furniture", "Table", tx, tz, 0.36, 0.86, top)
        furn.mats[first:] = [self.TOP if m == WOOD else m for m in furn.mats[first:]]
        for z in (tz - 0.55, tz + 0.12):                                  # leather straps, hanging loose
            furn.box((tx - 0.37, top, z - 0.03), (tx + 0.37, top + 0.007, z + 0.03), 0, TAR)
            for s in (-1, 1):
                furn.box((tx + s * 0.375 - 0.006, 0.5 if s > 0 else 0.4, z - 0.03), (tx + s * 0.375 + 0.006, top + 0.007, z + 0.03), 1, TAR)
        self.goods((("Book_06", tx + 0.02, top, tz + 0.6, 180.0, 0.7), ("Inkpot_01", tx + 0.26, top, tz + 0.48, 20.0), ("Candle_Dish", tx - 0.26, top, tz + 0.7, 40.0), ("Meal_Bowl", tx + 0.2, top, tz - 0.72, 0.0)))
        self.linen(tx - 0.16, top, tz - 0.72, 0.13, 0.1, 0.035)
        # instruments and jars along the back wall
        levels = (0.44, 0.92, 1.4)
        self.shelving(furn, True, -hz + 0.08, -hz + 0.38, -2.95, -1.05, levels, 1.62, 0.0, (-2.9, -1.1))
        z, a, b, c = -hz + 0.23, levels[0] + 0.035, levels[1] + 0.035, levels[2] + 0.035
        iron.box((-2.8, b, z - 0.05), (-2.35, b + 0.004, z + 0.04), 0, IRON, mode="iron")                         # his saws are the carpenter's
        furn.box((-2.35, b, z - 0.06), (-2.23, b + 0.028, z + 0.06), 0, FRAME)
        for i in range(3):
            iron.box((-2.08 + i * 0.08, b, z - 0.08), (-2.06 + i * 0.08, b + 0.006, z + 0.08), 2, IRON, mode="iron")
        self.goods((("Mortar_01", -1.62, b, z, 30.0), ("Meal_Bowl", -1.36, b, z, 0.0), ("Bottle_03", -1.2, b, z - 0.02, 0.0),
                    ("Glass_Jar_01", -2.72, c, z, 0.0), ("Glass_Jar_02", -2.5, c, z + 0.02, 0.0), ("Glass_Jar_01", -2.3, c, z - 0.02, 0.0), ("Bottle_01", -2.02, c, z, 0.0), ("Bottle_03", -1.88, c, z + 0.03, 0.0), ("Bottle_01", -1.76, c, z - 0.04, 0.0),
                    ("Jug_03", -1.36, c, z, 0.0, 0.34), ("Jug_02", -2.6, a, z, 0.0, 0.5), ("SM_WickedBasket_01a", -2.1, a, z, 90.0), ("Jug_01", -1.42, a, z, 0.0, 0.42), ("Bucket_01", -1.75, 0.0, -hz + 0.62, 0.0, 0.62)))
        for k in range(3):
            self.linen(-2.1, a + 0.05 + k * 0.035, z, 0.1, 0.13, 0.034)
        self.solid("Instruments", (-3.0, 0.0, -hz + 0.05), (-1.0, 1.65, -hz + 0.42), block=0.05)
        cx, z0, z1 = -hx + 0.12, -0.1, 1.05
        furn.box((cx, 0.06, z0 + 0.02), (cx + 0.44, 1.85, z1 - 0.02), 1, TAR)
        for z in (z0, z1 - 0.025):
            for q0, q1 in furn.rows(cx, cx + 0.46, 0.17):
                furn.box((q0 + 0.002, 0.06, z), (q1 - 0.002, 1.85, z + 0.025), 1, WOOD)
        for r0_, r1_ in ((z0 + 0.02, (z0 + z1) * 0.5 - 0.006), ((z0 + z1) * 0.5 + 0.006, z1 - 0.02)):
            for q0, q1 in furn.rows(r0_, r1_, 0.17):
                furn.box((cx + 0.46, 0.12, q0 + 0.002), (cx + 0.485, 1.78, q1 - 0.002), 1, WOOD)
            for yy in (0.35, 1.45):
                furn.box((cx + 0.485, yy, r0_ + 0.03), (cx + 0.505, yy + 0.09, r1_ - 0.03), 2, FRAME)
        furn.box((cx - 0.01, 1.85, z0 - 0.04), (cx + 0.53, 1.9, z1 + 0.04), 2, FRAME)
        iron.box((cx + 0.485, 0.9, (z0 + z1) * 0.5 - 0.05), (cx + 0.51, 1.0, (z0 + z1) * 0.5 + 0.05), 1, IRON, mode="iron")
        self.solid("Cupboard", (cx, 0.0, z0), (cx + 0.5, 1.9, z1), block=0.05)
        self.good("SM_WickedBasket_01a", cx + 0.24, 1.9, 0.75, 85.0)
        self.good("Jug_01", cx + 0.22, 1.9, 0.2, 0.0, 0.4)
        for z in (-2.2, -1.75, -0.95):
            self.herbs(-2.4, 2.47, z)
        self.good("PegRail", PARTITION - 0.03, 1.72, 1.6, 270.0)
        self.good("Cloak_Hung", PARTITION - 0.03, 1.72, 1.35, 270.0)
        f = 0.005
        self.mark(self.LANE, (-0.9, 0.25), (-1.5, 0.1), 0.38, f, (0.0, 0.3))
        self.mark(self.LANE, (-1.5, 0.35), (-1.55, -1.85), 0.36, f + 0.001, (0.0, 0.9))
        self.mark(self.LANE, (-1.6, -1.9), (-3.85, -1.85), 0.36, f + 0.002, (0.0, 0.9))
        self.mark(self.MUD, (-hx + 0.1, -1.85), (-2.6, -1.8), 0.6, f + 0.003)

    def ward_pieces(self):
        """The sick house's furniture, each a piece of its own: prefabs of the interior kit."""
        (sx, sz, y), put = SICK, self.set_piece
        for k, x in enumerate((-0.2, 1.2, 2.62)):                          # heads to the back wall, their feet to the room
            put("Cot_%d" % k, sx + x, sz - 1.78, y, (("Bed_SickCot", 0.0, 0.0, 0.0, 90.0),))
        put("Cot_3", sx + 2.77, sz + 2.36, y, (("Bed_SickCot", 0.0, 0.0, 0.0, 0.0),))
        for k, x in enumerate((0.5, 1.95)):
            put("Screen_%d" % k, sx + x, sz - 1.7, y, (("Screen_Sick", 0.0, 0.0, 0.0, 90.0),))
        put("HearthBrazier", sx + 3.44, sz, y + 0.1, (("CookingStation_SickBrazier", 0.0, 0.0, 0.0, 270.0),))
        put("WardWashStand", sx - 0.53, sz + 2.15, y, (("WashStand", 0.0, 0.0, 0.0, 90.0),))
        put("BedsideStool", sx + 2.4, sz + 1.64, y, (("Seat_KitStool", 0.0, 0.0, 0.0, 10.0),))
        self.piece("WashTub", sx + 3.42, sz + 1.42, base=y)
        self.tub(0.0, 0.0)
        self.end()
        put("DoctorsBed", sx - 2.0, sz + 2.24, y, (("Bed_Good", 0.0, 0.0, 0.0, 180.0),))
        put("DoctorsStool", sx - 2.4, sz + 0.54, y, (("Seat_KitStool", 0.0, 0.0, 0.0, 180.0),))
        self.container("DoctorsChest", "Container_Footlocker", "roomTreatment", sx - 3.62, sz + 1.6, y, 90.0,
                       (("Item_HealingPlant", 2), ("Item_Health_Potion", 1), ("Item_TallowCandle", 2)), "Beginner", "Doctor")
        self.container("WardBox", "Container_WorkerBox_A", "roomWard", sx + 1.49, sz + 2.3, y, 270.0,
                       (("Item_WhittledFigure", 1), ("Item_BoneComb", 1), ("Item_WoodenSpoon", 1)))

    def bucket(self, m, x, z, y=0.0):
        """A stave bucket with a rope handle."""
        for y0, y1, r in ((0.0, 0.13, 0.12), (0.13, 0.27, 0.135)):
            m.log((x, y + y0, z), (x, y + y1, z), r, WOOD, sides=9, rings=2, wobble=0.0)
        m.log((x, y + 0.255, z), (x, y + 0.275, z), 0.115, TAR, sides=9, rings=2, wobble=0.0)
        self.solid("Bucket", (x - 0.13, y, z - 0.13), (x + 0.13, y + 0.27, z + 0.13), block=0.05)

    # -- behind it ---------------------------------------------------------------------------------
    def dead_house(self):
        rng = self.rng
        self.piece("DeadHouse", *DEAD)
        walls, frame, furn = self.m("Walls"), self.m("Frame"), self.m("Furniture")
        hx, hz = DEAD_HALF
        c0, peak, tan = DEAD_ROOF
        roof = lambda x: peak - (x - c0) * tan
        under = lambda x: roof(x) - 0.05
        d0, d1, head = DEAD_DOOR
        kw = {"thick": 0.04}
        hole = (d0, d1, -0.4, head)
        self.planks(walls, True, hz - 0.05, -hx + 0.05, hx - 0.05, -0.25, under, (hole,), **kw)
        self.planks(walls, True, -hz + 0.05, -hx + 0.05, hx - 0.05, -0.25, under, **kw)
        self.planks(walls, False, -hx + 0.05, -hz + 0.05, hz - 0.05, -0.25, under(-hx) - 0.04, **kw)
        self.planks(walls, False, hx - 0.05, -hz + 0.05, hz - 0.05, -0.25, under(hx) - 0.02, **kw)
        for x in (-hx + 0.09, hx - 0.09):
            for z in (-hz + 0.09, hz - 0.09):
                frame.box((x - 0.09, self.gl(x, z) - 0.4, z - 0.09), (x + 0.09, roof(x) - 0.13, z + 0.09), 1, FRAME)
            frame.box((x - 0.08, roof(x) - 0.28, -hz + 0.05), (x + 0.08, roof(x) - 0.13, hz - 0.05), 2, FRAME)
        self.trim(True, hz - 0.05, d0, d1, -0.3, head, thick=0.15, w=0.1, sill=False)
        yaw = -100.0
        self.leaf("Leaf", (d1 + 0.02, 0.05, hz + 0.05), yaw, 1.3, head - 0.08)
        w = 0.08
        self.wall_box("Wall_N", True, hz - 0.06, w, -hx, hx, -0.3, 2.4, ((d0, d1, -0.3, head),))
        self.wall_box("Wall_S", True, -hz + 0.06, w, -hx, hx, -0.3, 2.4)
        self.wall_box("Wall_W", False, -hx + 0.06, w, -hz, hz, -0.3, 2.7)
        self.wall_box("Wall_E", False, hx - 0.06, w, -hz, hz, -0.3, 2.2)
        r0, r1, length = -hz - 0.25, hz + 0.35, hx + 0.2 - c0
        runs = [r0 + 0.3 + i * (r1 - r0 - 0.6) / 5.0 for i in range(6)]
        self.slope("z", c0, peak, tan, 1, r0, r1, length, rafters=runs, pale=((3, 0.4, 1, 0.9),))
        self.pitched("Roof", "z", c0, peak, tan, 1, r0, r1, length)
        # three coffins on bearers, two of them one on the other
        for z in (-1.2, 0.3):
            furn.box((-1.4, -0.05, z - 0.05), (-0.6, 0.1, z + 0.05), 0, FRAME)
            furn.box((0.5, -0.05, z - 0.35), (1.3, 0.1, z - 0.25), 0, FRAME)
        y = 0.1
        y += self.coffin(furn, -1.0, y, -0.45, mat=WOOD)
        for z in (-1.1, 0.2):
            furn.box((-1.28, y, z - 0.03), (-0.72, y + 0.04, z + 0.03), 0, FRAME)
        self.coffin(furn, -1.0, y + 0.04, -0.42, mat=TIP, yaw=2.0)
        self.coffin(furn, 0.95, 0.1, -0.75, mat=WOOD, yaw=-3.0, turn=True)
        self.solid("Coffins_W", (-1.42, 0.0, -1.55), (-0.62, 1.0, 0.68), block=0.05)
        self.solid("Coffin_E", (0.55, 0.0, -1.85), (1.35, 0.56, 0.35), block=0.05)
        self.anchor("doorDead", d0, d1, 0.0, head, hz - 0.1, hz)
        self.anchor("deadRoom", 0.0, 0.0, 1.2, 180.0)
        self.end()

        self.piece("Stakes", -48.72, -18.9)                                # numbers for graves nobody has dug yet
        props = self.m("Props")
        wall_z = DEAD[1] + DEAD_HALF[1] - self._w[2] + 0.02
        for i in range(6):
            x = -0.27 + i * 0.1
            g = self.gl(x, 0.0)
            top = rng.uniform(1.25, 1.5)
            a, b = (x, g - 0.02, rng.uniform(-0.02, 0.08)), (x + rng.uniform(-0.04, 0.04), g + top, wall_z + 0.05)
            props.beam(a, b, 0.075, 0.03, WOOD if i % 3 else PALE, up=(0.0, 0.2, 1.0))
            d = [b[k] - a[k] for k in range(3)]
            for j in range(1 + i % 4):                                    # notches: a count, no writing
                p = [a[k] + d[k] * (0.72 + j * 0.045) for k in range(3)]
                props.box((p[0] - 0.038, p[1] - 0.006, p[2] + 0.01), (p[0] + 0.038, p[1] + 0.006, p[2] + 0.021), 0, TAR, skip=((2, 0),))
        self.solid("Stakes", (-0.35, 0.0, wall_z), (0.35, 1.45, 0.08), block=0.05)
        self.end()

        self.piece("Handcart", -49.15, -17.35, 4.0)
        props = self.m("Props")
        r = 0.42
        f = Frame((0.0, self.gl(0.0, 0.0) + r + 0.02, 0.0), 0.0, -9.5)
        self.cart(props, f)
        self.solid("Bed", (-0.72, 0.0, -0.85), (0.72, 0.95, 0.85), block=0.05)
        self.solid("Shafts", (-0.5, 0.0, 0.85), (0.5, 0.42, 2.25), block=0.05)
        self.end()

    # -- the yard ----------------------------------------------------------------------------------
    def yard(self):
        rng = self.rng
        self.piece("LogStack", -51.15, -10.8)
        logs, props = self.m("Logs"), self.m("Props")
        r, n = 0.25, 5
        for row in range(3):
            for i in range(n - row):
                x = -(n - 1 - row) * r * 1.02 + i * r * 2.04
                y = 0.14 + r + row * r * 1.75
                half = 2.55 + rng.uniform(-0.18, 0.12)
                g = self.gl(x, 0.0)
                self.trunk(logs, (x, g + y, -half), (x + rng.uniform(-0.02, 0.02), g + y, half + rng.uniform(-0.1, 0.1)), r * rng.uniform(0.92, 1.0), sides=9, rings=4)
        for z in (-1.6, 1.6):
            props.box((-1.35, self.gl(0.0, z) - 0.1, z - 0.09), (1.35, self.gl(0.0, z) + 0.15, z + 0.09), 0, FRAME)
            for s in (-1, 1):
                props.log((s * 1.32, self.gl(s * 1.32, z) - 0.4, z), (s * 1.36, self.gl(s * 1.32, z) + 0.85, z), 0.055, FRAME, sides=7, rings=2, wobble=0.0)
        for k, (w, y0, y1) in enumerate(((1.3, -0.1, 0.65), (1.05, 0.65, 1.08), (0.78, 1.08, 1.5))):
            self.solid("Row_%d" % k, (-w, y0, -2.6), (w, y1, 2.6), block=0.05 if k == 0 else None)
        self.end()

        self.piece("HewingBeam", *BEAM)
        props = self.m("Props")
        top = 0.62
        for x in (-1.4, 1.4):
            self.trestle(props, x, 0.0, top, half=0.36, spread=0.36, foot=self.gl)
        self.hewn(props, -2.0, 2.0, top, 0.16)
        self.slips(self.m("Chips"), 0.0, 0.05, 1.7, 0.85, 60)
        self.solid("Beam", (-2.0, 0.0, -0.2), (2.0, top + 0.32, 0.2), block=0.05)
        self.anchor("workBeam", 0.35, 0.0, 0.62, 180.0)
        self.end()

        self.piece("HewingBlock", *BLOCK)
        props, logs, iron = self.m("Props"), self.m("Logs"), self.m("Iron")
        g = self.gl(0.0, 0.0)
        self.trunk(logs, (0.0, g - 0.12, 0.0), (0.0, g + 0.55, 0.0), 0.32, sides=12, rings=3, wobble=0.008)
        a, b = (0.03, g + 0.56, 0.05), (0.5, g + 0.98, 0.3)
        props.log(a, b, 0.018, WOOD, sides=6, rings=2, wobble=0.0)
        d = norm([b[i] - a[i] for i in range(3)])
        iron.framed((0.03, g + 0.6, 0.05), norm((-d[2], 0.0, d[0])), (0.0, 1.0, 0.0), norm((d[0], 0.0, d[2])), (0.022, 0.1, 0.06), 0, IRON, mode="iron")
        self.slips(self.m("Chips"), 0.1, 0.1, 0.95, 0.85, 34)
        self.solid("Block", (-0.3, 0.0, -0.3), (0.3, g + 0.56, 0.3), block=0.05)
        self.anchor("workBlock", 0.05, 0.0, 0.88, 180.0)
        self.anchor("seatLog", SEAT_LOG[0] - BLOCK[0], 0.0, SEAT_LOG[1] - BLOCK[1], SEAT_LOG[2])
        self.end()

        self.piece("Brazier", -39.3, -8.8)
        iron, coal = self.m("Iron"), self.m("Coal")
        g = self.gl(0.0, 0.0)
        low, rim, rb, rt = g + 0.17, g + 0.78, 0.2, 0.31
        for y, r in ((low, rb), (low + 0.3, rb + (rt - rb) * 0.5), (rim - 0.06, rt - 0.01)):
            for k in range(12):                                           # flat hoops
                t = 2.0 * math.pi * (k + 0.5) / 12
                u = (math.cos(t), 0.0, math.sin(t))
                iron.framed((r * u[0], y, r * u[2]), (-u[2], 0.0, u[0]), (0.0, 1.0, 0.0), u, (r * math.tan(math.pi / 12) + 0.004, 0.022, 0.005), 0, IRON, mode="iron")
        for k in range(12):
            t = 2.0 * math.pi * k / 12
            c, s = math.cos(t), math.sin(t)
            iron.beam((rb * c, low, rb * s), ((rt + 0.012) * c, rim, (rt + 0.012) * s), 0.034, 0.01, IRON, up=(c, 0.0, s))
        for k in range(3):
            t = 2.0 * math.pi * k / 3 + 0.4
            iron.beam((rb * math.cos(t), low + 0.02, rb * math.sin(t)), ((rb + 0.1) * math.cos(t), g - 0.05, (rb + 0.1) * math.sin(t)), 0.035, 0.035, IRON)
        iron.log((0.0, low - 0.012, 0.0), (0.0, low + 0.012, 0.0), rb, IRON, sides=12, rings=2, wobble=0.0)
        self.lumps(coal, 0.0, low + 0.14, 0.0, 0.2, 0.2, 0.14, 26, size=(0.09, 0.15))
        for k in range(4):
            t = k * 0.8
            coal.log((0.16 * math.cos(t), low + 0.24 + k * 0.03, 0.16 * math.sin(t)), (-0.17 * math.cos(t), low + 0.3 + k * 0.035, -0.17 * math.sin(t)), 0.035, TAR, sides=6, rings=2, wobble=0.0)
        self.light("BrazierFire", (0.0, rim + 0.05, 0.0))
        self.solid("Brazier", (-0.3, g, -0.3), (0.3, rim, 0.3), block=0.1)
        self.end()

        # kit rocks at the bank's foot, where the earth has come away from them
        self.piece("BankRocks", ROCKS[0][1], ROCKS[0][2], 0.0, 0.0)
        ox, oz = self._w[0], self._w[2]
        for kit, x, z, lift, scale, yaw, tilt in ROCKS:
            y = self.g.at(x, z) + lift
            a, b = math.radians(yaw) * 0.5, math.radians(tilt) * 0.5
            turn = [math.cos(a) * math.sin(b), math.sin(a) * math.cos(b), -math.sin(a) * math.sin(b), math.cos(a) * math.cos(b)]    # yaw after tilt, x y z w
            self._p["rocks"].append({"kit": kit, "position": [round(x - ox, 4), round(y, 4), round(z - oz, 4)], "rotation": [round(v, 5) for v in turn], "scale": [scale] * 3})
            for _ in range(3):                                            # and small ones come away with it
                sx, sz, h = x + self.rng.uniform(0.3, 1.1), z + self.rng.uniform(-0.9, 0.9), self.rng.uniform(0.1, 0.22)
                self.m("Chips").stone((sx - ox, self.g.at(sx, sz) + h * 0.25, sz - oz), (h * 1.6, h, h * 1.3), yaw=self.rng.uniform(-1.5, 1.5))
        self.end()

    def hewn(self, m, x0, x1, y, half):
        """A log being squared: two faces cut pale, the bark still on the edges of one end."""
        m.box((x0, y, -half), (x1, y + half * 2.0, half), 0, TIP)
        for s0, s1 in ((x0 + 0.03, x0 + 1.5),):
            for sy in (0.0, half * 2.0):
                m.framed(((s0 + s1) * 0.5, y + sy, -half), (1.0, 0.0, 0.0), norm((0.0, 1.0, -1.0 if sy else 1.0)), norm((0.0, 1.0 if sy else -1.0, -1.0)), ((s1 - s0) * 0.5, 0.05, 0.02), 0, LOG)

    def build(self):
        self.saw_stage()
        self.shop()
        self.shed()
        self.sick_house()
        self.dead_house()
        self.yard()
        self.ward_pieces()

    def restricted(self):
        out = []
        for area, name, piece, box in RESTRICTED:
            if piece not in self.pieces:
                raise RuntimeError("restricted box '%s': no piece '%s'" % (name, piece))
            out.append({"area": area, "name": name, "piece": piece, "frame": [0.0, 0.0, 0.0], "box": [round(v, 3) for v in box]})
        return out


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


def main(out=None):
    source = _HERE if out is None else out
    out = os.path.dirname(_HERE) if out is None else out
    site = TimberYard()
    site.build()

    name = "TimberYard"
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
    for piece, points, light, at in NIGHT_LIGHTS:   # not `name`: that is the files'
        site.pieces[piece][points].append({"name": light, "position": list(at), **({"out": [0.0, 0.0, 0.0]} if points == "lanterns" else {})})
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors, "restricted": site.restricted(), "containers": site.containers}
    # written out in full first, so nothing can fail between the FBX and its parts file: the two must never be a version apart
    text = json.dumps(parts, indent=1)
    export(objects, os.path.join(out, name + ".fbx"))
    with open(os.path.join(out, name + ".json"), "w") as f:
        f.write(text)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(source, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "parts": triangles, "total": parts["total"], "split": site.split}


if __name__ == "__main__":
    folder = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None
    result = main(folder)
    print("timber yard:", json.dumps(result["pieces"]), "total", result["total"])
    print("inside (faces inside, in all, triangles the cuts added):", json.dumps(result["split"]))
    print("largest parts:", sorted(result["parts"].items(), key=lambda p: -p[1])[:24])
