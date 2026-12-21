"""Area 1 camp gates: the arrival towers with their gangway, the compound gate, the fort gate, the fields gate, the
quarry toll gate and the wood gate, each built piece by piece (gateway, leaves, towers, toll bar, chopping block...).

Run in Blender (5.x):  blender -b -P build_camp_gates.py
or from a session:      runpy.run_path(r"...\\build_camp_gates.py", run_name="__main__")

Reads   camp_gates_ground.json (Tools/World/Capture Camp Gates Ground: each gate's place, yaw and the ground round it)
Writes  ../CampGates.fbx, ../CampGates.json (per gate: its pieces with their meshes, colliders, Not Walkable volumes,
        lanterns and lights, the pose CampGatesBuilder and the tests read) and CampGates.blend (the built objects
        only: this script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's, reached through the dock gate's script,
which this script loads as a library and never changes (DockGate and WildernessGate keep their own build). In Unity
the round logs' slot (Wh_Frame) is remapped to the palisade's wood, as on the dock gate, and the cloth slot (Wh_Tarp)
to straw (the fields gate's sheaf); the arrival banner takes the camp's flag.

Frame of each gate (its prefab's): x along the road, y up, z across the opening; origin on the ground in the
opening's middle (the captured ground's groundY), turned by the gate's yaw. +x is the side GATES_CONCEPTS.md ->
Build brief gives (into the camp at arrival, compound and wood; out at fort, fields and quarry). Every piece is
modelled round its own origin, set on the captured ground where it stands; a leaf's origin is its hinge, its yaw
its swing. Sizes the game depends on are the constants of each gate's block.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_DOCK = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "dock gate", "Source~", "build_dock_gate.py"),
                       run_name="dock_gate_lib")
_LIB = _DOCK["_LIB"]
Mesh, norm, cross, materials, export, to_blender, _normal = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender", "_normal"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "TARP"))
MAX_BOARD = _LIB["MAX_BOARD"]
cone = _DOCK["cone"]
LOG = FRAME                           # round logs: the palisade's wood in Unity
STRAW = TARP                          # remapped to M_Camp_Straw in the model importer
CHALK = PALE                          # the pale shingle tint: chalk tallies

NAME = "CampGates"
GROUND_FILE = "camp_gates_ground.json"

# How each part meets the NavMesh bake: thin iron, rope, straw and cloth are left out; everything else is Not Walkable
# (posts, leaves, props: none of it is walked on; the towers' platforms are out of reach).
IGNORED = ("Iron", "Rope", "Straw", "Banner")

# --- Arrival gate (Camp Edge: CampEdge/ArrivalGate; +x into the camp) ------------------------------------------
ARR_TOWER_Z = 3.965                  # tower axes either side of the road (the palisade's two line ends)
ARR_TOWER = 1.25                     # half side of a crib (2.5 m square)
ARR_LOG_R = 0.15                     # crib logs; their ends project past the corners
ARR_PROJECT = 0.16
ARR_FLOOR = 6.0                      # platforms' and gangway's deck top above the origin's ground
ARR_BREAST = 1.15                    # breastwork of pointed logs above the deck
ARR_ROOF_EAVE, ARR_ROOF_RISE = 2.2, 1.15
ARR_ROOF_R = 1.62                    # roof's half side at the eave
ARR_GANG_W = 1.5                     # gangway's deck width
ARR_LEAF = (2.6, 3.0)                # width, height: hung at the towers' road face, folded back flat against their inner faces
ARR_NOTICE = (2.3, -4.75)            # notice post at the south tower's camp face

# --- Compound gate (Sites: CompoundGate; +x into the compound) -------------------------------------------------
CMP_WIDTH = 5.0
CMP_POST_R = 0.26
CMP_POST_TOPS = (5.0, 5.35)          # south, north
CMP_CLEAR = 4.2
CMP_LEAF = (2.2, 3.2)
CMP_SWING = 3.0                      # degrees off the road's line: the south leaf meets the guard post's fence
CMP_LANTERN = (-0.78, 2.75)          # x, y of the lantern's hook, on the north post's road side

# --- Fort gate (Sites: RampGate; +x out, up the ramp) ----------------------------------------------------------
FRT_WIDTH = 5.5
FRT_POST = 0.34                      # squared posts
FRT_POST_TOP = 4.75
FRT_CLEAR = 4.1
FRT_TOP_LOGS = 13
FRT_TOP_R = 0.11
FRT_TOP_TOPS = (5.55, 5.9)           # pointed logs on the lintel: lowest and highest point
FRT_LEAF = (2.55, 3.4)
FRT_SWING = 8.0                      # the leaves open into the camp, down the slope (the ramp rises outside)
FRT_TORCH_Y = 2.55

# --- Fields gate (Sites: RampGate/FieldsGate; +x out, the plain) -----------------------------------------------
FLD_WIDTH = 5.17
FLD_POST_R = 0.2
FLD_POST_TOPS = (3.95, 4.15)
FLD_CLEAR = 3.6
FLD_SHEAF = (2.55, 3.2)              # the straw sheaf's foot and top under the lintel's middle
FLD_HURDLE = (-0.62, 3.45, 2.1, 1.15)  # leaning against the palisade inside: x, z of its south end, length, height
FLD_BOX = (-0.75, -3.7)

# --- Quarry gate (Sites: QuarryGate; +x out, the quarry road) --------------------------------------------------
QRY_WIDTH = 5.3                      # no lintel: two propped posts
QRY_POST_R = 0.24
QRY_POST_TOPS = (3.7, 4.0)
QRY_PROP = (1.55, 2.55)              # each prop: its foot this far out along +x, its top this high on the post
QRY_BAR_X = -2.4                     # toll bar inside, on two trestles, south of the racket guard's spot
QRY_BAR_Z = (-2.75, -8.3)
QRY_TRESTLES = (-3.4, -7.4)
QRY_BAR_Y = 0.95
QRY_BUCKET = (-0.85, -3.1)

# --- Wood gate (Sites: WoodGate; +x into the camp, downhill) ---------------------------------------------------
WD_WIDTH = 5.6
WD_POST_R = 0.25
WD_POST_TOPS = (4.4, 4.65)
WD_CLEAR = 3.75
WD_LINTEL_R = 0.2
WD_LEAF = (4.9, 3.0)                 # one leaf of saplings, folded flat against the outside of the palisade, north
WD_BLOCK = (1.45, -3.35)
WD_HORN_Y = 1.85


class Ground:
    """The captured ground of one gate: heights above the origin's on a grid in the gate's frame."""

    def __init__(self, entry):
        self.half, self.step = entry["half"], entry["step"]
        self.h = entry["heights"]
        self.n = len(self.h)

    def at(self, x, z):
        fx = min(max((x + self.half) / self.step, 0.0), self.n - 1.001)
        fz = min(max((z + self.half) / self.step, 0.0), self.n - 1.001)
        i, j = int(fx), int(fz)
        tx, tz = fx - i, fz - j
        a = self.h[i][j] * (1 - tz) + self.h[i][j + 1] * tz
        b = self.h[i + 1][j] * (1 - tz) + self.h[i + 1][j + 1] * tz
        return a * (1 - tx) + b * tx

    def low(self, x, z, r):
        return min(self.at(x + dx * r, z + dz * r) for dx in (-1, 0, 1) for dz in (-1, 0, 1))


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


class Piece:
    """One movable piece: its origin on the ground at gate (x, z) (or `y` above the gate's origin), turned `yaw`
    (Unity's sense). Its meshes and boxes are in its own frame."""

    def __init__(self, gate, name, x, z, yaw, y):
        self.gate = gate
        self.name = name
        self.y = gate.ground.at(x, z) if y is None else y
        self.x, self.z, self.yaw = x, z, yaw
        a = math.radians(yaw)
        self.ca, self.sa = math.cos(a), math.sin(a)
        self.meshes = _Meshes(gate.rng)
        self.colliders, self.not_walkable, self.lights, self.lanterns = [], [], [], []

    def to_gate(self, lx, lz):
        return self.x + lx * self.ca + lz * self.sa, self.z - lx * self.sa + lz * self.ca

    def g(self, lx, lz):
        """The ground under a point of this piece, in its frame."""
        return self.gate.ground.at(*self.to_gate(lx, lz)) - self.y

    def gy(self, y):
        """A height above the gate's origin, in this piece's frame."""
        return y - self.y

    def box(self, name, centre, size, euler=(0.0, 0.0, 0.0), block=None, solid=True):
        if solid:
            self.colliders.append({"name": name, "centre": [round(c, 4) for c in centre], "size": [round(abs(c), 4) for c in size],
                                   "euler": [round(c, 3) for c in euler]})
        if block is not None:
            self.not_walkable.append({"name": name, "centre": [round(centre[0], 4), round(max(centre[1], 0.6), 4), round(centre[2], 4)],
                                      "size": [round(abs(size[0]) + block, 4), round(max(abs(size[1]), 1.2), 4), round(abs(size[2]) + block, 4)],
                                      "euler": [round(c, 3) for c in euler]})

    def strut(self, name, a, b, thick, block=None):
        """A box along a slanting timber from a to b (this piece's frame)."""
        mid = [(a[k] + b[k]) * 0.5 for k in range(3)]
        length = math.sqrt(sum((b[k] - a[k]) ** 2 for k in range(3)))
        pitch = math.degrees(math.asin((b[1] - a[1]) / length))
        turn = math.degrees(math.atan2(b[0] - a[0], b[2] - a[2]))
        self.box(name, mid, (thick, thick, length), euler=(-pitch, turn, 0.0), block=block)

    def light(self, name, p):
        self.lights.append({"name": name, "position": [round(c, 3) for c in p]})

    def lantern(self, name, p, out):
        self.lanterns.append({"name": name, "position": [round(c, 3) for c in p], "out": [round(c, 3) for c in out]})

    def entry(self, gate_name):
        meshes = []
        for part, mesh in self.meshes.items():
            if not mesh.faces:
                continue
            meshes.append({"object": "%s_%s_%s" % (gate_name, self.name, part), "part": part,
                           "nav": "ignore" if part in IGNORED else "notWalkable"})
        return {"name": self.name, "position": [round(self.x, 4), round(self.y, 4), round(self.z, 4)], "yaw": round(self.yaw, 3),
                "meshes": meshes, "walk": [], "colliders": self.colliders, "notWalkable": self.not_walkable,
                "lanterns": self.lanterns, "lights": self.lights, "goods": []}


# --------------------------------------------------------------------------------------------- shapes

def pointed_board(m, s, z, bottom, top, w, t, mat, rng, tip=0.16):
    """An upright board with an axe-cut point, its face across z."""
    m.box((s - w * 0.5, bottom, z - t * 0.5), (s + w * 0.5, top - tip, z + t * 0.5), 1, mat)
    apex = s + rng.uniform(-0.02, 0.02)
    corners, local = [], []
    for i in range(8):
        bx, by, bz = i & 1, (i >> 1) & 1, (i >> 2) & 1
        zz = z + (t * 0.5 if bz else -t * 0.5)
        c = [apex, top, zz] if by else [s + (w * 0.5 if bx else -w * 0.5), top - tip, zz]
        corners.append(c)
    mid = [sum(c[k] for c in corners) / 8.0 for k in range(3)]
    local = [[c[k] - mid[k] for k in range(3)] for c in corners]
    m.hexa(corners, local, 1, mat)


def pointed_log(m, x, z, bottom, top, r, mat, rng, sides=7, rings=3):
    point = rng.uniform(0.2, 0.3)
    m.log((x, bottom, z), (x + rng.uniform(-0.01, 0.01), top - point, z + rng.uniform(-0.01, 0.01)), r, mat, sides=sides, rings=rings, wobble=0.006)
    cone(m, x, z, top - point - 0.004, top, r * 0.98, mat, sides=sides, lean=(rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03)))


def lash(m, x, y, z, r):
    """Three turns of rope round an upright post."""
    for k in range(3):
        m.ring((x, y + k * 0.035, z), r + 0.012, 0.014, ROPE, segs=10, sides=4)


def basket(m, x, y, z, r=0.17):
    """An iron fire basket: two hoops, bars, a pan and charred wood; `y` its rim."""
    for yy, rr in ((y - 0.22, r * 0.75), (y, r)):
        m.ring((x, yy, z), rr, 0.014, IRON, segs=10, sides=4)
    for k in range(8):
        a = 2.0 * math.pi * k / 8.0
        m.log((x + r * 0.72 * math.cos(a), y - 0.23, z + r * 0.72 * math.sin(a)), (x + r * math.cos(a), y + 0.01, z + r * math.sin(a)),
              0.01, IRON, sides=4, rings=2, wobble=0.0)
    m.log((x, y - 0.24, z), (x, y - 0.21, z), r * 0.74, IRON, sides=8, rings=2, wobble=0.0)
    for k in range(3):
        a = m.rng.uniform(0.0, math.pi)
        lift = y - 0.18 + k * 0.04
        m.log((x - 0.12 * math.cos(a), lift, z - 0.12 * math.sin(a)), (x + 0.12 * math.cos(a), lift + 0.03, z + 0.12 * math.sin(a)),
              0.03, TAR, sides=5, rings=2, wobble=0.0)


def hip_roof(m, cx, cz, eave, rise, R, rng, courses=6):
    """A four-sided roof of shingle courses: each slope a stack of boards narrowing to the apex, a pole down each hip."""
    slope = math.hypot(R, rise)
    step = slope / courses
    for o in ((1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)):
        a = (-o[1], 0.0, o[0])                                        # along the eave
        up = norm((-o[0] * R, rise, -o[1] * R))                       # up the slope
        n = norm((o[0] * rise, R, o[1] * rise))                        # out of the slope
        for k in range(courses):
            t = (k + 0.5) / courses
            half = R * (1.0 - t) + 0.08
            c = [cx + o[0] * R + up[0] * step * (k + 0.5) + n[0] * 0.02, eave + up[1] * step * (k + 0.5) + n[1] * 0.02,
                 cz + o[1] * R + up[2] * step * (k + 0.5) + n[2] * 0.02]
            m.framed(c, a, n, up, (half, 0.02, step * 0.62), 0, SHINGLE if (k + rng.randrange(2)) % 3 else PALE)
    apex = (cx, eave + rise + 0.03, cz)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.log((cx + sx * R, eave + 0.04, cz + sz * R), apex, 0.05, LOG, sides=5, rings=2, wobble=0.0)
    m.box((cx - 0.09, eave + rise - 0.04, cz - 0.09), (cx + 0.09, eave + rise + 0.12, cz + 0.09), 1, WOOD)


def leaf(p, kind, width, height, face, rng):
    """A gate leaf along the piece's +x from its hinge (the origin), boards standing on the ground under each (a
    leaf folded back over falling ground reaches down to it), the brace on the `face` side (+1 / -1 along z).
    Kinds: plank (pointed boards on a Z brace), log (upright logs on a Z brace), sapling (pointed saplings lashed
    on a Z brace). Returns the boards' lowest and highest point."""
    m = p.meshes["Leaf"]
    if kind == "plank":
        w, t, r = MAX_BOARD * 0.92, 0.05, 0.0
    elif kind == "log":
        w, t, r = 0.2, 0.2, 0.1
    else:
        w, t, r = 0.135, 0.13, 0.065
    count = max(2, int(round(width / w)))
    step = width / count
    lows, highs = [], []
    for i in range(count):
        s = step * (i + 0.5)
        bottom = min(p.g(s, -0.1), p.g(s, 0.1)) + 0.05
        top = max(height, bottom + height - 0.3) + rng.uniform(-0.08, 0.06)
        lows.append(bottom)
        highs.append(top)
        if kind == "plank":
            pointed_board(m, s, 0.0, bottom, top, step - 0.006, t, WOOD, rng)
        elif kind == "log":
            m.log((s, bottom, 0.0), (s + rng.uniform(-0.01, 0.01), top, rng.uniform(-0.01, 0.01)), step * 0.5 * rng.uniform(0.93, 1.03), LOG,
                  sides=7, rings=3, wobble=0.006)
        else:
            pointed_log(m, s, 0.0, bottom, top, step * 0.5 * rng.uniform(0.85, 1.0), LOG, rng, sides=6, rings=2)
    # the brace: two cross members following the leaf's slope and a diagonal from the hinge's foot to the free end's head
    b0, b1, h0, h1 = lows[0], lows[-1], min(highs[0], lows[0] + height), min(highs[-1], lows[-1] + height)
    zf = face * (t * 0.5 + (0.03 if kind == "plank" else 0.05))
    low = (b0 + 0.5, b1 + 0.5)
    high = (h0 - 0.55, h1 - 0.55)
    braces = p.meshes["Leaf"]
    for y0, y1 in (low, high):
        if kind == "plank":
            braces.beam((-0.02, y0, zf), (width + 0.02, y1, zf), 0.05, 0.15, WOOD)
        else:
            braces.log((-0.05, y0, zf), (width + 0.05, y1, zf), 0.05, LOG, sides=6, rings=3, wobble=0.004)
    if kind == "plank":
        braces.beam((0.12, low[0] + 0.08, zf), (width - 0.12, high[1] - 0.08, zf), 0.05, 0.14, WOOD)
        iron = p.meshes["Iron"]
        for y0 in (low[0], high[0]):                                     # hinge straps on the other face
            iron.box((-0.03, y0 - 0.03, -zf - face * 0.012), (0.75, y0 + 0.03, -zf + face * 0.012), 0, IRON, mode="iron")
    else:
        braces.log((0.1, low[0] + 0.05, zf), (width - 0.1, high[1] - 0.05, zf), 0.045, LOG, sides=6, rings=3, wobble=0.004)
        rope = p.meshes["Rope"]
        for s in (step * 0.5, width - step * 0.5):
            for y0, y1 in (low, high):
                y = y0 + (y1 - y0) * s / width
                for k in range(3):
                    rope.box((s - step * 0.5 - 0.02, y - 0.04 + k * 0.035, -face * (t * 0.5 + 0.02)), (s + step * 0.5 + 0.02, y - 0.02 + k * 0.035, zf + 0.05 * face), 0, ROPE)
    lo, hi = min(lows), max(highs)
    p.box("Leaf", (width * 0.5, (lo + hi) * 0.5, zf * 0.5), (width + 0.1, hi - lo, t + 0.12), block=0.3)
    return lo, hi


def crate(m, x, y, z, size, yaw, rng):
    """A plank crate standing at (x, y, z): its body and battens along the edges."""
    a = math.radians(yaw)
    ax, az = (math.cos(a), 0.0, -math.sin(a)), (math.sin(a), 0.0, math.cos(a))
    h = size * 0.5
    c = (x, y + h, z)
    m.framed(c, ax, (0.0, 1.0, 0.0), az, (h, h, h), 0, WOOD)
    for sx in (-1, 1):
        for sz in (-1, 1):
            o = [c[k] + ax[k] * sx * (h - 0.02) + az[k] * sz * (h - 0.02) for k in range(3)]
            m.framed(o, ax, (0.0, 1.0, 0.0), az, (0.035, h + 0.005, 0.035), 1, TAR)
    for sy in (-1, 1):
        for sz in (-1, 1):
            o = [c[0] + az[0] * sz * (h - 0.02), c[1] + sy * (h - 0.02), c[2] + az[2] * sz * (h - 0.02)]
            m.framed(o, ax, (0.0, 1.0, 0.0), az, (h + 0.005, 0.035, 0.035), 0, TAR)


# --------------------------------------------------------------------------------------------- gates

class Gate:
    def __init__(self, entry, seed):
        self.name = entry["name"]
        self.entry = entry
        self.ground = Ground(entry)
        self.rng = random.Random(seed)
        self.pieces = []

    def piece(self, name, x, z, yaw=0.0, y=None):
        p = Piece(self, name, x, z, yaw, y)
        self.pieces.append(p)
        return p

    def posts(self, p, half, radius, tops, deep=1.2, part="Gateway"):
        """Two round posts on the opening's sides (z = -half, +half), each buried `deep` under its lowest ground."""
        m, rng = p.meshes[part], self.rng
        for side, top in ((-1, tops[0]), (1, tops[1])):
            z = side * half
            bottom = self.ground.low(0.0, z, radius) - p.y - deep
            m.log((0.0, bottom, z), (rng.uniform(-0.02, 0.02), top, z + rng.uniform(-0.02, 0.02)), radius, LOG, sides=10, rings=6)
            p.box("Post_" + ("S" if side < 0 else "N"), (0.0, (top + bottom) * 0.5, z), (radius * 2.0, top - bottom, radius * 2.0))
        return m

    def result(self):
        return {"name": self.name, "feature": self.entry["feature"], "centre": self.entry["centre"], "yaw": self.entry["yaw"],
                "groundY": self.entry["groundY"], "pieces": [p.entry(self.name) for p in self.pieces]}


def arrival(g):
    rng = g.rng
    for name, side in (("Tower_S", -1), ("Tower_N", 1)):
        p = g.piece(name, 0.0, side * ARR_TOWER_Z)
        crib, roof = p.meshes["Crib"], p.meshes["Roof"]
        floor = p.gy(ARR_FLOOR)
        c = ARR_TOWER - ARR_LOG_R
        bottom = min(p.g(x, z) for x in (-ARR_TOWER, 0.0, ARR_TOWER) for z in (-ARR_TOWER, 0.0, ARR_TOWER)) - 0.3
        y, course = bottom, 0
        reach = ARR_TOWER + ARR_PROJECT
        while y < floor - 0.32:
            for s in (-1, 1):
                if course % 2 == 0:
                    crib.log((-reach - rng.uniform(0, 0.06), y, s * c), (reach + rng.uniform(0, 0.06), y + rng.uniform(-0.01, 0.01), s * c), ARR_LOG_R * rng.uniform(0.94, 1.04),
                             LOG, sides=7, rings=2, wobble=0.01)
                else:
                    crib.log((s * c, y, -reach - rng.uniform(0, 0.06)), (s * c, y + rng.uniform(-0.01, 0.01), reach + rng.uniform(0, 0.06)), ARR_LOG_R * rng.uniform(0.94, 1.04),
                             LOG, sides=7, rings=2, wobble=0.01)
            y += ARR_LOG_R
            course += 1
        # the platform: joists and a plank deck over the crib's top, a little out over its sides
        top = floor - 0.06
        for x0, x1 in crib.rows(-ARR_TOWER - 0.2, ARR_TOWER + 0.2, 0.15):
            crib.box((x0 + 0.003, top, -ARR_TOWER - 0.2 - rng.uniform(0, 0.05)), (x1 - 0.003, floor, ARR_TOWER + 0.2 + rng.uniform(0, 0.05)), 2, WOOD)
        for z in (-c, 0.0, c):
            crib.box((-ARR_TOWER - 0.15, top - 0.18, z - 0.08), (ARR_TOWER + 0.15, top, z + 0.08), 0, WOOD)
        # breastwork of pointed logs round the deck, open where the gangway lands
        e = ARR_TOWER + 0.12
        r = 0.085
        for k in range(4):
            for i in range(16):
                t = -e + 2.0 * e * (i + 0.5) / 16.0
                x, z = [(t, -e), (t, e), (-e, t), (e, t)][k]
                if k == (1 if side < 0 else 0) and abs(t) < ARR_GANG_W * 0.5 + 0.05:
                    continue                                    # the gangway's landing, on the side facing the other tower
                pointed_log(crib, x, z, floor - 0.35, floor + ARR_BREAST + rng.uniform(-0.06, 0.08), r * rng.uniform(0.9, 1.05), LOG, rng, sides=5, rings=2)
        for k in range(4):
            a, b = [((-e + 0.1, -e + 0.12), (e - 0.1, -e + 0.12)), ((-e + 0.1, e - 0.12), (e - 0.1, e - 0.12)),
                    ((-e + 0.12, -e + 0.1), (-e + 0.12, e - 0.1)), ((e - 0.12, -e + 0.1), (e - 0.12, e - 0.1))][k]
            crib.log((a[0], floor + 0.75, a[1]), (b[0], floor + 0.76, b[1]), 0.045, LOG, sides=5, rings=2, wobble=0.004)
        # the roof: four corner posts, plates and a shingle hip roof
        q = 0.14
        for sx in (-1, 1):
            for sz in (-1, 1):
                x, z = sx * (ARR_TOWER - 0.05), sz * (ARR_TOWER - 0.05)
                roof.box((x - q * 0.5, floor, z - q * 0.5), (x + q * 0.5, floor + ARR_ROOF_EAVE, z + q * 0.5), 1, WOOD)
        for k in range(4):
            if k < 2:
                z = (-1 if k == 0 else 1) * (ARR_TOWER - 0.05)
                roof.box((-ARR_TOWER - 0.15, floor + ARR_ROOF_EAVE - 0.05, z - 0.07), (ARR_TOWER + 0.15, floor + ARR_ROOF_EAVE + 0.09, z + 0.07), 0, WOOD)
            else:
                x = (-1 if k == 2 else 1) * (ARR_TOWER - 0.05)
                roof.box((x - 0.07, floor + ARR_ROOF_EAVE - 0.05, -ARR_TOWER - 0.15), (x + 0.07, floor + ARR_ROOF_EAVE + 0.09, ARR_TOWER + 0.15), 2, WOOD)
        hip_roof(roof, 0.0, 0.0, floor + ARR_ROOF_EAVE + 0.09, ARR_ROOF_RISE, ARR_ROOF_R, rng)
        # one torch basket on the road side, at the corner by the gangway
        bx, bz = -e, -side * (e - 0.05)
        iron = p.meshes["Iron"]
        iron.log((bx, floor + ARR_BREAST - 0.25, bz), (bx, floor + ARR_BREAST + 0.2, bz), 0.025, IRON, sides=5, rings=2, wobble=0.0)
        basket(iron, bx, floor + ARR_BREAST + 0.42, bz)
        p.light("Torch", (bx, floor + ARR_BREAST + 0.55, bz))
        top_y = floor + ARR_ROOF_EAVE + ARR_ROOF_RISE + 0.15
        p.box("Tower", (0.0, (bottom + floor + ARR_BREAST) * 0.5, 0.0), (2.0 * reach, floor + ARR_BREAST - bottom, 2.0 * reach), block=0.3)
        p.box("Roof", (0.0, (floor + ARR_ROOF_EAVE + top_y) * 0.5, 0.0), (2.0 * ARR_ROOF_R, top_y - floor - ARR_ROOF_EAVE, 2.0 * ARR_ROOF_R))

    # the gangway between the platforms, the banner from its road side
    p = g.piece("Gangway", 0.0, 0.0, y=0.0)
    deck = p.meshes["Deck"]
    span = ARR_TOWER_Z - ARR_TOWER + 0.25
    hw = ARR_GANG_W * 0.5
    floor = ARR_FLOOR
    for x in (-hw + 0.12, hw - 0.12):
        deck.box((x - 0.11, floor - 0.32, -span), (x + 0.11, floor - 0.06, span), 2, WOOD)
    z = -span + 0.25
    while z < span - 0.25:                                       # planks across, laid along x
        w = rng.uniform(0.17, MAX_BOARD)
        deck.box((-hw - rng.uniform(0.0, 0.06), floor - 0.06, z), (hw + rng.uniform(0.0, 0.06), floor, min(z + w - 0.006, span - 0.25)), 0, WOOD)
        z += w
    for side in (-1, 1):                                         # two-rail balustrade
        x = side * (hw - 0.04)
        zs = [-span + 0.3 + i * (2 * span - 0.6) / 4.0 for i in range(5)]
        for zz in zs:
            deck.box((x - 0.05, floor, zz - 0.05), (x + 0.05, floor + 1.05, zz + 0.05), 1, WOOD)
        for y in (floor + 0.5, floor + 1.0):
            deck.log((x, y, -span + 0.2), (x, y + rng.uniform(-0.02, 0.02), span - 0.2), 0.045, LOG, sides=6, rings=3, wobble=0.006)
    p.box("Gangway", (0.0, floor - 0.19 + 0.6, 0.0), (ARR_GANG_W + 0.1, 1.42, 2.0 * span))
    banner = p.meshes["Banner"]
    _banner(banner, -hw - 0.12, floor - 0.2, 0.0, 0.95, 2.85, rng)

    # the leaves: hung at each tower's road face, folded back flat against its inner face
    for name, side in (("Leaf_S", -1), ("Leaf_N", 1)):
        z = side * (ARR_TOWER_Z - ARR_TOWER - ARR_PROJECT - 0.06)
        p = g.piece(name, -ARR_TOWER, z, yaw=0.0)
        leaf(p, "plank", ARR_LEAF[0], ARR_LEAF[1], -side, rng)

    # the notice post at the south tower's camp face
    p = g.piece("NoticePost", ARR_NOTICE[0], ARR_NOTICE[1])
    m = p.meshes["Mesh"]
    m.box((-0.08, -0.6, -0.08), (0.08, 2.35, 0.08), 1, WOOD)
    m.box((0.08, 1.25, -0.42), (0.11, 1.85, 0.42), 2, WOOD)
    m.box((0.06, 2.3, -0.5), (0.16, 2.34, 0.5), 2, WOOD)
    m.box((-0.12, 2.34, -0.52), (0.26, 2.37, 0.52), 2, WOOD)
    for k in range(4):
        zz, yy = rng.uniform(-0.3, 0.3), rng.uniform(1.35, 1.7)
        m.box((0.11, yy - 0.1, zz - 0.08), (0.115, yy + 0.1, zz + 0.08), 2, PALE)
    p.box("NoticePost", (0.05, 1.2, 0.0), (0.3, 2.4, 1.0), block=0.3)


def _banner(m, x, top, zc, width, length, rng):
    """A long cloth hung from (x, top, zc), its face across x, frayed at the foot; two-sided."""
    cols, rows = 6, 9
    bottoms = [length * rng.uniform(0.82, 1.0) for _ in range(cols + 1)]
    grid = []
    for r in range(rows + 1):
        t = r / rows
        row = []
        for c in range(cols + 1):
            u = c / cols
            y = top - bottoms[c] * t
            wave = 0.04 * math.sin(t * 5.0 + u * 2.0) + 0.05 * t
            row.append((x - wave, y, zc - width * 0.5 + width * u))
        grid.append(row)
    for flip in (False, True):
        base = len(m.verts)
        for row in grid:
            m.verts.extend(to_blender(p) for p in row)
        for r in range(rows):
            for c in range(cols):
                cells = ((r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c))
                quad = [base + i * (cols + 1) + j for i, j in cells]
                uv = [(j / cols, 1.0 - i / rows) for i, j in cells]
                if flip:
                    quad.reverse()
                    uv.reverse()
                m.faces.append(quad)
                m.uvs.append(uv)
                m.mats.append(TARP)
                m.smooth.append(True)


def compound(g):
    rng = g.rng
    half = CMP_WIDTH * 0.5
    p = g.piece("Gateway", 0.0, 0.0, y=0.0)
    m = g.posts(p, half, CMP_POST_R, CMP_POST_TOPS)
    ly = CMP_CLEAR + 0.19
    m.log((0.0, ly, -half - 0.5), (0.0, ly + 0.04, half + 0.5), 0.19, LOG, sides=10, rings=5)
    p.box("Lintel", (0.0, ly, 0.0), (0.4, 0.4, CMP_WIDTH + 1.0))
    for side in (-1, 1):                                          # lashings and the drop bar's hooks
        lash(p.meshes["Rope"], 0.0, ly - 0.08, side * half, CMP_POST_R)
        z = side * (half - CMP_POST_R - 0.02)
        p.meshes["Iron"].box((0.08, 1.25, z - side * 0.16), (0.14, 1.3, z), 0, IRON, mode="iron")
        p.meshes["Iron"].box((0.14, 1.25, z - side * 0.16), (0.18, 1.45, z - side * 0.12), 0, IRON, mode="iron")
    for name, side in (("Leaf_S", -1), ("Leaf_N", 1)):
        z = side * (half + 0.05)
        p = g.piece(name, CMP_POST_R + 0.06, z, yaw=CMP_SWING if side < 0 else -CMP_SWING)
        leaf(p, "log", CMP_LEAF[0], CMP_LEAF[1], -side, rng)
    # fender stones at the post feet, on the road side
    p = g.piece("Fenders", 0.0, 0.0, y=0.0)
    m = p.meshes["Mesh"]
    for side in (-1, 1):
        z = side * (half - 0.05)
        gz = g.ground.at(-0.55, side * half)
        m.box((-0.42, gz - 0.25, z - 0.3), (0.12, gz + 0.48, z + 0.25), 0, RUBBLE, mode="stone")
        m.stone((-0.55, gz + 0.12, side * (half + 0.55)), (0.42, 0.36, 0.38))
        p.box("Fender_" + ("S" if side < 0 else "N"), (-0.15, gz + 0.12, z), (0.54, 0.74, 0.55))
    # the drop bar, leaning on the palisade's road side, south of the gate
    p = g.piece("DropBar", -1.1, -3.3)
    m = p.meshes["Mesh"]
    a = (0.0, 0.05, 0.0)
    tx, tz = 0.66, -3.3
    b = (tx, p.g(tx, tz) + 3.9, tz)
    m.beam(a, b, 0.2, 0.18, WOOD)
    p.strut("DropBar", a, b, 0.22, block=0.3)
    # the lantern on the north post's road side
    p = g.piece("Lantern", CMP_LANTERN[0], half, y=0.0)
    iron = p.meshes["Iron"]
    hx = 0.78 - CMP_POST_R - 0.02
    iron.box((0.0, CMP_LANTERN[1] - 0.02, -0.02), (hx, CMP_LANTERN[1] + 0.02, 0.02), 0, IRON, mode="iron")
    iron.box((hx - 0.03, CMP_LANTERN[1] - 0.35, -0.02), (hx, CMP_LANTERN[1] + 0.02, 0.02), 1, IRON, mode="iron")
    iron.log((0.0, CMP_LANTERN[1], 0.0), (0.38, CMP_LANTERN[1] - 0.34, 0.0), 0.012, IRON, sides=4, rings=2, wobble=0.0)
    p.lantern("Lantern", (0.0, CMP_LANTERN[1] - 0.05, 0.0), (-1.0, 0.0, 0.0))
    # crates inside, against the north palisade
    p = g.piece("Crates", 1.9, 3.45)
    m = p.meshes["Mesh"]
    crate(m, 0.0, p.g(0.0, 0.0) - 0.02, 0.0, 0.7, 8.0, rng)
    crate(m, 0.78, p.g(0.78, 0.05) - 0.02, 0.05, 0.6, -6.0, rng)
    crate(m, 0.05, p.g(0.0, 0.0) + 0.68, -0.02, 0.5, 21.0, rng)
    p.box("Crates", (0.38, 0.55, 0.0), (1.45, 1.15, 0.75), block=0.3)


def fort(g):
    rng = g.rng
    half = FRT_WIDTH * 0.5
    p = g.piece("Gateway", 0.0, 0.0, y=0.0)
    m = p.meshes["Gateway"]
    q = FRT_POST * 0.5
    for side in (-1, 1):
        z = side * half
        bottom = g.ground.low(0.0, z, q) - 1.3
        m.box((-q, bottom, z - q), (q, FRT_POST_TOP, z + q), 1, WOOD)
        p.box("Post_" + ("S" if side < 0 else "N"), (0.0, (FRT_POST_TOP + bottom) * 0.5, z), (FRT_POST, FRT_POST_TOP - bottom, FRT_POST))
    ly = FRT_CLEAR
    m.box((-0.17, ly, -half - 0.55), (0.17, ly + 0.3, half + 0.55), 2, WOOD)
    base = ly + 0.28
    span = FRT_WIDTH + 0.7
    for i in range(FRT_TOP_LOGS):
        t = i / (FRT_TOP_LOGS - 1.0)
        z = -span * 0.5 + span * t
        top = FRT_TOP_TOPS[0] + (FRT_TOP_TOPS[1] - FRT_TOP_TOPS[0]) * math.sin(math.pi * t) + rng.uniform(-0.07, 0.07)
        pointed_log(m, rng.uniform(-0.02, 0.02), z, base, top, FRT_TOP_R * rng.uniform(0.9, 1.08), LOG, rng, sides=7, rings=3)
    for s in (-1, 1):
        m.log((s * (FRT_TOP_R + 0.05), base + 0.5, -span * 0.5 - 0.05), (s * (FRT_TOP_R + 0.05), base + 0.52, span * 0.5 + 0.05), 0.05, LOG, sides=6, rings=3)
    top = max(FRT_TOP_TOPS) + 0.1
    p.box("Lintel", (0.0, (ly + top) * 0.5, 0.0), (0.42, top - ly, span))
    # torches in iron cups on the posts' faces toward the opening
    p = g.piece("Torches", 0.0, 0.0, y=0.0)
    iron, wood = p.meshes["Iron"], p.meshes["Mesh"]
    for side in (-1, 1):
        z = side * (half - q - 0.11)
        y = FRT_TORCH_Y
        iron.box((-0.03, y - 0.25, side * (half - q) - side * 0.01), (0.03, y + 0.02, side * (half - q) - side * 0.04), 1, IRON, mode="iron")
        iron.ring((0.0, y, z), 0.06, 0.012, IRON, segs=8, sides=4)
        iron.ring((0.0, y - 0.1, z), 0.045, 0.012, IRON, segs=8, sides=4)
        tip = (0.0, y + 0.3, z - side * 0.08)
        wood.log((0.0, y - 0.2, z + side * 0.02), tip, 0.026, WOOD, sides=5, rings=2, wobble=0.0)
        wood.log(tip, (tip[0], tip[1] + 0.14, tip[2] - side * 0.035), 0.05, TAR, sides=6, rings=2, wobble=0.0)
        p.light("Torch_" + ("S" if side < 0 else "N"), (0.0, y + 0.55, z - side * 0.15))
    for name, side in (("Leaf_S", -1), ("Leaf_N", 1)):
        z = side * (half - q + 0.02)
        p = g.piece(name, -q - 0.06, z, yaw=180.0 + (-FRT_SWING if side < 0 else FRT_SWING))
        leaf(p, "plank", FRT_LEAF[0], FRT_LEAF[1], side, rng)


def fields(g):
    rng = g.rng
    half = FLD_WIDTH * 0.5
    p = g.piece("Gateway", 0.0, 0.0, y=0.0)
    m = g.posts(p, half, FLD_POST_R, FLD_POST_TOPS)
    ly = FLD_CLEAR + 0.15
    m.log((0.0, ly, -half - 0.4), (0.0, ly + 0.03, half + 0.4), 0.15, LOG, sides=8, rings=4, wobble=0.02)
    p.box("Lintel", (0.0, ly, 0.0), (0.32, 0.32, FLD_WIDTH + 0.8))
    rope, straw = p.meshes["Rope"], p.meshes["Straw"]
    for side in (-1, 1):
        lash(rope, 0.0, ly - 0.06, side * half, FLD_POST_R)
    # the sheaf: a cord from the lintel, a bundle of straw tied near its top
    foot, head = FLD_SHEAF
    rope.log((0.0, ly - 0.12, 0.05), (0.0, head + 0.02, 0.05), 0.01, ROPE, sides=4, rings=2, wobble=0.0)
    tie = head - 0.18
    cone(straw, 0.0, 0.05, tie, head + 0.06, 0.07, STRAW, sides=8)
    cone(straw, 0.0, 0.05, tie, foot + 0.12, 0.07, STRAW, sides=8)
    straw.log((0.0, foot + 0.12, 0.05), (0.0, tie - 0.15, 0.05), 0.19, STRAW, sides=9, rings=3, wobble=0.02)
    straw.log((0.0, foot, 0.05), (0.0, foot + 0.12, 0.05), 0.2, STRAW, sides=9, rings=2, wobble=0.03)
    cone(straw, 0.0, 0.05, tie - 0.15, tie, 0.19, STRAW, sides=9)
    for k in range(3):
        rope.ring((0.0, tie - 0.03 + k * 0.025, 0.05), 0.08, 0.012, ROPE, segs=8, sides=4)
    # the wattle hurdle leaning on the palisade inside, north
    x, z, length, height = FLD_HURDLE
    p = g.piece("Hurdle", x, z + length * 0.5)
    m = p.meshes["Mesh"]
    lean = 0.28
    stakes = 7
    for i in range(stakes):
        s = -length * 0.5 + length * i / (stakes - 1.0)
        m.log((0.0, p.g(0.0, s) - 0.05, s), (lean, p.g(0.0, s) + height + 0.1, s), 0.025, LOG, sides=5, rings=2, wobble=0.0)
    rows = 9
    for r in range(rows):
        t = (r + 0.5) / rows
        for i in range(stakes - 1):
            s0 = -length * 0.5 + length * i / (stakes - 1.0)
            s1 = -length * 0.5 + length * (i + 1) / (stakes - 1.0)
            off = 0.03 if (i + r) % 2 else -0.03
            y0 = p.g(0.0, s0) + 0.08 + height * t
            m.log((lean * t + off, y0, s0 - 0.03), (lean * t - off, y0 + 0.01, s1 + 0.03), 0.02, LOG, sides=4, rings=2, wobble=0.0)
    p.box("Hurdle", (lean * 0.5, p.g(0.0, 0.0) + height * 0.5, 0.0), (0.4, height, length), euler=(0.0, 0.0, 0.0), block=0.3)
    # the plank box against the palisade inside, south
    p = g.piece("Box", FLD_BOX[0], FLD_BOX[1])
    m = p.meshes["Mesh"]
    w, d, h = 0.55, 1.0, 0.5
    for y0, y1 in m.rows(0.0, h, 0.15):
        m.box((-w * 0.5, y0, -d * 0.5), (w * 0.5, y1 - 0.004, -d * 0.5 + 0.03), 0, WOOD)
        m.box((-w * 0.5, y0, d * 0.5 - 0.03), (w * 0.5, y1 - 0.004, d * 0.5), 0, WOOD)
        m.box((-w * 0.5, y0, -d * 0.5), (-w * 0.5 + 0.03, y1 - 0.004, d * 0.5), 2, WOOD)
        m.box((w * 0.5 - 0.03, y0, -d * 0.5), (w * 0.5, y1 - 0.004, d * 0.5), 2, WOOD)
    for x0, x1 in m.rows(-w * 0.5 - 0.02, w * 0.5 + 0.02, 0.15):
        m.box((x0, h, -d * 0.5 - 0.03), (x1 - 0.004, h + 0.03, d * 0.5 + 0.03), 2, WOOD)
    for zz in (-d * 0.5 + 0.12, d * 0.5 - 0.12):
        m.box((-w * 0.5 - 0.02, h + 0.03, zz - 0.04), (w * 0.5 + 0.02, h + 0.055, zz + 0.04), 0, TAR)
    p.box("Box", (0.0, h * 0.5, 0.0), (w, h + 0.06, d), block=0.3)


def quarry(g):
    rng = g.rng
    half = QRY_WIDTH * 0.5
    p = g.piece("Gateway", 0.0, 0.0, y=0.0)
    m = g.posts(p, half, QRY_POST_R, QRY_POST_TOPS)
    out, high = QRY_PROP
    for side in (-1, 1):                                          # a raking prop to each post, lashed
        z = side * (half + 0.12)
        foot = (out, g.ground.at(out, z) - 0.25, z + side * 0.25)
        m.log(foot, (QRY_POST_R + 0.07, high, z), 0.12, LOG, sides=7, rings=3, wobble=0.015)
        lash(p.meshes["Rope"], 0.0, high - 0.1, side * half, QRY_POST_R)
        p.strut("Prop_" + ("S" if side < 0 else "N"), foot, (QRY_POST_R + 0.07, high, z), 0.26)
    # the stones piled round the post feet, the tally kept in chalk on a flat one
    p = g.piece("PropStones", 0.0, 0.0, y=0.0)
    m, chalk = p.meshes["Mesh"], p.meshes["Chalk"]
    for side in (-1, 1):
        z = side * half
        for k in range(6):
            a = rng.uniform(0.0, 2.0 * math.pi)
            r = QRY_POST_R + rng.uniform(0.2, 0.42)
            x, zz = r * math.cos(a), z + r * math.sin(a) * 0.8
            if side * (zz - z) < -0.25:
                zz = z - side * 0.2
            s = rng.uniform(0.24, 0.42)
            m.stone((x, g.ground.at(x, zz) + s * 0.25, zz), (s, s * 0.7, s * 0.85))
        p.box("Stones_" + ("S" if side < 0 else "N"), (0.0, 0.2, z + side * 0.1), (1.3, 0.45, 1.1))
    slab = (-0.62, -(half + 0.55))
    gy = g.ground.at(*slab)
    m.box((slab[0] - 0.32, gy - 0.1, slab[1] - 0.24), (slab[0] + 0.32, gy + 0.28, slab[1] + 0.24), 0, RUBBLE, mode="stone")
    for i in range(9):                                            # tallies: groups of five, the fifth across
        grp, k = divmod(i, 5)
        x0 = slab[0] - 0.22 + grp * 0.2 + k * 0.035
        if k == 4:
            chalk.box((x0 - 0.15, gy + 0.281, slab[1] - 0.012), (x0 + 0.005, gy + 0.284, slab[1] + 0.012), 0, CHALK)
        else:
            chalk.box((x0 - 0.008, gy + 0.281, slab[1] - 0.09), (x0 + 0.008, gy + 0.284, slab[1] + 0.09), 2, CHALK)
    p.box("Slab", (slab[0], gy + 0.09, slab[1]), (0.64, 0.38, 0.48), block=0.3)
    # the toll bar put aside inside, on two trestles
    p = g.piece("TollBar", QRY_BAR_X, (QRY_BAR_Z[0] + QRY_BAR_Z[1]) * 0.5)
    m = p.meshes["Mesh"]
    za, zb = QRY_BAR_Z[0] - p.z, QRY_BAR_Z[1] - p.z
    for t in QRY_TRESTLES:
        z = t - p.z
        gz = p.g(0.0, z)
        for s in (-1, 1):                                         # an X of two poles across the bar
            m.log((s * 0.45, gz - 0.05, z + rng.uniform(-0.03, 0.03)), (-s * 0.14, gz + QRY_BAR_Y + 0.3, z), 0.045, LOG, sides=5, rings=2, wobble=0.0)
    y0, y1 = p.g(0.0, za) + QRY_BAR_Y + 0.07, p.g(0.0, zb) + QRY_BAR_Y + 0.07
    m.log((0.0, y0, za), (0.0, y1, zb), 0.085, LOG, sides=8, rings=4, wobble=0.012)
    m.box((-0.03, y0 - 0.25, za + 0.15), (0.03, y0 + 0.08, za + 0.21), 1, WOOD)   # the counterweight's peg
    p.box("TollBar", (0.0, (y0 + y1) * 0.5 - 0.35, (za + zb) * 0.5), (0.95, QRY_BAR_Y + 0.45, abs(zb - za)), block=0.3)
    # the water bucket inside the south post
    p = g.piece("Bucket", QRY_BUCKET[0], QRY_BUCKET[1])
    m, iron = p.meshes["Mesh"], p.meshes["Iron"]
    m.log((0.0, 0.0, 0.0), (0.0, 0.36, 0.0), 0.17, WOOD, sides=10, rings=2, wobble=0.0, smooth=False)
    for y in (0.07, 0.29):
        iron.ring((0.0, y, 0.0), 0.172, 0.01, IRON, segs=12, sides=3)
    iron.log((-0.17, 0.34, 0.0), (0.0, 0.55, 0.0), 0.008, IRON, sides=4, rings=2, wobble=0.0)
    iron.log((0.0, 0.55, 0.0), (0.17, 0.34, 0.0), 0.008, IRON, sides=4, rings=2, wobble=0.0)
    p.box("Bucket", (0.0, 0.18, 0.0), (0.36, 0.36, 0.36), block=0.3)


def wood(g):
    rng = g.rng
    half = WD_WIDTH * 0.5
    p = g.piece("Gateway", 0.0, 0.0, y=0.0)
    m = g.posts(p, half, WD_POST_R, WD_POST_TOPS)
    ly = WD_CLEAR + WD_LINTEL_R
    m.log((0.0, ly + 0.02, -half - 0.55), (0.03, ly - 0.03, half + 0.6), WD_LINTEL_R, LOG, sides=9, rings=6, wobble=0.035)
    for k in range(3):                                            # a dry crack along its underside
        z = -1.4 + k * 1.1 + rng.uniform(-0.2, 0.2)
        m.box((-0.02, ly - WD_LINTEL_R - 0.004, z), (0.02, ly - WD_LINTEL_R + 0.012, z + rng.uniform(0.5, 0.9)), 2, TAR)
    p.box("Lintel", (0.0, ly, 0.0), (0.42, 0.42, WD_WIDTH + 1.1))
    for side in (-1, 1):
        lash(p.meshes["Rope"], 0.0, ly - 0.1, side * half, WD_POST_R)
    # the horn on the north post, toward the camp
    horn = p.meshes["Horn"]
    hz = half - WD_POST_R - 0.03
    p.meshes["Rope"].log((WD_POST_R * 0.6, WD_HORN_Y + 0.3, hz), (WD_POST_R + 0.06, WD_HORN_Y + 0.02, hz - 0.18), 0.008, ROPE, sides=4, rings=2, wobble=0.0)
    p.meshes["Rope"].log((WD_POST_R * 0.6, WD_HORN_Y + 0.3, hz), (WD_POST_R + 0.06, WD_HORN_Y + 0.02, hz + 0.16), 0.008, ROPE, sides=4, rings=2, wobble=0.0)
    pts = [(WD_POST_R + 0.07, WD_HORN_Y + 0.02 + 0.06 * math.sin(t * 2.2), hz - 0.2 + 0.4 * t) for t in [i / 5.0 for i in range(6)]]
    for i in range(5):
        r = 0.065 * (1.0 - i / 5.0) + 0.016
        horn.log(pts[i], pts[i + 1], r, PALE if i < 4 else TAR, sides=7, rings=2, wobble=0.0)
    # the one leaf of saplings, folded flat against the palisade's outside face, north
    p = g.piece("Leaf", -WD_POST_R - 0.18, half + 0.1, yaw=-90.0)
    leaf(p, "sapling", WD_LEAF[0], WD_LEAF[1], 1, rng)
    # the chopping block with the axe in it, inside the south post
    p = g.piece("Block", WD_BLOCK[0], WD_BLOCK[1])
    m, iron = p.meshes["Mesh"], p.meshes["Iron"]
    low = min(p.g(x, z) for x in (-0.3, 0.3) for z in (-0.3, 0.3))
    m.log((0.0, low - 0.05, 0.0), (0.0, 0.58, 0.0), 0.3, LOG, sides=10, rings=2, wobble=0.01)
    m.log((0.0, 0.58, 0.0), (0.0, 0.6, 0.0), 0.27, TAR, sides=10, rings=2, wobble=0.0)
    head = (0.05, 0.62, 0.02)
    m.log(head, (0.46, 1.08, 0.12), 0.022, WOOD, sides=5, rings=2, wobble=0.0)
    iron.box((head[0] - 0.12, head[1] - 0.06, head[2] - 0.012), (head[0] + 0.05, head[1] + 0.08, head[2] + 0.012), 0, IRON, mode="iron")
    for k in range(5):                                            # chips and a split log by it
        a = rng.uniform(0.0, 2.0 * math.pi)
        x, z = 0.5 * math.cos(a), 0.5 * math.sin(a)
        m.box((x - 0.06, p.g(x, z), z - 0.03), (x + 0.06, p.g(x, z) + 0.015, z + 0.03), 0, WOOD)
    m.log((-0.25, p.g(-0.25, -0.55) + 0.11, -0.55), (0.45, p.g(0.45, -0.6) + 0.11, -0.6), 0.11, LOG, sides=7, rings=2, wobble=0.01)
    p.box("Block", (0.0, 0.3, 0.0), (0.62, 0.62, 0.62), block=0.3)


GATES = (("ArrivalGate", arrival, 101), ("CompoundGate", compound, 103), ("FortGate", fort, 107),
         ("FieldsGate", fields, 109), ("QuarryGate", quarry, 113), ("WoodGate", wood, 127))


def main():
    out = os.path.dirname(_HERE)
    with open(os.path.join(_HERE, GROUND_FILE)) as f:
        captured = {e["name"]: e for e in json.load(f)["gates"]}
    results, meshes = [], {}
    for name, build, seed in GATES:
        if name not in captured:
            raise RuntimeError("%s has no gate '%s': run Tools/World/Capture Camp Gates Ground" % (GROUND_FILE, name))
        gate = Gate(captured[name], seed)
        build(gate)
        results.append(gate.result())
        for p in gate.pieces:
            for part, mesh in p.meshes.items():
                if mesh.faces:
                    meshes["%s_%s_%s" % (name, p.name, part)] = mesh

    old = bpy.data.collections.get(NAME)
    kept = set(old.objects) if old else set()
    for obj in meshes:   # checked before anything is deleted
        clash = bpy.data.objects.get(obj)
        if clash and clash not in kept:
            raise RuntimeError("An object called '%s' already exists in this Blender session; rename it first" % obj)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(NAME)
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    objects = [mesh.to_object(obj, mats, col) for obj, mesh in meshes.items()]
    export(objects, os.path.join(out, NAME + ".fbx"))
    triangles = {obj: mesh.triangles() for obj, mesh in meshes.items()}
    per_gate = {name: sum(n for o, n in triangles.items() if o.startswith(name + "_")) for name, _, _ in GATES}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "triangles": triangles, "perGate": per_gate, "total": sum(triangles.values()), "gates": results}
    with open(os.path.join(out, NAME + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = NAME + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, NAME + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"perGate": per_gate, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("camp gates:", result)
