"""Area 1 camp square: the stage (deck, steps, pillory, chain post, banner), the seven Company flags, the inner gate with
its leaves, torch, drop bar and guard's corner, the split-log wall towards the East Court and the goods along it.

Run in Blender (5.x):  blender -b --factory-startup -P build_camp_square.py

Reads   camp_square_ground.json (Tools/World/Capture Camp Square Ground: world heights of the ground)
Writes  ../CampSquare.fbx, ../CampSquare.json (each piece's pose, meshes, colliders, Not Walkable volumes and lights, read by
        CampSquareBuilder and the tests) and CampSquare.blend (the built objects only: this script is the source).

The camp gates' script is loaded as a library and never changed: pieces, points, materials, export. Three of the library's
slots mean something else here (CampSquareBuilder.Slots): the cloth slot is the cart's sheet, the earth slot is bark, the
pale shingle slot is freshly cut wood. A part called Banner takes the flags' own cloth.

Frame: the world's. x is east, z is north, y is the world height; the prefab's root stands unturned at the origin, so a piece's
pose here is its pose in the scene. Each piece is modelled round its own origin on the ground. Look and sizes:
SQUARE_CONCEPTS.md -> Build brief; the constants below are the only source of sizes.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_GATES = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "camp gates", "Source~", "build_camp_gates.py"),
                        run_name="camp_gates_lib")
_LIB = _GATES["_LIB"]
norm, materials, export, to_blender, _normal, TILE, ROWS = (_LIB[n] for n in ("norm", "materials", "export", "to_blender", "_normal", "TILE", "ROWS"))
WOOD, LOG, SHINGLE, NEW, RUBBLE, IRON, ROPE, TAR, SHEET, BARK = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "TARP", "EARTH"))
GatePiece, cone = _GATES["Piece"], _GATES["cone"]

NAME = "CampSquare"
GROUND_FILE = "camp_square_ground.json"

# How each part meets the NavMesh bake. Walked: the deck and the steps. Left out: thin things, and whatever stands right under
# the deck's edge or beside the way up (Not Walkable timber there would cut the deck above it). The rest is Not Walkable.
WALKED = ("Deck", "Steps")
IGNORED = ("Iron", "Rope", "Banner", "Skirt", "Under", "Rail", "Sheet")

# --- stage --------------------------------------------------------------------------------------------------------
STAGE = (-1.7, 24.05)
DECK_HALF = 3.05
DECK_TOP = 1.55
DECK_T = 0.05
CORNER = 2.85                        # the corner posts' axes, from the middle
CORNER_R, CORNER_TOP = 0.15, 2.6
RAIL_Y, RAIL_OUT, RAIL_IN = 2.45, 3.09, 2.65   # the east rail runs outside the deck's edge (the Warden stands 0.35 m inside it), the
                                     # north one inside its posts (the signpost stands against that edge)
BASKET = (0.13, 0.21, 0.46)          # foot radius, rim radius, height over the corner post
STEPS_X = (-2.8, -0.6)
TREAD, TREADS = 0.3, 4
PILLORY = (-1.65, 25.2)
PILLORY_HOLES = 2.89
CHAIN_POST = (-3.9, 24.6)
CHAIN_POST_TOP = 3.7
BANNER = (-1.65, 26.5)
BANNER_TOP = 5.2

# --- flags --------------------------------------------------------------------------------------------------------
FLAGS = (("Flag_0", -5.5, 19.0, 0.0), ("Flag_1", -5.5, 31.0, 50.0), ("Flag_2", 0.92, 32.23, 100.0), ("Flag_3", 8.31, 19.29, 150.0),
         ("Flag_4", 8.5, 25.0, 200.0), ("Flag_InnerGate_West", -4.8, 10.2, 0.0), ("Flag_InnerGate_East", 4.0, 10.2, 0.0))
FLAG_POLE, FLAG_CLOTH = 6.05, (1.2, 1.85)

# --- inner gate ---------------------------------------------------------------------------------------------------
GATE_Z = 9.0
GATE_POST, GATE_POST_R, GATE_POST_TOP = 3.35, 0.27, 5.45
GATE_SIDE, GATE_SIDE_R, GATE_SIDE_TOP = 3.72, 0.16, 5.65
GATE_CLEAR = 4.5
GATE_TOPS = (5.72, 5.9)              # the pointed logs over the lintel
GATE_LOGS = 25
LEAF = (3.1, 3.8)
LEAF_SWING = 5.0                     # degrees past the road's line
GATE_TORCH_Y = 2.65
DROP_BAR = (-9.2, -4.4, 8.2)
SHELTER = (6.95, 9.85, 5.45, 7.75)   # posts: min x, max x, min z, max z
SHELTER_ROOF = (2.42, 3.08)          # top of the rafters over the south and the north posts
SPEAR_BARREL = (6.12, 5.95)
FIRE_BASKET = (5.1, 7.0)

# --- the wall towards the East Court --------------------------------------------------------------------------------
WALL_S = ((6.45, 9.5), (6.35, 12.2), (6.15, 15.0), (6.2, 16.8), (6.95, 17.5), (8.85, 17.55))
WALL_N = ((8.9, 21.95), (8.95, 24.0), (9.75, 25.8), (10.95, 27.5), (12.3, 29.0), (13.9, 30.2))
WALL_TOPS = (2.35, 2.95)
WALL_POLES = (0.9, 2.1)
MARK = (22.6, 2.45, 0.94)            # the board that carries the East Court's painted wheel: z, middle's height, side
COURT_POSTS = (("CourtPost_S", 8.95, 17.75), ("CourtPost_N", 8.9, 21.8))
COURT_POST_TOP = 3.7

# --- goods --------------------------------------------------------------------------------------------------------
CART = (6.93, 24.01)                 # the kit cart, which stays
CART_BED = (6.55, 8.36, 23.36, 24.66, 1.74)   # the sheet's outline over it, and the height of its boards
CART_LOAD = (0.92, 0.5, ((7.0, 23.75), (7.0, 24.27)))   # crates seen at its open end: the bed's height there, their side, where
CRATES = ((8.2, 22.28, 0.66, 3.0), (8.2, 22.96, 0.6, -5.0), (8.16, 22.6, 0.55, 14.0))
BARRELS = ((8.75, 25.6), (8.3, 26.2))
FIREWOOD = (6.85, 8.55, 18.2, 0.7, 1.05)      # min x, max x, middle z, log length, height


class Ground:
    def __init__(self, path):
        with open(path) as f:
            data = json.load(f)
        self.x0, self.z0, self.step, self.h = data["x0"], data["z0"], data["step"], data["heights"]

    def at(self, x, z):
        fx = min(max((x - self.x0) / self.step, 0.0), len(self.h) - 1.001)
        fz = min(max((z - self.z0) / self.step, 0.0), len(self.h[0]) - 1.001)
        i, j = int(fx), int(fz)
        tx, tz = fx - i, fz - j
        a = self.h[i][j] * (1 - tz) + self.h[i][j + 1] * tz
        b = self.h[i + 1][j] * (1 - tz) + self.h[i + 1][j + 1] * tz
        return a * (1 - tx) + b * tx


class Piece(GatePiece):
    """A gate piece that can also hold walk boxes, with this model's own rules for the bake."""

    def __init__(self, *args):
        super().__init__(*args)
        self.walk = []

    def slope(self, name, a, b, width, thick):
        """A box walked on, its top's middle line running from a to b (both at the same x)."""
        length = math.hypot(b[2] - a[2], b[1] - a[1])
        pitch = math.atan2(b[1] - a[1], b[2] - a[2])
        mid = [(a[k] + b[k]) * 0.5 for k in range(3)]
        self.walk.append({"name": name, "centre": [round(mid[0], 4), round(mid[1] - math.cos(pitch) * thick * 0.5, 4), round(mid[2] + math.sin(pitch) * thick * 0.5, 4)],
                          "size": [round(width, 4), round(thick, 4), round(length, 4)], "euler": [round(-math.degrees(pitch), 3), 0.0, 0.0]})

    def entry(self, model):
        entry = super().entry(model)
        entry["walk"] = self.walk
        for mesh in entry["meshes"]:
            mesh["nav"] = "walk" if mesh["part"] in WALKED else "ignore" if mesh["part"] in IGNORED else "notWalkable"
        return entry


class Square:
    def __init__(self, ground, seed):
        self.ground, self.rng, self.pieces = ground, random.Random(seed), []

    def piece(self, name, x, z, yaw=0.0, y=None):
        p = Piece(self, name, x, z, yaw, y)
        self.pieces.append(p)
        return p


# --------------------------------------------------------------------------------------------- shapes

def prism(m, low, high, sides, caps=(None, None), smooth=()):
    """A closed shape between two rings of points. `sides[i]`: material of the side from point i to the next; `caps`: the
    materials of both ends (None: left open). Every side is mapped onto one plank, its grain from `low` to `high`."""
    n, base = len(low), len(m.verts)
    m.verts.extend(to_blender(p) for p in list(low) + list(high))
    middle = to_blender([sum(p[k] for p in list(low) + list(high)) / (2.0 * n) for k in range(3)])
    shift = m.rng.random()
    length = math.dist(low[0], high[0]) / TILE

    def face(index, uv, mat, soft):
        p = [m.verts[i] for i in index]
        nrm = _normal(p[0], p[1], p[2])
        if sum(nrm[k] * (sum(q[k] for q in p) / len(p) - middle[k]) for k in range(3)) < 0:
            index, uv = index[::-1], uv[::-1]
        m.faces.append(index)
        m.uvs.append(uv)
        m.mats.append(mat)
        m.smooth.append(soft)

    for i in range(n):
        if sides[i] is None:
            continue
        j = (i + 1) % n
        row = (m.rng.randrange(ROWS) + 0.5) / ROWS
        half = min(math.dist(low[i], low[j]), 0.18) * 0.5 / TILE
        face([base + i, base + j, base + n + j, base + n + i],
             [(shift, row - half), (shift, row + half), (shift + length, row + half), (shift + length, row - half)], sides[i], i in smooth)
    for ring, mat in ((0, caps[0]), (n, caps[1])):
        if mat is not None:
            row = (m.rng.randrange(ROWS) + 0.5) / ROWS
            face([base + ring + i for i in range(n)],
                 [(shift + 0.03 * math.cos(2 * math.pi * i / n), row + 0.03 * math.sin(2 * math.pi * i / n)) for i in range(n)], mat, False)


def split_log(m, foot, head, across, face, r, split, back):
    """Half a trunk from foot to head, its flat face towards `face`, `across` the direction along that face. `split` is the
    flat face's wood, `back` the round side's (bark, or wood worn bare)."""
    def ring(c, size, tilt):
        out = []
        for i in range(6):
            a = math.pi * i / 5.0
            along, deep = math.cos(a) * size, -math.sin(a) * size * 0.85
            out.append([c[k] + across[k] * along + face[k] * deep + (tilt * along if k == 1 else 0.0) for k in range(3)])
        return out
    tilt = m.rng.uniform(-0.25, 0.25) if abs(head[1] - foot[1]) > 1.0 else 0.0
    prism(m, ring(foot, r * m.rng.uniform(1.0, 1.08), 0.0), ring(head, r * m.rng.uniform(0.9, 1.0), tilt), [back] * 5 + [split],
          caps=(None if tilt else split, split), smooth=(0, 1, 2, 3, 4))


def tie(m, x, y, z, r, turns=2, gap=0.035):
    """Turns of rope round an upright post."""
    for k in range(turns):
        m.ring((x, y + k * gap, z), r + 0.01, 0.014, ROPE, segs=8, sides=3)


def tie_x(m, x, y, z, r, turns=2):
    """Turns of rope round a pole lying along x and the logs behind it: flat loops in the (y, z) plane."""
    for k in range(turns):
        c = x + (k - (turns - 1) * 0.5) * 0.04
        for a in range(6):
            p, q = (2 * math.pi * a / 6, 2 * math.pi * (a + 1) / 6)
            m.log((c, y + r * math.cos(p), z + r * math.sin(p)), (c + 0.006, y + r * math.cos(q), z + r * math.sin(q)), 0.012, ROPE, sides=3, rings=2, wobble=0.0)


def hanging(m, a, b, out, length, rng, cols=12, rows=9):
    """A torn cloth hung from the line a-b, two-sided: folds deepening downward, a frayed foot, a tear or two. `out`: its face's direction."""
    width = math.dist(a, b)
    lengths = [length * rng.uniform(0.9, 1.0) for _ in range(cols + 1)]
    lengths[rng.randrange(1, cols)] *= 0.9
    phase = rng.uniform(0.0, 6.0)
    grid = []
    for r in range(rows + 1):
        t = r / rows
        row = []
        for c in range(cols + 1):
            u = c / cols
            fold = (0.02 + 0.05 * t) * math.sin(u * 11.0 + phase + t * 0.9) + 0.03 * t * math.sin(t * 4.0 + phase)
            pinch = 0.05 * t * (0.5 - u)
            row.append([a[k] + (b[k] - a[k]) * (u + pinch) + out[k] * fold - (lengths[c] * t + (0.02 * math.sin(u * 25.0) if r == 0 else 0.0) if k == 1 else 0.0)
                        for k in range(3)])
        grid.append(row)
    cut = {(rows - 1, c): rng.choice(("a", "b")) for c in range(cols) if rng.random() < 0.6}   # triangles left of the last row
    torn = {(rng.randrange(rows - 4, rows - 1), rng.randrange(1, cols - 1)): "a"}
    cut.update(torn)
    for flip in (False, True):
        base = len(m.verts)
        for row in grid:
            m.verts.extend(to_blender(p) for p in row)
        for r in range(rows):
            for c in range(cols):
                cells = [(r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c)]
                if (r, c) in cut:
                    cells.pop(2 if cut[(r, c)] == "a" else 3)
                index = [base + i * (cols + 1) + j for i, j in cells]
                uv = [(width * j / cols, length * (1.0 - i / rows)) for i, j in cells]
                if flip:
                    index.reverse()
                    uv.reverse()
                m.faces.append(index)
                m.uvs.append(uv)
                m.mats.append(SHEET)
                m.smooth.append(True)


def fire_basket(m, x, y, z, foot, rim, height):
    """An iron basket standing on y: upright bars flaring to points over the rim, three hoops, charred wood."""
    for t in (0.04, 0.5, 0.86):
        m.ring((x, y + height * t, z), foot + (rim - foot) * t, 0.013, IRON, segs=10, sides=3)
    for k in range(9):
        a = 2.0 * math.pi * k / 9.0
        c, s = math.cos(a), math.sin(a)
        top = height * m.rng.uniform(0.98, 1.12)
        m.log((x + foot * c, y, z + foot * s), (x + rim * 1.06 * c, y + top, z + rim * 1.06 * s), 0.013, IRON, sides=4, rings=2, wobble=0.0, smooth=False)
    m.log((x, y, z), (x, y + 0.02, z), foot, IRON, sides=9, rings=2, wobble=0.0, smooth=False)
    for k in range(4):
        a = m.rng.uniform(0.0, math.pi)
        lift, r = y + 0.07 + k * height * 0.17, foot * 0.75
        m.log((x - r * math.cos(a), lift, z - r * math.sin(a)), (x + r * math.cos(a), lift + 0.05, z + r * math.sin(a)), 0.035, TAR, sides=5, rings=2, wobble=0.0)


def barrel(m, iron, x, y, z, r, height):
    """A coopered barrel: staves with a belly, a sunk lid, four hoops."""
    staves, levels = 12, (0.0, 0.25, 0.5, 0.75, 1.0)

    def radius(t):
        return r * (0.86 + 0.14 * math.sin(math.pi * t))
    for s in range(staves):
        a0, a1 = 2 * math.pi * s / staves, 2 * math.pi * (s + 1) / staves
        row, shift = (m.rng.randrange(ROWS) + 0.5) / ROWS, m.rng.random()
        half = 0.042
        for k in range(len(levels) - 1):
            pts, uv = [], []
            for t, a, v in ((levels[k], a0, -half), (levels[k + 1], a0, -half), (levels[k + 1], a1, half), (levels[k], a1, half)):
                pts.append((x + radius(t) * math.cos(a), y + height * t, z + radius(t) * math.sin(a)))
                uv.append((shift + height * t / TILE, row + v))
            base = len(m.verts)
            m.verts.extend(to_blender(p) for p in pts)
            index = [base, base + 1, base + 2, base + 3]
            n = _normal(*[m.verts[i] for i in index[:3]])
            mid = to_blender((math.cos((a0 + a1) / 2), 0.0, math.sin((a0 + a1) / 2)))
            if sum(n[i] * mid[i] for i in range(3)) < 0:
                index.reverse()
                uv.reverse()
            m.faces.append(index)
            m.uvs.append(uv)
            m.mats.append(WOOD)
            m.smooth.append(False)
    m.log((x, y + height - 0.05, z), (x, y + height - 0.03, z), radius(1.0) * 0.99, LOG, sides=staves, rings=2, wobble=0.0, smooth=False)
    for t in (0.1, 0.32, 0.68, 0.9):
        iron.ring((x, y + height * t, z), radius(t) + 0.004, 0.012, IRON, segs=staves, sides=3)


def plank_crate(m, rope, x, y, z, size, yaw, rng):
    """A crate of boards with corner battens and a rope handle on two sides."""
    a = math.radians(yaw)
    ax, az, up = (math.cos(a), 0.0, -math.sin(a)), (math.sin(a), 0.0, math.cos(a)), (0.0, 1.0, 0.0)
    h = size * 0.5
    count = 4

    def at(u, v, w):
        return [(x, y + h, z)[k] + ax[k] * u + up[k] * v + az[k] * w for k in range(3)]
    for i in range(count):                                        # four boards a side, four on the lid
        w = size / count
        v = -h + w * (i + 0.5)
        for s in (-1, 1):
            m.framed(at(0.0, v, s * (h - 0.012)), ax, up, az, (h, w * 0.5 - 0.004, 0.012), 0, WOOD, skip=((2, 0 if s > 0 else 1),))
            m.framed(at(s * (h - 0.012), v, 0.0), ax, up, az, (0.012, w * 0.5 - 0.004, h - 0.02), 2, WOOD, skip=((0, 0 if s > 0 else 1),))
        m.framed(at(0.0, h - 0.012, v), ax, up, az, (h, 0.012, w * 0.5 - 0.004), 0, WOOD, skip=((1, 0),))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.framed(at(sx * (h - 0.02), 0.0, sz * (h - 0.02)), ax, up, az, (0.035, h + 0.004, 0.035), 1, LOG)
    for s in (-1, 1):                                             # the handles
        pts = [at(s * (h + 0.012 + 0.03 * math.sin(math.pi * i / 4.0)), size * 0.16 - 0.09 * math.sin(math.pi * i / 4.0), -0.11 + 0.055 * i) for i in range(5)]
        for i in range(4):
            rope.log(pts[i], pts[i + 1], 0.012, ROPE, sides=4, rings=2, wobble=0.0)


def boards_up(m, p, a, b, top, rng, face, t=0.035, sink=0.05, new=(), low=None):
    """Upright boards along the piece-frame line a-b (x, z), from the ground (or `low`) to `top(s)`; `face`: the way they look."""
    length = math.dist(a, b)
    ax = ((b[0] - a[0]) / length, 0.0, (b[1] - a[1]) / length)
    out = (face[0], 0.0, face[1])
    rows = m.rows(0.0, length, 0.14)
    for i, (s0, s1) in enumerate(rows):
        s = (s0 + s1) * 0.5
        x, z = a[0] + ax[0] * s, a[1] + ax[2] * s
        y0 = (p.g(x, z) - sink) if low is None else low
        y1 = top(s)
        push = rng.uniform(-0.008, 0.008)
        c = [x + out[0] * push, (y0 + y1) * 0.5, z + out[2] * push]
        mat = NEW if i in new else LOG if rng.random() < 0.2 else WOOD
        m.framed(c, ax, (0.0, 1.0, 0.0), out, ((s1 - s0) * 0.5 - 0.004, (y1 - y0) * 0.5, t * 0.5), 1, mat, skip=((1, 0),))


# --------------------------------------------------------------------------------------------- stage

def stage(q):
    rng = q.rng
    p = q.piece("Stage", *STAGE)
    top = p.gy(DECK_TOP)
    deck, under, skirt, posts = p.meshes["Deck"], p.meshes["Under"], p.meshes["Skirt"], p.meshes["Posts"]
    rail, rope, iron = p.meshes["Rail"], p.meshes["Rope"], p.meshes["Iron"]
    # planks running north from the steps, ragged at both ends, cut in two over the middle beam
    for i, (x0, x1) in enumerate(deck.rows(-DECK_HALF, DECK_HALF, 0.16)):
        joint = rng.choice((-0.9, 0.0, 0.9)) if i % 3 else None
        ends = [-DECK_HALF - rng.uniform(-0.03, 0.06), DECK_HALF + rng.uniform(-0.03, 0.05)]
        runs = [ends] if joint is None else [[ends[0], joint - 0.004], [joint + 0.004, ends[1]]]
        for z0, z1 in runs:
            lift = rng.uniform(-0.006, 0.004)
            deck.box((x0 + 0.004, top - DECK_T + lift, z0), (x1 - 0.004, top + lift, z1), 2, LOG if rng.random() < 0.25 else WOOD)
    under.box((-DECK_HALF + 0.02, top - DECK_T - 0.02, -DECK_HALF + 0.04), (DECK_HALF - 0.02, top - DECK_T - 0.015, DECK_HALF - 0.04), 0, TAR)   # no light through the gaps
    for s in (-1, 1):                                             # the edge beams the planks lie on
        under.log((-DECK_HALF + 0.07, top - 0.15, s * (DECK_HALF - 0.2)), (DECK_HALF - 0.07, top - 0.15, s * (DECK_HALF - 0.2)), 0.09, LOG, sides=7, rings=3)
        under.log((s * (DECK_HALF - 0.2), top - 0.15, -DECK_HALF + 0.07), (s * (DECK_HALF - 0.2), top - 0.15, DECK_HALF - 0.07), 0.09, LOG, sides=7, rings=3)
    # the skirt: upright boards on the ground, one of them new
    e = DECK_HALF - 0.03
    under_deck = lambda s: top - DECK_T - rng.uniform(0.0, 0.015)
    boards_up(skirt, p, (-e, -e), (e, -e), under_deck, rng, (0, -1), new=(27,))
    boards_up(skirt, p, (-e, e), (e, e), under_deck, rng, (0, 1), new=(9,))
    boards_up(skirt, p, (-e, -e), (-e, e), under_deck, rng, (-1, 0), new=(20,))
    boards_up(skirt, p, (e, -e), (e, e), under_deck, rng, (1, 0))
    # corner posts through the deck, each with its fire basket
    for name, sx, sz in (("SW", -1, -1), ("SE", 1, -1), ("NW", -1, 1), ("NE", 1, 1)):
        x, z = sx * CORNER, sz * CORNER
        head = p.gy(CORNER_TOP)
        posts.log((x, p.g(x, z) - 0.4, z), (x + rng.uniform(-0.01, 0.01), head, z), CORNER_R, LOG, sides=10, rings=6)
        tie(rope, x, head - 0.17, z, CORNER_R, 3)
        tie(rope, x, p.gy(RAIL_Y) - 0.04, z, CORNER_R, 2)
        fire_basket(iron, x, head, z, *BASKET)
        p.box("Post_" + name, (x, (head + top) * 0.5, z), (CORNER_R * 2, head - top + 0.1, CORNER_R * 2))
        p.light("Basket_" + name, (x, head + BASKET[2] + 0.14, z))
    # the rail: east on the outside of the posts, its middle post in the ground; north on the inside, its post on the deck
    y, reach = p.gy(RAIL_Y), CORNER + 0.28
    rail.log((RAIL_OUT, y + 0.05, -reach), (RAIL_OUT, y - 0.03, reach), 0.055, LOG, sides=7, rings=7, wobble=0.014)
    x = RAIL_OUT + 0.11
    low = p.g(x, 0.0)
    rail.log((x, low - 0.4, 0.0), (x, y + 0.12, 0.0), 0.085, LOG, sides=8, rings=5)
    tie(rope, x, y - 0.05, 0.0, 0.095, 3)
    p.box("Rail_E", (RAIL_OUT, y, 0.0), (0.13, 0.14, reach * 2))
    p.box("Rail_E_Post", (x, (y + 0.12 + low) * 0.5, 0.0), (0.17, y + 0.12 - low, 0.17))
    reach = CORNER + 0.17
    rail.log((-reach, y - 0.02, RAIL_IN), (reach, y + 0.03, RAIL_IN), 0.055, LOG, sides=7, rings=7, wobble=0.014)
    x, z = -0.75, RAIL_IN + 0.11
    posts.log((x, top - 0.02, z), (x, y + 0.12, z), 0.075, LOG, sides=8, rings=4)
    tie(rope, x, y - 0.05, z, 0.085, 3)
    p.box("Rail_N", (0.0, y, RAIL_IN), (reach * 2, 0.14, 0.13))
    p.box("Rail_N_Post", (x, (y + 0.12 + top) * 0.5, z), (0.15, y + 0.12 - top, 0.15))
    low = min(p.g(x, z) for x in (-3, 0, 3) for z in (-3, 0, 3)) - 0.1
    p.box("Deck", (0.0, (top + low) * 0.5, 0.0), (DECK_HALF * 2, top - low, DECK_HALF * 2))

    # the steps: four open treads between two beams
    mid = (STEPS_X[0] + STEPS_X[1]) * 0.5
    edge = STAGE[1] - DECK_HALF
    p = q.piece("Steps", mid, edge - TREAD * TREADS * 0.5)
    m, beams = p.meshes["Steps"], p.meshes["Beams"]
    half, back = (STEPS_X[1] - STEPS_X[0]) * 0.5, TREAD * TREADS * 0.5
    foot, top = p.g(0.0, -back - 0.1), p.gy(DECK_TOP)
    rise = (top - foot) / (TREADS + 1)
    for k in range(TREADS):                                       # from the deck down
        y, z1 = top - rise * (k + 1), back - TREAD * k
        for j in range(2):
            z = z1 - 0.15 * j
            m.box((-half + 0.03, y - 0.045, z - 0.143), (half - 0.03, y - rng.uniform(0.0, 0.006), z - 0.004), 0, LOG if rng.random() < 0.3 else WOOD)
    slope = rise / TREAD
    for s in (-1, 1):
        beams.beam((s * half, foot - 0.02, -back - 0.26), (s * half, foot - 0.02 + slope * (back * 2 + 0.24), back - 0.02), 0.07, 0.2, WOOD)
    # the slope walked on crosses every tread at its middle and meets the deck's top just inside its edge
    a = (0.0, foot, -back - TREAD * 0.5)
    b = (0.0, top, back + TREAD * 0.5)
    p.slope("Steps_Walk", a, b, half * 2, 0.1)

    # the pillory: two posts, two boards closed round the neck and the wrists
    p = q.piece("Pillory", *PILLORY, y=DECK_TOP)
    m = p.meshes["Mesh"]
    head = p.gy(3.38)
    for s in (-1, 1):
        x = s * 0.75
        m.box((x - 0.075, -0.02, -0.075), (x + 0.075, head + (0.05 if s < 0 else 0.0), 0.075), 1, LOG)
        m.beam((x, 0.03, -0.42), (x, 0.03, 0.42), 0.12, 0.1, WOOD)
        for d in (-1, 1):
            m.beam((x, 0.08, d * 0.38), (x, 0.5, d * 0.06), 0.07, 0.07, WOOD)
    holes = ((-0.36, 0.055), (0.0, 0.09), (0.36, 0.055))
    y = p.gy(PILLORY_HOLES)
    stocks(m, -0.72, 0.72, y - 0.24, y - 0.004, holes, y, -1)
    stocks(m, -0.72, 0.72, y + 0.004, y + 0.22, holes, y, 1)
    iron = p.meshes["Iron"]
    iron.box((0.56, y - 0.12, -0.062), (0.61, y + 0.13, -0.046), 1, IRON, mode="iron")
    iron.box((-0.62, y - 0.1, -0.062), (-0.57, y + 0.1, -0.046), 1, IRON, mode="iron")
    p.box("Pillory", (0.0, head * 0.5 + 0.45, 0.0), (1.66, head - 0.9, 0.2), block=0.3)
    for s in (-1, 1):
        p.box("Foot_W" if s < 0 else "Foot_E", (s * 0.75, 0.45, 0.0), (0.15, 0.9, 0.3))

    # the chain post: flat on top, a ring, a chain
    p = q.piece("ChainPost", *CHAIN_POST, y=DECK_TOP)
    m, iron = p.meshes["Mesh"], p.meshes["Iron"]
    head = p.gy(CHAIN_POST_TOP)
    m.log((0.0, -0.02, 0.0), (0.02, head, 0.0), 0.13, LOG, sides=10, rings=5)
    link(iron, (0.0, p.gy(3.35), -0.17), 0.075, 0.075, 0, 0.014)
    iron.box((-0.02, p.gy(3.4), -0.19), (0.02, p.gy(3.46), -0.1), 2, IRON, mode="iron")
    y = p.gy(3.35) - 0.105
    for k in range(12):
        link(iron, (0.004 * (k % 3), y - 0.07 * k, -0.17), 0.022, 0.045, k % 2, 0.008)
    p.box("ChainPost", (0.0, head * 0.5, 0.0), (0.26, head, 0.26), block=0.3)

    # the banner at the back of the stage
    p = q.piece("StageBanner", *BANNER, y=DECK_TOP)
    m, rope = p.meshes["Mesh"], p.meshes["Rope"]
    head = p.gy(BANNER_TOP)
    m.log((0.0, -0.02, 0.0), (0.0, head, 0.0), 0.08, LOG, sides=8, rings=5)
    m.log((-0.62, head - 0.17, -0.1), (0.62, head - 0.14, -0.1), 0.035, LOG, sides=6, rings=4)
    tie(rope, 0.0, head - 0.2, 0.0, 0.1, 3)
    hanging(p.meshes["Banner"], (-0.475, head - 0.18, -0.12), (0.475, head - 0.16, -0.12), (0.0, 0.0, -1.0), 1.45, rng)
    for s in (-1, 1):
        m.beam((s * 0.4, 0.02, 0.0), (0.0, 0.5, 0.0), 0.06, 0.06, WOOD)
    p.box("Pole", (0.0, head * 0.5, 0.0), (0.18, head, 0.18), block=0.3)


def stocks(m, x0, x1, y0, y1, holes, line, side, t=0.045):
    """One of the pillory's boards, its half circles cut along `line` from the board below it (-1) or above it (1)."""
    cuts = {x0, x1}
    for c, r in holes:
        cuts.update(c + r * math.cos(math.pi * i / 6.0) for i in range(7))
    xs = sorted(cuts)

    def edge(x):
        for c, r in holes:
            if abs(x - c) < r - 1e-6:
                return line + side * math.sqrt(r * r - (x - c) ** 2)
        return y1 if side < 0 else y0
    for a, b in zip(xs, xs[1:]):
        lo = (y0, y0) if side < 0 else (edge(a), edge(b))
        hi = (edge(a), edge(b)) if side < 0 else (y1, y1)
        corners, local = [], []
        for i in range(8):
            right, up, front = i & 1, (i >> 1) & 1, (i >> 2) & 1
            corners.append([b if right else a, (hi if up else lo)[right], t if front else -t])
            local.append([corners[-1][0], corners[-1][1] - (y0 + y1) * 0.5, corners[-1][2]])
        skip = [(0, 0)] if a > x0 else []
        if b < x1:
            skip.append((0, 1))
        state = m.rng.getstate()                                  # every slice on the same plank
        m.rng.seed(5 if side < 0 else 9)
        m.hexa(corners, local, 0, WOOD, skip=skip)
        m.rng.setstate(state)


def link(m, c, half_w, half_h, turn, tube):
    """A chain link (or the ring) hanging at c, across x, or across z when `turn`."""
    n = 8
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        u, v = half_w * math.cos(a), half_h * math.sin(a)
        pts.append((c[0], c[1] + v, c[2] + u) if turn else (c[0] + u, c[1] + v, c[2]))
    for i in range(n):
        m.log(pts[i], pts[(i + 1) % n], tube, IRON, sides=3, rings=2, wobble=0.0)


# --------------------------------------------------------------------------------------------- flags

def flags(q):
    rng = q.rng
    for name, x, z, yaw in FLAGS:
        p = q.piece(name, x, z, yaw)
        m, rope = p.meshes["Mesh"], p.meshes["Rope"]
        w, length = FLAG_CLOTH
        arm = FLAG_POLE - 0.22
        m.log((0.0, -0.4, 0.0), (rng.uniform(-0.03, 0.03), FLAG_POLE, rng.uniform(-0.03, 0.03)), 0.085, LOG, sides=8, rings=7, wobble=0.014)
        m.log((-0.2, arm - 0.02, 0.09), (w + 0.22, arm + rng.uniform(0.0, 0.05), 0.09), 0.036, LOG, sides=6, rings=4)
        tie(rope, 0.0, arm - 0.06, 0.02, 0.1, 3)
        hanging(p.meshes["Banner"], (0.12, arm - 0.03, 0.12), (w + 0.12, arm, 0.12), (0.0, 0.0, 1.0), length, rng)
        p.box("Pole", (0.0, FLAG_POLE * 0.5 - 0.15, 0.0), (0.18, FLAG_POLE + 0.3, 0.18), block=0.2)


# --------------------------------------------------------------------------------------------- inner gate

def gate_leaf(p, face, rng):
    """A leaf along the piece's +x from its hinge: upright boards, three iron straps on the road's side (`face` along z), three
    ledges and two braces behind."""
    m, iron = p.meshes["Leaf"], p.meshes["Iron"]
    width, height = LEAF
    t = 0.06
    rows = m.rows(0.0, width, 0.16)
    lows, highs = [], []
    for i, (s0, s1) in enumerate(rows):
        s = (s0 + s1) * 0.5
        low, high = p.g(s, 0.0) + rng.uniform(0.05, 0.1), height + rng.uniform(-0.05, 0.05)
        lows.append(low)
        highs.append(high)
        mat = LOG if rng.random() < 0.25 else WOOD
        m.box((s0 + 0.003, low, -t * 0.5 + rng.uniform(-0.005, 0.005)), (s1 - 0.003, high, t * 0.5), 1, mat)
    levels = (max(lows) + 0.35, (max(lows) + height) * 0.5, height - 0.4)
    behind = -face * (t * 0.5 + 0.03)
    front = face * (t * 0.5 + 0.008)
    for y in levels:
        m.box((0.04, y - 0.08, behind - 0.03), (width - 0.04, y + 0.08, behind + 0.03), 0, WOOD)
        iron.box((-0.12, y - 0.045, front - 0.008), (width - 0.25, y + 0.045, front + 0.008), 0, IRON, mode="iron")
        for k in range(6):                                        # rivets
            x = 0.2 + k * (width - 0.6) / 5.0
            iron.box((x - 0.018, y - 0.018, front), (x + 0.018, y + 0.018, front + face * 0.022), 0, IRON, mode="iron", skip=((2, 0 if face > 0 else 1),))
        iron.log((-0.1, y - 0.09, front), (-0.1, y + 0.09, front), 0.028, IRON, sides=6, rings=2, wobble=0.0)
    for lo, hi in zip(levels, levels[1:]):
        m.beam((0.12, lo + 0.08, behind), (width - 0.12, hi - 0.08, behind), 0.05, 0.13, WOOD)
    lo, hi = min(lows), max(highs)
    p.box("Leaf", (width * 0.5, (lo + hi) * 0.5, behind * 0.5), (width, hi - lo, t + 0.08), block=0.3)


def gate(q):
    rng = q.rng
    p = q.piece("Gateway", 0.0, GATE_Z)
    m, rope = p.meshes["Gateway"], p.meshes["Rope"]
    for s in (-1, 1):
        x = s * GATE_POST
        low = min(p.g(x, -0.3), p.g(x, 0.3)) - 0.7
        m.log((x, low, 0.0), (x + rng.uniform(-0.02, 0.02), p.gy(GATE_POST_TOP) + (0.1 if s < 0 else 0.0), 0.0), GATE_POST_R, LOG, sides=12, rings=8, wobble=0.018)
        x2 = s * GATE_SIDE
        tip = p.gy(GATE_SIDE_TOP)
        m.log((x2, low, 0.03), (x2, tip - 0.28, 0.03), GATE_SIDE_R, LOG, sides=8, rings=6)
        cone(m, x2, 0.03, tip - 0.284, tip, GATE_SIDE_R * 0.98, LOG, sides=8)
        p.box("Post_W" if s < 0 else "Post_E", (s * 3.48, p.gy(GATE_POST_TOP) * 0.5 - 0.1, 0.0), (0.82, p.gy(GATE_POST_TOP) + 0.2, 0.54), block=0.2)
    # the lintel: two logs, the lower one stouter, lashed to the posts
    r1, r2 = 0.23, 0.18
    y1 = p.gy(GATE_CLEAR) + r1 + 0.01
    y2 = y1 + r1 + r2 - 0.03
    reach = GATE_SIDE + 0.12
    for z in (0.0,):
        m.log((-reach - 0.1, y1, z), (reach + 0.05, y1 + 0.02, z), r1, LOG, sides=11, rings=8, wobble=0.02)
        m.log((-reach + 0.15, y2 + 0.02, z), (reach + 0.12, y2, z), r2, LOG, sides=9, rings=8, wobble=0.018)
    for s in (-1, 1):
        x = s * GATE_POST
        for face in (-1, 1):                                      # the crossed lashings on both sides
            z = face * (GATE_POST_R + 0.02)
            for k in range(3):
                d = 0.045 * (k - 1)
                rope.log((x - 0.27, y1 - 0.29 + d, z * 0.93), (x + 0.27, y1 + 0.29 + d, z * 0.93), 0.015, ROPE, sides=4, rings=3, wobble=0.004)
                rope.log((x + 0.27, y1 - 0.29 + d, z * 0.97), (x - 0.27, y1 + 0.29 + d, z * 0.97), 0.015, ROPE, sides=4, rings=3, wobble=0.004)
        tie(rope, x, y1 - 0.42, 0.0, GATE_POST_R, 3)
    # the pointed logs standing on it, some tips freshly cut
    span = GATE_POST - GATE_POST_R - 0.08
    for i in range(GATE_LOGS):
        x = -span + 2 * span * i / (GATE_LOGS - 1.0)
        r = span / (GATE_LOGS - 1.0) * rng.uniform(0.86, 1.0)
        tip = p.gy(rng.uniform(*GATE_TOPS))
        point = rng.uniform(0.15, 0.2)
        z = 0.05 + rng.uniform(-0.015, 0.015)
        m.log((x, y1 + 0.05, z), (x + rng.uniform(-0.01, 0.01), tip - point, z), r, LOG, sides=7, rings=3, wobble=0.005)
        cone(m, x, z, tip - point - 0.004, tip, r * 0.98, NEW if rng.random() < 0.3 else LOG, sides=7, lean=(rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03)))
    for z in (0.05 + 0.17, 0.05 - 0.17):                          # the pole that holds them, each side
        m.log((-span, y2 + 0.27, z), (span, y2 + 0.29, z), 0.04, LOG, sides=6, rings=5)
    top = p.gy(GATE_TOPS[1])
    low = p.gy(GATE_CLEAR)
    p.box("Lintel", (0.0, (low + top) * 0.5, 0.0), (reach * 2, top - low, 0.46))

    # the leaves, open to the south on their hinges
    for name, s in (("Leaf_W", -1), ("Leaf_E", 1)):
        p = q.piece(name, s * (GATE_POST + 0.05), GATE_Z - GATE_POST_R - 0.08, yaw=90.0 - s * LEAF_SWING)
        gate_leaf(p, -s, rng)

    # fender stones at the posts' feet, both sides of the opening
    p = q.piece("Fenders", 0.0, GATE_Z)
    m = p.meshes["Mesh"]
    for s in (-1, 1):
        for k, (x, z, size) in enumerate(((2.98, -0.42, (0.46, 0.5, 0.42)), (3.05, 0.45, (0.42, 0.42, 0.4)))):
            y = p.g(s * x, z)
            m.framed((s * x, y + size[1] * 0.32, z), norm((1.0, 0.03 * s, 0.12 * (k - 0.5))), (0.0, 1.0, 0.0), norm((-0.12 * (k - 0.5), 0.0, 1.0)),
                     [v * 0.5 for v in size], 0, RUBBLE, mode="stone", jitter=0.12)
            p.box("Fender_%s%d" % ("W" if s < 0 else "E", k), (s * x, y + size[1] * 0.32, z), (size[0], size[1] * 0.95, size[2]), block=0.2)

    # the torch on the west post, towards the square
    p = q.piece("GateTorch", -GATE_POST, GATE_Z)
    m, iron = p.meshes["Mesh"], p.meshes["Iron"]
    y, z = p.gy(GATE_TORCH_Y), GATE_POST_R + 0.13
    iron.box((-0.03, y - 0.28, GATE_POST_R - 0.03), (0.03, y + 0.03, GATE_POST_R + 0.015), 1, IRON, mode="iron")
    for yy, r in ((y, 0.065), (y - 0.11, 0.05)):
        iron.ring((0.0, yy, z), r, 0.012, IRON, segs=8, sides=3)
    tip = (0.0, y + 0.3, z + 0.08)
    m.log((0.0, y - 0.22, z - 0.03), tip, 0.027, WOOD, sides=5, rings=2, wobble=0.0)
    m.log(tip, (0.0, tip[1] + 0.15, tip[2] + 0.035), 0.052, TAR, sides=6, rings=2, wobble=0.0)
    p.light("Torch", (0.0, y + 0.58, z + 0.16))

    # the drop bar, out of use along the wall: one end in the grass, the other on a block
    x0, x1, z = DROP_BAR
    p = q.piece("DropBar", (x0 + x1) * 0.5, z)
    m = p.meshes["Mesh"]
    half = (x1 - x0) * 0.5
    a, b = (-half, p.g(-half, 0.0) + 0.09, 0.0), (half, p.g(half, 0.0) + 0.42, 0.0)
    m.beam(a, b, 0.17, 0.19, LOG)
    bx = half - 0.55
    m.log((bx, p.g(bx, 0.0) - 0.05, 0.02), (bx, p.g(bx, 0.0) + 0.29, 0.02), 0.17, WOOD, sides=9, rings=2, wobble=0.0)
    p.strut("DropBar", a, b, 0.2, block=0.25)
    p.box("Block", (bx, p.g(bx, 0.0) + 0.14, 0.02), (0.32, 0.3, 0.32))


def shelter(q):
    rng = q.rng
    x0, x1, z0, z1 = SHELTER
    p = q.piece("Shelter", (x0 + x1) * 0.5, (z0 + z1) * 0.5)
    m, roof = p.meshes["Frame"], p.meshes["Roof"]
    hx, hz = (x1 - x0) * 0.5, (z1 - z0) * 0.5
    south, north = p.gy(SHELTER_ROOF[0]), p.gy(SHELTER_ROOF[1])
    slope = (north - south) / (hz * 2)

    def under(z):                                                 # top of the rafters over z
        return south + (z + hz) * slope
    for name, x, z in (("SW", -hx, -hz), ("SE", hx, -hz), ("NW", -hx, hz), ("NE", hx, hz)):
        low = p.g(x, z)
        m.log((x, low - 0.35, z), (x, under(z) - 0.16, z), 0.085, LOG, sides=8, rings=5)
        p.box("Post_" + name, (x, (low + under(z)) * 0.5, z), (0.17, under(z) - low, 0.17), block=0.2)
    for z in (-hz, hz):
        m.beam((-hx - 0.25, under(z) - 0.16, z), (hx + 0.25, under(z) - 0.16, z), 0.12, 0.13, LOG)
    a, b = -hz - 0.4, hz + 0.12
    for k in range(4):
        x = -hx + 0.05 + (hx * 2 - 0.1) * k / 3.0
        m.beam((x, under(a) - 0.05, a + 0.05), (x, under(b) - 0.05, b), 0.08, 0.1, LOG)
    # a roof of boards under grey shingles
    up = norm((0.0, slope, 1.0))
    out = norm((0.0, 1.0, -slope))
    run = math.hypot(b - a, (b - a) * slope)
    wide = hx + 0.35
    for s0, s1 in roof.rows(0.0, run, 0.17):
        s = (s0 + s1) * 0.5
        roof.framed([0.0, under(a) + up[1] * s + out[1] * 0.012, a + up[2] * s + out[2] * 0.012], (1.0, 0.0, 0.0), out, up, (wide - 0.03, 0.012, (s1 - s0) * 0.5 - 0.002), 0, WOOD,
                    skip=((1, 1),))
    courses = 9
    step = run / courses
    for c in range(courses):
        x = -wide - rng.uniform(0.0, 0.12)
        while x < wide - 0.04:
            w = min(rng.uniform(0.15, 0.24), wide + 0.03 - x)
            s = step * (c + 0.5) - rng.uniform(0.0, 0.035)
            lift = 0.05 + rng.uniform(0.0, 0.012)
            tilt = norm((rng.uniform(-0.03, 0.03), slope - 0.055, 1.0))
            n = norm((0.0, 1.0, -(slope - 0.055)))
            roof.framed([x + w * 0.5, under(a) + up[1] * s + out[1] * lift, a + up[2] * s + out[2] * lift], (1.0, 0.0, 0.0), n, tilt,
                        (w * 0.5 - 0.004, 0.01, step * 0.62), 2, WOOD if rng.random() < 0.07 else SHINGLE, skip=((1, 0),))
            x += w
    top = under(0.0) + 0.05
    p.box("Roof", (0.0, top - 0.03, (a + b) * 0.5), (wide * 2, 0.12, run), euler=(-math.degrees(math.atan(slope)), 0.0, 0.0))
    # the back and the east side closed with boards
    walls = p.meshes["Walls"]
    boards_up(walls, p, (-hx, hz - 0.09), (hx, hz - 0.09), lambda s: under(hz) - 0.22, rng, (0, -1))
    boards_up(walls, p, (hx - 0.09, -hz + 0.05), (hx - 0.09, hz - 0.1), lambda s: under(-hz + s) - 0.2, rng, (-1, 0), new=(4,))
    for y in (0.7, 1.75):
        g = p.g(0.0, hz)
        walls.beam((-hx, g + y, hz - 0.04), (hx, g + y, hz - 0.04), 0.06, 0.1, LOG)
        walls.beam((hx - 0.14, g + y - 0.06, -hz + 0.05), (hx - 0.14, g + y - 0.06, hz - 0.12), 0.05, 0.1, LOG)
    low = p.g(0.0, hz)
    p.box("Wall_N", (0.0, (low + under(hz)) * 0.5, hz - 0.08), (hx * 2, under(hz) - low, 0.12), block=0.25)
    low = p.g(hx, 0.0)
    p.box("Wall_E", (hx - 0.08, (low + under(0.0)) * 0.5 - 0.12, 0.0), (0.12, under(0.0) - low - 0.24, hz * 2), block=0.25)
    # the bench along the back
    bench = p.meshes["Bench"]
    seat = p.g(0.0, hz - 0.35) + 0.46
    for z in (hz - 0.45, hz - 0.27):
        bench.box((-hx + 0.25, seat - 0.05, z - 0.085), (hx - 0.2, seat, z + 0.085), 0, WOOD)
    for x in (-hx + 0.5, 0.0, hx - 0.45):
        bench.box((x - 0.06, p.g(x, hz - 0.36) - 0.1, hz - 0.5), (x + 0.06, seat - 0.05, hz - 0.22), 1, LOG)
    p.box("Bench", (0.02, seat - 0.23, hz - 0.36), (hx * 2 - 0.45, 0.46, 0.36), block=0.2)

    # the barrel with the three spears
    p = q.piece("SpearBarrel", *SPEAR_BARREL)
    m, iron = p.meshes["Mesh"], p.meshes["Iron"]
    barrel(m, iron, 0.0, -0.02, 0.0, 0.31, 0.84)
    for k, (dx, dz) in enumerate(((-0.12, 0.1), (-0.03, 0.17), (0.05, 0.06))):
        foot, head = (dx * 0.8, 0.78, dz * 0.4), (dx * 2.4, 2.32 + 0.07 * k, dz * 2.2)
        m.log(foot, head, 0.018, WOOD, sides=5, rings=3, wobble=0.0)
        d = norm([head[i] - foot[i] for i in range(3)])
        tip = [head[i] + d[i] * 0.3 for i in range(3)]
        low = [[head[i] + o[i] for i in range(3)] for o in ((0.035, 0.05, 0.0), (0.0, 0.05, 0.012), (-0.035, 0.05, 0.0), (0.0, 0.05, -0.012))]
        prism(iron, low, [[tip[i] + (o[i]) for i in range(3)] for o in ((0.003, 0, 0), (0, 0, 0.003), (-0.003, 0, 0), (0, 0, -0.003))], [IRON] * 4, caps=(IRON, IRON))
        iron.log(head, [head[i] + d[i] * 0.09 for i in range(3)], 0.022, IRON, sides=5, rings=2, wobble=0.0)
    p.box("SpearBarrel", (0.0, 0.4, 0.0), (0.58, 0.84, 0.58), block=0.25)

    # the fire basket on its three legs
    p = q.piece("FireBasket", *FIRE_BASKET)
    iron = p.meshes["Iron"]
    fire_basket(iron, 0.0, 0.82, 0.0, 0.14, 0.23, 0.42)
    for k in range(3):
        a = 2 * math.pi * k / 3.0 + 0.4
        c, s = math.cos(a), math.sin(a)
        iron.log((0.36 * c, p.g(0.36 * c, 0.36 * s) - 0.03, 0.36 * s), (0.13 * c, 0.9, 0.13 * s), 0.018, IRON, sides=5, rings=2, wobble=0.0)
    iron.ring((0.0, 0.42, 0.0), 0.235, 0.012, IRON, segs=9, sides=3)
    p.box("FireBasket", (0.0, 0.64, 0.0), (0.46, 1.28, 0.46), block=0.35)
    p.light("Fire", (0.0, 1.42, 0.0))


# --------------------------------------------------------------------------------------------- the wall

def wall(q):
    rng = q.rng
    for side, points in (("S", WALL_S), ("N", WALL_N)):
        for i, (a, b) in enumerate(zip(points, points[1:])):
            length = math.dist(a, b)
            yaw = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))   # +x along the run, +z towards the square
            p = q.piece("Wall_%s%d" % (side, i + 1), a[0], a[1], yaw)
            logs, rope = p.meshes["Logs"], p.meshes["Rope"]
            count = int(round(length / 0.215))
            step = length / count
            tops = []
            for k in range(count):
                x = step * (k + 0.5)
                low = p.g(x, 0.0)
                high = low + rng.uniform(*WALL_TOPS)
                tops.append(high)
                front = rng.random() < 0.72                       # the split face to the square, or the bark
                bark = rng.random() < 0.6
                split = NEW if rng.random() < 0.07 else WOOD if rng.random() < 0.45 else LOG
                turn = rng.uniform(-0.12, 0.12)
                s = 1.0 if front else -1.0
                split_log(logs, (x, low - 0.3, 0.045 * s), (x + rng.uniform(-0.02, 0.02), high, 0.045 * s + rng.uniform(-0.02, 0.02)),
                          (math.cos(turn), 0.0, math.sin(turn)), (-math.sin(turn) * s, 0.0, math.cos(turn) * s), step * rng.uniform(0.5, 0.56), split, BARK if bark else LOG)
            for h, z in ((WALL_POLES[0], -0.15), (WALL_POLES[1], 0.13)):
                e0, e1 = -0.06, length + 0.06
                logs.log((e0, p.g(0.0, 0.0) + h, z), (e1, p.g(length, 0.0) + h, z), 0.042, LOG, sides=6, rings=5, wobble=0.01)
                for t in (0.3, length * 0.5, length - 0.3) if length > 1.5 else (length * 0.5,):
                    tie_x(rope, t, p.g(t, 0.0) + h, z, 0.062)
            ground = min(p.g(0.0, 0.0), p.g(length, 0.0))
            high = sum(tops) / len(tops)
            p.box("Wall", (length * 0.5, (high + ground) * 0.5 - 0.1, 0.0), (length + 0.1, high - ground + 0.2, 0.28), block=0.25)
            if side == "N" and i == 0:                            # the board nailed on for the painted wheel
                z, y, size = MARK
                boards = p.meshes["MarkBoard"]
                x = z - a[1]
                for v0, v1 in boards.rows(-size * 0.5, size * 0.5, 0.16):
                    boards.box((x - size * 0.5 + rng.uniform(-0.03, 0.03), p.gy(y) + v0 + 0.003, 0.175), (x + size * 0.5 + rng.uniform(-0.03, 0.03), p.gy(y) + v1 - 0.003, 0.2), 0, WOOD)
                for s in (-1, 1):
                    boards.box((x + s * size * 0.36 - 0.04, p.gy(y) - size * 0.48, 0.08), (x + s * size * 0.36 + 0.04, p.gy(y) + size * 0.48, 0.176), 1, LOG)
    for name, x, z in COURT_POSTS:
        p = q.piece(name, x, z)
        m = p.meshes["Mesh"]
        head = p.gy(COURT_POST_TOP)
        m.log((0.0, -0.4, 0.0), (rng.uniform(-0.03, 0.03), head, 0.0), 0.16, LOG, sides=10, rings=7, wobble=0.016)
        tie(p.meshes["Rope"], 0.0, 2.02, 0.0, 0.16, 4)
        p.box("Post", (0.0, head * 0.5, 0.0), (0.32, head, 0.32), block=0.1)


# --------------------------------------------------------------------------------------------- goods

def goods(q):
    rng = q.rng
    # the sheet over the kit cart's load, and the ropes that hold it
    x0, x1, z0, z1, board = CART_BED
    p = q.piece("CartCover", CART[0], CART[1])
    sheet, rope = p.meshes["Sheet"], p.meshes["Rope"]
    cx, cz, y = (x0 + x1) * 0.5 - CART[0], (z0 + z1) * 0.5 - CART[1], p.gy(board)
    hx, hz = (x1 - x0) * 0.5, (z1 - z0) * 0.5

    def cover(u, v):
        """u, v in -1.25..1.25; past 1 the sheet hangs outside the cart's boards."""
        a, b = max(-1.0, min(1.0, u)), max(-1.0, min(1.0, v))
        lump = 0.05 * math.sin(a * 5.0 + 1.0) * math.cos(b * 4.0) + 0.05 * math.sin(a * 2.3 - 0.6)
        rise = (1 - abs(a) ** 3) * (1 - abs(b) ** 3) * (0.42 + lump)
        fall = max(abs(u), abs(v)) - 1.0
        hang = max(0.0, fall) * 1.35
        return [cx + a * (hx + 0.03) + (0.05 * hang if u > 1 else -0.05 * hang if u < -1 else 0.0) + (0.02 * math.sin(v * 9.0) if abs(u) > 1 else 0.0),
                y + 0.03 + rise - hang * (0.8 + 0.2 * math.sin(u * 6.0 + v * 7.0)),
                cz + b * (hz + 0.03) + (0.05 if v > 1 else -0.05 if v < -1 else 0.0) + (0.03 * math.sin(u * 8.0) if abs(v) > 1 else 0.0)]
    us = (-1.25, -1.0, -0.8, -0.55, -0.28, 0.0, 0.28, 0.55, 0.8, 1.0, 1.25)
    vs = (-1.28, -1.0, -0.75, -0.4, 0.0, 0.4, 0.75, 1.0, 1.28)
    sheet.sheet([[cover(u, v) for v in vs] for u in us], SHEET)
    for u in (-0.55, 0.45):
        line = [cover(u + 0.04 * k, v) for k, v in enumerate(vs)]
        for a, b in zip(line, line[1:]):
            rope.log([a[0], a[1] + 0.014, a[2] - (0.014 if a[2] < cz else -0.014)], [b[0], b[1] + 0.014, b[2] - (0.014 if b[2] < cz else -0.014)], 0.014, ROPE, sides=4, rings=2, wobble=0.0)
    low, size, spots = CART_LOAD
    for k, (x, z) in enumerate(spots):
        for layer in range(2):
            plank_crate(p.meshes["Mesh"], rope, x - p.x + 0.015 * layer, p.gy(low) + size * layer, z - p.z, size, rng.uniform(-3.0, 3.0), rng)
    p.box("Load", (cx, (p.gy(low) + y + 0.29) * 0.5, cz), (hx * 2, y + 0.29 - p.gy(low), hz * 2))

    p = q.piece("Crates", 8.2, 22.6)
    m, rope = p.meshes["Mesh"], p.meshes["Rope"]
    for k, (x, z, size, yaw) in enumerate(CRATES):
        lx, lz = x - p.x, z - p.z
        y = p.g(lx, lz) - 0.01 if k < 2 else p.g(lx, lz) + max(CRATES[0][2], CRATES[1][2]) - 0.006
        plank_crate(m, rope, lx, y, lz, size, yaw, rng)
        p.box("Crate_%d" % (k + 1), (lx, y + size * 0.5, lz), (size, size, size), euler=(0.0, yaw, 0.0), block=0.2 if k < 2 else None)

    p = q.piece("Barrels", *BARRELS[0])
    for k, (x, z) in enumerate(BARRELS):
        lx, lz = x - p.x, z - p.z
        y = min(p.g(lx, lz), p.g(lx + 0.2, lz)) - 0.02
        barrel(p.meshes["Mesh"], p.meshes["Iron"], lx, y, lz, 0.33 - 0.02 * k, 0.92 - 0.05 * k)
        p.box("Barrel_%d" % (k + 1), (lx, y + 0.45, lz), (0.6, 0.9, 0.6), block=0.25)

    x0, x1, z, length, height = FIREWOOD
    p = q.piece("Firewood", (x0 + x1) * 0.5, z)
    m = p.meshes["Mesh"]
    half = (x1 - x0) * 0.5
    r, y, row = 0.098, 0.0, 0
    while y < height - 0.1:
        n = int((half * 2) / (r * 2)) - (row % 2)
        for k in range(n):
            x = (k - (n - 1) * 0.5) * r * 2.02
            low = p.g(x, 0.0)
            a = rng.uniform(0.0, 2 * math.pi)
            across, face = (math.cos(a), math.sin(a), 0.0), (-math.sin(a), math.cos(a), 0.0)
            size, push = r * rng.uniform(0.95, 1.15), rng.uniform(-0.05, 0.05)
            c = (x + face[0] * size * 0.4, low + y + r + face[1] * size * 0.4)
            split_log(m, (c[0], c[1], -length * 0.5 + push), (c[0], c[1], length * 0.5 + push), across, face, size, NEW if rng.random() < 0.3 else WOOD, BARK)
        y += r * 1.72
        row += 1
    for s in (-1, 1):
        for zz in (-0.2, 0.22):
            x = s * (half + 0.05)
            m.log((x, p.g(x, zz) - 0.3, zz), (x + s * 0.03, p.g(x, zz) + height + rng.uniform(0.05, 0.25), zz), 0.045, LOG, sides=6, rings=3)
    p.box("Firewood", (0.0, height * 0.5, 0.0), (half * 2 + 0.2, height, length + 0.05), block=0.25)


# --------------------------------------------------------------------------------------------- output

def main():
    out = os.path.dirname(_HERE)
    square = Square(Ground(os.path.join(_HERE, GROUND_FILE)), 211)
    for build in (stage, flags, gate, shelter, wall, goods):
        build(square)
    meshes = {}
    for p in square.pieces:
        for part, mesh in p.meshes.items():
            if mesh.faces:
                meshes["%s_%s_%s" % (NAME, p.name, part)] = mesh

    col = bpy.data.collections.new(NAME)
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    objects = [mesh.to_object(name, mats, col) for name, mesh in meshes.items()]
    export(objects, os.path.join(out, NAME + ".fbx"))
    triangles = {name: mesh.triangles() for name, mesh in meshes.items()}
    pieces = [p.entry(NAME) for p in square.pieces]
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "triangles": triangles, "total": sum(triangles.values()), "pieces": pieces}
    with open(os.path.join(out, NAME + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    bpy.data.libraries.write(os.path.join(_HERE, NAME + ".blend"), set(objects) | set(mats), fake_user=True)
    per_piece = {p.name: sum(m.triangles() for m in p.meshes.values()) for p in square.pieces}
    return per_piece, parts["total"], objects, square


if __name__ == "__main__":
    result = main()
    print("camp square:", result[0], result[1])
